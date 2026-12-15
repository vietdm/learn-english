using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.Core.Services;

public static partial class AudioHash
{
    public const string DefaultVoice = "en-US-AndrewNeural";

    public static readonly IReadOnlyList<(string Id, string Label)> AvailableVoices =
    [
        ("en-US-AndrewNeural", "Andrew (Anh–Mỹ, Nam — Mặc định)"),
        ("en-US-AriaNeural", "Aria (Anh–Mỹ, Nữ)"),
        ("en-US-GuyNeural", "Guy (Anh–Mỹ, Nam)"),
        ("en-US-JennyNeural", "Jenny (Anh–Mỹ, Nữ)")
    ];

    public static string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        return MultiSpaceRegex().Replace(text.Trim(), " ");
    }

    public static string ComputeKey(string text)
    {
        var normalized = NormalizeText(text);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }

    public static string ValidateVoiceId(string? voiceId)
    {
        if (string.IsNullOrWhiteSpace(voiceId) || !VoiceIdRegex().IsMatch(voiceId.Trim()))
        {
            throw new UnauthorizedAccessException($"Invalid voice identifier: '{voiceId}'");
        }
        return voiceId.Trim();
    }

    public static string GetAudioFilePath(ProjectPathGuard guard, string voiceId, string text)
    {
        var safeVoice = ValidateVoiceId(voiceId);
        var key = ComputeKey(text);
        return guard.ResolveInsideRoot("data", "audio", safeVoice, $"{key}.mp3");
    }

    public static bool HasValidAudioFile(string filePath)
    {
        if (!File.Exists(filePath)) return false;
        var info = new FileInfo(filePath);
        return info.Length > 0;
    }

    public static string? ResolveExistingRelativeUrl(ProjectPathGuard guard, string voiceId, string? text)
    {
        var normalized = NormalizeText(text);
        if (string.IsNullOrEmpty(normalized)) return null;

        var safeVoice = ValidateVoiceId(voiceId);
        var key = ComputeKey(normalized);

        var primaryPath = guard.ResolveInsideRoot("data", "audio", safeVoice, $"{key}.mp3");
        if (HasValidAudioFile(primaryPath))
        {
            return $"https://audio.app.local/{safeVoice}/{key}.mp3";
        }

        if (!safeVoice.Equals(DefaultVoice, StringComparison.OrdinalIgnoreCase))
        {
            var defaultPath = guard.ResolveInsideRoot("data", "audio", DefaultVoice, $"{key}.mp3");
            if (HasValidAudioFile(defaultPath))
            {
                return $"https://audio.app.local/{DefaultVoice}/{key}.mp3";
            }
        }

        return null;
    }

    public static IReadOnlyList<string> CollectStageAudioTexts(StageDocument stage)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<string>();

        void Add(string? text)
        {
            var norm = NormalizeText(text);
            if (!string.IsNullOrEmpty(norm) && set.Add(norm))
            {
                list.Add(norm);
            }
        }

        foreach (var w in stage.Words)
        {
            Add(w.Term);
            Add(w.ExampleEn);
        }

        if (stage.Sample is not null)
        {
            Add(stage.Sample.En);
        }

        return list;
    }

    public static (int Ready, int Total) CountStageAudioReadiness(ProjectPathGuard guard, string voiceId, StageDocument stage)
    {
        var safeVoice = ValidateVoiceId(voiceId);
        var texts = CollectStageAudioTexts(stage);
        int ready = 0;
        foreach (var t in texts)
        {
            var path = GetAudioFilePath(guard, safeVoice, t);
            if (HasValidAudioFile(path))
            {
                ready++;
            }
        }
        return (ready, texts.Count);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"^[A-Za-z0-9-]+$")]
    private static partial Regex VoiceIdRegex();
}
