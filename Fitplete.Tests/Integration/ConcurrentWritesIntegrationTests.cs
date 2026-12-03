using System.Net;
using Fitplete.Application.Cycle;
using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Training.DTOs;
using Fitplete.Domain.Cycle;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Training;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Fitplete.Tests.Integration;

[TestFixture]
public sealed class ConcurrentWritesIntegrationTests : SqlApiTestBase
{
    private readonly TwoWriterGate _gate = new();

    protected override IInterceptor DatabaseInterceptor => _gate;

    [Test]
    public async Task ConcurrentRecipeEdits_LeaveOnlyTheWinningNameAndIngredients()
    {
        var owner = await RegisterAsync();
        var food = await AddFoodAsync(owner, "Oats for concurrent recipe");
        var recipe = await AddRecipeAsync(owner, "Original recipe", food.Id);
        string path = $"/api/recipes/{recipe.Id}";
        var editOne = new SaveCompleteRecipeRequest("First edit", 2, [new(food.Id, 125m)], recipe.Revision);
        var editTwo = new SaveCompleteRecipeRequest("Second edit", 4, [new(food.Id, 175m)], recipe.Revision);

        var winner = await RaceAsync<Recipe, RecipeResponse>(owner, HttpMethod.Put, path, editOne, editTwo);
        var stored = await GetAsync<RecipeResponse>(path, owner);
        Assert.That(stored.Revision, Is.EqualTo(recipe.Revision + 1));
        Assert.That(stored.Name, Is.EqualTo(winner.Name));
        Assert.That(stored.Portions, Is.EqualTo(winner.Portions));
        Assert.That(stored.Ingredients.Single().Grams, Is.EqualTo(winner.Ingredients.Single().Grams));
    }

    [Test]
    public async Task ConcurrentTemplateEdits_KeepTheWinningSetTargets()
    {
        var owner = await RegisterAsync();
        var exercise = await AddExerciseAsync(owner);
        var template = await PostAsync<WorkoutTemplateResponse>("/api/workout-templates",
            new SaveWorkoutTemplateRequest("Original template", null, [new(exercise.Id, [new(10, 20m)])]), owner);
        string path = $"/api/workout-templates/{template.Id}";
        var editOne = new SaveWorkoutTemplateRequest("First change", null, [new(exercise.Id, [new(8, 24m)])], template.Revision);
        var editTwo = new SaveWorkoutTemplateRequest("Second change", null, [new(exercise.Id, [new(7, 26m)])], template.Revision);

        var winner = await RaceAsync<WorkoutTemplate, WorkoutTemplateResponse>(owner, HttpMethod.Put, path, editOne, editTwo);
        var stored = await GetAsync<WorkoutTemplateResponse>(path, owner);
        Assert.That(stored.Revision, Is.EqualTo(template.Revision + 1));
        Assert.That(stored.Title, Is.EqualTo(winner.Title));
        Assert.That(stored.Exercises.Single().Sets.Single(), Is.EqualTo(winner.Exercises.Single().Sets.Single()));
    }

    [Test]
    public async Task ConcurrentWorkoutStarts_CreateOnlyOneActiveWorkout()
    {
        var owner = await RegisterAsync();
        var first = new StartWorkoutSessionRequest(null, default, "First workout");
        var second = new StartWorkoutSessionRequest(null, default, "Second workout");

        var winner = await RaceAsync<WorkoutSession, WorkoutSessionResponse>(owner, HttpMethod.Post,
            "/api/workout-sessions/start", first, second, EntityState.Added, HttpStatusCode.Created);

        var active = await GetAsync<WorkoutSessionResponse>("/api/workout-sessions/active", owner);
        Assert.That(active.Id, Is.EqualTo(winner.Id));
        await using var database = OpenDatabase();
        Assert.That(await database.WorkoutSessions.CountAsync(row => row.UserId == owner.Id), Is.EqualTo(1));
    }

    [Test]
    public async Task ConcurrentCycleSettings_DoNotOverwriteTheWinningRevision()
    {
        var owner = await RegisterAsync();
        const string path = "/api/cycle/settings";
        using var baseline = await SendAsync(HttpMethod.Put, path, new SaveCycleSettingsRequest(28, 0, 5), owner.AccessToken);
        var original = await ReadAsync<CycleMutationResponse>(baseline);

        var winner = await RaceAsync<CycleProfile, CycleMutationResponse>(owner, HttpMethod.Put, path,
            new SaveCycleSettingsRequest(27, original.Revision, 4), new SaveCycleSettingsRequest(29, original.Revision, 6));
        Assert.That(winner.Revision, Is.EqualTo(original.Revision + 1));

        await using var database = OpenDatabase();
        var stored = await database.CycleProfiles.AsNoTracking().SingleAsync(row => row.UserId == owner.Id);
        Assert.That(stored.Revision, Is.EqualTo(winner.Revision));
        Assert.That((stored.TypicalCycleLength, stored.TypicalPeriodLength),
            Is.EqualTo((27, 4)).Or.EqualTo((29, 6)));

        using var stale = await SendAsync(HttpMethod.Put, path, new SaveCycleSettingsRequest(31, original.Revision, 7), owner.AccessToken);
        Assert.That(stale.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var afterStale = await database.CycleProfiles.AsNoTracking().SingleAsync(row => row.UserId == owner.Id);
        Assert.That((afterStale.Revision, afterStale.TypicalCycleLength, afterStale.TypicalPeriodLength),
            Is.EqualTo((stored.Revision, stored.TypicalCycleLength, stored.TypicalPeriodLength)));
    }

    [Test]
    public async Task FinishAndUpdateTemplate_RollsBackBothChangesWhenSqlRejectsTemplate()
    {
        var owner = await RegisterAsync();
        var exercise = await AddExerciseAsync(owner);
        var template = await PostAsync<WorkoutTemplateResponse>("/api/workout-templates",
            new SaveWorkoutTemplateRequest("Rollback template", null, [new(exercise.Id, [new(10, 20m)])]), owner);
        var started = await PostAsync<WorkoutSessionResponse>("/api/workout-sessions/start",
            new StartWorkoutSessionRequest(template.Id, default, null), owner);

        string workoutPath = $"/api/workout-sessions/{started.Id}";
        string templatePath = $"/api/workout-templates/{template.Id}";
        using var saved = await SendAsync(HttpMethod.Put, workoutPath,
            new SaveWorkoutSessionRequest(started.Revision, started.Title, null, started.WorkoutDate, null,
                [new(exercise.Id, null, [new(8, 42m, WorkoutSetType.Normal, true)])]), owner.AccessToken);
        var active = await ReadAsync<WorkoutSessionResponse>(saved);
        var finishRequest = new FinishWorkoutSessionRequest(active.Revision, UpdateTemplate: true);

        await using var database = OpenDatabase();
        await database.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.WorkoutTemplateSets ADD CONSTRAINT CK_Test_TemplateWeight
            CHECK (TargetWeightKg <> 42)
            """);
        try
        {
            using var failed = await SendAsync(HttpMethod.Post, workoutPath + "/finish", finishRequest, owner.AccessToken);
            Assert.That(failed.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));

            var storedWorkout = await GetAsync<WorkoutSessionResponse>(workoutPath, owner);
            var storedTemplate = await GetAsync<WorkoutTemplateResponse>(templatePath, owner);
            Assert.That(storedWorkout.Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
            Assert.That(storedWorkout.Revision, Is.EqualTo(active.Revision));
            Assert.That(storedWorkout.CompletedAtUtc, Is.Null);
            Assert.That(storedWorkout.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(42m));
            Assert.That(storedTemplate.Revision, Is.EqualTo(template.Revision));
            Assert.That(storedTemplate.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(20m));
        }
        finally
        {
            await database.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.WorkoutTemplateSets DROP CONSTRAINT CK_Test_TemplateWeight");
        }

        using var retried = await SendAsync(HttpMethod.Post, workoutPath + "/finish", finishRequest, owner.AccessToken);
        var completed = await ReadAsync<WorkoutSessionResponse>(retried);
        Assert.That(completed.Status, Is.EqualTo(WorkoutSessionStatus.Completed));
        var updated = await GetAsync<WorkoutTemplateResponse>(templatePath, owner);
        Assert.That(updated.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(42m));
    }

    private async Task<TResponse> RaceAsync<TEntity, TResponse>(
        TestAccount account, HttpMethod method, string path, object first, object second,
        EntityState state = EntityState.Modified, HttpStatusCode success = HttpStatusCode.OK)
        where TEntity : class
    {
        _gate.Arm<TEntity>(state);
        try
        {
            var responses = await Task.WhenAll(
                SendAsync(method, path, first, account.AccessToken),
                SendAsync(method, path, second, account.AccessToken));
            using var firstResponse = responses[0];
            using var secondResponse = responses[1];
            Assert.That(_gate.Arrivals, Is.EqualTo(2), "Both requests must reach the database write.");
            Assert.That(responses.Select(response => response.StatusCode),
                Is.EquivalentTo(new[] { success, HttpStatusCode.Conflict }));
            return await ReadAsync<TResponse>(responses.Single(response => response.IsSuccessStatusCode), success);
        }
        finally
        {
            _gate.Reset();
        }
    }

    private sealed class TwoWriterGate : SaveChangesInterceptor
    {
        private volatile PendingSaves? _pending;

        public int Arrivals => _pending?.Arrivals ?? 0;

        public void Arm<TEntity>(EntityState state) where TEntity : class =>
            _pending = new PendingSaves(context => context.ChangeTracker.Entries<TEntity>().Any(entry => entry.State == state));

        public void Reset() => _pending = null;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var pending = _pending;
            if (pending is null || eventData.Context is null || !pending.Matches(eventData.Context))
            {
                return result;
            }

            // Give both separate request contexts a view of the same original state before either writes.
            if (Interlocked.Increment(ref pending.Arrivals) == 2)
            {
                pending.Ready.TrySetResult();
            }

            await pending.Ready.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }

        private sealed class PendingSaves(Func<DbContext, bool> matches)
        {
            public Func<DbContext, bool> Matches { get; } = matches;
            public TaskCompletionSource Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public int Arrivals;
        }
    }
}
