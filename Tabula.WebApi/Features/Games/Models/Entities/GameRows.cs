// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Games.Models.Entities;

/// <summary>
/// A row of GameList / GameGet.
/// </summary>
public sealed class GameRow
{
    public long GameID { get; set; }

    public string Name { get; set; } = string.Empty;

    public byte Status { get; set; }

    public byte Kind { get; set; }

    public byte Weight { get; set; }

    public byte MinPlayers { get; set; }

    public byte MaxPlayers { get; set; }

    public short MinMinutes { get; set; }

    public short MaxMinutes { get; set; }

    public short? ReleaseYear { get; set; }

    public string? Designer { get; set; }

    public string ScoreSheet { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public int? BggID { get; set; }

    public string? ImageUrl { get; set; }

    public string? StarterKey { get; set; }

    public string? Notes { get; set; }

    public DateTime AddedAt { get; set; }

    public int PlayCount { get; set; }

    public DateTime? LastPlayedOn { get; set; }

    public bool HasRulebook { get; set; }

    public string? RulebookName { get; set; }
}

/// <summary>
/// A row of CardGroupList.
/// </summary>
public sealed class CardGroupRow
{
    public long CardGroupID { get; set; }

    public long GameID { get; set; }

    public string Label { get; set; } = string.Empty;

    public string SizeKey { get; set; } = string.Empty;

    public short CardCount { get; set; }

    public short Sleeved { get; set; }

    public short SortOrder { get; set; }
}

/// <summary>
/// A row of SleeveStockList.
/// </summary>
public sealed class SleeveStockRow
{
    public string SizeKey { get; set; } = string.Empty;

    public int OnHand { get; set; }

    public short PackSize { get; set; }
}

/// <summary>
/// What GameSave stores.
/// </summary>
public sealed record GameWrite(
    long? GameId,
    string Name,
    byte Status,
    byte Kind,
    byte Weight,
    byte MinPlayers,
    byte MaxPlayers,
    short MinMinutes,
    short MaxMinutes,
    short? ReleaseYear,
    string? Designer,
    string ScoreSheet,
    string Color,
    int? BggId,
    string? ImageUrl,
    string? StarterKey,
    string? Notes);

/// <summary>
/// One group of cards as CardGroupReplace reads it from JSON.
/// </summary>
public sealed record CardGroupWrite(string Label, string SizeKey, short CardCount, short Sleeved);
