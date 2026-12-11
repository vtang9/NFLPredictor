using NflForecast.Contracts;
using NflForecast.PredictionApi.Forecasting;

namespace NflForecast.PredictionApi.Tests;

public sealed class ScoreForecastTests
{
    private readonly ScoreForecast forecast = new();

    [Fact]
    public void BlendsScoringAndDefenseAndReturnsComplementaryChances()
    {
        var result = forecast.Calculate(CreateInput());

        Assert.Equal(26m, result.HomeProjectedScore);
        Assert.Equal(20m, result.AwayProjectedScore);
        Assert.Equal(46m, result.ProjectedTotal);
        Assert.Equal(100m, result.HomeWinChance + result.AwayWinChance);
        Assert.InRange(result.HomeWinChance, 0m, 100m);
    }

    [Fact]
    public void RoundsScoresUpAndDoesNotReturnOnePointProjections()
    {
        var input = CreateInput() with
        {
            HomeStats = new TeamWeekStatDto(2026, 11, "BUF", 0m, 0m, 0, "test", ""),
            AwayStats = new TeamWeekStatDto(2026, 11, "KC", 0m, 0m, 0, "test", ""),
            Injuries =
            [
                new InjuryDto(2026, 12, "BUF", "Example Player", "Other", "UNK", "DNP", "Out",
                    DateTime.UtcNow, "https://www.nfl.com/injuries/")
            ]
        };

        var result = forecast.Calculate(input);

        Assert.Equal(2m, result.HomeProjectedScore);
        Assert.Equal(0m, result.AwayProjectedScore);
        Assert.NotEqual(1m, result.HomeProjectedScore);
        Assert.NotEqual(1m, result.AwayProjectedScore);
    }

    [Fact]
    public void OutQuarterbackLowersThatTeamsProjectionBySixPoints()
    {
        var baseline = forecast.Calculate(CreateInput());
        var input = CreateInput() with
        {
            Injuries =
            [
                new InjuryDto(2026, 12, "BUF", "Example Player", "Shoulder", "QB", "DNP", "Out",
                    DateTime.UtcNow, "https://www.nfl.com/injuries/")
            ]
        };

        var result = forecast.Calculate(input);

        Assert.Equal(20m, result.HomeProjectedScore);
        Assert.Equal(baseline.HomeProjectedScore - 6m, result.HomeProjectedScore);
    }

    [Fact]
    public void RequiresBothTeamsRecentScoringData()
    {
        var input = CreateInput() with { AwayStats = null };

        Assert.Throws<InvalidOperationException>(() => forecast.Calculate(input));
    }

    private static PredictionInput CreateInput() => new(
        "2026_12_BUF_KC", 2026, 12, "BUF", "KC", DateTime.UtcNow,
        null, null,
        new TeamWeekStatDto(2026, 11, "BUF", 24m, 20m, 0, "test", ""),
        new TeamWeekStatDto(2026, 11, "KC", 20m, 24m, 0, "test", ""),
        []);
}
