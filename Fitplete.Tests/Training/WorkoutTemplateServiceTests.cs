using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Application.Training.Services;
using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutTemplateServiceTests
{
    [Test]
    public async Task SetTypes_RoundTripThroughCreateGetUpdateAndDuplicate()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutSetType[] kinds = Enum.GetValues<WorkoutSetType>();
        var request = new SaveWorkoutTemplateRequest("Push", null,
            [new SaveWorkoutTemplateExerciseRequest(exercise.Id,
                kinds.Select(kind => new SaveWorkoutTemplateSetRequest(8, 62.5m, kind)).ToList())]);

        WorkoutTemplateResponse created = await service.CreateAsync(request, owner);
        WorkoutTemplateResponse loaded = (await service.GetByIdAsync(created.Id, owner))!;
        Assert.That(loaded.Exercises.Single().Sets.Select(set => set.SetType), Is.EqualTo(kinds));
        WorkoutTemplateResponse updated = await service.UpdateAsync(created.Id, request with { Revision = created.Revision }, owner);
        WorkoutTemplateResponse copy = await service.DuplicateAsync(updated.Id, owner);
        Assert.That(copy.Exercises.Single().Sets.Select(set => set.SetType), Is.EqualTo(kinds));
    }

    [Test]
    public async Task InvalidSetType_RejectsEntireUpdateAndPreservesOriginal()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);
        var invalid = new SaveWorkoutTemplateRequest("Changed", null,
            [new SaveWorkoutTemplateExerciseRequest(exercise.Id,
                [new SaveWorkoutTemplateSetRequest(8, 60m, (WorkoutSetType)999)])]);

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(created.Id, invalid, owner));
        WorkoutTemplateResponse loaded = (await service.GetByIdAsync(created.Id, owner))!;
        Assert.That(loaded.Title, Is.EqualTo(created.Title));
        Assert.That(loaded.Exercises.Single().Sets, Has.Count.EqualTo(2));
        Assert.That(repository.SaveCalls, Is.Zero);
    }

    private static SaveWorkoutTemplateRequest Request(Guid exerciseId)
    {
        return new SaveWorkoutTemplateRequest(
            "Upper Body", "Progressive overload",
            [new SaveWorkoutTemplateExerciseRequest(
                exerciseId,
                [new SaveWorkoutTemplateSetRequest(8, 70m), new SaveWorkoutTemplateSetRequest(10, null)])]);
    }

    [Test]
    public async Task CreateAsync_CreatesFullTemplateWithSnapshots()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();

        WorkoutTemplateResponse result = await service.CreateAsync(Request(exercise.Id), owner);

        Assert.That(result.Title, Is.EqualTo("Upper Body"));
        Assert.That(result.UserId, Is.EqualTo(owner));
        Assert.That(result.Exercises.Single().ExerciseName, Is.EqualTo("Bench Press"));
        Assert.That(result.Exercises.Single().Sets, Has.Count.EqualTo(2));
        Assert.That(repository.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task CreateAsync_ForeignPrivateExercise_IsRejectedBeforeSaving()
    {
        var catalog = new FakeCatalog();
        Exercise foreign = catalog.AddPrivate("My cable row", Guid.NewGuid());
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CreateAsync(Request(foreign.Id), Guid.NewGuid()));

        Assert.That(repository.Items, Is.Empty);
    }

    [Test]
    public async Task UpdateAndDelete_ForeignUser_CannotChangeTemplate()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse template = await service.CreateAsync(Request(exercise.Id), owner);

        await Assert.ThrowsAsync<WorkoutTemplateAccessDeniedException>(() =>
            service.UpdateAsync(template.Id, Request(exercise.Id), Guid.NewGuid()));
        await Assert.ThrowsAsync<WorkoutTemplateAccessDeniedException>(() =>
            service.DeleteAsync(template.Id, Guid.NewGuid(), template.Revision));
        Assert.That(await service.GetByIdAsync(template.Id, Guid.NewGuid()), Is.Null);
        Assert.That(repository.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task UpdateAsync_ReplaceAllSetsAndKeepOtherTemplatesUntouched()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse original = await service.CreateAsync(Request(exercise.Id), owner);
        WorkoutTemplateResponse other = await service.CreateAsync(Request(exercise.Id), owner);
        var revised = new SaveWorkoutTemplateRequest(
            "Push Day", null,
            [new SaveWorkoutTemplateExerciseRequest(
                exercise.Id, [new SaveWorkoutTemplateSetRequest(12, 50m)])]);

        WorkoutTemplateResponse updated = await service.UpdateAsync(original.Id, revised with { Revision = original.Revision }, owner);

        Assert.That(updated.Title, Is.EqualTo("Push Day"));
        Assert.That(updated.Exercises.Single().Sets.Single().TargetRepetitions, Is.EqualTo(12));
        Assert.That((await service.GetByIdAsync(other.Id, owner))!.Title, Is.EqualTo("Upper Body"));
        Assert.That(repository.SaveCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task DuplicateAsync_CreatesIndependentTemplate()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse original = await service.CreateAsync(Request(exercise.Id), owner);

        WorkoutTemplateResponse copy = await service.DuplicateAsync(original.Id, owner);

        Assert.That(copy.Id, Is.Not.EqualTo(original.Id));
        Assert.That(copy.Exercises.Single().Id, Is.Not.EqualTo(original.Exercises.Single().Id));
        Assert.That(repository.Items, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task CreateAsync_InvalidSets_DoesNotSave()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        var invalid = new SaveWorkoutTemplateRequest(
            "Upper Body", null,
            [new SaveWorkoutTemplateExerciseRequest(exercise.Id,
                [new SaveWorkoutTemplateSetRequest(-1, null)])]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(invalid, Guid.NewGuid()));

        Assert.That(repository.Items, Is.Empty);
    }

    [Test]
    public async Task GetPageAsync_OnlyReturnsOwnWorkouts()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        await service.CreateAsync(Request(exercise.Id), owner);
        await service.CreateAsync(Request(exercise.Id), Guid.NewGuid());

        WorkoutTemplateSearchResponse page = await service.GetPageAsync(owner, 1);

        Assert.That(page.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task UpdateAsync_DeletedCatalogExercise_KeepsExistingSnapshot()
    {
        var catalog = new FakeCatalog();
        Guid owner = Guid.NewGuid();
        Exercise exercise = catalog.AddPrivate("Bench Press", owner);
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);
        catalog.Remove(exercise.Id);

        WorkoutTemplateResponse updated = await service.UpdateAsync(created.Id, Request(exercise.Id) with { Revision = created.Revision }, owner);

        Assert.That(updated.Exercises.Single().ExerciseName, Is.EqualTo("Bench Press"));
    }

    [Test]
    public async Task UpdateAsync_InvalidLastExercise_LeavesEntireOriginalUnchanged()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        var original = await service.CreateAsync(Request(exercise.Id), owner);
        var invalid = new SaveWorkoutTemplateRequest("Must not persist", null,
            [new SaveWorkoutTemplateExerciseRequest(exercise.Id, [new SaveWorkoutTemplateSetRequest(15, 80m)]),
             new SaveWorkoutTemplateExerciseRequest(Guid.NewGuid(), [new SaveWorkoutTemplateSetRequest(10, null)])]);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(original.Id, invalid with { Revision = original.Revision }, owner));

        var unchanged = await service.GetByIdAsync(original.Id, owner);
        Assert.That(unchanged!.Title, Is.EqualTo(original.Title));
        Assert.That(unchanged.Exercises.Single().Sets.First().TargetRepetitions, Is.EqualTo(8));
        Assert.That(repository.SaveCalls, Is.Zero);
    }

    [Test]
    public async Task CreateAndDuplicate_AssignIndependentRevisionOne()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var service = new WorkoutTemplateService(new FakeRepository(), catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);

        WorkoutTemplateResponse duplicate = await service.DuplicateAsync(created.Id, owner);

        Assert.That(created.Revision, Is.EqualTo(1));
        Assert.That(duplicate.Revision, Is.EqualTo(1));
        Assert.That(duplicate.Id, Is.Not.EqualTo(created.Id));
    }

    [Test]
    public async Task UpdateAsync_StaleRevision_DoesNotOverwriteNewerEdit()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);
        SaveWorkoutTemplateRequest first = Request(exercise.Id) with
        {
            Title = "Upper Body - updated",
            Revision = created.Revision
        };
        WorkoutTemplateResponse updated = await service.UpdateAsync(created.Id, first, owner);
        SaveWorkoutTemplateRequest stale = Request(exercise.Id) with
        {
            Title = "Stale change",
            Revision = created.Revision
        };

        await Assert.ThrowsAsync<WorkoutTemplateConflictException>(() =>
            service.UpdateAsync(created.Id, stale, owner));

        WorkoutTemplateResponse reloaded = (await service.GetByIdAsync(created.Id, owner))!;
        Assert.That(reloaded.Title, Is.EqualTo("Upper Body - updated"));
        Assert.That(updated.Revision, Is.EqualTo(2));
        Assert.That(reloaded.Revision, Is.EqualTo(2));
        Assert.That(repository.SaveCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task DeleteAsync_StaleRevision_DoesNotRemoveTemplate()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);
        WorkoutTemplateResponse updated = await service.UpdateAsync(created.Id,
            Request(exercise.Id) with { Revision = created.Revision }, owner);

        await Assert.ThrowsAsync<WorkoutTemplateConflictException>(() =>
            service.DeleteAsync(created.Id, owner, created.Revision));

        Assert.That(repository.Items.ContainsKey(created.Id), Is.True);
        await service.DeleteAsync(created.Id, owner, updated.Revision);
        Assert.That(repository.Items.ContainsKey(created.Id), Is.False);
    }

    [Test]
    public async Task UpdateAndDelete_WithoutRevision_AreRejected()
    {
        var catalog = new FakeCatalog();
        Exercise exercise = catalog.AddSystem("Bench Press");
        var repository = new FakeRepository();
        var service = new WorkoutTemplateService(repository, catalog);
        Guid owner = Guid.NewGuid();
        WorkoutTemplateResponse created = await service.CreateAsync(Request(exercise.Id), owner);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateAsync(created.Id, Request(exercise.Id), owner));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.DeleteAsync(created.Id, owner, null));

        Assert.That((await service.GetByIdAsync(created.Id, owner))!.Revision, Is.EqualTo(1));
        Assert.That(repository.SaveCalls, Is.Zero);
    }

    private sealed class FakeRepository : IWorkoutTemplateRepository
    {
        public Dictionary<Guid, WorkoutTemplate> Items { get; } = [];
        public int SaveCalls { get; private set; }

        public Task<WorkoutTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Items.TryGetValue(id, out WorkoutTemplate? result);
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<WorkoutTemplate>> GetPageAsync(
            Guid userId, int page, int take, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorkoutTemplate> result = Items.Values.Where(item => item.UserId == userId)
                .OrderByDescending(item => item.UpdatedAtUtc).ThenBy(item => item.Id)
                .Skip((page - 1) * 25).Take(take).ToList();
            return Task.FromResult(result);
        }

        public Task AddAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
        {
            Items.Add(template.Id, template);
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
        {
            Items.Remove(template.Id);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCatalog : IWorkoutTemplateExerciseCatalog
    {
        private readonly Dictionary<Guid, Exercise> _exercises = [];

        public Exercise AddSystem(string name)
        {
            Exercise exercise = Exercise.CreateSystem(name, MuscleGroup.Chest, EquipmentType.Barbell);
            _exercises[exercise.Id] = exercise;
            return exercise;
        }

        public Exercise AddPrivate(string name, Guid user)
        {
            var exercise = new Exercise(name, MuscleGroup.Back, EquipmentType.Cable, user);
            _exercises[exercise.Id] = exercise;
            return exercise;
        }

        public void Remove(Guid id)
        {
            _exercises.Remove(id);
        }

        public Task<IReadOnlyList<Exercise>> GetAvailableAsync(
            Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Exercise> result = _exercises.Values.Where(exercise =>
                ids.Contains(exercise.Id) &&
                (exercise.CreatedByUserId is null || exercise.CreatedByUserId == userId)).ToList();
            return Task.FromResult(result);
        }
    }
}
