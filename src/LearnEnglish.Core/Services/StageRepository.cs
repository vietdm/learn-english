using System.Text.RegularExpressions;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.Core.Services;

public sealed partial class StageRepository
{
    private readonly ProjectPathGuard _guard;
    private static readonly Regex FileNameRegex = MyFileNameRegex();

    public StageRepository(ProjectPathGuard guard)
    {
        _guard = guard;
    }

    public string StagesDirectory => _guard.ResolveInsideRoot("data", "stages");

    public IReadOnlyList<StageDocument> LoadAll()
    {
        var dir = StagesDirectory;
        if (!Directory.Exists(dir))
        {
            return [];
        }

        var byNumber = new SortedDictionary<int, (string Path, bool IsCanonical)>();
        foreach (var file in Directory.GetFiles(dir, "*.md"))
        {
            var name = Path.GetFileName(file);
            var match = FileNameRegex.Match(name);
            if (!match.Success) continue;

            var num = int.Parse(match.Groups["num"].Value);
            var isCanonical = match.Groups["prefix"].Value.Equals("stage", StringComparison.OrdinalIgnoreCase);

            if (!byNumber.TryGetValue(num, out var existing) || (isCanonical && !existing.IsCanonical))
            {
                byNumber[num] = (file, isCanonical);
            }
        }

        var results = new List<StageDocument>(byNumber.Count);
        foreach (var (num, info) in byNumber)
        {
            var md = File.ReadAllText(info.Path);
            results.Add(StageMarkdownCodec.Parse(num, md));
        }

        return results;
    }

    public StageDocument? Load(int stageNumber)
    {
        if (stageNumber <= 0) return null;
        var path = FindStageFile(stageNumber);
        if (path is null) return null;
        return StageMarkdownCodec.Parse(stageNumber, File.ReadAllText(path));
    }

    public StageDocument Save(StageDocument stage)
    {
        if (stage.StageNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stage), "StageNumber must be positive.");
        }

        var normalizedWords = StageMarkdownCodec.AssignStableIdsAndIndices(stage.StageNumber, stage.Words);
        var normalizedStage = stage with
        {
            Category = string.IsNullOrWhiteSpace(stage.Category)
                ? StageMarkdownCodec.DefaultCategoryFor(stage.StageNumber)
                : stage.Category.Trim(),
            Words = normalizedWords
        };

        var canonicalPath = _guard.ResolveInsideRoot("data", "stages", $"stage-{stage.StageNumber:D2}.md");
        var markdown = StageMarkdownCodec.Serialize(normalizedStage);
        _guard.WriteAllTextAtomic(canonicalPath, markdown);

        return StageMarkdownCodec.Parse(stage.StageNumber, markdown);
    }

    public int GetNextStageNumber()
    {
        var all = LoadAll();
        return all.Count == 0 ? 1 : all[^1].StageNumber + 1;
    }

    public bool Delete(int stageNumber)
    {
        if (stageNumber <= 0) return false;
        var path = FindStageFile(stageNumber);
        if (path is null) return false;
        _guard.DeleteFileSafe(path);
        return true;
    }

    private string? FindStageFile(int stageNumber)
    {
        var dir = StagesDirectory;
        if (!Directory.Exists(dir)) return null;

        var canonical = _guard.ResolveInsideRoot("data", "stages", $"stage-{stageNumber:D2}.md");
        if (File.Exists(canonical)) return canonical;

        foreach (var file in Directory.GetFiles(dir, "*.md"))
        {
            var match = FileNameRegex.Match(Path.GetFileName(file));
            if (match.Success && int.Parse(match.Groups["num"].Value) == stageNumber)
            {
                return _guard.EnsureInsideRoot(file);
            }
        }
        return null;
    }

    [GeneratedRegex(@"^(?<prefix>stage|day)-(?<num>\d+)\.md$", RegexOptions.IgnoreCase)]
    private static partial Regex MyFileNameRegex();
}
