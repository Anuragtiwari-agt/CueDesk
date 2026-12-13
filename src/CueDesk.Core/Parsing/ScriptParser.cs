namespace CueDesk.Core.Parsing;

public enum ScriptBlockType
{
    Heading1,
    Heading2,
    Paragraph,
    BulletItem,
    NumberedItem
}

public sealed record ScriptInlineSpan(
    string Text,
    bool IsBold,
    bool IsHighlighted,
    bool IsItalic = false,
    bool IsUnderline = false,
    string? LinkUrl = null);

public sealed record ScriptBlock(
    int Index,
    ScriptBlockType BlockType,
    IReadOnlyList<ScriptInlineSpan> Spans,
    string PlainText,
    string? ListMarker = null,
    bool IsSectionHeader = false);

public sealed record ParsedScript(
    IReadOnlyList<ScriptBlock> Blocks,
    IReadOnlyList<int> SectionBlockIndices,
    int WordCount);

/// <summary>
/// Parses lightweight markup scripts into structured blocks and inline spans:
/// - `# Heading` / `## Subheading`
/// - `- Bullet` or `* Bullet`
/// - `1. Numbered`
/// - `**Bold**`
/// - `==Highlight==`
/// </summary>
public static class ScriptParser
{
    public static ParsedScript Parse(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return new ParsedScript([], [], 0);

        var blocks = new List<ScriptBlock>();
        var sectionIndices = new List<int>();
        var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        int blockIdx = 0;
        int totalWords = 0;

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var trimmed = line.TrimStart();
            ScriptBlockType type = ScriptBlockType.Paragraph;
            string body = trimmed;
            string? marker = null;
            bool isSection = false;

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                type = ScriptBlockType.Heading2;
                body = trimmed[3..].Trim();
                isSection = true;
            }
            else if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                type = ScriptBlockType.Heading1;
                body = trimmed[2..].Trim();
                isSection = true;
            }
            else if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                type = ScriptBlockType.BulletItem;
                body = trimmed[2..].Trim();
                marker = "•";
            }
            else if (TryParseNumberedPrefix(trimmed, out var numMarker, out var rest))
            {
                type = ScriptBlockType.NumberedItem;
                marker = numMarker;
                body = rest;
            }

            var spans = ParseInlineSpans(body);
            var plain = string.Concat(spans.Select(s => s.Text));
            totalWords += Models.ScriptDocument.CountWords(plain);

            if (isSection)
                sectionIndices.Add(blockIdx);

            blocks.Add(new ScriptBlock(blockIdx, type, spans, plain, marker, isSection));
            blockIdx++;
        }

        return new ParsedScript(blocks, sectionIndices, totalWords);
    }

    public static string BuildStandupTemplate() =>
        """
        # Yesterday: What I completed
        - Wrapped up the API authentication refactor and merged ==PR #418==.
        - Reviewed two teammate pull requests and resolved staging smoke test failures.

        # Today: What I am working on
        - Implementing the **dashboard telemetry summary** and unit test coverage.
        - Pairing with QA on the sprint release checklist at 2:00 PM.

        # Blockers: Problems or dependencies
        - Waiting on ==design sign-off== for the updated empty-state copy.

        # Additional updates
        - Performance profiling shows cold start dropped below **180 ms**.

        # Questions and discussion points
        - Should we cut the release branch today or after tomorrow's demo?
        """;

    public static string BuildSectionSnippet(string sectionHeading) =>
        $"\n# {sectionHeading}\n- \n";

    public static string BuildV2StandupTemplate() =>
        """
        # Yesterday
        - Completed core feature delivery and verified **integration checks**.

        # Today
        - Refining the ==presentation walkthrough== and live demo flow.

        # Blockers
        - None currently; tracking ==staging sign-off== before EOD.

        # Next Steps
        - Share summary notes with stakeholders after the call.
        """;

    private static bool TryParseNumberedPrefix(string line, out string marker, out string rest)
    {
        marker = string.Empty;
        rest = line;

        int dotIndex = line.IndexOf('.');
        if (dotIndex <= 0 || dotIndex > 4)
            return false;

        for (int i = 0; i < dotIndex; i++)
        {
            if (!char.IsDigit(line[i]))
                return false;
        }

        if (dotIndex + 1 >= line.Length || line[dotIndex + 1] != ' ')
            return false;

        marker = line[..(dotIndex + 1)];
        rest = line[(dotIndex + 2)..].TrimStart();
        return true;
    }

    public static IReadOnlyList<ScriptInlineSpan> ParseInlineSpans(string text)
    {
        if (string.IsNullOrEmpty(text))
            return [new ScriptInlineSpan(string.Empty, false, false)];

        var spans = new List<ScriptInlineSpan>();
        int i = 0;
        bool bold = false;
        bool italic = false;
        bool underline = false;
        bool highlight = false;
        var current = new System.Text.StringBuilder();

        void Flush()
        {
            if (current.Length > 0)
            {
                spans.Add(new ScriptInlineSpan(current.ToString(), bold, highlight, italic, underline));
                current.Clear();
            }
        }

        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                Flush();
                bold = !bold;
                i += 2;
                continue;
            }

            if (i + 1 < text.Length && text[i] == '_' && text[i + 1] == '_')
            {
                Flush();
                underline = !underline;
                i += 2;
                continue;
            }

            if (i + 1 < text.Length && text[i] == '=' && text[i + 1] == '=')
            {
                Flush();
                highlight = !highlight;
                i += 2;
                continue;
            }

            if (text[i] == '*' && (i + 1 >= text.Length || text[i + 1] != '*'))
            {
                Flush();
                italic = !italic;
                i += 1;
                continue;
            }

            // Markdown-style link: [label](url)
            if (text[i] == '[')
            {
                int closeBracket = text.IndexOf(']', i + 1);
                if (closeBracket > i + 1 && closeBracket + 1 < text.Length && text[closeBracket + 1] == '(')
                {
                    int closeParen = text.IndexOf(')', closeBracket + 2);
                    if (closeParen > closeBracket + 2)
                    {
                        Flush();
                        string label = text[(i + 1)..closeBracket];
                        string url = text[(closeBracket + 2)..closeParen];
                        spans.Add(new ScriptInlineSpan(label, bold, highlight, italic, IsUnderline: true, LinkUrl: url));
                        i = closeParen + 1;
                        continue;
                    }
                }
            }

            current.Append(text[i]);
            i++;
        }

        Flush();
        return spans.Count > 0 ? spans : [new ScriptInlineSpan(text, false, false)];
    }
}
