using System.Text;
using System.Text.RegularExpressions;
using LearnEnglish.Core.Models;

namespace LearnEnglish.Core.Services;

public static partial class StageMarkdownCodec
{
    private static readonly Regex HeaderRegex = MyHeaderRegex();
    private static readonly Regex CategoryRegex = MyCategoryRegex();
    private static readonly Regex SeparatorRowRegex = MySeparatorRowRegex();
    private static readonly Regex BrSplitRegex = MyBrSplitRegex();
    private static readonly Regex NonSlugRegex = MyNonSlugRegex();
    private static readonly Regex MultiDashRegex = MyMultiDashRegex();

    public static string DefaultCategoryFor(int stageNumber) => stageNumber switch
    {
        <= 20 => "Đời sống",
        <= 30 => "Công nghệ",
        _ => "Tự thêm"
    };

    public static string BuildWordId(int stageNumber, string term, int duplicateOrdinal = 0, int fallbackIndex = 1)
    {
        var normalized = (term ?? string.Empty).Trim().ToLowerInvariant();
        var slug = NonSlugRegex.Replace(normalized, "-");
        slug = MultiDashRegex.Replace(slug, "-").Trim('-');
        if (string.IsNullOrEmpty(slug))
        {
            slug = $"w{fallbackIndex}";
        }

        var baseId = $"s{stageNumber:D2}-{slug}";
        return duplicateOrdinal > 0 ? $"{baseId}-{duplicateOrdinal + 1}" : baseId;
    }

    public static StageDocument Parse(int stageNumber, string markdown)
    {
        var lines = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var title = $"Giai đoạn {stageNumber:D2}";
        var category = DefaultCategoryFor(stageNumber);
        var rawWords = new List<VocabEntry>();

        string section = "table";
        var sampleQuoteLines = new List<string>();
        var practiceBodyLines = new List<string>();
        var practiceQuoteLines = new List<string>();

        foreach (var rawLine in lines)
        {
            var trimmed = rawLine.Trim();
            if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                var match = HeaderRegex.Match(trimmed);
                if (match.Success)
                {
                    title = match.Groups["title"].Value.Trim();
                }
                else
                {
                    title = trimmed[2..].Trim();
                }
                continue;
            }

            var catMatch = CategoryRegex.Match(trimmed);
            if (catMatch.Success)
            {
                category = catMatch.Groups["cat"].Value.Trim();
                continue;
            }

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                var heading = trimmed[3..].Trim();
                if (heading.Equals("Câu mẫu", StringComparison.OrdinalIgnoreCase))
                {
                    section = "sample";
                }
                else if (heading.Equals("Thực hành", StringComparison.OrdinalIgnoreCase))
                {
                    section = "practice";
                }
                else
                {
                    section = "other";
                }
                continue;
            }

            if (section == "table")
            {
                if (TryParseTableRow(trimmed, out var entry))
                {
                    rawWords.Add(entry);
                }
            }
            else if (section == "sample")
            {
                if (trimmed.StartsWith('>'))
                {
                    var q = trimmed.Length > 1 ? trimmed[1..].Trim() : string.Empty;
                    if (!string.IsNullOrEmpty(q))
                    {
                        sampleQuoteLines.Add(q);
                    }
                }
            }
            else if (section == "practice")
            {
                if (trimmed.StartsWith('>'))
                {
                    var q = trimmed.Length > 1 ? trimmed[1..].Trim() : string.Empty;
                    if (!string.IsNullOrEmpty(q))
                    {
                        practiceQuoteLines.Add(q);
                    }
                }
                else if (!string.IsNullOrEmpty(trimmed))
                {
                    practiceBodyLines.Add(trimmed);
                }
            }
        }

        var normalizedWords = AssignStableIdsAndIndices(stageNumber, rawWords);
        SampleSentence? sample = sampleQuoteLines.Count >= 1
            ? new SampleSentence(sampleQuoteLines[0], sampleQuoteLines.Count >= 2 ? sampleQuoteLines[1] : string.Empty)
            : null;
        PracticePrompt? practice = (practiceBodyLines.Count > 0 || practiceQuoteLines.Count > 0)
            ? new PracticePrompt(string.Join(" ", practiceBodyLines), string.Join(" ", practiceQuoteLines))
            : null;

        return new StageDocument(stageNumber, title, category, normalizedWords, sample, practice);
    }

    public static List<VocabEntry> ParseBulkMarkdownTable(int stageNumber, string rawMarkdownTable)
    {
        var lines = (rawMarkdownTable ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var rawWords = new List<VocabEntry>();
        foreach (var rawLine in lines)
        {
            if (TryParseTableRow(rawLine.Trim(), out var entry))
            {
                rawWords.Add(entry);
            }
        }
        return AssignStableIdsAndIndices(stageNumber, rawWords);
    }

    public static List<VocabEntry> AssignStableIdsAndIndices(int stageNumber, IReadOnlyList<VocabEntry> words)
    {
        var seenCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var result = new List<VocabEntry>(words.Count);
        for (int i = 0; i < words.Count; i++)
        {
            var w = words[i];
            var baseId = BuildWordId(stageNumber, w.Term, 0, i + 1);
            seenCounts.TryGetValue(baseId, out var count);
            seenCounts[baseId] = count + 1;
            var id = count == 0 ? baseId : $"{baseId}-{count + 1}";

            result.Add(w with
            {
                Id = id,
                Index = i + 1,
                Term = CollapseSingleLine(w.Term),
                Ipa = CollapseSingleLine(w.Ipa),
                MeaningVi = CollapseSingleLine(w.MeaningVi),
                ExampleEn = CollapseSingleLine(w.ExampleEn),
                ExampleVi = CollapseSingleLine(w.ExampleVi),
            });
        }
        return result;
    }

    public static string Serialize(StageDocument stage)
    {
        var sb = new StringBuilder();
        var cleanTitle = CollapseSingleLine(stage.Title);
        var cleanCategory = string.IsNullOrWhiteSpace(stage.Category)
            ? DefaultCategoryFor(stage.StageNumber)
            : CollapseSingleLine(stage.Category);

        sb.AppendLine($"# Giai đoạn {stage.StageNumber:D2} — {cleanTitle}");
        sb.AppendLine($"<!-- category: {cleanCategory} -->");
        sb.AppendLine();
        sb.AppendLine("| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |");
        sb.AppendLine("| ---: | --- | --- | --- | --- |");

        var normalized = AssignStableIdsAndIndices(stage.StageNumber, stage.Words);
        foreach (var w in normalized)
        {
            var termCell = $"**{EscapeCell(w.Term)}**";
            var ipaCell = EscapeCell(w.Ipa);
            var meaningCell = EscapeCell(w.MeaningVi);
            var exEn = EscapeCell(w.ExampleEn);
            var exVi = EscapeCell(w.ExampleVi);
            var exampleCell = string.IsNullOrWhiteSpace(exVi)
                ? exEn
                : $"{exEn}<br> *{exVi}*";
            sb.AppendLine($"| {w.Index} | {termCell} | {ipaCell} | {meaningCell} | {exampleCell} |");
        }

        if (stage.Sample is not null &&
            (!string.IsNullOrWhiteSpace(stage.Sample.En) || !string.IsNullOrWhiteSpace(stage.Sample.Vi)))
        {
            sb.AppendLine();
            sb.AppendLine("## Câu mẫu");
            sb.AppendLine();
            sb.AppendLine($"> {CollapseSingleLine(stage.Sample.En)}");
            if (!string.IsNullOrWhiteSpace(stage.Sample.Vi))
            {
                sb.AppendLine(">");
                sb.AppendLine($"> {CollapseSingleLine(stage.Sample.Vi)}");
            }
        }

        if (stage.Practice is not null &&
            (!string.IsNullOrWhiteSpace(stage.Practice.InstructionVi) || !string.IsNullOrWhiteSpace(stage.Practice.PromptEn)))
        {
            sb.AppendLine();
            sb.AppendLine("## Thực hành");
            if (!string.IsNullOrWhiteSpace(stage.Practice.InstructionVi))
            {
                sb.AppendLine();
                sb.AppendLine(CollapseSingleLine(stage.Practice.InstructionVi));
            }
            if (!string.IsNullOrWhiteSpace(stage.Practice.PromptEn))
            {
                sb.AppendLine();
                sb.AppendLine($"> {CollapseSingleLine(stage.Practice.PromptEn)}");
            }
        }

        return sb.ToString().Replace("\r\n", "\n");
    }

    private static bool TryParseTableRow(string line, out VocabEntry entry)
    {
        entry = default!;
        if (!line.StartsWith('|') || !line.EndsWith('|'))
        {
            return false;
        }
        if (SeparatorRowRegex.IsMatch(line))
        {
            return false;
        }

        var cells = SplitTableRow(line);
        if (cells.Count < 4)
        {
            return false;
        }

        // Skip header row
        if (cells[0].Equals("#", StringComparison.OrdinalIgnoreCase) ||
            cells[0].Contains("Từ", StringComparison.OrdinalIgnoreCase) ||
            (cells.Count >= 2 && cells[1].Contains("Từ hoặc cụm từ", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        int offset = 0;
        int index = 0;
        if (cells.Count >= 5 && int.TryParse(cells[0], out var parsedIdx))
        {
            index = parsedIdx;
            offset = 1;
        }
        else if (cells.Count >= 5)
        {
            offset = 1;
        }

        var term = StripBold(UnescapeCell(cells[offset]));
        var ipa = UnescapeCell(cells[offset + 1]);
        var meaning = UnescapeCell(cells[offset + 2]);
        var rawExample = cells[offset + 3];

        if (string.IsNullOrWhiteSpace(term))
        {
            return false;
        }

        string exEn;
        string exVi = string.Empty;
        var brParts = BrSplitRegex.Split(rawExample, 2);
        if (brParts.Length == 2)
        {
            exEn = UnescapeCell(brParts[0].Trim());
            exVi = StripItalic(UnescapeCell(brParts[1].Trim()));
        }
        else
        {
            exEn = UnescapeCell(rawExample.Trim());
        }

        entry = new VocabEntry(string.Empty, index, term, ipa, meaning, exEn, exVi);
        return true;
    }

    private static List<string> SplitTableRow(string line)
    {
        // Trim outer leading and trailing pipe
        var inner = line[1..^1];
        var cells = new List<string>();
        var current = new StringBuilder();
        bool escaped = false;

        foreach (var ch in inner)
        {
            if (escaped)
            {
                current.Append('\\').Append(ch);
                escaped = false;
                continue;
            }
            if (ch == '\\')
            {
                escaped = true;
                continue;
            }
            if (ch == '|')
            {
                cells.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }
            current.Append(ch);
        }
        if (escaped)
        {
            current.Append('\\');
        }
        cells.Add(current.ToString().Trim());
        return cells;
    }

    private static string EscapeCell(string value)
    {
        var single = CollapseSingleLine(value);
        single = single.Replace(@"\", @"\\").Replace("|", @"\|");
        return BrSplitRegex.Replace(single, m => m.Value.Replace("<", "&#60;").Replace(">", "&#62;"));
    }

    private static string UnescapeCell(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var sb = new StringBuilder(value.Length);
        bool escaped = false;
        foreach (var ch in value)
        {
            if (escaped)
            {
                if (ch is '|' or '\\')
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append('\\').Append(ch);
                }
                escaped = false;
            }
            else if (ch == '\\')
            {
                escaped = true;
            }
            else
            {
                sb.Append(ch);
            }
        }
        if (escaped) sb.Append('\\');
        return sb.ToString().Replace("&#60;", "<").Replace("&#62;", ">").Trim();
    }

    private static string StripBold(string s)
    {
        s = s.Trim();
        if (s.Length >= 4 && s.StartsWith("**", StringComparison.Ordinal) && s.EndsWith("**", StringComparison.Ordinal))
        {
            return s[2..^2].Trim();
        }
        return s;
    }

    private static string StripItalic(string s)
    {
        s = s.Trim();
        if (s.Length >= 2 && s.StartsWith('*') && s.EndsWith('*'))
        {
            return s[1..^1].Trim();
        }
        return s;
    }

    private static string CollapseSingleLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var replaced = value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        return Regex.Replace(replaced, @"\s+", " ").Trim();
    }

    [GeneratedRegex(@"^#\s*(?:Giai\s+đoạn|Ngày)\s*\d+\s*[—–-]\s*(?<title>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex MyHeaderRegex();

    [GeneratedRegex(@"^<!--\s*category:\s*(?<cat>.+?)\s*-->$", RegexOptions.IgnoreCase)]
    private static partial Regex MyCategoryRegex();

    [GeneratedRegex(@"^\|\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)+\|$")]
    private static partial Regex MySeparatorRowRegex();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex MyBrSplitRegex();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex MyNonSlugRegex();

    [GeneratedRegex(@"-{2,}")]
    private static partial Regex MyMultiDashRegex();
}
