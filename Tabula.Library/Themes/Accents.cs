namespace Tabula.Library.Themes;

/// <summary>
/// The colour themes an account can pick in Settings. The WebApi only saves these keys; the Website puts the key on
/// the page (<c>&lt;html data-accent&gt;</c>) and app.css holds the colours.
/// </summary>
public static class Accents
{
    /// <summary>The default (no key saved).</summary>
    public const string Default = "amber";

    /// <summary>Every theme: its key, its name and its main colour (for the swatch), in the order offered.</summary>
    public static readonly IReadOnlyList<Accent> All =
    [
        new("amber", "Açafrão", "#F2B33D"),
        new("mint", "Menta", "#8FD9A8"),
        new("coral", "Coral", "#F08A7E"),
        new("iris", "Íris", "#B4A7F5"),
        new("sky", "Céu", "#7FC8F8"),
        new("lime", "Lima", "#C6E37A"),
        new("rose", "Rosa", "#F5A7D3"),
        new("ember", "Brasa", "#FB923C"),
    ];

    /// <summary>Whether a key is a theme.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when it is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? key) => key is not null && All.Any(a => string.Equals(a.Key, key, StringComparison.Ordinal));

    /// <summary>The key to use for what was saved (unknown or missing: the default).</summary>
    /// <param name="key">What was saved.</param>
    /// <returns>A known key.</returns>
    public static string Normalize(string? key) => IsKnown(key) ? key! : Default;
}

/// <summary>A colour theme.</summary>
/// <param name="Key">What's saved and put on the page.</param>
/// <param name="Name">What Settings shows.</param>
/// <param name="Color">The main colour.</param>
public sealed record Accent(string Key, string Name, string Color);
