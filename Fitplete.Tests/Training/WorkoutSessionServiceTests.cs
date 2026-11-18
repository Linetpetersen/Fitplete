using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Application.Training.Services;
using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutSessionServiceTests
{
    private readonly DateOnly _date = new(2026, 11, 17);

    private static SaveWorkoutSessionRequest BuildSave(
        WorkoutSessionResponse session, Guid exerciseId, bool completed = true)
    {
        return new SaveWorkoutSessionRequest(session.Revision, "Upper Body", null,
            session.WorkoutDate, null,
            [new SaveWorkoutSessionExerciseRequest(exerciseId, null,
                [new SaveWorkoutSessionSetRequest(10, 65m, WorkoutSetType.Normal, completed)])]);
    }

    [Test]
    public async Task Finish_WithTemplateUpdate_ChangesTemplateAndUsesOneSave()
    {
        var sessions = new MemorySessions();
        var templates = new MemoryTemplates();
        var catalog = new MemoryCatalog();
        Guid owner = Guid.NewGuid();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var template = new WorkoutTemplate(owner, "Upper Body");
        template.ReplaceExercises([new WorkoutTemplateExercise(template.Id, exercise.Id,
            exercise.Name, exercise.MuscleGroup, exercise.Equipment, 0, [(8, 60m)])]);
        templates.Templates.Add(template);
        var service = new WorkoutSessionService(sessions, templates, catalog);

        WorkoutSessionResponse started = await service.StartAsync(owner,
            new StartWorkoutSessionRequest(template.Id, _date, null));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, owner,
            BuildSave(started, exercise.Id));
        int beforeFinishSaves = sessions.SaveCount;
        WorkoutSessionResponse finished = await service.FinishAsync(saved.Id, owner,
            new FinishWorkoutSessionRequest(saved.Revision, true));

        Assert.That(finished.Status, Is.EqualTo(WorkoutSessionStatus.Completed));
        Assert.That(sessions.SaveCount, Is.EqualTo(beforeFinishSaves + 1));
        Assert.That(template.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(65m));
        Assert.That(template.Revision, Is.EqualTo(2));
    }

    [Test]
    public async Task Finish_CannotUpdateTemplateThatWasDeleted()
    {
        var sessions = new MemorySessions();
        var templates = new MemoryTemplates();
        var catalog = new MemoryCatalog();
        Guid owner = Guid.NewGuid();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var template = new WorkoutTemplate(owner, "Upper Body");
        template.ReplaceExercises([new WorkoutTemplateExercise(template.Id, exercise.Id,
            exercise.Name, exercise.MuscleGroup, exercise.Equipment, 0, [(8, 60m)])]);
        templates.Templates.Add(template);
        var service = new WorkoutSessionService(sessions, templates, catalog);
        WorkoutSessionResponse started = await service.StartAsync(owner,
            new StartWorkoutSessionRequest(template.Id, _date, null));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, owner,
            BuildSave(started, exercise.Id));
        templates.Templates.Clear();
        int savedBeforeFinish = sessions.SaveCount;

        await Assert.ThrowsAsync<WorkoutSessionConflictException>(() => service.FinishAsync(
            saved.Id, owner, new FinishWorkoutSessionRequest(saved.Revision, true)));
        Assert.That(sessions.SaveCount, Is.EqualTo(savedBeforeFinish));
        Assert.That(sessions.All.Single().Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
    }

    [Test]
    public async Task StartFromTemplate_CopiesSnapshotWithoutChangingTemplate()
    {
        var repository = new MemorySessions();
        var templates = new MemoryTemplates();
        var catalog = new MemoryCatalog();
        Guid user = Guid.NewGuid();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var template = new WorkoutTemplate(user, "Upper Body");
        template.ReplaceExercises([
            new WorkoutTemplateExercise(template.Id, exercise.Id, exercise.Name,
                exercise.MuscleGroup, exercise.Equipment, 0, [(8, 60m)])]);
        templates.Templates.Add(template);
        var service = new WorkoutSessionService(repository, templates, catalog);

        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(template.Id, _date, null));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, user,
            BuildSave(started, exercise.Id));

        Assert.That(started.WorkoutTemplateId, Is.EqualTo(template.Id));
        Assert.That(started.Exercises.Single().Sets.Single().IsCompleted, Is.False);
        Assert.That(saved.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(65m));
        Assert.That(template.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(60m));
    }

    [Test]
    public async Task Start_OnlyOneActiveWorkoutPerUser()
    {
        var repository = new MemorySessions();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), new MemoryCatalog());
        Guid user = Guid.NewGuid();
        await service.StartAsync(user, new StartWorkoutSessionRequest(null, _date, "First"));

        await Assert.ThrowsAsync<WorkoutSessionConflictException>(() => service.StartAsync(
            user, new StartWorkoutSessionRequest(null, _date, "Second")));
        Assert.That(repository.All, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Start_WithOtherUsersTemplate_IsHidden()
    {
        var templates = new MemoryTemplates();
        templates.Templates.Add(new WorkoutTemplate(Guid.NewGuid(), "Private"));
        var service = new WorkoutSessionService(new MemorySessions(), templates, new MemoryCatalog());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.StartAsync(
            Guid.NewGuid(), new StartWorkoutSessionRequest(templates.Templates[0].Id, _date, null)));
    }

    [Test]
    public async Task Save_WithOtherUsersPrivateExercise_IsRejected()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        Exercise foreign = catalog.AddPrivate("Private row", Guid.NewGuid());
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "My workout"));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SaveAsync(
            started.Id, user, BuildSave(started, foreign.Id)));
        Assert.That(repository.SaveCount, Is.EqualTo(0));
    }

    [Test]
    public async Task ForeignUser_CannotReadEditOrDiscard()
    {
        var repository = new MemorySessions();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), new MemoryCatalog());
        Guid owner = Guid.NewGuid();
        Guid outsider = Guid.NewGuid();
        WorkoutSessionResponse session = await service.StartAsync(owner,
            new StartWorkoutSessionRequest(null, _date, "Private"));

        Assert.That(await service.GetByIdAsync(session.Id, outsider), Is.Null);
        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.SaveAsync(
            session.Id, outsider, new SaveWorkoutSessionRequest(session.Revision,
                "Changed", null, _date, null, [])));
        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.DiscardAsync(
            session.Id, outsider, session.Revision));
    }

    [Test]
    public async Task Save_StaleRevision_IsRejected()
    {
        var repository = new MemorySessions();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), new MemoryCatalog());
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "My workout"));
        var request = new SaveWorkoutSessionRequest(started.Revision, "Updated", null, _date, null, []);
        await service.SaveAsync(started.Id, user, request);

        await Assert.ThrowsAsync<WorkoutSessionConflictException>(() => service.SaveAsync(
            started.Id, user, request));
        Assert.That(repository.SaveCount, Is.EqualTo(1));
    }

    [Test]
    public async Task Finish_PreservesHistoryAndClearsActive()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Upper Body"));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, user,
            BuildSave(started, exercise.Id));

        WorkoutSessionResponse finished = await service.FinishAsync(started.Id, user,
            new FinishWorkoutSessionRequest(saved.Revision));
        IReadOnlyList<WorkoutSessionSummaryResponse> day = await service.GetCompletedForDateAsync(user, _date);

        Assert.That(finished.Status, Is.EqualTo(WorkoutSessionStatus.Completed));
        Assert.That(finished.TotalVolumeKg, Is.EqualTo(650m));
        Assert.That(await service.GetActiveAsync(user), Is.Null);
        Assert.That(day, Has.Count.EqualTo(1));
        Assert.That((await service.GetCompletedForDateAsync(Guid.NewGuid(), _date)), Is.Empty);
    }

    [Test]
    public async Task Discard_RemovesUnfinishedWorkout()
    {
        var repository = new MemorySessions();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), new MemoryCatalog());
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Disposable"));

        await service.DiscardAsync(started.Id, user, started.Revision);

        Assert.That(await service.GetActiveAsync(user), Is.Null);
        Assert.That(repository.All, Is.Empty);
    }

    [Test]
    public async Task Calendar_OnlyShowsSessionsWithCompletedSetsOrCompletedWorkouts()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Upper Body"));

        Assert.That(await service.GetCalendarAsync(user, _date, _date), Is.Empty);

        await service.SaveAsync(started.Id, user, BuildSave(started, exercise.Id));
        IReadOnlyList<WorkoutCalendarEntryResponse> activeEntries =
            await service.GetCalendarAsync(user, _date, _date);
        Assert.That(activeEntries, Has.Count.EqualTo(1));
        Assert.That(activeEntries[0].CompletedSetCount, Is.EqualTo(1));
        Assert.That(activeEntries[0].Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
        Assert.That(await service.GetCalendarAsync(Guid.NewGuid(), _date, _date), Is.Empty);

        WorkoutSessionResponse active = await service.GetActiveAsync(user)
            ?? throw new InvalidOperationException();
        await service.FinishAsync(started.Id, user, new FinishWorkoutSessionRequest(active.Revision));
        IReadOnlyList<WorkoutCalendarEntryResponse> completedEntries =
            await service.GetCalendarAsync(user, _date, _date);
        Assert.That(completedEntries, Has.Count.EqualTo(1));
        Assert.That(completedEntries[0].Status, Is.EqualTo(WorkoutSessionStatus.Completed));
    }

    [Test]
    public async Task Calendar_RejectsRangesLongerThanFortyTwoDays()
    {
        var service = new WorkoutSessionService(
            new MemorySessions(), new MemoryTemplates(), new MemoryCatalog());

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetCalendarAsync(
            Guid.NewGuid(), _date, _date.AddDays(42)));
    }

    [Test]
    public async Task HistoryAndCorrection_OnlyExposeOwnedCompletedWorkouts()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        Guid outsider = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Upper Body"));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, user,
            BuildSave(started, exercise.Id));
        WorkoutSessionResponse finished = await service.FinishAsync(started.Id, user,
            new FinishWorkoutSessionRequest(saved.Revision));

        Assert.That((await service.GetHistoryAsync(user, 1)).Items, Has.Count.EqualTo(1));
        Assert.That((await service.GetHistoryAsync(outsider, 1)).Items, Is.Empty);
        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.DeleteCompletedAsync(
            finished.Id, outsider, finished.Revision));
        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.EditCompletedAsync(
            finished.Id, outsider, BuildSave(finished, exercise.Id)));

        var request = new SaveWorkoutSessionRequest(finished.Revision, "Corrected", "New notes",
            _date.AddDays(-1), null,
            [new SaveWorkoutSessionExerciseRequest(exercise.Id, null,
                [new SaveWorkoutSessionSetRequest(8, 70m, WorkoutSetType.Normal, true)])]);
        WorkoutSessionResponse corrected = await service.EditCompletedAsync(finished.Id, user, request);
        Assert.That(corrected.Title, Is.EqualTo("Corrected"));
        Assert.That(corrected.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(70m));
        await Assert.ThrowsAsync<WorkoutSessionConflictException>(() => service.DeleteCompletedAsync(
            corrected.Id, user, finished.Revision));
        await service.DeleteCompletedAsync(corrected.Id, user, corrected.Revision);
        Assert.That((await service.GetHistoryAsync(user, 1)).Items, Is.Empty);
    }

    [Test]
    public async Task Repeat_RequiresOwnershipAndNoActiveWorkout()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Upper Body"));
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, user,
            BuildSave(started, exercise.Id));
        WorkoutSessionResponse finished = await service.FinishAsync(started.Id, user,
            new FinishWorkoutSessionRequest(saved.Revision));

        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.RepeatAsync(
            finished.Id, Guid.NewGuid(), new RepeatWorkoutSessionRequest(_date.AddDays(1))));
        WorkoutSessionResponse repeated = await service.RepeatAsync(finished.Id, user,
            new RepeatWorkoutSessionRequest(_date.AddDays(1)));
        Assert.That(repeated.Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
        Assert.That(repeated.Exercises.Single().Sets.Single().IsCompleted, Is.False);
        await Assert.ThrowsAsync<WorkoutSessionConflictException>(() => service.RepeatAsync(
            finished.Id, user, new RepeatWorkoutSessionRequest(_date.AddDays(2))));
    }

    [Test]
    public async Task Progress_DoesNotLeakOtherUsersExercises()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse first = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "First"));
        WorkoutSessionResponse saved = await service.SaveAsync(first.Id, user, BuildSave(first, exercise.Id));
        await service.FinishAsync(first.Id, user, new FinishWorkoutSessionRequest(saved.Revision));
        WorkoutSessionResponse second = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date.AddDays(1), "Second"));
        await service.SaveAsync(second.Id, user, BuildSave(second, exercise.Id, false));

        IReadOnlyList<WorkoutExerciseProgressResponse> progress = await service.GetProgressAsync(
            second.Id, user);
        Assert.That(progress.Single().Previous?.Sets.Single().WeightKg, Is.EqualTo(65m));
        Assert.That(progress.Single().BestWeightKg, Is.EqualTo(65m));
        await Assert.ThrowsAsync<WorkoutSessionAccessDeniedException>(() => service.GetProgressAsync(
            second.Id, Guid.NewGuid()));
    }

    [Test]
    public async Task Progress_BackdatedWorkout_IgnoresLaterWorkoutDates()
    {
        var repository = new MemorySessions();
        var catalog = new MemoryCatalog();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), catalog);
        Guid user = Guid.NewGuid();
        WorkoutSessionResponse later = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date.AddDays(5), "Later"));
        WorkoutSessionResponse saved = await service.SaveAsync(later.Id, user,
            BuildSave(later, exercise.Id));
        await service.FinishAsync(later.Id, user, new FinishWorkoutSessionRequest(saved.Revision));

        WorkoutSessionResponse earlier = await service.StartAsync(user,
            new StartWorkoutSessionRequest(null, _date, "Backdated"));
        await service.SaveAsync(earlier.Id, user, BuildSave(earlier, exercise.Id, false));

        IReadOnlyList<WorkoutExerciseProgressResponse> progress = await service.GetProgressAsync(
            earlier.Id, user);
        Assert.That(progress.Single().Previous, Is.Null);
        Assert.That(progress.Single().BestWeightKg, Is.Null);
    }

    [Test]
    public async Task ProfileKeepsTotalAcrossPagesAndExcludesActiveAndForeignSessions()
    {
        Guid owner = Guid.NewGuid();
        var repository = new MemorySessions();
        for (int index = 0; index < 30; index++)
        {
            var session = new WorkoutSession(index == 29 ? Guid.NewGuid() : owner, _date.AddDays(-index), $"Workout {index}");
            session.ReplaceExercises([new WorkoutSessionExerciseInput(Guid.NewGuid(), "Saved Bench", MuscleGroup.Chest,
                EquipmentType.Barbell, null, [new WorkoutSessionSetInput(8, 60, WorkoutSetType.Normal, true)])]);
            session.Finish();
            repository.All.Add(session);
        }
        repository.All.Add(new WorkoutSession(owner, _date.AddDays(1), "Active"));
        var service = new WorkoutSessionService(repository, new MemoryTemplates(), new MemoryCatalog());
        var first = await service.GetProfileAsync(owner, 1);
        var second = await service.GetProfileAsync(owner, 2);
        var third = await service.GetProfileAsync(owner, 3);
        Assert.That(first.TotalWorkouts, Is.EqualTo(29));
        Assert.That(second.TotalWorkouts, Is.EqualTo(29));
        Assert.That(third.TotalWorkouts, Is.EqualTo(29));
        Assert.That(first.Items, Has.Count.EqualTo(10));
        Assert.That(second.Items, Has.Count.EqualTo(10));
        Assert.That(third.Items, Has.Count.EqualTo(9));
        Assert.That(first.HasMore, Is.True);
        Assert.That(third.HasMore, Is.False);
        Assert.That(first.Items[0].Title, Is.EqualTo("Workout 0"));
        Assert.That(first.Items[0].Exercises[0].ExerciseName, Is.EqualTo("Saved Bench"));
        Assert.That(first.Items.Concat(second.Items).Concat(third.Items).Select(item => item.Id).Distinct().Count(), Is.EqualTo(29));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetProfileAsync(owner, 0));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetProfileAsync(Guid.Empty, 1));
    }

    [Test]
    public async Task StartNow_UsesCurrentCopenhagenDate()
    {
        var sessions = new MemorySessions();
        var service = new WorkoutSessionService(sessions, new MemoryTemplates(), new MemoryCatalog());
        WorkoutSessionResponse started = await service.StartNowAsync(Guid.NewGuid(), null, "Now");
        Assert.That(started.WorkoutDate, Is.EqualTo(Fitplete.Application.Training.WorkoutLocalTime.Today()));
        Assert.That(started.WorkoutDate, Is.EqualTo(Fitplete.Application.Training.WorkoutLocalTime.DateAt(started.StartedAtUtc)));
    }

    [Test]
    public async Task SaveActive_PreservesExerciseRestAndTimerOwner()
    {
        var sessions = new MemorySessions();
        var templates = new MemoryTemplates();
        var catalog = new MemoryCatalog();
        Guid userId = Guid.NewGuid();
        Exercise exercise = catalog.AddOfficial("Bench Press");
        var service = new WorkoutSessionService(sessions, templates, catalog);
        WorkoutSessionResponse session = await service.StartNowAsync(userId, null, "Bench Day");
        DateTime restEnd = DateTime.UtcNow.AddSeconds(150);
        var request = new SaveWorkoutSessionRequest(session.Revision, "Bench Day", null,
            session.WorkoutDate, restEnd,
            [new SaveWorkoutSessionExerciseRequest(exercise.Id, null,
                [new SaveWorkoutSessionSetRequest(8, 60m, WorkoutSetType.Normal, true)], null, 150)],
            exercise.Id);

        WorkoutSessionResponse saved = await service.SaveAsync(session.Id, userId, request);
        Assert.That(saved.Exercises.Single().RestSeconds, Is.EqualTo(150));
        Assert.That(saved.RestExerciseId, Is.EqualTo(exercise.Id));
        Assert.That(saved.RestEndsAtUtc, Is.Not.Null);
        Assert.That(saved.WorkoutDate, Is.EqualTo(session.WorkoutDate));
    }

    [Test]
    public async Task SaveActive_IgnoresAnAttemptToChangeStartDate()
    {
        var sessions = new MemorySessions();
        var service = new WorkoutSessionService(sessions, new MemoryTemplates(), new MemoryCatalog());
        Guid owner = Guid.NewGuid();
        WorkoutSessionResponse started = await service.StartNowAsync(owner, null, "Current workout");
        var request = new SaveWorkoutSessionRequest(started.Revision, "Current workout", null,
            new DateOnly(2030, 1, 1), null, []);
        WorkoutSessionResponse saved = await service.SaveAsync(started.Id, owner, request);
        Assert.That(saved.WorkoutDate, Is.EqualTo(started.WorkoutDate));
    }

    private sealed class MemorySessions : IWorkoutSessionRepository
    {
        public List<WorkoutSession> All { get; } = [];
        public int SaveCount { get; private set; }

        public Task<(int TotalWorkouts, IReadOnlyList<WorkoutSession> Sessions)> GetProfilePageAsync(
            Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var sessions = All.Where(item => item.UserId == userId && item.Status == WorkoutSessionStatus.Completed)
                .OrderByDescending(item => item.WorkoutDate).ThenByDescending(item => item.CompletedAtUtc).ThenBy(item => item.Id).ToList();
            return Task.FromResult<(int, IReadOnlyList<WorkoutSession>)>((sessions.Count, sessions.Skip((page - 1) * pageSize).Take(pageSize + 1).ToList()));
        }

        public Task<WorkoutSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(All.FirstOrDefault(session => session.Id == id));
        }

        public Task<WorkoutSession?> GetActiveAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(All.FirstOrDefault(session =>
                session.UserId == userId && session.Status == WorkoutSessionStatus.InProgress));
        }

        public Task<IReadOnlyList<WorkoutSession>> GetCompletedForDateAsync(
            Guid userId, DateOnly date, int take, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorkoutSession> result = All.Where(session =>
                session.UserId == userId && session.WorkoutDate == date &&
                session.Status == WorkoutSessionStatus.Completed).Take(take).ToList();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<WorkoutCalendarEntryResponse>> GetCalendarAsync(
            Guid userId, DateOnly from, DateOnly to,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorkoutCalendarEntryResponse> result = All
                .Where(session => session.UserId == userId &&
                    session.WorkoutDate >= from && session.WorkoutDate <= to)
                .Where(session => session.Status == WorkoutSessionStatus.Completed ||
                    session.Exercises.SelectMany(exercise => exercise.Sets).Any(set => set.IsCompleted))
                .OrderBy(session => session.WorkoutDate)
                .Select(session => new WorkoutCalendarEntryResponse(
                    session.Id, session.Title, session.WorkoutDate, session.Status,
                    session.Exercises.SelectMany(exercise => exercise.Sets).Count(set => set.IsCompleted)))
                .ToList();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<WorkoutSessionSummaryResponse>> GetHistoryPageAsync(
            Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorkoutSessionSummaryResponse> result = All
                .Where(session => session.UserId == userId &&
                    session.Status == WorkoutSessionStatus.Completed)
                .OrderByDescending(session => session.WorkoutDate)
                .ThenByDescending(session => session.CompletedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize + 1)
                .Select(session => new WorkoutSessionSummaryResponse(session.Id, session.Title,
                    session.WorkoutDate, session.CompletedAtUtc!.Value,
                    session.Exercises.Count,
                    session.Exercises.SelectMany(exercise => exercise.Sets)
                        .Count(set => set.IsCompleted)))
                .ToList();
            return Task.FromResult(result);
        }

        public Task<WorkoutSession?> GetLastCompletedForExerciseAsync(
            Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(All.Where(session => session.UserId == userId &&
                session.Status == WorkoutSessionStatus.Completed &&
                (session.WorkoutDate < workoutDate ||
                 (session.WorkoutDate == workoutDate && session.CompletedAtUtc < beforeUtc)) &&
                session.Exercises.Any(exercise => exercise.ExerciseId == exerciseId &&
                    exercise.Sets.Any(set => set.IsCompleted)))
                .OrderByDescending(session => session.WorkoutDate)
                .ThenByDescending(session => session.CompletedAtUtc)
                .FirstOrDefault());
        }

        public Task<(decimal? BestWeightKg, decimal? BestEstimatedOneRepMaxKg)> GetPersonalRecordAsync(
            Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc,
            CancellationToken cancellationToken = default)
        {
            var sets = All.Where(session => session.UserId == userId &&
                    session.Status == WorkoutSessionStatus.Completed &&
                    (session.WorkoutDate < workoutDate ||
                     (session.WorkoutDate == workoutDate && session.CompletedAtUtc < beforeUtc)))
                .SelectMany(session => session.Exercises)
                .Where(exercise => exercise.ExerciseId == exerciseId)
                .SelectMany(exercise => exercise.Sets)
                .Where(set => set.IsCompleted && set.WeightKg.HasValue &&
                    set.Repetitions.HasValue &&
                    (set.SetType == WorkoutSetType.Normal || set.SetType == WorkoutSetType.Failure))
                .ToArray();
            decimal? weight = sets.Select(set => set.WeightKg).DefaultIfEmpty().Max();
            decimal? oneRep = sets.Where(set => set.Repetitions <= 12)
                .Select(set => (decimal?)(set.WeightKg!.Value *
                    (1m + set.Repetitions!.Value / 30m)))
                .DefaultIfEmpty().Max();
            return Task.FromResult((weight, oneRep));
        }

        public Task AddAsync(WorkoutSession session, CancellationToken cancellationToken = default)
        {
            All.Add(session);
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(WorkoutSession session, CancellationToken cancellationToken = default)
        {
            All.Remove(session);
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryTemplates : IWorkoutTemplateRepository
    {
        public List<WorkoutTemplate> Templates { get; } = [];

        public Task<WorkoutTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Templates.FirstOrDefault(template => template.Id == id));
        }

        public Task<IReadOnlyList<WorkoutTemplate>> GetPageAsync(
            Guid userId, int page, int take, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorkoutTemplate> result = Templates.Where(template => template.UserId == userId)
                .Take(take).ToList();
            return Task.FromResult(result);
        }

        public Task AddAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
        {
            Templates.Add(template);
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
        {
            Templates.Remove(template);
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryCatalog : IWorkoutTemplateExerciseCatalog
    {
        private readonly List<Exercise> _items = [];

        public Exercise AddOfficial(string name)
        {
            Exercise exercise = Exercise.CreateSystem(name, MuscleGroup.Chest, EquipmentType.Barbell);
            _items.Add(exercise);
            return exercise;
        }

        public Exercise AddPrivate(string name, Guid userId)
        {
            var exercise = new Exercise(name, MuscleGroup.Back, EquipmentType.Cable, userId);
            _items.Add(exercise);
            return exercise;
        }

        public Task<IReadOnlyList<Exercise>> GetAvailableAsync(
            Guid userId, IReadOnlyCollection<Guid> exerciseIds, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Exercise> accessible = _items.Where(exercise =>
                exerciseIds.Contains(exercise.Id) &&
                (exercise.CreatedByUserId is null || exercise.CreatedByUserId == userId)).ToList();
            return Task.FromResult(accessible);
        }
    }
}
