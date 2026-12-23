// Contract classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Games.Models.DTOs;

/// <summary>
/// The two smaller copies of a game's picture, made by the app from the original: Thumb (about 480 px, for the shelf and
/// the tiles) and Banner (about 1280 px, for the game's page). Base64, with their content types.
/// </summary>
public sealed class CoverSizesRequest
{
    public string UserId { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string Thumb { get; set; } = string.Empty;

    public string ThumbType { get; set; } = string.Empty;

    public string Banner { get; set; } = string.Empty;

    public string BannerType { get; set; } = string.Empty;
}
