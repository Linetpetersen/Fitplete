namespace Fitplete.Application.Cycle;

public sealed class CycleConflictException : Exception
{
    public CycleConflictException() : base("Dine cyklusoplysninger er ændret et andet sted. Åbn siden igen for at hente den nyeste version.") { }
}
