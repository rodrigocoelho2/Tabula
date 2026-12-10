using System.Text.Json;
using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Plays.Models.DTOs;
using Tabula.WebApi.Features.Plays.Models.Entities;

namespace Tabula.WebApi.Features.Plays.Services;

/// <summary>
/// Turns the rows into plays and works out the stats: records, the head-to-head, the cooperative games, what gets played
/// and what waits on the shelf. Pure: everything it needs comes in, nothing is read here.
/// </summary>
internal static class StatsCalculator
{
    /// <summary>
    /// Maps the plays with their players, newest first.
    /// </summary>
    /// <param name="games">The account's games.</param>
    /// <param name="players">The account's players.</param>
    /// <param name="plays">The plays.</param>
    /// <param name="seats">Who played them.</param>
    /// <returns>The plays.</returns>
    public static List<PlayDTO> Plays(IReadOnlyList<GameRow> games, IReadOnlyList<PlayerRow> players, IReadOnlyList<PlayRow> plays, IReadOnlyList<PlaySeatRow> seats)
    {
        var gameById = games.ToDictionary(static g => g.GameID);
        var playerById = players.ToDictionary(static p => p.PlayerID);
        var seatsByPlay = seats.ToLookup(static s => s.PlayID);
        return [.. plays
            .Where(p => gameById.ContainsKey(p.GameID))
            .OrderByDescending(static p => p.PlayedOn).ThenByDescending(static p => p.PlayID)
            .Select(p =>
            {
                var game = gameById[p.GameID];
                return new PlayDTO
                {
                    Id = p.PlayID,
                    GameId = p.GameID,
                    GameName = game.Name,
                    GameColor = game.Color,
                    GameImageUrl = game.ImageUrl,
                    GameKind = (GameKind)game.Kind,
                    ScoreSheet = game.ScoreSheet,
                    PlayedOn = DateOnly.FromDateTime(p.PlayedOn),
                    Minutes = p.Minutes,
                    CoopWon = p.CoopWon,
                    Metric = p.Metric,
                    Notes = p.Notes,
                    Seats = [.. seatsByPlay[p.PlayID].OrderBy(static s => s.Seat).Select(s =>
                    {
                        var player = playerById.GetValueOrDefault(s.PlayerID);
                        return new SeatDTO
                        {
                            PlayerId = s.PlayerID,
                            Name = player?.Name ?? "?",
                            Color = player?.Color ?? "#A9BDB3",
                            IsMe = player?.IsMe ?? false,
                            Score = s.Score,
                            IsWinner = s.IsWinner,
                            Details = ReadDetails(s.Details),
                        };
                    })],
                };
            })];
    }

    /// <summary>
    /// The players with their record over every competitive play.
    /// </summary>
    /// <param name="players">The players.</param>
    /// <param name="plays">Every play, mapped.</param>
    /// <returns>The players, the account's own first.</returns>
    public static List<PlayerDTO> Players(IReadOnlyList<PlayerRow> players, IReadOnlyList<PlayDTO> plays) =>
        [.. players.Select(p =>
        {
            var at = plays.Where(play => play.GameKind == GameKind.Competitive && play.Seats.Any(s => s.PlayerId == p.PlayerID)).ToList();
            return new PlayerDTO
            {
                Id = p.PlayerID,
                Name = p.Name,
                Color = p.Color,
                IsMe = p.IsMe,
                Plays = plays.Count(play => play.Seats.Any(s => s.PlayerId == p.PlayerID)),
                Wins = at.Count(play => play.Seats.Any(s => s.PlayerId == p.PlayerID && s.IsWinner)),
            };
        })
        .OrderByDescending(static p => p.IsMe).ThenByDescending(static p => p.Plays).ThenBy(static p => p.Name, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>
    /// The stats of a year (or of all time).
    /// </summary>
    /// <param name="games">The account's games.</param>
    /// <param name="players">The account's players.</param>
    /// <param name="plays">Every play, mapped (newest first).</param>
    /// <param name="today">Today, where the account lives.</param>
    /// <param name="year">The year (null: all time).</param>
    /// <returns>The stats.</returns>
    public static StatsDTO Build(IReadOnlyList<GameRow> games, IReadOnlyList<PlayerRow> players, IReadOnlyList<PlayDTO> plays, DateOnly today, int? year)
    {
        var gameById = games.ToDictionary(static g => g.GameID);
        var inPeriod = year is { } y ? plays.Where(p => p.PlayedOn.Year == y).ToList() : [.. plays];
        var competitive = inPeriod.Where(static p => p.GameKind == GameKind.Competitive).ToList();
        var me = players.FirstOrDefault(static p => p.IsMe);
        var lastPlayed = plays.GroupBy(static p => p.GameId).ToDictionary(static g => g.Key, static g => g.Max(static p => p.PlayedOn));

        int MinutesOf(PlayDTO play) => play.Minutes
            ?? (gameById.TryGetValue(play.GameId, out var game) ? (game.MinMinutes + game.MaxMinutes) / 2 : 0);

        GameLiteDTO Lite(GameRow game, IEnumerable<PlayDTO>? of = null)
        {
            var list = (of ?? inPeriod.Where(p => p.GameId == game.GameID)).ToList();
            DateOnly? last = lastPlayed.TryGetValue(game.GameID, out var l) ? l : null;
            return new GameLiteDTO
            {
                Id = game.GameID,
                Name = game.Name,
                Color = game.Color,
                ImageUrl = game.ImageUrl,
                Plays = list.Count,
                Minutes = list.Sum(MinutesOf),
                LastPlayedOn = last,
                DaysSince = last is { } d ? today.DayNumber - d.DayNumber : null,
            };
        }

        var owned = games.Where(static g => g.Status == (byte)GameStatus.Owned).ToList();
        var stats = new StatsDTO
        {
            Year = year,
            Years = [.. plays.Select(static p => p.PlayedOn.Year).Append(today.Year).Distinct().OrderDescending()],
            Plays = inPeriod.Count,
            PlaysAllTime = plays.Count,
            Minutes = inPeriod.Sum(MinutesOf),
            OwnedGames = owned.Count,
            WishlistGames = games.Count(static g => g.Status == (byte)GameStatus.Wishlist),
            NeverPlayed = [.. owned.Where(g => !lastPlayed.ContainsKey(g.GameID)).OrderBy(static g => g.AddedAt).Select(g => Lite(g))],
            GamesPlayed = inPeriod.Select(static p => p.GameId).Distinct().Count(),
            Recent = [.. plays.Take(5)],
        };

        // Records over the competitive plays of the period.
        stats.Players = [.. players
            .Select(p =>
            {
                var at = competitive.Where(play => play.Seats.Any(s => s.PlayerId == p.PlayerID)).ToList();
                var wins = at.Count(play => play.Seats.Any(s => s.PlayerId == p.PlayerID && s.IsWinner));
                return new PlayerStatDTO
                {
                    Id = p.PlayerID,
                    Name = p.Name,
                    Color = p.Color,
                    IsMe = p.IsMe,
                    Plays = at.Count,
                    Wins = wins,
                    WinRate = at.Count == 0 ? 0 : (int)Math.Round(100.0 * wins / at.Count),
                };
            })
            .Where(static p => p.Plays > 0 || p.IsMe)
            .OrderByDescending(static p => p.Wins).ThenByDescending(static p => p.Plays)];
        stats.Me = stats.Players.FirstOrDefault(static p => p.IsMe);

        if (me is not null)
        {
            stats.Rivals = [.. players
                .Where(p => p.PlayerID != me.PlayerID)
                .Select(rival =>
                {
                    var both = competitive
                        .Select(play => (Play: play, Me: play.Seats.FirstOrDefault(s => s.PlayerId == me.PlayerID), Them: play.Seats.FirstOrDefault(s => s.PlayerId == rival.PlayerID)))
                        .Where(static x => x.Me is not null && x.Them is not null)
                        .ToList();
                    return new RivalDTO
                    {
                        PlayerId = rival.PlayerID,
                        Name = rival.Name,
                        Color = rival.Color,
                        Plays = both.Count,
                        MyWins = both.Count(static x => x.Me!.IsWinner && !x.Them!.IsWinner),
                        TheirWins = both.Count(static x => x.Them!.IsWinner && !x.Me!.IsWinner),
                        Games = [.. both
                            .GroupBy(static x => x.Play.GameId)
                            .Select(g => new RivalGameDTO
                            {
                                GameId = g.Key,
                                Name = g.First().Play.GameName,
                                Plays = g.Count(),
                                MyWins = g.Count(static x => x.Me!.IsWinner && !x.Them!.IsWinner),
                                TheirWins = g.Count(static x => x.Them!.IsWinner && !x.Me!.IsWinner),
                            })
                            .OrderByDescending(static g => g.Plays)],
                    };
                })
                .Where(static r => r.Plays > 0)
                .OrderByDescending(static r => r.Plays)];
        }

        stats.Coop = [.. inPeriod
            .Where(static p => p.GameKind == GameKind.Cooperative)
            .GroupBy(static p => p.GameId)
            .Select(g => new CoopGameDTO
            {
                GameId = g.Key,
                Name = g.First().GameName,
                Color = g.First().GameColor,
                Won = g.Count(static p => p.CoopWon == true),
                Lost = g.Count(static p => p.CoopWon == false),
                LastMetric = g.First().Metric,
            })
            .OrderByDescending(static c => c.Won + c.Lost)];

        stats.MostPlayed = [.. inPeriod
            .GroupBy(static p => p.GameId)
            .Where(g => gameById.ContainsKey(g.Key))
            .Select(g => Lite(gameById[g.Key], g))
            .OrderByDescending(static g => g.Plays).ThenByDescending(static g => g.Minutes)
            .Take(8)];

        // The game that waited longest: played before but not for a while (two weeks at least), else one never played.
        stats.Forgotten = owned
            .Where(g => lastPlayed.ContainsKey(g.GameID))
            .Select(g => Lite(g))
            .Where(static g => g.DaysSince >= 14)
            .OrderByDescending(static g => g.DaysSince)
            .FirstOrDefault()
            ?? stats.NeverPlayed.FirstOrDefault();

        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        stats.Months = [.. Enumerable.Range(0, 12)
            .Select(i => thisMonth.AddMonths(i - 11))
            .Select(month => new MonthDTO { Month = month, Plays = plays.Count(p => p.PlayedOn.Year == month.Year && p.PlayedOn.Month == month.Month) })];

        return stats;
    }

    /// <summary>
    /// Reads the numbers of the score sheet kept with a seat.
    /// </summary>
    /// <param name="json">The JSON ({"cities":3}), or null.</param>
    /// <returns>The numbers (empty when there are none or they can't be read).</returns>
    internal static Dictionary<string, int> ReadDetails(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
