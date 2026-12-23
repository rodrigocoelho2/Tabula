using Tabula.WebApi.Features.Games.Models.DTOs;
using Tabula.WebApi.Features.Games.Repositories;

namespace Tabula.WebApi.Features.Games.Services;

/// <summary>A picture to send: its bytes, its type, and whether it's the size that was asked for.</summary>
/// <param name="Content">The bytes.</param>
/// <param name="ContentType">The type (image/jpeg, image/webp…).</param>
/// <param name="Exact">False when the smaller copy isn't made yet and this is the original.</param>
internal sealed record CoverFile(byte[] Content, string ContentType, bool Exact);

/// <summary>
/// The games' pictures, kept on the server: the first time one is asked for it's downloaded from its address (usually
/// BoardGameGeek's image server) and kept, so it's never fetched from there again. The app then makes two smaller copies
/// from it in the browser (a thumb for the shelf, a banner for the game's page) and sends them here.
/// </summary>
internal interface ICoverService
{
    /// <summary>The picture at an address, in a size (thumb, banner, original).</summary>
    /// <param name="userId">The account (must have a game with that picture).</param>
    /// <param name="url">The picture's address, as the game has it.</param>
    /// <param name="size">thumb, banner or original.</param>
    /// <param name="cancellationToken">Cancels the download.</param>
    /// <returns>The picture, or null when there is none to send.</returns>
    Task<CoverFile?> GetAsync(string? userId, string? url, string? size, CancellationToken cancellationToken);

    /// <summary>Keeps the two smaller copies of a picture.</summary>
    /// <param name="item">The copies.</param>
    /// <returns>Whether they were kept.</returns>
    Task<bool> SaveSizesAsync(CoverSizesRequest item);
}

/// <inheritdoc cref="ICoverService" />
internal sealed class CoverService(ICoverRepository coverRepository, IHttpClientFactory httpClientFactory, ILogger<CoverService> logger) : ICoverService
{
    /// <summary>The name of the HTTP client that downloads pictures.</summary>
    public const string HttpClientName = "covers";

    private const int MaxOriginalBytes = 20 * 1024 * 1024;
    private const int MaxThumbBytes = 1024 * 1024;
    private const int MaxBannerBytes = 4 * 1024 * 1024;

    public async Task<CoverFile?> GetAsync(string? userId, string? url, string? size, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, out var user) || !IsAddress(url))
        {
            return null;
        }

        var sizeCode = size switch { "thumb" => (byte)1, "banner" => (byte)2, _ => (byte)0 };
        var row = await coverRepository.GetAsync(user, url!, sizeCode);
        if (!row.Allowed)
        {
            return null;
        }

        if (row.Content is { Length: > 0 } content)
        {
            return new CoverFile(content, row.ContentType ?? "application/octet-stream", row.Exact);
        }

        // Not kept yet: download it once, keep it, and send the original (the smaller copies come later).
        if (await DownloadAsync(url!, cancellationToken) is not { } downloaded)
        {
            return null;
        }

        await coverRepository.SaveAsync(url!, downloaded.Content, downloaded.ContentType);
        return downloaded with { Exact = sizeCode == 0 };
    }

    public async Task<bool> SaveSizesAsync(CoverSizesRequest item)
    {
        if (!Guid.TryParse(item.UserId, out var user) || !IsAddress(item.Url))
        {
            return false;
        }

        var thumb = Decode(item.Thumb, MaxThumbBytes);
        var banner = Decode(item.Banner, MaxBannerBytes);
        if (thumb is null || banner is null || ImageType(thumb) is not { } thumbType || ImageType(banner) is not { } bannerType)
        {
            return false;
        }

        return await coverRepository.SaveSizesAsync(user, item.Url, thumb, thumbType, banner, bannerType);
    }

    /// <summary>What kind of picture the bytes are, by their first bytes (null when they aren't one).</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The content type.</returns>
    internal static string? ImageType(ReadOnlySpan<byte> bytes) => bytes switch
    {
        [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
        [0x89, 0x50, 0x4E, 0x47, ..] => "image/png",
        [0x47, 0x49, 0x46, 0x38, ..] => "image/gif",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
        _ => null,
    };

    private static bool IsAddress(string? url) =>
        url is { Length: > 0 and <= 400 }
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private static byte[]? Decode(string? base64, int max)
    {
        if (string.IsNullOrEmpty(base64) || base64.Length > (max / 3 * 4) + 4)
        {
            return null;
        }

        try
        {
            return Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private async Task<CoverFile?> DownloadAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxOriginalBytes)
            {
                logger.LogWarning("Picture {Url} answered {Status}", url, (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxOriginalBytes)
                {
                    logger.LogWarning("Picture {Url} is over {Max} bytes", url, MaxOriginalBytes);
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }

            var bytes = buffer.ToArray();
            return ImageType(bytes) is { } type ? new CoverFile(bytes, type, true) : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            logger.LogWarning(exception, "Couldn't download the picture {Url}", url);
            return null;
        }
    }
}
