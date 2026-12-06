using System.Net;
using Microsoft.EntityFrameworkCore;
using NflForecast.DataApi.Data;
using NflForecast.DataApi.Services;

namespace NflForecast.PredictionApi.Tests;

public sealed class NflverseScheduleImporterTests
{
    [Fact]
    public async Task ImportsGamesAndBuildsCumulativeTeamFormWithoutDuplicatingRows()
    {
        const string csv = """
            game_id,season,game_type,week,gameday,gametime,away_team,away_score,home_team,home_score
            2025_01_KC_BUF,2025,REG,1,2025-09-10,8:20PM,KC,17,BUF,24
            2026_01_KC_BUF,2026,REG,1,2026-09-10,8:20PM,KC,14,BUF,21
            2026_02_BUF_KC,2026,REG,2,2026-09-17,8:15PM,BUF,20,KC,17
            """;
        var options = new DbContextOptionsBuilder<FootballDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new FootballDataDbContext(options);
        using var http = new HttpClient(new ScheduleCsvHandler(csv));
        var importer = new NflverseScheduleImporter(http);

        var firstRun = await importer.ImportAsync(2026, db, CancellationToken.None);
        var secondRun = await importer.ImportAsync(2026, db, CancellationToken.None);
        var buffaloWeekTwo = await db.TeamWeekStats.SingleAsync(row =>
            row.Season == 2026 && row.Week == 2 && row.TeamCode == "BUF");

        Assert.Equal(3, firstRun.Games);
        Assert.Equal(3, secondRun.Games);
        Assert.Equal(6, firstRun.TeamWeekStats);
        Assert.Equal(3, await db.Games.CountAsync());
        Assert.Equal(6, await db.TeamWeekStats.CountAsync());
        Assert.True(await db.Games.AnyAsync(row => row.Season == 2025));
        Assert.Equal(20.5m, buffaloWeekTwo.PointsForAverage);
        Assert.Equal(2, buffaloWeekTwo.WinStreak);
    }

    private sealed class ScheduleCsvHandler(string csv) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(csv) });
    }
}
