using System.Text.Json;
using Microsoft.Extensions.Options;
using Tabula.Library.Enums;
using Tabula.Library.Services;
using Tabula.WebApi.Extensions.Globalization;
using Tabula.WebApi.Features.Games.Repositories;
using Tabula.WebApi.Features.Rules.Models.DTOs;
using Tabula.WebApi.Features.Rules.Models.Entities;
using Tabula.WebApi.Features.Rules.Repositories;
using Tabula.WebApi.Features.Users.Repositories;

namespace Tabula.WebApi.Features.Rules.Services;

/// <summary>
/// The rules assistant: a game's rulebook PDF and the questions asked about it, answered by Claude from that rulebook.
/// </summary>
internal interface IRulesService
{
    Task<ServiceApiResponse<RulesThreadDTO>> ThreadAsync(string? userId, long gameId);

    Task<ServiceApiResponse<RuleQuestionDTO>> AskAsync(RuleAskRequest item, CancellationToken cancellationToken);

    Task<ServiceApiResponse<RulesThreadDTO>> UploadAsync(RulebookUploadRequest item);

    Task<ServiceApiResponse<RulesThreadDTO>> DeleteAsync(RulebookDeleteRequest item);

    Task<RulebookRow?> RulebookAsync(string? userId, long gameId);
}

/// <inheritdoc cref="IRulesService" />
internal sealed class RulesService(
    IRuleRepository ruleRepository,
    IGameRepository gameRepository,
    RulesAiClient rulesAi,
    IUserRepository userRepository,
    IGlobalizationHelper globalizationHelper,
    IOptions<TabulaOptions> options,
    ILogger<RulesService> logger) : IRulesService
{
    private const int MaxQuestion = 1000;

    public async Task<ServiceApiResponse<RulesThreadDTO>> ThreadAsync(string? userId, long gameId)
    {
        if (!Guid.TryParse(userId, out var user) || await gameRepository.GetAsync(user, gameId) is not { } game)
        {
            return await NotFoundAsync<RulesThreadDTO>();
        }

        var rulebook = game.HasRulebook ? await ruleRepository.RulebookAsync(user, gameId) : null;
        var questions = await ruleRepository.QuestionsAsync(user, gameId, 30);
        return ServiceApiResponse<RulesThreadDTO>.Success(new RulesThreadDTO
        {
            GameId = game.GameID,
            GameName = game.Name,
            GameColor = game.Color,
            HasRulebook = rulebook is not null,
            RulebookName = rulebook?.FileName,
            RulebookBytes = rulebook?.SizeBytes ?? 0,
            RulebookUploadedAt = rulebook is null ? null : DateTime.SpecifyKind(rulebook.UploadedAt, DateTimeKind.Utc),
            AiEnabled = await AiEnabledAsync(user),
            Questions = [.. questions.Select(ToDTO)],
        });
    }

    public async Task<ServiceApiResponse<RuleQuestionDTO>> AskAsync(RuleAskRequest item, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(item.UserId, out var user) || await gameRepository.GetAsync(user, item.GameId) is not { } game)
        {
            return await NotFoundAsync<RuleQuestionDTO>();
        }

        var question = (item.Question ?? string.Empty).Trim();
        if (question.Length == 0)
        {
            return (await ProblemsAsync<RuleQuestionDTO>()).AddError("Question", (await globalizationHelper.ValidationErrorAsync("Question", nameof(TranslationKeys.RequiredField))).Message);
        }

        if (question.Length > MaxQuestion)
        {
            return (await ProblemsAsync<RuleQuestionDTO>()).AddError("Question", (await globalizationHelper.ValidationErrorAsync("Question", nameof(TranslationKeys.TooLong), MaxQuestion)).Message);
        }

        if (!await AiEnabledAsync(user))
        {
            return (await ProblemsAsync<RuleQuestionDTO>()).AddError(string.Empty, await globalizationHelper.TranslateAsync(nameof(TranslationKeys.AiOff)));
        }

        if (await ruleRepository.RulebookAsync(user, item.GameId) is not { } rulebook)
        {
            return (await ProblemsAsync<RuleQuestionDTO>()).AddError("Rulebook", await globalizationHelper.TranslateAsync(nameof(TranslationKeys.RulebookMissing)));
        }

        var earlier = (await ruleRepository.QuestionsAsync(user, item.GameId, 4))
            .Select(static q => (q.Question, q.Answer))
            .ToList();
        RuleAnswer answer;
        try
        {
            answer = await rulesAi.AskAsync(
                game.Name,
                rulebook.Content,
                question,
                earlier,
                cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            logger.LogWarning(exception, "The rules assistant failed on {Game}", game.Name);
            return (await ProblemsAsync<RuleQuestionDTO>()).AddError(string.Empty, await globalizationHelper.TranslateAsync(nameof(TranslationKeys.AiUnreachable), exception.Message));
        }

        var sources = answer.Sources.Count == 0
            ? null
            : JsonSerializer.Serialize(answer.Sources.Select(static s => new RuleSourceDTO { Page = s.Page, Section = s.Section }));
        var id = await ruleRepository.SaveQuestionAsync(user, item.GameId, question, answer.Answer, sources);
        return ServiceApiResponse<RuleQuestionDTO>.Success(new RuleQuestionDTO
        {
            Id = id ?? 0,
            Question = question,
            Answer = answer.Answer,
            Sources = [.. answer.Sources.Select(static s => new RuleSourceDTO { Page = s.Page, Section = s.Section })],
            AskedAt = DateTime.UtcNow,
        });
    }

    /// <summary>The assistant is set up, and this account may use it.</summary>
    private async Task<bool> AiEnabledAsync(Guid user) =>
        rulesAi.Enabled && options.Value.AiAllows((await userRepository.GetAsync(user))?.Username);

    public async Task<ServiceApiResponse<RulesThreadDTO>> UploadAsync(RulebookUploadRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<RulesThreadDTO>();
        }

        var limit = Math.Clamp(options.Value.RulebookMaxMegabytes, 1, 200);
        if (!IsPdf(item.Content) || item.Content.Length > limit * 1024 * 1024)
        {
            return (await ProblemsAsync<RulesThreadDTO>()).AddError("Rulebook", await globalizationHelper.TranslateAsync(nameof(TranslationKeys.RulebookInvalid), limit));
        }

        var name = Path.GetFileName((item.FileName ?? string.Empty).Trim());
        if (name.Length == 0)
        {
            name = "rulebook.pdf";
        }

        if (name.Length > 200)
        {
            name = name[^200..];
        }

        return await ruleRepository.SaveRulebookAsync(user, item.GameId, name, item.Content)
            ? await ThreadAsync(item.UserId, item.GameId)
            : await NotFoundAsync<RulesThreadDTO>();
    }

    public async Task<ServiceApiResponse<RulesThreadDTO>> DeleteAsync(RulebookDeleteRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<RulesThreadDTO>();
        }

        await ruleRepository.DeleteRulebookAsync(user, item.GameId);
        return await ThreadAsync(item.UserId, item.GameId);
    }

    public async Task<RulebookRow?> RulebookAsync(string? userId, long gameId) =>
        Guid.TryParse(userId, out var user) ? await ruleRepository.RulebookAsync(user, gameId) : null;

    /// <summary>
    /// Whether the bytes are a PDF (they start with "%PDF-").
    /// </summary>
    /// <param name="content">The bytes.</param>
    /// <returns>True for a PDF.</returns>
    internal static bool IsPdf(byte[]? content) =>
        content is { Length: > 5 } && content[0] == '%' && content[1] == 'P' && content[2] == 'D' && content[3] == 'F' && content[4] == '-';

    private static RuleQuestionDTO ToDTO(RuleQuestionRow row)
    {
        List<RuleSourceDTO> sources = [];
        if (!string.IsNullOrWhiteSpace(row.Sources))
        {
            try
            {
                sources = JsonSerializer.Deserialize<List<RuleSourceDTO>>(row.Sources) ?? [];
            }
            catch (JsonException)
            {
            }
        }

        return new RuleQuestionDTO
        {
            Id = row.RuleQuestionID,
            Question = row.Question,
            Answer = row.Answer,
            Sources = sources,
            AskedAt = DateTime.SpecifyKind(row.AskedAt, DateTimeKind.Utc),
        };
    }

    private async Task<ServiceApiResponse<T>> NotFoundAsync<T>() =>
        ServiceApiResponse<T>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.GameNotFound)));

    private async Task<ServiceApiResponse<T>> ProblemsAsync<T>() =>
        ServiceApiResponse<T>.ValidationProblems(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.ValidationProblems)));
}
