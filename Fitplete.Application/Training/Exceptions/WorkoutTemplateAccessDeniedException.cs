namespace Fitplete.Application.Training.Exceptions;

public sealed class WorkoutTemplateAccessDeniedException : Exception
{
    public WorkoutTemplateAccessDeniedException()
        : base("Only the owner can modify this workout template.")
    {
    }
}
