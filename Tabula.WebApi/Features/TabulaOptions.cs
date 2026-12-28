namespace Tabula.WebApi.Features;

/// <summary>
/// Module options, bound from the "Tabula" configuration section (in Docker: Tabula__ApiKey, Tabula__AiApiKey…).
/// </summary>
public sealed class TabulaOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Tabula";

    /// <summary>The model used when none is set (the newest Claude Sonnet).</summary>
    public const string DefaultAiModel = "sonnet";

    /// <summary>Gets or sets the key the Website must send in the x-api-key header. Never commit a real value.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the key of the claude-cli container (its BRIDGE_KEY; the same key Kardia and Obol use).
    /// Empty: the rules assistant is off. Never commit a real value.
    /// </summary>
    public string AiApiKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the model (empty: <see cref="DefaultAiModel"/>).</summary>
    public string AiModel { get; set; } = string.Empty;

    /// <summary>Gets or sets the address of the claude-cli container (an OpenAI-style chat API that takes PDFs).</summary>
    public string AiBaseUrl { get; set; } = "http://claude-cli:8080/v1";

    /// <summary>
    /// Gets or sets the language the rules assistant answers in. Empty: the language the question was asked in.
    /// </summary>
    public string AiLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets who may use the AI: user names separated by commas. Empty: nobody, because
    /// the answers come from the owner's own Claude plan, which is for one person.
    /// </summary>
    public string AiOnlyFor { get; set; } = string.Empty;

    /// <summary>Whether an account may use the AI.</summary>
    /// <param name="userName">The account's user name.</param>
    /// <returns>True when it may.</returns>
    public bool AiAllows(string? userName)
    {
        var names = (AiOnlyFor ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return names.Contains((userName ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets or sets a BoardGameGeek application token (https://boardgamegeek.com/applications), for searching BGG and
    /// filling a game in from it (players, length, weight, picture). Empty: games come from the starter shelf or by hand.
    /// Never commit a real value.
    /// </summary>
    public string BggToken { get; set; } = string.Empty;

    /// <summary>Gets or sets the BoardGameGeek XML API address.</summary>
    public string BggUrl { get; set; } = "https://boardgamegeek.com/xmlapi2/";

    /// <summary>Gets or sets the largest rulebook accepted, in megabytes.</summary>
    public int RulebookMaxMegabytes { get; set; } = 40;

    /// <summary>Gets or sets the time zone the days are counted in (today, this year).</summary>
    public string TimeZone { get; set; } = "Europe/Lisbon";

    /// <summary>Gets a value indicating whether the rules assistant is on.</summary>
    public bool HasAi => !string.IsNullOrWhiteSpace(AiApiKey);

    /// <summary>Gets a value indicating whether BoardGameGeek is on.</summary>
    public bool HasBgg => !string.IsNullOrWhiteSpace(BggToken);

    /// <summary>Gets the model in use.</summary>
    public string Model => string.IsNullOrWhiteSpace(AiModel) ? DefaultAiModel : AiModel.Trim();
}
