using System.ComponentModel.DataAnnotations;

namespace Fitplete.Mobile.Models;

public enum MuscleGroupOption
{
    Other = 0,
    Chest = 1,
    Back = 2,
    Shoulders = 3,
    Biceps = 4,
    Triceps = 5,
    Forearms = 6,
    Quadriceps = 7,
    Hamstrings = 8,
    Glutes = 9,
    Calves = 10,
    Core = 11,
    FullBody = 12
}

public enum EquipmentOption
{
    Other = 0,
    Barbell = 1,
    Dumbbell = 2,
    Machine = 3,
    Cable = 4,
    Bodyweight = 5,
    Kettlebell = 6,
    ResistanceBand = 7
}

public sealed class ExerciseItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public MuscleGroupOption MuscleGroup { get; set; }
    public EquipmentOption Equipment { get; set; }
    public string? Notes { get; set; }
    public Guid? CreatedByUserId { get; set; }
}

public sealed class ExerciseSearchPage
{
    public List<ExerciseItem> Items { get; set; } = [];
    public int Page { get; set; }
    public bool HasMore { get; set; }
}

public sealed class ExerciseForm
{
    [Required(ErrorMessage = "Angiv et navn.")]
    [StringLength(150, ErrorMessage = "Navnet må højst være 150 tegn.")]
    public string Name { get; set; } = string.Empty;

    public MuscleGroupOption MuscleGroup { get; set; } = MuscleGroupOption.Other;
    public EquipmentOption Equipment { get; set; } = EquipmentOption.Other;

    [StringLength(500, ErrorMessage = "Noter må højst være 500 tegn.")]
    public string? Notes { get; set; }
}

public static class ExerciseLabels
{
    public static string Group(MuscleGroupOption group)
    {
        return group switch
        {
            MuscleGroupOption.Chest => "Bryst",
            MuscleGroupOption.Back => "Ryg",
            MuscleGroupOption.Shoulders => "Skuldre",
            MuscleGroupOption.Biceps => "Biceps",
            MuscleGroupOption.Triceps => "Triceps",
            MuscleGroupOption.Forearms => "Underarme",
            MuscleGroupOption.Quadriceps => "Forside lår",
            MuscleGroupOption.Hamstrings => "Bagside lår",
            MuscleGroupOption.Glutes => "Baller",
            MuscleGroupOption.Calves => "Lægge",
            MuscleGroupOption.Core => "Mave / core",
            MuscleGroupOption.FullBody => "Hele kroppen",
            _ => "Andet"
        };
    }

    public static string Equipment(EquipmentOption equipment)
    {
        return equipment switch
        {
            EquipmentOption.Barbell => "Vægtstang",
            EquipmentOption.Dumbbell => "Håndvægt",
            EquipmentOption.Machine => "Maskine",
            EquipmentOption.Cable => "Kabel",
            EquipmentOption.Bodyweight => "Kropsvægt",
            EquipmentOption.Kettlebell => "Kettlebell",
            EquipmentOption.ResistanceBand => "Elastik",
            _ => "Andet"
        };
    }
}
