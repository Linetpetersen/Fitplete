namespace Fitplete.Application.Training.Exceptions;

public sealed class ExerciseAccessDeniedException : Exception
{
    public ExerciseAccessDeniedException()
        : base("You can only change or delete exercises you created.")
    {
    }
}
