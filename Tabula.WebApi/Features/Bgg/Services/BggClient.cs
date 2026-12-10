using System.Globalization;
using System.Net.Http.Headers;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.DTOs;

namespace Tabula.WebApi.Features.Bgg.Services;

/// <summary>
/// BoardGameGeek's XML API (v2): searching games by name and reading one to fill a game in. BGG asks every application
/// for a token (https://boardgamegeek.com/applications); without one (BGG_TOKEN) this is off and games come from the
/// starter shelf or are typed by hand.
/// </summary>
/// <param name="httpClientFactory">Makes the HTTP client.</param>
/// <param name="options">The token and address.</param>
internal sealed class BggClient(IHttpClientFactory httpClientFactory, IOptions<TabulaOptions> options)
{
    /// <summary>The name of the HTTP client.</summary>
    public const string HttpClientName = "bgg";

    /// <summary>Gets a value indicating whether BoardGameGeek is on.</summary>
    public bool Enabled => options.Value.HasBgg;

    /// <summary>
    /// Searches board games by name, the closest names first.
    /// </summary>
    /// <param name="query">The words.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>Up to 20 games.</returns>
    public async Task<List<BggHitDTO>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var document = await GetAsync("search?type=boardgame&query=" + Uri.EscapeDataString(query), cancellationToken);
        var hits = document.Root?.Elements("item")
            .Select(item => new BggHitDTO
            {
                Id = int.Parse(item.Attribute("id")?.Value ?? "0", CultureInfo.InvariantCulture),
                Name = item.Elements("name").FirstOrDefault()?.Attribute("value")?.Value ?? string.Empty,
                Year = IntOrNull(item.Element("yearpublished")),
            })
            .Where(static hit => hit.Id > 0 && hit.Name.Length > 0)
            .ToList() ?? [];

        // BGG lists in its own order: exact names, then names that start with the words, then the rest; newest first within each.
        return [.. hits
            .OrderBy(hit => string.Equals(hit.Name, query, StringComparison.OrdinalIgnoreCase) ? 0
                : hit.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase) ? 1 : 2)
            .ThenByDescending(static hit => hit.Year ?? 0)
            .Take(20)];
    }

    /// <summary>
    /// Reads one game and turns it into the fields of a new game.
    /// </summary>
    /// <param name="id">The BGG id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The game, or null when BGG doesn't know the id.</returns>
    public async Task<GameSaveRequest?> ThingAsync(int id, CancellationToken cancellationToken)
    {
        var document = await GetAsync("thing?stats=1&id=" + id.ToString(CultureInfo.InvariantCulture), cancellationToken);
        var item = document.Root?.Element("item");
        if (item is null)
        {
            return null;
        }

        var name = item.Elements("name").FirstOrDefault(n => n.Attribute("type")?.Value == "primary")?.Attribute("value")?.Value
                   ?? item.Elements("name").FirstOrDefault()?.Attribute("value")?.Value
                   ?? string.Empty;
        var links = item.Elements("link").ToList();
        var weight = decimal.TryParse(
            item.Element("statistics")?.Element("ratings")?.Element("averageweight")?.Attribute("value")?.Value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var w) ? w : 0m;
        var minPlayers = IntOrNull(item.Element("minplayers")) ?? 1;
        var maxPlayers = Math.Max(minPlayers, IntOrNull(item.Element("maxplayers")) ?? minPlayers);
        var minMinutes = IntOrNull(item.Element("minplaytime")) ?? IntOrNull(item.Element("playingtime")) ?? 30;
        var maxMinutes = Math.Max(minMinutes, IntOrNull(item.Element("maxplaytime")) ?? minMinutes);

        return new GameSaveRequest
        {
            Name = System.Net.WebUtility.HtmlDecode(name),
            Year = IntOrNull(item.Element("yearpublished")) is { } year and > 0 ? year : null,
            Designer = string.Join(", ", links.Where(l => l.Attribute("type")?.Value == "boardgamedesigner").Select(l => l.Attribute("value")?.Value).Take(3)),
            MinPlayers = Math.Clamp(minPlayers, 1, 20),
            MaxPlayers = Math.Clamp(maxPlayers, 1, 20),
            MinMinutes = Math.Clamp(minMinutes, 1, 999),
            MaxMinutes = Math.Clamp(maxMinutes, 1, 999),
            Weight = weight switch { 0m => GameWeight.Medium, < 2m => GameWeight.Light, < 3m => GameWeight.Medium, _ => GameWeight.Heavy },
            Kind = links.Any(l => l.Attribute("type")?.Value == "boardgamemechanic" && (l.Attribute("value")?.Value ?? string.Empty).Contains("Cooperative", StringComparison.OrdinalIgnoreCase))
                ? GameKind.Cooperative
                : GameKind.Competitive,
            BggId = id,
            ImageUrl = item.Element("image")?.Value.Trim() is { Length: > 0 } image ? image : item.Element("thumbnail")?.Value.Trim(),
        };
    }

    private async Task<XDocument> GetAsync(string path, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Get, settings.BggUrl.TrimEnd('/') + "/" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.BggToken.Trim());
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"BoardGameGeek respondeu {(int)response.StatusCode}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
    }

    private static int? IntOrNull(XElement? element) =>
        int.TryParse(element?.Attribute("value")?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
}
