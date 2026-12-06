namespace NflForecast.DataApi.Models;

public sealed class ScheduledGame
{
    public required string GameId { get; set; }
    public int Season { get; set; }
    public int Week { get; set; }
    public DateTime KickoffUtc { get; set; }
    public required string HomeTeamCode { get; set; }
    public required string AwayTeamCode { get; set; }
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
    public required string SourceUrl { get; set; }
}
