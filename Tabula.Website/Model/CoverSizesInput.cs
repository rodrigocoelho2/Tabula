namespace Tabula.Website.Model;

/// <summary>What the page sends after making the smaller copies of a picture (base64 and type of each).</summary>
public sealed class CoverSizesInput
{
    /// <summary>Gets or sets the picture's address, as the game has it.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Gets or sets the thumb (about 480 px), base64.</summary>
    public string Thumb { get; set; } = string.Empty;

    /// <summary>Gets or sets the thumb's type.</summary>
    public string ThumbType { get; set; } = string.Empty;

    /// <summary>Gets or sets the banner (about 1280 px), base64.</summary>
    public string Banner { get; set; } = string.Empty;

    /// <summary>Gets or sets the banner's type.</summary>
    public string BannerType { get; set; } = string.Empty;
}
