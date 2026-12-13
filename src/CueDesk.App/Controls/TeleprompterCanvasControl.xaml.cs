using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CueDesk.Core.Engine;
using CueDesk.Core.Models;
using CueDesk.Core.Parsing;

namespace CueDesk.App.Controls;

public partial class TeleprompterCanvasControl : System.Windows.Controls.UserControl
{
    private readonly List<Border> _blockContainers = [];
    private readonly List<TextBlock> _blockTextBlocks = [];
    private TeleprompterEngine? _engine;
    private ParsedScript? _parsedScript;
    private AppearanceSettings _appearance = new();
    private ScrollSettings _scrollSettings = new();
    private TimeSpan _totalEstimatedDuration = TimeSpan.Zero;
    private int _highlightedBlockIndex = -1;
    private int _highlightedSentenceBlock = -1;
    private int _highlightedSentenceIdx = -1;
    private bool _boundsDirty;
    private bool _isCompactPreview;

    public event Action<double>? ManualScrollRequested;

    public TeleprompterCanvasControl()
    {
        InitializeComponent();
        SizeChanged += (_, _) => ScheduleLayoutSync();
    }

    public void AttachEngine(TeleprompterEngine engine)
    {
        if (_engine is not null)
        {
            _engine.OffsetChanged -= OnEngineOffsetChanged;
            _engine.StateChanged -= OnEngineStateChanged;
        }

        _engine = engine;
        _engine.OffsetChanged += OnEngineOffsetChanged;
        _engine.StateChanged += OnEngineStateChanged;
        SyncScrollAndState();
    }

    public void RenderScript(
        string? content,
        AppearanceSettings appearance,
        ScrollSettings? scrollSettings = null,
        bool isCompactPreview = false)
    {
        _appearance = appearance.DeepClone();
        _appearance.ValidateAndClamp();
        _scrollSettings = (scrollSettings ?? _scrollSettings).DeepClone();
        _scrollSettings.ValidateAndClamp();
        _isCompactPreview = isCompactPreview;

        _parsedScript = ScriptParser.Parse(content);
        _totalEstimatedDuration = ReadingTimeEstimator.Estimate(content, _scrollSettings).EstimatedDuration;

        ApplyFrameVisuals();
        RebuildBlocks();
        ScheduleLayoutSync();
    }

    public void ApplyAppearanceOnly(AppearanceSettings appearance, ScrollSettings? scrollSettings = null, bool isCompactPreview = false)
    {
        _appearance = appearance.DeepClone();
        _appearance.ValidateAndClamp();
        if (scrollSettings is not null)
        {
            _scrollSettings = scrollSettings.DeepClone();
            _scrollSettings.ValidateAndClamp();
        }
        _isCompactPreview = isCompactPreview;

        ApplyFrameVisuals();
        RebuildBlocks();
        ScheduleLayoutSync();
    }

    public void UpdateCountdown(bool visible, int secondsLeft)
    {
        CountdownOverlay.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (visible)
            CountdownDigitsText.Text = Math.Max(1, secondsLeft).ToString();
    }

    private void ApplyFrameVisuals()
    {
        var bg1 = ParseColor(_appearance.BackgroundColorHex, System.Windows.Media.Color.FromRgb(17, 20, 27));
        var bg2 = ParseColor(_appearance.BackgroundGradientEndHex, System.Windows.Media.Color.FromRgb(26, 34, 51));
        double bgOp = _appearance.BackgroundOpacity;
        byte alpha = (byte)Math.Clamp(Math.Round(bgOp * 255), 12, 255);

        BackgroundImageLayer.Visibility = Visibility.Collapsed;
        BackgroundImageLayer.Source = null;

        switch (_appearance.BackgroundMode)
        {
            case TeleprompterBackgroundMode.Gradient:
                BackgroundFillLayer.Background = new LinearGradientBrush(
                    System.Windows.Media.Color.FromArgb(alpha, bg1.R, bg1.G, bg1.B),
                    System.Windows.Media.Color.FromArgb(alpha, bg2.R, bg2.G, bg2.B),
                    _appearance.BackgroundGradientAngle);
                break;

            case TeleprompterBackgroundMode.Image when !string.IsNullOrWhiteSpace(_appearance.BackgroundImagePath) && File.Exists(_appearance.BackgroundImagePath):
                try
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(_appearance.BackgroundImagePath, UriKind.Absolute);
                    bi.EndInit();
                    bi.Freeze();
                    BackgroundImageLayer.Source = bi;
                    BackgroundImageLayer.Visibility = Visibility.Visible;
                    byte overlayAlpha = (byte)Math.Clamp(Math.Round((1.0 - bgOp * 0.65) * 230), 40, 235);
                    BackgroundFillLayer.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(overlayAlpha, bg1.R, bg1.G, bg1.B));
                }
                catch
                {
                    BackgroundFillLayer.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, bg1.R, bg1.G, bg1.B));
                }
                break;

            case TeleprompterBackgroundMode.Transparent:
                byte transAlpha = (byte)Math.Clamp(Math.Round(bgOp * 255), 14, 245);
                BackgroundFillLayer.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(transAlpha, bg1.R, bg1.G, bg1.B));
                break;

            default: // Solid
                BackgroundFillLayer.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, bg1.R, bg1.G, bg1.B));
                break;
        }

        FrameBorder.Background = System.Windows.Media.Brushes.Transparent;
        FrameBorder.CornerRadius = new CornerRadius(_appearance.CornerRadius);

        if (_appearance.ShowBorder && _appearance.BorderThickness > 0)
        {
            var borderColor = ParseColor(_appearance.BorderColorHex, System.Windows.Media.Color.FromRgb(42, 51, 68));
            FrameBorder.BorderBrush = new SolidColorBrush(borderColor);
            FrameBorder.BorderThickness = new Thickness(_appearance.BorderThickness);
        }
        else
        {
            FrameBorder.BorderThickness = new Thickness(0);
        }

        // Keep text opacity independent of background transparency
        Scroller.Opacity = _appearance.TextOpacity;

        var accent = ParseColor(_appearance.HighlightColorHex, System.Windows.Media.Color.FromRgb(56, 189, 248));
        var focus = ParseColor(_appearance.SentenceFocusColorHex, System.Windows.Media.Color.FromRgb(37, 99, 235));
        ReadingGuideBand.Background = new SolidColorBrush(accent);
        ReadingGuideBand.Visibility = _appearance.ShowReadingGuide ? Visibility.Visible : Visibility.Collapsed;

        CurrentLineHighlightBand.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(36, focus.R, focus.G, focus.B));
        CurrentLineHighlightBand.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(80, accent.R, accent.G, accent.B));
        CurrentLineHighlightBand.BorderThickness = new Thickness(1);
        CurrentLineHighlightBand.Visibility = _appearance.HighlightCurrentLine ? Visibility.Visible : Visibility.Collapsed;

        ProgressFill.Background = new SolidColorBrush(accent);
        ProgressTrack.Visibility = _appearance.ShowProgressIndicator ? Visibility.Visible : Visibility.Collapsed;

        // Reading Focus Area top/bottom fade masks
        if (_appearance.ReadingFocusArea == ReadingFocusAreaMode.FullViewport)
        {
            TopFocusMask.Visibility = Visibility.Collapsed;
            BottomFocusMask.Visibility = Visibility.Collapsed;
        }
        else
        {
            byte maskStrength = _appearance.ReadingFocusArea == ReadingFocusAreaMode.CompactFocus ? (byte)220 : (byte)155;
            double maskH = _appearance.ReadingFocusArea == ReadingFocusAreaMode.CompactFocus ? 105 : 68;
            TopFocusMask.Height = maskH;
            BottomFocusMask.Height = maskH + 12;
            TopFocusMask.Visibility = Visibility.Visible;
            BottomFocusMask.Visibility = Visibility.Visible;
            TopFocusMask.Background = new LinearGradientBrush(
                System.Windows.Media.Color.FromArgb(maskStrength, bg1.R, bg1.G, bg1.B),
                System.Windows.Media.Color.FromArgb(0, bg1.R, bg1.G, bg1.B),
                90);
            BottomFocusMask.Background = new LinearGradientBrush(
                System.Windows.Media.Color.FromArgb(0, bg1.R, bg1.G, bg1.B),
                System.Windows.Media.Color.FromArgb(maskStrength, bg1.R, bg1.G, bg1.B),
                90);
        }
    }

    private void RebuildBlocks()
    {
        BlocksPanel.Children.Clear();
        _blockContainers.Clear();
        _blockTextBlocks.Clear();

        if (_parsedScript is null || _parsedScript.Blocks.Count == 0)
        {
            EmptyPlaceholder.Visibility = Visibility.Visible;
            return;
        }

        EmptyPlaceholder.Visibility = Visibility.Collapsed;

        double baseFontSize = _isCompactPreview
            ? Math.Clamp(_appearance.FontSize * 0.72, 12, 42)
            : _appearance.FontSize;

        var fontFamily = new System.Windows.Media.FontFamily(_appearance.FontFamily);
        var baseWeight = _appearance.IsBold ? FontWeights.Bold : MapFontWeight(_appearance.FontWeight);
        var baseStyle = _appearance.IsItalic ? FontStyles.Italic : FontStyles.Normal;

        var textBrush = new SolidColorBrush(ParseColor(_appearance.TextColorHex, Colors.White));
        var secondaryBrush = new SolidColorBrush(ParseColor(_appearance.SecondaryTextColorHex, System.Windows.Media.Color.FromRgb(148, 163, 184)));
        var highlightBrush = new SolidColorBrush(ParseColor(_appearance.HighlightColorHex, System.Windows.Media.Color.FromRgb(56, 189, 248)));
        var alignment = MapAlignment(_appearance.TextAlignment);

        BlocksPanel.MaxWidth = _appearance.MaxTextWidth;
        double hPad = _isCompactPreview ? Math.Min(24, _appearance.PaddingHorizontal) : _appearance.PaddingHorizontal;
        double vPadTop = Math.Max(_appearance.PaddingVertical, ActualHeight * _appearance.ReadingGuidePosition);
        double vPadBottom = Math.Max(140, ActualHeight * 0.65);
        BlocksPanel.Margin = new Thickness(hPad, vPadTop, hPad, vPadBottom);

        foreach (var block in _parsedScript.Blocks)
        {
            bool isHeading = block.BlockType is ScriptBlockType.Heading1 or ScriptBlockType.Heading2;

            if (isHeading && _appearance.SectionSeparators && block.Index > 0)
            {
                BlocksPanel.Children.Add(new Border
                {
                    Height = 1,
                    Margin = new Thickness(8, 6, 8, 12),
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 148, 163, 184))
                });
            }

            double blockFontSize = block.BlockType switch
            {
                ScriptBlockType.Heading1 => baseFontSize * (_appearance.SectionHeadingEmphasis ? 1.26 : 1.08),
                ScriptBlockType.Heading2 => baseFontSize * (_appearance.SectionHeadingEmphasis ? 1.14 : 1.04),
                _ => baseFontSize
            };

            var tb = new TextBlock
            {
                FontFamily = fontFamily,
                FontStyle = baseStyle,
                FontWeight = isHeading && _appearance.SectionHeadingEmphasis
                    ? (block.BlockType == ScriptBlockType.Heading1 ? FontWeights.Bold : FontWeights.SemiBold)
                    : baseWeight,
                FontSize = blockFontSize,
                Foreground = isHeading && _appearance.SectionHeadingEmphasis ? highlightBrush : textBrush,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = alignment,
                LineHeight = blockFontSize * _appearance.LineSpacing,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight
            };

            PopulateBlockInlines(tb, block, activeSentenceIndex: -1, textBrush, secondaryBrush, highlightBrush, isDimmed: false);

            var container = new Border
            {
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 0, _appearance.ParagraphSpacing),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(3, 0, 0, 0),
                BorderBrush = System.Windows.Media.Brushes.Transparent,
                Background = System.Windows.Media.Brushes.Transparent,
                Child = tb,
                Tag = block
            };

            BlocksPanel.Children.Add(container);
            _blockContainers.Add(container);
            _blockTextBlocks.Add(tb);
        }

        _highlightedBlockIndex = -1;
        _highlightedSentenceBlock = -1;
        _highlightedSentenceIdx = -1;
        _boundsDirty = true;
    }

    public bool ShowBrandBadge
    {
        get => PreviewBrandBadge.Visibility == Visibility.Visible;
        set => PreviewBrandBadge.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PopulateBlockInlines(
        TextBlock tb,
        ScriptBlock block,
        int activeSentenceIndex,
        System.Windows.Media.Brush baseTextBrush,
        System.Windows.Media.Brush secondaryBrush,
        System.Windows.Media.Brush highlightBrush,
        bool isDimmed)
    {
        tb.Inlines.Clear();
        bool isHeading = block.BlockType is ScriptBlockType.Heading1 or ScriptBlockType.Heading2;
        var defaultBrush = isDimmed
            ? secondaryBrush
            : (isHeading && _appearance.SectionHeadingEmphasis ? highlightBrush : baseTextBrush);

        if (!string.IsNullOrEmpty(block.ListMarker))
        {
            tb.Inlines.Add(new Run(ApplyLetterSpacing($"{block.ListMarker}  "))
            {
                Foreground = isDimmed ? secondaryBrush : highlightBrush,
                FontWeight = FontWeights.SemiBold
            });
        }

        // If sentence highlighting is enabled on the active non-heading block, highlight the active sentence
        if (activeSentenceIndex >= 0 && _appearance.HighlightCurrentSentence && !isHeading)
        {
            var sentences = SplitSentences(block.PlainText);
            if (sentences.Count > 1)
            {
                var focusColor = ParseColor(_appearance.HighlightColorHex, System.Windows.Media.Color.FromRgb(56, 189, 248));
                var sentencePillBg = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, focusColor.R, focusColor.G, focusColor.B));
                var sentenceFg = new SolidColorBrush(ParseColor(_appearance.CurrentParagraphColorHex, Colors.White));

                for (int s = 0; s < sentences.Count; s++)
                {
                    bool isActiveSentence = s == Math.Clamp(activeSentenceIndex, 0, sentences.Count - 1);
                    var run = new Run(ApplyLetterSpacing(sentences[s]));
                    if (isActiveSentence)
                    {
                        run.Foreground = sentenceFg;
                        run.Background = sentencePillBg;
                        run.FontWeight = FontWeights.SemiBold;
                    }
                    else
                    {
                        run.Foreground = secondaryBrush;
                    }
                    tb.Inlines.Add(run);
                }
                return;
            }
        }

        foreach (var span in block.Spans)
        {
            var run = new Run(ApplyLetterSpacing(span.Text))
            {
                Foreground = defaultBrush
            };
            if (span.IsBold)
                run.FontWeight = FontWeights.Bold;
            if (span.IsItalic)
                run.FontStyle = FontStyles.Italic;
            if (span.IsUnderline)
                run.TextDecorations = TextDecorations.Underline;
            if (!string.IsNullOrEmpty(span.LinkUrl) && !isDimmed)
                run.Foreground = highlightBrush;
            if (span.IsHighlighted && !isDimmed)
            {
                run.Foreground = highlightBrush;
                run.FontWeight = FontWeights.SemiBold;
                var hc = ParseColor(_appearance.HighlightColorHex, System.Windows.Media.Color.FromRgb(56, 189, 248));
                run.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(42, hc.R, hc.G, hc.B));
            }
            tb.Inlines.Add(run);
        }
    }

    private string ApplyLetterSpacing(string text)
    {
        if (string.IsNullOrEmpty(text) || _appearance.LetterSpacing <= 0.35)
            return text;

        // Word-joiner + hair/thin space keeps words unbroken during wrapping while spacing glyphs cleanly
        string spacer = _appearance.LetterSpacing switch
        {
            < 2.0 => "\u200A\u2060",
            < 4.5 => "\u2009\u2060",
            _ => "\u2005\u2060"
        };

        var sb = new StringBuilder(text.Length * 3);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            sb.Append(c);
            if (i + 1 < text.Length && !char.IsWhiteSpace(c) && !char.IsWhiteSpace(text[i + 1]))
                sb.Append(spacer);
        }
        return sb.ToString();
    }

    private static List<string> SplitSentences(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var matches = Regex.Split(text, @"(?<=[.!?])\s+");
        var list = new List<string>(matches.Length);
        for (int i = 0; i < matches.Length; i++)
        {
            string part = i + 1 < matches.Length ? matches[i] + " " : matches[i];
            if (!string.IsNullOrEmpty(part))
                list.Add(part);
        }
        return list;
    }

    private void ScheduleLayoutSync()
    {
        _boundsDirty = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
        {
            SyncEngineLayout();
            SyncScrollAndState();
        });
    }

    public void SyncEngineLayout()
    {
        if (_engine is null) return;

        double viewportH = Math.Max(80, Scroller.ViewportHeight > 0 ? Scroller.ViewportHeight : ActualHeight);
        double guideY = viewportH * _appearance.ReadingGuidePosition;
        ReadingGuideBand.Margin = new Thickness(18, guideY, 18, 0);
        CurrentLineHighlightBand.Margin = new Thickness(14, Math.Max(0, guideY - 21), 14, 0);

        if (_boundsDirty)
        {
            var layoutList = new List<BlockLayoutInfo>(_blockContainers.Count);
            string currentSection = string.Empty;

            foreach (var container in _blockContainers)
            {
                if (container.Tag is not ScriptBlock block) continue;
                if (block.IsSectionHeader)
                    currentSection = block.PlainText;

                var pt = container.TranslatePoint(new System.Windows.Point(0, 0), BlocksPanel);
                double top = pt.Y + BlocksPanel.Margin.Top;
                double bottom = top + container.ActualHeight;
                layoutList.Add(new BlockLayoutInfo(block.Index, top, bottom, block.IsSectionHeader, currentSection));
            }

            double contentH = BlocksPanel.ActualHeight + BlocksPanel.Margin.Top + BlocksPanel.Margin.Bottom;
            double lineH = _appearance.FontSize * _appearance.LineSpacing;
            _engine.UpdateLayout(layoutList, contentH, viewportH, lineH);
            _boundsDirty = false;
        }
    }

    private void OnEngineOffsetChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(SyncScrollAndState);
            return;
        }
        SyncScrollAndState();
    }

    private void OnEngineStateChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(SyncScrollAndState);
            return;
        }
        SyncScrollAndState();
    }

    private void SyncScrollAndState()
    {
        if (_engine is null) return;

        Scroller.ScrollToVerticalOffset(_engine.ScrollOffset);
        UpdateCountdown(
            _engine.State == TeleprompterState.Countdown,
            (int)Math.Ceiling(_engine.CountdownRemainingSeconds));

        ApplyActiveSegmentHighlight(_engine.ActiveBlockIndex, _engine.ActiveBlockProgress);
        UpdateHud(_engine);
    }

    private void UpdateHud(TeleprompterEngine engine)
    {
        if (_appearance.ShowProgressIndicator && ProgressTrack.ActualWidth > 0)
            ProgressFill.Width = Math.Max(0, ProgressTrack.ActualWidth * engine.ProgressFraction);

        if (_appearance.ShowCurrentSectionName && !string.IsNullOrWhiteSpace(engine.ActiveSectionTitle))
        {
            SectionHudBadge.Visibility = Visibility.Visible;
            string counterPrefix = _appearance.ShowSectionCounter && engine.TotalSectionsCount > 0
                ? $"Section {Math.Max(1, engine.ActiveSectionNumber)}/{engine.TotalSectionsCount} · "
                : string.Empty;
            CurrentSectionText.Text = $"{counterPrefix}{engine.ActiveSectionTitle}";
        }
        else if (_appearance.ShowSectionCounter && engine.TotalSectionsCount > 0)
        {
            SectionHudBadge.Visibility = Visibility.Visible;
            CurrentSectionText.Text = $"Section {Math.Max(1, engine.ActiveSectionNumber)}/{engine.TotalSectionsCount}";
        }
        else
        {
            SectionHudBadge.Visibility = Visibility.Collapsed;
        }

        if (_appearance.ShowRemainingTime && _totalEstimatedDuration > TimeSpan.Zero)
        {
            var rem = engine.EstimateRemainingTime(_totalEstimatedDuration);
            RemainingTimeBadge.Visibility = Visibility.Visible;
            RemainingTimeText.Text = $"{(int)rem.TotalMinutes}m {rem.Seconds:D2}s left";
        }
        else
        {
            RemainingTimeBadge.Visibility = Visibility.Collapsed;
        }
    }

    private void ApplyActiveSegmentHighlight(int activeIndex, double blockProgress)
    {
        if (_blockContainers.Count == 0) return;

        var textBrush = new SolidColorBrush(ParseColor(_appearance.TextColorHex, Colors.White));
        var activeBlockBrush = new SolidColorBrush(ParseColor(_appearance.CurrentParagraphColorHex, Colors.White));
        var secondaryBrush = new SolidColorBrush(ParseColor(_appearance.SecondaryTextColorHex, System.Windows.Media.Color.FromRgb(148, 163, 184)));
        var highlightBrush = new SolidColorBrush(ParseColor(_appearance.HighlightColorHex, System.Windows.Media.Color.FromRgb(56, 189, 248)));
        var focusColor = ParseColor(_appearance.SentenceFocusColorHex, System.Windows.Media.Color.FromRgb(37, 99, 235));

        int activeSentenceIdx = -1;
        if (activeIndex >= 0 && activeIndex < _blockContainers.Count && _blockContainers[activeIndex].Tag is ScriptBlock activeBlock)
        {
            var sentences = SplitSentences(activeBlock.PlainText);
            if (sentences.Count > 1 && _appearance.HighlightCurrentSentence)
                activeSentenceIdx = Math.Clamp((int)(blockProgress * sentences.Count), 0, sentences.Count - 1);
        }

        bool blockChanged = _highlightedBlockIndex != activeIndex;
        bool sentenceChanged = _highlightedSentenceBlock != activeIndex || _highlightedSentenceIdx != activeSentenceIdx;

        if (blockChanged || sentenceChanged)
        {
            for (int i = 0; i < _blockContainers.Count; i++)
            {
                bool isActive = i == activeIndex;
                var container = _blockContainers[i];
                var tb = _blockTextBlocks[i];
                if (container.Tag is not ScriptBlock blk) continue;

                if (isActive && _appearance.HighlightCurrentSegment)
                {
                    container.BorderBrush = new SolidColorBrush(focusColor);
                    container.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, focusColor.R, focusColor.G, focusColor.B));
                }
                else
                {
                    container.BorderBrush = System.Windows.Media.Brushes.Transparent;
                    container.Background = System.Windows.Media.Brushes.Transparent;
                }

                bool dim = _appearance.DimSurroundingText && activeIndex >= 0 && !isActive;
                container.Opacity = dim ? 0.56 : 1.0;

                if (blockChanged || (isActive && sentenceChanged) || i == _highlightedSentenceBlock)
                {
                    PopulateBlockInlines(
                        tb,
                        blk,
                        isActive ? activeSentenceIdx : -1,
                        isActive ? activeBlockBrush : textBrush,
                        secondaryBrush,
                        highlightBrush,
                        dim);
                }
            }

            _highlightedBlockIndex = activeIndex;
            _highlightedSentenceBlock = activeIndex;
            _highlightedSentenceIdx = activeSentenceIdx;
        }
    }

    private void Scroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        double delta = -e.Delta * 0.45;
        if (_engine is not null)
            _engine.ManualScroll(delta);
        ManualScrollRequested?.Invoke(delta);
    }

    private static FontWeight MapFontWeight(TeleprompterTextWeight weight) => weight switch
    {
        TeleprompterTextWeight.Thin => FontWeights.Thin,
        TeleprompterTextWeight.Light => FontWeights.Light,
        TeleprompterTextWeight.Normal => FontWeights.Normal,
        TeleprompterTextWeight.Medium => FontWeights.Medium,
        TeleprompterTextWeight.SemiBold => FontWeights.SemiBold,
        TeleprompterTextWeight.Bold => FontWeights.Bold,
        TeleprompterTextWeight.ExtraBold => FontWeights.ExtraBold,
        _ => FontWeights.Normal
    };

    private static TextAlignment MapAlignment(TeleprompterAlignment alignment) => alignment switch
    {
        TeleprompterAlignment.Left => TextAlignment.Left,
        TeleprompterAlignment.Center => TextAlignment.Center,
        TeleprompterAlignment.Right => TextAlignment.Right,
        TeleprompterAlignment.Justify => TextAlignment.Justify,
        _ => TextAlignment.Left
    };

    private static System.Windows.Media.Color ParseColor(string hex, System.Windows.Media.Color fallback)
    {
        try
        {
            return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return fallback;
        }
    }
}
