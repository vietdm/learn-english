using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using Xunit;

namespace LearnEnglish.Tests;

public class SmartcardEngineTests
{
    private static StageDocument BuildStage(int stageNum = 1) => new(
        stageNum,
        $"Stage {stageNum}",
        "Đời sống",
        [
            new VocabEntry($"s{stageNum:D2}-wake-up", 1, "wake up", "/weɪk ʌp/", "dậy, tỉnh giấc", "I wake up at six.", "Tôi dậy lúc 6 giờ."),
            new VocabEntry($"s{stageNum:D2}-alarm", 2, "alarm", "/əˈlɑɹm/", "chuông báo thức", "Set your alarm.", "Đặt báo thức.")
        ],
        null,
        null);

    [Fact]
    public void NormalizeEnglishAnswer_HandlesCaseSpacesAndPunctuation()
    {
        Assert.Equal("wake up", SmartcardEngine.NormalizeEnglishAnswer("  Wake   UP! "));
        Assert.Equal("rate limit", SmartcardEngine.NormalizeEnglishAnswer("Rate limit."));
    }

    [Fact]
    public void BuildMaskedHint_ShowsFirstLetterAndBlanksPerWord()
    {
        var masked = SmartcardEngine.BuildMaskedHint("wake up");
        Assert.Equal("w _ _ _   u _", masked);
    }

    [Fact]
    public void RequestHint_Step1ThenStep2_MarksDirtyRecordsWeakWordAndRequeues()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        var session = SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);

        var h1 = SmartcardEngine.RequestHint(progress, stage, SmartcardEngine.ViToEn, "s01-wake-up");
        Assert.Equal(1, h1.HintStep);
        Assert.Contains("w _ _ _", h1.HintText);
        Assert.Contains("/weɪk ʌp/", h1.HintText);

        var h2 = SmartcardEngine.RequestHint(progress, stage, SmartcardEngine.ViToEn, "s01-wake-up");
        Assert.Equal(2, h2.HintStep);
        Assert.Equal("wake up", h2.FullAnswer);

        // Even typing the correct answer after using Hint must NOT count as clean mastery yet
        var res = SmartcardEngine.SubmitViToEn(progress, stage, "s01-wake-up", "wake up");
        Assert.True(res.WasHinted);
        Assert.False(res.CountedAsCleanMastery);
        Assert.DoesNotContain("s01-wake-up", res.Session.CleanMasteredWordIds);
        Assert.Contains("s01-wake-up", res.Session.QueueWordIds);
        Assert.True(progress.WeakWords.ContainsKey("s01-wake-up"));
    }

    [Fact]
    public void CanCompleteStage_FalseUntilAllWordsCleanWithoutHint_TrueInEitherDirection()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);

        Assert.False(SmartcardEngine.CanCompleteStage(progress, stage));
        SmartcardEngine.SubmitViToEn(progress, stage, "s01-wake-up", "wake up");
        Assert.False(SmartcardEngine.CanCompleteStage(progress, stage));

        SmartcardEngine.SubmitViToEn(progress, stage, "s01-alarm", "alarm");
        Assert.True(SmartcardEngine.CanCompleteStage(progress, stage));

        // Also works in EN -> VI independently
        var progress2 = new ProgressState();
        SmartcardEngine.StartOrResume(progress2, stage, SmartcardEngine.EnToVi, shuffle: false);
        SmartcardEngine.ConfirmEnToVi(progress2, stage, "s01-wake-up", remembered: true);
        SmartcardEngine.ConfirmEnToVi(progress2, stage, "s01-alarm", remembered: true);
        Assert.True(SmartcardEngine.CanCompleteStage(progress2, stage));
    }

    [Fact]
    public void DirectionSwitch_MidSession_PreservesIndependentStatePerDirection()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        SmartcardEngine.SubmitViToEn(progress, stage, "s01-wake-up", "wake up");

        // Switch to EN->VI mid-session
        var enSession = SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.EnToVi, shuffle: false);
        Assert.Empty(enSession.CleanMasteredWordIds);
        Assert.Equal(2, enSession.QueueWordIds.Count);

        // Switch back to VI->EN: progress is still preserved
        var viSession = SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        Assert.Equal(["s01-wake-up"], viSession.CleanMasteredWordIds);
        Assert.Equal(["s01-alarm"], viSession.QueueWordIds);
    }

    [Fact]
    public void CompleteStage_SkipsDeletedGap_UnlocksNextExistingStage()
    {
        var stage1 = BuildStage(1);
        var stage3 = BuildStage(3);
        var progress = new ProgressState { UnlockedStageNumber = 1 };
        SmartcardEngine.StartOrResume(progress, stage1, SmartcardEngine.ViToEn, shuffle: false);
        SmartcardEngine.SubmitViToEn(progress, stage1, "s01-wake-up", "wake up");
        SmartcardEngine.SubmitViToEn(progress, stage1, "s01-alarm", "alarm");

        var result = SmartcardEngine.CompleteStage(progress, [stage1, stage3], 1);
        Assert.True(result.Succeeded);
        Assert.Equal(3, result.NextStageNumber);
        Assert.Equal(3, progress.UnlockedStageNumber);
        Assert.True(progress.CompletedStages.ContainsKey(1));
    }

    [Fact]
    public void WeakWords_GraduatesOnlyOnFirstAttemptClean_DoesNotGraduateAfterMissInSameSession()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        progress.WeakWords["s01-wake-up"] = new WeakWordEntry(1, "wake up", 2, DateTimeOffset.UtcNow);
        progress.WeakWords["s01-alarm"] = new WeakWordEntry(1, "alarm", 1, DateTimeOffset.UtcNow);

        SmartcardEngine.StartWeakWordsSession(progress, [stage], SmartcardEngine.ViToEn, shuffle: false);

        // Miss wake up first, then get it right on retry -> should NOT graduate from WeakWords
        var miss = SmartcardEngine.SubmitWeakWordViToEn(progress, [stage], "s01-wake-up", "wrong");
        Assert.False(miss.IsCorrect);
        Assert.True(progress.WeakWords.ContainsKey("s01-wake-up"));

        // Pass alarm cleanly on first attempt -> SHOULD graduate
        var passAlarm = SmartcardEngine.SubmitWeakWordViToEn(progress, [stage], "s01-alarm", "alarm");
        Assert.True(passAlarm.IsCorrect);
        Assert.False(progress.WeakWords.ContainsKey("s01-alarm"));

        // Retry wake up cleanly later in SAME session -> passes queue, but stays in WeakWords for next review
        var retryWake = SmartcardEngine.SubmitWeakWordViToEn(progress, [stage], "s01-wake-up", "wake up");
        Assert.True(retryWake.IsCorrect);
        Assert.True(progress.WeakWords.ContainsKey("s01-wake-up"));
    }

    [Fact]
    public void ReorderQueue_PreservesCleanMasteredAndDirtyProgress()
    {
        var stage = new StageDocument(1, "Three", "Đời sống",
        [
            new VocabEntry("s01-a", 1, "a", "/a/", "a", "A.", "A."),
            new VocabEntry("s01-b", 2, "b", "/b/", "b", "B.", "B."),
            new VocabEntry("s01-c", 3, "c", "/c/", "c", "C.", "C.")
        ], null, null);
        var progress = new ProgressState();
        SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        SmartcardEngine.SubmitViToEn(progress, stage, "s01-a", "a");

        var reordered = SmartcardEngine.ReorderRemainingQueue(progress, stage, SmartcardEngine.ViToEn, shuffle: true, new Random(42));
        Assert.Equal(["s01-a"], reordered.CleanMasteredWordIds);
        Assert.Equal(2, reordered.QueueWordIds.Count);
        Assert.DoesNotContain("s01-a", reordered.QueueWordIds);
    }

    [Fact]
    public void StartOrResume_ResumingAfterHint_ResetsCurrentTurnHintStep()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        SmartcardEngine.RequestHint(progress, stage, SmartcardEngine.ViToEn, "s01-wake-up");

        var resumed = SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        Assert.Equal(0, resumed.CurrentTurnHintStep);
        Assert.Contains("s01-wake-up", resumed.DirtyWordIds);
    }

    [Fact]
    public void SubmitViToEn_AlreadyMasteredWordNotInQueue_DoesNotDoubleMissOrMutate()
    {
        var stage = BuildStage(1);
        var progress = new ProgressState();
        SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.ViToEn, shuffle: false);
        SmartcardEngine.SubmitViToEn(progress, stage, "s01-wake-up", "wake up");

        // Duplicate/stale submit for s01-wake-up must throw InvalidOperationException
        Assert.Throws<InvalidOperationException>(() =>
            SmartcardEngine.SubmitViToEn(progress, stage, "s01-wake-up", "wrong"));
        Assert.Empty(progress.WeakWords);
    }

    [Fact]
    public void MixedMode_ShufflesWordsAndAssignsBalancedDirections_AllowsCompletionAcrossBothDirections()
    {
        var words = Enumerable.Range(1, 6)
            .Select(i => new VocabEntry($"s01-w{i}", i, $"word{i}", $"/w{i}/", $"nghĩa {i}", $"Ex {i}.", $"VD {i}."))
            .ToList();
        var stage = new StageDocument(1, "Mixed Stage", "Đời sống", words, null, null);
        var progress = new ProgressState();

        var session = SmartcardEngine.StartOrResume(progress, stage, SmartcardEngine.Mixed, shuffle: true, rng: new Random(7));
        Assert.Equal(SmartcardEngine.Mixed, session.Direction);
        Assert.Equal(6, session.CardDirections.Count);
        Assert.Equal(3, session.CardDirections.Values.Count(d => d == SmartcardEngine.ViToEn));
        Assert.Equal(3, session.CardDirections.Values.Count(d => d == SmartcardEngine.EnToVi));

        // Answer all 6 cards according to each card's assigned mixed direction
        foreach (var wordId in session.QueueWordIds.ToList())
        {
            var cardDir = session.CardDirections[wordId];
            var word = stage.Words.First(w => w.Id == wordId);
            if (cardDir == SmartcardEngine.ViToEn)
            {
                SmartcardEngine.SubmitViToEn(progress, stage, wordId, word.Term, SmartcardEngine.Mixed);
            }
            else
            {
                SmartcardEngine.ConfirmEnToVi(progress, stage, wordId, remembered: true, sessionDirection: SmartcardEngine.Mixed);
            }
        }

        Assert.True(SmartcardEngine.CanCompleteStage(progress, stage));
    }
}
