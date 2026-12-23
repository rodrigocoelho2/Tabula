using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tabula.Library.Enums;
using Tabula.Library.Validation;
using Tabula.Sdk.Models;

namespace Tabula.Sdk;

/// <summary>
/// Typed client of Tabula.WebApi. Method names follow the API operation ids ({Feature}{Operation}Async).
/// Register with <see cref="ServiceCollectionExtensions.AddTabulaClient"/>, which sets the base address and the x-api-key header.
/// </summary>
/// <param name="httpClient">The configured HttpClient.</param>
public sealed class TabulaClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    // ----- User -----

    /// <summary>How many accounts exist.</summary>
    /// <returns>The status.</returns>
    public Task<UserStatusDTO> UserStatusAsync() => GetAsync<UserStatusDTO>("user/status");

    /// <summary>Lists every account.</summary>
    /// <returns>The accounts.</returns>
    public Task<List<UserDTO>> UserListAsync() => GetAsync<List<UserDTO>>("user/list");

    /// <summary>Gets one account.</summary>
    /// <param name="identifier">The account id.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserGetAsync(string identifier) => GetAsync<UserDTO>($"user?identifier={Uri.EscapeDataString(identifier)}");

    /// <summary>Creates an account (the first one is an admin).</summary>
    /// <param name="item">User name and password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserCreateAsync(UserCreateRequest item) => PostAsync<UserDTO>("user", item);

    /// <summary>Checks a user name and password.</summary>
    /// <param name="item">User name and password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserSignInAsync(UserSignInRequest item) => PostAsync<UserDTO>("user/signin", item);

    /// <summary>Finds the account a Discord account is linked to (a <see cref="TabulaApiException"/> with 404 when none).</summary>
    /// <param name="item">The Discord account's id.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordSignInAsync(UserDiscordSignInRequest item) => PostAsync<UserDTO>("user/discord/signin", item);

    /// <summary>Creates an account that signs in with Discord (no password until one is set).</summary>
    /// <param name="item">The user name and the Discord account.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordCreateAsync(UserDiscordCreateRequest item) => PostAsync<UserDTO>("user/discord/create", item);

    /// <summary>Links a Discord account to an account, or unlinks it (no DiscordId).</summary>
    /// <param name="item">The account and the Discord account.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserDiscordLinkAsync(UserDiscordLinkRequest item) => PostAsync<UserDTO>("user/discord", item);

    /// <summary>Changes a password.</summary>
    /// <param name="item">The account, current and new password.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserPasswordAsync(UserPasswordRequest item) => PostAsync<UserDTO>("user/password", item);

    /// <summary>Deletes an account and its data.</summary>
    /// <param name="identifier">The account id.</param>
    /// <returns>A task that completes on success.</returns>
    public Task UserDeleteAsync(string identifier) => DeleteAsync($"user?identifier={Uri.EscapeDataString(identifier)}");

    /// <summary>Saves the colour theme an account picked.</summary>
    /// <param name="item">The account and the theme.</param>
    /// <returns>The account.</returns>
    public Task<UserDTO> UserAccentAsync(UserAccentRequest item) => PostAsync<UserDTO>("user/accent", item);

    // ----- Games -----

    /// <summary>Every game of an account.</summary>
    public Task<ShelfDTO> GameShelfAsync(string userId) => GetAsync<ShelfDTO>($"game/shelf?identifier={Uri.EscapeDataString(userId)}");

    /// <summary>One game.</summary>
    public Task<GameDTO> GameGetAsync(string userId, long id) =>
        GetAsync<GameDTO>($"game?identifier={Uri.EscapeDataString(userId)}&id={id.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>Adds or changes a game.</summary>
    public Task<GameDTO> GameSaveAsync(GameSaveRequest item) => PostAsync<GameDTO>("game", item);

    /// <summary>Adds starter games.</summary>
    public Task<GameStarterDTO> GameStarterAsync(GameStarterRequest item) => PostAsync<GameStarterDTO>("game/starter", item);

    /// <summary>Deletes a game with its plays.</summary>
    public Task<bool> GameDeleteAsync(GameDeleteRequest item) => PostAsync<bool>("game/delete", item);

    /// <summary>Replaces the cards of a game.</summary>
    public Task<GameDTO> GameCardsAsync(CardGroupsSaveRequest item) => PostAsync<GameDTO>("game/cards", item);

    /// <summary>The sleeves.</summary>
    public Task<SleevesDTO> GameSleevesAsync(string userId) => GetAsync<SleevesDTO>($"game/sleeves?identifier={Uri.EscapeDataString(userId)}");

    /// <summary>Sets the loose sleeves of one size.</summary>
    public Task<SleevesDTO> GameSleeveStockAsync(SleeveStockRequest item) => PostAsync<SleevesDTO>("game/sleeves/stock", item);

    /// <summary>Searches BoardGameGeek.</summary>
    public Task<BggSearchDTO> GameBggSearchAsync(string? query) => GetAsync<BggSearchDTO>($"game/bgg/search?q={Uri.EscapeDataString(query ?? string.Empty)}");

    /// <summary>Reads a BoardGameGeek game into the fields of a new game.</summary>
    public Task<GameSaveRequest> GameBggThingAsync(int id) => GetAsync<GameSaveRequest>($"game/bgg/thing?id={id.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>
    /// A game's picture, kept by the WebApi (downloaded once from its address): thumb, banner or original. Null when the
    /// account has no game with that picture or it couldn't be downloaded.
    /// </summary>
    public async Task<CoverPicture?> GameCoverAsync(string userId, string url, string size)
    {
        using var response = await httpClient.GetAsync($"game/cover?identifier={Uri.EscapeDataString(userId)}&url={Uri.EscapeDataString(url)}&size={Uri.EscapeDataString(size)}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        var exact = !response.Headers.TryGetValues("X-Tabula-Cover", out var values) || values.FirstOrDefault() != "original";
        return new CoverPicture(
            await response.Content.ReadAsByteArrayAsync(),
            response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream",
            exact);
    }

    /// <summary>Keeps the two smaller copies of a game's picture. False when they weren't kept.</summary>
    public async Task<bool> GameCoverSizesAsync(CoverSizesRequest item)
    {
        using var response = await httpClient.PostAsJsonAsync("game/cover/sizes", item, SerializerOptions);
        return response.IsSuccessStatusCode;
    }

    // ----- Plays -----

    /// <summary>Every play and player.</summary>
    public Task<HistoryDTO> PlayHistoryAsync(string userId) => GetAsync<HistoryDTO>($"play/history?identifier={Uri.EscapeDataString(userId)}");

    /// <summary>Adds or replaces a play.</summary>
    public Task<PlayDTO> PlaySaveAsync(PlaySaveRequest item) => PostAsync<PlayDTO>("play", item);

    /// <summary>Deletes a play.</summary>
    public Task<bool> PlayDeleteAsync(PlayDeleteRequest item) => PostAsync<bool>("play/delete", item);

    /// <summary>Adds or changes a player.</summary>
    public Task<PlayerDTO> PlayerSaveAsync(PlayerSaveRequest item) => PostAsync<PlayerDTO>("play/player", item);

    /// <summary>Deletes a player with no plays.</summary>
    public Task<bool> PlayerDeleteAsync(PlayerDeleteRequest item) => PostAsync<bool>("play/player/delete", item);

    /// <summary>The stats of a year (null: all time).</summary>
    public Task<StatsDTO> PlayStatsAsync(string userId, int? year) =>
        GetAsync<StatsDTO>($"play/stats?identifier={Uri.EscapeDataString(userId)}{(year is { } y ? "&year=" + y.ToString(CultureInfo.InvariantCulture) : string.Empty)}");

    /// <summary>What to play tonight.</summary>
    public Task<PickerDTO> PlayPickerAsync(PickerRequest item) => PostAsync<PickerDTO>("play/picker", item);

    // ----- Rules -----

    /// <summary>A game's rulebook and its questions.</summary>
    public Task<RulesThreadDTO> RulesThreadAsync(string userId, long gameId) =>
        GetAsync<RulesThreadDTO>($"rules?identifier={Uri.EscapeDataString(userId)}&gameId={gameId.ToString(CultureInfo.InvariantCulture)}");

    /// <summary>Asks a question about a game's rules.</summary>
    public Task<RuleQuestionDTO> RulesAskAsync(RuleAskRequest item) => PostAsync<RuleQuestionDTO>("rules/ask", item);

    /// <summary>Puts a rulebook PDF on a game.</summary>
    public Task<RulesThreadDTO> RulesUploadAsync(RulebookUploadRequest item) => PostAsync<RulesThreadDTO>("rules/rulebook", item);

    /// <summary>Takes the rulebook off a game.</summary>
    public Task<RulesThreadDTO> RulesDeleteAsync(RulebookDeleteRequest item) => PostAsync<RulesThreadDTO>("rules/rulebook/delete", item);

    /// <summary>The rulebook PDF itself (null when there is none).</summary>
    public async Task<byte[]?> RulesRulebookAsync(string userId, long gameId)
    {
        using var response = await httpClient.GetAsync($"rules/rulebook?identifier={Uri.EscapeDataString(userId)}&gameId={gameId.ToString(CultureInfo.InvariantCulture)}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await response.Content.ReadAsByteArrayAsync();
    }

    // ----- Health -----

    /// <summary>Whether the WebApi and its database answer, and whether the rules assistant and BoardGameGeek are on.</summary>
    /// <returns>The health.</returns>
    public Task<HealthDTO> HealthGetAsync() => GetAsync<HealthDTO>("health");

    private async Task<T> GetAsync<T>(string path)
    {
        using var response = await httpClient.GetAsync(path);
        return await ReadAsync<T>(response);
    }

    private async Task<T> PostAsync<T>(string path, object? body)
    {
        using var response = await httpClient.PostAsJsonAsync(path, body, SerializerOptions);
        return await ReadAsync<T>(response);
    }

    private async Task DeleteAsync(string path)
    {
        using var response = await httpClient.DeleteAsync(path);
        await EnsureSuccessAsync(response);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(SerializerOptions))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiValidationProblemDetails? problems = null;
        try
        {
            problems = await response.Content.ReadFromJsonAsync<ApiValidationProblemDetails>(SerializerOptions);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Not a problem body (an empty 401, an HTML error page).
        }

        throw new TabulaApiException(response.StatusCode, problems);
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
