namespace Fitplete.Domain.Training;

public sealed class Exercise
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public MuscleGroup MuscleGroup { get; private set; }
    public EquipmentType Equipment { get; private set; }
    public string? Notes { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private Exercise()
    {
    }

    public Exercise(
        string name,
        MuscleGroup muscleGroup,
        EquipmentType equipment,
        Guid createdByUserId,
        string? notes = null)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("A user is required.", nameof(createdByUserId));
        }

        Id = Guid.NewGuid();
        CreatedByUserId = createdByUserId;
        Update(name, muscleGroup, equipment, notes);
    }

    public static Exercise CreateSystem(
        string name,
        MuscleGroup muscleGroup,
        EquipmentType equipment,
        string? notes = null)
    {
        var exercise = new Exercise
        {
            Id = Guid.NewGuid()
        };

        exercise.Update(name, muscleGroup, equipment, notes);

        return exercise;
    }

    public void Update(
        string name,
        MuscleGroup muscleGroup,
        EquipmentType equipment,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
        {
            throw new ArgumentException("Exercise name must contain 1 to 150 characters.", nameof(name));
        }

        if (!Enum.IsDefined(muscleGroup))
        {
            throw new ArgumentOutOfRangeException(nameof(muscleGroup));
        }

        if (!Enum.IsDefined(equipment))
        {
            throw new ArgumentOutOfRangeException(nameof(equipment));
        }

        if (!string.IsNullOrWhiteSpace(notes) && notes.Trim().Length > 500)
        {
            throw new ArgumentException("Notes must contain no more than 500 characters.", nameof(notes));
        }

        Name = name.Trim();
        MuscleGroup = muscleGroup;
        Equipment = equipment;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
