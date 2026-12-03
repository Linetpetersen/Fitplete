namespace Fitplete.Domain.Cycle;

[Flags]
public enum CycleSymptom
{
    None = 0, Cramps = 1, Headache = 2, Bloating = 4,
    Tiredness = 8, TenderBreasts = 16, BackPain = 32, Acne = 64, Nausea = 128,
    Diarrhea = 256, Constipation = 512, FoodCravings = 1024, SleepProblems = 2048,
    HotFlashes = 4096, Dizziness = 8192
}

public enum CycleMood
{
    Neutral = 1, Happy = 2, Sad = 3, Irritable = 4, Anxious = 5, Calm = 6,
    Energetic = 7, Sensitive = 8, Stressed = 9, Tearful = 10, Unmotivated = 11, MoodSwings = 12
}

public enum CycleBleeding { Spotting = 1, Light = 2, Medium = 3, Heavy = 4 }

public sealed class CycleDay
{
    public Guid UserId { get; private set; }
    public DateOnly Date { get; private set; }
    public CycleSymptom Symptoms { get; private set; }
    public CycleMood? Mood { get; private set; }
    public int MoodMask { get; private set; }
    public CycleBleeding? Bleeding { get; private set; }
    public string? Note { get; private set; }
    public const int MaxNoteLength = 1000;
    public IReadOnlyList<CycleMood> Moods => Enum.GetValues<CycleMood>()
        .Where(mood => (MoodMask & (1 << ((int)mood - 1))) != 0).ToArray();
    public bool HasEntries => Symptoms != CycleSymptom.None || MoodMask != 0 || Bleeding.HasValue || Note is not null;

    private CycleDay() { }

    public CycleDay(Guid userId, DateOnly date, CycleSymptom symptoms, CycleMood? mood,
        IReadOnlyCollection<CycleMood>? moods = null,
        CycleBleeding? bleeding = null, string? note = null)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A valid user is required.", nameof(userId));
        if (date == default) throw new ArgumentException("Angiv en dato.", nameof(date));
        UserId = userId;
        Date = date;
        Update(symptoms, mood, moods, bleeding, note);
    }

    public void Update(CycleSymptom symptoms, CycleMood? mood,
        IReadOnlyCollection<CycleMood>? moods = null,
        CycleBleeding? bleeding = null, string? note = null)
    {
        const CycleSymptom all = CycleSymptom.Cramps | CycleSymptom.Headache | CycleSymptom.Bloating |
            CycleSymptom.Tiredness | CycleSymptom.TenderBreasts | CycleSymptom.BackPain |
            CycleSymptom.Acne | CycleSymptom.Nausea | CycleSymptom.Diarrhea | CycleSymptom.Constipation |
            CycleSymptom.FoodCravings | CycleSymptom.SleepProblems | CycleSymptom.HotFlashes | CycleSymptom.Dizziness;
        if ((symptoms & ~all) != 0) throw new ArgumentException("Vælg gyldige symptomer.", nameof(symptoms));
        if (mood.HasValue && !Enum.IsDefined(mood.Value)) throw new ArgumentException("Vælg et gyldigt humør.", nameof(mood));
        var selectedMoods = moods ?? (mood.HasValue ? [mood.Value] : Array.Empty<CycleMood>());
        if (selectedMoods.Count > 12 || selectedMoods.Any(m => !Enum.IsDefined(m)))
            throw new ArgumentException("Vælg gyldige humørvalg.", nameof(moods));
        if (bleeding.HasValue && !Enum.IsDefined(bleeding.Value))
            throw new ArgumentException("Vælg en gyldig blødningsstyrke.", nameof(bleeding));
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note?.Length > MaxNoteLength) throw new ArgumentException("Dagsnoten må højst være på 1.000 tegn.", nameof(note));
        int moodMask = selectedMoods.Aggregate(0, (mask, m) => mask | (1 << ((int)m - 1)));
        Symptoms = symptoms;
        MoodMask = moodMask;
        Mood = selectedMoods.OrderBy(m => m).Select(m => (CycleMood?)m).FirstOrDefault();
        Bleeding = bleeding; Note = note;
    }
}
