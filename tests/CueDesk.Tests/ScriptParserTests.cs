using CueDesk.Core.Parsing;
using Xunit;

namespace CueDesk.Tests;

public sealed class ScriptParserTests
{
    [Fact]
    public void Parse_EmptyOrWhitespace_ReturnsEmptyScript()
    {
        var parsed = ScriptParser.Parse("   \r\n\t  ");
        Assert.Empty(parsed.Blocks);
        Assert.Empty(parsed.SectionBlockIndices);
        Assert.Equal(0, parsed.WordCount);
    }

    [Fact]
    public void Parse_StandupTemplate_IdentifiesSectionsBulletsAndInlineFormatting()
    {
        var template = ScriptParser.BuildStandupTemplate();
        var parsed = ScriptParser.Parse(template);

        Assert.True(parsed.Blocks.Count >= 10);
        Assert.Equal(5, parsed.SectionBlockIndices.Count);
        Assert.Contains(parsed.Blocks, b => b.BlockType == ScriptBlockType.Heading1 && b.PlainText.Contains("Yesterday"));
        Assert.Contains(parsed.Blocks, b => b.BlockType == ScriptBlockType.Heading1 && b.PlainText.Contains("Today"));
        Assert.Contains(parsed.Blocks, b => b.BlockType == ScriptBlockType.Heading1 && b.PlainText.Contains("Blockers"));
        Assert.Contains(parsed.Blocks, b => b.BlockType == ScriptBlockType.BulletItem && b.ListMarker == "•");
        Assert.Contains(parsed.Blocks, b => b.Spans.Any(s => s.IsHighlighted && s.Text == "PR #418"));
        Assert.Contains(parsed.Blocks, b => b.Spans.Any(s => s.IsBold && s.Text == "dashboard telemetry summary"));
    }

    [Fact]
    public void Parse_CustomUnstructuredTextAndNumberedLists_WorksWithoutStandupSections()
    {
        const string text = """
            ## Opening Remarks
            Hello team, **quick update** on ==Q4 goals==.
            1. First milestone shipped
            2. Second milestone in review
            """;

        var parsed = ScriptParser.Parse(text);
        Assert.Equal(4, parsed.Blocks.Count);
        Assert.Equal(ScriptBlockType.Heading2, parsed.Blocks[0].BlockType);
        Assert.Equal(ScriptBlockType.Paragraph, parsed.Blocks[1].BlockType);
        Assert.Equal(ScriptBlockType.NumberedItem, parsed.Blocks[2].BlockType);
        Assert.Equal("1.", parsed.Blocks[2].ListMarker);
        Assert.Equal("2.", parsed.Blocks[3].ListMarker);
        Assert.Single(parsed.SectionBlockIndices);
    }
}
