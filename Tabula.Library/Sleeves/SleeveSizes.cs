using System.Globalization;

namespace Tabula.Library.Sleeves;

/// <summary>
/// The card sizes board games use, each with the sleeve that fits it. A group of cards on a game names one of these by
/// its key; the shopping list adds up the cards of every game per size.
/// </summary>
public static class SleeveSizes
{
    /// <summary>The key of a size nobody has measured yet ("por medir"): counted, never bought.</summary>
    public const string Unknown = "unknown";

    /// <summary>Every size, smallest first, then the one nobody has measured.</summary>
    public static readonly IReadOnlyList<SleeveSize> All =
    [
        new("mini-american", "Mini American", 41, 63, 43, 65),
        new("mini-euro", "Mini Euro", 44, 68, 46, 70),
        new("catan", "Catan (English)", 54, 80, 56, 82),
        new("standard-american", "Standard American", 56, 87, 58, 89),
        new("standard-usa", "Standard USA", 57, 89, 59, 91),
        new("euro", "Standard European", 59, 92, 61, 94),
        new("standard", "Standard", 63.5m, 88, 66, 91),
        new("square", "Square", 70, 70, 73, 73),
        new("7-wonders", "7 Wonders", 65, 100, 67, 103),
        new("tarot", "Tarot", 70, 120, 73, 122),
        new("large", "Large (Dune)", 101, 153, 104, 156),
        new(Unknown, "Por medir", 0, 0, 0, 0),
    ];

    /// <summary>
    /// Whether a key is one of the sizes.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>True when it is on the list.</returns>
    public static bool IsKnown(string? key) => key is not null && All.Any(s => string.Equals(s.Key, key, StringComparison.Ordinal));

    /// <summary>
    /// The size with a key (the unknown size for any other key).
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The size.</returns>
    public static SleeveSize Get(string? key) => All.FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.Ordinal)) ?? All[^1];

    /// <summary>
    /// How many packs to buy for a number of cards still without a sleeve, after what is already in the drawer.
    /// </summary>
    /// <param name="cardsWithout">Cards of that size still without a sleeve.</param>
    /// <param name="onHand">Loose sleeves of that size already in the drawer.</param>
    /// <param name="packSize">Sleeves in one pack (50, 60, 100…).</param>
    /// <returns>Packs to buy (0 when the drawer covers it).</returns>
    public static int PacksToBuy(int cardsWithout, int onHand, int packSize)
    {
        var missing = Math.Max(0, cardsWithout - Math.Max(0, onHand));
        var pack = Math.Max(1, packSize);
        return (missing + pack - 1) / pack;
    }
}

/// <summary>
/// A card size and the sleeve that fits it, in millimetres.
/// </summary>
/// <param name="Key">The stable key (stored with each group of cards).</param>
/// <param name="Name">The name sleeve makers use.</param>
/// <param name="CardWidth">Card width.</param>
/// <param name="CardHeight">Card height.</param>
/// <param name="SleeveWidth">Sleeve width.</param>
/// <param name="SleeveHeight">Sleeve height.</param>
public sealed record SleeveSize(string Key, string Name, decimal CardWidth, decimal CardHeight, decimal SleeveWidth, decimal SleeveHeight)
{
    /// <summary>Gets the card size as text ("63,5 × 88"), empty for the unknown size.</summary>
    public string CardText => CardWidth == 0 ? string.Empty : $"{Mm(CardWidth)} × {Mm(CardHeight)}";

    /// <summary>Gets the sleeve size as text ("66 × 91 mm"), empty for the unknown size.</summary>
    public string SleeveText => SleeveWidth == 0 ? string.Empty : $"{Mm(SleeveWidth)} × {Mm(SleeveHeight)} mm";

    private static string Mm(decimal value) => value.ToString("0.#", CultureInfo.GetCultureInfo("pt-PT"));
}
