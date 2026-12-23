using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tabula.Library.Enums;
using Tabula.Library.Games;
using Tabula.Sdk;
using Tabula.Sdk.Models;
using Tabula.Website.Helpers;
using Tabula.Website.Model;
using Tabula.Website.Security;

namespace Tabula.Website.Controllers;

/// <summary>
/// Home (signed in) or the public page (signed out).
/// </summary>
/// <param name="apiClient">The API client.</param>
/// <param name="options">The sign-in settings.</param>
public sealed class HomeController(TabulaClient apiClient, IOptions<WebsiteOptions> options) : WebsiteBaseController(apiClient)
{
    /// <summary>Signed in: home. Signed out: the public page.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/")]
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return View("Landing", new LandingModel { CanCreateAccount = options.Value.AllowRegistration });
        }

        var page = Shell(new HomePageModel(), AppSection.Home);
        return await ScreenAsync("Index", page, async p =>
        {
            p.Stats = await Api.PlayStatsAsync(UserId, Clock.Today.Year);
            p.Shelf = await Api.GameShelfAsync(UserId);
        });
    }

    /// <summary>The public page, also when signed in.</summary>
    /// <returns>The view.</returns>
    [HttpGet("/about")]
    [AllowAnonymous]
    public IActionResult Landing() => View("Landing", new LandingModel
    {
        SignedIn = User.Identity?.IsAuthenticated == true,
        CanCreateAccount = options.Value.AllowRegistration,
    });
}

/// <summary>
/// The shelf, a game, adding and changing games, their cards.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class GamesController(TabulaClient apiClient) : WebsiteBaseController(apiClient)
{
    private static readonly string[] Sorts = ["name", "plays", "recent", "added", "length"];

    /// <summary>The shelf.</summary>
    [HttpGet("/games")]
    public Task<IActionResult> Index(string? sort, string? q) => ListAsync(false, sort, q);

    /// <summary>The wishlist.</summary>
    [HttpGet("/wishlist")]
    public Task<IActionResult> Wishlist(string? sort, string? q) => ListAsync(true, sort, q);

    /// <summary>One game.</summary>
    [HttpGet("/games/{id:long}")]
    public async Task<IActionResult> Game(long id)
    {
        var page = Shell(new GamePageModel(), AppSection.Games);
        try
        {
            page.Game = await Api.GameGetAsync(UserId, id);
            page.Plays = [.. (await Api.PlayHistoryAsync(UserId)).Plays.Where(p => p.GameId == id)];
            page.AiEnabled = (await Api.HealthGetAsync()).AiEnabled;
        }
        catch (TabulaApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            TempData["problem"] = "Esse jogo já não está na tua coleção.";
            return LocalRedirect("/games");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            page.Unavailable = exception is TabulaApiException api ? api.Message : ApiUnavailableMessage;
            return View("~/Views/Shared/Unavailable.cshtml", page);
        }

        return View("Game", page);
    }

    /// <summary>A game's rulebook, read in the app (at a page, with ?page=N).</summary>
    [HttpGet("/games/{id:long}/rulebook")]
    public async Task<IActionResult> Rulebook(long id, int? page)
    {
        var model = Shell(new RulebookPageModel { Page = Math.Max(page ?? 1, 1) }, AppSection.Games);
        try
        {
            model.Game = await Api.GameGetAsync(UserId, id);
            if (!model.Game.HasRulebook)
            {
                TempData["problem"] = $"{model.Game.Name} ainda não tem livro de regras. Carrega o PDF aqui.";
                return LocalRedirect($"/rules?game={id}");
            }

            model.AiEnabled = (await Api.HealthGetAsync()).AiEnabled;
        }
        catch (TabulaApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            TempData["problem"] = "Esse jogo já não está na tua coleção.";
            return LocalRedirect("/games");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            model.Unavailable = exception is TabulaApiException api ? api.Message : ApiUnavailableMessage;
            return View("~/Views/Shared/Unavailable.cshtml", model);
        }

        return View("Rulebook", model);
    }

    /// <summary>Adding a game: the starter shelf, BoardGameGeek, or by hand (a BGG game or a starter game fills the form in).</summary>
    [HttpGet("/games/add")]
    public async Task<IActionResult> Add(string? tab, int? bgg, string? starter, bool wishlist = false)
    {
        var page = Shell(new GameFormPageModel { Tab = tab is "bgg" or "manual" ? tab : "starter" }, AppSection.Games);
        return await ScreenAsync("Form", page, async p =>
        {
            var shelf = await Api.GameShelfAsync(UserId);
            p.BggEnabled = shelf.BggEnabled;
            p.Have = [.. shelf.Games.Select(static g => g.Name), .. shelf.Games.Where(static g => g.StarterKey is not null).Select(static g => g.StarterKey!)];
            p.Form = new GameSaveRequest { Status = wishlist ? GameStatus.Wishlist : GameStatus.Owned };
            if (bgg is { } id)
            {
                p.Form = await Api.GameBggThingAsync(id);
                p.Form.Status = wishlist ? GameStatus.Wishlist : GameStatus.Owned;
                p.Tab = "manual";
            }
            else if (StarterShelf.Get(starter) is { } game)
            {
                p.Form = new GameSaveRequest
                {
                    Name = game.Name, Kind = game.Kind, Weight = game.Weight, MinPlayers = game.MinPlayers, MaxPlayers = game.MaxPlayers,
                    MinMinutes = game.MinMinutes, MaxMinutes = game.MaxMinutes, Year = game.Year, Designer = game.Designer,
                    ScoreSheet = game.ScoreSheet, Color = game.Color, StarterKey = game.Key, Status = wishlist ? GameStatus.Wishlist : GameStatus.Owned,
                };
                p.Tab = "manual";
            }
        });
    }

    /// <summary>Changing a game.</summary>
    [HttpGet("/games/{id:long}/edit")]
    public async Task<IActionResult> Edit(long id)
    {
        var page = Shell(new GameFormPageModel { Tab = "manual" }, AppSection.Games);
        return await ScreenAsync("Form", page, async p =>
        {
            var game = await Api.GameGetAsync(UserId, id);
            p.Form = new GameSaveRequest
            {
                Id = game.Id, Name = game.Name, Status = game.Status, Kind = game.Kind, Weight = game.Weight,
                MinPlayers = game.MinPlayers, MaxPlayers = game.MaxPlayers, MinMinutes = game.MinMinutes, MaxMinutes = game.MaxMinutes,
                Year = game.Year, Designer = game.Designer, ScoreSheet = game.ScoreSheet, Color = game.Color, BggId = game.BggId,
                ImageUrl = game.ImageUrl, Notes = game.Notes,
            };
        });
    }

    /// <summary>Saves a game from the form.</summary>
    [HttpPost("/games")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromForm] GameSaveRequest form)
    {
        form.UserId = UserId;
        try
        {
            var game = await Api.GameSaveAsync(form);
            TempData["notice"] = form.Id is null ? $"{game.Name} está na {(game.Status == GameStatus.Wishlist ? "wishlist" : "prateleira")}." : "Guardado.";
            return LocalRedirect($"/games/{game.Id}");
        }
        catch (TabulaApiException exception)
        {
            TempData["problem"] = string.Join(" ", exception.ToValidationErrors().Select(static e => e.Message));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            TempData["problem"] = ApiUnavailableMessage;
        }

        return LocalRedirect(form.Id is { } id ? $"/games/{id}/edit" : "/games/add?tab=manual");
    }

    /// <summary>Adds the starter games ticked.</summary>
    [HttpPost("/games/starter")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Starter([FromForm] List<string> keys, [FromForm] bool wishlist = false)
    {
        try
        {
            var result = await Api.GameStarterAsync(new GameStarterRequest { UserId = UserId, Keys = keys, Wishlist = wishlist });
            TempData["notice"] = result.Added == 0
                ? "Esses jogos já estavam na prateleira."
                : $"{Fmt.Plural(result.Added, "jogo adicionado", "jogos adicionados")}.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            TempData["problem"] = exception is TabulaApiException api ? api.Message : ApiUnavailableMessage;
        }

        return LocalRedirect(wishlist ? "/wishlist" : "/games");
    }

    /// <summary>Deletes a game with its plays.</summary>
    [HttpPost("/games/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(long id) =>
        FormAsync(() => Api.GameDeleteAsync(new GameDeleteRequest { UserId = UserId, Id = id }), "Jogo apagado, com as partidas dele.", "/games");

    /// <summary>Saves the cards of a game (from the cards editor).</summary>
    [HttpPost("/games/{id:long}/cards")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cards(long id, [FromBody] List<CardGroupInput> groups) =>
        Json(await CallAsync(() => Api.GameCardsAsync(new CardGroupsSaveRequest { UserId = UserId, GameId = id, Groups = groups })));

    /// <summary>Searches BoardGameGeek (as you type).</summary>
    /// <summary>
    /// A game's picture, through the app (the WebApi downloaded it once and keeps it). The browser keeps it for a year,
    /// unless it's the original standing in for a smaller copy that isn't made yet.
    /// </summary>
    [HttpGet("/cover/{size}")]
    public async Task<IActionResult> Cover(string size, string? u)
    {
        if (!Covers.Sizes.Contains(size) || !Covers.IsRemote(u))
        {
            return NotFound();
        }

        try
        {
            if (await Api.GameCoverAsync(UserId, u!, size) is not { } picture)
            {
                Response.Headers.CacheControl = "no-store";
                return NotFound();
            }

            Response.Headers.CacheControl = picture.Exact ? "private, max-age=31536000, immutable" : "private, no-cache";
            if (!picture.Exact)
            {
                // The page reads this to make the smaller copies (wwwroot/js/app.js, "Games' pictures").
                Response.Headers["Server-Timing"] = "cover;desc=\"original\"";
            }

            return File(picture.Content, picture.ContentType);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            Response.Headers.CacheControl = "no-store";
            return StatusCode(503);
        }
    }

    /// <summary>Keeps the two smaller copies of a picture, made by the page from the original.</summary>
    [HttpPost("/cover/sizes")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8_000_000)]
    public async Task<IActionResult> CoverSizes([FromBody] CoverSizesInput input)
    {
        try
        {
            return await Api.GameCoverSizesAsync(new CoverSizesRequest
            {
                UserId = UserId,
                Url = input.Url,
                Thumb = input.Thumb,
                ThumbType = input.ThumbType,
                Banner = input.Banner,
                BannerType = input.BannerType,
            }) ? NoContent() : BadRequest();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            return StatusCode(503);
        }
    }

    [HttpGet("/games/bgg")]
    public async Task<IActionResult> Bgg(string? q) => Json(await CallAsync(() => Api.GameBggSearchAsync(q)));

    private async Task<IActionResult> ListAsync(bool wishlist, string? sort, string? q)
    {
        var page = Shell(
            new GamesPageModel
            {
                Wishlist = wishlist,
                Sort = sort is not null && Sorts.Contains(sort) ? sort : "name",
                Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            },
            AppSection.Games);
        return await ScreenAsync("~/Views/Games/Index.cshtml", page, async p => p.Shelf = await Api.GameShelfAsync(UserId));
    }
}

/// <summary>
/// The plays: the list, logging one with its score sheet, deleting.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class PlaysController(TabulaClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>Every play (or one game's).</summary>
    [HttpGet("/plays")]
    public async Task<IActionResult> Index(long? game)
    {
        var page = Shell(new PlaysPageModel { GameId = game }, AppSection.Plays);
        return await ScreenAsync("Index", page, async p => p.History = await Api.PlayHistoryAsync(UserId));
    }

    /// <summary>Logging a play: pick the game, then its sheet.</summary>
    [HttpGet("/plays/new")]
    public async Task<IActionResult> New(long? game)
    {
        var page = Shell(new PlayFormPageModel(), AppSection.Plays);
        return await ScreenAsync("Form", page, async p =>
        {
            p.Shelf = await Api.GameShelfAsync(UserId);
            p.Players = (await Api.PlayHistoryAsync(UserId)).Players;
            p.Game = game is { } id ? p.Shelf.Games.FirstOrDefault(g => g.Id == id) : null;
        });
    }

    /// <summary>Changing a play.</summary>
    [HttpGet("/plays/{id:long}/edit")]
    public async Task<IActionResult> Edit(long id)
    {
        var page = Shell(new PlayFormPageModel(), AppSection.Plays);
        return await ScreenAsync("Form", page, async p =>
        {
            var history = await Api.PlayHistoryAsync(UserId);
            p.Shelf = await Api.GameShelfAsync(UserId);
            p.Players = history.Players;
            p.Editing = history.Plays.FirstOrDefault(play => play.Id == id);
            p.Game = p.Editing is null ? null : p.Shelf.Games.FirstOrDefault(g => g.Id == p.Editing.GameId);
        });
    }

    /// <summary>Saves a play (from the score sheet).</summary>
    [HttpPost("/plays")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromBody] PlaySaveRequest play)
    {
        play.UserId = UserId;
        var result = await CallAsync(() => Api.PlaySaveAsync(play));
        if (result.IsValid)
        {
            TempData["notice"] = play.Id is null ? "Partida registada." : "Partida guardada.";
        }

        return Json(result);
    }

    /// <summary>Adds a player on the spot (from the score sheet).</summary>
    [HttpPost("/players")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPlayer([FromBody] PlayerSaveRequest player)
    {
        player.UserId = UserId;
        player.Id = null;
        player.IsMe = false;
        return Json(await CallAsync(() => Api.PlayerSaveAsync(player)));
    }

    /// <summary>Deletes a play.</summary>
    [HttpPost("/plays/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(long id, [FromForm] string? back) =>
        FormAsync(() => Api.PlayDeleteAsync(new PlayDeleteRequest { UserId = UserId, Id = id }), "Partida apagada.", Url.IsLocalUrl(back) ? back! : "/plays");
}

/// <summary>
/// The stats.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class StatsController(TabulaClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The stats of a year ("all": all time).</summary>
    [HttpGet("/stats")]
    public async Task<IActionResult> Index(string? year, string? tab)
    {
        int? y = year == "all" ? null : int.TryParse(year, out var parsed) && parsed is > 1900 and < 3000 ? parsed : Clock.Today.Year;
        var page = Shell(new StatsPageModel { Tab = tab is "me" or "games" ? tab : "rivals" }, AppSection.Stats);
        return await ScreenAsync("Index", page, async p => p.Stats = await Api.PlayStatsAsync(UserId, y));
    }
}

/// <summary>
/// "What do we play tonight?"
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class TonightController(TabulaClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>The picker, with the picks for the chips chosen.</summary>
    [HttpGet("/tonight")]
    public async Task<IActionResult> Index(int players = 2, int time = 0, [FromQuery] List<Mood>? mood = null)
    {
        var request = new PickerRequest { UserId = UserId, Players = Math.Clamp(players, 1, 5), Time = Math.Clamp(time, 0, 3), Moods = mood ?? [] };
        var page = Shell(new TonightPageModel { Request = request }, AppSection.Tonight);
        return await ScreenAsync("Index", page, async p => p.Picks = await Api.PlayPickerAsync(request));
    }
}

/// <summary>
/// The sleeves.
/// </summary>
/// <param name="apiClient">The API client.</param>
public sealed class SleevesController(TabulaClient apiClient) : WebsiteBaseController(apiClient)
{
    /// <summary>Per size and per game, and what to buy.</summary>
    [HttpGet("/sleeves")]
    public async Task<IActionResult> Index()
    {
        var page = Shell(new SleevesPageModel(), AppSection.Sleeves);
        return await ScreenAsync("Index", page, async p => p.Sleeves = await Api.GameSleevesAsync(UserId));
    }

    /// <summary>Sets the loose sleeves of one size.</summary>
    [HttpPost("/sleeves/stock")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Stock([FromForm] string? sizeKey, [FromForm] int onHand, [FromForm] int packSize) =>
        FormAsync(
            () => Api.GameSleeveStockAsync(new SleeveStockRequest { UserId = UserId, SizeKey = sizeKey, OnHand = onHand, PackSize = packSize }),
            "Gaveta atualizada.",
            "/sleeves#sizes");
}

/// <summary>
/// The rules assistant.
/// </summary>
/// <param name="apiClient">The API client.</param>
/// <param name="options">The website settings (the rulebook size limit).</param>
public sealed class RulesController(TabulaClient apiClient, IOptions<WebsiteOptions> options) : WebsiteBaseController(apiClient)
{
    /// <summary>The games with their rulebooks, and one game's questions.</summary>
    [HttpGet("/rules")]
    public async Task<IActionResult> Index(long? game)
    {
        var page = Shell(new RulesPageModel { MaxMegabytes = options.Value.RulebookMaxMegabytes }, AppSection.Rules);
        return await ScreenAsync("Index", page, async p =>
        {
            p.Shelf = await Api.GameShelfAsync(UserId);
            p.AiEnabled = (await Api.HealthGetAsync()).AiEnabled;
            var pick = game ?? p.Shelf.Games.Where(static g => g.HasRulebook).OrderByDescending(static g => g.LastPlayedOn ?? DateOnly.MinValue).Select(static g => (long?)g.Id).FirstOrDefault();
            if (pick is { } id && p.Shelf.Games.Any(g => g.Id == id))
            {
                p.Thread = await Api.RulesThreadAsync(UserId, id);
            }
        });
    }

    /// <summary>Asks a question.</summary>
    [HttpPost("/rules/ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask([FromBody] RuleAskRequest item)
    {
        item.UserId = UserId;
        return Json(await CallAsync(() => Api.RulesAskAsync(item)));
    }

    /// <summary>Puts a rulebook PDF on a game.</summary>
    [HttpPost("/rules/rulebook")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(220_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 220_000_000)]
    public async Task<IActionResult> Upload([FromForm] long gameId, IFormFile? file)
    {
        var back = $"/rules?game={gameId}";
        var limit = Math.Clamp(options.Value.RulebookMaxMegabytes, 1, 200);
        if (file is null || file.Length == 0)
        {
            TempData["problem"] = "Escolhe o PDF do livro de regras.";
            return LocalRedirect(back);
        }

        if (file.Length > limit * 1024L * 1024L)
        {
            TempData["problem"] = $"O livro de regras tem de ser um PDF até {limit} MB.";
            return LocalRedirect(back);
        }

        using var memory = new MemoryStream();
        await file.CopyToAsync(memory);
        return await FormAsync(
            () => Api.RulesUploadAsync(new RulebookUploadRequest { UserId = UserId, GameId = gameId, FileName = file.FileName, Content = memory.ToArray() }),
            "Livro de regras carregado. Já podes perguntar.",
            back);
    }

    /// <summary>Takes the rulebook off a game.</summary>
    [HttpPost("/rules/rulebook/delete")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteRulebook([FromForm] long gameId) =>
        FormAsync(() => Api.RulesDeleteAsync(new RulebookDeleteRequest { UserId = UserId, GameId = gameId }), "Livro de regras retirado.", $"/rules?game={gameId}");

    /// <summary>Opens the rulebook PDF (at a page, with #page=N).</summary>
    [HttpGet("/rules/{gameId:long}/rulebook.pdf")]
    public async Task<IActionResult> Rulebook(long gameId)
    {
        try
        {
            return await Api.RulesRulebookAsync(UserId, gameId) is { } pdf ? File(pdf, "application/pdf") : NotFound();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            return StatusCode(503);
        }
    }
}

/// <summary>
/// Settings: the account, the people you play with, colour, Discord, password, the engine and, for the admin, the accounts.
/// </summary>
/// <param name="apiClient">The API client.</param>
/// <param name="options">The sign-in settings.</param>
public sealed class SettingsController(TabulaClient apiClient, IOptions<WebsiteOptions> options) : WebsiteBaseController(apiClient)
{
    /// <summary>The settings.</summary>
    [HttpGet("/settings")]
    public async Task<IActionResult> Index(string? discord = null)
    {
        var page = Shell(new SettingsPageModel { UserId = UserId, DiscordEnabled = options.Value.DiscordEnabled, DiscordNote = discord }, AppSection.Settings);
        return await ScreenAsync("Index", page, async p =>
        {
            var me = await Api.UserGetAsync(UserId);
            p.HasPassword = me.HasPassword;
            p.DiscordLinked = me.DiscordLinked;
            p.DiscordName = me.DiscordName;
            p.Health = await Api.HealthGetAsync();
            p.Players = (await Api.PlayHistoryAsync(UserId)).Players;
            if (p.IsAdmin)
            {
                p.Users = await Api.UserListAsync();
            }
        });
    }

    /// <summary>Adds or changes a player.</summary>
    [HttpPost("/settings/players")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Player([FromForm] long? id, [FromForm] string? name, [FromForm] string? color, [FromForm] bool isMe = false) =>
        FormAsync(
            () => Api.PlayerSaveAsync(new PlayerSaveRequest { UserId = UserId, Id = id, Name = name, Color = color, IsMe = isMe }),
            id is null ? "Jogador adicionado." : "Jogador guardado.",
            "/settings#players");

    /// <summary>Deletes a player with no plays.</summary>
    [HttpPost("/settings/players/{id:long}/delete")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeletePlayer(long id) =>
        FormAsync(() => Api.PlayerDeleteAsync(new PlayerDeleteRequest { UserId = UserId, Id = id }), "Jogador apagado.", "/settings#players");

    /// <summary>Starts linking Discord.</summary>
    [HttpPost("/settings/discord")]
    [ValidateAntiForgeryToken]
    public IActionResult DiscordLink()
    {
        if (!options.Value.DiscordEnabled)
        {
            return NotFound();
        }

        var properties = new AuthenticationProperties { RedirectUri = "/sign-in/discord/done" };
        properties.Items[DiscordAuthentication.ModeKey] = "link";
        return Challenge(properties, DiscordAuthentication.Scheme);
    }

    /// <summary>Unlinks Discord.</summary>
    [HttpPost("/settings/discord/unlink")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DiscordUnlink()
    {
        try
        {
            await Api.UserDiscordLinkAsync(new UserDiscordLinkRequest { Id = UserId });
        }
        catch (TabulaApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            return Redirect("/settings?discord=needs-password#discord");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or TabulaApiException)
        {
            return Redirect("/settings?discord=failed#discord");
        }

        return Redirect("/settings?discord=unlinked#discord");
    }

    /// <summary>Changes the colour.</summary>
    [HttpPost("/settings/accent")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accent([FromBody] AccentForm form)
    {
        var result = await CallAsync(() => Api.UserAccentAsync(new UserAccentRequest { Id = UserId, Accent = form.Accent }));
        if (result.IsValid && result.Data is { } user)
        {
            await TabulaAuthentication.RefreshAsync(HttpContext, user);
        }

        return Json(result);
    }

    /// <summary>Changes the password.</summary>
    [HttpPost("/settings/password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password([FromForm] string? currentPassword, [FromForm] string? newPassword, [FromForm] string? confirmPassword)
    {
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
        {
            TempData["problem"] = "As duas palavras-passe novas são diferentes.";
            return LocalRedirect("/settings");
        }

        return await FormAsync(
            async () =>
            {
                var user = await Api.UserPasswordAsync(new UserPasswordRequest { Id = UserId, CurrentPassword = currentPassword, NewPassword = newPassword });
                await TabulaAuthentication.SignInAsync(HttpContext, user, remember: true, rememberDays: options.Value.RememberDays);
            },
            "Palavra-passe alterada. Os outros dispositivos saíram da conta.",
            "/settings");
    }

    /// <summary>Deletes another account (admin).</summary>
    [HttpPost("/settings/delete-user")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> DeleteUser([FromForm] string? id) =>
        id == UserId
            ? Task.FromResult<IActionResult>(LocalRedirect("/settings"))
            : FormAsync(() => Api.UserDeleteAsync(id ?? string.Empty), "Conta apagada.", "/settings");
}

/// <summary>The colour picked in Settings.</summary>
public sealed class AccentForm
{
    public string? Accent { get; set; }
}
