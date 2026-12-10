using Tabula.Library.Enums;
using Tabula.Library.Scoring;
using Tabula.Library.Sleeves;

namespace Tabula.Library.Games;

/// <summary>
/// Games Tabula knows without BoardGameGeek: offered on an empty shelf ("start with these") and in Add game, already
/// filled in (players, length, weight, how the game is scored, the cards to sleeve). Everything stays editable on the
/// game's page. Card counts and sizes are only given where they're known; the rest is left for you to measure.
/// </summary>
public static class StarterShelf
{
    /// <summary>Every starter game, alphabetically.</summary>
    public static readonly IReadOnlyList<StarterGame> All =
    [
        new("catan", "Catan", 1995, "Klaus Teuber", 3, 4, 60, 120, GameWeight.Medium, GameKind.Competitive, "catan", "#A24B1F",
        [
            new("Cartas de recursos", "catan", 95),
            new("Cartas de desenvolvimento", "catan", 25),
        ]),
        new("covenant", "Covenant", 2025, "Germán P. Millán", 1, 4, 90, 120, GameWeight.Heavy, GameKind.Competitive, "covenant", "#5A4E8C", []),
        new("duel-for-cardia", "Duel for Cardia", 2025, "Mathieu Rivero, Faouzi Boughida", 2, 2, 15, 15, GameWeight.Light, GameKind.Competitive, "duel-for-cardia", "#8A4F9E",
        [
            new("Baralhos I (2 × 16)", SleeveSizes.Unknown, 32),
        ]),
        new("dune-uprising", "Dune: Imperium – Uprising", 2023, "Paul Dennen", 1, 6, 60, 120, GameWeight.Heavy, GameKind.Competitive, "dune-uprising", "#9C6B2F",
        [
            new("Cartas standard", "standard", 194),
            new("Cartas pequenas", "mini-euro", 65),
            new("Cartas grandes", "large", 9),
        ]),
        new("dune-war-for-arrakis", "Dune: War for Arrakis", 2024, "Marco Maggi, Francesco Nepitello", 1, 4, 120, 180, GameWeight.Heavy, GameKind.Competitive, ScoreSheets.Winner, "#7A3B2E", []),
        new("exploding-kittens", "Exploding Kittens", 2015, "Elan Lee, Matthew Inman, Shane Small", 2, 5, 15, 15, GameWeight.Light, GameKind.Competitive, ScoreSheets.Winner, "#B53A2E",
        [
            new("Cartas", "standard", 56),
        ]),
        new("lotr-fate-of-the-fellowship", "The Lord of the Rings: Fate of the Fellowship", 2025, "Matt Leacock", 1, 5, 60, 150, GameWeight.Medium, GameKind.Cooperative, ScoreSheets.Coop, "#7C6A2A",
        [
            new("Cartas de jogador", SleeveSizes.Unknown, 72),
            new("Cartas de sombra", SleeveSizes.Unknown, 50),
        ]),
        new("old-kings-crown", "The Old King's Crown", 2025, "Pablo Clark", 1, 4, 60, 120, GameWeight.Heavy, GameKind.Competitive, "old-kings-crown", "#6E5B2B", []),
        new("regicide", "Regicide", 2020, "Paul Abrahams, Luke Badger, Andy Richdale", 1, 4, 20, 40, GameWeight.Light, GameKind.Cooperative, "regicide", "#3B3F6B",
        [
            new("Baralho", "standard", 54),
        ]),
        new("sky-team", "Sky Team", 2023, "Luc Rémond", 2, 2, 15, 20, GameWeight.Light, GameKind.Cooperative, "sky-team", "#4F6FB8", []),
        new("splendor", "Splendor", 2014, "Marc André", 2, 4, 30, 30, GameWeight.Light, GameKind.Competitive, "splendor", "#2F6B8F",
        [
            new("Cartas de desenvolvimento (40 + 30 + 20)", "standard", 90),
        ]),
        new("splendor-duel", "Splendor Duel", 2022, "Marc André, Bruno Cathala", 2, 2, 30, 30, GameWeight.Medium, GameKind.Competitive, "splendor-duel", "#3F7F7A", []),
        new("splendor-marvel", "Splendor Marvel", 2020, "Marc André", 2, 4, 30, 45, GameWeight.Light, GameKind.Competitive, "splendor-marvel", "#9B3B4B", []),
        new("trio", "Trio", 2021, "Kaya Miyano", 3, 6, 15, 15, GameWeight.Light, GameKind.Competitive, ScoreSheets.Winner, "#2E7D8C", []),
    ];

    /// <summary>
    /// The starter game with a key, or null.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The game, or null.</returns>
    public static StarterGame? Get(string? key) => All.FirstOrDefault(g => string.Equals(g.Key, key, StringComparison.Ordinal));
}

/// <summary>
/// A game Tabula knows, filled in.
/// </summary>
/// <param name="Key">A stable key.</param>
/// <param name="Name">The name (English edition).</param>
/// <param name="Year">The year it came out.</param>
/// <param name="Designer">Who designed it.</param>
/// <param name="MinPlayers">Fewest players.</param>
/// <param name="MaxPlayers">Most players.</param>
/// <param name="MinMinutes">Shortest play, in minutes.</param>
/// <param name="MaxMinutes">Longest play, in minutes.</param>
/// <param name="Weight">How heavy it is.</param>
/// <param name="Kind">Competitive or cooperative.</param>
/// <param name="ScoreSheet">The key of its score sheet.</param>
/// <param name="Color">The colour of its tile (#RRGGBB).</param>
/// <param name="Cards">The cards to sleeve.</param>
public sealed record StarterGame(
    string Key,
    string Name,
    int Year,
    string Designer,
    int MinPlayers,
    int MaxPlayers,
    int MinMinutes,
    int MaxMinutes,
    GameWeight Weight,
    GameKind Kind,
    string ScoreSheet,
    string Color,
    IReadOnlyList<StarterCards> Cards);

/// <summary>
/// A group of cards of one size in a starter game.
/// </summary>
/// <param name="Label">What the cards are.</param>
/// <param name="SizeKey">The size (<see cref="SleeveSizes"/>).</param>
/// <param name="Count">How many.</param>
public sealed record StarterCards(string Label, string SizeKey, int Count);
