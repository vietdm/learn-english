using System.Buffers.Binary;
using System.Net.WebSockets;
using System.Security;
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
    private const string ChromiumFullVersion = "143.0.3650.75";
    private const string SecMsGecVersion = "2-" + ChromiumFullVersion;
    private const long WinEpochSeconds = 11644473600L;
    private const string WssBaseUrl = "wss://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1";

    private long _clockSkewSeconds;

    public static string GenerateSecMsGec(DateTimeOffset utcNow)
    {
        long ticksSec = utcNow.ToUnixTimeSeconds() + WinEpochSeconds;
        ticksSec -= ticksSec % 300L;
        long ticks100Ns = ticksSec * 10_000_000L;
        var data = Encoding.ASCII.GetBytes($"{ticks100Ns}{TrustedClientToken}");
        return EdgeTtsDrmV2.ComputeToken(data);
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
        ws.Options.SetRequestHeader("Accept-Language", "en-US,en;q=0.9");
        ws.Options.SetRequestHeader("Cookie", $"muid={Guid.NewGuid():N};".ToUpperInvariant().Replace("MUID=", "muid="));
        ws.Options.CollectHttpResponseDetails = true;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(20));

        try
        {
            await ws.ConnectAsync(uri, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (WebSocketException)
        {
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

internal static class EdgeTtsDrmV2
{
    private static readonly uint[] Sha256Initial =
    [
        0x6A09E667, 0xBB67AE85, 0x3C6EF372, 0xA54FF53A,
        0x510E527F, 0x9B05688C, 0x1F83D9AB, 0x5BE0CD19
    ];

    private static readonly uint[] Sha256State =
    [
        0xFD9FBEA2, 0x91243CE7, 0xBE499094, 0xCD2E1E0A,
        0x6C006F49, 0x04BD35AB, 0xFEB0A7E4, 0x03EFFBD2
    ];

    private static readonly uint[] Sha256Schedule =
    [
        0xEB24BF9E, 0x1558691F, 0xA0C09EE2, 0x0CFA32BA,
        0xA622EE8C, 0xD1DD9491, 0xC0DD25A0, 0xF9E70AB6,
        0xF0C31573, 0x7058CE4E, 0x7188E606, 0x00E5AB33,
        0xD258B060, 0x72766564
    ];

    private static readonly uint[] Sha256RoundConstants =
    [
        0x428A2F98, 0x71374491, 0xB5C0FBCF, 0xE9B5DBA5, 0x3956C25B, 0x59F111F1, 0x923F82A4, 0xAB1C5ED5,
        0xD807AA98, 0x12835B01, 0x243185BE, 0x550C7DC3, 0x72BE5D74, 0x80DEB1FE, 0x9BDC06A7, 0xC19BF174,
        0xE49B69C1, 0xEFBE4786, 0x0FC19DC6, 0x240CA1CC, 0x2DE92C6F, 0x4A7484AA, 0x5CB0A9DC, 0x76F988DA,
        0x983E5152, 0xA831C66D, 0xB00327C8, 0xBF597FC7, 0xC6E00BF3, 0xD5A79147, 0x06CA6351, 0x14292967,
        0x27B70A85, 0x2E1B2138, 0x4D2C6DFC, 0x53380D13, 0x650A7354, 0x766A0ABB, 0x81C2C92E, 0x92722C85,
        0xA2BFE8A1, 0xA81A664B, 0xC24B8B70, 0xC76C51A3, 0xD192E819, 0xD6990624, 0xF40E3585, 0x106AA070,
        0x19A4C116, 0x1E376C08, 0x2748774C, 0x34B0BCB5, 0x391C0CB3, 0x4ED8AA4A, 0x5B9CCA4F, 0x682E6FF3,
        0x748F82EE, 0x78A5636F, 0x84C87814, 0x8CC70208, 0x90BEFFFA, 0xA4506CEB, 0xBEF9A3F7, 0xC67178F2
    ];

    private const uint Sha256Adjustment = 0xC9DC06A7;
    private const uint Sha256Sigma0Adjustment = 0x059C0B80;
    private const uint Sha256Sigma1Adjustment = 0x000B92C0;

    private static readonly (uint Coeff, uint Offset)[] Cs64Coefficients =
    [
        (0xE82E91B1, 0xB32700D0), (0x44DE24C6, 0x88DFF51D),
        (0x3BEB65BC, 0x29514038), (0xC89C5933, 0xB328CBDF),
        (0x8D1EC211, 0xD405B4D5), (0x314EF5D5, 0x26E55F3C),
        (0xE92491B1, 0x607801C6), (0xF0A5B9D5, 0x82B2C1FB),
        (0x06064CF3, 0xFA51A3DA), (0xDA79FA60, 0x207CC464),
        (0xBED20560, 0x3C3C74F3), (0x89F9C9F8, 0xD2D14B61),
        (0x35FA38C6, 0xBB04A2C1), (0xCB49E3C6, 0xC5626167)
    ];

    private const uint Cs64Factor = 0x82893933;
    private const uint Cs64Adjustment0 = 0xF2F90B1A;
    private const uint Cs64Adjustment1 = 0x0B1A0000;

    public static string ComputeToken(byte[] data)
    {
        var digest = ComputeSaltedSha256(data);
        var (w0, w1) = ComputeCs64(data, digest);
        Span<byte> cs64Bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt32LittleEndian(cs64Bytes[..4], w0);
        BinaryPrimitives.WriteUInt32LittleEndian(cs64Bytes[4..], w1);
        return $"{Convert.ToHexString(cs64Bytes)}-{Convert.ToHexString(digest)}";
    }

    private static uint Rol16(uint v) => (v << 16) | (v >> 16);
    private static uint Rotr(uint v, int n) => (v >> n) | (v << (32 - n));
    private static uint Sigma0(uint v) => Rotr(v, 7) ^ Rotr(v, 18) ^ (v >> 3);
    private static uint Sigma1(uint v) => Rotr(v, 17) ^ Rotr(v, 19) ^ (v >> 10);

    private static uint[] Sha256Rounds(uint[] state, uint[] words, int firstRound = 0)
    {
        unchecked
        {
            uint a = state[0], b = state[1], c = state[2], d = state[3];
            uint e = state[4], f = state[5], g = state[6], h = state[7];

            for (int i = firstRound; i < 64; i++)
            {
                uint k = (firstRound == 14 && i == 14) ? Sha256Adjustment : Sha256RoundConstants[i];
                uint s1 = Rotr(e, 6) ^ Rotr(e, 11) ^ Rotr(e, 25);
                uint ch = g ^ (e & (f ^ g));
                uint t1 = h + s1 + ch + k + words[i];
                uint s0 = Rotr(a, 2) ^ Rotr(a, 13) ^ Rotr(a, 22);
                uint maj = (a & b) | (c & (a | b));
                uint t2 = s0 + maj;

                h = g; g = f; f = e; e = d + t1;
                d = c; c = b; b = a; a = t1 + t2;
            }
            return [a, b, c, d, e, f, g, h];
        }
    }

    private static void ExpandSchedule(uint[] words, int firstWord = 16)
    {
        unchecked
        {
            for (int i = firstWord; i < 64; i++)
            {
                words[i] = Sigma1(words[i - 2]) + words[i - 7] + Sigma0(words[i - 15]) + words[i - 16];
            }
        }
    }

    private static uint[] Sha256Init(ReadOnlySpan<byte> prefix7)
    {
        unchecked
        {
            var words = new uint[64];
            words[14] = (uint)((prefix7[0] << 16) | (prefix7[1] << 8) | prefix7[2]);
            words[15] = BinaryPrimitives.ReadUInt32BigEndian(prefix7.Slice(3, 4));

            for (int i = 16; i < 30; i++)
            {
                uint val = Sha256Schedule[i - 16];
                if (i - 2 >= 14)
                {
                    val += (i == 16) ? (Sigma1(words[i - 2]) ^ Sha256Sigma1Adjustment) : Sigma1(words[i - 2]);
                }
                if (i - 7 >= 14)
                {
                    val += words[i - 7];
                }
                if (i - 15 >= 14)
                {
                    val += (i == 29) ? (Sigma0(words[i - 15]) ^ Sha256Sigma0Adjustment) : Sigma0(words[i - 15]);
                }
                words[i] = val;
            }

            words[30] = Sigma1(words[28]) + words[23] + Sigma0(words[15]) + words[14] + Sha256Adjustment - Sha256RoundConstants[14];
            ExpandSchedule(words, 31);

            var working = Sha256Rounds(Sha256State, words, 14);
            var res = new uint[8];
            for (int i = 0; i < 8; i++) res[i] = Sha256Initial[i] + working[i];
            return res;
        }
    }

    private static byte[] ComputeSaltedSha256(byte[] data)
    {
        unchecked
        {
            int length = 57 + data.Length;
            int tailLen = data.Length - 7;
            int zeroPad = ((55 - length) % 64 + 64) % 64;
            var padded = new byte[tailLen + 1 + zeroPad + 8];
            Buffer.BlockCopy(data, 7, padded, 0, tailLen);
            padded[tailLen] = 0x80;
            BinaryPrimitives.WriteUInt64BigEndian(padded.AsSpan(padded.Length - 8, 8), (ulong)length * 8UL);

            var state = Sha256Init(data.AsSpan(0, 7));
            var words = new uint[64];

            for (int offset = 0; offset < padded.Length; offset += 64)
            {
                for (int i = 0; i < 16; i++)
                {
                    words[i] = BinaryPrimitives.ReadUInt32BigEndian(padded.AsSpan(offset + i * 4, 4));
                }
                ExpandSchedule(words, 16);
                var working = Sha256Rounds(state, words, 0);
                for (int i = 0; i < 8; i++) state[i] += working[i];
            }

            var digest = new byte[32];
            for (int i = 0; i < 8; i++)
            {
                BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(i * 4, 4), state[i]);
            }
            return digest;
        }
    }

    private static List<uint> WordsLe4Even(byte[] data)
    {
        int pad = ((-data.Length) % 4 + 4) % 4;
        var buf = new byte[data.Length + pad];
        Buffer.BlockCopy(data, 0, buf, 0, data.Length);
        var words = new List<uint>(buf.Length / 4 + 1);
        for (int i = 0; i < buf.Length; i += 4)
        {
            words.Add(BinaryPrimitives.ReadUInt32LittleEndian(buf.AsSpan(i, 4)));
        }
        if (words.Count % 2 != 0) words.Add(0);
        return words;
    }

    private static (uint, uint) ComputeCs64(byte[] data, byte[] digest)
    {
        unchecked
        {
            uint keyA = BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(0, 4)) | 1u;
            uint keyB = BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(4, 4)) | 1u;
            uint f0 = keyA * Cs64Factor;
            uint f1 = keyB * Cs64Factor;

            var terms = new List<uint>(32);
            var offsets = new List<uint>(32);

            for (int i = 0; i < Cs64Coefficients.Length; i++)
            {
                terms.Add(Cs64Coefficients[i].Coeff * ((i % 2 == 0) ? f0 : f1));
                offsets.Add(Cs64Coefficients[i].Offset);
            }

            var prefixed = new byte[data.Length + 1];
            prefixed[0] = 0x00;
            Buffer.BlockCopy(data, 0, prefixed, 1, data.Length);

            var dataWords = WordsLe4Even(prefixed);
            for (int i = 0; i < dataWords.Count; i++)
            {
                uint w = dataWords[i];
                uint term = w * ((i % 2 == 0) ? keyA : keyB);
                uint off = Rol16(w) * ((i % 2 == 0) ? 0xEF0569FBu : 0xC31713DBu);
                if (i == 0)
                {
                    term += Cs64Adjustment0 * f0;
                    off += Cs64Adjustment1;
                }
                terms.Add(term);
                offsets.Add(off);
            }

            uint swapAcc = 0, swapLast = 0, state = 0, acc = 0;
            for (int i = 0; i < terms.Count; i += 2)
            {
                uint x = terms[i], y = terms[i + 1];
                uint t = Rol16(offsets[i] + x);
                uint q = t * 0x76F50F34u;
                swapAcc += Rol16(q) * 0xC3EFEA97u + q;

                t = Rol16(offsets[i + 1] + y);
                q = t * 0x1881CE3Cu;
                swapLast = Rol16(q) * 0x35BD1EC9u + q;
                swapAcc += swapLast;

                state = state * keyA + x;
                state = Rol16(state) * 0xCF98B111u;
                state = Rol16(state) * 0x87085B9Fu;
                state = Rol16(state) * 0x12CEB96Du;
                state = Rol16(state) * 0x257E1D83u;
                acc += state;

                t = state * keyB + y;
                t = Rol16(t) * 0xA27416F5u;
                t = Rol16(t) * 0xD38396FFu;
                state = Rol16(Rol16(t) * 0x7C932B89u) * 0xBFA49F69u;
                acc += state;
            }

            return (swapLast ^ state, swapAcc ^ acc);
        }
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
