using Fitplete.Domain.Account;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Persistence;

public sealed class FitpleteDbContext : DbContext
{
    public FitpleteDbContext(
        DbContextOptions<FitpleteDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<RefreshSession> RefreshSessions { get; set; } = null!;
    public DbSet<Food> Foods { get; set; } = null!;
    public DbSet<Recipe> Recipes { get; set; } = null!;
    public DbSet<RecipeIngredient> RecipeIngredients { get; set; } = null!;
    public DbSet<MealEntry> MealEntries { get; set; } = null!;
    public DbSet<NutritionGoal> NutritionGoals { get; set; } = null!;


    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(user => user.Id);

            entity.Property(user => user.Id)
                .ValueGeneratedNever();

            entity.Property(user => user.UserName)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(user => user.Email)
                .HasMaxLength(254)
                .IsRequired();

            entity.HasIndex(user => user.Email)
                .IsUnique();

            entity.Property(user => user.PasswordHash)
                .IsRequired();

            entity.Property(user => user.BirthDate)
                .HasColumnType("date");

            entity.Property(user => user.Gender)
                .HasMaxLength(50);

            entity.Property(user => user.HeightCm)
                .HasPrecision(6, 2);

            entity.Property(user => user.WeightKg)
                .HasPrecision(6, 2);

            entity.Property(user => user.CreatedAtUtc)
                .HasColumnType("datetime2");



            modelBuilder.Entity<RefreshSession>(entity =>
            {
                entity.ToTable("RefreshSessions");

                entity.HasKey(session => session.Id);

                entity.Property(session => session.Id)
                    .ValueGeneratedNever();

                entity.Property(session => session.UserId)
                    .IsRequired();

                entity.Property(session => session.TokenHash)
                    .HasMaxLength(64)
                    .IsUnicode(false)
                    .IsRequired();

                entity.HasIndex(session => session.TokenHash)
                    .IsUnique();

                entity.Property(session => session.CreatedAtUtc)
                    .HasColumnType("datetime2");

                entity.Property(session => session.ExpiresAtUtc)
                    .HasColumnType("datetime2");

                entity.Property(session => session.RevokedAtUtc)
                    .HasColumnType("datetime2");

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(session => session.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        });

        modelBuilder.Entity<Food>(entity =>
        {
            entity.ToTable("Foods");

            entity.HasKey(food => food.Id);

            entity.Property(food => food.Id)
                .ValueGeneratedNever();

            entity.Property(food => food.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(food => food.Name);
            entity.Property(food => food.Brand).HasMaxLength(100);
            entity.HasIndex(food => food.Brand).HasDatabaseName("IX_Foods_Brand");

            entity.Property(food => food.CaloriesPer100g)
                .HasPrecision(9, 3);

            entity.Property(food => food.ProteinPer100g)
                .HasPrecision(9, 3);

            entity.Property(food => food.CarbohydratesPer100g)
                .HasPrecision(9, 3);

            entity.Property(food => food.FatPer100g)
                .HasPrecision(9, 3);

            entity.Property(food => food.FiberPer100g)
                .HasPrecision(9, 3);

            entity.Property(food => food.CreatedByUserId)
                .IsRequired(false);

            entity.HasOne<Fitplete.Domain.Account.User>()
                .WithMany()
                .HasForeignKey(food => food.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.ToTable("Recipes");
            entity.HasKey(recipe => recipe.Id);
            entity.Property(recipe => recipe.Id).ValueGeneratedNever();
            entity.Property(recipe => recipe.Name).HasMaxLength(150).IsRequired();
            entity.Property(recipe => recipe.Portions).IsRequired();
            entity.HasIndex(recipe => recipe.Name);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(recipe => recipe.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(recipe => recipe.Ingredients)
                .WithOne()
                .HasForeignKey(ingredient => ingredient.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(recipe => recipe.Ingredients)
                .HasField("_ingredients")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<RecipeIngredient>(entity =>
        {
            entity.ToTable("RecipeIngredients");
            entity.HasKey(ingredient => new { ingredient.RecipeId, ingredient.FoodId });
            entity.Property(ingredient => ingredient.FoodId).ValueGeneratedNever();
            entity.Property(ingredient => ingredient.FoodNameSnapshot).HasMaxLength(Food.MaxDisplayNameLength).IsRequired();
            entity.Property(ingredient => ingredient.Grams).HasPrecision(12, 3);
            entity.Property(ingredient => ingredient.CaloriesPer100g)
                .HasColumnName("CaloriesPer100gSnapshot").HasPrecision(9, 3);
            entity.Property(ingredient => ingredient.ProteinPer100g)
                .HasColumnName("ProteinPer100gSnapshot").HasPrecision(9, 3);
            entity.Property(ingredient => ingredient.CarbohydratesPer100g)
                .HasColumnName("CarbohydratesPer100gSnapshot").HasPrecision(9, 3);
            entity.Property(ingredient => ingredient.FatPer100g)
                .HasColumnName("FatPer100gSnapshot").HasPrecision(9, 3);
            entity.Property(ingredient => ingredient.FiberPer100g)
                .HasColumnName("FiberPer100gSnapshot").HasPrecision(9, 3);
            // FoodId is historical: deleting a catalog food must leave its snapshot intact.
        });

        modelBuilder.Entity<MealEntry>(entity =>
        {
            entity.ToTable("MealEntries");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Id).ValueGeneratedNever();
            entity.Property(entry => entry.UserId).IsRequired();
            entity.Property(entry => entry.Date).HasColumnType("date").IsRequired();
            entity.Property(entry => entry.MealType).HasConversion<int>().IsRequired();
            entity.Property(entry => entry.ItemType).HasConversion<int>().IsRequired();
            entity.Property(entry => entry.SourceId).IsRequired();
            entity.Property(entry => entry.NameSnapshot).HasMaxLength(Food.MaxDisplayNameLength).IsRequired();
            entity.Property(entry => entry.Amount).HasPrecision(12, 3);
            entity.Property(entry => entry.IsConsumed).IsRequired();
            entity.Property(entry => entry.CreatedAtUtc).HasColumnType("datetime2");
            entity.Property(entry => entry.CaloriesPerUnit).HasPrecision(18, 6);
            entity.Property(entry => entry.ProteinPerUnit).HasPrecision(18, 6);
            entity.Property(entry => entry.CarbohydratesPerUnit).HasPrecision(18, 6);
            entity.Property(entry => entry.FatPerUnit).HasPrecision(18, 6);
            entity.Property(entry => entry.FiberPerUnit).HasPrecision(18, 6);
            entity.HasIndex(entry => new { entry.UserId, entry.Date });
            entity.HasOne<User>().WithMany().HasForeignKey(entry => entry.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            // SourceId intentionally has no FK: meals outlive catalog edits and deletion.
        });

        modelBuilder.Entity<NutritionGoal>(entity =>
        {
            entity.ToTable("NutritionGoals");
            entity.HasKey(goal => goal.UserId);
            entity.Property(goal => goal.UserId).ValueGeneratedNever();
            entity.Property(goal => goal.Calories).HasPrecision(9, 2);
            entity.Property(goal => goal.Protein).HasPrecision(9, 2);
            entity.Property(goal => goal.Carbohydrates).HasPrecision(9, 2);
            entity.Property(goal => goal.Fat).HasPrecision(9, 2);
            entity.Property(goal => goal.Fiber).HasPrecision(9, 2);
            entity.Property(goal => goal.UpdatedAtUtc).HasColumnType("datetime2");
            entity.HasOne<User>().WithOne().HasForeignKey<NutritionGoal>(goal => goal.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Food>().HasIndex(food => new { food.CreatedByUserId, food.Name })
            .HasDatabaseName("IX_Foods_Owner_Name");
        modelBuilder.Entity<Recipe>().HasIndex(recipe => new { recipe.CreatedByUserId, recipe.Name })
            .HasDatabaseName("IX_Recipes_Owner_Name");
        modelBuilder.Entity<MealEntry>()
            .HasIndex(entry => new { entry.UserId, entry.ItemType, entry.SourceId, entry.CreatedAtUtc })
            .HasDatabaseName("IX_MealEntries_User_Source_LastAdded");
    }
}
