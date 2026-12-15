using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Xunit;

namespace LearnEnglish.Tests;

public class ProgressStoreTests : IDisposable
{
    private readonly string _tempRoot;

    public ProgressStoreTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_ProgressTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private static List<StageDocument> MakeStages(params int[] numbers) =>
        numbers.Select(n => new StageDocument(n, $"Stage {n}", "Đời sống",
            [new VocabEntry($"s{n:D2}-a", 1, "alpha", "/ˈælfə/", "an pha", "Alpha test.", "Thử an pha.")],
            null, null)).ToList();

    [Fact]
    public void Load_MissingFile_ReturnsDefaultUnlockedAtFirstExistingStage()
    {
        var store = new ProgressStore(new ProjectPathGuard(_tempRoot));
        var state = store.Load(MakeStages(1, 2, 3));
        Assert.Equal(1, state.UnlockedStageNumber);
        Assert.Equal("light", state.Settings.Theme);
        Assert.Equal("en-US-AndrewNeural", state.Settings.Voice);
        Assert.True(state.Settings.AutoPlayOnAnswer);
    }

    [Fact]
    public void Load_CorruptJson_BacksUpAndReturnsCleanDefault()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var path = guard.ResolveInsideRoot("data", "progress.json");
        guard.WriteAllTextAtomic(path, "{ this is truncated json ");

        var store = new ProgressStore(guard);
        var state = store.Load(MakeStages(1, 2));

        Assert.Equal(1, state.UnlockedStageNumber);
        var backups = Directory.GetFiles(guard.ResolveInsideRoot("data"), "progress.corrupt.*.json");
        Assert.Single(backups);

        // Second read-only Load must NOT create another backup because progress.json was healed on disk
        var second = store.Load(MakeStages(1, 2));
        Assert.Equal(1, second.UnlockedStageNumber);
        Assert.Single(Directory.GetFiles(guard.ResolveInsideRoot("data"), "progress.corrupt.*.json"));
    }

    [Fact]
    public void ReconcileWithStages_NewStageAddedAfterCompletedFinalStage_UnlocksNewStage()
    {
        var stages = MakeStages(1, 2, 3);
        var state = new ProgressState { UnlockedStageNumber = 2 };
        state.CompletedStages[1] = new StageCompletion(DateTimeOffset.UtcNow, 1);
        state.CompletedStages[2] = new StageCompletion(DateTimeOffset.UtcNow, 1);

        ProgressStore.ReconcileWithStages(state, stages);
        Assert.Equal(3, state.UnlockedStageNumber);
    }

    [Fact]
    public void ReconcileSession_FrontWordDeleted_ResetsCurrentTurnHintStep()
    {
        var editedStage = new StageDocument(1, "Edited", "Đời sống",
        [
            new VocabEntry("s01-b", 1, "b", "/b/", "b", "B.", "B.")
        ], null, null);

        var session = new SmartcardSessionState
        {
            StageNumber = 1,
            Direction = SmartcardEngine.ViToEn,
            QueueWordIds = ["s01-deleted-front", "s01-b"],
            CurrentTurnHintStep = 1
        };

        var reconciled = ProgressStore.ReconcileSession(session, editedStage);
        Assert.Equal(0, reconciled.CurrentTurnHintStep);
        Assert.Equal(["s01-b"], reconciled.QueueWordIds);
    }

    [Fact]
    public void ReconcileSession_StageEditedMidSession_DropsDeletedAndQueuesAddedWords()
    {
        var editedStage = new StageDocument(1, "Edited", "Đời sống",
        [
            new VocabEntry("s01-a", 1, "a", "/a/", "a", "A.", "A."),
            new VocabEntry("s01-c", 2, "c", "/c/", "c", "C.", "C.")
        ], null, null);

        var session = new SmartcardSessionState
        {
            StageNumber = 1,
            Direction = SmartcardEngine.ViToEn,
            QueueWordIds = ["s01-b"],
            CleanMasteredWordIds = ["s01-a", "s01-deleted"],
            DirtyWordIds = ["s01-b"]
        };

        var reconciled = ProgressStore.ReconcileSession(session, editedStage);
        Assert.Equal(["s01-a"], reconciled.CleanMasteredWordIds);
        Assert.Equal(["s01-c"], reconciled.QueueWordIds);
        Assert.Empty(reconciled.DirtyWordIds);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllStateFields()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var store = new ProgressStore(guard);
        var stages = MakeStages(1, 2, 3);
        var state = store.Load(stages);
        state.UnlockedStageNumber = 2;
        state.CompletedStages[1] = new StageCompletion(DateTimeOffset.UtcNow, 2);
        state.Settings = state.Settings with { Theme = "dark", PlaybackRate = 0.75 };

        store.Save(state);
        var reloaded = store.Load(stages);

        Assert.Equal(2, reloaded.UnlockedStageNumber);
        Assert.Equal(2, reloaded.CompletedStages[1].ReviewCount);
        Assert.Equal("dark", reloaded.Settings.Theme);
        Assert.Equal(0.75, reloaded.Settings.PlaybackRate);
    }
}
