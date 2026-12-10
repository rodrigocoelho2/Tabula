using Microsoft.AspNetCore.Html;

namespace Tabula.Website.Helpers;

/// <summary>
/// The line icons (24×24, stroke = currentColor), round-ended. Shipped with the app.
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        ["home"] = "<path d=\"M3.5 11 12 4l8.5 7\"/><path d=\"M6 9.5V20h12V9.5\"/><path d=\"M10 20v-5h4v5\"/>",
        ["library"] = "<rect x=\"4\" y=\"4\" width=\"7\" height=\"7\"/><rect x=\"13\" y=\"4\" width=\"7\" height=\"7\"/><rect x=\"4\" y=\"13\" width=\"7\" height=\"7\"/><rect x=\"13\" y=\"13\" width=\"7\" height=\"7\"/>",
        ["discover"] = "<circle cx=\"11\" cy=\"11\" r=\"6.5\"/><path d=\"M16 16l4.5 4.5\"/>",
        ["friends"] = "<circle cx=\"9\" cy=\"8.5\" r=\"3.5\"/><path d=\"M3 20a6 6 0 0 1 12 0\"/><path d=\"M15.5 5.2a3.5 3.5 0 0 1 0 6.6M17.5 14.5A6 6 0 0 1 21 20\"/>",
        ["settings"] = "<circle cx=\"12\" cy=\"12\" r=\"3\"/><path d=\"M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1\"/>",
        ["search"] = "<circle cx=\"11\" cy=\"11\" r=\"6.5\"/><path d=\"M16 16l4 4\"/>",
        ["plus"] = "<path d=\"M12 5v14M5 12h14\"/>",
        ["check"] = "<path d=\"M5 12.5l4.5 4.5L19 7.5\"/>",
        ["x"] = "<path d=\"M6 6l12 12M18 6L6 18\"/>",
        ["grid"] = "<rect x=\"4\" y=\"4\" width=\"6.5\" height=\"6.5\" rx=\"1\"/><rect x=\"13.5\" y=\"4\" width=\"6.5\" height=\"6.5\" rx=\"1\"/><rect x=\"4\" y=\"13.5\" width=\"6.5\" height=\"6.5\" rx=\"1\"/><rect x=\"13.5\" y=\"13.5\" width=\"6.5\" height=\"6.5\" rx=\"1\"/>",
        ["list"] = "<path d=\"M9 6.5h11M9 12h11M9 17.5h11\"/><circle cx=\"5\" cy=\"6.5\" r=\"1\"/><circle cx=\"5\" cy=\"12\" r=\"1\"/><circle cx=\"5\" cy=\"17.5\" r=\"1\"/>",
        ["left"] = "<path d=\"M15 5l-7 7 7 7\"/>",
        ["right"] = "<path d=\"M9 5l7 7-7 7\"/>",
        ["arrow"] = "<path d=\"M5 12h14M13 6l6 6-6 6\"/>",
        ["chat"] = "<path d=\"M5 5.5h14a1.5 1.5 0 0 1 1.5 1.5v8a1.5 1.5 0 0 1-1.5 1.5h-7l-4.5 3.5v-3.5H5A1.5 1.5 0 0 1 3.5 15V7A1.5 1.5 0 0 1 5 5.5z\"/><path d=\"M9 11h.01M12 11h.01M15 11h.01\"/>",
        ["filter"] = "<path d=\"M4 6.5h16M7 12h10M10 17.5h4\"/>",
        ["play"] = "<path d=\"M8 5.5v13l10.5-6.5z\" fill=\"currentColor\" stroke=\"none\"/>",
        ["star"] = "<path d=\"M12 3.8l2.5 5.2 5.7.8-4.1 4 1 5.6L12 16.7l-5.1 2.7 1-5.6-4.1-4 5.7-.8z\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 7.5V12l3 2\"/>",
        ["pad"] = "<path d=\"M7 8h10a4 4 0 0 1 4 4v2.5a2.5 2.5 0 0 1-4.5 1.5L15 14H9l-1.5 2A2.5 2.5 0 0 1 3 14.5V12a4 4 0 0 1 4-4z\"/><path d=\"M8 10.5v3M6.5 12h3M15.5 11h.01M17.5 13h.01\"/>",
        ["trash"] = "<path d=\"M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13\"/>",
        ["logout"] = "<path d=\"M15 4h5v16h-5M10 16l-4-4 4-4M6 12h10\"/>",
        ["user"] = "<circle cx=\"12\" cy=\"8.5\" r=\"4\"/><path d=\"M4.5 20a7.5 7.5 0 0 1 15 0\"/>",
        ["user-plus"] = "<circle cx=\"10\" cy=\"8.5\" r=\"4\"/><path d=\"M3 20a7 7 0 0 1 13 -3.5\"/><path d=\"M19 13v6M16 16h6\"/>",
        ["lock"] = "<rect x=\"4.5\" y=\"10.5\" width=\"15\" height=\"10\"/><path d=\"M8 10.5V8a4 4 0 0 1 8 0v2.5\"/>",
        ["eye"] = "<path d=\"M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12Z\"/><circle cx=\"12\" cy=\"12\" r=\"3\"/>",
        ["key"] = "<circle cx=\"8\" cy=\"15\" r=\"4\"/><path d=\"M11 12l8-8M16 7l2 2M14 9l2 2\"/>",
        ["server"] = "<rect x=\"3.5\" y=\"4\" width=\"17\" height=\"7\"/><rect x=\"3.5\" y=\"13\" width=\"17\" height=\"7\"/><path d=\"M7.5 7.5h.01M7.5 16.5h.01\"/>",
        ["sparkle"] = "<path d=\"M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z\"/>",
        ["info"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M12 11v6M12 7.5v.5\"/>",
        ["image"] = "<rect x=\"3.5\" y=\"5\" width=\"17\" height=\"14\"/><circle cx=\"9\" cy=\"10\" r=\"1.6\"/><path d=\"M20.5 16l-5-5-8 8\"/>",
        ["heart"] = "<path d=\"M12 20s-7.5-4.6-7.5-10A4.5 4.5 0 0 1 12 7.3 4.5 4.5 0 0 1 19.5 10c0 5.4-7.5 10-7.5 10z\"/>",
        ["edit"] = "<path d=\"M4 20h4L19 9l-4-4L4 16z\"/><path d=\"M13.5 6.5l4 4\"/>",
        ["camera"] = "<path d=\"M4 8h3.5L9 5.5h6L16.5 8H20v11H4z\"/><circle cx=\"12\" cy=\"13.2\" r=\"3.4\"/>",
        ["pin"] = "<path d=\"M12 21s-6.5-6.2-6.5-11a6.5 6.5 0 0 1 13 0c0 4.8-6.5 11-6.5 11z\"/><circle cx=\"12\" cy=\"10\" r=\"2.3\"/>",
        ["calendar"] = "<rect x=\"4\" y=\"5.5\" width=\"16\" height=\"14.5\"/><path d=\"M4 10h16M8.5 3.5v4M15.5 3.5v4\"/>",
        ["trophy"] = "<path d=\"M7.5 4h9v5a4.5 4.5 0 0 1-9 0z\"/><path d=\"M7.5 6H4.5a3 3 0 0 0 3 4M16.5 6h3a3 3 0 0 1-3 4M12 13.5V17M8.5 20h7M9.5 17h5v3h-5z\"/>",
        ["crown"] = "<path d=\"M4 18h16M4.5 15.5 3.5 7l5 3.5L12 5l3.5 5.5 5-3.5-1 8.5z\"/>",
        ["flag"] = "<path d=\"M6 21V4M6 4.5h11l-2.5 4 2.5 4H6\"/>",
        ["hourglass"] = "<path d=\"M7 3.5h10M7 20.5h10M8 3.5c0 5 8 5 8 8.5s-8 3.5-8 8.5M16 3.5c0 5-8 5-8 8.5s8 3.5 8 8.5\"/>",
        ["thumb-down"] = "<path d=\"M8 4h9l2.5 8.5H14l1 4.5a2 2 0 0 1-3.6 1.5L8 13.5z\"/><path d=\"M4.5 4H8v9.5H4.5z\"/>",
        ["bolt"] = "<path d=\"M13 3 5.5 13.5H11L10 21l8.5-11H13z\"/>",
        ["badge"] = "<circle cx=\"12\" cy=\"9.5\" r=\"5.5\"/><path d=\"M8.8 14 7.5 21l4.5-2.4 4.5 2.4-1.3-7\"/>",
        ["bell"] = "<path d=\"M6 16.5V11a6 6 0 0 1 12 0v5.5l1.5 2h-15z\"/><path d=\"M10 20.5h4\"/>",
        ["tag"] = "<path d=\"M3.5 12.5V4h8.5l8.5 8.5-8.5 8.5z\"/><circle cx=\"8\" cy=\"8.5\" r=\"1.4\"/>",
        ["refresh"] = "<path d=\"M19.5 12a7.5 7.5 0 1 1-2.2-5.3M19.5 4v4.5H15\"/>",
        ["shelf"] = "<path d=\"M3.5 20.5h17M5 4h3.5v16.5H5zM10 6.5h3.5v14H10zM15.2 5.3l3.3-.9 3 15.6-3.3.9z\"/>",
        ["cart"] = "<rect x=\"5.5\" y=\"3\" width=\"13\" height=\"18\" rx=\"1.5\"/><rect x=\"8.5\" y=\"6\" width=\"7\" height=\"5.5\"/><path d=\"M8.5 17.5h1.5M11.25 17.5h1.5M14 17.5h1.5\"/>",
        ["barcode"] = "<path d=\"M4 7V4.5h3M17 4.5h3V7M20 17v2.5h-3M7 19.5H4V17M8 8v8M11 8v8M13.5 8v8M16 8v8\"/>",
        ["box"] = "<path d=\"M4 7.5 12 4l8 3.5v9L12 20l-8-3.5z\"/><path d=\"M4 7.5l8 3.5 8-3.5M12 11v9\"/>",
        ["book"] = "<path d=\"M5 4.5h10.5a3 3 0 0 1 3 3v12H8a3 3 0 0 1-3-3z\"/><path d=\"M5 16.5a3 3 0 0 1 3-3h10.5\"/>",
        ["chart"] = "<path d=\"M4 19.5h16M6.5 16l4-5 3.5 3 5-7\"/>",
        ["external"] = "<path d=\"M14 4.5h5.5V10M19.5 4.5 11 13M17 14v5.5H4.5V7H10\"/>",
        ["sort"] = "<path d=\"M7 4.5v15M4 16.5l3 3 3-3M17 19.5v-15M14 7.5l3-3 3 3\"/>",
        ["dice"] = "<rect x=\"4\" y=\"4\" width=\"16\" height=\"16\" rx=\"3.5\"/><circle cx=\"8.5\" cy=\"8.5\" r=\"1.1\" fill=\"currentColor\"/><circle cx=\"15.5\" cy=\"15.5\" r=\"1.1\" fill=\"currentColor\"/><circle cx=\"12\" cy=\"12\" r=\"1.1\" fill=\"currentColor\"/><circle cx=\"15.5\" cy=\"8.5\" r=\"1.1\" fill=\"currentColor\"/><circle cx=\"8.5\" cy=\"15.5\" r=\"1.1\" fill=\"currentColor\"/>",
        ["meeple"] = "<path d=\"M12 3.5a3 3 0 0 1 3 3c0 1-.5 1.8-1 2.3 3.2.6 6.5 1.8 6.5 3.7 0 1-1 1.4-2.3 1.4H16l1.8 5.6h-4.1L12 16.3l-1.7 3.2H6.2L8 13.9H5.8c-1.3 0-2.3-.4-2.3-1.4 0-1.9 3.3-3.1 6.5-3.7-.5-.5-1-1.3-1-2.3a3 3 0 0 1 3-3z\"/>",
        ["sleeve"] = "<rect x=\"7.5\" y=\"3.5\" width=\"12\" height=\"16\" rx=\"2\"/><path d=\"M4.5 7v12a2 2 0 0 0 2 2h9\"/>",
        ["stats"] = "<path d=\"M5 20v-8M12 20V5M19 20v-5\"/>",
        ["upload"] = "<path d=\"M12 15V4.5M7.5 9 12 4.5 16.5 9M4.5 15v4.5h15V15\"/>",
        ["pdf"] = "<path d=\"M6 3.5h8l4 4v13H6z\"/><path d=\"M14 3.5v4h4M9 13h6M9 16.5h4\"/>",
        ["moon"] = "<path d=\"M19.5 14.5A7.5 7.5 0 0 1 9.5 4.5a7.5 7.5 0 1 0 10 10z\"/>",
        ["players"] = "<circle cx=\"9\" cy=\"8.5\" r=\"3.5\"/><path d=\"M3 20a6 6 0 0 1 12 0\"/><path d=\"M15.5 5.2a3.5 3.5 0 0 1 0 6.6M17.5 14.5A6 6 0 0 1 21 20\"/>",
        ["swords"] = "<path d=\"M4 4l9 9M4 4h4M4 4v4M20 4l-9 9M20 4h-4M20 4v4M7 14l-3 3 3 3 3-3M17 14l3 3-3 3-3-3\"/>",
        ["handshake"] = "<path d=\"M3 11l4-4 4 2 3-2 7 5M21 12l-4 4-3-1-3 3-4-4M3 11l4 5\"/>",
        ["minus"] = "<path d=\"M5 12h14\"/>",
        ["shuffle"] = "<path d=\"M4 7h3c5 0 5 10 10 10h3M4 17h3c1.7 0 2.8-1.1 3.7-2.6M13.3 9.6C14.2 8.1 15.3 7 17 7h3M17.5 4.5 20 7l-2.5 2.5M17.5 14.5 20 17l-2.5 2.5\"/>",
        ["other"] = "<circle cx=\"12\" cy=\"12\" r=\"8\"/><path d=\"M9 12l2 2 4-4\"/>",
    };

    /// <summary>
    /// An icon.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <param name="cssClass">An extra class.</param>
    /// <returns>The SVG (decorative: hidden from screen readers).</returns>
    public static IHtmlContent Get(string name, string? cssClass = null) =>
        new HtmlString($"<svg class=\"ic{(cssClass is null ? string.Empty : " " + cssClass)}\" viewBox=\"0 0 24 24\" aria-hidden=\"true\">{(Paths.TryGetValue(name, out var path) ? path : Paths["other"])}</svg>");

    /// <summary>
    /// Tabula's mark: a square of four tiles, two lit and two dim, like the corner of a board.
    /// </summary>
    /// <param name="size">The size in pixels.</param>
    /// <returns>The SVG.</returns>
    public static IHtmlContent Logo(int size = 28) => new HtmlString(
        $"<svg class=\"logo-mark\" width=\"{size}\" height=\"{size}\" viewBox=\"0 0 28 28\" aria-hidden=\"true\">"
        + "<rect width=\"28\" height=\"28\" rx=\"8\" style=\"fill:var(--accent)\"/>"
        + "<rect x=\"6.5\" y=\"6.5\" width=\"6.5\" height=\"6.5\" rx=\"1.6\" fill=\"#10261F\"/>"
        + "<rect x=\"15\" y=\"6.5\" width=\"6.5\" height=\"6.5\" rx=\"1.6\" fill=\"#10261F\" fill-opacity=\".42\"/>"
        + "<rect x=\"6.5\" y=\"15\" width=\"6.5\" height=\"6.5\" rx=\"1.6\" fill=\"#10261F\" fill-opacity=\".42\"/>"
        + "<rect x=\"15\" y=\"15\" width=\"6.5\" height=\"6.5\" rx=\"1.6\" fill=\"#10261F\"/></svg>");
}
