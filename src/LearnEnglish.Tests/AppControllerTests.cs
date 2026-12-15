using System.Text.Json;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Xunit;

namespace LearnEnglish.Tests;

public class AppControllerTests : IDisposable
{
    private readonly string _tempRoot;

    public AppControllerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_CtrlTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
        SeedTwoStages(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private static void SeedTwoStages(string root)
    {
        var repo = new StageRepository(new ProjectPathGuard(root));
        repo.Save(new StageDocument(1, "Morning", "Đời sống",
        [
            new VocabEntry("", 1, "wake up", "/weɪk ʌp/", "dậy", "I wake up early.", "Tôi dậy sớm."),
            new VocabEntry("", 2, "alarm", "/əˈlɑɹm/", "báo thức", "Set an alarm.", "Đặt báo thức.")
        ], new SampleSentence("I wake up to the alarm.", "Tôi dậy khi chuông reo."),
           new PracticePrompt("Kể buổi sáng.", "Describe your morning.")));

        repo.Save(new StageDocument(2, "Home", "Đời sống",
        [
            new VocabEntry("", 1, "broom", "/bɹum/", "cây chổi", "Grab the broom.", "Lấy cây chổi.")
        ], null, null));
    }

    private static async Task<JsonDocument> CallAsync(AppController ctrl, string action, object? payload = null)
    {
        var req = JsonSerializer.Serialize(new { id = Guid.NewGuid().ToString("N"), action, payload });
        var resp = await ctrl.HandleMessageAsync(req, CancellationToken.None);
        return JsonDocument.Parse(resp);
    }

    [Fact]
    public async Task Bootstrap_FreshWorkspace_UnlocksStage1Only()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var doc = await CallAsync(ctrl, "app:bootstrap");

        Assert.True(doc.RootElement.GetProperty("ok").GetBoolean());
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(1, data.GetProperty("unlockedStageNumber").GetInt32());
        var stages = data.GetProperty("stages");
        Assert.Equal(2, stages.GetArrayLength());
        Assert.True(stages[0].GetProperty("isUnlocked").GetBoolean());
        Assert.False(stages[1].GetProperty("isUnlocked").GetBoolean());
    }

    [Fact]
    public async Task StageGet_LockedStage_RejectedForStudy_AllowedForManagement()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));

        using var denied = await CallAsync(ctrl, "stage:get", new { stageNumber = 2, forManagement = false });
        Assert.False(denied.RootElement.GetProperty("ok").GetBoolean());

        using var allowed = await CallAsync(ctrl, "stage:get", new { stageNumber = 2, forManagement = true });
        Assert.True(allowed.RootElement.GetProperty("ok").GetBoolean());
        Assert.Equal("Home", allowed.RootElement.GetProperty("data").GetProperty("title").GetString());
    }

    [Fact]
    public async Task Manager_CreateStageAndAddWord_WritesMarkdownAndTriggersAudioGeneration()
    {
        var events = new List<string>();
        int doneCount = 0;
        var allDoneTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false), (evName, payload) =>
        {
            lock (events) events.Add(evName);
            var json = JsonSerializer.Serialize(payload);
            if (evName == "audio:progress" && json.Contains("\"IsDone\":true", StringComparison.OrdinalIgnoreCase))
            {
                if (Interlocked.Increment(ref doneCount) >= 2)
                {
                    allDoneTcs.TrySetResult();
                }
            }
        });

        using var created = await CallAsync(ctrl, "manager:createStage", new
        {
            title = "API Basics",
            category = "Công nghệ",
            sampleEn = "Send a request.",
            sampleVi = "Gửi một yêu cầu.",
            practiceInstructionVi = "Thực hành.",
            practicePromptEn = "Explain REST."
        });
        Assert.True(created.RootElement.GetProperty("ok").GetBoolean());
        var stageNum = created.RootElement.GetProperty("data").GetProperty("stage").GetProperty("stageNumber").GetInt32();
        Assert.Equal(3, stageNum);

        using var added = await CallAsync(ctrl, "manager:upsertWord", new
        {
            stageNumber = 3,
            wordId = (string?)null,
            term = "endpoint",
            ipa = "/ˈɛndˌpɔɪnt/",
            meaningVi = "điểm truy cập API",
            exampleEn = "Call the endpoint.",
            exampleVi = "Gọi điểm truy cập API."
        });
        Assert.True(added.RootElement.GetProperty("ok").GetBoolean());

        await allDoneTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var guard = new ProjectPathGuard(_tempRoot);
        Assert.NotNull(AudioHash.ResolveExistingRelativeUrl(guard, AudioHash.DefaultVoice, "endpoint"));
        Assert.NotNull(AudioHash.ResolveExistingRelativeUrl(guard, AudioHash.DefaultVoice, "Call the endpoint."));
        Assert.Contains("audio:progress", events);
    }

    [Fact]
    public async Task Manager_SubmitWhileOffline_SavesMarkdownAndHandlesAudioFailureGracefully()
    {
        var doneTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(failAlways: true), (evName, payload) =>
        {
            var json = JsonSerializer.Serialize(payload);
            if (evName == "audio:progress" && json.Contains("\"IsDone\":true", StringComparison.OrdinalIgnoreCase))
            {
                doneTcs.TrySetResult();
            }
        });

        using var added = await CallAsync(ctrl, "manager:upsertWord", new
        {
            stageNumber = 1,
            wordId = (string?)null,
            term = "offline word",
            ipa = "/ˈɔfˌlaɪn/",
            meaningVi = "từ ngoại tuyến",
            exampleEn = "Works offline.",
            exampleVi = "Chạy ngoại tuyến."
        });
        Assert.True(added.RootElement.GetProperty("ok").GetBoolean());

        await doneTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Markdown must be persisted even though TTS failed
        var repo = new StageRepository(new ProjectPathGuard(_tempRoot));
        var reloaded = repo.Load(1)!;
        Assert.Contains(reloaded.Words, w => w.Term == "offline word");
        Assert.Null(AudioHash.ResolveExistingRelativeUrl(new ProjectPathGuard(_tempRoot), AudioHash.DefaultVoice, "offline word"));
    }

    [Fact]
    public async Task Manager_DeleteCurrentFrontierStage_KeepsUnlockedStageValid()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var del = await CallAsync(ctrl, "manager:deleteStage", new { stageNumber = 1 });
        Assert.True(del.RootElement.GetProperty("ok").GetBoolean());

        using var boot = await CallAsync(ctrl, "app:bootstrap");
        Assert.Equal(2, boot.RootElement.GetProperty("data").GetProperty("unlockedStageNumber").GetInt32());
    }

    [Fact]
    public async Task FullSmartcardFlow_CleanPasses_EnablesAndExecutesCompleteStage()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var start = await CallAsync(ctrl, "smartcard:start", new { stageNumber = 1, direction = "vi-to-en", shuffle = false });
        Assert.True(start.RootElement.GetProperty("ok").GetBoolean());

        // Cannot complete yet
        using var earlyComplete = await CallAsync(ctrl, "smartcard:completeStage", new { stageNumber = 1 });
        Assert.False(earlyComplete.RootElement.GetProperty("ok").GetBoolean());

        using var r1 = await CallAsync(ctrl, "smartcard:submitViToEn", new { stageNumber = 1, wordId = "s01-wake-up", answer = "wake up" });
        Assert.True(r1.RootElement.GetProperty("data").GetProperty("countedAsCleanMastery").GetBoolean());
        Assert.False(r1.RootElement.GetProperty("data").GetProperty("canCompleteStage").GetBoolean());

        using var r2 = await CallAsync(ctrl, "smartcard:submitViToEn", new { stageNumber = 1, wordId = "s01-alarm", answer = "alarm" });
        Assert.True(r2.RootElement.GetProperty("data").GetProperty("canCompleteStage").GetBoolean());

        using var completed = await CallAsync(ctrl, "smartcard:completeStage", new { stageNumber = 1 });
        Assert.True(completed.RootElement.GetProperty("ok").GetBoolean());
        Assert.Equal(2, completed.RootElement.GetProperty("data").GetProperty("nextStageNumber").GetInt32());
        Assert.Equal(2, completed.RootElement.GetProperty("data").GetProperty("unlockedStageNumber").GetInt32());
    }

    [Fact]
    public async Task PreviewEnToVi_ReturnsFuzzyKeywordScore()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var res = await CallAsync(ctrl, "smartcard:previewEnToVi", new
        {
            stageNumber = 1,
            wordId = "s01-alarm",
            typedVietnamese = "báo thức"
        });
        Assert.True(res.RootElement.GetProperty("ok").GetBoolean());
        Assert.True(res.RootElement.GetProperty("data").GetProperty("fuzzyScore").GetDouble() > 0.5);
    }

    [Fact]
    public async Task CreateStage_AfterCompletingLastStage_AutomaticallyUnlocksNewStage()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        // Complete stage 1 and stage 2
        await CallAsync(ctrl, "smartcard:start", new { stageNumber = 1, direction = "vi-to-en", shuffle = false });
        await CallAsync(ctrl, "smartcard:submitViToEn", new { stageNumber = 1, wordId = "s01-wake-up", answer = "wake up" });
        await CallAsync(ctrl, "smartcard:submitViToEn", new { stageNumber = 1, wordId = "s01-alarm", answer = "alarm" });
        await CallAsync(ctrl, "smartcard:completeStage", new { stageNumber = 1 });

        await CallAsync(ctrl, "smartcard:start", new { stageNumber = 2, direction = "vi-to-en", shuffle = false });
        await CallAsync(ctrl, "smartcard:submitViToEn", new { stageNumber = 2, wordId = "s02-broom", answer = "broom" });
        await CallAsync(ctrl, "smartcard:completeStage", new { stageNumber = 2 });

        // Now create stage 3 -> must be unlocked immediately!
        await CallAsync(ctrl, "manager:createStage", new { title = "Stage 3 New", category = "Tự thêm" });
        using var boot = await CallAsync(ctrl, "app:bootstrap");
        Assert.Equal(3, boot.RootElement.GetProperty("data").GetProperty("unlockedStageNumber").GetInt32());
    }

    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(0.75, 0.75)]
    [InlineData(1.0, 1.0)]
    public async Task SettingsUpdate_SupportsThreePlaybackRates(double requested, double expected)
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var res = await CallAsync(ctrl, "settings:update", new { playbackRate = requested });
        Assert.True(res.RootElement.GetProperty("ok").GetBoolean());
        Assert.Equal(expected, res.RootElement.GetProperty("data").GetProperty("settings").GetProperty("playbackRate").GetDouble());
    }

    [Fact]
    public async Task SettingsUpdate_PersistsStartupBackgroundAndNotificationOptions()
    {
        var ctrl = new AppController(new ProjectPathGuard(_tempRoot), new FakeTts(false));
        using var res = await CallAsync(ctrl, "settings:update", new
        {
            startWithWindows = true,
            runInBackground = true,
            notificationsEnabled = true,
            notificationIntervalMinutes = 45
        });

        Assert.True(res.RootElement.GetProperty("ok").GetBoolean());
        var s = res.RootElement.GetProperty("data").GetProperty("settings");
        Assert.True(s.GetProperty("startWithWindows").GetBoolean());
        Assert.True(s.GetProperty("runInBackground").GetBoolean());
        Assert.True(s.GetProperty("notificationsEnabled").GetBoolean());
        Assert.Equal(45, s.GetProperty("notificationIntervalMinutes").GetInt32());

        using var low = await CallAsync(ctrl, "settings:update", new { notificationIntervalMinutes = 0 });
        Assert.Equal(1, low.RootElement.GetProperty("data").GetProperty("settings").GetProperty("notificationIntervalMinutes").GetInt32());

        using var high = await CallAsync(ctrl, "settings:update", new { notificationIntervalMinutes = 9999 });
        Assert.Equal(1440, high.RootElement.GetProperty("data").GetProperty("settings").GetProperty("notificationIntervalMinutes").GetInt32());
    }

    private sealed class FakeTts(bool failAlways) : IEdgeTtsSynthesizer
    {
        public Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct)
        {
            if (failAlways) throw new HttpRequestException("Offline");
            return Task.FromResult(new byte[] { 0x49, 0x44, 0x33, 0x03, 0x00 });
        }
    }
}
