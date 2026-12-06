using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NflForecast.DataApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialFootballData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "Games",
                columns: table => new
                {
                    GameId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Season = table.Column<int>(type: "int", nullable: false),
                    Week = table.Column<int>(type: "int", nullable: false),
                    KickoffUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HomeTeamCode = table.Column<string>(type: "nvarchar(3)", nullable: false),
                    AwayTeamCode = table.Column<string>(type: "nvarchar(3)", nullable: false),
                    HomeScore = table.Column<int>(type: "int", nullable: true),
                    AwayScore = table.Column<int>(type: "int", nullable: true),
                    SourceUrl = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Games", x => x.GameId);
                    table.ForeignKey(
                        name: "FK_Games_Teams_AwayTeamCode",
                        column: x => x.AwayTeamCode,
                        principalTable: "Teams",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Games_Teams_HomeTeamCode",
                        column: x => x.HomeTeamCode,
                        principalTable: "Teams",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InjuryReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Season = table.Column<int>(type: "int", nullable: false),
                    Week = table.Column<int>(type: "int", nullable: false),
                    TeamCode = table.Column<string>(type: "nvarchar(3)", nullable: false),
                    PlayerName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Position = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReportDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SourceUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InjuryReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InjuryReports_Teams_TeamCode",
                        column: x => x.TeamCode,
                        principalTable: "Teams",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeamWeekStats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Season = table.Column<int>(type: "int", nullable: false),
                    Week = table.Column<int>(type: "int", nullable: false),
                    TeamCode = table.Column<string>(type: "nvarchar(3)", nullable: false),
                    PointsForAverage = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PointsAgainstAverage = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    WinStreak = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamWeekStats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamWeekStats_Teams_TeamCode",
                        column: x => x.TeamCode,
                        principalTable: "Teams",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Games_AwayTeamCode",
                table: "Games",
                column: "AwayTeamCode");

            migrationBuilder.CreateIndex(
                name: "IX_Games_HomeTeamCode",
                table: "Games",
                column: "HomeTeamCode");

            migrationBuilder.CreateIndex(
                name: "IX_Games_Season_Week",
                table: "Games",
                columns: new[] { "Season", "Week" });

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_Season_Week_TeamCode",
                table: "InjuryReports",
                columns: new[] { "Season", "Week", "TeamCode" });

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_TeamCode",
                table: "InjuryReports",
                column: "TeamCode");

            migrationBuilder.CreateIndex(
                name: "IX_TeamWeekStats_Season_Week_TeamCode",
                table: "TeamWeekStats",
                columns: new[] { "Season", "Week", "TeamCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamWeekStats_TeamCode",
                table: "TeamWeekStats",
                column: "TeamCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Games");

            migrationBuilder.DropTable(
                name: "InjuryReports");

            migrationBuilder.DropTable(
                name: "TeamWeekStats");

            migrationBuilder.DropTable(
                name: "Teams");
        }
    }
}
