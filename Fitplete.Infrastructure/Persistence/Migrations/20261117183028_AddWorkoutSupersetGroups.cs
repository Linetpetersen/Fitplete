using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkoutSupersetGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SupersetGroup",
                table: "WorkoutTemplateExercises",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SupersetGroup",
                table: "WorkoutSessionExercises",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SupersetGroup",
                table: "WorkoutTemplateExercises");

            migrationBuilder.DropColumn(
                name: "SupersetGroup",
                table: "WorkoutSessionExercises");
        }
    }
}
