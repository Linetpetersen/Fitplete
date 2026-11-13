using Fitplete.Application.Nutrition.Goals.DTOs;
using Fitplete.Application.Nutrition.Goals.Interfaces;
using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.Goals.Services;

public sealed class NutritionGoalService
{
    private readonly INutritionGoalRepository _repository;

    public NutritionGoalService(INutritionGoalRepository repository)
    {
        _repository = repository;
    }

    public async Task<NutritionGoalResponse> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        NutritionGoal? goal = await _repository.GetByUserIdAsync(
            userId,
            cancellationToken);

        if (goal is null)
        {
            return new NutritionGoalResponse(0m, 0m, 0m, 0m, 0m, false);
        }

        return ToResponse(goal);
    }

    public async Task<NutritionGoalResponse> SaveAsync(
        Guid userId,
        SaveNutritionGoalRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);
        if (new[] { request.Calories, request.Protein, request.Carbohydrates, request.Fat, request.Fiber }
            .Any(value => decimal.Round(value, 2) != value))
        {
            throw new ArgumentException("Goals may contain at most two decimal places.", nameof(request));
        }

        NutritionGoal? goal = await _repository.GetByUserIdAsync(
            userId,
            cancellationToken);

        if (goal is null)
        {
            goal = new NutritionGoal(
                userId,
                request.Calories,
                request.Protein,
                request.Carbohydrates,
                request.Fat,
                request.Fiber);

            await _repository.AddAsync(goal, cancellationToken);
        }
        else
        {
            goal.Update(
                request.Calories,
                request.Protein,
                request.Carbohydrates,
                request.Fat,
                request.Fiber);

            await _repository.UpdateAsync(goal, cancellationToken);
        }

        return ToResponse(goal);
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Invalid user ID.", nameof(userId));
        }
    }

    private static NutritionGoalResponse ToResponse(NutritionGoal goal)
    {
        return new NutritionGoalResponse(
            goal.Calories,
            goal.Protein,
            goal.Carbohydrates,
            goal.Fat,
            goal.Fiber,
            true);
    }
}
