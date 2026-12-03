using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCycleTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CycleProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TypicalCycleLength = table.Column<int>(type: "int", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CycleProfiles", x => x.UserId);
                    table.CheckConstraint("CK_CycleProfiles_Length", "[TypicalCycleLength] IS NULL OR [TypicalCycleLength] BETWEEN 1 AND 365");
                    table.CheckConstraint("CK_CycleProfiles_Revision", "[Revision] >= 1");
                    table.ForeignKey(
                        name: "FK_CycleProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CycleDays",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Symptoms = table.Column<int>(type: "int", nullable: false),
                    Mood = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CycleDays", x => new { x.UserId, x.Date });
                    table.CheckConstraint("CK_CycleDays_Mood", "[Mood] IS NULL OR [Mood] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_CycleDays_NonEmpty", "[Symptoms] <> 0 OR [Mood] IS NOT NULL");
                    table.CheckConstraint("CK_CycleDays_Symptoms", "[Symptoms] BETWEEN 0 AND 63");
                    table.ForeignKey(
                        name: "FK_CycleDays_CycleProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "CycleProfiles",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenstrualPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenstrualPeriods", x => x.Id);
                    table.CheckConstraint("CK_MenstrualPeriods_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                    table.ForeignKey(
                        name: "FK_MenstrualPeriods_CycleProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "CycleProfiles",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MenstrualPeriods_UserId_StartDate",
                table: "MenstrualPeriods",
                columns: new[] { "UserId", "StartDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CycleDays");

            migrationBuilder.DropTable(
                name: "MenstrualPeriods");

            migrationBuilder.DropTable(
                name: "CycleProfiles");
        }
    }
}
