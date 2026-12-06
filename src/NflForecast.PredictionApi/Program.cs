using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NflForecast.Contracts;
using NflForecast.PredictionApi.Data;
using NflForecast.PredictionApi.Forecasting;
using NflForecast.PredictionApi.Models;

var builder = WebApplication.CreateBuilder(args);
// This service owns its database and asks the data service for inputs instead of reading its tables directly.
builder.Services.AddDbContext<PredictionDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Predictions")));
builder.Services.AddHttpClient("football-data", client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:FootballData"]!));
builder.Services.AddSingleton<ScoreForecast>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PredictionDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { service = "prediction", status = "ok" }));

app.MapGet("/api/predictions", async (PredictionDbContext db, CancellationToken cancellationToken) =>
{
    var predictions = await db.Predictions.AsNoTracking().OrderBy(prediction => prediction.KickoffUtc)
        .Select(prediction => new PredictionDto(
            prediction.GameId, prediction.Season, prediction.Week,
            prediction.HomeTeamCode, prediction.AwayTeamCode,
            prediction.HomeProjectedScore, prediction.AwayProjectedScore,
            prediction.HomeWinChance, prediction.AwayWinChance,
            prediction.ProjectedTotal, prediction.GeneratedAtUtc, prediction.ModelVersion))
        .Take(1000).ToListAsync(cancellationToken);
    return Results.Ok(predictions);
});

app.MapPost("/api/predictions/{gameId}", async (
    string gameId,
    IHttpClientFactory clients,
    PredictionDbContext db,
    ScoreForecast forecast,
    CancellationToken cancellationToken) =>
{
    var source = clients.CreateClient("football-data");
    HttpResponseMessage response;
    try
    {
        response = await source.GetAsync($"/api/games/{Uri.EscapeDataString(gameId)}/prediction-input", cancellationToken);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("The football-data service could not be reached.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        return Results.NotFound(new { error = "Game was not found in the football-data service." });
    if (!response.IsSuccessStatusCode)
        return Results.Problem("The football-data service returned an unexpected response.", statusCode: StatusCodes.Status502BadGateway);

    var input = await response.Content.ReadFromJsonAsync<PredictionInput>(cancellationToken: cancellationToken);
    if (input is null)
        return Results.Problem("The football-data service returned an empty game record.", statusCode: StatusCodes.Status502BadGateway);
    if (input.HomeScore.HasValue || input.AwayScore.HasValue ||
        DateTime.SpecifyKind(input.KickoffUtc, DateTimeKind.Utc) <= DateTime.UtcNow)
        return Results.Conflict(new { error = "Predictions are only available before kickoff for games without a final score." });
    if (input.HomeStats is null || input.AwayStats is null)
        return Results.UnprocessableEntity(new { error = "Add pre-game scoring averages for both teams before generating a prediction." });

    var result = forecast.Calculate(input);
    var saved = await db.Predictions.SingleOrDefaultAsync(row => row.GameId == result.GameId, cancellationToken);
    if (saved is null)
    {
        saved = new GamePrediction
        {
            GameId = result.GameId,
            HomeTeamCode = result.HomeTeamCode,
            AwayTeamCode = result.AwayTeamCode,
            ModelVersion = result.ModelVersion
        };
        db.Predictions.Add(saved);
    }

    saved.Season = result.Season;
    saved.Week = result.Week;
    saved.HomeTeamCode = result.HomeTeamCode;
    saved.AwayTeamCode = result.AwayTeamCode;
    saved.HomeProjectedScore = result.HomeProjectedScore;
    saved.AwayProjectedScore = result.AwayProjectedScore;
    saved.HomeWinChance = result.HomeWinChance;
    saved.AwayWinChance = result.AwayWinChance;
    saved.ProjectedTotal = result.ProjectedTotal;
    saved.GeneratedAtUtc = result.GeneratedAtUtc;
    saved.ModelVersion = result.ModelVersion;
    saved.KickoffUtc = input.KickoffUtc;
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(result);
});

app.Run();

public partial class Program;
