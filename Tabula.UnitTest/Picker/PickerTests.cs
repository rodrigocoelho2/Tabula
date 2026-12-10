using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Plays.Models.DTOs;
using Tabula.WebApi.Features.Plays.Services;

namespace Tabula.UnitTest.Picker;

/// <summary>
/// Tonight's pick: only games that take this many players and fit the time, the mood moves them up or down, and games
/// that waited longer come first.
/// </summary>
public sealed class PickerTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

    private static GameRow Game(long id, string name, int min, int max, int minMinutes, int maxMinutes, GameWeight weight, GameKind kind = GameKind.Competitive) => new()
    {
        GameID = id, Name = name, MinPlayers = (byte)min, MaxPlayers = (byte)max, MinMinutes = (short)minMinutes, MaxMinutes = (short)maxMinutes,
        Weight = (byte)weight, Kind = (byte)kind, Status = (byte)GameStatus.Owned, Color = "#2F6B8F", ScoreSheet = "points",
    };

    private static readonly List<GameRow> Shelf =
    [
        Game(1, "Splendor Duel", 2, 2, 30, 30, GameWeight.Medium),
        Game(2, "Sky Team", 2, 2, 15, 20, GameWeight.Light, GameKind.Cooperative),
        Game(3, "Dune: Imperium – Uprising", 1, 6, 60, 120, GameWeight.Heavy),
        Game(4, "Catan", 3, 4, 60, 120, GameWeight.Medium),
        Game(5, "Trio", 3, 6, 15, 15, GameWeight.Light),
    ];

    [Fact]
    public void OnlyGamesForThisManyPlayers()
    {
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, new Dictionary<long, DateOnly>(), new PickerRequest { Players = 2 }, Today);
        Assert.Equal(["Dune: Imperium – Uprising", "Sky Team", "Splendor Duel"], picks.Picks.Select(static p => p.Name).Order());
        Assert.Equal(5, picks.Considered);
    }

    [Fact]
    public void FivePlusMeansFiveOrMore()
    {
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, new Dictionary<long, DateOnly>(), new PickerRequest { Players = 5 }, Today);
        Assert.Equal(["Dune: Imperium – Uprising", "Trio"], picks.Picks.Select(static p => p.Name).Order());
    }

    [Fact]
    public void ShortTime_LeavesTheLongGamesOut()
    {
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, new Dictionary<long, DateOnly>(), new PickerRequest { Players = 2, Time = 1 }, Today);
        Assert.DoesNotContain(picks.Picks, p => p.Name.StartsWith("Dune", StringComparison.Ordinal));
    }

    [Fact]
    public void Cooperative_PutsTheCooperativeGameFirst()
    {
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, new Dictionary<long, DateOnly>(), new PickerRequest { Players = 2, Moods = [Mood.Cooperative] }, Today);
        Assert.Equal("Sky Team", picks.Picks[0].Name);
        Assert.Contains("ooperativo", picks.Picks[0].Why);
    }

    [Fact]
    public void AGameWaitingLonger_GoesUp()
    {
        var last = new Dictionary<long, DateOnly> { [1] = Today.AddDays(-1), [2] = Today.AddDays(-90) };
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, last, new PickerRequest { Players = 2, Time = 1 }, Today);
        Assert.Equal("Sky Team", picks.Picks[0].Name);
        Assert.Contains("90 dias", picks.Picks[0].Why);
        Assert.Contains("ontem", picks.Picks.Single(p => p.Name == "Splendor Duel").Why);
    }

    [Fact]
    public void MatchStaysBetween5And99()
    {
        var picks = global::Tabula.WebApi.Features.Plays.Services.Picker.Pick(Shelf, new Dictionary<long, DateOnly>(),
            new PickerRequest { Players = 2, Moods = [Mood.Light, Mood.Strategic, Mood.Cooperative, Mood.HeadToHead] }, Today);
        Assert.All(picks.Picks, p => Assert.InRange(p.Match, 5, 99));
    }
}
