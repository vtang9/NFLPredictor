using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NflForecast.DataApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInjuryReportDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Injury",
                table: "InjuryReports",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PracticeStatus",
                table: "InjuryReports",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Injury",
                table: "InjuryReports");

            migrationBuilder.DropColumn(
                name: "PracticeStatus",
                table: "InjuryReports");
        }
    }
}
