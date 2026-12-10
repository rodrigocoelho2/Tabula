// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

using Tabula.Library.Enums;

namespace Tabula.WebApi.Features.Plays.Models.DTOs;

/// <summary>Someone the account plays with.</summary>
public sealed class PlayerDTO
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether this is the account's owner at the table.</summary>
    public bool IsMe { get; set; }

    public int Plays { get; set; }

    public int Wins { get; set; }
}

/// <summary>Adds or changes a player.</summary>
public sealed class PlayerSaveRequest
{
    public string? UserId { get; set; }

    public long? Id { get; set; }

    public string? Name { get; set; }

    /// <summary>Gets or sets the colour (#RRGGBB; empty: the next free one).</summary>
    public string? Color { get; set; }

    public bool IsMe { get; set; }
}

/// <summary>Deletes a player (only one with no plays).</summary>
public sealed class PlayerDeleteRequest
{
    public string? UserId { get; set; }

    public long Id { get; set; }
}

/// <summary>One player at a play.</summary>
public sealed class SeatDTO
{
    public long PlayerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public bool IsMe { get; set; }

    public int? Score { get; set; }

    public bool IsWinner { get; set; }

    /// <summary>Gets or sets the numbers of each category of the score sheet.</summary>
    public Dictionary<string, int> Details { get; set; } = [];
}

/// <summary>A game played.</summary>
public sealed class PlayDTO
{
    public long Id { get; set; }

    public long GameId { get; set; }

    public string GameName { get; set; } = string.Empty;

    public string GameColor { get; set; } = string.Empty;

    public string? GameImageUrl { get; set; }

    public GameKind GameKind { get; set; }

    public string ScoreSheet { get; set; } = string.Empty;

    public DateOnly PlayedOn { get; set; }

    public int? Minutes { get; set; }

    /// <summary>Gets or sets, for a cooperative game, whether the table won.</summary>
    public bool? CoopWon { get; set; }

    /// <summary>Gets or sets, for a cooperative game, the number or word kept with the result.</summary>
    public string? Metric { get; set; }

    public string? Notes { get; set; }

    public List<SeatDTO> Seats { get; set; } = [];
}

/// <summary>Adds or replaces a play.</summary>
public sealed class PlaySaveRequest
{
    public string? UserId { get; set; }

    /// <summary>Gets or sets the play to replace (null: a new one).</summary>
    public long? Id { get; set; }

    public long GameId { get; set; }

    /// <summary>Gets or sets the day (null: today).</summary>
    public DateOnly? PlayedOn { get; set; }

    public int? Minutes { get; set; }

    public bool? CoopWon { get; set; }

    public string? Metric { get; set; }

    public string? Notes { get; set; }

    public List<SeatInput> Seats { get; set; } = [];
}

/// <summary>One player at a play, as typed.</summary>
public sealed class SeatInput
{
    public long PlayerId { get; set; }

    /// <summary>Gets or sets the total typed (ignored when the categories are given: they're added up).</summary>
    public int? Score { get; set; }

    /// <summary>Gets or sets a value indicating whether they won (when nobody is marked, the highest total wins).</summary>
    public bool IsWinner { get; set; }

    public Dictionary<string, int>? Details { get; set; }
}

/// <summary>Deletes a play.</summary>
public sealed class PlayDeleteRequest
{
    public string? UserId { get; set; }

    public long Id { get; set; }
}

/// <summary>Every play and every player of an account.</summary>
public sealed class HistoryDTO
{
    public List<PlayDTO> Plays { get; set; } = [];

    public List<PlayerDTO> Players { get; set; } = [];
}

/// <summary>A game in a list of the stats.</summary>
public sealed class GameLiteDTO
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public int Plays { get; set; }

    /// <summary>Gets or sets the minutes played (typed, or the game's usual length when not typed).</summary>
    public int Minutes { get; set; }

    public DateOnly? LastPlayedOn { get; set; }

    /// <summary>Gets or sets the days since it was last played (null: never).</summary>
    public int? DaysSince { get; set; }
}

/// <summary>A player's record.</summary>
public sealed class PlayerStatDTO
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public bool IsMe { get; set; }

    /// <summary>Gets or sets the competitive plays they were at.</summary>
    public int Plays { get; set; }

    public int Wins { get; set; }

    /// <summary>Gets or sets wins over competitive plays, in % (0 when none).</summary>
    public int WinRate { get; set; }
}

/// <summary>The account's owner against one other player.</summary>
public sealed class RivalDTO
{
    public long PlayerId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    /// <summary>Gets or sets the competitive plays both were at.</summary>
    public int Plays { get; set; }

    public int MyWins { get; set; }

    public int TheirWins { get; set; }

    public List<RivalGameDTO> Games { get; set; } = [];
}

/// <summary>The head-to-head in one game.</summary>
public sealed class RivalGameDTO
{
    public long GameId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Plays { get; set; }

    public int MyWins { get; set; }

    public int TheirWins { get; set; }
}

/// <summary>A cooperative game's record.</summary>
public sealed class CoopGameDTO
{
    public long GameId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public int Won { get; set; }

    public int Lost { get; set; }

    public string? LastMetric { get; set; }
}

/// <summary>Plays in one month (the bars).</summary>
public sealed class MonthDTO
{
    /// <summary>Gets or sets the first day of the month.</summary>
    public DateOnly Month { get; set; }

    public int Plays { get; set; }
}

/// <summary>Everything the home page and the stats page show.</summary>
public sealed class StatsDTO
{
    /// <summary>Gets or sets the year counted (null: all time).</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets the years that have plays, newest first.</summary>
    public List<int> Years { get; set; } = [];

    public int Plays { get; set; }

    public int PlaysAllTime { get; set; }

    public int Minutes { get; set; }

    public int OwnedGames { get; set; }

    public int WishlistGames { get; set; }

    public List<GameLiteDTO> NeverPlayed { get; set; } = [];

    public PlayerStatDTO? Me { get; set; }

    public List<PlayerStatDTO> Players { get; set; } = [];

    public List<RivalDTO> Rivals { get; set; } = [];

    public List<CoopGameDTO> Coop { get; set; } = [];

    public List<GameLiteDTO> MostPlayed { get; set; } = [];

    public List<PlayDTO> Recent { get; set; } = [];

    /// <summary>Gets or sets the owned game that waited longest since it was last played (or the oldest never played).</summary>
    public GameLiteDTO? Forgotten { get; set; }

    public List<MonthDTO> Months { get; set; } = [];

    /// <summary>Gets or sets the number of distinct games played in the period.</summary>
    public int GamesPlayed { get; set; }
}

/// <summary>"What do we play tonight?"</summary>
public sealed class PickerRequest
{
    public string? UserId { get; set; }

    /// <summary>Gets or sets how many will play (5 means five or more).</summary>
    public int Players { get; set; } = 2;

    /// <summary>Gets or sets the time there is: 0 any, 1 under 30 minutes, 2 30 to 60, 3 an hour or more.</summary>
    public int Time { get; set; }

    public List<Mood> Moods { get; set; } = [];
}

/// <summary>The games that fit, best first.</summary>
public sealed class PickerDTO
{
    public List<PickDTO> Picks { get; set; } = [];

    /// <summary>Gets or sets how many games on the shelf were looked at.</summary>
    public int Considered { get; set; }
}

/// <summary>One suggestion.</summary>
public sealed class PickDTO
{
    public long GameId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public int MinPlayers { get; set; }

    public int MaxPlayers { get; set; }

    public int MinMinutes { get; set; }

    public int MaxMinutes { get; set; }

    public GameWeight Weight { get; set; }

    public GameKind Kind { get; set; }

    /// <summary>Gets or sets how well it fits, 0 to 100.</summary>
    public int Match { get; set; }

    /// <summary>Gets or sets why, in a sentence or two.</summary>
    public string Why { get; set; } = string.Empty;

    public DateOnly? LastPlayedOn { get; set; }
}
