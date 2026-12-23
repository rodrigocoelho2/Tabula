namespace Tabula.Website.Helpers;

/// <summary>
/// The games' pictures go through the app, not straight to BoardGameGeek: the WebApi downloads each one once and keeps it,
/// and the browser keeps the smaller copies for a year (the address of a picture never changes what it shows).
/// </summary>
public static class Covers
{
    /// <summary>The sizes: thumb (shelf and tiles, about 480 px), banner (the game's page, about 1280 px), original.</summary>
    public static readonly string[] Sizes = ["thumb", "banner", "original"];

    /// <summary>
    /// The app's address of a game's picture, in a size. An address that isn't http(s) is left as it is.
    /// </summary>
    /// <param name="imageUrl">The picture's address, as the game has it.</param>
    /// <param name="size">thumb, banner or original.</param>
    /// <returns>The address to put in the img.</returns>
    public static string Src(string? imageUrl, string size = "thumb") =>
        IsRemote(imageUrl) ? $"/cover/{size}?u={Uri.EscapeDataString(imageUrl!)}" : imageUrl ?? string.Empty;

    /// <summary>Whether the address is one the app keeps a copy of (http or https).</summary>
    /// <param name="imageUrl">The picture's address.</param>
    /// <returns>True for http(s).</returns>
    public static bool IsRemote(string? imageUrl) =>
        Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
