namespace Fitplete.Domain.Training;

public static class SupersetRules
{
    public static void Validate(IEnumerable<int?> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        Dictionary<int, int> counts = [];
        foreach (int? group in groups)
        {
            if (!group.HasValue)
            {
                continue;
            }

            if (group.Value is < 1 or > 10)
            {
                throw new ArgumentException("Superset group must be between 1 and 10.");
            }

            counts[group.Value] = counts.GetValueOrDefault(group.Value) + 1;
        }

        if (counts.Values.Any(count => count < 2))
        {
            throw new ArgumentException("Superset groups must contain at least two exercises.");
        }
    }
}
