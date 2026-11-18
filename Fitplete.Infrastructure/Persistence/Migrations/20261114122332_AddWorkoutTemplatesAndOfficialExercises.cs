using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkoutTemplatesAndOfficialExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkoutTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkoutTemplates_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutTemplateExercises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkoutTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseNameSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MuscleGroupSnapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EquipmentSnapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutTemplateExercises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkoutTemplateExercises_WorkoutTemplates_WorkoutTemplateId",
                        column: x => x.WorkoutTemplateId,
                        principalTable: "WorkoutTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutTemplateSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkoutTemplateExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    TargetRepetitions = table.Column<int>(type: "int", nullable: false),
                    TargetWeightKg = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutTemplateSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkoutTemplateSets_WorkoutTemplateExercises_WorkoutTemplateExerciseId",
                        column: x => x.WorkoutTemplateExerciseId,
                        principalTable: "WorkoutTemplateExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "CreatedByUserId", "Equipment", "MuscleGroup", "Name", "Notes" },
                values: new object[,]
                {
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001a"), null, "Barbell", "Chest", "Barbell Incline Bench Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001b"), null, "Machine", "Chest", "Machine Chest Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001c"), null, "Bodyweight", "Chest", "Push Up", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001d"), null, "Bodyweight", "Chest", "Chest Dip", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001e"), null, "Machine", "Chest", "Pec Deck Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000001f"), null, "Dumbbell", "Chest", "Dumbbell Chest Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000020"), null, "Barbell", "Chest", "Decline Bench Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000021"), null, "Cable", "Chest", "Low To High Cable Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000022"), null, "Cable", "Chest", "High To Low Cable Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000023"), null, "Cable", "Back", "Neutral Grip Lat Pulldown", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000024"), null, "Cable", "Back", "Single Arm Cable Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000025"), null, "Dumbbell", "Back", "Chest Supported Dumbbell Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000026"), null, "Machine", "Back", "T Bar Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000027"), null, "Machine", "Back", "Assisted Pull Up", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000028"), null, "Cable", "Back", "Straight Arm Pulldown", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000029"), null, "Cable", "Back", "Reverse Grip Lat Pulldown", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002a"), null, "Machine", "Back", "Machine Row", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002b"), null, "Bodyweight", "Back", "Chin Up", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002c"), null, "Dumbbell", "Shoulders", "Seated Dumbbell Shoulder Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002d"), null, "Machine", "Shoulders", "Machine Shoulder Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002e"), null, "Barbell", "Shoulders", "Barbell Overhead Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000002f"), null, "Dumbbell", "Shoulders", "Dumbbell Lateral Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000030"), null, "Machine", "Shoulders", "Reverse Pec Deck", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000031"), null, "Dumbbell", "Shoulders", "Dumbbell Rear Delt Fly", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000032"), null, "Dumbbell", "Shoulders", "Front Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000033"), null, "Dumbbell", "Biceps", "Incline Dumbbell Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000034"), null, "Dumbbell", "Biceps", "Hammer Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000035"), null, "Machine", "Biceps", "Preacher Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000036"), null, "Barbell", "Biceps", "Barbell Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000037"), null, "Cable", "Biceps", "Cable Biceps Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000038"), null, "Dumbbell", "Biceps", "Concentration Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000039"), null, "Cable", "Triceps", "Overhead Cable Triceps Extension", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003a"), null, "Barbell", "Triceps", "Skull Crusher", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003b"), null, "Dumbbell", "Triceps", "Dumbbell Triceps Extension", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003c"), null, "Barbell", "Triceps", "Close Grip Bench Press", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003d"), null, "Machine", "Triceps", "Assisted Triceps Dip", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003e"), null, "Dumbbell", "Forearms", "Wrist Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000003f"), null, "Dumbbell", "Forearms", "Reverse Wrist Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000040"), null, "Machine", "Quadriceps", "Hack Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000041"), null, "Barbell", "Quadriceps", "Front Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000042"), null, "Dumbbell", "Quadriceps", "Goblet Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000043"), null, "Dumbbell", "Quadriceps", "Walking Lunge", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000044"), null, "Machine", "Quadriceps", "Smith Machine Squat", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000045"), null, "Dumbbell", "Quadriceps", "Step Up", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000046"), null, "Machine", "Hamstrings", "Seated Leg Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000047"), null, "Machine", "Hamstrings", "Lying Leg Curl", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000048"), null, "Barbell", "Hamstrings", "Stiff Leg Deadlift", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000049"), null, "Barbell", "Hamstrings", "Good Morning", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004a"), null, "Barbell", "Glutes", "Barbell Hip Thrust", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004b"), null, "Bodyweight", "Glutes", "Glute Bridge", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004c"), null, "Machine", "Glutes", "Smith Machine Reverse Lunge", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004d"), null, "Machine", "Glutes", "Hip Abduction Machine", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004e"), null, "Cable", "Glutes", "Cable Hip Abduction", null },
                    { new Guid("62db1d65-994e-4df6-b84d-00000000004f"), null, "Bodyweight", "Glutes", "45 Degree Back Extension", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000050"), null, "Dumbbell", "Glutes", "Single Leg Romanian Deadlift", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000051"), null, "Machine", "Calves", "Seated Calf Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000052"), null, "Machine", "Calves", "Leg Press Calf Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000053"), null, "Bodyweight", "Core", "Hanging Leg Raise", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000054"), null, "Bodyweight", "Core", "Reverse Crunch", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000055"), null, "Machine", "Core", "Abdominal Crunch Machine", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000056"), null, "Other", "Core", "Ab Wheel Rollout", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000057"), null, "Kettlebell", "FullBody", "Kettlebell Swing", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000058"), null, "Dumbbell", "FullBody", "Farmer Carry", null },
                    { new Guid("62db1d65-994e-4df6-b84d-000000000059"), null, "Other", "FullBody", "Trap Bar Deadlift", null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutTemplateExercises_WorkoutTemplateId_Position",
                table: "WorkoutTemplateExercises",
                columns: new[] { "WorkoutTemplateId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutTemplates_UserId_UpdatedAtUtc",
                table: "WorkoutTemplates",
                columns: new[] { "UserId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutTemplateSets_WorkoutTemplateExerciseId_Position",
                table: "WorkoutTemplateSets",
                columns: new[] { "WorkoutTemplateExerciseId", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkoutTemplateSets");

            migrationBuilder.DropTable(
                name: "WorkoutTemplateExercises");

            migrationBuilder.DropTable(
                name: "WorkoutTemplates");

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001a"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001b"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001c"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001d"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001e"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000001f"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000020"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000021"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000022"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000023"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000024"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000025"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000026"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000027"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000028"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000029"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002a"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002b"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002c"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002d"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002e"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000002f"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000030"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000031"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000032"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000033"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000034"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000035"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000036"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000037"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000038"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000039"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003a"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003b"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003c"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003d"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003e"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000003f"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000040"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000041"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000042"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000043"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000044"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000045"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000046"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000047"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000048"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000049"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004a"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004b"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004c"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004d"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004e"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-00000000004f"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000050"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000051"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000052"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000053"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000054"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000055"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000056"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000057"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000058"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("62db1d65-994e-4df6-b84d-000000000059"));
        }
    }
}
