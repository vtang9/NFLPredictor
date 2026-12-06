using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NflForecast.PredictionApi.Data;

public sealed class DesignTimePredictionDbContextFactory : IDesignTimeDbContextFactory<PredictionDbContext>
{
    public PredictionDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PredictionDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=NflForecastPredictions;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False")
            .Options;
        return new PredictionDbContext(options);
    }
}
