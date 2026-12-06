using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NflForecast.PredictionApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialPredictions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    GameId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Season = table.Column<int>(type: "int", nullable: false),
                    Week = table.Column<int>(type: "int", nullable: false),
                    HomeTeamCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    AwayTeamCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    KickoffUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HomeProjectedScore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AwayProjectedScore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HomeWinChance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AwayWinChance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ProjectedTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.GameId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_Season_Week",
                table: "Predictions",
                columns: new[] { "Season", "Week" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Predictions");
        }
    }
}
