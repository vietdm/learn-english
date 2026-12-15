using LearnEnglish.Core.Storage;
using Xunit;

namespace LearnEnglish.Tests;

public class ProjectPathGuardTests : IDisposable
{
    private readonly string _tempRoot;

    public ProjectPathGuardTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_GuardTest_" + Guid.NewGuid().ToString("N"));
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
    public void ResolveInsideRoot_RejectsSiblingPrefixTrick()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var siblingPath = _tempRoot + "Evil" + Path.DirectorySeparatorChar + "hack.txt";
        Assert.Throws<UnauthorizedAccessException>(() => guard.EnsureInsideRoot(siblingPath));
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
    public void WriteAllBytesAtomic_WritesExactBytesAndLeavesNoTempFile()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var target = guard.ResolveInsideRoot("data", "audio", "test.mp3");
        var data = new byte[] { 0x49, 0x44, 0x33, 0x04 };
        guard.WriteAllBytesAtomic(target, data);
        Assert.Equal(data, File.ReadAllBytes(target));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(target)!, "*.tmp"));
    }

    [Fact]
    public void DeleteFileSafe_DeletesInsideRoot_ThrowsOutsideRoot()
    {
        var guard = new ProjectPathGuard(_tempRoot);
        var inside = guard.ResolveInsideRoot("data", "temp.txt");
        guard.WriteAllTextAtomic(inside, "hello");
        guard.DeleteFileSafe(inside);
        Assert.False(File.Exists(inside));

        var outside = Path.GetFullPath(Path.Combine(_tempRoot, "..", "should_not_delete.txt"));
        Assert.Throws<UnauthorizedAccessException>(() => guard.DeleteFileSafe(outside));
    }

    [Fact]
    public void DiscoverProjectRoot_WalksUpToFolderWithDataDir()
    {
        var nested = Path.Combine(_tempRoot, "app", "sub");
        Directory.CreateDirectory(nested);
        Directory.CreateDirectory(Path.Combine(_tempRoot, "data"));

        var found = ProjectPathGuard.DiscoverProjectRoot(nested);
        Assert.Equal(Path.GetFullPath(_tempRoot), found);
    }
}
