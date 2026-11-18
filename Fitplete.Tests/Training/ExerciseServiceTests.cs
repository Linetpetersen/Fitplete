using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Application.Training.Services;
using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class ExerciseServiceTests
{
    private static CreateExerciseRequest CreateRequest(string name = "Cable Row")
    {
        return new CreateExerciseRequest(name, MuscleGroup.Back, EquipmentType.Cable);
    }

    [Test]
    public async Task CreateAsync_AssignsAuthenticatedOwner()
    {
        var service = new ExerciseService(new FakeRepository());
        Guid user = Guid.NewGuid();
        ExerciseResponse response = await service.CreateAsync(CreateRequest(), user);

        Assert.That(response.CreatedByUserId, Is.EqualTo(user));
    }

    [Test]
    public async Task UpdateAndDelete_OtherUser_CannotModify()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        ExerciseResponse own = await service.CreateAsync(CreateRequest(), Guid.NewGuid());
        Guid other = Guid.NewGuid();

        await Assert.ThrowsAsync<ExerciseAccessDeniedException>(() =>
            service.UpdateAsync(own.Id, new UpdateExerciseRequest("Changed", MuscleGroup.Back, EquipmentType.Cable), other));
        await Assert.ThrowsAsync<ExerciseAccessDeniedException>(() => service.DeleteAsync(own.Id, other));

        Assert.That((await repository.GetByIdAsync(own.Id))!.Name, Is.EqualTo("Cable Row"));
        Assert.That(await service.GetByIdAsync(own.Id, other), Is.Null);
    }

    [Test]
    public async Task SearchAsync_OfficialCatalog_ExcludesEveryPrivateExercise()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid user1 = Guid.NewGuid();
        Guid user2 = Guid.NewGuid();
        await service.CreateAsync(CreateRequest("Cable Row Private 1"), user1);
        await service.CreateAsync(CreateRequest("Cable Row Private 2"), user2);
        repository.SeedSystem("Cable Row Standard");

        ExerciseSearchResponse result = await service.SearchAsync(user1, false, "Cable", null, 1);

        Assert.That(result.Items.Select(exercise => exercise.Name),
            Is.EquivalentTo(new[] { "Cable Row Standard" }));
    }

    [Test]
    public async Task SearchAsync_MineOnly_DoesNotReturnSystemExercises()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid owner = Guid.NewGuid();
        repository.SeedSystem("Bench Press");
        await service.CreateAsync(CreateRequest("Cable Row"), owner);

        ExerciseSearchResponse result = await service.SearchAsync(owner, true, null, null, 1);

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].Name, Is.EqualTo("Cable Row"));
    }

    [Test]
    public async Task SearchAsync_MineOnly_IgnoresSearchText()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid owner = Guid.NewGuid();
        await service.CreateAsync(CreateRequest("One"), owner);
        await service.CreateAsync(CreateRequest("Two"), owner);

        ExerciseSearchResponse result = await service.SearchAsync(owner, true, "nonsense", null, 1);

        Assert.That(result.Items, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task SearchAsync_EmptyCatalogSearch_ReturnsNothingWithoutRepositoryQuery()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);

        ExerciseSearchResponse result = await service.SearchAsync(Guid.NewGuid(), false, null, null, 1);

        Assert.That(result.Items, Is.Empty);
        Assert.That(repository.SearchCalls, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_OnlyOneCharacter_ReturnsNothing()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);

        ExerciseSearchResponse result = await service.SearchAsync(Guid.NewGuid(), false, "C", null, 1);

        Assert.That(result.Items, Is.Empty);
        Assert.That(repository.SearchCalls, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_26Matches_Returns25AndHasMore()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid owner = Guid.NewGuid();

        for (int i = 0; i < 26; i++)
        {
            await service.CreateAsync(CreateRequest($"Row {i:00}"), owner);
        }

        ExerciseSearchResponse first = await service.SearchAsync(owner, true, null, null, 1);
        ExerciseSearchResponse second = await service.SearchAsync(owner, true, null, null, 2);

        Assert.That(first.Items, Has.Count.EqualTo(25));
        Assert.That(first.HasMore, Is.True);
        Assert.That(second.Items, Has.Count.EqualTo(1));
        Assert.That(second.HasMore, Is.False);
    }

    [Test]
    public async Task DeleteAsync_SystemExercise_IsForbidden()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Exercise systemExercise = repository.SeedSystem("Bench Press");

        await Assert.ThrowsAsync<ExerciseAccessDeniedException>(() =>
            service.DeleteAsync(systemExercise.Id, Guid.NewGuid()));
    }

    [Test]
    public async Task UpdateAsync_Owner_CanEdit()
    {
        var service = new ExerciseService(new FakeRepository());
        Guid owner = Guid.NewGuid();
        ExerciseResponse created = await service.CreateAsync(CreateRequest(), owner);

        ExerciseResponse modified = await service.UpdateAsync(
            created.Id, new UpdateExerciseRequest("Pulldown", MuscleGroup.Back, EquipmentType.Machine), owner);

        Assert.That(modified.Name, Is.EqualTo("Pulldown"));
    }

    [Test]
    public async Task SearchAsync_NameFragment_FindsEquipmentPrefixedNames()
    {
        var repository = new FakeRepository();
        repository.SeedSystem("Barbell Bench Press");
        var result = await new ExerciseService(repository).SearchAsync(Guid.NewGuid(), false, "Bench", null, 1);
        Assert.That(result.Items.Single().Name, Is.EqualTo("Barbell Bench Press"));
    }

    [TestCase(0)]
    [TestCase(1001)]
    public async Task SearchAsync_InvalidPage_IsRejectedBeforeQuery(int page)
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SearchAsync(Guid.NewGuid(), true, null, null, page));
        Assert.That(repository.SearchCalls, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_GroupWithoutText_FiltersStandardExercises()
    {
        var repository = new FakeRepository();
        repository.SeedSystem("Cable Row");
        var service = new ExerciseService(repository);
        var back = await service.SearchAsync(Guid.NewGuid(), false, null, MuscleGroup.Back, 1);
        var chest = await service.SearchAsync(Guid.NewGuid(), false, null, MuscleGroup.Chest, 1);
        Assert.That(back.Items.Single().Name, Is.EqualTo("Cable Row"));
        Assert.That(chest.Items, Is.Empty);
    }

    [Test]
    public async Task LibraryMixesOfficialAndOwnExercisesWithSharedFiltersButNeverOtherUsers()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid owner = Guid.NewGuid();
        Exercise official = repository.SeedSystem("Cable Row");
        var mine = await service.CreateAsync(new CreateExerciseRequest("My Cable Row", MuscleGroup.Back, EquipmentType.Cable, null), owner);
        await service.CreateAsync(new CreateExerciseRequest("Foreign Cable Row", MuscleGroup.Back, EquipmentType.Cable, null), Guid.NewGuid());
        var result = await service.GetLibraryAsync(owner, "Row", MuscleGroup.Back, 1);
        Assert.That(result.Items.Select(item => item.Id), Is.EquivalentTo(new[] { official.Id, mine.Id }));
        Assert.That((await service.GetLibraryAsync(owner, null, MuscleGroup.Chest, 1)).Items, Is.Empty);
        Assert.That((await service.GetLibraryAsync(owner, null, null, 1)).Items, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task LibraryRejectsInvalidInputAndAvoidsQueryForOneCharacter()
    {
        var repository = new FakeRepository();
        var service = new ExerciseService(repository);
        Guid owner = Guid.NewGuid();
        Assert.That((await service.GetLibraryAsync(owner, "a", null, 1)).Items, Is.Empty);
        Assert.That(repository.SearchCalls, Is.Zero);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetLibraryAsync(owner, null, null, 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetLibraryAsync(owner, null, (MuscleGroup)999, 1));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetLibraryAsync(Guid.Empty, null, null, 1));
    }

    private sealed class FakeRepository : IExerciseRepository
    {
        private readonly Dictionary<Guid, Exercise> _items = [];
        public int SearchCalls { get; private set; }

        public Task<IReadOnlyList<Exercise>> SearchLibraryAsync(Guid userId, string? searchTerm,
            MuscleGroup? muscleGroup, int page, int take, CancellationToken cancellationToken = default)
        {
            SearchCalls++;
            IEnumerable<Exercise> matches = _items.Values.Where(item => item.CreatedByUserId == null || item.CreatedByUserId == userId);
            if (!string.IsNullOrWhiteSpace(searchTerm)) matches = matches.Where(item => item.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            if (muscleGroup.HasValue) matches = matches.Where(item => item.MuscleGroup == muscleGroup.Value);
            return Task.FromResult<IReadOnlyList<Exercise>>(matches.OrderBy(item => item.Name).ThenBy(item => item.Id)
                .Skip((page - 1) * 25).Take(take).ToList());
        }

        public Exercise SeedSystem(string name)
        {
            Exercise exercise = Exercise.CreateSystem(name, MuscleGroup.Back, EquipmentType.Cable);
            _items[exercise.Id] = exercise;
            return exercise;
        }

        public Task<Exercise?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _items.TryGetValue(id, out Exercise? exercise);
            return Task.FromResult(exercise);
        }

        public Task<IReadOnlyList<Exercise>> SearchAsync(
            Guid userId, bool mineOnly, string? searchTerm, MuscleGroup? muscleGroup,
            int page, int take, CancellationToken cancellationToken = default)
        {
            SearchCalls++;
            IEnumerable<Exercise> query = _items.Values.Where(exercise =>
                mineOnly ? exercise.CreatedByUserId == userId :
                exercise.CreatedByUserId == null);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(exercise => exercise.Name.Contains(
                    searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            if (muscleGroup.HasValue)
            {
                query = query.Where(exercise => exercise.MuscleGroup == muscleGroup.Value);
            }

            IReadOnlyList<Exercise> result = query.OrderBy(exercise => exercise.Name)
                .ThenBy(exercise => exercise.Id)
                .Skip((page - 1) * 25).Take(take).ToList();
            return Task.FromResult(result);
        }

        public Task AddAsync(Exercise exercise, CancellationToken cancellationToken = default)
        {
            _items.Add(exercise.Id, exercise);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Exercise exercise, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Exercise exercise, CancellationToken cancellationToken = default)
        {
            _items.Remove(exercise.Id);
            return Task.CompletedTask;
        }
    }
}
