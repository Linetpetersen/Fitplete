using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fitplete.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNutritionGoalsAndCatalogIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Recipes_CreatedByUserId",
                table: "Recipes");

            migrationBuilder.DropIndex(
                name: "IX_Foods_CreatedByUserId",
                table: "Foods");

            migrationBuilder.CreateTable(
                name: "NutritionGoals",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Calories = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Protein = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Carbohydrates = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Fat = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Fiber = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NutritionGoals", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_NutritionGoals_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_Owner_Name",
                table: "Recipes",
                columns: new[] { "CreatedByUserId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_MealEntries_User_Source_LastAdded",
                table: "MealEntries",
                columns: new[] { "UserId", "ItemType", "SourceId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Foods_Owner_Name",
                table: "Foods",
                columns: new[] { "CreatedByUserId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NutritionGoals");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_Owner_Name",
                table: "Recipes");

            migrationBuilder.DropIndex(
                name: "IX_MealEntries_User_Source_LastAdded",
                table: "MealEntries");

            migrationBuilder.DropIndex(
                name: "IX_Foods_Owner_Name",
                table: "Foods");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_CreatedByUserId",
                table: "Recipes",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Foods_CreatedByUserId",
                table: "Foods",
                column: "CreatedByUserId");
        }
    }
}
