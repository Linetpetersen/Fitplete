namespace Fitplete.Domain.Training;

public static class WorkoutRestDuration
{
    public const int DefaultSeconds = 120;
    public const int MinimumSeconds = 30;
    public const int MaximumSeconds = 240;
    public const int StepSeconds = 30;

    public static bool IsValid(int seconds)
    {
        return seconds >= MinimumSeconds && seconds <= MaximumSeconds &&
            seconds % StepSeconds == 0;
    }
}
