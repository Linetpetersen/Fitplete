using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCycleSymptomSeverity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CycleDays_Severity",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "MildSymptoms",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "ModerateSymptoms",
                table: "CycleDays");

            migrationBuilder.DropColumn(
                name: "SevereSymptoms",
                table: "CycleDays");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "SevereSymptoms",
                table: "CycleDays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CycleDays_Severity",
                table: "CycleDays",
                sql: "[MildSymptoms] BETWEEN 0 AND 16383 AND [ModerateSymptoms] BETWEEN 0 AND 16383 AND [SevereSymptoms] BETWEEN 0 AND 16383 AND (([MildSymptoms] | [ModerateSymptoms] | [SevereSymptoms]) & ~[Symptoms]) = 0 AND ([MildSymptoms] & [ModerateSymptoms]) = 0 AND ([MildSymptoms] & [SevereSymptoms]) = 0 AND ([ModerateSymptoms] & [SevereSymptoms]) = 0");
        }
    }
}
