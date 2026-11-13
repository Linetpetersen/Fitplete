using Fitplete.Application.Nutrition.Goals.DTOs;
using Fitplete.Application.Nutrition.Goals.Interfaces;
using Fitplete.Application.Nutrition.Goals.Services;
using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class NutritionGoalTests
{
    [Test]
    public void Constructor_ValidValues_SetsFields()
    {
        Guid id = Guid.NewGuid();
        var goal = new NutritionGoal(id, 2200m, 110m, 275m, 73m, 25m);

        Assert.That(goal.UserId, Is.EqualTo(id));
        Assert.That(goal.Calories, Is.EqualTo(2200m));
        Assert.That(goal.Fiber, Is.EqualTo(25m));
    }

    [Test]
    public void Update_NegativeValue_ThrowsWithoutChangingFields()
    {
        var goal = new NutritionGoal(Guid.NewGuid(), 2200m, 110m, 275m, 73m, 25m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            goal.Update(2000m, -10m, 250m, 60m, 20m);
        });

        Assert.That(goal.Calories, Is.EqualTo(2200m));
        Assert.That(goal.Protein, Is.EqualTo(110m));
    }

    [Test]
    public async Task GetAsync_NoSavedGoals_ReturnsUnconfigured()
    {
        var service = new NutritionGoalService(new FakeRepository());

        NutritionGoalResponse result = await service.GetAsync(Guid.NewGuid());

        Assert.That(result.IsConfigured, Is.False);
        Assert.That(result.Calories, Is.Zero);
    }

    [Test]
    public async Task SaveAsync_ExistingGoal_UpdatesInsteadOfAdding()
    {
        var repository = new FakeRepository();
        var service = new NutritionGoalService(repository);
        Guid id = Guid.NewGuid();

        await service.SaveAsync(id, new SaveNutritionGoalRequest(2200m, 110m, 275m, 73m, 25m));
        NutritionGoalResponse result = await service.SaveAsync(
            id,
            new SaveNutritionGoalRequest(2400m, 120m, 290m, 80m, 30m));

        Assert.That(result.Calories, Is.EqualTo(2400m));
        Assert.That(result.Protein, Is.EqualTo(120m));
        Assert.That(repository.Items.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task GetAsync_AnotherUser_DoesNotSeeGoals()
    {
        var repository = new FakeRepository();
        var service = new NutritionGoalService(repository);
        Guid first = Guid.NewGuid();

        await service.SaveAsync(first, new SaveNutritionGoalRequest(1800m, 100m, 200m, 60m, 20m));

        NutritionGoalResponse other = await service.GetAsync(Guid.NewGuid());
        Assert.That(other.IsConfigured, Is.False);
    }

    [Test]
    public async Task SaveAsync_ExcessPrecision_IsRejectedWithoutChangingSavedGoal()
    {
        var service = new NutritionGoalService(new FakeRepository());
        Guid user = Guid.NewGuid();
        await service.SaveAsync(user, new SaveNutritionGoalRequest(2000m, 100m, 250m, 60m, 25m));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(user,
            new SaveNutritionGoalRequest(1800m, 100.001m, 200m, 50m, 20m)));
        Assert.That((await service.GetAsync(user)).Calories, Is.EqualTo(2000m));
    }

    private sealed class FakeRepository : INutritionGoalRepository
    {
        public Dictionary<Guid, NutritionGoal> Items { get; } = [];

        public Task<NutritionGoal?> GetByUserIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            Items.TryGetValue(userId, out NutritionGoal? goal);
            return Task.FromResult(goal);
        }

        public Task AddAsync(
            NutritionGoal goal,
            CancellationToken cancellationToken = default)
        {
            Items.Add(goal.UserId, goal);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            NutritionGoal goal,
            CancellationToken cancellationToken = default)
        {
            Items[goal.UserId] = goal;
            return Task.CompletedTask;
        }
    }
}
