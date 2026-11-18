namespace Fitplete.Application.Training.Exceptions;

public sealed class WorkoutSessionAccessDeniedException : Exception
{
    public WorkoutSessionAccessDeniedException()
        : base("You can only change your own workouts.")
    {
    }
}
