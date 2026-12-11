using NflForecast.Contracts;

namespace NflForecast.PredictionApi.Forecasting;

public sealed class ScoreForecast
{
    public const string Version = "baseline-1.1";

    public PredictionDto Calculate(PredictionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.HomeStats is null || input.AwayStats is null)
            throw new InvalidOperationException("Both teams need a pre-game points-for/against average before a prediction can be calculated.");

        var homeStreak = StreakAdjustment(input.HomeStats.WinStreak);
        var awayStreak = StreakAdjustment(input.AwayStats.WinStreak);
        var homeInjuries = InjuryPenalty(input.Injuries, input.HomeTeamCode);
        var awayInjuries = InjuryPenalty(input.Injuries, input.AwayTeamCode);

        // Math.Clamp keeps an unusually long streak from overpowering the team's scoring history.
        // Blend each team's scoring average with the opponent's points-allowed average.
        var homeScore = (input.HomeStats.PointsForAverage + input.AwayStats.PointsAgainstAverage) / 2m
            + 1.5m + homeStreak - awayStreak - homeInjuries;
        var awayScore = (input.AwayStats.PointsForAverage + input.HomeStats.PointsAgainstAverage) / 2m
            + awayStreak - homeStreak - awayInjuries;
        homeScore = RoundProjectedScore(homeScore);
        awayScore = RoundProjectedScore(awayScore);

        // This S-curve turns a point margin into a readable chance; it is not trained/calibrated betting odds.
        var homeChance = 100m / (1m + (decimal)Math.Exp(-(double)(homeScore - awayScore) / 7.5d));
        homeChance = decimal.Round(homeChance, 1);

        return new PredictionDto(
            input.GameId, input.Season, input.Week, input.HomeTeamCode, input.AwayTeamCode,
            homeScore, awayScore, homeChance, decimal.Round(100m - homeChance, 1),
            homeScore + awayScore, DateTime.UtcNow, Version);
    }

    private static decimal RoundProjectedScore(decimal score)
    {
        var roundedScore = decimal.Ceiling(Math.Clamp(score, 0m, 60m));
        return roundedScore == 1m ? 2m : roundedScore;
    }

    private static decimal StreakAdjustment(int streak) => Math.Clamp(streak, -5, 5) * 0.4m;

    private static decimal InjuryPenalty(IReadOnlyList<InjuryDto> injuries, string teamCode)
    {
        var penalty = injuries.Where(injury => injury.TeamCode == teamCode)
            .Sum(injury => PositionWeight(injury.Position) * StatusWeight(injury.Status));
        return Math.Min(penalty, 8m);
    }

    private static decimal PositionWeight(string position) => position.ToUpperInvariant() switch
    {
        "QB" => 6m,
        "RB" or "WR" or "TE" => 2m,
        "LT" or "RT" or "T" or "C" or "G" or "LG" or "RG" or "OL" => 1.5m,
        "K" or "P" or "CB" or "S" or "LB" or "DT" or "DE" or "DL" or "EDGE" => 1.25m,
        _ => 0.75m
    };

    private static decimal StatusWeight(string status) => status.ToLowerInvariant() switch
    {
        "out" or "injured reserve" => 1m,
        "doubtful" => 0.75m,
        "questionable" => 0.35m,
        "probable" => 0.1m,
        _ => 0m
    };
}
