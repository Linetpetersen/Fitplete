namespace Fitplete.Application.Nutrition.Exceptions;

public sealed class FoodAccessDeniedException : Exception
{
    public FoodAccessDeniedException()
        : base("You can only change or delete foods you created.")
    {
    }
}
