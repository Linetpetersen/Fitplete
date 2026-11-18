using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrainingExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Exercises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MuscleGroup = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Equipment = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exercises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exercises_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "CreatedByUserId", "Equipment", "MuscleGroup", "Name", "Notes" },
                values: new object[,]
                {
                    { new Guid("62db1d65-994e-4df6-b84d-000000000001"), null, "Barbell", "Chest", "Barbell Bench Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000002"), null, "Dumbbell", "Chest", "Dumbbell Bench Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000003"), null, "Dumbbell", "Chest", "Incline Dumbbell Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000004"), null, "Cable", "Chest", "Cable Chest Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000005"), null, "Cable", "Back", "Lat Pulldown", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000006"), null, "Cable", "Back", "Seated Cable Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000007"), null, "Bodyweight", "Back", "Pull Up", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000008"), null, "Barbell", "Back", "Barbell Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000009"), null, "Dumbbell", "Shoulders", "Dumbbell Shoulder Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000a"), null, "Cable", "Shoulders", "Cable Lateral Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000b"), null, "Cable", "Shoulders", "Face Pull", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000c"), null, "Dumbbell", "Biceps", "Dumbbell Biceps Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000d"), null, "Cable", "Triceps", "Cable Triceps Pushdown", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000e"), null, "Barbell", "Quadriceps", "Barbell Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000000f"), null, "Machine", "Quadriceps", "Leg Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000010"), null, "Machine", "Quadriceps", "Leg Extension", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000011"), null, "Barbell", "Hamstrings", "Romanian Deadlift", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000012"), null, "Machine", "Hamstrings", "Leg Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000013"), null, "Dumbbell", "Glutes", "Bulgarian Split Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000014"), null, "Cable", "Glutes", "Cable Pull Through", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000015"), null, "Cable", "Glutes", "Glute Kickback", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000016"), null, "Machine", "Calves", "Standing Calf Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000017"), null, "Bodyweight", "Core", "Plank", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000018"), null, "Cable", "Core", "Cable Crunch", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000019"), null, "Barbell", "FullBody", "Deadlift", null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_CreatedByUserId_Name",
                table: "Exercises",
                columns: new[] { "CreatedByUserId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_MuscleGroup_Name",
                table: "Exercises",
                columns: new[] { "MuscleGroup", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_Name",
                table: "Exercises",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Exercises");
        }
    }
}
