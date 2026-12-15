namespace LearnEnglish.Core.Models;

public sealed record StageCompletion(DateTimeOffset CompletedAt, int ReviewCount = 1);

public sealed record WeakWordEntry(
    int StageNumber,
    string Term,
    int MissCount,
    DateTimeOffset LastMissedAt);

public sealed record UserSettings(
    string Theme = "light",
    double PlaybackRate = 1.0,
    string Voice = "en-US-AndrewNeural",
    int AutoplayPauseMs = 1500,
    string SmartcardDirection = "mixed",
    bool ShuffleSmartcard = true,
    bool AutoPlayOnAnswer = true,
    bool StartWithWindows = false,
    bool RunInBackground = true,
    bool NotificationsEnabled = false,
    int NotificationIntervalMinutes = 60);

public sealed class SmartcardSessionState
{
    public int StageNumber { get; set; }
    public string Direction { get; set; } = "mixed";
    public List<string> QueueWordIds { get; set; } = [];
    public List<string> CleanMasteredWordIds { get; set; } = [];
    public List<string> DirtyWordIds { get; set; } = [];
    public Dictionary<string, string> CardDirections { get; set; } = [];
    public int CurrentTurnHintStep { get; set; }
}

public sealed class ProgressState
{
    public int UnlockedStageNumber { get; set; } = 1;
    public Dictionary<int, StageCompletion> CompletedStages { get; set; } = [];
    public Dictionary<string, SmartcardSessionState> SmartcardSessions { get; set; } = [];
    public Dictionary<string, WeakWordEntry> WeakWords { get; set; } = [];
    public UserSettings Settings { get; set; } = new();
}
