using System.Buffers.Binary;
using System.Net.WebSockets;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.Core.Services;

public interface IEdgeTtsSynthesizer
{
    Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct);
}

public sealed record AudioProgressEvent(
    int? StageNumber,
    string VoiceId,
    int Completed,
    int Total,
    int Generated,
    int Skipped,
    int Failed,
    bool IsDone,
    string? LastError);

public sealed record AudioBatchResult(
    int Total,
    int Skipped,
    int Generated,
    int Failed,
    List<string> FailedItems);

public sealed class EdgeTtsClient : IEdgeTtsSynthesizer
{
    private const string TrustedClientToken = "6A5AA1D4EAFF4E9FB37E23D68491D6F4";
    private const string SecMsGecVersion = "1-143.0.3650.75";
    private const long WinEpochSeconds = 11644473600L;
    private const string WssBaseUrl = "wss://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1";

    private long _clockSkewSeconds;

    public static string GenerateSecMsGec(DateTimeOffset utcNow)
    {
        long ticksSec = utcNow.ToUnixTimeSeconds() + WinEpochSeconds;
        ticksSec -= ticksSec % 300L;
        long ticks100Ns = ticksSec * 10_000_000L;
        var payload = $"{ticks100Ns}{TrustedClientToken}";
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    public static string BuildSsml(string text, string voiceId)
    {
        var safeVoice = AudioHash.ValidateVoiceId(voiceId);
        var escapedText = SecurityElement.Escape(AudioHash.NormalizeText(text)) ?? string.Empty;
        return $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'>" +
               $"<voice name='{safeVoice}'>" +
               $"<prosody pitch='+0Hz' rate='+0%' volume='+0%'>{escapedText}</prosody>" +
               $"</voice></speak>";
    }

    public async Task<byte[]> SynthesizeMp3Async(string text, string voiceId, CancellationToken ct)
    {
        var normalized = AudioHash.NormalizeText(text);
        if (string.IsNullOrEmpty(normalized))
        {
            return [];
        }

        var safeVoice = AudioHash.ValidateVoiceId(voiceId);
        Exception? lastException = null;

        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return await SynthesizeOnceAsync(normalized, safeVoice, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < 2)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(400 * (attempt + 1)), ct).ConfigureAwait(false);
                }
            }
        }

        throw lastException ?? new InvalidOperationException("Edge TTS synthesis failed.");
    }

    private async Task<byte[]> SynthesizeOnceAsync(string normalizedText, string safeVoice, CancellationToken ct)
    {
        var connectionId = Guid.NewGuid().ToString("N");
        var adjustedNow = DateTimeOffset.UtcNow.AddSeconds(Interlocked.Read(ref _clockSkewSeconds));
        var secMsGec = GenerateSecMsGec(adjustedNow);
        var uri = new Uri(
            $"{WssBaseUrl}?TrustedClientToken={TrustedClientToken}&ConnectionId={connectionId}&Sec-MS-GEC={secMsGec}&Sec-MS-GEC-Version={SecMsGecVersion}");

        using var ws = new ClientWebSocket();
        ws.Options.SetRequestHeader("Origin", "chrome-extension://jdiccldimpdaibmpdkjnbmckianbfold");
        ws.Options.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0");
        ws.Options.SetRequestHeader("Pragma", "no-cache");
        ws.Options.SetRequestHeader("Cache-Control", "no-cache");
        ws.Options.SetRequestHeader("Accept-Encoding", "gzip, deflate, br");
        ws.Options.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
        ws.Options.SetRequestHeader("Cookie", $"muid={Guid.NewGuid():N}");
        ws.Options.CollectHttpResponseDetails = true;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(20));

        try
        {
            await ws.ConnectAsync(uri, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (WebSocketException)
        {
            // Adjust clock skew if server returned a Date header (e.g., 403 due to local clock drift)
            if (ws.HttpResponseHeaders is not null &&
                ws.HttpResponseHeaders.TryGetValue("Date", out var dateValues))
            {
                var dateHeader = dateValues.FirstOrDefault();
                if (DateTimeOffset.TryParse(dateHeader, out var serverDate))
                {
                    var skew = (long)(serverDate.ToUniversalTime() - DateTimeOffset.UtcNow).TotalSeconds;
                    Interlocked.Exchange(ref _clockSkewSeconds, skew);
                }
            }
            throw;
        }

        var timestamp = adjustedNow.ToString("ddd MMM dd yyyy HH:mm:ss 'GMT+0000 (Coordinated Universal Time)'", System.Globalization.CultureInfo.InvariantCulture);
        var configMsg =
            $"X-Timestamp:{timestamp}\r\n" +
            $"Content-Type:application/json; charset=utf-8\r\n" +
            $"Path:speech.config\r\n\r\n" +
            "{\"context\":{\"synthesis\":{\"audio\":{\"metadataoptions\":{\"sentenceBoundaryEnabled\":\"false\",\"wordBoundaryEnabled\":\"false\"},\"outputFormat\":\"audio-24khz-48kbitrate-mono-mp3\"}}}}\r\n";

        await SendTextAsync(ws, configMsg, timeoutCts.Token).ConfigureAwait(false);

        var requestId = Guid.NewGuid().ToString("N");
        var ssml = BuildSsml(normalizedText, safeVoice);
        var ssmlMsg =
            $"X-RequestId:{requestId}\r\n" +
            $"Content-Type:application/ssml+xml\r\n" +
            $"X-Timestamp:{timestamp}Z\r\n" +
            $"Path:ssml\r\n\r\n" +
            ssml;

        await SendTextAsync(ws, ssmlMsg, timeoutCts.Token).ConfigureAwait(false);

        using var audioStream = new MemoryStream();
        var buffer = new byte[16 * 1024];

        while (ws.State == WebSocketState.Open)
        {
            using var msgBuffer = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await ws.ReceiveAsync(buffer, timeoutCts.Token).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
                msgBuffer.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            if (result.MessageType == WebSocketMessageType.Text)
            {
                var textMsg = Encoding.UTF8.GetString(msgBuffer.ToArray());
                if (textMsg.Contains("Path:turn.end", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }
            else if (result.MessageType == WebSocketMessageType.Binary)
            {
                var frame = msgBuffer.ToArray();
                if (frame.Length >= 2)
                {
                    int headerLen = BinaryPrimitives.ReadUInt16BigEndian(frame.AsSpan(0, 2));
                    int payloadOffset = 2 + headerLen;
                    if (payloadOffset < frame.Length)
                    {
                        var header = Encoding.UTF8.GetString(frame, 2, Math.Min(headerLen, frame.Length - 2));
                        if (header.Contains("Path:audio", StringComparison.OrdinalIgnoreCase))
                        {
                            audioStream.Write(frame, payloadOffset, frame.Length - payloadOffset);
                        }
                    }
                }
            }
        }

        if (ws.State == WebSocketState.Open)
        {
            try
            {
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                // Ignore close errors once audio is received
            }
        }

        var mp3Bytes = audioStream.ToArray();
        if (mp3Bytes.Length == 0)
        {
            throw new InvalidOperationException($"Edge TTS returned empty audio for '{normalizedText}'.");
        }

        return mp3Bytes;
    }

    private static Task SendTextAsync(ClientWebSocket ws, string message, CancellationToken ct)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        return ws.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
    }
}

public sealed class AudioBatchGenerator
{
    private readonly ProjectPathGuard _guard;
    private readonly IEdgeTtsSynthesizer _synthesizer;

    public AudioBatchGenerator(ProjectPathGuard guard, IEdgeTtsSynthesizer synthesizer)
    {
        _guard = guard;
        _synthesizer = synthesizer;
    }

    public async Task<AudioBatchResult> GenerateMissingAsync(
        IEnumerable<string> texts,
        string voiceId,
        int maxConcurrency,
        Action<AudioProgressEvent>? onProgress,
        CancellationToken ct,
        int? stageNumber = null)
    {
        var safeVoice = AudioHash.ValidateVoiceId(voiceId);
        var uniqueTexts = texts
            .Select(AudioHash.NormalizeText)
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        int total = uniqueTexts.Count;
        int completed = 0;
        int generated = 0;
        int skipped = 0;
        int failed = 0;
        var failedItems = new List<string>();
        string? lastError = null;
        var gate = new object();

        using var sem = new SemaphoreSlim(Math.Max(1, maxConcurrency));
        var tasks = uniqueTexts.Select(async text =>
        {
            var filePath = AudioHash.GetAudioFilePath(_guard, safeVoice, text);
            if (AudioHash.HasValidAudioFile(filePath))
            {
                AudioProgressEvent ev;
                lock (gate)
                {
                    skipped++;
                    completed++;
                    ev = new AudioProgressEvent(stageNumber, safeVoice, completed, total, generated, skipped, failed, false, lastError);
                }
                onProgress?.Invoke(ev);
                return;
            }

            await sem.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                var mp3 = await _synthesizer.SynthesizeMp3Async(text, safeVoice, ct).ConfigureAwait(false);
                if (mp3.Length == 0)
                {
                    throw new InvalidOperationException("Empty audio response.");
                }
                _guard.WriteAllBytesAtomic(filePath, mp3);

                AudioProgressEvent ev;
                lock (gate)
                {
                    generated++;
                    completed++;
                    ev = new AudioProgressEvent(stageNumber, safeVoice, completed, total, generated, skipped, failed, false, lastError);
                }
                onProgress?.Invoke(ev);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                AudioProgressEvent ev;
                lock (gate)
                {
                    failed++;
                    completed++;
                    failedItems.Add(text);
                    lastError = ex.Message;
                    ev = new AudioProgressEvent(stageNumber, safeVoice, completed, total, generated, skipped, failed, false, lastError);
                }
                onProgress?.Invoke(ev);
            }
            finally
            {
                sem.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);

        onProgress?.Invoke(new AudioProgressEvent(stageNumber, safeVoice, completed, total, generated, skipped, failed, true, lastError));
        return new AudioBatchResult(total, skipped, generated, failed, failedItems);
    }
}
