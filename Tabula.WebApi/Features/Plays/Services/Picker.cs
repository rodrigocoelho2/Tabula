using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Plays.Models.DTOs;

namespace Tabula.WebApi.Features.Plays.Services;

/// <summary>
/// "What do we play tonight?": the games on the shelf that take this many players and fit the time, scored by how well
/// they match the mood and by how long they've waited on the shelf, each with the reasons in a sentence.
/// </summary>
internal static class Picker
{
    /// <summary>
    /// Picks.
    /// </summary>
    /// <param name="games">The account's games (only the owned ones are considered).</param>
    /// <param name="lastPlayed">The last day each game was played.</param>
    /// <param name="request">How many, how long, what mood.</param>
    /// <param name="today">Today.</param>
    /// <returns>The games that fit, best first (eight at most).</returns>
    public static PickerDTO Pick(IReadOnlyList<GameRow> games, IReadOnlyDictionary<long, DateOnly> lastPlayed, PickerRequest request, DateOnly today)
    {
        var owned = games.Where(static g => g.Status == (byte)GameStatus.Owned).ToList();
        var players = Math.Clamp(request.Players, 1, 5);
        var moods = request.Moods.Distinct().ToList();

        var picks = new List<PickDTO>();
        foreach (var game in owned)
        {
            if (!FitsPlayers(game, players) || !FitsTime(game, request.Time))
            {
                continue;
            }

            var score = 50;
            var reasons = new List<string>();

            if (game.MinPlayers == 2 && game.MaxPlayers == 2 && players == 2)
            {
                score += 8;
                reasons.Add("Feito para dois");
            }
            else if (players == game.MaxPlayers && players > 2)
            {
                reasons.Add($"Dá para os {players}");
            }

            foreach (var mood in moods)
            {
                switch (mood)
                {
                    case Mood.Light when game.Weight == (byte)GameWeight.Light:
                        score += 22;
                        reasons.Add("leve");
                        break;
                    case Mood.Light when game.Weight == (byte)GameWeight.Heavy:
                        score -= 25;
                        break;
                    case Mood.Strategic when game.Weight == (byte)GameWeight.Heavy:
                        score += 24;
                        reasons.Add("para pensar a sério");
                        break;
                    case Mood.Strategic when game.Weight == (byte)GameWeight.Medium:
                        score += 14;
                        reasons.Add("com estratégia q.b.");
                        break;
                    case Mood.Strategic:
                        score -= 15;
                        break;
                    case Mood.Cooperative when game.Kind == (byte)GameKind.Cooperative:
                        score += 28;
                        reasons.Add("cooperativo");
                        break;
                    case Mood.Cooperative:
                        score -= 18;
                        break;
                    case Mood.HeadToHead when game.MaxPlayers == 2:
                        score += 22;
                        reasons.Add("frente a frente");
                        break;
                    case Mood.HeadToHead when game.Kind == (byte)GameKind.Cooperative:
                        score -= 20;
                        break;
                }
            }

            string? since;
            if (!lastPlayed.TryGetValue(game.GameID, out var last))
            {
                score += 16;
                since = "Ainda por estrear.";
            }
            else
            {
                var days = today.DayNumber - last.DayNumber;
                (score, since) = days switch
                {
                    <= 2 => (score - 12, days == 0 ? "Jogaram-no hoje." : days == 1 ? "Jogaram-no ontem." : "Jogaram-no há 2 dias."),
                    <= 14 => (score, $"Última partida há {days} dias."),
                    <= 60 => (score + 8, $"Não sai da prateleira há {days} dias."),
                    _ => (score + 15, $"Não sai da prateleira há {days} dias."),
                };
            }

            picks.Add(new PickDTO
            {
                GameId = game.GameID,
                Name = game.Name,
                Color = game.Color,
                ImageUrl = game.ImageUrl,
                MinPlayers = game.MinPlayers,
                MaxPlayers = game.MaxPlayers,
                MinMinutes = game.MinMinutes,
                MaxMinutes = game.MaxMinutes,
                Weight = (GameWeight)game.Weight,
                Kind = (GameKind)game.Kind,
                Match = Math.Clamp(score, 5, 99),
                Why = Sentence(reasons, request.Time, game) + " " + since,
                LastPlayedOn = lastPlayed.TryGetValue(game.GameID, out var l) ? l : null,
            });
        }

        return new PickerDTO
        {
            Considered = owned.Count,
            Picks = [.. picks.OrderByDescending(static p => p.Match).ThenBy(static p => p.Name, StringComparer.CurrentCultureIgnoreCase).Take(8)],
        };
    }

    /// <summary>
    /// Whether a game takes this many players (5 means five or more).
    /// </summary>
    /// <param name="game">The game.</param>
    /// <param name="players">How many.</param>
    /// <returns>True when it does.</returns>
    internal static bool FitsPlayers(GameRow game, int players) =>
        players >= 5 ? game.MaxPlayers >= 5 : game.MinPlayers <= players && game.MaxPlayers >= players;

    /// <summary>
    /// Whether a game fits the time there is.
    /// </summary>
    /// <param name="game">The game.</param>
    /// <param name="time">0 any, 1 under 30 minutes, 2 30 to 60, 3 an hour or more.</param>
    /// <returns>True when it does.</returns>
    internal static bool FitsTime(GameRow game, int time) => time switch
    {
        1 => game.MinMinutes <= 30,
        2 => game.MinMinutes <= 60 && game.MaxMinutes >= 30,
        3 => game.MaxMinutes >= 60,
        _ => true,
    };

    private static string Sentence(List<string> reasons, int time, GameRow game)
    {
        var minutes = game.MinMinutes == game.MaxMinutes ? $"{game.MinMinutes} min" : $"{game.MinMinutes}–{game.MaxMinutes} min";
        var parts = new List<string>(reasons);
        if (time != 0)
        {
            parts.Add($"cabe no tempo ({minutes})");
        }

        if (parts.Count == 0)
        {
            return $"Dá para {game.MinPlayers}–{game.MaxPlayers} jogadores, {minutes}.";
        }

        var text = parts.Count == 1 ? parts[0] : string.Join(", ", parts[..^1]) + " e " + parts[^1];
        return char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }
}
