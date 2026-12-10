using Tabula.Library.Enums;
using Tabula.Library.Scoring;
using Tabula.WebApi.Features.Plays.Models.DTOs;
using Tabula.WebApi.Features.Plays.Services;

namespace Tabula.UnitTest.Scoring;

/// <summary>
/// The sheets add up, negatives take away, the highest total wins unless someone was marked, and a cooperative play is
/// won or lost by the whole table.
/// </summary>
public sealed class ScoreTests
{
    [Fact]
    public void Catan_AddsCitiesTwice()
    {
        var sheet = ScoreSheets.Get("catan");
        var total = ScoreSheets.Total(sheet, new Dictionary<string, int> { ["settlements"] = 2, ["cities"] = 3, ["road"] = 1, ["vp-cards"] = 0 });
        Assert.Equal(10, total);
    }

    [Fact]
    public void Sagrada_TakesTheEmptySpacesAway()
    {
        var sheet = ScoreSheets.Get("sagrada");
        Assert.Equal(19, ScoreSheets.Total(sheet, new Dictionary<string, int> { ["public"] = 12, ["private"] = 8, ["favor"] = 1, ["empty"] = 2 }));
    }

    [Fact]
    public void ZeroMultiplier_IsKeptButNotCounted()
    {
        var sheet = ScoreSheets.Get("dune-uprising");
        Assert.Equal(11, ScoreSheets.Total(sheet, new Dictionary<string, int> { ["vp"] = 11, ["spice"] = 7 }));
    }

    [Fact]
    public void UnknownSheet_FallsBackToTheKindOfGame()
    {
        Assert.Equal(ScoreSheets.Points, ScoreSheets.Get("nope").Key);
        Assert.Equal(ScoreSheets.Coop, ScoreSheets.Get("nope", GameKind.Cooperative).Key);
    }

    [Fact]
    public void HighestTotalWins_TiesShareIt()
    {
        var sheet = ScoreSheets.Get("splendor");
        var seats = PlayService.Score(sheet,
        [
            new SeatInput { PlayerId = 1, Details = new() { ["cards"] = 12, ["nobles"] = 1 } },
            new SeatInput { PlayerId = 2, Details = new() { ["cards"] = 15 } },
            new SeatInput { PlayerId = 3, Details = new() { ["cards"] = 9, ["nobles"] = 2 } },
        ], null);

        Assert.Equal(new[] { 15, 15, 15 }, seats.Select(static s => s.Score ?? 0));
        Assert.All(seats, s => Assert.True(s.IsWinner));
        Assert.Contains("\"nobles\":1", seats[0].Details);
    }

    [Fact]
    public void MarkedWinner_BeatsTheTotals()
    {
        var sheet = ScoreSheets.Get("splendor-duel");
        var seats = PlayService.Score(sheet,
        [
            new SeatInput { PlayerId = 1, Details = new() { ["prestige"] = 14, ["crowns"] = 10 }, IsWinner = true },
            new SeatInput { PlayerId = 2, Details = new() { ["prestige"] = 17 } },
        ], null);

        Assert.True(seats[0].IsWinner);
        Assert.False(seats[1].IsWinner);
    }

    [Fact]
    public void ValuesOverTheirMaximum_AreKeptInside()
    {
        var sheet = ScoreSheets.Get("catan");
        var seat = PlayService.Score(sheet, [new SeatInput { PlayerId = 1, Details = new() { ["road"] = 4, ["unknown"] = 50 } }], null).Single();
        Assert.Equal(2, seat.Score);
        Assert.DoesNotContain("unknown", seat.Details);
    }

    [Fact]
    public void Cooperative_EveryoneWinsOrLosesTogether()
    {
        var sheet = ScoreSheets.Get("sky-team");
        var won = PlayService.Score(sheet, [new SeatInput { PlayerId = 1 }, new SeatInput { PlayerId = 2 }], true);
        var lost = PlayService.Score(sheet, [new SeatInput { PlayerId = 1, IsWinner = true }, new SeatInput { PlayerId = 2 }], false);
        Assert.All(won, s => Assert.True(s.IsWinner));
        Assert.All(lost, s => Assert.False(s.IsWinner));
        Assert.All(won, s => Assert.Null(s.Score));
    }

    [Fact]
    public void WinnerOnly_NobodyMarkedIsNobodyWon()
    {
        var sheet = ScoreSheets.Get(ScoreSheets.Winner);
        Assert.All(PlayService.Score(sheet, [new SeatInput { PlayerId = 1 }, new SeatInput { PlayerId = 2 }], null), s => Assert.False(s.IsWinner));
        var marked = PlayService.Score(sheet, [new SeatInput { PlayerId = 1 }, new SeatInput { PlayerId = 2, IsWinner = true }], null);
        Assert.True(marked[1].IsWinner);
        Assert.Equal((byte)1, marked[1].Seat);
    }
}
