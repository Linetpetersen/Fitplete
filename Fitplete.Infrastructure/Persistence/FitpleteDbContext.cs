using Fitplete.Domain.Account;
using Fitplete.Domain.Cycle;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using Fitplete.Domain.Training;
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
    public DbSet<CycleProfile> CycleProfiles { get; set; } = null!;
    public DbSet<MenstrualPeriod> MenstrualPeriods { get; set; } = null!;
    public DbSet<CycleDay> CycleDays { get; set; } = null!;
    public DbSet<RefreshSession> RefreshSessions { get; set; } = null!;
    public DbSet<Food> Foods { get; set; } = null!;
    public DbSet<Recipe> Recipes { get; set; } = null!;
    public DbSet<RecipeIngredient> RecipeIngredients { get; set; } = null!;
    public DbSet<MealEntry> MealEntries { get; set; } = null!;
    public DbSet<NutritionGoal> NutritionGoals { get; set; } = null!;
    public DbSet<Exercise> Exercises { get; set; } = null!;
    public DbSet<WorkoutTemplate> WorkoutTemplates { get; set; } = null!;
    public DbSet<WorkoutTemplateExercise> WorkoutTemplateExercises { get; set; } = null!;
    public DbSet<WorkoutTemplateSet> WorkoutTemplateSets { get; set; } = null!;
    public DbSet<WorkoutSession> WorkoutSessions { get; set; } = null!;
    public DbSet<WorkoutSessionExercise> WorkoutSessionExercises { get; set; } = null!;
    public DbSet<WorkoutSessionSet> WorkoutSessionSets { get; set; } = null!;


    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CycleProfile>(entity =>
        {
            entity.ToTable("CycleProfiles", table =>
            {
                table.HasCheckConstraint("CK_CycleProfiles_Length", "[TypicalCycleLength] IS NULL OR [TypicalCycleLength] BETWEEN 1 AND 365");
                table.HasCheckConstraint("CK_CycleProfiles_Revision", "[Revision] >= 1");
                table.HasCheckConstraint("CK_CycleProfiles_PeriodLength", "[TypicalPeriodLength] IS NULL OR [TypicalPeriodLength] BETWEEN 1 AND 30");
            });
            entity.HasKey(p => p.UserId);
            entity.Property(p => p.UserId).ValueGeneratedNever();
            entity.Property(p => p.Revision).HasDefaultValue(1).IsConcurrencyToken();
            entity.Property(p => p.UseAutomaticPrediction).HasDefaultValue(false);
            entity.HasOne<User>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MenstrualPeriod>(entity =>
        {
            entity.ToTable("MenstrualPeriods", table =>
            {
                table.HasCheckConstraint("CK_MenstrualPeriods_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                table.HasCheckConstraint("CK_MenstrualPeriods_ExpectedEnd", "[ExpectedEndDate] IS NULL OR [ExpectedEndDate] >= [StartDate]");
            });
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.StartDate).HasColumnType("date");
            entity.Property(p => p.EndDate).HasColumnType("date");
            entity.Property(p => p.ExpectedEndDate).HasColumnType("date");
            entity.HasIndex(p => new { p.UserId, p.StartDate }).IsUnique();
            entity.HasOne<CycleProfile>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CycleDay>(entity =>
        {
            entity.ToTable("CycleDays", table =>
            {
                table.HasCheckConstraint("CK_CycleDays_Symptoms", "[Symptoms] BETWEEN 0 AND 16383");
                table.HasCheckConstraint("CK_CycleDays_Mood", "[Mood] IS NULL OR [Mood] BETWEEN 1 AND 12");
                table.HasCheckConstraint("CK_CycleDays_NonEmpty", "[Symptoms] <> 0 OR [MoodMask] <> 0 OR [Bleeding] IS NOT NULL OR [Note] IS NOT NULL");
                table.HasCheckConstraint("CK_CycleDays_MoodMask", "[MoodMask] BETWEEN 0 AND 4095");
                table.HasCheckConstraint("CK_CycleDays_Bleeding", "[Bleeding] IS NULL OR [Bleeding] BETWEEN 1 AND 4");
            });
            entity.HasKey(d => new { d.UserId, d.Date });
            entity.Property(d => d.Date).HasColumnType("date");
            entity.Property(d => d.MoodMask).HasDefaultValue(0);
            entity.Property(d => d.Note).HasMaxLength(CycleDay.MaxNoteLength);
            entity.Ignore(d => d.Moods);
            entity.Ignore(d => d.HasEntries);
            entity.HasOne<CycleProfile>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        });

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

            entity.Property(user => user.FailedLoginCount).HasDefaultValue(0);
            entity.Property(user => user.FailedLoginWindowStartedAtUtc).HasColumnType("datetime2");
            entity.Property(user => user.LoginLockedUntilUtc).HasColumnType("datetime2");
            entity.Property(user => user.LoginRevision).HasDefaultValue(0);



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

        modelBuilder.Entity<WorkoutSession>(entity =>
        {
            entity.ToTable("WorkoutSessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.Id).ValueGeneratedNever();
            entity.Property(session => session.Title).HasMaxLength(150).IsRequired();
            entity.Property(session => session.Notes).HasMaxLength(1000);
            entity.Property(session => session.WorkoutDate).HasColumnType("date");
            entity.Property(session => session.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(session => session.StartedAtUtc).HasColumnType("datetime2");
            entity.Property(session => session.UpdatedAtUtc).HasColumnType("datetime2");
            entity.Property(session => session.CompletedAtUtc).HasColumnType("datetime2");
            entity.Property(session => session.RestEndsAtUtc).HasColumnType("datetime2");
            entity.Property(session => session.RestExerciseId);
            entity.Property(session => session.Revision).IsConcurrencyToken();
            entity.HasIndex(session => new { session.UserId, session.WorkoutDate, session.Status });
            entity.HasIndex(session => new { session.UserId, session.Status })
                .IsUnique().HasFilter("[Status] = 'InProgress'");
            entity.HasOne<User>().WithMany().HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(session => session.Exercises).WithOne()
                .HasForeignKey(exercise => exercise.WorkoutSessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(session => session.Exercises)
                .HasField("_exercises").UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<WorkoutSessionExercise>(entity =>
        {
            entity.ToTable("WorkoutSessionExercises");
            entity.Property(exercise => exercise.SupersetGroup);
            entity.Property(exercise => exercise.RestSeconds).HasDefaultValue(WorkoutRestDuration.DefaultSeconds);
            entity.HasKey(exercise => exercise.Id);
            entity.Property(exercise => exercise.Id).ValueGeneratedNever();
            entity.Property(exercise => exercise.ExerciseNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(exercise => exercise.MuscleGroupSnapshot)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(exercise => exercise.EquipmentSnapshot)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(exercise => exercise.Notes).HasMaxLength(1000);
            entity.HasIndex(exercise => new { exercise.WorkoutSessionId, exercise.Position });
            entity.HasMany(exercise => exercise.Sets).WithOne()
                .HasForeignKey(set => set.WorkoutSessionExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(exercise => exercise.Sets)
                .HasField("_sets").UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<WorkoutSessionSet>(entity =>
        {
            entity.ToTable("WorkoutSessionSets");
            entity.HasKey(set => set.Id);
            entity.Property(set => set.Id).ValueGeneratedNever();
            entity.Property(set => set.WeightKg).HasPrecision(7, 2);
            entity.Property(set => set.Rpe).HasPrecision(3, 1);
            entity.Property(set => set.SetType)
                .HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasIndex(set => new { set.WorkoutSessionExerciseId, set.Position });
        });

        modelBuilder.Entity<WorkoutTemplate>(entity =>
        {
            entity.ToTable("WorkoutTemplates");
            entity.HasKey(template => template.Id);
            entity.Property(template => template.Id).ValueGeneratedNever();
            entity.Property(template => template.Title).HasMaxLength(150).IsRequired();
            entity.Property(template => template.Notes).HasMaxLength(1000);
            entity.Property(template => template.CreatedAtUtc).HasColumnType("datetime2");
            entity.Property(template => template.UpdatedAtUtc).HasColumnType("datetime2");
            entity.Property(template => template.Revision).HasDefaultValue(1).IsConcurrencyToken();
            entity.HasIndex(template => new { template.UserId, template.UpdatedAtUtc });
            entity.HasOne<User>().WithMany().HasForeignKey(template => template.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(template => template.Exercises).WithOne()
                .HasForeignKey(exercise => exercise.WorkoutTemplateId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(template => template.Exercises)
                .HasField("_exercises").UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<WorkoutTemplateExercise>(entity =>
        {
            entity.ToTable("WorkoutTemplateExercises");
            entity.Property(exercise => exercise.SupersetGroup);
            entity.Property(exercise => exercise.RestSeconds).HasDefaultValue(WorkoutRestDuration.DefaultSeconds);
            entity.HasKey(exercise => exercise.Id);
            entity.Property(exercise => exercise.Id).ValueGeneratedNever();
            entity.Property(exercise => exercise.ExerciseNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(exercise => exercise.MuscleGroupSnapshot)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(exercise => exercise.EquipmentSnapshot)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.HasIndex(exercise => new { exercise.WorkoutTemplateId, exercise.Position });
            entity.HasMany(exercise => exercise.Sets).WithOne()
                .HasForeignKey(set => set.WorkoutTemplateExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(exercise => exercise.Sets)
                .HasField("_sets").UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<WorkoutTemplateSet>(entity =>
        {
            entity.ToTable("WorkoutTemplateSets");
            entity.HasKey(set => set.Id);
            entity.Property(set => set.Id).ValueGeneratedNever();
            entity.Property(set => set.TargetWeightKg).HasPrecision(7, 2);
            entity.Property(set => set.SetType).HasConversion<string>().HasMaxLength(20)
                .HasDefaultValue(WorkoutSetType.Normal).HasSentinel(WorkoutSetType.Normal).IsRequired();
            entity.HasIndex(set => new { set.WorkoutTemplateExerciseId, set.Position });
        });

        modelBuilder.Entity<Exercise>(entity =>
        {
            entity.ToTable("Exercises");
            entity.HasKey(exercise => exercise.Id);
            entity.Property(exercise => exercise.Id).ValueGeneratedNever();
            entity.Property(exercise => exercise.Name).HasMaxLength(150).IsRequired();
            entity.Property(exercise => exercise.MuscleGroup)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(exercise => exercise.Equipment)
                .HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(exercise => exercise.Notes).HasMaxLength(500);
            entity.Property(exercise => exercise.CreatedByUserId).IsRequired(false);
            entity.HasIndex(exercise => exercise.Name);
            entity.HasIndex(exercise => new { exercise.CreatedByUserId, exercise.Name });
            entity.HasIndex(exercise => new { exercise.MuscleGroup, exercise.Name });
            entity.HasOne<User>().WithMany().HasForeignKey(exercise => exercise.CreatedByUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000001"), Name = "Barbell Bench Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000002"), Name = "Dumbbell Bench Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000003"), Name = "Incline Dumbbell Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000004"), Name = "Cable Chest Fly", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000005"), Name = "Lat Pulldown", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000006"), Name = "Seated Cable Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000007"), Name = "Pull Up", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000008"), Name = "Barbell Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000009"), Name = "Dumbbell Shoulder Press", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000a"), Name = "Cable Lateral Raise", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000b"), Name = "Face Pull", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000c"), Name = "Dumbbell Biceps Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000d"), Name = "Cable Triceps Pushdown", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000e"), Name = "Barbell Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000000f"), Name = "Leg Press", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000010"), Name = "Leg Extension", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000011"), Name = "Romanian Deadlift", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000012"), Name = "Leg Curl", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000013"), Name = "Bulgarian Split Squat", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000014"), Name = "Cable Pull Through", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000015"), Name = "Glute Kickback", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000016"), Name = "Standing Calf Raise", MuscleGroup = MuscleGroup.Calves, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000017"), Name = "Plank", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000018"), Name = "Cable Crunch", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000019"), Name = "Deadlift", MuscleGroup = MuscleGroup.FullBody, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001a"), Name = "Barbell Incline Bench Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001b"), Name = "Machine Chest Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001c"), Name = "Push Up", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001d"), Name = "Chest Dip", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001e"), Name = "Pec Deck Fly", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000001f"), Name = "Dumbbell Chest Fly", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000020"), Name = "Decline Bench Press", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000021"), Name = "Low To High Cable Fly", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000022"), Name = "High To Low Cable Fly", MuscleGroup = MuscleGroup.Chest, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000023"), Name = "Neutral Grip Lat Pulldown", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000024"), Name = "Single Arm Cable Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000025"), Name = "Chest Supported Dumbbell Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000026"), Name = "T Bar Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000027"), Name = "Assisted Pull Up", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000028"), Name = "Straight Arm Pulldown", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000029"), Name = "Reverse Grip Lat Pulldown", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002a"), Name = "Machine Row", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002b"), Name = "Chin Up", MuscleGroup = MuscleGroup.Back, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002c"), Name = "Seated Dumbbell Shoulder Press", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002d"), Name = "Machine Shoulder Press", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002e"), Name = "Barbell Overhead Press", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000002f"), Name = "Dumbbell Lateral Raise", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000030"), Name = "Reverse Pec Deck", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000031"), Name = "Dumbbell Rear Delt Fly", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000032"), Name = "Front Raise", MuscleGroup = MuscleGroup.Shoulders, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000033"), Name = "Incline Dumbbell Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000034"), Name = "Hammer Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000035"), Name = "Preacher Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000036"), Name = "Barbell Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000037"), Name = "Cable Biceps Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000038"), Name = "Concentration Curl", MuscleGroup = MuscleGroup.Biceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000039"), Name = "Overhead Cable Triceps Extension", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003a"), Name = "Skull Crusher", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003b"), Name = "Dumbbell Triceps Extension", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003c"), Name = "Close Grip Bench Press", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003d"), Name = "Assisted Triceps Dip", MuscleGroup = MuscleGroup.Triceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003e"), Name = "Wrist Curl", MuscleGroup = MuscleGroup.Forearms, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000003f"), Name = "Reverse Wrist Curl", MuscleGroup = MuscleGroup.Forearms, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000040"), Name = "Hack Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000041"), Name = "Front Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000042"), Name = "Goblet Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000043"), Name = "Walking Lunge", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000044"), Name = "Smith Machine Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000045"), Name = "Step Up", MuscleGroup = MuscleGroup.Quadriceps, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000046"), Name = "Seated Leg Curl", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000047"), Name = "Lying Leg Curl", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000048"), Name = "Stiff Leg Deadlift", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000049"), Name = "Good Morning", MuscleGroup = MuscleGroup.Hamstrings, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004a"), Name = "Barbell Hip Thrust", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Barbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004b"), Name = "Glute Bridge", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004c"), Name = "Smith Machine Reverse Lunge", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004d"), Name = "Hip Abduction Machine", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004e"), Name = "Cable Hip Abduction", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Cable, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-00000000004f"), Name = "45 Degree Back Extension", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000050"), Name = "Single Leg Romanian Deadlift", MuscleGroup = MuscleGroup.Glutes, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000051"), Name = "Seated Calf Raise", MuscleGroup = MuscleGroup.Calves, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000052"), Name = "Leg Press Calf Raise", MuscleGroup = MuscleGroup.Calves, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000053"), Name = "Hanging Leg Raise", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000054"), Name = "Reverse Crunch", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Bodyweight, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000055"), Name = "Abdominal Crunch Machine", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Machine, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000056"), Name = "Ab Wheel Rollout", MuscleGroup = MuscleGroup.Core, Equipment = EquipmentType.Other, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000057"), Name = "Kettlebell Swing", MuscleGroup = MuscleGroup.FullBody, Equipment = EquipmentType.Kettlebell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000058"), Name = "Farmer Carry", MuscleGroup = MuscleGroup.FullBody, Equipment = EquipmentType.Dumbbell, CreatedByUserId = (Guid?)null, Notes = (string?)null },
                new { Id = Guid.Parse("62db1d65-994e-4df6-b84d-000000000059"), Name = "Trap Bar Deadlift", MuscleGroup = MuscleGroup.FullBody, Equipment = EquipmentType.Other, CreatedByUserId = (Guid?)null, Notes = (string?)null });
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
            entity.Property(recipe => recipe.Revision).HasDefaultValue(1).IsConcurrencyToken();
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
