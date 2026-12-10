using System.Globalization;
using Tabula.Library.Enums;

namespace Tabula.Website.Helpers;

/// <summary>
/// How numbers, days and games are written on the pages (European Portuguese).
/// </summary>
public static class Fmt
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    private static readonly HashSet<string> SmallWords = new(StringComparer.OrdinalIgnoreCase) { "of", "for", "the", "and", "de", "do", "da", "e", "o", "a" };

    /// <summary>A whole number with thousands separators ("1 234").</summary>
    public static string Count(decimal value) => value.ToString("#,0", Portuguese);

    /// <summary>"3 de dezembro de 2026".</summary>
    public static string LongDate(DateOnly date) => date.ToString("d 'de' MMMM 'de' yyyy", Portuguese);

    /// <summary>"Hoje", "Ontem", "Sábado" (this week), "2 dez" (this year), "2 dez 2025".</summary>
    public static string Day(DateOnly date)
    {
        var days = Clock.Today.DayNumber - date.DayNumber;
        return days switch
        {
            0 => "Hoje",
            1 => "Ontem",
            > 1 and < 7 => Capital(date.ToString("dddd", Portuguese).Replace("-feira", string.Empty, StringComparison.Ordinal)),
            _ => ShortDate(date),
        };
    }

    /// <summary>"2 dez" (this year) or "2 dez 2025".</summary>
    public static string ShortDate(DateOnly date) =>
        date.ToString(date.Year == Clock.Today.Year ? "d MMM" : "d MMM yyyy", Portuguese).Replace(".", string.Empty, StringComparison.Ordinal);

    /// <summary>The same, for a moment.</summary>
    public static string ShortDate(DateTimeOffset at) => ShortDate(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Clock.Zone).DateTime));

    /// <summary>"agora", "há 5 min", "há 3 h", "ontem", "há 4 dias", or the day.</summary>
    public static string Ago(DateTimeOffset at)
    {
        var span = DateTimeOffset.UtcNow - at;
        return span.TotalMinutes < 1 ? "agora"
            : span.TotalMinutes < 60 ? $"há {(int)span.TotalMinutes} min"
            : span.TotalHours < 24 ? $"há {(int)span.TotalHours} h"
            : span.TotalDays < 2 ? "ontem"
            : span.TotalDays < 7 ? $"há {(int)span.TotalDays} dias"
            : ShortDate(at);
    }

    /// <summary>"1 jogo", "3 jogos".</summary>
    public static string Plural(int count, string one, string many) => $"{count.ToString("#,0", Portuguese)} {(count == 1 ? one : many)}";

    /// <summary>"45 min", "1h50", "12 h".</summary>
    public static string Duration(int minutes) => minutes switch
    {
        < 60 => $"{minutes} min",
        < 600 => minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60}h{minutes % 60:00}",
        _ => $"{Math.Round(minutes / 60.0):0} h",
    };

    /// <summary>"30 min", "60–120 min".</summary>
    public static string Minutes(int min, int max) => min == max ? $"{min} min" : $"{min}–{max} min";

    /// <summary>"2 jogadores", "1–4 jogadores".</summary>
    public static string Players(int min, int max) => min == max ? Plural(min, "jogador", "jogadores") : $"{min}–{max} jogadores";

    /// <summary>"Leve", "Médio", "Pesado".</summary>
    public static string Weight(GameWeight weight) => weight switch
    {
        GameWeight.Light => "Leve",
        GameWeight.Heavy => "Pesado",
        _ => "Médio",
    };

    /// <summary>"Competitivo", "Cooperativo".</summary>
    public static string Kind(GameKind kind) => kind == GameKind.Cooperative ? "Cooperativo" : "Competitivo";

    /// <summary>The two letters on a game's tile ("Dune: Imperium – Uprising" → "DI", "Sky Team" → "ST", "Trio" → "TR").</summary>
    public static string Abbr(string? name)
    {
        var words = (name ?? string.Empty)
            .Replace("The ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Split([' ', ':', '–', '-', '\''], StringSplitOptions.RemoveEmptyEntries)
            .Where(static w => char.IsLetterOrDigit(w[0]) && w.Length > 1 && !SmallWords.Contains(w))
            .ToList();
        return words.Count switch
        {
            0 => "?",
            1 => words[0].Length == 1 ? words[0].ToUpperInvariant() : (char.ToUpperInvariant(words[0][0]) + words[0][1..2].ToUpperInvariant()),
            _ => string.Concat(char.ToUpperInvariant(words[0][0]), char.ToUpperInvariant(words[1][0])),
        };
    }

    /// <summary>A score with a minus sign that reads well ("−3").</summary>
    public static string Score(int? score) => score is { } s ? (s < 0 ? "−" + Math.Abs(s) : s.ToString(Portuguese)) : "—";

    /// <summary>The first letter of a name, for an avatar.</summary>
    public static string Initials(string? userName) =>
        string.IsNullOrEmpty(userName) ? "T" : userName[..1].ToUpperInvariant();

    /// <summary>A colour for an account's avatar, from its name.</summary>
    public static string AvatarColour(string? userName)
    {
        string[] palette = ["#2F6B5A", "#6B4A2F", "#3E3A6B", "#2E5B6B", "#6B2E45", "#5B5A2E", "#2E4A6B", "#6B3E2E"];
        var hash = 0;
        foreach (var c in (userName ?? string.Empty).ToLowerInvariant())
        {
            hash = unchecked((hash * 31) + c);
        }

        return palette[(int)((uint)hash % (uint)palette.Length)];
    }

    /// <summary>A text for an HTML attribute that holds a number (always with a dot).</summary>
    public static string Inv(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpper(text[0], Portuguese) + text[1..];
}
