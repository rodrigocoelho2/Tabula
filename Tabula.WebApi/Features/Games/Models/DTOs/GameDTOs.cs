// Contract and row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

using Tabula.Library.Enums;

namespace Tabula.WebApi.Features.Games.Models.DTOs;

/// <summary>A game on the shelf or the wishlist.</summary>
public sealed class GameDTO
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public GameStatus Status { get; set; }

    public GameKind Kind { get; set; }

    public GameWeight Weight { get; set; }

    public int MinPlayers { get; set; }

    public int MaxPlayers { get; set; }

    public int MinMinutes { get; set; }

    public int MaxMinutes { get; set; }

    public int? Year { get; set; }

    public string? Designer { get; set; }

    public string ScoreSheet { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public int? BggId { get; set; }

    public string? ImageUrl { get; set; }

    public string? StarterKey { get; set; }

    public string? Notes { get; set; }

    public DateTime AddedAt { get; set; }

    public int PlayCount { get; set; }

    public DateOnly? LastPlayedOn { get; set; }

    public bool HasRulebook { get; set; }

    public string? RulebookName { get; set; }

    public List<CardGroupDTO> Cards { get; set; } = [];
}

/// <summary>The cards of one size in a game.</summary>
public sealed class CardGroupDTO
{
    public long Id { get; set; }

    public string Label { get; set; } = string.Empty;

    public string SizeKey { get; set; } = string.Empty;

    public int Count { get; set; }

    public int Sleeved { get; set; }
}

/// <summary>Every game of an account.</summary>
public sealed class ShelfDTO
{
    public List<GameDTO> Games { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether BoardGameGeek search is on.</summary>
    public bool BggEnabled { get; set; }
}

/// <summary>Adds or changes a game.</summary>
public sealed class GameSaveRequest
{
    public string? UserId { get; set; }

    /// <summary>Gets or sets the game to change (null: a new game).</summary>
    public long? Id { get; set; }

    public string? Name { get; set; }

    public GameStatus Status { get; set; } = GameStatus.Owned;

    public GameKind Kind { get; set; } = GameKind.Competitive;

    public GameWeight Weight { get; set; } = GameWeight.Medium;

    public int MinPlayers { get; set; } = 2;

    public int MaxPlayers { get; set; } = 4;

    public int MinMinutes { get; set; } = 30;

    public int MaxMinutes { get; set; } = 60;

    public int? Year { get; set; }

    public string? Designer { get; set; }

    /// <summary>Gets or sets the score sheet key (empty: the plain one for the kind of game).</summary>
    public string? ScoreSheet { get; set; }

    /// <summary>Gets or sets the tile colour (#RRGGBB; empty: one picked from the name).</summary>
    public string? Color { get; set; }

    public int? BggId { get; set; }

    public string? ImageUrl { get; set; }

    public string? Notes { get; set; }

    /// <summary>Gets or sets the starter game it comes from (only on a new game).</summary>
    public string? StarterKey { get; set; }
}

/// <summary>Adds starter games (the ones already on the shelf are skipped).</summary>
public sealed class GameStarterRequest
{
    public string? UserId { get; set; }

    /// <summary>Gets or sets the keys of the starter games to add.</summary>
    public List<string> Keys { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether they go on the wishlist instead of the shelf.</summary>
    public bool Wishlist { get; set; }
}

/// <summary>How many starter games were added.</summary>
public sealed class GameStarterDTO
{
    public int Added { get; set; }

    public int Skipped { get; set; }
}

/// <summary>Deletes a game.</summary>
public sealed class GameDeleteRequest
{
    public string? UserId { get; set; }

    public long Id { get; set; }
}

/// <summary>Replaces the cards of a game.</summary>
public sealed class CardGroupsSaveRequest
{
    public string? UserId { get; set; }

    public long GameId { get; set; }

    public List<CardGroupInput> Groups { get; set; } = [];
}

/// <summary>One group of cards as typed.</summary>
public sealed class CardGroupInput
{
    public string? Label { get; set; }

    public string? SizeKey { get; set; }

    public int Count { get; set; }

    public int Sleeved { get; set; }
}

/// <summary>The sleeves: what every game needs, per size, and what to buy.</summary>
public sealed class SleevesDTO
{
    public List<SleeveSizeRowDTO> Sizes { get; set; } = [];

    public List<GameSleevesDTO> Games { get; set; } = [];

    /// <summary>Gets or sets the packs to buy, all sizes together.</summary>
    public int PacksToBuy { get; set; }

    /// <summary>Gets or sets the cards of a size nobody measured yet.</summary>
    public int Unmeasured { get; set; }

    /// <summary>Gets or sets how many owned games have every card sleeved.</summary>
    public int GamesDone { get; set; }

    /// <summary>Gets or sets how many owned games have cards typed in.</summary>
    public int GamesWithCards { get; set; }
}

/// <summary>One card size on the shopping list.</summary>
public sealed class SleeveSizeRowDTO
{
    public string SizeKey { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string CardText { get; set; } = string.Empty;

    public string SleeveText { get; set; } = string.Empty;

    public int Cards { get; set; }

    public int Sleeved { get; set; }

    public int Without { get; set; }

    public int OnHand { get; set; }

    public int PackSize { get; set; } = 100;

    public int PacksToBuy { get; set; }
}

/// <summary>One game's cards, for the list by game.</summary>
public sealed class GameSleevesDTO
{
    public long GameId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public GameStatus Status { get; set; }

    public int Cards { get; set; }

    public int Sleeved { get; set; }

    public int Unmeasured { get; set; }

    /// <summary>Gets or sets the sizes it uses ("Standard + Mini Euro").</summary>
    public string Sizes { get; set; } = string.Empty;
}

/// <summary>Sets the sleeves in the drawer for one size.</summary>
public sealed class SleeveStockRequest
{
    public string? UserId { get; set; }

    public string? SizeKey { get; set; }

    public int OnHand { get; set; }

    public int PackSize { get; set; } = 100;
}

/// <summary>A BoardGameGeek search.</summary>
public sealed class BggSearchDTO
{
    public List<BggHitDTO> Results { get; set; } = [];

    public string? Problem { get; set; }
}

/// <summary>One game found on BoardGameGeek.</summary>
public sealed class BggHitDTO
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int? Year { get; set; }
}
