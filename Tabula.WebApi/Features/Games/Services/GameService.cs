using System.Text.RegularExpressions;
using Tabula.Library.Enums;
using Tabula.Library.Games;
using Tabula.Library.Scoring;
using Tabula.Library.Services;
using Tabula.Library.Sleeves;
using Tabula.Library.Validation;
using Tabula.WebApi.Extensions.Globalization;
using Tabula.WebApi.Features.Bgg.Services;
using Tabula.WebApi.Features.Games.Models.DTOs;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Games.Repositories;

namespace Tabula.WebApi.Features.Games.Services;

/// <summary>
/// The shelf: games (from the starter shelf, BoardGameGeek or typed by hand), their cards and the sleeves.
/// </summary>
internal interface IGameService
{
    Task<ServiceApiResponse<ShelfDTO>> ShelfAsync(string? userId);

    Task<ServiceApiResponse<GameDTO>> GetAsync(string? userId, long id);

    Task<ServiceApiResponse<GameDTO>> SaveAsync(GameSaveRequest item);

    Task<ServiceApiResponse<GameStarterDTO>> AddStarterAsync(GameStarterRequest item);

    Task<ServiceApiResponse<bool>> DeleteAsync(GameDeleteRequest item);

    Task<ServiceApiResponse<GameDTO>> SaveCardsAsync(CardGroupsSaveRequest item);

    Task<ServiceApiResponse<SleevesDTO>> SleevesAsync(string? userId);

    Task<ServiceApiResponse<SleevesDTO>> SaveStockAsync(SleeveStockRequest item);

    Task<ServiceApiResponse<BggSearchDTO>> BggSearchAsync(string? query, CancellationToken cancellationToken);

    Task<ServiceApiResponse<GameSaveRequest>> BggThingAsync(int id, CancellationToken cancellationToken);
}

/// <inheritdoc cref="IGameService" />
internal sealed partial class GameService(
    IGameRepository gameRepository,
    BggClient bggClient,
    IGlobalizationHelper globalizationHelper,
    ILogger<GameService> logger) : IGameService
{
    /// <summary>The tile colours a game gets when none is picked (deep enough for cream text).</summary>
    internal static readonly string[] Palette =
        ["#2F6B8F", "#9B3B4B", "#A24B1F", "#5A4E8C", "#3F7F7A", "#7C6A2A", "#4F6FB8", "#8A4F9E", "#B53A2E", "#2E7D8C", "#6E5B2B", "#3B3F6B"];

    public async Task<ServiceApiResponse<ShelfDTO>> ShelfAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var user))
        {
            return await NotFoundAsync<ShelfDTO>();
        }

        var games = await gameRepository.ListAsync(user);
        var cards = (await gameRepository.CardsAsync(user)).ToLookup(static c => c.GameID);
        return ServiceApiResponse<ShelfDTO>.Success(new ShelfDTO
        {
            Games = [.. games.Select(g => ToDTO(g, cards[g.GameID]))],
            BggEnabled = bggClient.Enabled,
        });
    }

    public async Task<ServiceApiResponse<GameDTO>> GetAsync(string? userId, long id)
    {
        if (!Guid.TryParse(userId, out var user) || await gameRepository.GetAsync(user, id) is not { } game)
        {
            return await NotFoundAsync<GameDTO>();
        }

        var cards = (await gameRepository.CardsAsync(user)).Where(c => c.GameID == id);
        return ServiceApiResponse<GameDTO>.Success(ToDTO(game, cards));
    }

    public async Task<ServiceApiResponse<GameDTO>> SaveAsync(GameSaveRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<GameDTO>();
        }

        var errors = await ValidateAsync(item);
        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<GameDTO>()).AddErrorRange(errors);
        }

        var name = item.Name!.Trim();
        var sheet = string.IsNullOrWhiteSpace(item.ScoreSheet) ? ScoreSheets.Get(null, item.Kind).Key : item.ScoreSheet;
        var write = new GameWrite(
            item.Id,
            name,
            (byte)item.Status,
            (byte)item.Kind,
            (byte)item.Weight,
            (byte)item.MinPlayers,
            (byte)Math.Max(item.MinPlayers, item.MaxPlayers),
            (short)item.MinMinutes,
            (short)Math.Max(item.MinMinutes, item.MaxMinutes),
            item.Year is { } year ? (short)year : null,
            Blank(item.Designer),
            sheet,
            string.IsNullOrWhiteSpace(item.Color) ? ColorFor(name) : item.Color.ToUpperInvariant(),
            item.BggId,
            Blank(item.ImageUrl),
            item.Id is null ? Blank(item.StarterKey) : null,
            Blank(item.Notes));

        var id = await gameRepository.SaveAsync(user, write);
        if (id is null)
        {
            return await NotFoundAsync<GameDTO>();
        }

        // A new starter game comes with its cards.
        if (item.Id is null && StarterShelf.Get(item.StarterKey) is { } starter && starter.Cards.Count > 0)
        {
            await gameRepository.ReplaceCardsAsync(user, id.Value, starter.Cards.Select(static c => new CardGroupWrite(c.Label, c.SizeKey, (short)c.Count, 0)));
        }

        return await GetAsync(item.UserId, id.Value);
    }

    public async Task<ServiceApiResponse<GameStarterDTO>> AddStarterAsync(GameStarterRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<GameStarterDTO>();
        }

        var have = (await gameRepository.ListAsync(user))
            .Select(static g => g.StarterKey ?? g.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = new GameStarterDTO();
        foreach (var key in item.Keys.Distinct(StringComparer.Ordinal))
        {
            if (StarterShelf.Get(key) is not { } starter || have.Contains(starter.Key) || have.Contains(starter.Name))
            {
                result.Skipped++;
                continue;
            }

            var saved = await SaveAsync(FromStarter(item.UserId, starter, item.Wishlist ? GameStatus.Wishlist : GameStatus.Owned));
            if (saved.IsSuccess)
            {
                result.Added++;
            }
        }

        return ServiceApiResponse<GameStarterDTO>.Success(result);
    }

    public async Task<ServiceApiResponse<bool>> DeleteAsync(GameDeleteRequest item) =>
        Guid.TryParse(item.UserId, out var user) && await gameRepository.DeleteAsync(user, item.Id)
            ? ServiceApiResponse<bool>.Success(true)
            : await NotFoundAsync<bool>();

    public async Task<ServiceApiResponse<GameDTO>> SaveCardsAsync(CardGroupsSaveRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<GameDTO>();
        }

        var errors = new List<ApiValidationError>();
        var groups = new List<CardGroupWrite>();
        foreach (var group in item.Groups.Where(static g => !string.IsNullOrWhiteSpace(g.Label) || g.Count > 0))
        {
            var label = (group.Label ?? string.Empty).Trim();
            if (label.Length == 0)
            {
                label = "Cartas";
            }

            if (label.Length > 80)
            {
                errors.Add(await globalizationHelper.ValidationErrorAsync("Label", nameof(TranslationKeys.TooLong), 80));
            }

            if (!SleeveSizes.IsKnown(group.SizeKey))
            {
                errors.Add(await globalizationHelper.ValidationErrorAsync("SizeKey", nameof(TranslationKeys.SleeveSizeUnknown)));
            }

            if (group.Count is < 1 or > 5000)
            {
                errors.Add(await globalizationHelper.ValidationErrorAsync("Count", nameof(TranslationKeys.OutOfRange), 1, 5000));
            }

            groups.Add(new CardGroupWrite(label, group.SizeKey ?? SleeveSizes.Unknown, (short)Math.Clamp(group.Count, 0, 5000), (short)Math.Clamp(group.Sleeved, 0, Math.Clamp(group.Count, 0, 5000))));
        }

        if (groups.Count > 30)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Label", nameof(TranslationKeys.OutOfRange), 0, 30));
        }

        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<GameDTO>()).AddErrorRange(errors);
        }

        return await gameRepository.ReplaceCardsAsync(user, item.GameId, groups)
            ? await GetAsync(item.UserId, item.GameId)
            : await NotFoundAsync<GameDTO>();
    }

    public async Task<ServiceApiResponse<SleevesDTO>> SleevesAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var user))
        {
            return await NotFoundAsync<SleevesDTO>();
        }

        var games = await gameRepository.ListAsync(user);
        var cards = await gameRepository.CardsAsync(user);
        var stock = await gameRepository.StockAsync(user);
        return ServiceApiResponse<SleevesDTO>.Success(SleeveCalculator.Build(games, cards, stock));
    }

    public async Task<ServiceApiResponse<SleevesDTO>> SaveStockAsync(SleeveStockRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<SleevesDTO>();
        }

        var errors = new List<ApiValidationError>();
        if (!SleeveSizes.IsKnown(item.SizeKey) || item.SizeKey == SleeveSizes.Unknown)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("SizeKey", nameof(TranslationKeys.SleeveSizeUnknown)));
        }

        if (item.OnHand is < 0 or > 100_000)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("OnHand", nameof(TranslationKeys.OutOfRange), 0, 100000));
        }

        if (item.PackSize is < 1 or > 1000)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("PackSize", nameof(TranslationKeys.OutOfRange), 1, 1000));
        }

        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<SleevesDTO>()).AddErrorRange(errors);
        }

        await gameRepository.SaveStockAsync(user, item.SizeKey!, item.OnHand, (short)item.PackSize);
        return await SleevesAsync(item.UserId);
    }

    public async Task<ServiceApiResponse<BggSearchDTO>> BggSearchAsync(string? query, CancellationToken cancellationToken)
    {
        var words = (query ?? string.Empty).Trim();
        if (!bggClient.Enabled)
        {
            return ServiceApiResponse<BggSearchDTO>.Success(new BggSearchDTO { Problem = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.BggOff)) });
        }

        if (words.Length < 2)
        {
            return ServiceApiResponse<BggSearchDTO>.Success(new BggSearchDTO());
        }

        try
        {
            return ServiceApiResponse<BggSearchDTO>.Success(new BggSearchDTO { Results = await bggClient.SearchAsync(words, cancellationToken) });
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Xml.XmlException)
        {
            logger.LogWarning(exception, "BGG search failed");
            return ServiceApiResponse<BggSearchDTO>.Success(new BggSearchDTO
            {
                Problem = await globalizationHelper.TranslateAsync(nameof(TranslationKeys.BggUnreachable), exception.Message),
            });
        }
    }

    public async Task<ServiceApiResponse<GameSaveRequest>> BggThingAsync(int id, CancellationToken cancellationToken)
    {
        if (!bggClient.Enabled)
        {
            return await ValidationProblemsAsync<GameSaveRequest>(nameof(TranslationKeys.BggOff));
        }

        try
        {
            if (await bggClient.ThingAsync(id, cancellationToken) is { } game)
            {
                game.ScoreSheet = ScoreSheets.Get(null, game.Kind).Key;
                game.Color = ColorFor(game.Name ?? string.Empty);
                return ServiceApiResponse<GameSaveRequest>.Success(game);
            }

            return await NotFoundAsync<GameSaveRequest>();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Xml.XmlException)
        {
            logger.LogWarning(exception, "BGG thing {Id} failed", id);
            return (await ValidationProblemsAsync<GameSaveRequest>())
                .AddError(string.Empty, await globalizationHelper.TranslateAsync(nameof(TranslationKeys.BggUnreachable), exception.Message));
        }
    }

    /// <summary>
    /// The fields of a new game made from a starter game.
    /// </summary>
    /// <param name="userId">The account.</param>
    /// <param name="starter">The starter game.</param>
    /// <param name="status">Shelf or wishlist.</param>
    /// <returns>The request.</returns>
    internal static GameSaveRequest FromStarter(string? userId, StarterGame starter, GameStatus status) => new()
    {
        UserId = userId,
        Name = starter.Name,
        Status = status,
        Kind = starter.Kind,
        Weight = starter.Weight,
        MinPlayers = starter.MinPlayers,
        MaxPlayers = starter.MaxPlayers,
        MinMinutes = starter.MinMinutes,
        MaxMinutes = starter.MaxMinutes,
        Year = starter.Year,
        Designer = starter.Designer,
        ScoreSheet = starter.ScoreSheet,
        Color = starter.Color,
        StarterKey = starter.Key,
    };

    /// <summary>
    /// The colour a game gets from its name when none is picked (always the same one for the same name).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>A colour of <see cref="Palette"/>.</returns>
    internal static string ColorFor(string name)
    {
        var hash = 0;
        foreach (var c in name.ToUpperInvariant())
        {
            hash = unchecked((hash * 31) + c);
        }

        return Palette[(int)((uint)hash % (uint)Palette.Length)];
    }

    /// <summary>
    /// Maps rows to the DTO.
    /// </summary>
    /// <param name="game">The game row.</param>
    /// <param name="cards">Its cards.</param>
    /// <returns>The DTO.</returns>
    internal static GameDTO ToDTO(GameRow game, IEnumerable<CardGroupRow> cards) => new()
    {
        Id = game.GameID,
        Name = game.Name,
        Status = (GameStatus)game.Status,
        Kind = (GameKind)game.Kind,
        Weight = (GameWeight)game.Weight,
        MinPlayers = game.MinPlayers,
        MaxPlayers = game.MaxPlayers,
        MinMinutes = game.MinMinutes,
        MaxMinutes = game.MaxMinutes,
        Year = game.ReleaseYear,
        Designer = game.Designer,
        ScoreSheet = game.ScoreSheet,
        Color = game.Color,
        BggId = game.BggID,
        ImageUrl = game.ImageUrl,
        StarterKey = game.StarterKey,
        Notes = game.Notes,
        AddedAt = DateTime.SpecifyKind(game.AddedAt, DateTimeKind.Utc),
        PlayCount = game.PlayCount,
        LastPlayedOn = game.LastPlayedOn is { } last ? DateOnly.FromDateTime(last) : null,
        HasRulebook = game.HasRulebook,
        RulebookName = game.RulebookName,
        Cards = [.. cards.OrderBy(static c => c.SortOrder).Select(static c => new CardGroupDTO
        {
            Id = c.CardGroupID,
            Label = c.Label,
            SizeKey = c.SizeKey,
            Count = c.CardCount,
            Sleeved = c.Sleeved,
        })],
    };

    private async Task<List<ApiValidationError>> ValidateAsync(GameSaveRequest item)
    {
        var errors = new List<ApiValidationError>();
        var name = (item.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Name", nameof(TranslationKeys.RequiredField)));
        }
        else if (name.Length > 120)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Name", nameof(TranslationKeys.TooLong), 120));
        }

        if (!Enum.IsDefined(item.Status))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Status", nameof(TranslationKeys.OutOfRange), 1, 2));
        }

        if (!Enum.IsDefined(item.Kind))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Kind", nameof(TranslationKeys.OutOfRange), 1, 2));
        }

        if (!Enum.IsDefined(item.Weight))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Weight", nameof(TranslationKeys.OutOfRange), 1, 3));
        }

        if (item.MinPlayers is < 1 or > 20)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("MinPlayers", nameof(TranslationKeys.OutOfRange), 1, 20));
        }

        if (item.MaxPlayers is < 1 or > 20)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("MaxPlayers", nameof(TranslationKeys.OutOfRange), 1, 20));
        }

        if (item.MinMinutes is < 1 or > 999)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("MinMinutes", nameof(TranslationKeys.OutOfRange), 1, 999));
        }

        if (item.MaxMinutes is < 1 or > 999)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("MaxMinutes", nameof(TranslationKeys.OutOfRange), 1, 999));
        }

        if (item.Year is { } year && (year < 1800 || year > DateTime.UtcNow.Year + 2))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Year", nameof(TranslationKeys.OutOfRange), 1800, DateTime.UtcNow.Year + 2));
        }

        if ((item.Designer?.Trim().Length ?? 0) > 200)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Designer", nameof(TranslationKeys.TooLong), 200));
        }

        if ((item.Notes?.Trim().Length ?? 0) > 1000)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Notes", nameof(TranslationKeys.TooLong), 1000));
        }

        if (!string.IsNullOrWhiteSpace(item.ScoreSheet) && !ScoreSheets.IsKnown(item.ScoreSheet))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("ScoreSheet", nameof(TranslationKeys.ScoreSheetUnknown)));
        }

        if (!string.IsNullOrWhiteSpace(item.Color) && !ColorPattern().IsMatch(item.Color))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Color", nameof(TranslationKeys.ColorInvalid)));
        }

        if (!string.IsNullOrWhiteSpace(item.ImageUrl)
            && (item.ImageUrl.Length > 400 || !Uri.TryCreate(item.ImageUrl.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("ImageUrl", nameof(TranslationKeys.TooLong), 400));
        }

        return errors;
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<ServiceApiResponse<T>> NotFoundAsync<T>() =>
        ServiceApiResponse<T>.NotFound(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.GameNotFound)));

    private async Task<ServiceApiResponse<T>> ValidationProblemsAsync<T>(string key = nameof(TranslationKeys.ValidationProblems)) =>
        ServiceApiResponse<T>.ValidationProblems(await globalizationHelper.TranslateAsync(key));

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();
}
