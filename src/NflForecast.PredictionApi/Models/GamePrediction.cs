namespace NflForecast.PredictionApi.Models;

public sealed class GamePrediction
{
    public required string GameId { get; set; }
    public int Season { get; set; }
    public int Week { get; set; }
    public required string HomeTeamCode { get; set; }
    public required string AwayTeamCode { get; set; }
    public DateTime KickoffUtc { get; set; }
    public decimal HomeProjectedScore { get; set; }
    public decimal AwayProjectedScore { get; set; }
    public decimal HomeWinChance { get; set; }
    public decimal AwayWinChance { get; set; }
    public decimal ProjectedTotal { get; set; }
    public DateTime GeneratedAtUtc { get; set; }
    public required string ModelVersion { get; set; }
}
