using Tabula.Library.Enums;
using Tabula.Library.Games;
using Tabula.Library.Scoring;
using Tabula.Sdk.Models;

namespace Tabula.Website.Model;

/// <summary>
/// The parts of the app (the tab that is lit).
/// </summary>
public enum AppSection
{
    Home,

    Games,

    Plays,

    Stats,

    Sleeves,

    Rules,

    Tonight,

    Settings,
}

/// <summary>
/// What every page of the app has: who is signed in, the lit tab, a notice or a problem to show.
/// </summary>
public class AppPageModel
{
    public const string ProductName = "Tabula";

    public const string CurrentVersion = "v1.0";

    public string UserName { get; set; } = string.Empty;

    public string MyId { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }

    public AppSection Section { get; set; }

    public string? Unavailable { get; set; }

    public string? Notice { get; set; }

    public string? Problem { get; set; }
}

/// <summary>The public page (signed out, or /about).</summary>
public sealed class LandingModel
{
    public bool SignedIn { get; set; }

    public bool CanCreateAccount { get; set; }
}

/// <summary>Home.</summary>
public sealed class HomePageModel : AppPageModel
{
    public StatsDTO Stats { get; set; } = new();

    public ShelfDTO Shelf { get; set; } = new();

    /// <summary>Gets the starter games not on the shelf yet (offered while the shelf is empty).</summary>
    public List<StarterGame> Starters => [.. StarterShelf.All];
}

/// <summary>The shelf and the wishlist.</summary>
public sealed class GamesPageModel : AppPageModel
{
    public ShelfDTO Shelf { get; set; } = new();

    public bool Wishlist { get; set; }

    public string Sort { get; set; } = "name";

    public string? Query { get; set; }

    public List<GameDTO> InTab => [.. Shelf.Games.Where(g => g.Status == (Wishlist ? GameStatus.Wishlist : GameStatus.Owned))];

    public List<GameDTO> Shown
    {
        get
        {
            IEnumerable<GameDTO> games = InTab;
            if (!string.IsNullOrWhiteSpace(Query))
            {
                var words = Query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                games = games.Where(g => words.All(w => g.Name.Contains(w, StringComparison.CurrentCultureIgnoreCase)
                                                        || (g.Designer?.Contains(w, StringComparison.CurrentCultureIgnoreCase) ?? false)));
            }

            return Sort switch
            {
                "plays" => [.. games.OrderByDescending(static g => g.PlayCount).ThenBy(static g => g.Name)],
                "recent" => [.. games.OrderByDescending(static g => g.LastPlayedOn ?? DateOnly.MinValue).ThenBy(static g => g.Name)],
                "added" => [.. games.OrderByDescending(static g => g.AddedAt)],
                "length" => [.. games.OrderBy(static g => g.MinMinutes).ThenBy(static g => g.Name)],
                _ => [.. games.OrderBy(static g => g.Name.StartsWith("The ", StringComparison.Ordinal) ? g.Name[4..] : g.Name, StringComparer.CurrentCultureIgnoreCase)],
            };
        }
    }
}

/// <summary>One game.</summary>
public sealed class GamePageModel : AppPageModel
{
    public GameDTO Game { get; set; } = new();

    public List<PlayDTO> Plays { get; set; } = [];

    public ScoreSheet Sheet => ScoreSheets.Get(Game.ScoreSheet, Game.Kind);

    public bool AiEnabled { get; set; }
}

/// <summary>A game's rulebook, read in the app.</summary>
public sealed class RulebookPageModel : AppPageModel
{
    public GameDTO Game { get; set; } = new();

    /// <summary>Gets or sets the page to open at (1 when none was asked for).</summary>
    public int Page { get; set; } = 1;

    public bool AiEnabled { get; set; }
}

/// <summary>Adding a game (starter shelf, BoardGameGeek, by hand) or changing one.</summary>
public sealed class GameFormPageModel : AppPageModel
{
    public GameSaveRequest Form { get; set; } = new();

    public bool IsNew => Form.Id is null;

    public bool BggEnabled { get; set; }

    /// <summary>Gets or sets the names (and starter keys) already on the shelf or wishlist.</summary>
    public HashSet<string> Have { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets which way of adding is shown first ("starter", "bgg", "manual").</summary>
    public string Tab { get; set; } = "starter";
}

/// <summary>Every play.</summary>
public sealed class PlaysPageModel : AppPageModel
{
    public HistoryDTO History { get; set; } = new();

    public long? GameId { get; set; }

    public List<PlayDTO> Shown => GameId is { } id ? [.. History.Plays.Where(p => p.GameId == id)] : History.Plays;
}

/// <summary>Logging (or changing) a play, with the game's score sheet.</summary>
public sealed class PlayFormPageModel : AppPageModel
{
    public ShelfDTO Shelf { get; set; } = new();

    public List<PlayerDTO> Players { get; set; } = [];

    public GameDTO? Game { get; set; }

    public PlayDTO? Editing { get; set; }

    public ScoreSheet? Sheet => Game is null ? null : ScoreSheets.Get(Game.ScoreSheet, Game.Kind);
}

/// <summary>The stats.</summary>
public sealed class StatsPageModel : AppPageModel
{
    public StatsDTO Stats { get; set; } = new();

    /// <summary>Gets or sets the tab: "me", "rivals", "games".</summary>
    public string Tab { get; set; } = "rivals";
}

/// <summary>"What do we play tonight?"</summary>
public sealed class TonightPageModel : AppPageModel
{
    public PickerRequest Request { get; set; } = new();

    public PickerDTO Picks { get; set; } = new();
}

/// <summary>The sleeves.</summary>
public sealed class SleevesPageModel : AppPageModel
{
    public SleevesDTO Sleeves { get; set; } = new();
}

/// <summary>The rules assistant.</summary>
public sealed class RulesPageModel : AppPageModel
{
    public ShelfDTO Shelf { get; set; } = new();

    public RulesThreadDTO? Thread { get; set; }

    public bool AiEnabled { get; set; }

    public int MaxMegabytes { get; set; } = 40;
}

/// <summary>Settings.</summary>
public sealed class SettingsPageModel : AppPageModel
{
    public string UserId { get; set; } = string.Empty;

    public bool HasPassword { get; set; }

    public bool DiscordEnabled { get; set; }

    public bool DiscordLinked { get; set; }

    public string? DiscordName { get; set; }

    public string? DiscordNote { get; set; }

    public HealthDTO Health { get; set; } = new();

    public List<UserDTO> Users { get; set; } = [];

    public List<PlayerDTO> Players { get; set; } = [];
}
