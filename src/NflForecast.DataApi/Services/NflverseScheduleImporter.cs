using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using NflForecast.DataApi.Data;
using NflForecast.DataApi.Models;

namespace NflForecast.DataApi.Services;

public sealed class NflverseScheduleImporter(HttpClient http)
{
    public const string DataUrl = "https://raw.githubusercontent.com/nflverse/nfldata/master/data/games.csv";
    private static readonly TimeZoneInfo EasternTime = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
    private static readonly IReadOnlyDictionary<string, string> TeamNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["ARI"] = "Arizona Cardinals", ["ATL"] = "Atlanta Falcons", ["BAL"] = "Baltimore Ravens",
        ["BUF"] = "Buffalo Bills", ["CAR"] = "Carolina Panthers", ["CHI"] = "Chicago Bears",
        ["CIN"] = "Cincinnati Bengals", ["CLE"] = "Cleveland Browns", ["DAL"] = "Dallas Cowboys",
        ["DEN"] = "Denver Broncos", ["DET"] = "Detroit Lions", ["GB"] = "Green Bay Packers",
        ["HOU"] = "Houston Texans", ["IND"] = "Indianapolis Colts", ["JAX"] = "Jacksonville Jaguars",
        ["KC"] = "Kansas City Chiefs", ["LA"] = "Los Angeles Rams", ["LAC"] = "Los Angeles Chargers", ["LAR"] = "Los Angeles Rams",
        ["LV"] = "Las Vegas Raiders", ["MIA"] = "Miami Dolphins", ["MIN"] = "Minnesota Vikings",
        ["NE"] = "New England Patriots", ["NO"] = "New Orleans Saints", ["NYG"] = "New York Giants",
        ["NYJ"] = "New York Jets", ["OAK"] = "Oakland Raiders",
        ["PHI"] = "Philadelphia Eagles", ["PIT"] = "Pittsburgh Steelers", ["SD"] = "San Diego Chargers",
        ["SEA"] = "Seattle Seahawks", ["SF"] = "San Francisco 49ers", ["TB"] = "Tampa Bay Buccaneers",
        ["STL"] = "St. Louis Rams", ["TEN"] = "Tennessee Titans", ["WAS"] = "Washington Commanders"
    };

    public async Task<ImportSummary> ImportAsync(int throughSeason, FootballDataDbContext db, CancellationToken cancellationToken)
    {
        if (throughSeason is < 1999 or > 2100)
            throw new ArgumentOutOfRangeException(nameof(throughSeason), "Season must be 1999 or later.");

        using var response = await http.GetAsync(DataUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        var csv = await response.Content.ReadAsStringAsync(cancellationToken);
        var games = ParseGames(csv).Where(game => game.Season <= throughSeason).ToList();
        if (!games.Any(game => game.Season == throughSeason))
            throw new InvalidDataException($"The public schedule file did not contain season {throughSeason}.");

        var teamCodes = games.SelectMany(game => new[] { game.HomeTeamCode, game.AwayTeamCode })
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existingTeams = await db.Teams.ToDictionaryAsync(team => team.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        foreach (var code in teamCodes)
        {
            if (existingTeams.TryGetValue(code, out var existingTeam))
            {
                if (existingTeam.Name == code && TeamNames.TryGetValue(code, out var canonicalName))
                    existingTeam.Name = canonicalName;
                continue;
            }
            var name = TeamNames.TryGetValue(code, out var teamName) ? teamName : code;
            var team = new Team { Code = code, Name = name };
            db.Teams.Add(team);
            existingTeams.Add(code, team);
        }

        var existingGames = await db.Games.Where(game => game.Season <= throughSeason)
            .ToDictionaryAsync(game => game.GameId, cancellationToken);
        foreach (var imported in games)
        {
            if (!existingGames.TryGetValue(imported.GameId, out var game))
            {
                game = new ScheduledGame
                {
                    GameId = imported.GameId,
                    HomeTeamCode = imported.HomeTeamCode,
                    AwayTeamCode = imported.AwayTeamCode,
                    SourceUrl = DataUrl
                };
                db.Games.Add(game);
                existingGames.Add(imported.GameId, game);
            }

            game.Season = imported.Season;
            game.Week = imported.Week;
            game.KickoffUtc = imported.KickoffUtc;
            game.HomeTeamCode = imported.HomeTeamCode;
            game.AwayTeamCode = imported.AwayTeamCode;
            game.HomeScore = imported.HomeScore;
            game.AwayScore = imported.AwayScore;
            game.SourceUrl = DataUrl;
        }

        var statRows = games.Where(game => game.HomeScore.HasValue && game.AwayScore.HasValue)
            .GroupBy(game => game.Season);
        var importedStats = new List<TeamWeekStat>();
        foreach (var seasonGroup in statRows)
            importedStats.AddRange(BuildTeamStats(seasonGroup));

        var existingStats = await db.TeamWeekStats
            .Where(stat => stat.Season <= throughSeason)
            .ToDictionaryAsync(stat => (stat.Season, stat.Week, stat.TeamCode), cancellationToken);
        foreach (var imported in importedStats)
        {
            if (!existingStats.TryGetValue((imported.Season, imported.Week, imported.TeamCode), out var row))
            {
                row = new TeamWeekStat
                {
                    Season = imported.Season,
                    Week = imported.Week,
                    TeamCode = imported.TeamCode,
                    Source = imported.Source,
                    SourceUrl = imported.SourceUrl
                };
                db.TeamWeekStats.Add(row);
                existingStats.Add((row.Season, row.Week, row.TeamCode), row);
            }

            row.PointsForAverage = imported.PointsForAverage;
            row.PointsAgainstAverage = imported.PointsAgainstAverage;
            row.WinStreak = imported.WinStreak;
            row.Source = imported.Source;
            row.SourceUrl = imported.SourceUrl;
            row.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new ImportSummary(throughSeason, games.Count, importedStats.Count, teamCodes.Length, DataUrl);
    }

    private static IEnumerable<TeamWeekStat> BuildTeamStats(IEnumerable<RawGame> seasonGames)
    {
        var form = new Dictionary<string, TeamForm>(StringComparer.OrdinalIgnoreCase);
        foreach (var game in seasonGames.OrderBy(game => game.Week).ThenBy(game => game.KickoffUtc))
        {
            var home = form.GetValueOrDefault(game.HomeTeamCode) ?? new TeamForm();
            var away = form.GetValueOrDefault(game.AwayTeamCode) ?? new TeamForm();
            home.AddGame(game.HomeScore!.Value, game.AwayScore!.Value);
            away.AddGame(game.AwayScore.Value, game.HomeScore.Value);
            form[game.HomeTeamCode] = home;
            form[game.AwayTeamCode] = away;

            yield return home.ToStat(game.Season, game.Week, game.HomeTeamCode);
            yield return away.ToStat(game.Season, game.Week, game.AwayTeamCode);
        }
    }

    private static IEnumerable<RawGame> ParseGames(string csv)
    {
        using var reader = new StringReader(csv);
        var headerLine = reader.ReadLine() ?? throw new InvalidDataException("Schedule CSV is empty.");
        var headers = ParseCsvLine(headerLine.TrimStart('\uFEFF'));
        var columns = headers.Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index, StringComparer.OrdinalIgnoreCase);
        var required = new[] { "game_id", "season", "game_type", "week", "gameday", "gametime", "away_team", "away_score", "home_team", "home_score" };
        var missing = required.Where(column => !columns.ContainsKey(column)).ToArray();
        if (missing.Length > 0)
            throw new InvalidDataException($"Schedule CSV is missing columns: {string.Join(", ", missing)}.");

        string Value(string[] row, string column) => columns[column] < row.Length ? row[columns[column]].Trim() : "";
        while (reader.ReadLine() is { } line)
        {
            var row = ParseCsvLine(line);
            if (!int.TryParse(Value(row, "season"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rowSeason) ||
                !int.TryParse(Value(row, "week"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var week) ||
                !string.Equals(Value(row, "game_type"), "REG", StringComparison.OrdinalIgnoreCase))
                continue;

            var gameId = Value(row, "game_id");
            var homeTeam = Value(row, "home_team");
            var awayTeam = Value(row, "away_team");
            if (string.IsNullOrWhiteSpace(gameId) || string.IsNullOrWhiteSpace(homeTeam) || string.IsNullOrWhiteSpace(awayTeam))
                continue;

            yield return new RawGame(
                gameId, rowSeason, week, ParseKickoff(Value(row, "gameday"), Value(row, "gametime")),
                awayTeam, ParseScore(Value(row, "away_score")), homeTeam, ParseScore(Value(row, "home_score")));
        }
    }

    private static string[] ParseCsvLine(string line)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    cell.Append('"');
                    index++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == ',' && !quoted)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(character);
            }
        }

        if (quoted)
            throw new InvalidDataException("Schedule CSV contains an unfinished quoted field.");
        cells.Add(cell.ToString());
        return cells.ToArray();
    }

    private static DateTime ParseKickoff(string dateText, string timeText)
    {
        var dateAndTime = string.IsNullOrWhiteSpace(timeText) ? $"{dateText} 12:00 PM" : $"{dateText} {timeText}";
        if (!DateTime.TryParse(dateAndTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var easternKickoff))
            throw new InvalidDataException($"Could not parse kickoff date/time '{dateAndTime}'.");
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(easternKickoff, DateTimeKind.Unspecified), EasternTime);
    }

    private static int? ParseScore(string score) =>
        int.TryParse(score, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;

    private sealed class TeamForm
    {
        private int gamesPlayed;
        private int pointsFor;
        private int pointsAgainst;
        private int streak;

        public void AddGame(int scored, int allowed)
        {
            gamesPlayed++;
            pointsFor += scored;
            pointsAgainst += allowed;
            streak = scored.CompareTo(allowed) switch
            {
                > 0 => streak >= 0 ? streak + 1 : 1,
                < 0 => streak <= 0 ? streak - 1 : -1,
                _ => 0
            };
        }

        public TeamWeekStat ToStat(int season, int week, string teamCode) => new()
        {
            Season = season,
            Week = week,
            TeamCode = teamCode,
            PointsForAverage = decimal.Round((decimal)pointsFor / gamesPlayed, 2),
            PointsAgainstAverage = decimal.Round((decimal)pointsAgainst / gamesPlayed, 2),
            WinStreak = streak,
            Source = "nflverse games.csv",
            SourceUrl = DataUrl,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private sealed record RawGame(
        string GameId, int Season, int Week, DateTime KickoffUtc,
        string AwayTeamCode, int? AwayScore, string HomeTeamCode, int? HomeScore);
}

public sealed record ImportSummary(int ThroughSeason, int Games, int TeamWeekStats, int Teams, string SourceUrl);
