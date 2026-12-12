using CueDesk.Core.Models;
using CueDesk.Core.Parsing;

namespace CueDesk.Core.Engine;

public sealed record ReadingEstimate(
    int WordCount,
    int BlockCount,
    int SectionCount,
    TimeSpan EstimatedDuration)
{
    public string FormattedDuration
    {
        get
        {
            if (EstimatedDuration.TotalSeconds < 1)
                return "0s";
            if (EstimatedDuration.TotalMinutes < 1)
                return $"{(int)Math.Ceiling(EstimatedDuration.TotalSeconds)}s";
            int mins = (int)EstimatedDuration.TotalMinutes;
            int secs = EstimatedDuration.Seconds;
            return secs > 0 ? $"{mins}m {secs}s" : $"{mins}m";
        }
    }
}

/// <summary>
/// Estimates natural speaking duration from word count, WPM, and configured paragraph pauses.
/// </summary>
public static class ReadingTimeEstimator
{
    public static ReadingEstimate Estimate(string? content, ScrollSettings scrollSettings)
    {
        var parsed = ScriptParser.Parse(content);
        int words = parsed.WordCount;
        int blocks = parsed.Blocks.Count;
        int sections = parsed.SectionBlockIndices.Count;

        if (words == 0)
            return new ReadingEstimate(0, 0, 0, TimeSpan.Zero);

        double wpm = Math.Clamp(scrollSettings.ReadingSpeedWpm, 60, 320);
        double speakingSeconds = (words / wpm) * 60.0;
        double paragraphPauseSeconds = Math.Max(0, blocks - 1) * (scrollSettings.ParagraphPauseMs / 1000.0);
        double totalSeconds = speakingSeconds + paragraphPauseSeconds;

        return new ReadingEstimate(words, blocks, sections, TimeSpan.FromSeconds(totalSeconds));
    }
}
