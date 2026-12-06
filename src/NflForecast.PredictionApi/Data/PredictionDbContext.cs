using Microsoft.EntityFrameworkCore;
using NflForecast.PredictionApi.Models;

namespace NflForecast.PredictionApi.Data;

public sealed class PredictionDbContext(DbContextOptions<PredictionDbContext> options) : DbContext(options)
{
    public DbSet<GamePrediction> Predictions => Set<GamePrediction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GamePrediction>().HasKey(prediction => prediction.GameId);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.GameId).HasMaxLength(40);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.HomeTeamCode).HasMaxLength(3);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.AwayTeamCode).HasMaxLength(3);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.ModelVersion).HasMaxLength(40);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.HomeProjectedScore).HasPrecision(5, 1);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.AwayProjectedScore).HasPrecision(5, 1);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.HomeWinChance).HasPrecision(5, 1);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.AwayWinChance).HasPrecision(5, 1);
        modelBuilder.Entity<GamePrediction>().Property(prediction => prediction.ProjectedTotal).HasPrecision(5, 1);
        modelBuilder.Entity<GamePrediction>().HasIndex(prediction => new { prediction.Season, prediction.Week });
    }
}
