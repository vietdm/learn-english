using System.Text.Json;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.Core.Services;

public sealed class ProgressStore
{
    private readonly ProjectPathGuard _guard;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public ProgressStore(ProjectPathGuard guard)
    {
        _guard = guard;
    }

    public string ProgressFilePath => _guard.ResolveInsideRoot("data", "progress.json");

    public ProgressState Load(IReadOnlyList<StageDocument> existingStages)
    {
        var path = ProgressFilePath;
        ProgressState state;

        var wasCorrupt = false;
        if (!File.Exists(path))
        {
            state = CreateDefault(existingStages);
        }
        else
        {
            try
            {
                var json = File.ReadAllText(path);
                state = JsonSerializer.Deserialize<ProgressState>(json, JsonOptions) ?? CreateDefault(existingStages);
                state.CompletedStages ??= [];
                state.SmartcardSessions ??= [];
                state.WeakWords ??= [];
                state.Settings ??= new UserSettings();
            }
            catch
            {
                wasCorrupt = true;
                var stamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss");
                var backupPath = _guard.ResolveInsideRoot("data", $"progress.corrupt.{stamp}.json");
                try
                {
                    _guard.WriteAllTextAtomic(backupPath, File.ReadAllText(path));
                }
                catch
                {
                    // Best-effort backup
                }
                state = CreateDefault(existingStages);
            }
        }

        ReconcileWithStages(state, existingStages);
        if (wasCorrupt)
        {
            Save(state);
        }
        return state;
    }

    public void Save(ProgressState state)
    {
        var json = JsonSerializer.Serialize(state, JsonOptions);
        _guard.WriteAllTextAtomic(ProgressFilePath, json);
    }

    public static void ReconcileWithStages(ProgressState state, IReadOnlyList<StageDocument> existingStages)
    {
        if (existingStages.Count == 0)
        {
            state.UnlockedStageNumber = 1;
            return;
        }

        var orderedNumbers = existingStages.Select(s => s.StageNumber).OrderBy(n => n).ToList();
        var minStage = orderedNumbers[0];
        if (state.UnlockedStageNumber < minStage)
        {
            state.UnlockedStageNumber = minStage;
        }
        else if (!orderedNumbers.Contains(state.UnlockedStageNumber))
        {
            // Point to the first existing stage >= current frontier, or highest existing stage
            var next = orderedNumbers.FirstOrDefault(n => n >= state.UnlockedStageNumber);
            state.UnlockedStageNumber = next > 0 ? next : orderedNumbers[^1];
        }

        // Advance frontier across already-completed stages when a new stage is added after them
        while (state.CompletedStages.ContainsKey(state.UnlockedStageNumber))
        {
            var nextStage = orderedNumbers.FirstOrDefault(n => n > state.UnlockedStageNumber);
            if (nextStage <= 0) break;
            state.UnlockedStageNumber = nextStage;
        }

        var stageMap = existingStages.ToDictionary(s => s.StageNumber);
        foreach (var key in state.SmartcardSessions.Keys.ToList())
        {
            var session = state.SmartcardSessions[key];
            if (session.StageNumber > 0 && stageMap.TryGetValue(session.StageNumber, out var doc))
            {
                state.SmartcardSessions[key] = ReconcileSession(session, doc);
            }
            else if (session.StageNumber > 0)
            {
                state.SmartcardSessions.Remove(key);
            }
        }
    }

    public static SmartcardSessionState ReconcileSession(SmartcardSessionState session, StageDocument stage)
    {
        var validIds = stage.Words.Select(w => w.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var prevQueue = session.QueueWordIds ?? [];
        var prevFront = prevQueue.Count > 0 ? prevQueue[0] : null;

        var clean = (session.CleanMasteredWordIds ?? [])
            .Where(validIds.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var cleanSet = clean.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var queue = prevQueue
            .Where(id => validIds.Contains(id) && !cleanSet.Contains(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var queueSet = queue.ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Append any newly added words that are neither mastered nor queued
        foreach (var w in stage.Words)
        {
            if (!cleanSet.Contains(w.Id) && !queueSet.Contains(w.Id))
            {
                queue.Add(w.Id);
                queueSet.Add(w.Id);
            }
        }

        var dirty = (session.DirtyWordIds ?? [])
            .Where(validIds.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var newFront = queue.Count > 0 ? queue[0] : null;
        var frontUnchanged = prevFront is not null && string.Equals(prevFront, newFront, StringComparison.OrdinalIgnoreCase);

        var cardDirs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (session.CardDirections is not null)
        {
            foreach (var (k, v) in session.CardDirections)
            {
                if (validIds.Contains(k))
                {
                    cardDirs[k] = v;
                }
            }
        }
        if (string.Equals(session.Direction, SmartcardEngine.Mixed, StringComparison.OrdinalIgnoreCase))
        {
            var missing = queue.Where(id => !cardDirs.ContainsKey(id)).ToList();
            if (missing.Count > 0)
            {
                var assigned = SmartcardEngine.AssignBalancedCardDirections(missing, Random.Shared);
                foreach (var (k, v) in assigned) cardDirs[k] = v;
            }
        }

        return new SmartcardSessionState
        {
            StageNumber = stage.StageNumber,
            Direction = session.Direction,
            QueueWordIds = queue,
            CleanMasteredWordIds = clean,
            DirtyWordIds = dirty,
            CardDirections = cardDirs,
            CurrentTurnHintStep = frontUnchanged ? session.CurrentTurnHintStep : 0
        };
    }

    private static ProgressState CreateDefault(IReadOnlyList<StageDocument> existingStages)
    {
        var firstStage = existingStages.Count > 0 ? existingStages.Min(s => s.StageNumber) : 1;
        return new ProgressState
        {
            UnlockedStageNumber = firstStage,
            Settings = new UserSettings()
        };
    }
}
