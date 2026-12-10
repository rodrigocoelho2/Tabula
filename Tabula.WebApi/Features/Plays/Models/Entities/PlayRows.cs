// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Plays.Models.Entities;

/// <summary>A row of PlayerList.</summary>
public sealed class PlayerRow
{
    public long PlayerID { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public bool IsMe { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>A row of PlayList.</summary>
public sealed class PlayRow
{
    public long PlayID { get; set; }

    public long GameID { get; set; }

    public DateTime PlayedOn { get; set; }

    public short? Minutes { get; set; }

    public bool? CoopWon { get; set; }

    public string? Metric { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>A row of PlaySeatList.</summary>
public sealed class PlaySeatRow
{
    public long PlayID { get; set; }

    public long PlayerID { get; set; }

    public byte Seat { get; set; }

    public int? Score { get; set; }

    public bool IsWinner { get; set; }

    public string? Details { get; set; }
}

/// <summary>What PlaySave stores.</summary>
public sealed record PlayWrite(long? PlayId, long GameId, DateOnly PlayedOn, short? Minutes, bool? CoopWon, string? Metric, string? Notes, IReadOnlyList<SeatWrite> Seats);

/// <summary>One player at a play, as PlaySave reads it from JSON.</summary>
public sealed record SeatWrite(long PlayerID, byte Seat, int? Score, bool IsWinner, string? Details);
