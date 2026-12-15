using LearnEnglish.Core.Models;
using LearnEnglish.Core.Services;
using Xunit;

namespace LearnEnglish.Tests;

public class StageMarkdownCodecTests
{
    [Fact]
    public void Parse_Day01Format_ExtractsAllFields()
    {
        var md = """
            # Ngày 01 — Sinh hoạt buổi sáng

            [Ngày 02 →](day-02.md)

            | # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
            | ---: | --- | --- | --- | --- |
            | 1 | **wake up** | /weɪk ʌp/ | dậy, tỉnh giấc | I wake up at six.<br> *Tôi thức giấc lúc sáu giờ.* |
            | 2 | **get up** | /ɡɛt ʌp/ | ra khỏi giường | I get up when the alarm rings.<br> *Tôi ra khỏi giường khi chuông reo.* |

            ## Câu mẫu

            > I snoozed my alarm and got dressed in a hurry.
            >
            > Tôi bấm hoãn báo thức rồi vội mặc quần áo.

            ## Thực hành

            Kể lại các việc bạn thường làm từ khi thức dậy.

            > Describe your morning routine.
            """;

        var doc = StageMarkdownCodec.Parse(1, md);
        Assert.Equal(1, doc.StageNumber);
        Assert.Equal("Sinh hoạt buổi sáng", doc.Title);
        Assert.Equal("Đời sống", doc.Category);
        Assert.Equal(2, doc.Words.Count);
        Assert.Equal("s01-wake-up", doc.Words[0].Id);
        Assert.Equal("wake up", doc.Words[0].Term);
        Assert.Equal("/weɪk ʌp/", doc.Words[0].Ipa);
        Assert.Equal("dậy, tỉnh giấc", doc.Words[0].MeaningVi);
        Assert.Equal("I wake up at six.", doc.Words[0].ExampleEn);
        Assert.Equal("Tôi thức giấc lúc sáu giờ.", doc.Words[0].ExampleVi);
        Assert.NotNull(doc.Sample);
        Assert.Equal("I snoozed my alarm and got dressed in a hurry.", doc.Sample!.En);
        Assert.Equal("Tôi bấm hoãn báo thức rồi vội mặc quần áo.", doc.Sample.Vi);
        Assert.NotNull(doc.Practice);
        Assert.Equal("Kể lại các việc bạn thường làm từ khi thức dậy.", doc.Practice!.InstructionVi);
        Assert.Equal("Describe your morning routine.", doc.Practice.PromptEn);
    }

    [Fact]
    public void SerializeThenParse_PreservesPipesAndSpecialChars()
    {
        var stage = new StageDocument(
            31,
            "CLI & Pipes",
            "Công nghệ",
            [
                new VocabEntry("", 1, "pipe | redirect", "/paɪp/", "chuyển hướng A | B", "Use a | b.\nLine2", "Dùng a | b."),
                new VocabEntry("", 2, "star * glob", "/stɑɹ/", "ký tự * đại diện", "Match *.md files.", "Khớp tệp *.md.")
            ],
            new SampleSentence("Pipe A | B.", "Chuyển A | B."),
            new PracticePrompt("Thử dùng | trong câu.", "Describe a | b."));

        var md = StageMarkdownCodec.Serialize(stage);
        var parsed = StageMarkdownCodec.Parse(31, md);

        Assert.Equal("CLI & Pipes", parsed.Title);
        Assert.Equal("Công nghệ", parsed.Category);
        Assert.Equal(2, parsed.Words.Count);
        Assert.Equal("pipe | redirect", parsed.Words[0].Term);
        Assert.Equal("chuyển hướng A | B", parsed.Words[0].MeaningVi);
        Assert.Equal("Use a | b. Line2", parsed.Words[0].ExampleEn);
        Assert.Equal("Dùng a | b.", parsed.Words[0].ExampleVi);
        Assert.Equal("star * glob", parsed.Words[1].Term);
        Assert.Equal("Match *.md files.", parsed.Words[1].ExampleEn);
        Assert.Equal("Pipe A | B.", parsed.Sample!.En);
        Assert.Equal("Describe a | b.", parsed.Practice!.PromptEn);
    }

    [Fact]
    public void ParseBulkMarkdownTable_AcceptsPastedGeminiTable()
    {
        var table = """
            | # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
            | ---: | --- | --- | --- | --- |
            | 1 | **deploy** | /dɪˈplɔɪ/ | triển khai | We deploy daily.<br> *Chúng tôi triển khai hằng ngày.* |
            | 2 | **rollback** | /ˈroʊlˌbæk/ | hoàn tác bản phát hành | Trigger a rollback.<br> *Kích hoạt hoàn tác.* |
            """;

        var words = StageMarkdownCodec.ParseBulkMarkdownTable(31, table);
        Assert.Equal(2, words.Count);
        Assert.Equal("deploy", words[0].Term);
        Assert.Equal("We deploy daily.", words[0].ExampleEn);
        Assert.Equal("Chúng tôi triển khai hằng ngày.", words[0].ExampleVi);
        Assert.Equal("rollback", words[1].Term);
    }

    [Fact]
    public void BuildWordId_DeduplicatesIdenticalTermsInSameStage()
    {
        var md = """
            # Giai đoạn 32 — Duplicate check
            <!-- category: Tự thêm -->

            | # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
            | ---: | --- | --- | --- | --- |
            | 1 | **run** | /ɹʌn/ | chạy | I run fast.<br> *Tôi chạy nhanh.* |
            | 2 | **run** | /ɹʌn/ | chạy chương trình | Run the script.<br> *Chạy tập lệnh.* |
            """;
        var doc = StageMarkdownCodec.Parse(32, md);
        Assert.Equal("s32-run", doc.Words[0].Id);
        Assert.Equal("s32-run-2", doc.Words[1].Id);
    }

    [Fact]
    public void SerializeThenParse_PreservesLiteralBrAndLeadingAsterisksInExamples()
    {
        var stage = new StageDocument(
            33,
            "HTML & Markdown",
            "Công nghệ",
            [
                new VocabEntry("", 1, "line break", "/laɪn bɹeɪk/", "ngắt dòng", "Use <br> for a line break.", "*Lưu ý*: dùng <br> để xuống dòng.")
            ],
            null,
            null);

        var md1 = StageMarkdownCodec.Serialize(stage);
        var parsed1 = StageMarkdownCodec.Parse(33, md1);
        Assert.Equal("Use <br> for a line break.", parsed1.Words[0].ExampleEn);
        Assert.Equal("*Lưu ý*: dùng <br> để xuống dòng.", parsed1.Words[0].ExampleVi);

        // Second round-trip must not accumulate extra asterisks
        var md2 = StageMarkdownCodec.Serialize(parsed1);
        var parsed2 = StageMarkdownCodec.Parse(33, md2);
        Assert.Equal(parsed1.Words[0].ExampleVi, parsed2.Words[0].ExampleVi);
    }
}
