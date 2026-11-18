using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExerciseSpecificRest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RestSeconds",
                table: "WorkoutTemplateExercises",
                type: "int",
                nullable: false,
                defaultValue: 120);

            migrationBuilder.AddColumn<Guid>(
                name: "RestExerciseId",
                table: "WorkoutSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RestSeconds",
                table: "WorkoutSessionExercises",
                type: "int",
                nullable: false,
                defaultValue: 120);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RestSeconds",
                table: "WorkoutTemplateExercises");

            migrationBuilder.DropColumn(
                name: "RestExerciseId",
                table: "WorkoutSessions");

            migrationBuilder.DropColumn(
                name: "RestSeconds",
                table: "WorkoutSessionExercises");
        }
    }
}
