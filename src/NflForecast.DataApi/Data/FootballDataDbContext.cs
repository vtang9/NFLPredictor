using Microsoft.EntityFrameworkCore;
using NflForecast.DataApi.Models;

namespace NflForecast.DataApi.Data;

public sealed class FootballDataDbContext(DbContextOptions<FootballDataDbContext> options) : DbContext(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<ScheduledGame> Games => Set<ScheduledGame>();
    public DbSet<TeamWeekStat> TeamWeekStats => Set<TeamWeekStat>();
    public DbSet<InjuryReport> InjuryReports => Set<InjuryReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // These rules help SQL reject typos and keep each team's stats unique for a given week.
        modelBuilder.Entity<Team>().HasKey(team => team.Code);
        modelBuilder.Entity<Team>().Property(team => team.Code).HasMaxLength(3);
        modelBuilder.Entity<Team>().Property(team => team.Name).HasMaxLength(80);

        modelBuilder.Entity<ScheduledGame>().HasKey(game => game.GameId);
        modelBuilder.Entity<ScheduledGame>().Property(game => game.GameId).HasMaxLength(40);
        modelBuilder.Entity<ScheduledGame>().HasOne<Team>().WithMany().HasForeignKey(game => game.HomeTeamCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScheduledGame>().HasOne<Team>().WithMany().HasForeignKey(game => game.AwayTeamCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScheduledGame>().HasIndex(game => new { game.Season, game.Week });

        modelBuilder.Entity<TeamWeekStat>().HasIndex(stat => new { stat.Season, stat.Week, stat.TeamCode }).IsUnique();
        modelBuilder.Entity<TeamWeekStat>().HasIndex(stat => new { stat.Season, stat.Week })
            .IsDescending(true, true)
            .IncludeProperties(stat => new
            {
                stat.TeamCode,
                stat.PointsForAverage,
                stat.PointsAgainstAverage,
                stat.WinStreak,
                stat.Source,
                stat.SourceUrl
            });
        modelBuilder.Entity<TeamWeekStat>().HasOne<Team>().WithMany().HasForeignKey(stat => stat.TeamCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TeamWeekStat>().Property(stat => stat.PointsForAverage).HasPrecision(5, 2);
        modelBuilder.Entity<TeamWeekStat>().Property(stat => stat.PointsAgainstAverage).HasPrecision(5, 2);
        modelBuilder.Entity<TeamWeekStat>().Property(stat => stat.Source).HasMaxLength(80);
        modelBuilder.Entity<TeamWeekStat>().Property(stat => stat.SourceUrl).HasMaxLength(500);

        modelBuilder.Entity<InjuryReport>().HasOne<Team>().WithMany().HasForeignKey(injury => injury.TeamCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InjuryReport>().HasIndex(injury => new { injury.Season, injury.Week, injury.TeamCode });
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.PlayerName).HasMaxLength(120);
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.Injury).HasMaxLength(120);
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.Position).HasMaxLength(12);
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.PracticeStatus).HasMaxLength(40);
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.Status).HasMaxLength(20);
        modelBuilder.Entity<InjuryReport>().Property(injury => injury.SourceUrl).HasMaxLength(500);
    }
}
