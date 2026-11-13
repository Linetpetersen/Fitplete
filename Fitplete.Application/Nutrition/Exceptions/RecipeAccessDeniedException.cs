namespace Fitplete.Application.Nutrition.Exceptions;

public sealed class RecipeAccessDeniedException : Exception
{
    public RecipeAccessDeniedException()
        : base("You can only modify recipes that you created.")
    {
    }
}
