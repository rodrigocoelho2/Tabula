using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Tabula.Library.Enums;
using Tabula.Library.Scoring;
using Tabula.Library.Services;
using Tabula.Library.Validation;
using Tabula.WebApi.Extensions.Globalization;
using Tabula.WebApi.Features.Games.Repositories;
using Tabula.WebApi.Features.Plays.Models.DTOs;
using Tabula.WebApi.Features.Plays.Models.Entities;
using Tabula.WebApi.Features.Plays.Repositories;
using Tabula.WebApi.Features.Users.Repositories;

namespace Tabula.WebApi.Features.Plays.Services;

/// <summary>
/// The people at the table, the plays and everything worked out from them: the stats and tonight's pick.
/// </summary>
internal interface IPlayService
{
    Task<ServiceApiResponse<HistoryDTO>> HistoryAsync(string? userId);

    Task<ServiceApiResponse<PlayDTO>> SaveAsync(PlaySaveRequest item);

    Task<ServiceApiResponse<bool>> DeleteAsync(PlayDeleteRequest item);

    Task<ServiceApiResponse<PlayerDTO>> SavePlayerAsync(PlayerSaveRequest item);

    Task<ServiceApiResponse<bool>> DeletePlayerAsync(PlayerDeleteRequest item);

    Task<ServiceApiResponse<StatsDTO>> StatsAsync(string? userId, int? year);

    Task<ServiceApiResponse<PickerDTO>> PickAsync(PickerRequest item);
}

/// <inheritdoc cref="IPlayService" />
internal sealed partial class PlayService(
    IPlayRepository playRepository,
    IGameRepository gameRepository,
    IUserRepository userRepository,
    IGlobalizationHelper globalizationHelper,
    IOptions<TabulaOptions> options,
    TimeProvider timeProvider) : IPlayService
{
    /// <summary>The colours players get, in order (the account's own player gets the first).</summary>
    internal static readonly string[] PlayerColors = ["#F2B33D", "#7FC8F8", "#F08A7E", "#8FD9A8", "#C9A7F5", "#F5A7D3", "#F7D774", "#9FB4C7"];

    public async Task<ServiceApiResponse<HistoryDTO>> HistoryAsync(string? userId)
    {
        if (!Guid.TryParse(userId, out var user))
        {
            return await NotFoundAsync<HistoryDTO>(nameof(TranslationKeys.NoRecordsFound));
        }

        var (games, players, plays) = await LoadAsync(user);
        return ServiceApiResponse<HistoryDTO>.Success(new HistoryDTO { Plays = plays, Players = StatsCalculator.Players(players, plays) });
    }

    public async Task<ServiceApiResponse<PlayDTO>> SaveAsync(PlaySaveRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<PlayDTO>(nameof(TranslationKeys.NoRecordsFound));
        }

        if (await gameRepository.GetAsync(user, item.GameId) is not { } game)
        {
            return await NotFoundAsync<PlayDTO>(nameof(TranslationKeys.GameNotFound));
        }

        var today = Today();
        var errors = new List<ApiValidationError>();
        if (item.Seats.Count == 0)
        {
            errors.Add(new ApiValidationError("Seats", await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PlayNeedsPlayers))));
        }
        else if (item.Seats.Count > 20)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Seats", nameof(TranslationKeys.OutOfRange), 1, 20));
        }

        if (item.Seats.Select(static s => s.PlayerId).Distinct().Count() != item.Seats.Count)
        {
            errors.Add(new ApiValidationError("Seats", await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PlayerTwice))));
        }

        if (item.PlayedOn is { } day && day > today)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("PlayedOn", nameof(TranslationKeys.DayInFuture)));
        }

        if (item.Minutes is < 1 or > 999)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Minutes", nameof(TranslationKeys.OutOfRange), 1, 999));
        }

        if ((item.Notes?.Trim().Length ?? 0) > 500)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Notes", nameof(TranslationKeys.TooLong), 500));
        }

        if ((item.Metric?.Trim().Length ?? 0) > 40)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Metric", nameof(TranslationKeys.TooLong), 40));
        }

        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<PlayDTO>()).AddErrorRange(errors);
        }

        var sheet = ScoreSheets.Get(game.ScoreSheet, (GameKind)game.Kind);
        var seats = Score(sheet, item.Seats, item.CoopWon);
        var id = await playRepository.SavePlayAsync(user, new PlayWrite(
            item.Id,
            item.GameId,
            item.PlayedOn ?? today,
            item.Minutes is { } minutes ? (short)minutes : null,
            sheet.Style == ScoreStyle.Cooperative ? item.CoopWon ?? false : null,
            sheet.Style == ScoreStyle.Cooperative && !string.IsNullOrWhiteSpace(item.Metric) ? item.Metric.Trim() : null,
            string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim(),
            seats));

        if (id is null)
        {
            return await NotFoundAsync<PlayDTO>(item.Id is null ? nameof(TranslationKeys.PlayerNotFound) : nameof(TranslationKeys.PlayNotFound));
        }

        var (_, _, plays) = await LoadAsync(user);
        return plays.FirstOrDefault(p => p.Id == id) is { } saved
            ? ServiceApiResponse<PlayDTO>.Success(saved)
            : await NotFoundAsync<PlayDTO>(nameof(TranslationKeys.PlayNotFound));
    }

    public async Task<ServiceApiResponse<bool>> DeleteAsync(PlayDeleteRequest item) =>
        Guid.TryParse(item.UserId, out var user) && await playRepository.DeletePlayAsync(user, item.Id)
            ? ServiceApiResponse<bool>.Success(true)
            : await NotFoundAsync<bool>(nameof(TranslationKeys.PlayNotFound));

    public async Task<ServiceApiResponse<PlayerDTO>> SavePlayerAsync(PlayerSaveRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<PlayerDTO>(nameof(TranslationKeys.NoRecordsFound));
        }

        var name = (item.Name ?? string.Empty).Trim();
        var errors = new List<ApiValidationError>();
        if (name.Length == 0)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Name", nameof(TranslationKeys.RequiredField)));
        }
        else if (name.Length > 40)
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Name", nameof(TranslationKeys.TooLong), 40));
        }

        if (!string.IsNullOrWhiteSpace(item.Color) && !ColorPattern().IsMatch(item.Color))
        {
            errors.Add(await globalizationHelper.ValidationErrorAsync("Color", nameof(TranslationKeys.ColorInvalid)));
        }

        if (errors.Count > 0)
        {
            return (await ValidationProblemsAsync<PlayerDTO>()).AddErrorRange(errors);
        }

        var players = await playRepository.PlayersAsync(user);
        var color = string.IsNullOrWhiteSpace(item.Color) ? NextColor(players) : item.Color.ToUpperInvariant();
        var id = await playRepository.SavePlayerAsync(user, item.Id, name, color, item.IsMe);
        if (id is null)
        {
            return item.Id is { } existing && players.All(p => p.PlayerID != existing)
                ? await NotFoundAsync<PlayerDTO>(nameof(TranslationKeys.PlayerNotFound))
                : (await ValidationProblemsAsync<PlayerDTO>()).AddError("Name", (await globalizationHelper.ValidationErrorAsync("Name", nameof(TranslationKeys.AlreadyExists), name)).Message);
        }

        var (_, all, plays) = await LoadAsync(user);
        return ServiceApiResponse<PlayerDTO>.Success(StatsCalculator.Players(all, plays).First(p => p.Id == id));
    }

    public async Task<ServiceApiResponse<bool>> DeletePlayerAsync(PlayerDeleteRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<bool>(nameof(TranslationKeys.PlayerNotFound));
        }

        if (await playRepository.DeletePlayerAsync(user, item.Id))
        {
            return ServiceApiResponse<bool>.Success(true);
        }

        return (await playRepository.PlayersAsync(user)).Any(p => p.PlayerID == item.Id)
            ? (await ValidationProblemsAsync<bool>()).AddError("PlayerId", await globalizationHelper.TranslateAsync(nameof(TranslationKeys.PlayerInUse)))
            : await NotFoundAsync<bool>(nameof(TranslationKeys.PlayerNotFound));
    }

    public async Task<ServiceApiResponse<StatsDTO>> StatsAsync(string? userId, int? year)
    {
        if (!Guid.TryParse(userId, out var user))
        {
            return await NotFoundAsync<StatsDTO>(nameof(TranslationKeys.NoRecordsFound));
        }

        var (games, players, plays) = await LoadAsync(user);
        return ServiceApiResponse<StatsDTO>.Success(StatsCalculator.Build(games, players, plays, Today(), year));
    }

    public async Task<ServiceApiResponse<PickerDTO>> PickAsync(PickerRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user))
        {
            return await NotFoundAsync<PickerDTO>(nameof(TranslationKeys.NoRecordsFound));
        }

        var games = await gameRepository.ListAsync(user);
        var lastPlayed = games
            .Where(static g => g.LastPlayedOn is not null)
            .ToDictionary(static g => g.GameID, static g => DateOnly.FromDateTime(g.LastPlayedOn!.Value));
        return ServiceApiResponse<PickerDTO>.Success(Picker.Pick(games, lastPlayed, item, Today()));
    }

    /// <summary>
    /// Works out each player's total and who won, from the sheet: the categories are added up, the highest total wins
    /// when nobody was marked, and on a cooperative sheet everyone wins or loses together.
    /// </summary>
    /// <param name="sheet">The game's score sheet.</param>
    /// <param name="seats">The players as typed.</param>
    /// <param name="coopWon">Whether the table won (cooperative sheets).</param>
    /// <returns>The players to store.</returns>
    internal static List<SeatWrite> Score(ScoreSheet sheet, IReadOnlyList<SeatInput> seats, bool? coopWon)
    {
        var rows = seats.Select((seat, index) =>
        {
            var details = sheet.Style == ScoreStyle.Points && seat.Details is { Count: > 0 }
                ? seat.Details
                    .Where(d => sheet.Categories.Any(c => c.Key == d.Key))
                    .ToDictionary(static d => d.Key, d => Math.Clamp(d.Value, 0, Max(sheet, d.Key)))
                : null;
            int? score = sheet.Style switch
            {
                ScoreStyle.Points when details is { Count: > 0 } => ScoreSheets.Total(sheet, details),
                ScoreStyle.Points => seat.Score,
                _ => null,
            };
            return (Seat: seat, Index: index, Score: score, Details: details);
        }).ToList();

        var marked = seats.Any(static s => s.IsWinner);
        var best = rows.Where(static r => r.Score is not null).Select(static r => r.Score!.Value).DefaultIfEmpty(int.MinValue).Max();
        return [.. rows.Select(r => new SeatWrite(
            r.Seat.PlayerId,
            (byte)r.Index,
            r.Score,
            sheet.Style switch
            {
                ScoreStyle.Cooperative => coopWon ?? false,
                _ when marked => r.Seat.IsWinner,
                ScoreStyle.Points => r.Score is not null && r.Score == best,
                _ => false,
            },
            r.Details is { Count: > 0 } ? JsonSerializer.Serialize(r.Details) : null))];
    }

    private static int Max(ScoreSheet sheet, string key) =>
        sheet.Categories.FirstOrDefault(c => c.Key == key) is { Max: > 0 } category ? category.Max : 999;

    private async Task<(List<Games.Models.Entities.GameRow> Games, List<PlayerRow> Players, List<PlayDTO> Plays)> LoadAsync(Guid user)
    {
        var games = await gameRepository.ListAsync(user);
        var players = await EnsureMeAsync(user, await playRepository.PlayersAsync(user));
        var plays = StatsCalculator.Plays(games, players, await playRepository.PlaysAsync(user), await playRepository.SeatsAsync(user));
        return (games, players, plays);
    }

    /// <summary>
    /// Makes sure the account has its own player, named after it, the first time it's needed.
    /// </summary>
    private async Task<List<PlayerRow>> EnsureMeAsync(Guid user, List<PlayerRow> players)
    {
        if (players.Any(static p => p.IsMe))
        {
            return players;
        }

        if (players.Count == 0 && await userRepository.GetAsync(user) is { } account)
        {
            await playRepository.SavePlayerAsync(user, null, account.Username, PlayerColors[0], true);
            return await playRepository.PlayersAsync(user);
        }

        return players;
    }

    private static string NextColor(IReadOnlyList<PlayerRow> players) =>
        PlayerColors.FirstOrDefault(c => players.All(p => !string.Equals(p.Color, c, StringComparison.OrdinalIgnoreCase)))
        ?? PlayerColors[players.Count % PlayerColors.Length];

    private DateOnly Today()
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            zone = TimeZoneInfo.Utc;
        }

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).DateTime);
    }

    private async Task<ServiceApiResponse<T>> NotFoundAsync<T>(string key) =>
        ServiceApiResponse<T>.NotFound(await globalizationHelper.TranslateAsync(key));

    private async Task<ServiceApiResponse<T>> ValidationProblemsAsync<T>() =>
        ServiceApiResponse<T>.ValidationProblems(await globalizationHelper.TranslateAsync(nameof(TranslationKeys.ValidationProblems)));

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();
}
