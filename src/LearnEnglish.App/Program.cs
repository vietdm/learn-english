using System.Runtime.InteropServices;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;

namespace LearnEnglish.App;

internal static class Program
{
    private const string SingleInstanceMutexName = @"Local\LearnEnglish_SingleInstance_Mutex";
    private const string ShowWindowEventName = @"Local\LearnEnglish_ShowWindow_Event";

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);
    private const int AttachParentProcess = -1;

    [STAThread]
    private static int Main(string[] args)
    {
        var projectRoot = ProjectPathGuard.DiscoverProjectRoot(AppContext.BaseDirectory);
        var guard = new ProjectPathGuard(projectRoot);

        if (args.Any(a => a.Equals("--generate-audio", StringComparison.OrdinalIgnoreCase)))
        {
            AttachConsole(AttachParentProcess);
            return RunGenerateAudioCli(guard, args).GetAwaiter().GetResult();
        }

        using var mutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);

        if (!createdNew)
        {
            // Another instance is already running (possibly minimized in tray) — bring it to front
            showEvent.Set();
            return 0;
        }

        var startMinimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        ApplicationConfiguration.Initialize();
        using var form = new MainForm(guard, startMinimized, showEvent);
        Application.Run(form);
        return 0;
    }

    private static async Task<int> RunGenerateAudioCli(ProjectPathGuard guard, string[] args)
    {
        int? onlyStage = null;
        string voice = AudioHash.DefaultVoice;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--stage", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && int.TryParse(args[i + 1], out var s))
            {
                onlyStage = s;
                i++;
            }
            else if (args[i].Equals("--voice", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                voice = AudioHash.ValidateVoiceId(args[i + 1]);
                i++;
            }
        }

        var repo = new StageRepository(guard);
        var stages = repo.LoadAll();
        if (onlyStage.HasValue)
        {
            stages = stages.Where(s => s.StageNumber == onlyStage.Value).ToList();
        }

        var texts = stages.SelectMany(AudioHash.CollectStageAudioTexts).Distinct(StringComparer.Ordinal).ToList();
        Console.WriteLine($"[LearnEnglish] ProjectRoot: {guard.ProjectRoot}");
        Console.WriteLine($"[LearnEnglish] Voice: {voice} | Stages: {stages.Count} | Unique audio clips: {texts.Count}");

        var client = new EdgeTtsClient();
        var generator = new AudioBatchGenerator(guard, client);
        int lastPrinted = 0;

        var result = await generator.GenerateMissingAsync(
            texts,
            voice,
            maxConcurrency: 4,
            onProgress: ev =>
            {
                if (ev.IsDone || ev.Completed - lastPrinted >= 25 || ev.Completed == ev.Total)
                {
                    lastPrinted = ev.Completed;
                    Console.WriteLine($"  Progress: {ev.Completed}/{ev.Total} (generated={ev.Generated}, skipped={ev.Skipped}, failed={ev.Failed})");
                }
            },
            ct: CancellationToken.None);

        Console.WriteLine($"[LearnEnglish] Done: total={result.Total}, generated={result.Generated}, skipped={result.Skipped}, failed={result.Failed}");
        if (result.Failed > 0)
        {
            foreach (var item in result.FailedItems.Take(10))
            {
                Console.Error.WriteLine($"  FAILED: {item}");
            }
            return 1;
        }
        return 0;
    }
}
