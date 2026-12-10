namespace Tabula.Library.Enums;

/// <summary>
/// What an account may do.
/// </summary>
public enum UserRole
{
    /// <summary>A normal account.</summary>
    User,

    /// <summary>The first account: also manages the other accounts.</summary>
    Admin,
}

/// <summary>
/// Whether a game is on the shelf or still wanted.
/// </summary>
public enum GameStatus
{
    /// <summary>On the shelf.</summary>
    Owned = 1,

    /// <summary>On the wishlist.</summary>
    Wishlist = 2,
}

/// <summary>
/// How a game is won: against each other, or all together against the game.
/// </summary>
public enum GameKind
{
    /// <summary>Players against each other: one (or more) winners.</summary>
    Competitive = 1,

    /// <summary>Everyone together against the game: the table wins or loses.</summary>
    Cooperative = 2,
}

/// <summary>
/// How heavy a game is (rules, length of turns, how much there is to think about).
/// </summary>
public enum GameWeight
{
    /// <summary>Learned in minutes, played while chatting.</summary>
    Light = 1,

    /// <summary>A real evening's game, still friendly.</summary>
    Medium = 2,

    /// <summary>Long rules, long thinking.</summary>
    Heavy = 3,
}

/// <summary>
/// How a play is scored on its sheet.
/// </summary>
public enum ScoreStyle
{
    /// <summary>Points in categories, summed; the most points wins.</summary>
    Points = 1,

    /// <summary>No points: only who won.</summary>
    WinnerOnly = 2,

    /// <summary>Everyone against the game: won or lost, with an optional number (kings defeated, turns left…).</summary>
    Cooperative = 3,
}

/// <summary>
/// What the table feels like playing tonight (the picker's chips).
/// </summary>
public enum Mood
{
    /// <summary>Something light.</summary>
    Light = 1,

    /// <summary>Something to think about.</summary>
    Strategic = 2,

    /// <summary>All together.</summary>
    Cooperative = 3,

    /// <summary>One against one.</summary>
    HeadToHead = 4,
}
