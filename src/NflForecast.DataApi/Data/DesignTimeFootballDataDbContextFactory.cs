using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NflForecast.DataApi.Data;

public sealed class DesignTimeFootballDataDbContextFactory : IDesignTimeDbContextFactory<FootballDataDbContext>
{
    public FootballDataDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FootballDataDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=NflForecastFootballData;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False")
            .Options;
        return new FootballDataDbContext(options);
    }
}
