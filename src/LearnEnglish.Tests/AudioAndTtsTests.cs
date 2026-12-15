using System.Xml.Linq;
using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Xunit;

namespace LearnEnglish.Tests;

public class AudioAndTtsTests : IDisposable
{
    private readonly string _tempRoot;

    public AudioAndTtsTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_AudioTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void ComputeKey_SameNormalizedText_ReturnsDeterministic16Hex()
    {
        var k1 = AudioHash.ComputeKey("  Wake   up ");
        var k2 = AudioHash.ComputeKey("Wake up");
        Assert.Equal(16, k1.Length);
        Assert.Equal(k1, k2);
        Assert.Matches("^[0-9a-f]{16}$", k1);
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData(@"..\evil")]
    [InlineData("a/b")]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateVoiceId_RejectsTraversalOrInvalidNames(string badVoice)
    {
        Assert.Throws<UnauthorizedAccessException>(() => AudioHash.ValidateVoiceId(badVoice));
    }

    [Fact]
    public void ResolveExistingRelativeUrl_FallsBackToDefaultVoice_ThenNull()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var key = AudioHash.ComputeKey("wake up");
        var defaultFile = guard.ResolveInsideRoot("data", "audio", AudioHash.DefaultVoice, $"{key}.mp3");
        guard.WriteAllBytesAtomic(defaultFile, [0x49, 0x44, 0x33, 0x03]);

        // Missing in Aria -> falls back to default voice Andrew
        var fallbackUrl = AudioHash.ResolveExistingRelativeUrl(guard, "en-US-AriaNeural", "wake up");
        Assert.Equal($"https://audio.app.local/{AudioHash.DefaultVoice}/{key}.mp3", fallbackUrl);

        // Present in Aria -> prefers Aria
        var ariaFile = guard.ResolveInsideRoot("data", "audio", "en-US-AriaNeural", $"{key}.mp3");
        guard.WriteAllBytesAtomic(ariaFile, [0x49, 0x44, 0x33, 0x03]);
        var ariaUrl = AudioHash.ResolveExistingRelativeUrl(guard, "en-US-AriaNeural", "wake up");
        Assert.Equal($"https://audio.app.local/en-US-AriaNeural/{key}.mp3", ariaUrl);

        // Missing everywhere -> null
        Assert.Null(AudioHash.ResolveExistingRelativeUrl(guard, "en-US-AriaNeural", "nonexistent phrase"));
    }

    [Fact]
    public void GenerateSecMsGec_MatchesFormulaForFixedTimestamp()
    {
        var dt = DateTimeOffset.FromUnixTimeSeconds(1_700_000_123L);
        var token = EdgeTtsClient.GenerateSecMsGec(dt);
        Assert.Equal("0919602B5750900A-EC9DD394F23CB5635CF62A0E8E24136DCD32B26D10C543B10082E482D7516397", token);
        // Same 5-minute bucket produces identical token
        var sameBucket = DateTimeOffset.FromUnixTimeSeconds(1_700_000_199L);
        Assert.Equal(token, EdgeTtsClient.GenerateSecMsGec(sameBucket));
    }

    [Fact]
    public void BuildSsml_EscapesXmlSpecialCharacters()
    {
        var ssml = EdgeTtsClient.BuildSsml("R&D <10ms \"fast\" 'ok'", "en-US-AndrewNeural");
        var doc = XDocument.Parse(ssml);
        Assert.Equal("speak", doc.Root!.Name.LocalName);
        Assert.Contains("R&D <10ms \"fast\" 'ok'", doc.Root.Value);
    }

    [Fact]
    public async Task AudioBatchGenerator_SkipsExisting_HandlesPartialFailureWithoutOrphanTmpFiles()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var existingKey = AudioHash.ComputeKey("already cached");
        guard.WriteAllBytesAtomic(
            guard.ResolveInsideRoot("data", "audio", AudioHash.DefaultVoice, $"{existingKey}.mp3"),
            [0x49, 0x44, 0x33, 0x01]);

        var fake = new FakeSynthesizer(failOn: "boom");
        var generator = new AudioBatchGenerator(guard, fake);
        var events = new List<AudioProgressEvent>();

        var result = await generator.GenerateMissingAsync(
            ["already cached", "good word", "boom"],
            AudioHash.DefaultVoice,
            maxConcurrency: 2,
            onProgress: ev => { lock (events) events.Add(ev); },
            CancellationToken.None);

        Assert.Equal(3, result.Total);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(1, result.Generated);
        Assert.Equal(1, result.Failed);
        Assert.Contains("boom", result.FailedItems);
        Assert.NotNull(AudioHash.ResolveExistingRelativeUrl(guard, AudioHash.DefaultVoice, "good word"));
        Assert.Null(AudioHash.ResolveExistingRelativeUrl(guard, AudioHash.DefaultVoice, "boom"));
        Assert.Empty(Directory.GetFiles(guard.ResolveInsideRoot("data", "audio", AudioHash.DefaultVoice), "*.tmp"));
        Assert.NotEmpty(events);
    }

    private sealed class FakeSynthesizer(string failOn) : IEdgeTtsSynthesizer
    {
        public Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct)
        {
            if (text == failOn)
            {
                throw new HttpRequestException("Simulated network error");
            }
            return Task.FromResult(new byte[] { 0x49, 0x44, 0x33, 0x03, 0x00, 0x00 });
        }
    }
}
