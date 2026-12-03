using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCycleDailyDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_NonEmpty",
                table: "CycleDays");

            migrationBuilder.AddColumn<int>(
                name: "Bleeding",
                table: "CycleDays",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MildSymptoms",
                table: "CycleDays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ModerateSymptoms",
                table: "CycleDays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MoodMask",
                table: "CycleDays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "CycleDays",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SevereSymptoms",
                table: "CycleDays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Preserve the existing single mood as the first selection; old symptom intensity stays unspecified.
            migrationBuilder.Sql("UPDATE [CycleDays] SET [MoodMask] = CONVERT(int, POWER(CONVERT(bigint, 2), [Mood] - 1)) WHERE [Mood] IS NOT NULL;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Bleeding",
                table: "CycleDays",
                sql: "[Bleeding] IS NULL OR [Bleeding] BETWEEN 1 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_MoodMask",
                table: "CycleDays",
                sql: "[MoodMask] BETWEEN 0 AND 4095");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_NonEmpty",
                table: "CycleDays",
                sql: "[Symptoms] <> 0 OR [MoodMask] <> 0 OR [Bleeding] IS NOT NULL OR [Note] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Severity",
                table: "CycleDays",
                sql: "[MildSymptoms] BETWEEN 0 AND 16383 AND [ModerateSymptoms] BETWEEN 0 AND 16383 AND [SevereSymptoms] BETWEEN 0 AND 16383 AND (([MildSymptoms] | [ModerateSymptoms] | [SevereSymptoms]) & ~[Symptoms]) = 0 AND ([MildSymptoms] & [ModerateSymptoms]) = 0 AND ([MildSymptoms] & [SevereSymptoms]) = 0 AND ([ModerateSymptoms] & [SevereSymptoms]) = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Bleeding",
                table: "CycleDays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_MoodMask",
                table: "CycleDays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_NonEmpty",
                table: "CycleDays");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Severity",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "Bleeding",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "MildSymptoms",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "ModerateSymptoms",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "MoodMask",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "SevereSymptoms",
                table: "CycleDays");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_NonEmpty",
                table: "CycleDays",
                sql: "[Symptoms] <> 0 OR [Mood] IS NOT NULL");
        }
    }
}
