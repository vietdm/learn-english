namespace LearnEnglish.Core.Models;

public sealed record VocabEntry(
    string Id,
    int Index,
    string Term,
    string Ipa,
    string MeaningVi,
    string ExampleEn,
    string ExampleVi);

public sealed record SampleSentence(string En, string Vi);

public sealed record PracticePrompt(string InstructionVi, string PromptEn);

public sealed record StageDocument(
    int StageNumber,
    string Title,
    string Category,
    List<VocabEntry> Words,
    SampleSentence? Sample,
    PracticePrompt? Practice);

public sealed record StageSummary(
    int StageNumber,
    string Title,
    string Category,
    int WordCount);
