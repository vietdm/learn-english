using System.Text.Json;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.Core.Services;

public sealed class AppController : IDisposable
{
    private readonly ProjectPathGuard _guard;
    private readonly StageRepository _stages;
    private readonly ProgressStore _progressStore;
    private readonly AudioBatchGenerator _audioGenerator;
    private readonly Action<string, object>? _emitEvent;
    private readonly SemaphoreSlim _stateLock = new(1, 1);
    private readonly SemaphoreSlim _audioJobLock = new(1, 1);
    private readonly CancellationTokenSource _lifetimeCts = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public AppController(
        ProjectPathGuard guard,
        IEdgeTtsSynthesizer ttsSynthesizer,
        Action<string, object>? emitEvent = null)
    {
        _guard = guard;
        _stages = new StageRepository(guard);
        _progressStore = new ProgressStore(guard);
        _audioGenerator = new AudioBatchGenerator(guard, ttsSynthesizer);
        _emitEvent = emitEvent;
    }

    public void Dispose()
    {
        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
        _audioJobLock.Dispose();
        _stateLock.Dispose();
    }

    public async Task<string> HandleMessageAsync(string requestJson, CancellationToken ct = default)
    {
        string requestId = string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(requestJson);
            var root = doc.RootElement;
            if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
            {
                requestId = idEl.GetString() ?? string.Empty;
            }

            if (!root.TryGetProperty("action", out var actionEl) || actionEl.ValueKind != JsonValueKind.String)
            {
                return ErrorResponse(requestId, "Missing action.");
            }

            var action = actionEl.GetString()!;
            JsonElement payload = root.TryGetProperty("payload", out var p) ? p : default;

            await _stateLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                object? data = action switch
                {
                    "app:bootstrap" => HandleBootstrap(),
                    "stage:get" => HandleStageGet(payload),
                    "smartcard:start" => HandleSmartcardStart(payload),
                    "smartcard:reorder" => HandleSmartcardReorder(payload),
                    "smartcard:previewEnToVi" => HandleSmartcardPreviewEnToVi(payload),
                    "smartcard:hint" => HandleSmartcardHint(payload),
                    "smartcard:submitViToEn" => HandleSmartcardSubmitViToEn(payload),
                    "smartcard:confirmEnToVi" => HandleSmartcardConfirmEnToVi(payload),
                    "smartcard:completeStage" => HandleSmartcardCompleteStage(payload),
                    "weakWords:list" => HandleWeakWordsList(),
                    "weakWords:dismiss" => HandleWeakWordsDismiss(payload),
                    "weakWords:startSession" => HandleWeakWordsStart(payload),
                    "weakWords:hint" => HandleWeakWordsHint(payload),
                    "weakWords:submitViToEn" => HandleWeakWordsSubmitViToEn(payload),
                    "weakWords:confirmEnToVi" => HandleWeakWordsConfirmEnToVi(payload),
                    "manager:createStage" => HandleManagerCreateStage(payload),
                    "manager:updateStage" => HandleManagerUpdateStage(payload),
                    "manager:deleteStage" => HandleManagerDeleteStage(payload),
                    "manager:upsertWord" => HandleManagerUpsertWord(payload),
                    "manager:deleteWord" => HandleManagerDeleteWord(payload),
                    "manager:previewBulkMarkdown" => HandleManagerPreviewBulk(payload),
                    "manager:bulkImportWords" => HandleManagerBulkImport(payload),
                    "manager:generateStageAudio" => HandleManagerGenerateStageAudio(payload),
                    "manager:generateAllAudio" => HandleManagerGenerateAllAudio(payload),
                    "settings:update" => HandleSettingsUpdate(payload),
                    _ => throw new InvalidOperationException($"Unknown action: {action}")
                };

                return OkResponse(requestId, data);
            }
            finally
            {
                _stateLock.Release();
            }
        }
        catch (Exception ex)
        {
            return ErrorResponse(requestId, ex.Message);
        }
    }

    private object HandleBootstrap()
    {
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var voice = AudioHash.ValidateVoiceId(progress.Settings.Voice);

        var stageSummaries = allStages.Select(s =>
        {
            var isCompleted = progress.CompletedStages.TryGetValue(s.StageNumber, out var comp);
            var isUnlocked = s.StageNumber <= progress.UnlockedStageNumber || isCompleted;
            var (audioReady, audioTotal) = AudioHash.CountStageAudioReadiness(_guard, voice, s);
            var canComplete = SmartcardEngine.CanCompleteStage(progress, s);

            return new
            {
                stageNumber = s.StageNumber,
                title = s.Title,
                category = s.Category,
                wordCount = s.Words.Count,
                isUnlocked,
                isCompleted,
                reviewCount = comp?.ReviewCount ?? 0,
                canComplete,
                audioReady,
                audioTotal
            };
        }).ToList();

        var validWordIds = allStages.SelectMany(s => s.Words).Select(w => w.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var weakCount = progress.WeakWords.Keys.Count(validWordIds.Contains);

        return new
        {
            unlockedStageNumber = progress.UnlockedStageNumber,
            completedCount = progress.CompletedStages.Keys.Count(k => allStages.Any(s => s.StageNumber == k)),
            totalStages = allStages.Count,
            totalWords = allStages.Sum(s => s.Words.Count),
            weakWordCount = weakCount,
            settings = progress.Settings,
            availableVoices = AudioHash.AvailableVoices.Select(v => new { id = v.Id, label = v.Label }).ToList(),
            stages = stageSummaries
        };
    }

    private object HandleStageGet(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var forManagement = GetBool(payload, "forManagement", false);

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var isCompleted = progress.CompletedStages.ContainsKey(stageNumber);
        var isUnlocked = stageNumber <= progress.UnlockedStageNumber || isCompleted;
        if (!forManagement && !isUnlocked)
        {
            throw new InvalidOperationException($"Giai đoạn {stageNumber:D2} chưa được mở khóa. Hãy hoàn thành giai đoạn hiện tại trước.");
        }

        return BuildStageDetailDto(stage, progress);
    }

    private object HandleSmartcardStart(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var direction = GetString(payload, "direction") ?? SmartcardEngine.Mixed;
        var shuffle = GetBool(payload, "shuffle", true);
        var forceRestart = GetBool(payload, "forceRestart", false);

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var isUnlocked = stageNumber <= progress.UnlockedStageNumber || progress.CompletedStages.ContainsKey(stageNumber);
        if (!isUnlocked)
        {
            throw new InvalidOperationException($"Giai đoạn {stageNumber:D2} chưa được mở khóa.");
        }

        var session = SmartcardEngine.StartOrResume(progress, stage, direction, shuffle, forceRestart);
        _progressStore.Save(progress);

        return new
        {
            session,
            canCompleteStage = SmartcardEngine.CanCompleteStage(progress, stage),
            isCompleted = progress.CompletedStages.ContainsKey(stageNumber),
            totalWords = stage.Words.Count,
            stage = BuildStageDetailDto(stage, progress)
        };
    }

    private object HandleSmartcardReorder(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var direction = GetString(payload, "direction") ?? SmartcardEngine.ViToEn;
        var shuffle = GetBool(payload, "shuffle", true);

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var session = SmartcardEngine.ReorderRemainingQueue(progress, stage, direction, shuffle);
        _progressStore.Save(progress);
        return new { session };
    }

    private object HandleSmartcardPreviewEnToVi(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var wordId = GetRequiredString(payload, "wordId");
        var typedVietnamese = GetString(payload, "typedVietnamese") ?? string.Empty;

        var allStages = _stages.LoadAll();
        VocabEntry? word;
        if (stageNumber > 0)
        {
            var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
                ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");
            word = stage.Words.FirstOrDefault(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            word = allStages.SelectMany(s => s.Words)
                .FirstOrDefault(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase));
        }

        if (word is null)
        {
            throw new KeyNotFoundException($"Không tìm thấy từ {wordId}.");
        }

        var score = SmartcardEngine.ComputeVietnameseKeywordScore(typedVietnamese, word.MeaningVi);
        return new { fuzzyScore = score, referenceMeaning = word.MeaningVi };
    }

    private object HandleSmartcardHint(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var direction = GetString(payload, "direction") ?? SmartcardEngine.Mixed;
        var wordId = GetRequiredString(payload, "wordId");

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var hint = SmartcardEngine.RequestHint(progress, stage, direction, wordId);
        _progressStore.Save(progress);
        return hint;
    }

    private object HandleSmartcardSubmitViToEn(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var wordId = GetRequiredString(payload, "wordId");
        var answer = GetString(payload, "answer") ?? string.Empty;
        var sessionDirection = GetString(payload, "sessionDirection") ?? SmartcardEngine.ViToEn;

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var result = SmartcardEngine.SubmitViToEn(progress, stage, wordId, answer, sessionDirection);
        _progressStore.Save(progress);
        return result;
    }

    private object HandleSmartcardConfirmEnToVi(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var wordId = GetRequiredString(payload, "wordId");
        var remembered = GetBool(payload, "remembered", false);
        var typedVietnamese = GetString(payload, "typedVietnamese");
        var sessionDirection = GetString(payload, "sessionDirection") ?? SmartcardEngine.EnToVi;

        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var stage = allStages.FirstOrDefault(s => s.StageNumber == stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var result = SmartcardEngine.ConfirmEnToVi(progress, stage, wordId, remembered, typedVietnamese, sessionDirection);
        _progressStore.Save(progress);
        return result;
    }

    private object HandleSmartcardCompleteStage(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);

        var result = SmartcardEngine.CompleteStage(progress, allStages, stageNumber);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(result.Error ?? "Không thể hoàn thành giai đoạn.");
        }

        _progressStore.Save(progress);
        return result;
    }

    private object HandleWeakWordsList()
    {
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var voice = AudioHash.ValidateVoiceId(progress.Settings.Voice);

        var lookup = allStages
            .SelectMany(s => s.Words.Select(w => (Stage: s, Word: w)))
            .ToDictionary(x => x.Word.Id, x => x, StringComparer.OrdinalIgnoreCase);

        var items = progress.WeakWords
            .Where(kv => lookup.ContainsKey(kv.Key))
            .OrderByDescending(kv => kv.Value.MissCount)
            .ThenByDescending(kv => kv.Value.LastMissedAt)
            .Select(kv =>
            {
                var (stage, w) = lookup[kv.Key];
                return new
                {
                    id = w.Id,
                    stageNumber = stage.StageNumber,
                    stageTitle = stage.Title,
                    term = w.Term,
                    ipa = w.Ipa,
                    meaningVi = w.MeaningVi,
                    exampleEn = w.ExampleEn,
                    exampleVi = w.ExampleVi,
                    missCount = kv.Value.MissCount,
                    lastMissedAt = kv.Value.LastMissedAt,
                    termAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.Term),
                    exampleAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.ExampleEn)
                };
            }).ToList();

        return new { items };
    }

    private object HandleWeakWordsDismiss(JsonElement payload)
    {
        var wordId = GetRequiredString(payload, "wordId");
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var removed = progress.WeakWords.Remove(wordId);
        _progressStore.Save(progress);
        return new { removed, remaining = progress.WeakWords.Count };
    }

    private object HandleWeakWordsStart(JsonElement payload)
    {
        var direction = GetString(payload, "direction") ?? SmartcardEngine.Mixed;
        var shuffle = GetBool(payload, "shuffle", true);
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var voice = AudioHash.ValidateVoiceId(progress.Settings.Voice);

        var session = SmartcardEngine.StartWeakWordsSession(progress, allStages, direction, shuffle);
        _progressStore.Save(progress);

        var lookup = allStages
            .SelectMany(s => s.Words.Select(w => (Stage: s, Word: w)))
            .ToDictionary(x => x.Word.Id, x => x, StringComparer.OrdinalIgnoreCase);

        var words = session.QueueWordIds
            .Where(lookup.ContainsKey)
            .Select(id =>
            {
                var (stage, w) = lookup[id];
                return new
                {
                    id = w.Id,
                    index = w.Index,
                    stageNumber = stage.StageNumber,
                    term = w.Term,
                    ipa = w.Ipa,
                    meaningVi = w.MeaningVi,
                    exampleEn = w.ExampleEn,
                    exampleVi = w.ExampleVi,
                    termAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.Term),
                    exampleAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.ExampleEn)
                };
            }).ToList();

        return new { session, words };
    }

    private object HandleWeakWordsHint(JsonElement payload)
    {
        var direction = GetString(payload, "direction") ?? SmartcardEngine.Mixed;
        var wordId = GetRequiredString(payload, "wordId");
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var hint = SmartcardEngine.RequestWeakWordHint(progress, allStages, direction, wordId);
        _progressStore.Save(progress);
        return hint;
    }

    private object HandleWeakWordsSubmitViToEn(JsonElement payload)
    {
        var wordId = GetRequiredString(payload, "wordId");
        var answer = GetString(payload, "answer") ?? string.Empty;
        var sessionDirection = GetString(payload, "sessionDirection") ?? SmartcardEngine.ViToEn;
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var res = SmartcardEngine.SubmitWeakWordViToEn(progress, allStages, wordId, answer, sessionDirection);
        _progressStore.Save(progress);
        return res;
    }

    private object HandleWeakWordsConfirmEnToVi(JsonElement payload)
    {
        var wordId = GetRequiredString(payload, "wordId");
        var remembered = GetBool(payload, "remembered", false);
        var typedVietnamese = GetString(payload, "typedVietnamese");
        var sessionDirection = GetString(payload, "sessionDirection") ?? SmartcardEngine.EnToVi;
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var res = SmartcardEngine.ConfirmWeakWordEnToVi(progress, allStages, wordId, remembered, typedVietnamese, sessionDirection);
        _progressStore.Save(progress);
        return res;
    }

    private object HandleManagerCreateStage(JsonElement payload)
    {
        var title = GetRequiredString(payload, "title");
        var nextNum = _stages.GetNextStageNumber();
        var category = GetString(payload, "category") ?? StageMarkdownCodec.DefaultCategoryFor(nextNum);
        var sampleEn = GetString(payload, "sampleEn") ?? string.Empty;
        var sampleVi = GetString(payload, "sampleVi") ?? string.Empty;
        var practiceInst = GetString(payload, "practiceInstructionVi") ?? string.Empty;
        var practicePrompt = GetString(payload, "practicePromptEn") ?? string.Empty;

        var doc = new StageDocument(
            nextNum,
            title,
            category,
            [],
            string.IsNullOrWhiteSpace(sampleEn) && string.IsNullOrWhiteSpace(sampleVi) ? null : new SampleSentence(sampleEn, sampleVi),
            string.IsNullOrWhiteSpace(practiceInst) && string.IsNullOrWhiteSpace(practicePrompt) ? null : new PracticePrompt(practiceInst, practicePrompt));

        var saved = _stages.Save(doc);
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        _progressStore.Save(progress);

        var texts = AudioHash.CollectStageAudioTexts(saved);
        int missing = StartBackgroundAudioJob(texts, progress.Settings.Voice, saved.StageNumber);

        return new { stage = BuildStageDetailDto(saved, progress), audioJobStarted = missing > 0, missingAudioCount = missing };
    }

    private object HandleManagerUpdateStage(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var existing = _stages.Load(stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var title = GetRequiredString(payload, "title");
        var category = GetString(payload, "category") ?? existing.Category;
        var sampleEn = GetString(payload, "sampleEn") ?? string.Empty;
        var sampleVi = GetString(payload, "sampleVi") ?? string.Empty;
        var practiceInst = GetString(payload, "practiceInstructionVi") ?? string.Empty;
        var practicePrompt = GetString(payload, "practicePromptEn") ?? string.Empty;

        var updated = existing with
        {
            Title = title,
            Category = category,
            Sample = string.IsNullOrWhiteSpace(sampleEn) && string.IsNullOrWhiteSpace(sampleVi) ? null : new SampleSentence(sampleEn, sampleVi),
            Practice = string.IsNullOrWhiteSpace(practiceInst) && string.IsNullOrWhiteSpace(practicePrompt) ? null : new PracticePrompt(practiceInst, practicePrompt)
        };

        var saved = _stages.Save(updated);
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        _progressStore.Save(progress);

        var texts = AudioHash.CollectStageAudioTexts(saved);
        int missing = StartBackgroundAudioJob(texts, progress.Settings.Voice, saved.StageNumber);

        return new { stage = BuildStageDetailDto(saved, progress), audioJobStarted = missing > 0, missingAudioCount = missing };
    }

    private object HandleManagerDeleteStage(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var deleted = _stages.Delete(stageNumber);
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        progress.CompletedStages.Remove(stageNumber);
        ProgressStore.ReconcileWithStages(progress, allStages);
        _progressStore.Save(progress);

        return new { deleted, unlockedStageNumber = progress.UnlockedStageNumber };
    }

    private object HandleManagerUpsertWord(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var existing = _stages.Load(stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var wordId = GetString(payload, "wordId");
        var term = GetRequiredString(payload, "term");
        var ipa = GetString(payload, "ipa") ?? string.Empty;
        var meaningVi = GetRequiredString(payload, "meaningVi");
        var exampleEn = GetString(payload, "exampleEn") ?? string.Empty;
        var exampleVi = GetString(payload, "exampleVi") ?? string.Empty;

        var words = new List<VocabEntry>(existing.Words);
        if (!string.IsNullOrWhiteSpace(wordId))
        {
            var idx = words.FindIndex(w => w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                words[idx] = new VocabEntry(wordId, idx + 1, term, ipa, meaningVi, exampleEn, exampleVi);
            }
            else
            {
                words.Add(new VocabEntry(string.Empty, words.Count + 1, term, ipa, meaningVi, exampleEn, exampleVi));
            }
        }
        else
        {
            words.Add(new VocabEntry(string.Empty, words.Count + 1, term, ipa, meaningVi, exampleEn, exampleVi));
        }

        var saved = _stages.Save(existing with { Words = words });
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        _progressStore.Save(progress);

        var savedWord = saved.Words.LastOrDefault(w => w.Term.Equals(term, StringComparison.OrdinalIgnoreCase));
        var texts = savedWord is not null
            ? new[] { savedWord.Term, savedWord.ExampleEn }.Where(t => !string.IsNullOrWhiteSpace(t)).ToList()
            : new[] { term, exampleEn }.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        int missing = StartBackgroundAudioJob(texts, progress.Settings.Voice, saved.StageNumber);

        return new { stage = BuildStageDetailDto(saved, progress), audioJobStarted = missing > 0, missingAudioCount = missing };
    }

    private object HandleManagerDeleteWord(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var wordId = GetRequiredString(payload, "wordId");
        var existing = _stages.Load(stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var words = existing.Words.Where(w => !w.Id.Equals(wordId, StringComparison.OrdinalIgnoreCase)).ToList();
        var saved = _stages.Save(existing with { Words = words });
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        progress.WeakWords.Remove(wordId);
        _progressStore.Save(progress);

        return new { stage = BuildStageDetailDto(saved, progress) };
    }

    private object HandleManagerPreviewBulk(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var rawMarkdown = GetString(payload, "markdown") ?? string.Empty;
        var parsed = StageMarkdownCodec.ParseBulkMarkdownTable(stageNumber, rawMarkdown);
        return new { words = parsed };
    }

    private object HandleManagerBulkImport(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var rawMarkdown = GetRequiredString(payload, "markdown");
        var replaceExisting = GetBool(payload, "replaceExisting", false);

        var existing = _stages.Load(stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");

        var parsed = StageMarkdownCodec.ParseBulkMarkdownTable(stageNumber, rawMarkdown);
        if (parsed.Count == 0)
        {
            throw new InvalidOperationException("Không tìm thấy dòng từ vựng hợp lệ nào trong bảng Markdown.");
        }

        var words = replaceExisting ? parsed : existing.Words.Concat(parsed).ToList();
        var saved = _stages.Save(existing with { Words = words });
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        _progressStore.Save(progress);

        var texts = AudioHash.CollectStageAudioTexts(saved);
        int missing = StartBackgroundAudioJob(texts, progress.Settings.Voice, saved.StageNumber);

        return new { importedCount = parsed.Count, stage = BuildStageDetailDto(saved, progress), audioJobStarted = missing > 0, missingAudioCount = missing };
    }

    private object HandleManagerGenerateStageAudio(JsonElement payload)
    {
        var stageNumber = GetInt(payload, "stageNumber");
        var stage = _stages.Load(stageNumber)
            ?? throw new KeyNotFoundException($"Không tìm thấy giai đoạn {stageNumber}.");
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var voice = AudioHash.ValidateVoiceId(GetString(payload, "voice") ?? progress.Settings.Voice);

        var texts = AudioHash.CollectStageAudioTexts(stage);
        int missing = StartBackgroundAudioJob(texts, voice, stageNumber);
        return new { audioJobStarted = missing > 0, missingAudioCount = missing, totalAudioCount = texts.Count };
    }

    private object HandleManagerGenerateAllAudio(JsonElement payload)
    {
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var voice = AudioHash.ValidateVoiceId(GetString(payload, "voice") ?? progress.Settings.Voice);

        var texts = allStages.SelectMany(AudioHash.CollectStageAudioTexts).Distinct(StringComparer.Ordinal).ToList();
        int missing = StartBackgroundAudioJob(texts, voice, stageNumber: null);
        return new { audioJobStarted = missing > 0, missingAudioCount = missing, totalAudioCount = texts.Count };
    }

    private object HandleSettingsUpdate(JsonElement payload)
    {
        var allStages = _stages.LoadAll();
        var progress = _progressStore.Load(allStages);
        var s = progress.Settings;

        var theme = GetString(payload, "theme") ?? s.Theme;
        if (theme is not ("light" or "dark")) theme = "light";

        var rate = GetDouble(payload, "playbackRate", s.PlaybackRate);
        rate = rate <= 0.62 ? 0.5 : (rate <= 0.87 ? 0.75 : 1.0);

        var voice = GetString(payload, "voice") ?? s.Voice;
        voice = AudioHash.ValidateVoiceId(voice);

        var pauseMs = Math.Clamp(GetInt(payload, "autoplayPauseMs", s.AutoplayPauseMs), 500, 5000);
        var dir = SmartcardEngine.NormalizeDirection(GetString(payload, "smartcardDirection") ?? s.SmartcardDirection);
        var shuffle = GetBool(payload, "shuffleSmartcard", s.ShuffleSmartcard);
        var autoPlay = GetBool(payload, "autoPlayOnAnswer", s.AutoPlayOnAnswer);
        var startWithWindows = GetBool(payload, "startWithWindows", s.StartWithWindows);
        var runInBackground = GetBool(payload, "runInBackground", s.RunInBackground);
        var notificationsEnabled = GetBool(payload, "notificationsEnabled", s.NotificationsEnabled);
        var notificationIntervalMinutes = Math.Clamp(
            GetInt(payload, "notificationIntervalMinutes", s.NotificationIntervalMinutes),
            1,
            1440);

        progress.Settings = new UserSettings(
            theme,
            rate,
            voice,
            pauseMs,
            dir,
            shuffle,
            autoPlay,
            startWithWindows,
            runInBackground,
            notificationsEnabled,
            notificationIntervalMinutes);
        _progressStore.Save(progress);
        return new { settings = progress.Settings };
    }

    private object BuildStageDetailDto(StageDocument stage, ProgressState progress)
    {
        var voice = AudioHash.ValidateVoiceId(progress.Settings.Voice);
        var isCompleted = progress.CompletedStages.TryGetValue(stage.StageNumber, out var comp);
        var (audioReady, audioTotal) = AudioHash.CountStageAudioReadiness(_guard, voice, stage);

        return new
        {
            stageNumber = stage.StageNumber,
            title = stage.Title,
            category = stage.Category,
            isCompleted,
            reviewCount = comp?.ReviewCount ?? 0,
            canCompleteStage = SmartcardEngine.CanCompleteStage(progress, stage),
            audioReady,
            audioTotal,
            words = stage.Words.Select(w => new
            {
                id = w.Id,
                index = w.Index,
                term = w.Term,
                ipa = w.Ipa,
                meaningVi = w.MeaningVi,
                exampleEn = w.ExampleEn,
                exampleVi = w.ExampleVi,
                isWeak = progress.WeakWords.ContainsKey(w.Id),
                termAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.Term),
                exampleAudioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, w.ExampleEn)
            }).ToList(),
            sample = stage.Sample is null ? null : new
            {
                en = stage.Sample.En,
                vi = stage.Sample.Vi,
                audioUrl = AudioHash.ResolveExistingRelativeUrl(_guard, voice, stage.Sample.En)
            },
            practice = stage.Practice is null ? null : new
            {
                instructionVi = stage.Practice.InstructionVi,
                promptEn = stage.Practice.PromptEn
            }
        };
    }

    private int StartBackgroundAudioJob(IReadOnlyList<string> texts, string voiceId, int? stageNumber)
    {
        var safeVoice = AudioHash.ValidateVoiceId(voiceId);
        var missingTexts = texts
            .Select(AudioHash.NormalizeText)
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.Ordinal)
            .Where(t => !AudioHash.HasValidAudioFile(AudioHash.GetAudioFilePath(_guard, safeVoice, t)))
            .ToList();

        if (missingTexts.Count == 0)
        {
            return 0;
        }

        CancellationToken lifetimeToken;
        try
        {
            lifetimeToken = _lifetimeCts.Token;
        }
        catch (ObjectDisposedException)
        {
            return 0;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await _audioJobLock.WaitAsync(lifetimeToken).ConfigureAwait(false);
                try
                {
                    await _audioGenerator.GenerateMissingAsync(
                        missingTexts,
                        safeVoice,
                        maxConcurrency: 4,
                        onProgress: ev => _emitEvent?.Invoke("audio:progress", ev),
                        ct: lifetimeToken,
                        stageNumber: stageNumber).ConfigureAwait(false);
                }
                finally
                {
                    _audioJobLock.Release();
                }
            }
            catch (OperationCanceledException)
            {
                // App shutting down
            }
            catch (ObjectDisposedException)
            {
                // App shutting down
            }
            catch (Exception ex)
            {
                _emitEvent?.Invoke("audio:progress", new AudioProgressEvent(
                    stageNumber, safeVoice, 0, missingTexts.Count, 0, 0, missingTexts.Count, true, ex.Message));
            }
        });

        return missingTexts.Count;
    }

    private static string OkResponse(string id, object? data) =>
        JsonSerializer.Serialize(new { id, ok = true, data }, JsonOptions);

    private static string ErrorResponse(string id, string error) =>
        JsonSerializer.Serialize(new { id, ok = false, error }, JsonOptions);

    private static string? GetString(JsonElement payload, string prop)
    {
        if (payload.ValueKind != JsonValueKind.Object) return null;
        if (!payload.TryGetProperty(prop, out var el)) return null;
        return el.ValueKind == JsonValueKind.String ? el.GetString() : null;
    }

    private static string GetRequiredString(JsonElement payload, string prop)
    {
        var val = GetString(payload, prop);
        if (string.IsNullOrWhiteSpace(val))
        {
            throw new ArgumentException($"Thiếu trường bắt buộc: {prop}");
        }
        return val.Trim();
    }

    private static int GetInt(JsonElement payload, string prop, int defaultValue = 0)
    {
        if (payload.ValueKind != JsonValueKind.Object) return defaultValue;
        if (!payload.TryGetProperty(prop, out var el)) return defaultValue;
        return el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var val) ? val : defaultValue;
    }

    private static double GetDouble(JsonElement payload, string prop, double defaultValue)
    {
        if (payload.ValueKind != JsonValueKind.Object) return defaultValue;
        if (!payload.TryGetProperty(prop, out var el)) return defaultValue;
        return el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var val) ? val : defaultValue;
    }

    private static bool GetBool(JsonElement payload, string prop, bool defaultValue)
    {
        if (payload.ValueKind != JsonValueKind.Object) return defaultValue;
        if (!payload.TryGetProperty(prop, out var el)) return defaultValue;
        return el.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => defaultValue
        };
    }
}
