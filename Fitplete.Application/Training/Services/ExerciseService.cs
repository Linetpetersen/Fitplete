using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Services;

public sealed class ExerciseService
{
    private const int PageSize = 25;
    private readonly IExerciseRepository _repository;

    public ExerciseService(IExerciseRepository repository)
    {
        _repository = repository;
    }

    public async Task<ExerciseSearchResponse> SearchAsync(
        Guid userId,
        bool mineOnly,
        string? searchTerm,
        MuscleGroup? muscleGroup,
        int page,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);

        if (page < 1 || page > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (muscleGroup.HasValue && !Enum.IsDefined(muscleGroup.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(muscleGroup));
        }

        string? term = mineOnly || string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

        if (term is { Length: > 150 })
        {
            throw new ArgumentException("Search text is too long.", nameof(searchTerm));
        }

        if (term is { Length: 1 })
        {
            return new ExerciseSearchResponse([], page, false);
        }

        if (!mineOnly && term is null && muscleGroup is null)
        {
            return new ExerciseSearchResponse([], page, false);
        }

        IReadOnlyList<Exercise> matches = await _repository.SearchAsync(
            userId, mineOnly, term, mineOnly ? null : muscleGroup,
            page, PageSize + 1, cancellationToken);

        List<ExerciseResponse> items = matches
            .Take(PageSize)
            .Select(ToResponse)
            .ToList();

        return new ExerciseSearchResponse(items, page, matches.Count > PageSize);
    }

    public async Task<ExerciseSearchResponse> GetLibraryAsync(Guid userId, string? searchTerm,
        MuscleGroup? muscleGroup, int page, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        if (page is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(page));
        if (muscleGroup.HasValue && !Enum.IsDefined(muscleGroup.Value)) throw new ArgumentOutOfRangeException(nameof(muscleGroup));
        string? term = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
        if (term is { Length: > 150 }) throw new ArgumentException("Search text is too long.", nameof(searchTerm));
        if (term is { Length: 1 }) return new ExerciseSearchResponse([], page, false);
        IReadOnlyList<Exercise> matches = await _repository.SearchLibraryAsync(userId, term, muscleGroup,
            page, PageSize + 1, cancellationToken);
        return new ExerciseSearchResponse(matches.Take(PageSize).Select(ToResponse).ToList(), page, matches.Count > PageSize);
    }

    public async Task<ExerciseResponse?> GetByIdAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);

        Exercise? exercise = await _repository.GetByIdAsync(id, cancellationToken);

        if (exercise is null ||
            (exercise.CreatedByUserId.HasValue && exercise.CreatedByUserId.Value != userId))
        {
            return null;
        }

        return ToResponse(exercise);
    }

    public async Task<ExerciseResponse> CreateAsync(
        CreateExerciseRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUser(userId);

        var exercise = new Exercise(
            request.Name,
            request.MuscleGroup,
            request.Equipment,
            userId,
            request.Notes);

        await _repository.AddAsync(exercise, cancellationToken);

        return ToResponse(exercise);
    }

    public async Task<ExerciseResponse> UpdateAsync(
        Guid id,
        UpdateExerciseRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUser(userId);

        Exercise exercise = await FindForMutationAsync(id, userId, cancellationToken);
        exercise.Update(request.Name, request.MuscleGroup, request.Equipment, request.Notes);
        await _repository.UpdateAsync(exercise, cancellationToken);

        return ToResponse(exercise);
    }

    public async Task DeleteAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);

        Exercise exercise = await FindForMutationAsync(id, userId, cancellationToken);
        await _repository.DeleteAsync(exercise, cancellationToken);
    }

    private async Task<Exercise> FindForMutationAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        Exercise? exercise = await _repository.GetByIdAsync(id, cancellationToken);

        if (exercise is null)
        {
            throw new KeyNotFoundException("Exercise was not found.");
        }

        if (exercise.CreatedByUserId != userId)
        {
            throw new ExerciseAccessDeniedException();
        }

        return exercise;
    }

    private static void ValidateUser(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Invalid user identity.");
        }
    }

    private static ExerciseResponse ToResponse(Exercise exercise)
    {
        return new ExerciseResponse(
            exercise.Id,
            exercise.Name,
            exercise.MuscleGroup,
            exercise.Equipment,
            exercise.Notes,
            exercise.CreatedByUserId);
    }
}
