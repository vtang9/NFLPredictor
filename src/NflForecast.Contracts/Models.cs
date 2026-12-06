namespace NflForecast.Contracts;

// Records are small named bundles of data that APIs can safely pass between services.
public sealed record TeamInput(string Code, string Name);
public sealed record TeamDto(string Code, string Name);

public sealed record GameInput(
    string GameId,
    int Season,
    int Week,
    DateTime KickoffUtc,
    string HomeTeamCode,
    string AwayTeamCode,
    int? HomeScore,
    int? AwayScore,
    string SourceUrl);

public sealed record GameDto(
    string GameId,
    int Season,
    int Week,
    DateTime KickoffUtc,
    string HomeTeamCode,
    string AwayTeamCode,
    int? HomeScore,
    int? AwayScore,
    string SourceUrl);

public sealed record TeamWeekStatInput(
    int Season,
    int Week,
    string TeamCode,
    decimal PointsForAverage,
    decimal PointsAgainstAverage,
    int WinStreak,
    string Source,
    string SourceUrl);

public sealed record TeamWeekStatDto(
    int Season,
    int Week,
    string TeamCode,
    decimal PointsForAverage,
    decimal PointsAgainstAverage,
    int WinStreak,
    string Source,
    string SourceUrl);

public sealed record InjuryInput(
    int Season,
    int Week,
    string TeamCode,
    string PlayerName,
    string Injury,
    string Position,
    string PracticeStatus,
    string Status,
    DateTime ReportDateUtc,
    string SourceUrl);

public sealed record InjuryDto(
    int Season,
    int Week,
    string TeamCode,
    string PlayerName,
    string Injury,
    string Position,
    string PracticeStatus,
    string Status,
    DateTime ReportDateUtc,
    string SourceUrl);

public sealed record PredictionInput(
    string GameId,
    int Season,
    int Week,
    string HomeTeamCode,
    string AwayTeamCode,
    DateTime KickoffUtc,
    int? HomeScore,
    int? AwayScore,
    TeamWeekStatDto? HomeStats,
    TeamWeekStatDto? AwayStats,
    IReadOnlyList<InjuryDto> Injuries);

public sealed record PredictionDto(
    string GameId,
    int Season,
    int Week,
    string HomeTeamCode,
    string AwayTeamCode,
    decimal HomeProjectedScore,
    decimal AwayProjectedScore,
    decimal HomeWinChance,
    decimal AwayWinChance,
    decimal ProjectedTotal,
    DateTime GeneratedAtUtc,
    string ModelVersion);

public sealed record NflverseImportResult(
    int ThroughSeason,
    int Games,
    int TeamWeekStats,
    int Teams,
    string SourceUrl);
