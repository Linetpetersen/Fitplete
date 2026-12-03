using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpectedMenstruationAndMoreEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Mood",
                table: "CycleDays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Symptoms",
                table: "CycleDays");

            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpectedEndDate",
                table: "MenstrualPeriods",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TypicalPeriodLength",
                table: "CycleProfiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenstrualPeriods_ExpectedEnd",
                table: "MenstrualPeriods",
                sql: "[ExpectedEndDate] IS NULL OR [ExpectedEndDate] >= [StartDate]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleProfiles_PeriodLength",
                table: "CycleProfiles",
                sql: "[TypicalPeriodLength] IS NULL OR [TypicalPeriodLength] BETWEEN 1 AND 30");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Mood",
                table: "CycleDays",
                sql: "[Mood] IS NULL OR [Mood] BETWEEN 1 AND 12");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Symptoms",
                table: "CycleDays",
                sql: "[Symptoms] BETWEEN 0 AND 16383");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MenstrualPeriods_ExpectedEnd",
                table: "MenstrualPeriods");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleProfiles_PeriodLength",
                table: "CycleProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Mood",
                table: "CycleDays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Symptoms",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "ExpectedEndDate",
                table: "MenstrualPeriods");

            migrationBuilder.DropColumn(
                name: "TypicalPeriodLength",
                table: "CycleProfiles");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Mood",
                table: "CycleDays",
                sql: "[Mood] IS NULL OR [Mood] BETWEEN 1 AND 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Symptoms",
                table: "CycleDays",
                sql: "[Symptoms] BETWEEN 0 AND 63");
        }
    }
}
