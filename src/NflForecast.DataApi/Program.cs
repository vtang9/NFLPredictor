using Microsoft.EntityFrameworkCore;
using NflForecast.Contracts;
using NflForecast.DataApi.Data;
using NflForecast.DataApi.Models;
using NflForecast.DataApi.Services;

var builder = WebApplication.CreateBuilder(args);
// Dependency injection creates one database context for each request and safely disposes it afterward.
builder.Services.AddDbContext<FootballDataDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FootballData")));
builder.Services.AddHttpClient<NflverseScheduleImporter>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FootballDataDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { service = "football-data", status = "ok" }));

app.MapGet("/api/teams", async (FootballDataDbContext db, CancellationToken cancellationToken) =>
    Results.Ok(await db.Teams.AsNoTracking().OrderBy(team => team.Code)
        .Select(team => new TeamDto(team.Code, team.Name)).ToListAsync(cancellationToken)));

app.MapPost("/api/teams", async (TeamInput input, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var code = input.Code?.Trim().ToUpperInvariant() ?? "";
    var name = input.Name?.Trim() ?? "";
    if (code.Length is < 2 or > 3 || name.Length is < 2 or > 80)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["team"] = ["Team code must be 2–3 characters and name 2–80 characters."] });
    if (await db.Teams.AnyAsync(team => team.Code == code, cancellationToken))
        return Results.Conflict(new { error = $"Team code '{code}' already exists." });

    db.Teams.Add(new Team { Code = code, Name = name });
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/teams/{code}", new TeamDto(code, name));
});

app.MapPost("/api/import/nflverse-schedule", async (
    int season,
    NflverseScheduleImporter importer,
    FootballDataDbContext db,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await importer.ImportAsync(season, db, cancellationToken));
    }
    catch (ArgumentOutOfRangeException exception)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["season"] = [exception.Message] });
    }
    catch (HttpRequestException exception)
    {
        return Results.Problem($"Could not download nflverse data: {exception.Message}", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (InvalidDataException exception)
    {
        return Results.Problem($"nflverse returned data in an unexpected format: {exception.Message}", statusCode: StatusCodes.Status502BadGateway);
    }
});

app.MapGet("/api/games", async (int? season, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var query = db.Games.AsNoTracking();
    if (season.HasValue)
        query = query.Where(game => game.Season == season.Value);
    var games = await query.OrderByDescending(game => game.KickoffUtc)
        .Select(game => new GameDto(game.GameId, game.Season, game.Week, game.KickoffUtc,
            game.HomeTeamCode, game.AwayTeamCode, game.HomeScore, game.AwayScore, game.SourceUrl))
        .Take(1000).ToListAsync(cancellationToken);
    return Results.Ok(games);
});

app.MapPost("/api/games", async (GameInput input, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var validation = await ValidateGame(input, db, cancellationToken);
    if (validation is not null)
        return validation;
    if (await db.Games.AnyAsync(game => game.GameId == input.GameId.Trim(), cancellationToken))
        return Results.Conflict(new { error = "A game with this game ID already exists." });

    var game = ToGame(input);
    db.Games.Add(game);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/games/{game.GameId}", ToGameDto(game));
});

app.MapGet("/api/team-stats", async (int? season, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var query = db.TeamWeekStats.AsNoTracking();
    if (season.HasValue)
        query = query.Where(stat => stat.Season == season.Value);
    var stats = await query.OrderByDescending(stat => stat.Season).ThenByDescending(stat => stat.Week)
        .Select(stat => new TeamWeekStatDto(stat.Season, stat.Week, stat.TeamCode, stat.PointsForAverage,
            stat.PointsAgainstAverage, stat.WinStreak, stat.Source, stat.SourceUrl))
        .Take(2000).ToListAsync(cancellationToken);
    return Results.Ok(stats);
});

app.MapPost("/api/team-stats", async (TeamWeekStatInput input, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var code = input.TeamCode?.Trim().ToUpperInvariant() ?? "";
    var source = input.Source?.Trim() ?? "";
    var sourceUrl = input.SourceUrl?.Trim() ?? "";
    if (input.Season < 1920 || input.Week is < 1 or > 22 ||
        input.PointsForAverage is < 0 or > 100 || input.PointsAgainstAverage is < 0 or > 100 ||
        input.WinStreak is < -20 or > 20 || string.IsNullOrWhiteSpace(source) || source.Length > 80 || sourceUrl.Length > 500)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["stats"] = ["Check season, week, averages, streak, and source."] });
    if (!await db.Teams.AnyAsync(team => team.Code == code, cancellationToken))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["teamCode"] = ["Add the team before adding its statistics."] });

    // Saving one team/week row at a time makes imports repeatable: a later correction updates the same key.
    var stat = await db.TeamWeekStats.SingleOrDefaultAsync(
        row => row.Season == input.Season && row.Week == input.Week && row.TeamCode == code, cancellationToken);
    if (stat is null)
    {
        stat = new TeamWeekStat
        {
            Season = input.Season,
            Week = input.Week,
            TeamCode = code,
            Source = source,
            SourceUrl = sourceUrl
        };
        db.TeamWeekStats.Add(stat);
    }

    stat.PointsForAverage = input.PointsForAverage;
    stat.PointsAgainstAverage = input.PointsAgainstAverage;
    stat.WinStreak = input.WinStreak;
    stat.Source = source;
    stat.SourceUrl = sourceUrl;
    stat.UpdatedAtUtc = DateTime.UtcNow;
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(new TeamWeekStatDto(stat.Season, stat.Week, stat.TeamCode, stat.PointsForAverage,
        stat.PointsAgainstAverage, stat.WinStreak, stat.Source, stat.SourceUrl));
});

app.MapGet("/api/injuries", async (int? season, int? week, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var query = db.InjuryReports.AsNoTracking();
    if (season.HasValue)
        query = query.Where(injury => injury.Season == season.Value);
    if (week.HasValue)
        query = query.Where(injury => injury.Week == week.Value);
    var injuries = await query.OrderByDescending(injury => injury.ReportDateUtc)
        .Select(injury => new InjuryDto(injury.Season, injury.Week, injury.TeamCode, injury.PlayerName,
            injury.Injury, injury.Position, injury.PracticeStatus, injury.Status, injury.ReportDateUtc, injury.SourceUrl))
        .Take(2000).ToListAsync(cancellationToken);
    return Results.Ok(injuries);
});

app.MapPost("/api/injuries", async (InjuryInput input, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var code = input.TeamCode?.Trim().ToUpperInvariant() ?? "";
    var player = input.PlayerName?.Trim() ?? "";
    var injuryDetail = input.Injury?.Trim() ?? "";
    var position = input.Position?.Trim().ToUpperInvariant() ?? "";
    var practiceStatus = input.PracticeStatus?.Trim() ?? "";
    var status = input.Status?.Trim() ?? "";
    var sourceUrl = input.SourceUrl?.Trim() ?? "";
    var supportedStatuses = new[] { "Out", "Doubtful", "Questionable", "Probable", "Injured Reserve" };
    var supportedPracticeStatuses = new[] { "Full", "Limited", "DNP", "Not Provided" };
    if (input.Season < 1920 || input.Week is < 1 or > 22 || player.Length is < 2 or > 120 ||
        injuryDetail.Length is < 2 or > 120 || position.Length is < 1 or > 12 ||
        !supportedPracticeStatuses.Contains(practiceStatus, StringComparer.OrdinalIgnoreCase) || sourceUrl.Length > 500 ||
        !supportedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["injury"] = ["Check season, week, player, position, and supported injury status."] });
    if (!await db.Teams.AnyAsync(team => team.Code == code, cancellationToken))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["teamCode"] = ["Add the team before entering injury reports."] });

    var injury = new InjuryReport
    {
        Season = input.Season,
        Week = input.Week,
        TeamCode = code,
        PlayerName = player,
        Injury = injuryDetail,
        Position = position,
        PracticeStatus = supportedPracticeStatuses.First(value => value.Equals(practiceStatus, StringComparison.OrdinalIgnoreCase)),
        Status = supportedStatuses.First(value => value.Equals(status, StringComparison.OrdinalIgnoreCase)),
        ReportDateUtc = input.ReportDateUtc,
        SourceUrl = sourceUrl
    };
    db.InjuryReports.Add(injury);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created("/api/injuries", new InjuryDto(injury.Season, injury.Week, injury.TeamCode,
        injury.PlayerName, injury.Injury, injury.Position, injury.PracticeStatus, injury.Status, injury.ReportDateUtc, injury.SourceUrl));
});

app.MapGet("/api/games/{gameId}/prediction-input", async (string gameId, FootballDataDbContext db, CancellationToken cancellationToken) =>
{
    var game = await db.Games.AsNoTracking().SingleOrDefaultAsync(row => row.GameId == gameId, cancellationToken);
    if (game is null)
        return Results.NotFound(new { error = "Game was not found." });

    // Use only stats available before kickoff week; the first-week game can fall back to last season.
    var stats = await db.TeamWeekStats.AsNoTracking()
        .Where(stat => stat.TeamCode == game.HomeTeamCode || stat.TeamCode == game.AwayTeamCode)
        .Where(stat => stat.Season < game.Season || (stat.Season == game.Season && stat.Week < game.Week))
        .OrderByDescending(stat => stat.Season).ThenByDescending(stat => stat.Week)
        .ToListAsync(cancellationToken);
    var homeStats = stats.FirstOrDefault(stat => stat.TeamCode == game.HomeTeamCode);
    var awayStats = stats.FirstOrDefault(stat => stat.TeamCode == game.AwayTeamCode);
    var injuries = await db.InjuryReports.AsNoTracking()
        .Where(injury => injury.Season == game.Season && injury.Week == game.Week &&
            (injury.TeamCode == game.HomeTeamCode || injury.TeamCode == game.AwayTeamCode))
        .Select(injury => new InjuryDto(injury.Season, injury.Week, injury.TeamCode, injury.PlayerName,
            injury.Injury, injury.Position, injury.PracticeStatus, injury.Status, injury.ReportDateUtc, injury.SourceUrl))
        .ToListAsync(cancellationToken);

    return Results.Ok(new PredictionInput(
        game.GameId, game.Season, game.Week, game.HomeTeamCode, game.AwayTeamCode, game.KickoffUtc,
        game.HomeScore, game.AwayScore,
        homeStats is null ? null : ToStatsDto(homeStats),
        awayStats is null ? null : ToStatsDto(awayStats),
        injuries));
});

app.Run();

static async Task<IResult?> ValidateGame(GameInput input, FootballDataDbContext db, CancellationToken cancellationToken)
{
    var gameId = input.GameId?.Trim() ?? "";
    var homeCode = input.HomeTeamCode?.Trim().ToUpperInvariant() ?? "";
    var awayCode = input.AwayTeamCode?.Trim().ToUpperInvariant() ?? "";
    var sourceUrl = input.SourceUrl?.Trim() ?? "";
    if (string.IsNullOrWhiteSpace(gameId) || gameId.Length > 40 ||
        input.Season < 1920 || input.Week is < 1 or > 22 ||
        homeCode.Length is < 2 or > 3 || awayCode.Length is < 2 or > 3 ||
        homeCode == awayCode || sourceUrl.Length > 500 ||
        (input.HomeScore.HasValue && input.HomeScore.Value is < 0 or > 100) ||
        (input.AwayScore.HasValue && input.AwayScore.Value is < 0 or > 100))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["game"] = ["Check game ID, season, week, teams, and scores."] });

    var codes = new[] { homeCode, awayCode };
    if (await db.Teams.CountAsync(team => codes.Contains(team.Code), cancellationToken) != 2)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["teams"] = ["Both teams must exist before scheduling the game."] });
    return null;
}

static ScheduledGame ToGame(GameInput input) => new()
{
    GameId = input.GameId.Trim(),
    Season = input.Season,
    Week = input.Week,
    KickoffUtc = input.KickoffUtc,
    HomeTeamCode = input.HomeTeamCode.Trim().ToUpperInvariant(),
    AwayTeamCode = input.AwayTeamCode.Trim().ToUpperInvariant(),
    HomeScore = input.HomeScore,
    AwayScore = input.AwayScore,
    SourceUrl = input.SourceUrl?.Trim() ?? ""
};

static GameDto ToGameDto(ScheduledGame game) => new(
    game.GameId, game.Season, game.Week, game.KickoffUtc, game.HomeTeamCode, game.AwayTeamCode,
    game.HomeScore, game.AwayScore, game.SourceUrl);

static TeamWeekStatDto ToStatsDto(TeamWeekStat stat) => new(
    stat.Season, stat.Week, stat.TeamCode, stat.PointsForAverage, stat.PointsAgainstAverage,
    stat.WinStreak, stat.Source, stat.SourceUrl);

public partial class Program;
