using Tabula.Library.Enums;

namespace Tabula.Library.Scoring;

/// <summary>
/// The score sheets: how a play of each game is counted at the end. Games with their own sheet (Catan, Splendor, Dune…)
/// add it up for you, category by category; any other game uses one of the three plain sheets (points, winner only,
/// cooperative).
/// </summary>
public static class ScoreSheets
{
    /// <summary>The plain points sheet: one number per player.</summary>
    public const string Points = "points";

    /// <summary>The plain sheet with only the winner.</summary>
    public const string Winner = "winner";

    /// <summary>The plain cooperative sheet: the table won or lost.</summary>
    public const string Coop = "coop";

    /// <summary>Every sheet, the plain ones first.</summary>
    public static readonly IReadOnlyList<ScoreSheet> All =
    [
        new(Points, "Pontos", ScoreStyle.Points, [new("points", "Pontos", "Os pontos no fim", 1)]),
        new(Winner, "Só o vencedor", ScoreStyle.WinnerOnly, []),
        new(Coop, "Cooperativo", ScoreStyle.Cooperative, []),
        new("catan", "Catan", ScoreStyle.Points,
        [
            new("settlements", "Aldeias", "1 ponto cada", 1),
            new("cities", "Cidades", "2 pontos cada", 2),
            new("road", "Estrada mais longa", "2 pontos", 2, Max: 1),
            new("army", "Maior exército", "2 pontos", 2, Max: 1),
            new("vp-cards", "Cartas de ponto de vitória", "1 ponto cada", 1),
        ],
        Note: "Ganha quem chega a 10 pontos no seu turno."),
        new("splendor", "Splendor", ScoreStyle.Points,
        [
            new("cards", "Prestígio das cartas", "A soma dos pontos nas cartas", 1),
            new("nobles", "Nobres", "3 pontos cada", 3, Max: 5),
        ],
        Note: "Desempate: quem comprou menos cartas de desenvolvimento."),
        new("splendor-marvel", "Splendor Marvel", ScoreStyle.Points,
        [
            new("points", "Pontos de infinito", "Os pontos no fim", 1),
        ]),
        new("splendor-duel", "Splendor Duel", ScoreStyle.Points,
        [
            new("prestige", "Prestígio", "Os pontos das cartas e dos reais", 1),
            new("crowns", "Coroas", "Contam à parte: 10 coroas também ganham", 0),
        ],
        Note: "Ganha quem chega a 20 de prestígio, 10 coroas ou 10 pontos de uma cor."),
        new("dune-uprising", "Dune: Imperium – Uprising", ScoreStyle.Points,
        [
            new("vp", "Pontos de vitória", "A posição na pista", 1),
            new("spice", "Especiaria", "Só para o desempate", 0),
        ],
        Note: "Desempate: especiaria, depois solari, água e tropas na guarnição."),
        new("covenant", "Covenant", ScoreStyle.Points,
        [
            new("glory", "Glória", "A pista de glória no fim", 1),
        ]),
        new("old-kings-crown", "The Old King's Crown", ScoreStyle.Points,
        [
            new("influence", "Influência", "A influência no fim", 1),
        ]),
        new("duel-for-cardia", "Duel for Cardia", ScoreStyle.Points,
        [
            new("rings", "Anéis", "Ganha quem chega a 5", 1, Max: 5),
        ]),
        new("regicide", "Regicide", ScoreStyle.Cooperative, [], MetricLabel: "Reis derrotados", MetricMax: 12),
        new("sky-team", "Sky Team", ScoreStyle.Cooperative, [], MetricLabel: "Aeroporto"),
        new("lairs", "Lairs", ScoreStyle.Points,
        [
            new("treasures-up", "Tesouros virados para cima", "A base mais os bónus (até 4 cartas)", 1),
            new("treasures-down", "Tesouros virados para baixo", "1 ponto cada", 1),
            new("monsters", "Monstros derrotados", "O 2.º vale 2 e o 3.º mais 4 (0, 2 ou 6)", 1),
            new("exit", "Saída do covil", "4 a quem sai primeiro, 2 ao outro", 1, Max: 4),
            new("other", "Outras pontuações", "Das expansões (as notas do mapa)", 1),
        ],
        Note: "Desempate: quem saiu primeiro do covil."),
        new("sagrada", "Sagrada", ScoreStyle.Points,
        [
            new("public", "Objetivos públicos", "A soma dos três", 1),
            new("private", "Objetivo privado", "A soma dos dados da tua cor", 1),
            new("favor", "Fichas de favor", "1 por ficha que sobrou", 1),
            new("empty", "Espaços vazios", "−1 por espaço sem dado", 1, Negative: true, Max: 20),
        ],
        Note: "Desempate: o objetivo privado."),
    ];

    /// <summary>
    /// Whether a key is one of the sheets.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>True when it is on the list.</returns>
    public static bool IsKnown(string? key) => key is not null && All.Any(s => string.Equals(s.Key, key, StringComparison.Ordinal));

    /// <summary>
    /// The sheet with a key, or the plain one for the kind of game.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="kind">The kind of game (picks the plain sheet when the key is unknown).</param>
    /// <returns>The sheet.</returns>
    public static ScoreSheet Get(string? key, GameKind kind = GameKind.Competitive) =>
        All.FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.Ordinal))
        ?? All.First(s => s.Key == (kind == GameKind.Cooperative ? Coop : Points));

    /// <summary>
    /// A player's total on a sheet: each category times its points, the negative ones taken away.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="values">The numbers typed, by category key (a missing category is 0).</param>
    /// <returns>The total.</returns>
    public static int Total(ScoreSheet sheet, IReadOnlyDictionary<string, int> values)
    {
        var total = 0;
        foreach (var category in sheet.Categories)
        {
            if (values.TryGetValue(category.Key, out var value))
            {
                total += (category.Negative ? -1 : 1) * category.Multiplier * value;
            }
        }

        return total;
    }
}

/// <summary>
/// How one game is counted at the end.
/// </summary>
/// <param name="Key">The stable key (stored on the game).</param>
/// <param name="Name">The sheet's name.</param>
/// <param name="Style">Points, winner only, or cooperative.</param>
/// <param name="Categories">The categories typed per player (points sheets).</param>
/// <param name="Note">How the game is won, or the tie-breaker.</param>
/// <param name="MetricLabel">For a cooperative game: the number kept with the result (empty: none).</param>
/// <param name="MetricMax">For a cooperative game: the highest that number can be (0: no limit).</param>
public sealed record ScoreSheet(
    string Key,
    string Name,
    ScoreStyle Style,
    IReadOnlyList<ScoreCategory> Categories,
    string? Note = null,
    string? MetricLabel = null,
    int MetricMax = 0);

/// <summary>
/// One line of a sheet: what is counted, and how many points each one is worth.
/// </summary>
/// <param name="Key">The stable key (stored with each player's numbers).</param>
/// <param name="Label">The name on the sheet.</param>
/// <param name="Hint">The small line under it.</param>
/// <param name="Multiplier">Points each one is worth (0: kept, but not added to the total).</param>
/// <param name="Negative">True when it takes points away.</param>
/// <param name="Max">The highest number (0: up to 999).</param>
public sealed record ScoreCategory(string Key, string Label, string Hint, int Multiplier, bool Negative = false, int Max = 0);
