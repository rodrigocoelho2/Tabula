using System.Net;
using Microsoft.AspNetCore.Html;

namespace Tabula.Website.Helpers;

/// <summary>
/// An account's avatar: its initial on its own colour.
/// </summary>
public static class Avatars
{
    /// <summary>
    /// An avatar.
    /// </summary>
    /// <param name="userName">The user name (initial and colour).</param>
    /// <param name="cssClass">Extra classes (big…).</param>
    /// <returns>The HTML (decorative: hidden from screen readers, the name is always next to it).</returns>
    public static IHtmlContent Get(string? userName, string? cssClass = null)
    {
        var css = cssClass is null ? "avatar" : "avatar " + cssClass;
        return new HtmlString(
            $"<span class=\"{WebUtility.HtmlEncode(css)}\" style=\"--av:{Fmt.AvatarColour(userName)}\" aria-hidden=\"true\">"
            + $"{WebUtility.HtmlEncode(Fmt.Initials(userName))}</span>");
    }
}
