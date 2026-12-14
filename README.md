# NFL Forecast

A local C# showcase that records NFL schedules, team scoring form, and injury reports, then estimates game scores and win chances. It includes a Blazor data-entry UI, two ASP.NET Core APIs, EF Core code-first migrations, SQL Server Express, and a Power BI-ready database layout.

## Architecture

```text
Public nflverse schedule/score CSV ──┐
                                     v
Browser → Blazor Web → Prediction API → Football Data API → NflForecastFootballData
                            │                owns teams, games, stats, injuries
                            └──────────────→ NflForecastPredictions
                                             owns generated score forecasts

Power BI Desktop ── read-only import from both SQL databases
NFL.com injury page ── human verifies and enters the current report in the UI
```

Each API owns its own SQL database and writes only to that database. The prediction service requests inputs from the football data service instead of querying its tables directly. This keeps the service boundary clear while remaining easy to run on one SQL Express instance. For a production deployment, add API authentication, HTTPS, monitoring, scheduled ingestion, and a reporting warehouse rather than giving Power BI write access to application databases.

### Projects

| Project | Responsibility |
|---|---|
| `NflForecast.Web` | Blazor dashboard and validated forms for teams, games, team stats, and injuries |
| `NflForecast.DataApi` | Owns football-data endpoints, nflverse schedule import, EF entities, and SQL database |
| `NflForecast.PredictionApi` | Gets pre-game inputs from Data API, calculates and persists forecasts |
| `NflForecast.Contracts` | Shared request/response records so services agree on field names and types |
| `NflForecast.PredictionApi.Tests` | Prediction-rule and schedule-import tests |

### C# concepts in the code

- **Records** in `NflForecast.Contracts` bundle API values into small, strongly typed messages.
- **Entity Framework Core entities and `DbContext`** map C# classes to SQL tables; indexes and relationships are configured in the context.
- **Dependency injection** supplies each API with its database context, HTTP clients, and prediction calculator.
- **`async`/`await` and cancellation tokens** let API requests wait for SQL/network work without blocking a server thread.
- **LINQ** filters and orders data in readable C#; EF Core translates supported expressions into SQL.
- **Pattern matching and switch expressions** make streak/status rules easy to scan in the forecast calculator.
- **Nullable score fields** distinguish an upcoming game (no final score yet) from a game that ended with zero points.

Small plain-language comments are included near the less-obvious rules in the source.

## Data sources and 2026 coverage

- **Schedules and final scores:** the Data Entry page's import button downloads the public [nflverse games CSV](https://raw.githubusercontent.com/nflverse/nfldata/master/data/games.csv). It imports every regular-season schedule and completed score from 1999 through the selected season, then derives team points-for/against averages plus win/loss streaks for every played week. Re-imports update existing games so the latest source data can be loaded again. The data project documents this source in its [schedule data release](https://github.com/nflverse/nflverse-data/releases/tag/schedules).
- **Injuries:** use the official [NFL injury report](https://www.nfl.com/injuries/) and enter the player, body area/injury, position, practice participation, game status, week, report time, and source URL in the form. It is a changing report, and this starter deliberately does not pretend there is a stable, documented, free official injury API. Verify the report again before each game. Game statuses `Out`, `Doubtful`, `Questionable`, `Probable`, and `Injured Reserve` are accepted.
- The importer runs when you click it; it does not run on a schedule. The prediction API rejects any matchup whose kickoff has passed or that already has a score. The dashboard lists games across the schedule and lets you filter by week, compare projected and actual scores, and see whether each completed game's predicted winner was correct. Its prediction-accuracy summary is calculated from completed games with saved predictions in the selected week (or all weeks when no week filter is selected). To generate predictions, choose a week and select **Update predictions**; this updates upcoming, unscored games in that week. Public data and source terms can change, so check the source and its usage terms before redistributing imported data.

## Forecast interpretation

`ScoreForecast` is a readable, rule-based baseline—not a trained or back-tested model, and not betting advice. It:

1. Averages a team's recent points scored with the opponent's recent points allowed.
2. Adds a small home-field adjustment and a capped contribution from each current win/loss streak.
3. Applies a position- and report-status-weighted injury penalty, capped per team.
4. Rounds projected scores up to whole points, caps them at 60, and avoids one-point projections (a zero-point projection remains possible).
5. Converts the rounded projected score margin to an easy-to-read win-chance estimate with an S-curve.

The chance is not calibrated to historical outcomes. Improve this showcase by back-testing predictions against earlier seasons, tracking error/log loss, tuning weights only on training seasons, and showing uncertainty/calibration before presenting it as a dependable probability.

## Run locally (Windows)

1. Install **SQL Server Express LocalDB** (the lightweight SQL Express developer instance, commonly included with Visual Studio). The configured connection strings use `(localdb)\\MSSQLLocalDB`. If you installed the full SQL Server Express engine instead, change them to your instance, for example `Server=localhost\\SQLEXPRESS;...`.
2. From the solution folder, restore and build:

   ```powershell
   dotnet restore NflForecast.slnx
   dotnet build NflForecast.slnx
   dotnet test NflForecast.slnx
   ```

3. Start each service in its own terminal. On first startup, EF Core applies the included migrations and creates the two databases:

   ```powershell
   dotnet run --project src\NflForecast.DataApi\NflForecast.DataApi.csproj
   dotnet run --project src\NflForecast.PredictionApi\NflForecast.PredictionApi.csproj
   dotnet run --project src\NflForecast.Web\NflForecast.Web.csproj
   ```

4. Open `http://localhost:5100`. In **Data entry**, import the 2026 schedule and scoring history. To predict upcoming games, add the latest injury reports for both teams, choose a week on the overview page, and select **Update predictions**. The dashboard also shows actual scores and prediction results as completed-game scores are imported.

The APIs listen on ports `5101` (football data) and `5102` (predictions). Their health endpoints are `/health`; development OpenAPI descriptions are `/openapi/v1.json`.

## Power BI report layout

Use **Get Data → SQL Server** with Windows authentication and import:

- `NflForecastPredictions.dbo.Predictions` as the forecast fact table.
- `NflForecastFootballData.dbo.Games`, `Teams`, `TeamWeekStats`, and `InjuryReports` as dimensions/supporting facts.

Relate predictions to games on `GameId`; relate team stats and injuries to teams on `TeamCode`. For home/away roles, use separate role-playing Team dimensions (or duplicate the Teams query as `Home Team` and `Away Team`) so slicers are unambiguous. Treat the two score/chance columns as separate home and away measures. Refresh after imports or manual entries.

Suggested one-page report:

1. **Top row cards:** selected game, favorite and win-chance estimate, projected total, latest model-run time.
2. **Main matchup visual:** home/away projected score bars with the estimated win chances alongside.
3. **Best chances table:** game, favorite, favorite chance, projected score, total, week, and model version; sort highest estimated chance first.
4. **Context row:** each team's scoring average, points allowed, streak, and count of active injury statuses.
5. **Filters:** season, week, team, and injury status. Keep a visible note that these are baseline estimates, not calibrated odds.

Example measures for a Power BI model with a table named `Predictions`:

```DAX
Favorite Chance =
    MAXX (
        Predictions,
        MAX ( Predictions[HomeWinChance], Predictions[AwayWinChance] )
    )

Projected Points =
    MAX ( Predictions[ProjectedTotal] )

Favorite Team =
    IF (
        MAX ( Predictions[HomeWinChance] ) >= MAX ( Predictions[AwayWinChance] ),
        SELECTEDVALUE ( Predictions[HomeTeamCode] ),
        SELECTEDVALUE ( Predictions[AwayTeamCode] )
    )
```

## Updating the model

Create a new migration after changing an entity or its mapping:

```powershell
dotnet ef migrations add DescribeChange --project src\NflForecast.DataApi\NflForecast.DataApi.csproj
dotnet ef migrations add DescribeChange --project src\NflForecast.PredictionApi\NflForecast.PredictionApi.csproj
```

Each API applies its own migrations at startup. Keep schema changes within the service that owns that database.
