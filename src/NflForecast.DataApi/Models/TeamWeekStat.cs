namespace NflForecast.DataApi.Models;

public sealed class TeamWeekStat
{
    public int Id { get; set; }
    public int Season { get; set; }
    public int Week { get; set; }
    public required string TeamCode { get; set; }
    public decimal PointsForAverage { get; set; }
    public decimal PointsAgainstAverage { get; set; }
    public int WinStreak { get; set; }
    public required string Source { get; set; }
    public required string SourceUrl { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
