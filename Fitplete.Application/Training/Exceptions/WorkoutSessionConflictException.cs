namespace Fitplete.Application.Training.Exceptions;

public sealed class WorkoutSessionConflictException : Exception
{
    public WorkoutSessionConflictException(string message)
        : base(message)
    {
    }
}
