using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using LearnEnglish.Core.Storage;
using Xunit;

namespace LearnEnglish.Tests;

public class StageRepositoryTests : IDisposable
{
    private readonly string _tempRoot;

    public StageRepositoryTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "LearnEnglish_StageRepoTest_" + Guid.NewGuid().ToString("N"));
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
    public void SaveAndLoadAll_SortsNumericallyAndComputesNextStageNumber()
    {
        var repo = new StageRepository(new ProjectPathGuard(_tempRoot));
        repo.Save(new StageDocument(10, "Ten", "Đời sống", [new VocabEntry("", 1, "bus", "/bʌs/", "xe buýt", "Catch the bus.", "Bắt xe buýt.")], null, null));
        repo.Save(new StageDocument(2, "Two", "Đời sống", [new VocabEntry("", 1, "home", "/hoʊm/", "nhà", "Go home.", "Về nhà.")], null, null));

        var all = repo.LoadAll();
        Assert.Equal(2, all.Count);
        Assert.Equal(2, all[0].StageNumber);
        Assert.Equal(10, all[1].StageNumber);
        Assert.Equal(11, repo.GetNextStageNumber());
    }

    [Fact]
    public void Delete_RemovesStageInsideStagesDir()
    {
        var repo = new StageRepository(new ProjectPathGuard(_tempRoot));
        repo.Save(new StageDocument(3, "Three", "Đời sống", [new VocabEntry("", 1, "cat", "/kæt/", "mèo", "A cat.", "Con mèo.")], null, null));

        Assert.True(repo.Delete(3));
        Assert.Null(repo.Load(3));
        Assert.False(repo.Delete(3));
    }

    [Fact]
    public void RealProjectStages_Contains30StagesAnd600ValidWords()
    {
        var projectRoot = ProjectPathGuard.DiscoverProjectRoot(AppContext.BaseDirectory);
        var repo = new StageRepository(new ProjectPathGuard(projectRoot));
        var stages = repo.LoadAll();

        Assert.True(stages.Count >= 30, $"Expected at least 30 stages, found {stages.Count}");
        var first30 = stages.Where(s => s.StageNumber is >= 1 and <= 30).ToList();
        Assert.Equal(30, first30.Count);
        Assert.Equal(600, first30.Sum(s => s.Words.Count));
        Assert.All(first30, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Title));
            Assert.Equal(20, s.Words.Count);
            Assert.NotNull(s.Sample);
            Assert.NotNull(s.Practice);
            Assert.All(s.Words, w =>
            {
                Assert.False(string.IsNullOrWhiteSpace(w.Term));
                Assert.False(string.IsNullOrWhiteSpace(w.Ipa));
                Assert.False(string.IsNullOrWhiteSpace(w.MeaningVi));
                Assert.False(string.IsNullOrWhiteSpace(w.ExampleEn));
                Assert.False(string.IsNullOrWhiteSpace(w.ExampleVi));
            });
        });
    }
}
