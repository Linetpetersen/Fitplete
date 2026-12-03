using System.Net;
using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Cycle;
using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Goals.DTOs;
using Fitplete.Application.Nutrition.Meals.DTOs;
using Fitplete.Application.Training.DTOs;
using Fitplete.Domain.Cycle;
using Fitplete.Domain.Nutrition.Meals;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Tests.Integration;

[TestFixture]
public sealed class AccountDeletionIntegrationTests : SqlApiTestBase
{
    private static readonly DateOnly DiaryDate = new(2025, 6, 12);

    [Test]
    public async Task DeletePopulatedAccount_RemovesPrivateDataAndKeepsSharedCatalogAndOtherUsers()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var ownerData = await PopulateAsync(owner);
        var otherData = await PopulateAsync(other);
        var sharedMeal = await AddMealAsync(other, DiaryDate, MealItemType.Recipe, ownerData.RecipeId);

        await using (var before = OpenDatabase())
        {
            await AssertPrivateRowsAsync(before, owner, ownerData, 1);
            await AssertPrivateRowsAsync(before, other, otherData, 1, expectedMeals: 2);
        }

        using var foreignPeriod = await SendAsync(HttpMethod.Get, $"/api/cycle/periods/{ownerData.PeriodId}", accessToken: other.AccessToken);
        using var foreignWorkout = await SendAsync(HttpMethod.Get, $"/api/workout-sessions/{ownerData.SessionId}", accessToken: other.AccessToken);
        Assert.That(foreignPeriod.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(foreignWorkout.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        using var deleted = await SendAsync(HttpMethod.Delete, "/api/account/me", accessToken: owner.AccessToken);
        Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        using var refresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", new RefreshTokenRequest(owner.RefreshToken));
        Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        using var otherRefresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", new RefreshTokenRequest(other.RefreshToken));
        Assert.That(otherRefresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        await using var after = OpenDatabase();
        await AssertPrivateRowsAsync(after, owner, ownerData, 0);
        // The successful refresh left the other account with one active session and one revoked row.
        await AssertPrivateRowsAsync(after, other, otherData, 1, expectedMeals: 2, expectedSessions: 2);

        var sharedFood = await GetAsync<FoodResponse>($"/api/foods/{ownerData.FoodId}", other);
        var sharedRecipe = await GetAsync<RecipeResponse>($"/api/recipes/{ownerData.RecipeId}", other);
        var preservedMeal = await GetAsync<MealEntryResponse>($"/api/meals/{sharedMeal.Id}", other);
        Assert.That(sharedFood.CreatedByUserId, Is.Null);
        Assert.That(sharedRecipe.CreatedByUserId, Is.Null);
        Assert.That(sharedRecipe.Ingredients.Single().FoodId, Is.EqualTo(sharedFood.Id));
        Assert.That(preservedMeal.SourceId, Is.EqualTo(sharedRecipe.Id));
        Assert.That(preservedMeal.Nutrition.Calories, Is.EqualTo(sharedMeal.Nutrition.Calories));
        Assert.That(await after.Foods.Where(food => food.Id == otherData.FoodId).Select(food => food.CreatedByUserId).SingleAsync(),
            Is.EqualTo(other.Id));
        Assert.That(await after.Recipes.Where(recipe => recipe.Id == otherData.RecipeId).Select(recipe => recipe.CreatedByUserId).SingleAsync(),
            Is.EqualTo(other.Id));
    }

    private async Task<PopulatedAccount> PopulateAsync(TestAccount account)
    {
        var food = await AddFoodAsync(account, "Shared pantry food");
        var recipe = await AddRecipeAsync(account, "Shared pantry recipe", food.Id);
        await AddMealAsync(account, DiaryDate, MealItemType.Recipe, recipe.Id);
        using var goal = await SendAsync(HttpMethod.Put, "/api/nutrition/goals",
            new SaveNutritionGoalRequest(2000m, 120m, 200m, 65m, 25m), account.AccessToken);
        Assert.That(goal.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var settings = await SendAsync(HttpMethod.Put, "/api/cycle/settings",
            new SaveCycleSettingsRequest(28, 0, 5), account.AccessToken);
        var savedSettings = await ReadAsync<CycleMutationResponse>(settings);
        var period = await PostAsync<CycleMutationResponse>("/api/cycle/periods",
            new SavePeriodRequest(DiaryDate, DiaryDate.AddDays(4), savedSettings.Revision), account);
        using var cycleDay = await SendAsync(HttpMethod.Put, $"/api/cycle/days/{DiaryDate:yyyy-MM-dd}",
            new SaveCycleDayRequest(CycleSymptom.Headache, CycleMood.Calm, period.Revision, Note: "Privat note"),
            account.AccessToken);
        Assert.That(cycleDay.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var exercise = await AddExerciseAsync(account);
        var template = await PostAsync<WorkoutTemplateResponse>("/api/workout-templates",
            new SaveWorkoutTemplateRequest("Custom workout", null, [new(exercise.Id, [new(10, 20m)])]), account);
        var workout = await PostAsync<WorkoutSessionResponse>("/api/workout-sessions/start",
            new StartWorkoutSessionRequest(template.Id, DiaryDate, null), account);
        using var saved = await SendAsync(HttpMethod.Put, $"/api/workout-sessions/{workout.Id}",
            new SaveWorkoutSessionRequest(workout.Revision, workout.Title, null, workout.WorkoutDate, null,
                [new(exercise.Id, null, [new(10, 20m, WorkoutSetType.Normal, true)])]), account.AccessToken);
        var active = await ReadAsync<WorkoutSessionResponse>(saved);
        using var finished = await SendAsync(HttpMethod.Post, $"/api/workout-sessions/{workout.Id}/finish",
            new FinishWorkoutSessionRequest(active.Revision), account.AccessToken);
        Assert.That(finished.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        return new(food.Id, recipe.Id, period.PeriodId!.Value, template.Id, workout.Id,
            template.Exercises.Single().Id, active.Exercises.Single().Id);
    }

    private static async Task AssertPrivateRowsAsync(
        FitpleteDbContext database, TestAccount account, PopulatedAccount data, int expected,
        int? expectedMeals = null, int? expectedSessions = null)
    {
        Guid userId = account.Id;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await database.Users.CountAsync(user => user.Id == userId), Is.EqualTo(expected), "user");
            Assert.That(await database.RefreshSessions.CountAsync(row => row.UserId == userId),
                Is.EqualTo(expectedSessions ?? expected), "refresh sessions");
            Assert.That(await database.CycleProfiles.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "cycle profile");
            Assert.That(await database.MenstrualPeriods.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "periods");
            Assert.That(await database.CycleDays.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "cycle day");
            Assert.That(await database.MealEntries.CountAsync(row => row.UserId == userId),
                Is.EqualTo(expectedMeals ?? expected), "meal entries");
            Assert.That(await database.NutritionGoals.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "nutrition goal");
            Assert.That(await database.Exercises.CountAsync(row => row.CreatedByUserId == userId), Is.EqualTo(expected), "private exercise");
            Assert.That(await database.WorkoutTemplates.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "templates");
            Assert.That(await database.WorkoutTemplateExercises.CountAsync(row => row.WorkoutTemplateId == data.TemplateId),
                Is.EqualTo(expected), "template exercises");
            Assert.That(await database.WorkoutTemplateSets.CountAsync(row => row.WorkoutTemplateExerciseId == data.TemplateExerciseId),
                Is.EqualTo(expected), "template sets");
            Assert.That(await database.WorkoutSessions.CountAsync(row => row.UserId == userId), Is.EqualTo(expected), "workouts");
            Assert.That(await database.WorkoutSessionExercises.CountAsync(row => row.WorkoutSessionId == data.SessionId),
                Is.EqualTo(expected), "workout exercises");
            Assert.That(await database.WorkoutSessionSets.CountAsync(row => row.WorkoutSessionExerciseId == data.SessionExerciseId),
                Is.EqualTo(expected), "workout sets");
        }
    }

    private sealed record PopulatedAccount(
        Guid FoodId, Guid RecipeId, Guid PeriodId, Guid TemplateId, Guid SessionId, Guid TemplateExerciseId, Guid SessionExerciseId);
}
