namespace Tabula.Library.Enums;

/// <summary>
/// Keys of the user-facing messages. Use with <c>nameof(TranslationKeys.X)</c>, never a magic string.
/// </summary>
public enum TranslationKeys
{
    /// <summary>Generic title of a validation failure.</summary>
    ValidationProblems,

    /// <summary>A required field is empty.</summary>
    RequiredField,

    /// <summary>Another record already uses the value.</summary>
    AlreadyExists,

    /// <summary>The record does not exist.</summary>
    NoRecordsFound,

    /// <summary>A user name with characters or a length that is not allowed.</summary>
    UserNameInvalid,

    /// <summary>A password shorter than the minimum.</summary>
    PasswordTooShort,

    /// <summary>A password longer than the maximum.</summary>
    PasswordTooLong,

    /// <summary>Wrong user name or password (never says which).</summary>
    WrongCredentials,

    /// <summary>The current password typed to change it is wrong.</summary>
    WrongCurrentPassword,

    /// <summary>The last admin can't be deleted.</summary>
    LastAdmin,

    /// <summary>A number outside its range.</summary>
    OutOfRange,

    /// <summary>A text longer than allowed.</summary>
    TooLong,

    /// <summary>A colour theme that doesn't exist.</summary>
    AccentUnknown,

    /// <summary>No account is linked to that Discord account.</summary>
    DiscordNotLinked,

    /// <summary>That Discord account is linked to another account.</summary>
    DiscordTaken,

    /// <summary>Not a Discord account id.</summary>
    DiscordInvalid,

    /// <summary>Discord can't be unlinked from an account without a password.</summary>
    DiscordNeedsPassword,

    /// <summary>The game isn't in the account's collection.</summary>
    GameNotFound,

    /// <summary>The player isn't one of the account's players.</summary>
    PlayerNotFound,

    /// <summary>The play isn't in the account's history.</summary>
    PlayNotFound,

    /// <summary>A play needs at least one player.</summary>
    PlayNeedsPlayers,

    /// <summary>The same player twice in one play.</summary>
    PlayerTwice,

    /// <summary>A date in the future.</summary>
    DayInFuture,

    /// <summary>A sleeve size that isn't on the list.</summary>
    SleeveSizeUnknown,

    /// <summary>A score sheet that doesn't exist.</summary>
    ScoreSheetUnknown,

    /// <summary>A colour that isn't #RRGGBB.</summary>
    ColorInvalid,

    /// <summary>The rulebook isn't a PDF, or is too big.</summary>
    RulebookInvalid,

    /// <summary>No rulebook uploaded for that game.</summary>
    RulebookMissing,

    /// <summary>The AI isn't configured (or not for this account).</summary>
    AiOff,

    /// <summary>The AI provider can't be reached or refused.</summary>
    AiUnreachable,

    /// <summary>BoardGameGeek isn't configured (no token).</summary>
    BggOff,

    /// <summary>BoardGameGeek can't be reached or refused.</summary>
    BggUnreachable,

    /// <summary>The player is in plays, so it can't be deleted.</summary>
    PlayerInUse,
}
