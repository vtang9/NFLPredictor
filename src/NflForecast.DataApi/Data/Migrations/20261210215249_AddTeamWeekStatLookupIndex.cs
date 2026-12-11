using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NflForecast.DataApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamWeekStatLookupIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_TeamWeekStats_Season_Week",
                table: "TeamWeekStats",
                columns: new[] { "Season", "Week" },
                descending: new[] { true, true })
                .Annotation("SqlServer:Include", new[] { "TeamCode", "PointsForAverage", "PointsAgainstAverage", "WinStreak", "Source", "SourceUrl" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TeamWeekStats_Season_Week",
                table: "TeamWeekStats");
        }
    }
}
