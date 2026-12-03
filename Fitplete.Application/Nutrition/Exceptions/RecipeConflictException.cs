namespace Fitplete.Application.Nutrition.Exceptions;

public sealed class RecipeConflictException : Exception
{
    public RecipeConflictException()
        : base("Opskriften er ændret eller slettet et andet sted. Åbn den nyeste version, før du prøver igen.")
    {
    }
}
