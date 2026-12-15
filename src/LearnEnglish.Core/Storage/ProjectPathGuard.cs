using System.Text;

namespace LearnEnglish.Core.Storage;

public sealed class ProjectPathGuard
{
    public string ProjectRoot { get; }
    private readonly string _rootWithSeparator;
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    public ProjectPathGuard(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
        {
            throw new ArgumentException("Project root cannot be empty.", nameof(projectRoot));
        }

        ProjectRoot = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _rootWithSeparator = ProjectRoot + Path.DirectorySeparatorChar;
    }

    public string EnsureInsideRoot(string candidatePath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath))
        {
            throw new UnauthorizedAccessException("Empty path is not allowed.");
        }

        var full = Path.GetFullPath(candidatePath);
        if (!full.Equals(ProjectRoot, PathComparison) && !full.StartsWith(_rootWithSeparator, PathComparison))
        {
            throw new UnauthorizedAccessException($"Path escapes project root: {candidatePath}");
        }

        return full;
    }

    public string ResolveInsideRoot(params string[] relativeSegments)
    {
        if (relativeSegments is null || relativeSegments.Length == 0)
        {
            return ProjectRoot;
        }

        foreach (var seg in relativeSegments)
        {
            if (string.IsNullOrWhiteSpace(seg))
            {
                throw new UnauthorizedAccessException("Path segment cannot be empty.");
            }
            if (Path.IsPathRooted(seg))
            {
                throw new UnauthorizedAccessException($"Rooted segment not allowed: {seg}");
            }
        }

        var combined = Path.Combine(new[] { ProjectRoot }.Concat(relativeSegments).ToArray());
        return EnsureInsideRoot(combined);
    }

    public void WriteAllTextAtomic(string pathInsideRoot, string content)
    {
        var target = ResolveTargetPath(pathInsideRoot);
        var dir = Path.GetDirectoryName(target)!;
        EnsureInsideRoot(dir);
        Directory.CreateDirectory(dir);

        var tempFile = Path.Combine(dir, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(tempFile, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempFile, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { /* best-effort cleanup */ }
            }
        }
    }

    public void WriteAllBytesAtomic(string pathInsideRoot, byte[] bytes)
    {
        var target = ResolveTargetPath(pathInsideRoot);
        var dir = Path.GetDirectoryName(target)!;
        EnsureInsideRoot(dir);
        Directory.CreateDirectory(dir);

        var tempFile = Path.Combine(dir, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(tempFile, bytes);
            File.Move(tempFile, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { /* best-effort cleanup */ }
            }
        }
    }

    public void DeleteFileSafe(string pathInsideRoot)
    {
        var target = ResolveTargetPath(pathInsideRoot);
        if (File.Exists(target))
        {
            File.Delete(target);
        }
    }

    private string ResolveTargetPath(string pathInsideRoot)
    {
        if (string.IsNullOrWhiteSpace(pathInsideRoot))
        {
            throw new UnauthorizedAccessException("Target path cannot be empty.");
        }

        var candidate = Path.IsPathRooted(pathInsideRoot)
            ? pathInsideRoot
            : Path.Combine(ProjectRoot, pathInsideRoot);
        return EnsureInsideRoot(candidate);
    }

    public static string DiscoverProjectRoot(string startDirectory)
    {
        var current = new DirectoryInfo(Path.GetFullPath(startDirectory));
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "data")) ||
                File.Exists(Path.Combine(current.FullName, "LearnEnglish.sln")))
            {
                return Path.GetFullPath(current.FullName);
            }
            current = current.Parent;
        }

        return Path.GetFullPath(startDirectory);
    }
}
