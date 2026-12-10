using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Plays.Models.Entities;
using Tabula.WebApi.Features.Plays.Services;

namespace Tabula.UnitTest.Stats;

/// <summary>
/// Plays become stats: records over competitive plays only, the head-to-head per game, cooperative records, what waits
/// on the shelf, and the months.
/// </summary>
public sealed class StatsTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

    private static GameRow Game(long id, string name, GameKind kind = GameKind.Competitive, GameStatus status = GameStatus.Owned) => new()
    {
        GameID = id, Name = name, Kind = (byte)kind, Status = (byte)status, Weight = 2, MinPlayers = 2, MaxPlayers = 4, MinMinutes = 30, MaxMinutes = 60,
        ScoreSheet = kind == GameKind.Cooperative ? "coop" : "points", Color = "#2F6B8F", AddedAt = new DateTime(2026, 1, id <= 9 ? (int)id : 9),
    };

    private static readonly List<PlayerRow> Players =
    [
        new() { PlayerID = 1, Name = "Rodas", Color = "#F2B33D", IsMe = true },
        new() { PlayerID = 2, Name = "Marta", Color = "#7FC8F8" },
        new() { PlayerID = 3, Name = "Tiago", Color = "#F08A7E" },
    ];

    private static (List<PlayRow> Plays, List<PlaySeatRow> Seats) Data()
    {
        var plays = new List<PlayRow>();
        var seats = new List<PlaySeatRow>();
        void Add(long id, long game, string day, int? minutes, bool? coop, params (long Player, int? Score, bool Won)[] who)
        {
            plays.Add(new PlayRow { PlayID = id, GameID = game, PlayedOn = DateTime.Parse(day), Minutes = (short?)minutes, CoopWon = coop });
            byte seat = 0;
            foreach (var (player, score, won) in who)
            {
                seats.Add(new PlaySeatRow { PlayID = id, PlayerID = player, Seat = seat++, Score = score, IsWinner = won });
            }
        }

        Add(1, 1, "2026-12-09", 32, null, (1, 20, true), (2, 14, false));
        Add(2, 1, "2026-12-01", null, null, (1, 12, false), (2, 18, true));
        Add(3, 1, "2026-11-20", 30, null, (1, 21, true), (2, 15, false));
        Add(4, 2, "2026-12-05", 20, true, (1, null, true), (2, null, true));
        Add(5, 2, "2026-11-01", 20, false, (1, null, false), (2, null, false));
        Add(6, 3, "2026-10-01", 110, null, (1, 10, false), (2, 8, false), (3, 11, true));
        Add(7, 3, "2025-06-01", 100, null, (1, 9, true), (3, 7, false));
        return (plays, seats);
    }

    private static readonly List<GameRow> Games =
    [
        Game(1, "Splendor Duel"),
        Game(2, "Sky Team", GameKind.Cooperative),
        Game(3, "Dune"),
        Game(4, "Catan"),
        Game(5, "Trio", status: GameStatus.Wishlist),
    ];

    [Fact]
    public void ThisYear_CountsOnlyThisYear()
    {
        var (plays, seats) = Data();
        var mapped = StatsCalculator.Plays(Games, Players, plays, seats);
        var stats = StatsCalculator.Build(Games, Players, mapped, Today, 2026);

        Assert.Equal(6, stats.Plays);
        Assert.Equal(7, stats.PlaysAllTime);
        Assert.Equal(4, stats.OwnedGames);
        Assert.Equal(1, stats.WishlistGames);
        Assert.Equal(new[] { 2026, 2025 }, stats.Years);
        Assert.Equal(3, stats.GamesPlayed);
        // Play 2 had no minutes: Splendor Duel's usual 45 counts.
        Assert.Equal(32 + 45 + 30 + 20 + 20 + 110, stats.Minutes);
    }

    [Fact]
    public void Records_LeaveCooperativePlaysOut()
    {
        var (plays, seats) = Data();
        var stats = StatsCalculator.Build(Games, Players, StatsCalculator.Plays(Games, Players, plays, seats), Today, 2026);

        Assert.NotNull(stats.Me);
        Assert.Equal(4, stats.Me!.Plays);
        Assert.Equal(2, stats.Me.Wins);
        Assert.Equal(50, stats.Me.WinRate);
    }

    [Fact]
    public void HeadToHead_PerOpponentAndPerGame()
    {
        var (plays, seats) = Data();
        var stats = StatsCalculator.Build(Games, Players, StatsCalculator.Plays(Games, Players, plays, seats), Today, null);

        var marta = stats.Rivals.Single(r => r.Name == "Marta");
        Assert.Equal(4, marta.Plays);
        Assert.Equal(2, marta.MyWins);
        Assert.Equal(1, marta.TheirWins);
        var duel = marta.Games.Single(g => g.Name == "Splendor Duel");
        Assert.Equal((3, 2, 1), (duel.Plays, duel.MyWins, duel.TheirWins));

        var tiago = stats.Rivals.Single(r => r.Name == "Tiago");
        Assert.Equal((2, 1, 1), (tiago.Plays, tiago.MyWins, tiago.TheirWins));
    }

    [Fact]
    public void Cooperative_WonAndLost()
    {
        var (plays, seats) = Data();
        var stats = StatsCalculator.Build(Games, Players, StatsCalculator.Plays(Games, Players, plays, seats), Today, 2026);
        var sky = Assert.Single(stats.Coop);
        Assert.Equal((1, 1), (sky.Won, sky.Lost));
    }

    [Fact]
    public void Shelf_NeverPlayedAndForgotten()
    {
        var (plays, seats) = Data();
        var stats = StatsCalculator.Build(Games, Players, StatsCalculator.Plays(Games, Players, plays, seats), Today, 2026);

        var never = Assert.Single(stats.NeverPlayed);
        Assert.Equal("Catan", never.Name);
        Assert.Equal("Dune", stats.Forgotten!.Name);
        Assert.Equal(70, stats.Forgotten.DaysSince);
        Assert.Equal("Splendor Duel", stats.MostPlayed[0].Name);
        Assert.Equal(12, stats.Months.Count);
        Assert.Equal(3, stats.Months[^1].Plays);
        Assert.Equal(new DateOnly(2026, 1, 1), stats.Months[0].Month);
    }

    [Fact]
    public void Plays_NewestFirst_WithTheirPlayers()
    {
        var (plays, seats) = Data();
        var mapped = StatsCalculator.Plays(Games, Players, plays, seats);
        Assert.Equal(1, mapped[0].Id);
        Assert.Equal(["Rodas", "Marta"], mapped[0].Seats.Select(static s => s.Name));
        Assert.True(mapped[0].Seats[0].IsMe);

        var players = StatsCalculator.Players(Players, mapped);
        Assert.Equal("Rodas", players[0].Name);
        Assert.Equal(7, players[0].Plays);
    }
}
