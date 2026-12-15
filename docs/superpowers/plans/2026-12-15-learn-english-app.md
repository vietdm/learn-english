# LearnEnglish Portable Windows App Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a zero-install, offline-first portable Windows desktop vocabulary & American IPA pronunciation app (`LearnEnglish`) with 30 imported stages (600 words), Full Study + 2-direction Smartcard modes, Weak Words review, built-in Stage & Vocabulary Manager with automatic Neural MP3 generation on submit, and strict project-folder containment.

**Architecture:** A `.NET 10` solution split into `LearnEnglish.Core` (pure domain logic, Markdown codec, atomic storage, path-containment guard, native C# Edge Neural TTS WebSocket client, JSON-RPC controller), `LearnEnglish.Tests` (xUnit TDD suite), and `LearnEnglish.App` (lightweight WinForms host embedding Windows Evergreen WebView2 with `https://app.local/` virtual host mapping and a zero-build vanilla HTML/CSS/ES-module UI following `ui-ux-pro-max`). Published non-single-file into `app/` with a root `LearnEnglish.cmd` launcher so zero runtime files extract to `%TEMP%`.

**Tech Stack:** C# / .NET 10 (`net10.0` + `net10.0-windows`), `Microsoft.Web.WebView2`, xUnit, Vanilla HTML5 / CSS Custom Properties / ES Modules (zero Node/npm), Native C# `ClientWebSocket` Microsoft Edge Neural TTS (`en-US-AndrewNeural`), HTML5 `<audio>` + `window.speechSynthesis` fallback.

**Spec:** `docs/superpowers/specs/2026-12-15-learn-english-app-design.md`

---

## Global Constraints

- **Platform & Runtime:** Windows 10/11 portable app using installed `.NET 10` WindowsDesktop runtime and Evergreen `WebView2` — zero installation, zero Node.js/npm build dependency, zero runtime Python dependency.
- **Strict Containment:** Every write, create, replace, or delete operation must resolve strictly inside `ProjectRoot` (`e:\PROJECTS\LearnEnglish`). WebView2 profile/cache MUST be pinned to `<ProjectRoot>/data/webview2/`. Publish MUST be framework-dependent, non-single-file in `app/` (plus root `LearnEnglish.cmd`) to prevent `.NET` `%TEMP%\.net\` extraction. Reading external files (e.g., source import) is read-only.
- **Offline-First Study:** Studying, Smartcard drills, progress saving, Weak Words, audio playback (cached MP3 → default voice MP3 → offline `speechSynthesis`), and stage Markdown edits MUST never require internet or trigger network calls during ordinary playback.
- **Data Format:** Stages live in `data/stages/stage-<NN>.md` matching `vietdm/learn-english` Markdown structure (`# Giai đoạn <NN> — <Title>`, `<!-- category: <Category> -->`, 5-column table, `## Câu mẫu`, `## Thực hành`). Audio lives in `data/audio/<voice>/<sha256-16>.mp3`. State lives in `data/progress.json`.
- **Stage Progression & Smartcard Rules:** Start unlocked at Stage `1`. Unlocking Stage `N+1` requires passing `N/N` words cleanly (zero Hint) in either Smartcard direction (`vi-to-en` or `en-to-vi`) and clicking the gated **"Hoàn thành Giai đoạn"** button. Each `(stageNumber, direction)` saves independent session state. Weak Words graduate only on clean **first-attempt** recall in a session (or manual dismiss).
- **UI/UX (`ui-ux-pro-max`):** Light & Dark themes (≥ 4.5:1 contrast; Primary `#0D9488` / `#2DD4BF`, Accent `#EA580C` / `#FB923C`), Windows system font stack (`Segoe UI Variable`, `Segoe UI`) with full Vietnamese + IPA Unicode legibility, inline SVG icons only (zero UI emojis), visible focus rings, `prefers-reduced-motion` support, minimum window `960×640`.

## Review Focus

1. **Path traversal / containment escape:** Passing `..`, rooted paths, or malicious `voiceId` (`../../evil`) into `ProjectPathGuard`, `StageRepository`, or `AudioHash` MUST throw `UnauthorizedAccessException` and never touch paths outside `ProjectRoot`. *(Pinned in Task 1 & Task 4 tests.)*
2. **Markdown special characters in Stage Manager:** Saving a word or example containing `|`, `*`, `<br>`, or line breaks MUST escape/sanitize on write and round-trip cleanly without breaking the 5-column Markdown table. *(Pinned in Task 2 tests.)*
3. **Corrupt `progress.json` & mid-session stage edits:** Launching with truncated/corrupt `progress.json` MUST back up the corrupt file inside `data/` and recover cleanly; adding/deleting words in a stage with an active Smartcard session MUST reconcile `queueWordIds` and `cleanMasteredWordIds` so `N/N` unlock never deadlocks. *(Pinned in Task 3 tests.)*
4. **Deleting stages & non-contiguous numbering:** Deleting an unlocked or intermediate stage (e.g., deleting Stage 2 leaving 1 and 3, or deleting the current frontier stage) MUST keep `unlockedStageNumber` valid and advance `"Hoàn thành Giai đoạn"` to the next *existing* stage cleanly. *(Pinned in Task 3 & Task 5 tests.)*
5. **SSML XML injection & partial TTS failure:** Generating audio for text containing `&`, `<`, `>`, or quotes (e.g., `R&D <10ms "fast"`) MUST XML-escape SSML properly, and network failure mid-batch MUST leave no orphan `.tmp` files, keep Markdown saved, and return structured failure counts without crashing. *(Pinned in Task 4 & Task 5 tests.)*

---

## File Structure

```text
e:\PROJECTS\LearnEnglish\
├── .gitignore
├── LearnEnglish.sln
├── LearnEnglish.cmd
├── scripts/
│   └── publish.ps1
├── data/
│   ├── stages/stage-01.md .. stage-30.md
│   ├── audio/en-US-AndrewNeural/*.mp3
│   ├── progress.json
│   └── webview2/
└── src/
    ├── LearnEnglish.Core/
    │   ├── LearnEnglish.Core.csproj
    │   ├── Models/
    │   │   ├── StageModels.cs
    │   │   └── ProgressModels.cs
    │   ├── Storage/
    │   │   └── ProjectPathGuard.cs
    │   └── Services/
    │       ├── StageMarkdownCodec.cs
    │       ├── StageRepository.cs
    │       ├── ProgressStore.cs
    │       ├── SmartcardEngine.cs
    │       ├── AudioHash.cs
    │       ├── EdgeTtsClient.cs
    │       └── AppController.cs
    ├── LearnEnglish.Tests/
    │   ├── LearnEnglish.Tests.csproj
    │   ├── ProjectPathGuardTests.cs
    │   ├── StageMarkdownCodecTests.cs
    │   ├── StageRepositoryTests.cs
    │   ├── ProgressStoreTests.cs
    │   ├── SmartcardEngineTests.cs
    │   ├── AudioAndTtsTests.cs
    │   └── AppControllerTests.cs
    └── LearnEnglish.App/
        ├── LearnEnglish.App.csproj
        ├── Program.cs
        ├── MainForm.cs
        └── wwwroot/
            ├── index.html
            ├── styles/
            │   ├── tokens.css
            │   └── app.css
            └── js/
                ├── bridge.js
                ├── icons.js
                ├── audioPlayer.js
                ├── app.js
                └── views/
                    ├── studyView.js
                    ├── smartcardView.js
                    ├── weakWordsView.js
                    └── stageManagerView.js
```

---

### Task 1: Solution Scaffolding, Git Init & `ProjectPathGuard`

**Files:**
- Create: `.gitignore`
- Create: `LearnEnglish.sln`
- Create: `src/LearnEnglish.Core/LearnEnglish.Core.csproj`
- Create: `src/LearnEnglish.Core/Storage/ProjectPathGuard.cs`
- Create: `src/LearnEnglish.Tests/LearnEnglish.Tests.csproj`
- Create: `src/LearnEnglish.Tests/ProjectPathGuardTests.cs`

**Interfaces:**
- Consumes: none
- Produces:
  - `ProjectPathGuard(string projectRoot)`
  - `string ProjectRoot { get; }`
  - `string ResolveInsideRoot(params string[] relativeSegments)` (throws `UnauthorizedAccessException` if resolved canonical path escapes `ProjectRoot`)
  - `void WriteAllTextAtomic(string relativeOrFullPathInsideRoot, string content)`
  - `void WriteAllBytesAtomic(string relativeOrFullPathInsideRoot, byte[] bytes)`
  - `void DeleteFileSafe(string relativeOrFullPathInsideRoot)`
  - `static string DiscoverProjectRoot(string startDirectory)` (walks up until folder containing `data` or `LearnEnglish.sln` is found; defaults to `startDirectory`)

- [ ] **Step 1: Initialize git repository, `.gitignore`, and `.NET 10` solution + projects**

Create `.gitignore` ignoring `src/**/bin/`, `src/**/obj/`, `app/`, `data/webview2/`, `data/progress.json`, `data/progress.corrupt.*.json`, `data/audio/`, `.vs/`.
Initialize git (`git init`) and create `LearnEnglish.sln`, `src/LearnEnglish.Core/LearnEnglish.Core.csproj` (`net10.0`, nullable enabled), and `src/LearnEnglish.Tests/LearnEnglish.Tests.csproj` (`net10.0`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, project ref to `LearnEnglish.Core`).

- [ ] **Step 2: Write failing tests in `src/LearnEnglish.Tests/ProjectPathGuardTests.cs`**

```csharp
public class ProjectPathGuardTests : IDisposable
{
    private readonly string _tempRoot;
    public ProjectPathGuardTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_GuardTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }
    public void Dispose() { if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, true); }

    [Fact]
    public void ResolveInsideRoot_AllowsNestedRelativePath()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var path = guard.ResolveInsideRoot("data", "stages", "stage-01.md");
        Assert.Equal(Path.GetFullPath(Path.Combine(_tempRoot, "data", "stages", "stage-01.md")), path);
    }

    [Theory]
    [InlineData("..", "outside.txt")]
    [InlineData("data", "..", "..", "escape.txt")]
    [InlineData(@"C:\Windows\System32\drivers\etc\hosts")]
    public void ResolveInsideRoot_ThrowsOnEscapeAttempt(params string[] segments)
    {
        var guard = new ProjectPathGuard(_tempRoot);
        Assert.Throws<UnauthorizedAccessException>(() => guard.ResolveInsideRoot(segments));
    }

    [Fact]
    public void WriteAllTextAtomic_CreatesParentDirAndLeavesNoTempFile()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var target = guard.ResolveInsideRoot("data", "progress.json");
        guard.WriteAllTextAtomic(target, "{\"ok\":true}");
        Assert.Equal("{\"ok\":true}", File.ReadAllText(target));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(target)!, "*.tmp"));
    }

    [Fact]
    public void DeleteFileSafe_ThrowsWhenOutsideRoot()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var outside = Path.GetFullPath(Path.Combine(_tempRoot, "..", "should_not_delete.txt"));
        Assert.Throws<UnauthorizedAccessException>(() => guard.DeleteFileSafe(outside));
    }
}
```

- [ ] **Step 3: Run tests to verify they fail**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter ProjectPathGuardTests`
Expected: FAIL (compile error: `ProjectPathGuard` does not exist).

- [ ] **Step 4: Implement `ProjectPathGuard` in `src/LearnEnglish.Core/Storage/ProjectPathGuard.cs`**

Validate every resolved path using `Path.GetFullPath(...)` and compare with `ProjectRoot + Path.DirectorySeparatorChar` using `StringComparison.OrdinalIgnoreCase` on Windows (rejecting sibling-prefix tricks like `LearnEnglishEvil` when root is `LearnEnglish`). Atomic writes write to `<target>.<guid>.tmp` in the same directory and `File.Move(tmp, target, overwrite: true)`, cleaning up `.tmp` on failure.

- [ ] **Step 5: Run tests to verify they pass**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter ProjectPathGuardTests`
Expected: PASS (all 6 test cases green).

- [ ] **Step 6: Commit**

```bash
git add .gitignore LearnEnglish.sln src/LearnEnglish.Core src/LearnEnglish.Tests docs/superpowers
git commit -m "chore: scaffold solution and implement ProjectPathGuard"
```

---

### Task 2: Stage Models, Markdown Codec, Stage Repository & Import of 30 Stages

**Files:**
- Create: `src/LearnEnglish.Core/Models/StageModels.cs`
- Create: `src/LearnEnglish.Core/Services/StageMarkdownCodec.cs`
- Create: `src/LearnEnglish.Core/Services/StageRepository.cs`
- Create: `src/LearnEnglish.Tests/StageMarkdownCodecTests.cs`
- Create: `src/LearnEnglish.Tests/StageRepositoryTests.cs`
- Create: `data/stages/stage-01.md` .. `data/stages/stage-30.md` (imported from `vietdm/learn-english`)

**Interfaces:**
- Consumes: `ProjectPathGuard`
- Produces:
  - Records in `LearnEnglish.Core.Models`:
    - `VocabEntry(string Id, int Index, string Term, string Ipa, string MeaningVi, string ExampleEn, string ExampleVi)`
    - `SampleSentence(string En, string Vi)`
    - `PracticePrompt(string InstructionVi, string PromptEn)`
    - `StageDocument(int StageNumber, string Title, string Category, List<VocabEntry> Words, SampleSentence? Sample, PracticePrompt? Practice)`
    - `StageSummary(int StageNumber, string Title, string Category, int WordCount)`
  - `StageMarkdownCodec`:
    - `static string BuildWordId(int stageNumber, string term, int duplicateOrdinal = 0)` (produces `"s{stageNumber:D2}-{asciiSlug}"`, appending `"-{duplicateOrdinal}"` when `duplicateOrdinal > 0`, falling back to `"w{index}"` if slug is empty)
    - `static StageDocument Parse(int stageNumber, string markdown)` (accepts `# Giai đoạn XX — Title` or `# Ngày XX — Title`, `<!-- category: ... -->` with default `1-20 => "Đời sống"`, `21-30 => "Công nghệ"`, `31+ => "Tự thêm"`, unescapes `\|` in table cells, splits `<br>` example + italic Vietnamese)
    - `static string Serialize(StageDocument stage)` (canonical `stage-XX.md` format; escapes `|`, strips raw newlines inside table cells)
    - `static List<VocabEntry> ParseBulkMarkdownTable(int stageNumber, string rawMarkdownTable)` (parses pasted 4-col or 5-col Markdown table rows for Stage Manager Bulk Import)
  - `StageRepository(ProjectPathGuard guard)`:
    - `IReadOnlyList<StageDocument> LoadAll()` (scans `data/stages/stage-*.md` and legacy `day-*.md`, sorted by `StageNumber`)
    - `StageDocument? Load(int stageNumber)`
    - `StageDocument Save(StageDocument stage)` (normalizes indices 1..N, rebuilds stable word IDs, writes `data/stages/stage-{NN:D2}.md` atomically)
    - `int GetNextStageNumber()`
    - `bool Delete(int stageNumber)` (deletes only inside `data/stages/`)

- [ ] **Step 1: Write failing tests in `StageMarkdownCodecTests.cs` and `StageRepositoryTests.cs`**

```csharp
[Fact]
public void Parse_Day01Format_ExtractsAllFields()
{
    var md = """
        # Ngày 01 — Sinh hoạt buổi sáng

        [Ngày 02 →](day-02.md)

        | # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
        | ---: | --- | --- | --- | --- |
        | 1 | **wake up** | /weɪk ʌp/ | dậy, tỉnh giấc | I wake up at six.<br> *Tôi thức giấc lúc sáu giờ.* |

        ## Câu mẫu

        > I snoozed my alarm and got dressed in a hurry.
        >
        > Tôi bấm hoãn báo thức rồi vội mặc quần áo.

        ## Thực hành

        Kể lại buổi sáng.

        > Describe your morning routine.
        """;
    var doc = StageMarkdownCodec.Parse(1, md);
    Assert.Equal("Sinh hoạt buổi sáng", doc.Title);
    Assert.Equal("Đời sống", doc.Category);
    Assert.Single(doc.Words);
    Assert.Equal("wake up", doc.Words[0].Term);
    Assert.Equal("/weɪk ʌp/", doc.Words[0].Ipa);
    Assert.Equal("dậy, tỉnh giấc", doc.Words[0].MeaningVi);
    Assert.Equal("I wake up at six.", doc.Words[0].ExampleEn);
    Assert.Equal("Tôi thức giấc lúc sáu giờ.", doc.Words[0].ExampleVi);
    Assert.Equal("I snoozed my alarm and got dressed in a hurry.", doc.Sample!.En);
    Assert.Equal("Describe your morning routine.", doc.Practice!.PromptEn);
}

[Fact]
public void SerializeThenParse_PreservesPipesAndSpecialChars()
{
    var stage = new StageDocument(31, "CLI & Pipes", "Công nghệ",
        [new VocabEntry("", 1, "pipe | redirect", "/paɪp/", "chuyển hướng A | B", "Use a | b.\nLine2", "Dùng a | b.")],
        new SampleSentence("Pipe A | B.", "Chuyển A | B."),
        new PracticePrompt("Thử dùng | trong câu.", "Describe a | b."));
    var md = StageMarkdownCodec.Serialize(stage);
    var parsed = StageMarkdownCodec.Parse(31, md);
    Assert.Equal("pipe | redirect", parsed.Words[0].Term);
    Assert.Equal("chuyển hướng A | B", parsed.Words[0].MeaningVi);
    Assert.Equal("Use a | b. Line2", parsed.Words[0].ExampleEn);
    Assert.Equal("Công nghệ", parsed.Category);
}

[Fact]
public void ParseBulkMarkdownTable_AcceptsPastedGeminiTable()
{
    var table = """
        | 1 | **deploy** | /dɪˈplɔɪ/ | triển khai | We deploy daily.<br> *Chúng tôi triển khai hằng ngày.* |
        | 2 | **rollback** | /ˈroʊlˌbæk/ | hoàn tác bản phát hành | Trigger a rollback.<br> *Kích hoạt hoàn tác.* |
        """;
    var words = StageMarkdownCodec.ParseBulkMarkdownTable(31, table);
    Assert.Equal(2, words.Count);
    Assert.Equal("deploy", words[0].Term);
    Assert.Equal("rollback", words[1].Term);
}
```
And in `StageRepositoryTests.cs`: verify `Save`, `LoadAll` numerical sorting (`stage-2.md` before `stage-10.md`), `GetNextStageNumber`, `Delete`, and round-trip import test against all 30 imported files in `data/stages/` (verifying 30 stages, 600 words total, non-empty IPA/meaning/example/sample/practice).

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter "StageMarkdownCodecTests|StageRepositoryTests"`
Expected: FAIL (compile error).

- [ ] **Step 3: Implement `StageModels.cs`, `StageMarkdownCodec.cs`, and `StageRepository.cs`**

Parse table rows with escaped-pipe splitting (`(?<!\\)\|`), normalize `**term**` and `*translation*`, strip `<br>` cleanly, and serialize with `\|` escaping + single-line whitespace collapse for table cells. Write an import script (or one-time helper in scratch) to convert all 30 lessons from `vietdm/learn-english` into `e:\PROJECTS\LearnEnglish\data\stages\stage-01.md` .. `stage-30.md` using `StageMarkdownCodec.Serialize` (replacing `Ngày` with `Giai đoạn` and adding `<!-- category: Đời sống -->` for 01–20 and `<!-- category: Công nghệ -->` for 21–30).

- [ ] **Step 4: Run tests to verify they pass (including 30-stage / 600-word verification)**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj`
Expected: PASS (all tests green, 30 stages / 600 words validated).

- [ ] **Step 5: Commit**

```bash
git add src/LearnEnglish.Core src/LearnEnglish.Tests data/stages
git commit -m "feat: add Markdown stage codec, repository, and import 30 initial stages"
```

---

### Task 3: Progress Store & Smartcard / Weak Words Engine

**Files:**
- Create: `src/LearnEnglish.Core/Models/ProgressModels.cs`
- Create: `src/LearnEnglish.Core/Services/ProgressStore.cs`
- Create: `src/LearnEnglish.Core/Services/SmartcardEngine.cs`
- Create: `src/LearnEnglish.Tests/ProgressStoreTests.cs`
- Create: `src/LearnEnglish.Tests/SmartcardEngineTests.cs`

**Interfaces:**
- Consumes: `ProjectPathGuard`, `StageModels`
- Produces:
  - `ProgressStore(ProjectPathGuard guard)`:
    - `ProgressState Load(IReadOnlyList<StageDocument> existingStages)` (recovers corrupt JSON by copying to `data/progress.corrupt.<timestamp>.json` and returning defaults; clamps/reconciles `UnlockedStageNumber` against existing stage numbers)
    - `void Save(ProgressState state)` (atomic JSON write to `data/progress.json`)
    - `static SmartcardSessionState ReconcileSession(SmartcardSessionState session, StageDocument stage)` (removes deleted word IDs, appends newly added word IDs to queue, keeps `cleanMasteredWordIds` consistent)
  - `ProgressModels`: `UserSettings(string Theme = "light", double PlaybackRate = 1.0, string Voice = "en-US-AndrewNeural", int AutoplayPauseMs = 1500, string SmartcardDirection = "vi-to-en", bool ShuffleSmartcard = true, bool AutoPlayOnAnswer = true)`
  - `SmartcardEngine`:
    - `static string SessionKey(int stageNumber, string direction)` (`"{stageNumber}:{direction}"`)
    - `static string NormalizeEnglishAnswer(string input)` (trim, lowercase, collapse whitespace, strip leading/trailing `.,!?;:`)
    - `static double ComputeVietnameseKeywordScore(string userInput, string referenceMeaning)` (diacritic-tolerant token overlap ratio `0.0..1.0` for UI hint feedback)
    - `static string BuildMaskedHint(string term)` (e.g. `"wake up"` → `"w _ _ _   u _"`)
    - `static SmartcardSessionState StartOrResume(ProgressState progress, StageDocument stage, string direction, bool shuffle, bool forceRestart = false, Random? rng = null)`
    - `static HintResult RequestHint(ProgressState progress, StageDocument stage, string direction, string wordId)` (Step 1: masked+IPA for `vi-to-en`, example+audio cue for `en-to-vi`; Step 2: full answer; marks word dirty in session & records in `progress.WeakWords`)
    - `static SubmitAnswerResult SubmitViToEn(ProgressState progress, StageDocument stage, string wordId, string userInput)` (if correct & not hinted in current turn → clean-mastered; if clean on first attempt of session → graduate from `WeakWords`; if wrong or hinted → record `WeakWords` & re-queue at index `min(queue.Count, 2)` or end)
    - `static SubmitAnswerResult ConfirmEnToVi(ProgressState progress, StageDocument stage, string wordId, bool remembered)` (same clean-mastered, first-attempt `WeakWords` graduation, and re-queue rules)
    - `static bool CanCompleteStage(ProgressState progress, StageDocument stage)` (`true` iff `stage.Words.Count > 0` and either `vi-to-en` or `en-to-vi` session has `CleanMasteredWordIds.Count == stage.Words.Count`)
    - `static CompleteStageResult CompleteStage(ProgressState progress, IReadOnlyList<StageDocument> allStages, int stageNumber)` (rejects if `!CanCompleteStage`; marks completed / increments `reviewCount`, unlocks next *existing* stage number if `stageNumber >= UnlockedStageNumber`, returns `NextStageNumber`)
    - `static SmartcardSessionState StartWeakWordsSession(ProgressState progress, IReadOnlyList<StageDocument> allStages, string direction, bool shuffle, Random? rng = null)` (uses session key `"weak:{direction}"`)
    - `static HintResult RequestWeakWordHint(ProgressState progress, IReadOnlyList<StageDocument> allStages, string direction, string wordId)` (same 2-step Hint; marks word dirty in `"weak:{direction}"`)
    - `static SubmitAnswerResult SubmitWeakWordViToEn(ProgressState progress, IReadOnlyList<StageDocument> allStages, string wordId, string userInput)` (graduates from `progress.WeakWords` ONLY if correct && `!session.DirtyWordIds.Contains(wordId)` && `session.CurrentTurnHintStep == 0`; otherwise marks dirty & re-queues)
    - `static SubmitAnswerResult ConfirmWeakWordEnToVi(ProgressState progress, IReadOnlyList<StageDocument> allStages, string wordId, bool remembered)` (same first-attempt clean graduation rule)

- [ ] **Step 1: Write failing tests in `ProgressStoreTests.cs` and `SmartcardEngineTests.cs`**

Pin every rule and Review Focus item #3 & #4:
- `Load_CorruptJson_BacksUpAndReturnsCleanDefault`
- `ReconcileSession_StageEditedMidSession_DropsDeletedAndQueuesAddedWords`
- `SubmitViToEn_NormalizesCaseSpacesAndPunctuation`
- `RequestHint_Step1ThenStep2_MarksDirtyAndRequeuesEvenIfTypedRightLater`
- `CanCompleteStage_FalseUntilAllWordsCleanWithoutHint_TrueInEitherDirection`
- `DirectionSwitch_MidSession_PreservesIndependentStatePerDirection`
- `CompleteStage_SkipsDeletedGap_UnlocksNextExistingStage` (e.g., stages `[1, 3]`, completing Stage 1 unlocks Stage 3!)
- `WeakWords_GraduatesOnlyOnFirstAttemptClean_DoesNotGraduateAfterMissInSameSession`

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter "ProgressStoreTests|SmartcardEngineTests"`
Expected: FAIL.

- [ ] **Step 3: Implement `ProgressModels.cs`, `ProgressStore.cs`, and `SmartcardEngine.cs`**

Keep `SmartcardEngine` 100% pure (deterministic `Random` injectable for tests, `DateTimeOffset` UTC timestamps). Track `CurrentTurnHintStep` on session state so Step 1 → Step 2 hint progression persists cleanly across the active card.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/LearnEnglish.Core src/LearnEnglish.Tests
git commit -m "feat: implement ProgressStore and Smartcard/WeakWords engine"
```

---

### Task 4: Content-Addressed Audio Resolver & Native C# Edge Neural TTS Client

**Files:**
- Create: `src/LearnEnglish.Core/Services/AudioHash.cs`
- Create: `src/LearnEnglish.Core/Services/EdgeTtsClient.cs`
- Create: `src/LearnEnglish.Tests/AudioAndTtsTests.cs`

**Interfaces:**
- Consumes: `ProjectPathGuard`, `StageModels`
- Produces:
  - `AudioHash`:
    - `public const string DefaultVoice = "en-US-AndrewNeural";`
    - `static string NormalizeText(string text)` (trim + collapse internal whitespace)
    - `static string ComputeKey(string text)` (lowercase 16-char SHA-256 hex of `NormalizeText(text)`)
    - `static string ValidateVoiceId(string voiceId)` (regex `^[A-Za-z0-9-]+$`, throws `UnauthorizedAccessException` otherwise)
    - `static string? ResolveExistingRelativeUrl(ProjectPathGuard guard, string voiceId, string text)` (checks `data/audio/<voice>/<key>.mp3`, then falls back to `data/audio/<DefaultVoice>/<key>.mp3`, returns `"https://app.local/audio/<resolvedVoice>/<key>.mp3"` or `null`)
    - `static IReadOnlyList<string> CollectStageAudioTexts(StageDocument stage)` (unique normalized English texts: every word's `Term` + `ExampleEn`, plus `Sample.En` if present)
  - `IEdgeTtsSynthesizer`:
    - `Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct)`
  - `EdgeTtsClient : IEdgeTtsSynthesizer`:
    - `static string GenerateSecMsGec(DateTimeOffset utcNow)` (Windows epoch `+11644473600`, floor `% 300`, `* 10_000_000L`, SHA-256 uppercase hex with `6A5AA1D4EAFF4E9FB37E23D68491D6F4`)
    - `static string BuildSsml(string text, string voiceId)` (XML-escapes `&`, `<`, `>`, `"`, `'` via `SecurityElement.Escape`)
    - `Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct)` (connects via `ClientWebSocket` with `TrustedClientToken`, `ConnectionId`, `Sec-MS-GEC`, `Sec-MS-GEC-Version`, `Origin`, `User-Agent`; sends speech.config + SSML; accumulates binary audio frames after `Path:audio\r\n\r\n` until `turn.end`; retries once on clock-skew 403 or transient network drop)
  - `AudioBatchGenerator(ProjectPathGuard guard, IEdgeTtsSynthesizer synthesizer)`:
    - `Task<AudioBatchResult> GenerateMissingAsync(IEnumerable<string> texts, string voiceId, int maxConcurrency, Action<AudioProgressEvent>? onProgress, CancellationToken ct)` (skips existing valid `.mp3`, writes atomically via `ProjectPathGuard.WriteAllBytesAtomic`, catches per-item exceptions cleanly, reports `{ Total, Skipped, Generated, Failed, FailedItems }`)

- [ ] **Step 1: Write failing tests in `src/LearnEnglish.Tests/AudioAndTtsTests.cs`**

Pin Review Focus #1 & #5:
- `ComputeKey_SameNormalizedText_ReturnsDeterministic16Hex`
- `ValidateVoiceId_RejectsTraversalCharacters` (`"../evil"`, `"a/b"`, `""` throw `UnauthorizedAccessException`)
- `ResolveExistingRelativeUrl_FallsBackToDefaultVoice_ThenNull`
- `GenerateSecMsGec_MatchesKnownFormulaForFixedTimestamp`
- `BuildSsml_EscapesXmlSpecialCharacters` (`"R&D <10ms \"fast\" 'ok'"` produces valid parseable XML via `XDocument.Parse`)
- `AudioBatchGenerator_SkipsExisting_HandlesPartialFailureWithoutOrphanTmpFiles` (using fake `IEdgeTtsSynthesizer` that fails on one item and succeeds on others).

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter AudioAndTtsTests`
Expected: FAIL.

- [ ] **Step 3: Implement `AudioHash.cs` and `EdgeTtsClient.cs`**

Implement `EdgeTtsClient` cleanly with `ClientWebSocket`, `MUID` cookie header, `Sec-MS-GEC-Version: 1-143.0.3650.75`, binary frame header length parsing (first 2 bytes big-endian header length in Edge binary frames, slicing audio payload after `2 + headerLen`), and `SemaphoreSlim` bounded concurrency in `AudioBatchGenerator`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/LearnEnglish.Core src/LearnEnglish.Tests
git commit -m "feat: add content-addressed audio resolver and native C# Edge TTS client"
```

---

### Task 5: Application Controller (`AppController`) & Backend Integration Tests

**Files:**
- Create: `src/LearnEnglish.Core/Services/AppController.cs`
- Create: `src/LearnEnglish.Tests/AppControllerTests.cs`

**Interfaces:**
- Consumes: `ProjectPathGuard`, `StageRepository`, `ProgressStore`, `SmartcardEngine`, `AudioHash`, `AudioBatchGenerator`
- Produces:
  - `AppController(ProjectPathGuard guard, IEdgeTtsSynthesizer ttsSynthesizer, Action<string, object>? emitEvent = null)`
  - `Task<string> HandleMessageAsync(string requestJson, CancellationToken ct)` — handles `{ "id": "...", "action": "...", "payload": { ... } }` and returns `{ "id": "...", "ok": true/false, "data": ..., "error": ... }` for actions:
    - `app:bootstrap` — returns all stage summaries (with lock/completion/audio-readiness counts), active frontier stage, weak word count, settings, available voices (`en-US-AndrewNeural`, `en-US-AriaNeural`, `en-US-GuyNeural`, `en-US-JennyNeural`).
    - `stage:get` — returns full stage detail + per-word/sample resolved offline audio URLs (rejects locked stages for study unless `forManagement: true`).
    - `smartcard:start`, `smartcard:hint`, `smartcard:submitViToEn`, `smartcard:confirmEnToVi`, `smartcard:completeStage`
    - `weakWords:list`, `weakWords:dismiss`, `weakWords:startSession`, `weakWords:hint`, `weakWords:submitViToEn`, `weakWords:confirmEnToVi`
    - `manager:createStage`, `manager:updateStage`, `manager:deleteStage`, `manager:upsertWord`, `manager:deleteWord`, `manager:previewBulkMarkdown`, `manager:bulkImportWords`, `manager:generateStageAudio`, `manager:generateAllAudio`
    - `settings:update`
  - Emits push events via `emitEvent("audio:progress", ...)` when Stage Manager submit or explicit audio generation runs (non-blocking background task after Markdown is saved atomically; returns save success immediately alongside `{ audioJobStarted: true, missingCount }`).

- [ ] **Step 1: Write failing integration tests in `src/LearnEnglish.Tests/AppControllerTests.cs`**

Test full end-to-end backend flows on an isolated temp workspace:
- `Bootstrap_FreshWorkspace_UnlocksStage1Only`
- `StageGet_LockedStage_RejectedForStudy_AllowedForManagement`
- `Manager_CreateStageAndAddWord_WritesMarkdownAndTriggersAudioGeneration` (verifies `.md` file saved AND fake TTS wrote MP3s AND `audio:progress` event fired)
- `Manager_SubmitWhileOffline_SavesMarkdownAndReportsAudioFailureGracefully` (fake TTS throws `HttpRequestException`; Markdown still persists and audio URL gracefully returns `null`)
- `Manager_DeleteCurrentFrontierStage_KeepsUnlockedStageValid` (Review Focus #4)
- `FullSmartcardFlow_20CleanPasses_EnablesAndExecutesCompleteStage`

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj --filter AppControllerTests`
Expected: FAIL.

- [ ] **Step 3: Implement `AppController.cs`**

Serialize/deserialize JSON with camelCase `JsonSerializerOptions`. Guard concurrent writes to `progress.json` and `data/stages/` with a `SemaphoreSlim` lock. Cancel/serialize overlapping audio jobs cleanly per stage.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test src/LearnEnglish.Tests/LearnEnglish.Tests.csproj`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add src/LearnEnglish.Core src/LearnEnglish.Tests
git commit -m "feat: implement AppController JSON-RPC facade and integration tests"
```

---

### Task 6: WinForms + WebView2 Desktop Host & CLI Audio Generator

**Files:**
- Create: `src/LearnEnglish.App/LearnEnglish.App.csproj`
- Create: `src/LearnEnglish.App/Program.cs`
- Create: `src/LearnEnglish.App/MainForm.cs`
- Create: `src/LearnEnglish.App/wwwroot/index.html` (initial smoke shell verified before Task 7)
- Modify: `LearnEnglish.sln` (add `LearnEnglish.App`)

**Interfaces:**
- Consumes: `ProjectPathGuard`, `EdgeTtsClient`, `AudioBatchGenerator`, `AppController`
- Produces:
  - `LearnEnglish.App` (`net10.0-windows`, `UseWindowsForms=true`, `Microsoft.Web.WebView2` NuGet package, copies `wwwroot/**` to output).
  - CLI mode: `LearnEnglish.exe --generate-audio [--stage N] [--voice en-US-AndrewNeural]` (runs `AudioBatchGenerator` headlessly and exits with code `0` on full success, `1` if failures remain).
  - GUI mode: opens `MainForm` (`MinimumSize = 960x640`, default `1280x820`, title `"LearnEnglish — Từ vựng & IPA"`), initializes WebView2 strictly with `userDataFolder = guard.ResolveInsideRoot("data", "webview2")`, maps:
    - `https://app.local/` → `<AppBase>/wwwroot/`
    - `https://app.local/audio/` → `<ProjectRoot>/data/audio/`
    with `CoreWebView2HostResourceAccessKind.Allow`, disables external link navigation inside WebView2, wires `WebMessageReceived` → `AppController.HandleMessageAsync` → `PostWebMessageAsJson`, and forwards `emitEvent` messages as `{ "event": name, "data": payload }`.

- [ ] **Step 1: Add `LearnEnglish.App` project with `Microsoft.Web.WebView2` and add to `LearnEnglish.sln`**

Run `dotnet restore` (outside sandbox if NuGet fetch needs network, per sandbox Rule 1→fallback).

- [ ] **Step 2: Implement `Program.cs`, `MainForm.cs`, and minimal `wwwroot/index.html` smoke page**

Ensure `MainForm` catches missing WebView2 gracefully with a clear Vietnamese MessageBox, pins `userDataFolder` inside `<ProjectRoot>/data/webview2/`, and disposes cancellation tokens cleanly on `FormClosing`.

- [ ] **Step 3: Build entire solution & verify CLI `--generate-audio` on a single test word or dry check**

Run: `dotnet build LearnEnglish.sln` and `dotnet test LearnEnglish.sln`
Expected: 0 errors, all unit/integration tests PASS.

- [ ] **Step 4: Commit**

```bash
git add LearnEnglish.sln src/LearnEnglish.App
git commit -m "feat: add WinForms WebView2 desktop host and CLI audio generator"
```

---

### Task 7: UI/UX Pro Max Frontend (Study Mode, Smartcard Mode, Weak Words, Stage Manager)

**Files:**
- Modify: `src/LearnEnglish.App/wwwroot/index.html`
- Create: `src/LearnEnglish.App/wwwroot/styles/tokens.css`
- Create: `src/LearnEnglish.App/wwwroot/styles/app.css`
- Create: `src/LearnEnglish.App/wwwroot/js/bridge.js`
- Create: `src/LearnEnglish.App/wwwroot/js/icons.js`
- Create: `src/LearnEnglish.App/wwwroot/js/audioPlayer.js`
- Create: `src/LearnEnglish.App/wwwroot/js/views/studyView.js`
- Create: `src/LearnEnglish.App/wwwroot/js/views/smartcardView.js`
- Create: `src/LearnEnglish.App/wwwroot/js/views/weakWordsView.js`
- Create: `src/LearnEnglish.App/wwwroot/js/views/stageManagerView.js`
- Create: `src/LearnEnglish.App/wwwroot/js/app.js`

**Interfaces:**
- Consumes: `AppController` JSON-RPC actions & `audio:progress` events via `window.chrome.webview`
- Produces: Complete offline interactive UI matching every `ui-ux-pro-max` checklist item and spec requirement:
  - `tokens.css`: Exact Light & Dark tokens (`#0D9488` / `#2DD4BF` primary, `#EA580C` / `#FB923C` CTA, `#F8FAFC`/`#0F172A` surfaces, ≥ 4.5:1 contrast), `"Segoe UI Variable Text", "Segoe UI", sans-serif` + IPA pill font styling, focus ring, `prefers-reduced-motion`.
  - `icons.js`: Inline SVG icons only (play, pause, volume, lock, check, lightbulb, keyboard, plus, edit, trash, sun, moon, refresh, upload, sparkles) — zero emojis.
  - `audioPlayer.js`: `playAudio({ url, text, rate })` using HTML5 `Audio` (`preservesPitch = true`, `playbackRate = 1.0 | 0.75`) with automatic fallback to `window.speechSynthesis` (`en-US`, honoring rate) when `url` is null/fails; plus `ShadowingPlayer` sequential runner (word → pause → example → pause → next word, active highlight + smooth scroll + pause/stop).
  - `studyView.js`: Stage header, `Đầy đủ | Smartcard` switcher, `1.0x | 0.75x` speed toggle, Auto-play/Shadowing controls, 20-word scannable list (term + play, prominent IPA, meaning, example EN + play, italic VI), `Câu mẫu` (with play) & `Thực hành` cards.
  - `smartcardView.js`: `Việt → Anh | Anh → Việt` toggle (independent saved session per direction), `Xáo trộn | Theo thứ tự`, progress bar `Đã nhớ sạch: X / N`, 2-step Hint (`Gợi ý`), answer input + feedback + fuzzy VI highlight + `Đã nhớ (1)` / `Chưa nhớ (2)`, gated **"Hoàn thành Giai đoạn"** button (disabled until `X == N`, highlights `#EA580C` when ready, clicks to unlock & jump to next stage), full keyboard shortcuts (`Enter`, `Ctrl+Space`, `F1`/`Alt+H`, `1`/`2`, `Ctrl+1`/`Ctrl+2`) with compact shortcut legend.
  - `weakWordsView.js`: Weak words list sorted by miss count + stage badge + audio + manual dismiss + **"Ôn tập bằng Smartcard"** drill.
  - `stageManagerView.js`: All stages overview with audio-readiness badge, **Thêm Giai đoạn mới** modal/form, edit/delete stage (with confirm), add/edit/delete vocabulary items inside any stage, **Dán nhanh Markdown** bulk-import modal with live parsed preview, automatic audio generation on Submit with live non-blocking progress toast/bar, and **"Tạo audio còn thiếu"** retry button.
  - `app.js`: Left sidebar stage roadmap (grouped Đời sống / Công nghệ / Tự thêm, completed/active/locked icons), view switching, theme & voice settings popover (with explicit "Tạo audio cho giọng này" option — never auto-downloads on toggle).

- [ ] **Step 1: Implement `tokens.css`, `app.css`, `index.html`, `icons.js`, `bridge.js`, and `audioPlayer.js`**

Follow `ui-ux-pro-max` pre-delivery checklist (no emoji icons, `cursor: pointer`, ≥ 4.5:1 contrast in Light & Dark, visible `:focus-visible`, `prefers-reduced-motion`).

- [ ] **Step 2: Implement `studyView.js` and `smartcardView.js`**

Wire all Smartcard keyboard shortcuts so the user never has to touch the mouse during a 20-word drill; prevent `Ctrl+Space` from spoiling `vi-to-en` before answer/hint is shown.

- [ ] **Step 3: Implement `weakWordsView.js`, `stageManagerView.js`, and `app.js`**

Wire Stage Manager CRUD + Bulk Markdown paste preview + live `audio:progress` event handling.

- [ ] **Step 4: Build solution and run JS syntax + static UI checks**

Run: `dotnet build LearnEnglish.sln` and verify every JS module has valid syntax and no emoji icons or external CDN URLs exist in `wwwroot/`.
Expected: 0 build errors, 0 CDN links, 0 emoji icons, all C# tests PASS.

- [ ] **Step 5: Commit**

```bash
git add src/LearnEnglish.App/wwwroot
git commit -m "feat: implement ui-ux-pro-max desktop UI for Study, Smartcard, Weak Words, and Stage Manager"
```

---

### Task 8: Portable Publish Script, Batch Audio Generation (30 Stages) & Final Verification

**Files:**
- Create: `scripts/publish.ps1`
- Create: `LearnEnglish.cmd`
- Generated (gitignored): `app/LearnEnglish.exe` + companion DLLs + `wwwroot/`
- Generated (gitignored): `data/audio/en-US-AndrewNeural/*.mp3` (~1,230 clips covering all 30 stages)

**Interfaces:**
- Consumes: `LearnEnglish.App` (`--generate-audio` CLI + GUI), `data/stages/stage-01.md` .. `stage-30.md`
- Produces:
  - `scripts/publish.ps1`: publishes `src/LearnEnglish.App/LearnEnglish.App.csproj` (`-c Release -o app --no-self-contained`, `PublishSingleFile=false`) cleanly inside `<ProjectRoot>/app/`.
  - `LearnEnglish.cmd`: `@echo off & start "" "%~dp0app\LearnEnglish.exe"` (double-click at project root, zero install, zero `%TEMP%` extraction).

- [ ] **Step 1: Create `scripts/publish.ps1` and `LearnEnglish.cmd`, then run publish**

Run: `powershell -ExecutionPolicy Bypass -File scripts/publish.ps1`
Expected: `app/LearnEnglish.exe` and `app/wwwroot/` created cleanly; exit code 0.

- [ ] **Step 2: Run live Edge Neural TTS batch generation for all 30 stages**

Run: `.\app\LearnEnglish.exe --generate-audio --voice en-US-AndrewNeural` (network step)
Expected: All unique terms, example sentences, and sample sentences across 30 stages (~1,230 files) generated into `data/audio/en-US-AndrewNeural/*.mp3` with 0 failures and valid non-empty MP3 headers (`ID3` or `0xFF 0xFB`/`0xFF 0xF3`).

- [ ] **Step 3: Run full verification suite & containment audit**

1. Run: `dotnet test LearnEnglish.sln` → ALL tests PASS.
2. Verify every single one of the 30 stages reports 100% audio readiness (`missing == 0`) via a quick verification check.
3. Verify `LearnEnglish.cmd` launches `app/LearnEnglish.exe` cleanly and `data/webview2/` is created inside `<ProjectRoot>/data/webview2/` (not `%LOCALAPPDATA%` or `%TEMP%\.net\`).

- [ ] **Step 4: Commit**

```bash
git add scripts/publish.ps1 LearnEnglish.cmd
git commit -m "chore: add portable publish script and root launcher"
```
