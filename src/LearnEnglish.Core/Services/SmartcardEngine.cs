using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LearnEnglish.Core.Models;

namespace LearnEnglish.Core.Services;

public sealed record HintResult(
    int HintStep,
    string HintText,
    string? FullAnswer,
    string? ExampleEn,
    SmartcardSessionState Session);

public sealed record SubmitAnswerResult(
    bool IsCorrect,
    bool WasHinted,
    bool CountedAsCleanMastery,
    bool CanCompleteStage,
    bool GraduatedWeakWord,
    double FuzzyScore,
    string ExpectedAnswer,
    SmartcardSessionState Session);

public sealed record CompleteStageResult(
    bool Succeeded,
    string? Error,
    int? NextStageNumber,
    bool WasAlreadyCompleted,
    int UnlockedStageNumber);

public static partial class SmartcardEngine
{
    public const string ViToEn = "vi-to-en";
    public const string EnToVi = "en-to-vi";
    public const string Mixed = "mixed";

    public static string SessionKey(int stageNumber, string direction) => $"{stageNumber}:{NormalizeDirection(direction)}";
    public static string WeakSessionKey(string direction) => $"weak:{NormalizeDirection(direction)}";

    public static string NormalizeDirection(string? direction)
    {
        if (string.Equals(direction, EnToVi, StringComparison.OrdinalIgnoreCase)) return EnToVi;
        if (string.Equals(direction, ViToEn, StringComparison.OrdinalIgnoreCase)) return ViToEn;
        return Mixed;
    }

    public static Dictionary<string, string> AssignBalancedCardDirections(IReadOnlyList<string> wordIds, Random rng)
    {
        var dirs = new List<string>(wordIds.Count);
        for (int i = 0; i < wordIds.Count; i++)
        {
            dirs.Add(i % 2 == 0 ? ViToEn : EnToVi);
        }
        ShuffleInPlace(dirs, rng);
        var map = new Dictionary<string, string>(wordIds.Count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < wordIds.Count; i++)
        {
            map[wordIds[i]] = dirs[i];
        }
        return map;
    }

    public static string NormalizeEnglishAnswer(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var collapsed = MultiSpaceRegex().Replace(input.Trim().ToLowerInvariant(), " ");
        return collapsed.Trim('.', ',', '!', '?', ';', ':', '"', '\'');
    }

    public static double ComputeVietnameseKeywordScore(string? userInput, string? referenceMeaning)
    {
        var inputTokens = TokenizeVietnamese(userInput);
        var refTokens = TokenizeVietnamese(referenceMeaning);
        if (inputTokens.Count == 0 || refTokens.Count == 0) return 0.0;

        int matches = inputTokens.Count(t => refTokens.Contains(t));
        var precision = (double)matches / inputTokens.Count;
        var recall = (double)matches / refTokens.Count;
        return Math.Round(Math.Max(precision * 0.7 + recall * 0.3, recall), 2);
    }

    public static string BuildMaskedHint(string term)
    {
        var words = (term ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var maskedWords = new List<string>(words.Length);
        foreach (var w in words)
        {
            if (w.Length <= 1)
            {
                maskedWords.Add(w);
                continue;
            }
            var chars = new List<string>(w.Length) { w[0].ToString() };
            for (int i = 1; i < w.Length; i++)
            {
                chars.Add(char.IsLetterOrDigit(w[i]) ? "_" : w[i].ToString());
            }
            maskedWords.Add(string.Join(' ', chars));
        }
        return string.Join("   ", maskedWords);
    }

    public static SmartcardSessionState StartOrResume(
        ProgressState progress,
        StageDocument stage,
        string direction,
        bool shuffle,
        bool forceRestart = false,
        Random? rng = null,
        bool resetTurnHint = true)
    {
        var dir = NormalizeDirection(direction);
        var key = SessionKey(stage.StageNumber, dir);

        if (!forceRestart && progress.SmartcardSessions.TryGetValue(key, out var existing))
        {
            var reconciled = ProgressStore.ReconcileSession(existing, stage);
            if (resetTurnHint)
            {
                reconciled.CurrentTurnHintStep = 0;
            }
            progress.SmartcardSessions[key] = reconciled;
            return reconciled;
        }

        var ids = stage.Words.Select(w => w.Id).ToList();
        var random = rng ?? Random.Shared;
        if (shuffle || dir == Mixed)
        {
            ShuffleInPlace(ids, random);
        }

        var cardDirs = dir == Mixed
            ? AssignBalancedCardDirections(ids, random)
            : ids.ToDictionary(id => id, _ => dir, StringComparer.OrdinalIgnoreCase);

        var fresh = new SmartcardSessionState
        {
            StageNumber = stage.StageNumber,
            Direction = dir,
            QueueWordIds = ids,
            CleanMasteredWordIds = [],
            DirtyWordIds = [],
            CardDirections = cardDirs,
            CurrentTurnHintStep = 0
        };
        progress.SmartcardSessions[key] = fresh;
        return fresh;
    }

    public static SmartcardSessionState ReorderRemainingQueue(
        ProgressState progress,
        StageDocument stage,
        string direction,
        bool shuffle,
        Random? rng = null)
    {
        var session = StartOrResume(progress, stage, direction, shuffle: false, forceRestart: false, resetTurnHint: true);
        if (shuffle)
        {
            ShuffleInPlace(session.QueueWordIds, rng ?? Random.Shared);
        }
        else
        {
            var orderMap = stage.Words.Select((w, idx) => (w.Id, idx))
                .ToDictionary(x => x.Id, x => x.idx, StringComparer.OrdinalIgnoreCase);
            session.QueueWordIds = session.QueueWordIds
                .OrderBy(id => orderMap.TryGetValue(id, out var idx) ? idx : int.MaxValue)
                .ToList();
        }
        session.CurrentTurnHintStep = 0;
        return session;
    }

    public static HintResult RequestHint(ProgressState progress, StageDocument stage, string direction, string wordId)
    {
        var dir = NormalizeDirection(direction);
        var session = StartOrResume(progress, stage, dir, shuffle: false, resetTurnHint: false);
        var word = stage.Words.FirstOrDefault(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Word not found in stage {stage.StageNumber}: {wordId}");

        EnsureWordInQueue(session, word.Id);
        var cardDir = ResolveCardDirection(session, word.Id);
        return ApplyHint(progress, session, word, stage.StageNumber, cardDir);
    }

    public static SubmitAnswerResult SubmitViToEn(
        ProgressState progress,
        StageDocument stage,
        string wordId,
        string userInput,
        string sessionDirection = ViToEn)
    {
        var dir = NormalizeDirection(sessionDirection);
        var session = StartOrResume(progress, stage, dir, shuffle: false, resetTurnHint: false);
        var word = stage.Words.FirstOrDefault(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Word not found in stage {stage.StageNumber}: {wordId}");

        EnsureWordInQueue(session, word.Id);

        var isCorrect = NormalizeEnglishAnswer(userInput) == NormalizeEnglishAnswer(word.Term);
        var wasHinted = session.CurrentTurnHintStep > 0;
        var cleanPass = isCorrect && !wasHinted;
        var wasDirtyBefore = session.DirtyWordIds.Contains(word.Id, StringComparer.OrdinalIgnoreCase);

        bool graduated = false;
        AdvanceQueue(session, word.Id, cleanPass);

        if (cleanPass)
        {
            if (!wasDirtyBefore && progress.WeakWords.Remove(word.Id))
            {
                graduated = true;
            }
        }
        else
        {
            if (!wasDirtyBefore)
            {
                session.DirtyWordIds.Add(word.Id);
            }
            if (!wasHinted)
            {
                RecordWeakWord(progress, stage.StageNumber, word);
            }
        }

        session.CurrentTurnHintStep = 0;
        var canComplete = CanCompleteStage(progress, stage);
        return new SubmitAnswerResult(isCorrect, wasHinted, cleanPass, canComplete, graduated, isCorrect ? 1.0 : 0.0, word.Term, session);
    }

    public static SubmitAnswerResult ConfirmEnToVi(
        ProgressState progress,
        StageDocument stage,
        string wordId,
        bool remembered,
        string? typedVietnamese = null,
        string sessionDirection = EnToVi)
    {
        var dir = NormalizeDirection(sessionDirection);
        var session = StartOrResume(progress, stage, dir, shuffle: false, resetTurnHint: false);
        var word = stage.Words.FirstOrDefault(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Word not found in stage {stage.StageNumber}: {wordId}");

        EnsureWordInQueue(session, word.Id);

        var wasHinted = session.CurrentTurnHintStep > 0;
        var cleanPass = remembered && !wasHinted;
        var wasDirtyBefore = session.DirtyWordIds.Contains(word.Id, StringComparer.OrdinalIgnoreCase);
        var fuzzyScore = ComputeVietnameseKeywordScore(typedVietnamese, word.MeaningVi);

        bool graduated = false;
        AdvanceQueue(session, word.Id, cleanPass);

        if (cleanPass)
        {
            if (!wasDirtyBefore && progress.WeakWords.Remove(word.Id))
            {
                graduated = true;
            }
        }
        else
        {
            if (!wasDirtyBefore)
            {
                session.DirtyWordIds.Add(word.Id);
            }
            if (!wasHinted)
            {
                RecordWeakWord(progress, stage.StageNumber, word);
            }
        }

        session.CurrentTurnHintStep = 0;
        var canComplete = CanCompleteStage(progress, stage);
        return new SubmitAnswerResult(remembered, wasHinted, cleanPass, canComplete, graduated, fuzzyScore, word.MeaningVi, session);
    }

    public static bool CanCompleteStage(ProgressState progress, StageDocument stage)
    {
        if (stage.Words.Count == 0) return false;
        var validIds = stage.Words.Select(w => w.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var dir in new[] { Mixed, ViToEn, EnToVi })
        {
            var key = SessionKey(stage.StageNumber, dir);
            if (progress.SmartcardSessions.TryGetValue(key, out var s))
            {
                var cleanCount = s.CleanMasteredWordIds.Count(validIds.Contains);
                if (cleanCount >= stage.Words.Count)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public static CompleteStageResult CompleteStage(ProgressState progress, IReadOnlyList<StageDocument> allStages, int stageNumber)
    {
        var ordered = allStages.OrderBy(s => s.StageNumber).ToList();
        var stage = ordered.FirstOrDefault(s => s.StageNumber == stageNumber);
        if (stage is null)
        {
            return new CompleteStageResult(false, $"Không tìm thấy giai đoạn {stageNumber}.", null, false, progress.UnlockedStageNumber);
        }

        if (!CanCompleteStage(progress, stage))
        {
            return new CompleteStageResult(false, "Cần vượt qua sạch toàn bộ từ trong giai đoạn (không dùng gợi ý) trước khi hoàn thành.", null, false, progress.UnlockedStageNumber);
        }

        var wasAlreadyCompleted = progress.CompletedStages.TryGetValue(stageNumber, out var prev);
        progress.CompletedStages[stageNumber] = new StageCompletion(
            DateTimeOffset.UtcNow,
            wasAlreadyCompleted ? prev!.ReviewCount + 1 : 1);

        var nextStage = ordered.FirstOrDefault(s => s.StageNumber > stageNumber);
        int? nextNum = nextStage?.StageNumber;
        if (nextNum.HasValue && nextNum.Value > progress.UnlockedStageNumber)
        {
            progress.UnlockedStageNumber = nextNum.Value;
        }

        return new CompleteStageResult(true, null, nextNum, wasAlreadyCompleted, progress.UnlockedStageNumber);
    }

    public static SmartcardSessionState StartWeakWordsSession(
        ProgressState progress,
        IReadOnlyList<StageDocument> allStages,
        string direction,
        bool shuffle,
        Random? rng = null)
    {
        var dir = NormalizeDirection(direction);
        var key = WeakSessionKey(dir);
        var allWordsMap = BuildWordLookup(allStages);

        var validWeakIds = progress.WeakWords
            .Where(kv => allWordsMap.ContainsKey(kv.Key))
            .OrderByDescending(kv => kv.Value.MissCount)
            .ThenByDescending(kv => kv.Value.LastMissedAt)
            .Select(kv => kv.Key)
            .ToList();

        var random = rng ?? Random.Shared;
        if (shuffle || dir == Mixed)
        {
            ShuffleInPlace(validWeakIds, random);
        }

        var cardDirs = dir == Mixed
            ? AssignBalancedCardDirections(validWeakIds, random)
            : validWeakIds.ToDictionary(id => id, _ => dir, StringComparer.OrdinalIgnoreCase);

        var session = new SmartcardSessionState
        {
            StageNumber = 0,
            Direction = dir,
            QueueWordIds = validWeakIds,
            CleanMasteredWordIds = [],
            DirtyWordIds = [],
            CardDirections = cardDirs,
            CurrentTurnHintStep = 0
        };
        progress.SmartcardSessions[key] = session;
        return session;
    }

    public static HintResult RequestWeakWordHint(ProgressState progress, IReadOnlyList<StageDocument> allStages, string direction, string wordId)
    {
        var dir = NormalizeDirection(direction);
        var key = WeakSessionKey(dir);
        if (!progress.SmartcardSessions.TryGetValue(key, out var session))
        {
            session = StartWeakWordsSession(progress, allStages, dir, shuffle: false);
        }

        var lookup = BuildWordLookup(allStages);
        if (!lookup.TryGetValue(wordId, out var found))
        {
            throw new KeyNotFoundException($"Weak word not found: {wordId}");
        }

        var cardDir = ResolveCardDirection(session, found.Word.Id);
        return ApplyHint(progress, session, found.Word, found.StageNumber, cardDir);
    }

    public static SubmitAnswerResult SubmitWeakWordViToEn(
        ProgressState progress,
        IReadOnlyList<StageDocument> allStages,
        string wordId,
        string userInput,
        string sessionDirection = ViToEn)
    {
        var dir = NormalizeDirection(sessionDirection);
        var key = WeakSessionKey(dir);
        if (!progress.SmartcardSessions.TryGetValue(key, out var session))
        {
            session = StartWeakWordsSession(progress, allStages, dir, shuffle: false);
        }

        var lookup = BuildWordLookup(allStages);
        if (!lookup.TryGetValue(wordId, out var found))
        {
            throw new KeyNotFoundException($"Weak word not found: {wordId}");
        }

        var isCorrect = NormalizeEnglishAnswer(userInput) == NormalizeEnglishAnswer(found.Word.Term);
        return FinalizeWeakWordTurn(progress, session, found.StageNumber, found.Word, isCorrect, isCorrect ? 1.0 : 0.0, found.Word.Term);
    }

    public static SubmitAnswerResult ConfirmWeakWordEnToVi(
        ProgressState progress,
        IReadOnlyList<StageDocument> allStages,
        string wordId,
        bool remembered,
        string? typedVietnamese = null,
        string sessionDirection = EnToVi)
    {
        var dir = NormalizeDirection(sessionDirection);
        var key = WeakSessionKey(dir);
        if (!progress.SmartcardSessions.TryGetValue(key, out var session))
        {
            session = StartWeakWordsSession(progress, allStages, dir, shuffle: false);
        }

        var lookup = BuildWordLookup(allStages);
        if (!lookup.TryGetValue(wordId, out var found))
        {
            throw new KeyNotFoundException($"Weak word not found: {wordId}");
        }

        var score = ComputeVietnameseKeywordScore(typedVietnamese, found.Word.MeaningVi);
        return FinalizeWeakWordTurn(progress, session, found.StageNumber, found.Word, remembered, score, found.Word.MeaningVi);
    }

    private static string ResolveCardDirection(SmartcardSessionState session, string wordId)
    {
        if (session.Direction == Mixed && session.CardDirections.TryGetValue(wordId, out var mapped))
        {
            return mapped == EnToVi ? EnToVi : ViToEn;
        }
        return session.Direction == EnToVi ? EnToVi : ViToEn;
    }

    private static HintResult ApplyHint(ProgressState progress, SmartcardSessionState session, VocabEntry word, int stageNumber, string dir)
    {
        session.CurrentTurnHintStep = Math.Min(2, session.CurrentTurnHintStep + 1);
        if (!session.DirtyWordIds.Contains(word.Id, StringComparer.OrdinalIgnoreCase))
        {
            session.DirtyWordIds.Add(word.Id);
        }
        if (session.CurrentTurnHintStep == 1)
        {
            RecordWeakWord(progress, stageNumber, word);
        }

        if (dir == ViToEn)
        {
            var hintText = $"{BuildMaskedHint(word.Term)}   {word.Ipa}".Trim();
            return new HintResult(
                session.CurrentTurnHintStep,
                hintText,
                session.CurrentTurnHintStep >= 2 ? word.Term : null,
                word.ExampleEn,
                session);
        }
        else
        {
            var hintText = string.IsNullOrWhiteSpace(word.ExampleEn)
                ? $"Nghe phát âm {word.Ipa}"
                : $"Ngữ cảnh: {word.ExampleEn}";
            return new HintResult(
                session.CurrentTurnHintStep,
                hintText,
                session.CurrentTurnHintStep >= 2 ? word.MeaningVi : null,
                word.ExampleEn,
                session);
        }
    }

    private static SubmitAnswerResult FinalizeWeakWordTurn(
        ProgressState progress,
        SmartcardSessionState session,
        int stageNumber,
        VocabEntry word,
        bool isCorrect,
        double fuzzyScore,
        string expectedAnswer)
    {
        var wasHinted = session.CurrentTurnHintStep > 0;
        var cleanPass = isCorrect && !wasHinted;
        var wasDirtyBefore = session.DirtyWordIds.Contains(word.Id, StringComparer.OrdinalIgnoreCase);

        AdvanceQueue(session, word.Id, cleanPass);

        bool graduated = false;
        if (cleanPass)
        {
            // Graduate ONLY on clean first-attempt recall in this session
            if (!wasDirtyBefore && progress.WeakWords.Remove(word.Id))
            {
                graduated = true;
            }
        }
        else
        {
            if (!wasDirtyBefore)
            {
                session.DirtyWordIds.Add(word.Id);
            }
            if (!wasHinted)
            {
                RecordWeakWord(progress, stageNumber, word);
            }
        }

        session.CurrentTurnHintStep = 0;
        return new SubmitAnswerResult(isCorrect, wasHinted, cleanPass, false, graduated, fuzzyScore, expectedAnswer, session);
    }

    private static void EnsureWordInQueue(SmartcardSessionState session, string wordId)
    {
        if (!session.QueueWordIds.Contains(wordId, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Word '{wordId}' is not pending in the current Smartcard queue.");
        }
    }

    private static void AdvanceQueue(SmartcardSessionState session, string wordId, bool cleanPass)
    {
        session.QueueWordIds.RemoveAll(id => id.Equals(wordId, StringComparison.OrdinalIgnoreCase));

        if (cleanPass)
        {
            if (!session.CleanMasteredWordIds.Contains(wordId, StringComparer.OrdinalIgnoreCase))
            {
                session.CleanMasteredWordIds.Add(wordId);
            }
        }
        else
        {
            // Re-queue toward back; in mixed mode re-roll direction for retry variety
            if (session.Direction == Mixed)
            {
                session.CardDirections[wordId] = Random.Shared.Next(2) == 0 ? ViToEn : EnToVi;
            }
            session.QueueWordIds.Add(wordId);
        }
    }

    private static void RecordWeakWord(ProgressState progress, int stageNumber, VocabEntry word)
    {
        if (progress.WeakWords.TryGetValue(word.Id, out var existing))
        {
            progress.WeakWords[word.Id] = existing with
            {
                StageNumber = stageNumber,
                Term = word.Term,
                MissCount = existing.MissCount + 1,
                LastMissedAt = DateTimeOffset.UtcNow
            };
        }
        else
        {
            progress.WeakWords[word.Id] = new WeakWordEntry(stageNumber, word.Term, 1, DateTimeOffset.UtcNow);
        }
    }

    private static Dictionary<string, (int StageNumber, VocabEntry Word)> BuildWordLookup(IReadOnlyList<StageDocument> allStages)
    {
        var map = new Dictionary<string, (int, VocabEntry)>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in allStages)
        {
            foreach (var w in s.Words)
            {
                map[w.Id] = (s.StageNumber, w);
            }
        }
        return map;
    }

    private static HashSet<string> TokenizeVietnamese(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var normalized = RemoveDiacritics(text.ToLowerInvariant());
        var words = NonWordRegex().Split(normalized)
            .Where(t => t.Length >= 2)
            .ToHashSet(StringComparer.Ordinal);
        return words;
    }

    private static string RemoveDiacritics(string text)
    {
        var formD = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch == 'đ' ? 'd' : ch);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static void ShuffleInPlace<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonWordRegex();
}
