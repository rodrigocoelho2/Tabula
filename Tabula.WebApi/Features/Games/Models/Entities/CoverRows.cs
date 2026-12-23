// Row classes: the property names say what they hold (summaries where they don't).
#pragma warning disable CS1591

namespace Tabula.WebApi.Features.Games.Models.Entities;

/// <summary>
/// The row of CoverGet: whether the account may see the picture, and the picture in the size asked (or the original
/// when that size isn't made yet; Exact says which).
/// </summary>
public sealed class CoverRow
{
    public bool Allowed { get; set; }

    public byte[]? Content { get; set; }

    public string? ContentType { get; set; }

    public bool Exact { get; set; }
}
