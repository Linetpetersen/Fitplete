namespace Fitplete.Application.Training.Exceptions;

public sealed class WorkoutTemplateConflictException : Exception
{
    public WorkoutTemplateConflictException(string message)
        : base(message)
    {
    }
}
