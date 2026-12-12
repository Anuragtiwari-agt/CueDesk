using System.Diagnostics;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;
using Xunit;

namespace CueDesk.Tests;

public sealed class TeleprompterEngineTests
{
    private static TeleprompterEngine CreateConfiguredEngine(
        double speed = 50,
        int countdown = 2,
        int paragraphPauseMs = 0,
        int lineDelayMs = 0)
    {
        var engine = new TeleprompterEngine();
        engine.Configure(new ScrollSettings
        {
            ScrollMode = TeleprompterScrollMode.Automatic,
            ScrollSpeed = speed,
            CountdownSeconds = countdown,
            ParagraphPauseMs = paragraphPauseMs,
            LineDelayMs = lineDelayMs,
            SmoothScrolling = true
        });
        engine.UpdateLayout(
            [
                new BlockLayoutInfo(0, 60, 180, true),
                new BlockLayoutInfo(1, 200, 320, false),
                new BlockLayoutInfo(2, 340, 440, true),
                new BlockLayoutInfo(3, 460, 700, false)
            ],
            contentHeight: 900,
            viewportHeight: 300,
            estimatedLineHeight: 35);
        return engine;
    }

    [Fact]
    public void Start_WithCountdown_EntersCountdownThenScrolls()
    {
        var engine = CreateConfiguredEngine(speed: 100, countdown: 2);
        engine.Start();
        Assert.Equal(TeleprompterState.Countdown, engine.State);

        // Simulate 10 frames of 100ms (= 1.0s elapsed) -> still in countdown
        for (int i = 0; i < 10; i++)
            engine.Tick(TimeSpan.FromMilliseconds(100));
        Assert.Equal(TeleprompterState.Countdown, engine.State);
        Assert.Equal(0, engine.ScrollOffset);

        // Simulate 11 more frames of 100ms -> countdown finishes and scrolling begins
        for (int i = 0; i < 11; i++)
            engine.Tick(TimeSpan.FromMilliseconds(100));
        Assert.Equal(TeleprompterState.Scrolling, engine.State);

        engine.Tick(TimeSpan.FromMilliseconds(200));
        engine.Tick(TimeSpan.FromMilliseconds(200));
        Assert.True(engine.ScrollOffset > 35);
    }

    [Fact]
    public void PauseAndResume_PreservesOffsetAndState()
    {
        var engine = CreateConfiguredEngine(speed: 100, countdown: 0);
        engine.Start();
        engine.Tick(TimeSpan.FromSeconds(0.25));
        double beforePause = engine.ScrollOffset;
        Assert.True(beforePause > 0);

        engine.Pause();
        Assert.Equal(TeleprompterState.Paused, engine.State);
        engine.Tick(TimeSpan.FromSeconds(0.25));
        Assert.Equal(beforePause, engine.ScrollOffset);

        engine.Resume();
        Assert.Equal(TeleprompterState.Scrolling, engine.State);
        engine.Tick(TimeSpan.FromSeconds(0.25));
        Assert.True(engine.ScrollOffset > beforePause);
    }

    [Fact]
    public void Restart_ResetsOffsetToZero()
    {
        var engine = CreateConfiguredEngine(speed: 120, countdown: 0);
        engine.Start();
        engine.Tick(TimeSpan.FromSeconds(0.25));
        engine.Tick(TimeSpan.FromSeconds(0.25));
        Assert.True(engine.ScrollOffset > 0);

        engine.Restart();
        Assert.Equal(0, engine.ScrollOffset);
        Assert.Equal(TeleprompterState.Idle, engine.State);
    }

    [Fact]
    public void ParagraphPause_PausesWhenCrossingBlockBoundary()
    {
        var engine = CreateConfiguredEngine(speed: 200, countdown: 0, paragraphPauseMs: 500);
        engine.Start();

        // Advance until crossing from block 0 (100-180) into block 1 (200-320)
        for (int i = 0; i < 40 && engine.State == TeleprompterState.Scrolling; i++)
            engine.Tick(TimeSpan.FromMilliseconds(50));

        Assert.Equal(TeleprompterState.ParagraphPause, engine.State);

        engine.Tick(TimeSpan.FromMilliseconds(200));
        Assert.Equal(TeleprompterState.ParagraphPause, engine.State);

        engine.Tick(TimeSpan.FromMilliseconds(200));
        engine.Tick(TimeSpan.FromMilliseconds(150));
        Assert.Equal(TeleprompterState.Scrolling, engine.State);
    }

    [Fact]
    public void SectionNavigation_JumpsBetweenSectionHeaders()
    {
        var engine = CreateConfiguredEngine(countdown: 0);
        Assert.True(engine.JumpToNextSection());
        double sec2Offset = engine.ScrollOffset;
        Assert.True(sec2Offset > 150);

        Assert.True(engine.JumpToPreviousSection());
        Assert.True(engine.ScrollOffset < sec2Offset);
    }

    [Fact]
    public void ReadingTimeEstimator_EstimatesExpectedDuration()
    {
        var words = string.Join(' ', Enumerable.Repeat("word", 135));
        var estimate = ReadingTimeEstimator.Estimate(words, new ScrollSettings
        {
            ReadingSpeedWpm = 135,
            ParagraphPauseMs = 0
        });

        Assert.Equal(135, estimate.WordCount);
        Assert.InRange(estimate.EstimatedDuration.TotalSeconds, 59, 61);
        Assert.Equal("1m", estimate.FormattedDuration);
    }

    [Fact]
    public void Performance_FiveThousandWords_ParsesAndSimulates60FpsSmoothly()
    {
        var paragraph = string.Join(' ', Enumerable.Repeat("presentation", 50));
        var hugeScript = string.Join("\n\n", Enumerable.Range(1, 105).Select(i => $"# Section {i}\n{paragraph}"));

        var sw = Stopwatch.StartNew();
        var parsed = ScriptParser.Parse(hugeScript);
        Assert.True(parsed.WordCount > 5000);

        var blocks = parsed.Blocks.Select(b => new BlockLayoutInfo(b.Index, b.Index * 90.0, b.Index * 90.0 + 75.0, b.IsSectionHeader)).ToList();
        var engine = new TeleprompterEngine();
        engine.Configure(new ScrollSettings { ScrollSpeed = 50, CountdownSeconds = 0, ParagraphPauseMs = 0 });
        engine.UpdateLayout(blocks, parsed.Blocks.Count * 90.0, 400, 34);
        engine.Start();

        // Simulate 10 minutes (36,000 frames at 60 FPS)
        var dt = TimeSpan.FromMilliseconds(16.666);
        for (int i = 0; i < 36_000 && engine.State != TeleprompterState.Completed; i++)
            engine.Tick(dt);

        sw.Stop();
        Assert.Equal(TeleprompterState.Completed, engine.State);
        Assert.True(sw.ElapsedMilliseconds < 1500, $"5000+ word parse & simulation took {sw.ElapsedMilliseconds}ms");
    }

    [Fact]
    public void ReverseScrolling_ScrollsDownwardFromEndToZero()
    {
        var engine = new TeleprompterEngine();
        engine.Configure(new ScrollSettings
        {
            ScrollSpeed = 120,
            CountdownSeconds = 0,
            ParagraphPauseMs = 0,
            ReverseScrolling = true,
            ScrollEasing = TeleprompterScrollEasing.Linear
        });
        engine.UpdateLayout(
            [new BlockLayoutInfo(0, 50, 200, true, "Intro"), new BlockLayoutInfo(1, 220, 600, false, "Intro")],
            contentHeight: 800,
            viewportHeight: 300,
            estimatedLineHeight: 30);

        engine.Start();
        double startOffset = engine.ScrollOffset;
        Assert.True(startOffset > 200);

        for (int i = 0; i < 60 && engine.State != TeleprompterState.Completed; i++)
            engine.Tick(TimeSpan.FromMilliseconds(100));

        Assert.Equal(TeleprompterState.Completed, engine.State);
        Assert.Equal(0, engine.ScrollOffset);
    }

    [Fact]
    public void SectionPause_PausesAtSectionBoundaryAndTracksSectionTitle()
    {
        var engine = new TeleprompterEngine();
        engine.Configure(new ScrollSettings
        {
            ScrollSpeed = 200,
            CountdownSeconds = 0,
            ParagraphPauseMs = 0,
            SectionPauseMs = 600,
            PauseAtSectionBoundaries = true,
            ScrollEasing = TeleprompterScrollEasing.Linear
        });
        engine.UpdateLayout(
            [
                new BlockLayoutInfo(0, 60, 120, true, "Opening"),
                new BlockLayoutInfo(1, 140, 220, false, "Opening"),
                new BlockLayoutInfo(2, 240, 320, true, "Blockers"),
                new BlockLayoutInfo(3, 340, 600, false, "Blockers")
            ],
            contentHeight: 800,
            viewportHeight: 300,
            estimatedLineHeight: 32);

        engine.Start();
        for (int i = 0; i < 40 && engine.State == TeleprompterState.Scrolling; i++)
            engine.Tick(TimeSpan.FromMilliseconds(50));

        Assert.Equal(TeleprompterState.SectionPause, engine.State);
        Assert.Equal("Blockers", engine.ActiveSectionTitle);
    }

    [Fact]
    public void RapidCustomizationChanges_ReconfigureWithoutLag()
    {
        var engine = new TeleprompterEngine();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < 500; i++)
        {
            engine.Configure(new ScrollSettings
            {
                ScrollSpeed = 20 + (i % 150),
                ScrollAcceleration = (i % 10) * 0.1,
                ScrollEasing = (TeleprompterScrollEasing)(i % 3)
            }, 0.25 + (i % 4) * 0.05);
        }
        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds < 250, $"500 rapid reconfigurations took {sw.ElapsedMilliseconds}ms");
    }
}
