using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.Services;

public sealed class FoodService
{
    private readonly IFoodRepository _repository;

    public FoodService(IFoodRepository repository)
    {
        _repository = repository;
    }

    public async Task<FoodResponse> CreateAsync(
        CreateFoodRequest request,
        Guid? createdByUserId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var food = new Food(
            request.Name,
            request.CaloriesPer100g,
            request.ProteinPer100g,
            request.CarbohydratesPer100g,
            request.FatPer100g,
            request.FiberPer100g,
            createdByUserId,
            request.Brand);

        await _repository.AddAsync(food, cancellationToken);

        return ToResponse(food);
    }

    public async Task<FoodResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        Food? food = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (food is null)
        {
            return null;
        }

        return ToResponse(food);
    }

    public async Task<IReadOnlyList<FoodResponse>> SearchAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Trim().Length < 2)
        {
            return [];
        }

        IReadOnlyList<Food> foods = await _repository.SearchAsync(
            searchTerm?.Trim(),
            cancellationToken);

        List<FoodResponse> responses = [];

        foreach (Food food in foods)
        {
            responses.Add(ToResponse(food));
        }

        return responses;
    }

    public async Task<FoodResponse> UpdateAsync(
        Guid id,
        Guid userId,
        UpdateFoodRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Food? food = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (food is null)
        {
            throw new KeyNotFoundException(
                "Food was not found.");
        }

        EnsureOwner(food, userId);

        food.Update(
            request.Name,
            request.CaloriesPer100g,
            request.ProteinPer100g,
            request.CarbohydratesPer100g,
            request.FatPer100g,
            request.FiberPer100g,
            request.Brand);

        await _repository.UpdateAsync(food, cancellationToken);

        return ToResponse(food);
    }

    public async Task DeleteAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        Food? food = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (food is null)
        {
            throw new KeyNotFoundException(
                "Food was not found.");
        }

        EnsureOwner(food, userId);

        await _repository.DeleteAsync(food, cancellationToken);
    }

    public async Task<NutritionValues> CalculateNutritionAsync(
        Guid id,
        decimal grams,
        CancellationToken cancellationToken = default)
    {
        Food? food = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (food is null)
        {
            throw new KeyNotFoundException(
                "Food was not found.");
        }

        return food.CalculateNutrition(grams);
    }

    private static void EnsureOwner(Food food, Guid userId)
    {
        if (userId == Guid.Empty || food.CreatedByUserId != userId)
        {
            throw new FoodAccessDeniedException();
        }
    }

    private static FoodResponse ToResponse(Food food)
    {
        return new FoodResponse(
            food.Id,
            food.Name,
            food.CaloriesPer100g,
            food.ProteinPer100g,
            food.CarbohydratesPer100g,
            food.FatPer100g,
            food.FiberPer100g,
            food.CreatedByUserId,
            food.Brand);
    }
}
