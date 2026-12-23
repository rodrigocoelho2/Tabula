namespace Tabula.Sdk;

/// <summary>A game's picture as the WebApi keeps it.</summary>
/// <param name="Content">The bytes.</param>
/// <param name="ContentType">The type (image/jpeg, image/webp…).</param>
/// <param name="Exact">False when the smaller copy asked for isn't made yet and this is the original.</param>
public sealed record CoverPicture(byte[] Content, string ContentType, bool Exact);
