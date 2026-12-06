namespace NflForecast.DataApi.Models;

public sealed class InjuryReport
{
    public int Id { get; set; }
    public int Season { get; set; }
    public int Week { get; set; }
    public required string TeamCode { get; set; }
    public required string PlayerName { get; set; }
    public required string Injury { get; set; }
    public required string Position { get; set; }
    public required string PracticeStatus { get; set; }
    public required string Status { get; set; }
    public DateTime ReportDateUtc { get; set; }
    public required string SourceUrl { get; set; }
}
