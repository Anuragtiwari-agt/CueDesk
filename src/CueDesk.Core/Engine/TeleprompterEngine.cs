using CueDesk.Core.Models;

namespace CueDesk.Core.Engine;

public enum TeleprompterState
{
    Idle,
    Countdown,
    Scrolling,
    ParagraphPause,
    SectionPause,
    LineDelay,
    Paused,
    Completed
}

public sealed record BlockLayoutInfo(
    int BlockIndex,
    double Top,
    double Bottom,
    bool IsSectionHeader,
    string? SectionTitle = null);

/// <summary>
/// Deterministic teleprompter scrolling state machine supporting smooth/stepped scroll,
/// reverse scroll, acceleration, easing, paragraph/section pauses, and active section/sentence tracking.
/// </summary>
public sealed class TeleprompterEngine
{
    private readonly List<BlockLayoutInfo> _blocks = [];
    private double _scrollOffset;
    private double _maxOffset;
    private double _viewportHeight = 360;
    private double _lineHeight = 36;
    private double _guideRatio = 0.30;
    private double _lineDistanceAccumulated;
    private double _countdownRemaining;
    private double _pauseRemainingMs;
    private double _activeScrollTime;
    private double _currentVelocity;
    private int _lastCrossedBlockIndex = -1;
    private TeleprompterState _stateBeforePause = TeleprompterState.Idle;

    public TeleprompterState State { get; private set; } = TeleprompterState.Idle;
    public double ScrollOffset => _scrollOffset;
    public double MaxOffset => _maxOffset;
    public double CountdownRemainingSeconds => Math.Max(0, _countdownRemaining);
    public int ActiveBlockIndex { get; private set; } = -1;
    public double ActiveBlockProgress { get; private set; } = 0.0;
    public string ActiveSectionTitle { get; private set; } = string.Empty;
    public double ProgressFraction => _maxOffset <= 0.001 ? 0 : Math.Clamp(_scrollOffset / _maxOffset, 0, 1);

    public ScrollSettings Settings { get; private set; } = new();

    public event Action? StateChanged;
    public event Action? OffsetChanged;

    public void Configure(ScrollSettings settings, double guideRatio = 0.30)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
        Settings.ValidateAndClamp();
        _guideRatio = Math.Clamp(guideRatio, 0.15, 0.65);
        UpdateActiveBlock();
    }

    public void UpdateLayout(IReadOnlyList<BlockLayoutInfo> blocks, double contentHeight, double viewportHeight, double estimatedLineHeight)
    {
        _blocks.Clear();
        _blocks.AddRange(blocks);
        _viewportHeight = Math.Max(80, viewportHeight);
        _lineHeight = Math.Max(14, estimatedLineHeight);
        _maxOffset = Math.Max(0, contentHeight - _viewportHeight * 0.45);
        _scrollOffset = Math.Clamp(_scrollOffset, 0, _maxOffset);
        UpdateActiveBlock();
    }

    public void Start()
    {
        if (Settings.ScrollMode == TeleprompterScrollMode.Manual)
        {
            SetState(TeleprompterState.Paused);
            return;
        }

        if (!Settings.ReverseScrolling && _scrollOffset >= _maxOffset && _maxOffset > 0)
            _scrollOffset = 0;
        else if (Settings.ReverseScrolling && _scrollOffset <= 0 && _maxOffset > 0)
            _scrollOffset = _maxOffset;

        _lineDistanceAccumulated = 0;
        _activeScrollTime = 0;
        _currentVelocity = 0;
        _lastCrossedBlockIndex = ActiveBlockIndex;

        if (Settings.CountdownSeconds > 0)
        {
            _countdownRemaining = Settings.CountdownSeconds;
            SetState(TeleprompterState.Countdown);
        }
        else
        {
            _countdownRemaining = 0;
            SetState(TeleprompterState.Scrolling);
        }
    }

    public void Pause()
    {
        if (State is TeleprompterState.Countdown or TeleprompterState.Scrolling or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay)
        {
            _stateBeforePause = State == TeleprompterState.Countdown ? TeleprompterState.Countdown : TeleprompterState.Scrolling;
            _currentVelocity = 0;
            SetState(TeleprompterState.Paused);
        }
    }

    public void Resume()
    {
        if (State == TeleprompterState.Paused)
        {
            if (Settings.ScrollMode == TeleprompterScrollMode.Manual)
                return;

            SetState(_stateBeforePause == TeleprompterState.Countdown && _countdownRemaining > 0
                ? TeleprompterState.Countdown
                : TeleprompterState.Scrolling);
        }
        else if (State is TeleprompterState.Idle or TeleprompterState.Completed)
        {
            Start();
        }
    }

    public void TogglePause()
    {
        if (State is TeleprompterState.Countdown or TeleprompterState.Scrolling or TeleprompterState.ParagraphPause or TeleprompterState.SectionPause or TeleprompterState.LineDelay)
            Pause();
        else
            Resume();
    }

    public void Restart(bool startAutomatically = false)
    {
        _scrollOffset = Settings.ReverseScrolling ? _maxOffset : 0;
        _lineDistanceAccumulated = 0;
        _pauseRemainingMs = 0;
        _countdownRemaining = 0;
        _activeScrollTime = 0;
        _currentVelocity = 0;
        _lastCrossedBlockIndex = -1;
        UpdateActiveBlock();
        OffsetChanged?.Invoke();

        if (startAutomatically && Settings.ScrollMode == TeleprompterScrollMode.Automatic)
            Start();
        else
            SetState(TeleprompterState.Idle);
    }

    public void Stop()
    {
        _pauseRemainingMs = 0;
        _countdownRemaining = 0;
        _currentVelocity = 0;
        SetState(TeleprompterState.Idle);
    }

    public void ManualScroll(double deltaPixels)
    {
        double next = Math.Clamp(_scrollOffset + deltaPixels, 0, _maxOffset);
        if (Math.Abs(next - _scrollOffset) > 0.01)
        {
            _scrollOffset = next;
            UpdateActiveBlock();
            _lastCrossedBlockIndex = ActiveBlockIndex;
            if (State == TeleprompterState.Completed && _scrollOffset < _maxOffset)
                SetState(TeleprompterState.Paused);
            OffsetChanged?.Invoke();
        }
    }

    public void ScrollToOffset(double offset)
    {
        double next = Math.Clamp(offset, 0, _maxOffset);
        if (Math.Abs(next - _scrollOffset) > 0.01)
        {
            _scrollOffset = next;
            UpdateActiveBlock();
            _lastCrossedBlockIndex = ActiveBlockIndex;
            OffsetChanged?.Invoke();
        }
    }

    public bool JumpToNextSection()
    {
        var focalY = GetFocalLineY();
        var next = _blocks.FirstOrDefault(b => b.IsSectionHeader && b.Top > focalY + 12);
        if (next is null)
            return false;

        double targetOffset = Math.Clamp(next.Top - _viewportHeight * Math.Max(0.05, _guideRatio - 0.02), 0, _maxOffset);
        ScrollToOffset(targetOffset);
        return true;
    }

    public bool JumpToPreviousSection()
    {
        var focalY = GetFocalLineY();
        var prev = _blocks.LastOrDefault(b => b.IsSectionHeader && b.Top < focalY - 24);
        if (prev is null)
        {
            ScrollToOffset(0);
            return _blocks.Count > 0;
        }

        double targetOffset = Math.Clamp(prev.Top - _viewportHeight * Math.Max(0.05, _guideRatio - 0.02), 0, _maxOffset);
        ScrollToOffset(targetOffset);
        return true;
    }

    public TimeSpan EstimateRemainingTime(TimeSpan totalEstimatedDuration)
    {
        if (totalEstimatedDuration <= TimeSpan.Zero)
            return TimeSpan.Zero;

        double remainingFrac = Settings.ReverseScrolling ? ProgressFraction : (1.0 - ProgressFraction);
        return TimeSpan.FromSeconds(Math.Max(0, totalEstimatedDuration.TotalSeconds * remainingFrac));
    }

    public void Tick(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero)
            return;

        double dtSeconds = Math.Min(elapsed.TotalSeconds, 0.25);

        switch (State)
        {
            case TeleprompterState.Countdown:
                _countdownRemaining -= dtSeconds;
                if (_countdownRemaining <= 0)
                {
                    _countdownRemaining = 0;
                    SetState(TeleprompterState.Scrolling);
                }
                else
                {
                    StateChanged?.Invoke();
                }
                break;

            case TeleprompterState.ParagraphPause:
            case TeleprompterState.SectionPause:
            case TeleprompterState.LineDelay:
                _pauseRemainingMs -= dtSeconds * 1000.0;
                if (_pauseRemainingMs <= 0)
                {
                    _pauseRemainingMs = 0;
                    SetState(TeleprompterState.Scrolling);
                }
                break;

            case TeleprompterState.Scrolling:
                if (Settings.ScrollMode == TeleprompterScrollMode.Manual)
                {
                    SetState(TeleprompterState.Paused);
                    break;
                }

                bool reverse = Settings.ReverseScrolling;
                if (_maxOffset <= 0 || (!reverse && _scrollOffset >= _maxOffset) || (reverse && _scrollOffset <= 0))
                {
                    _scrollOffset = reverse ? 0 : _maxOffset;
                    SetState(TeleprompterState.Completed);
                    OffsetChanged?.Invoke();
                    break;
                }

                _activeScrollTime += dtSeconds;
                double targetSpeed = ComputeTargetSpeed();
                _currentVelocity = Settings.ScrollEasing switch
                {
                    TeleprompterScrollEasing.Linear => targetSpeed,
                    TeleprompterScrollEasing.EaseInOut => targetSpeed * SmoothStep(Math.Clamp(_activeScrollTime / 1.2, 0.15, 1.0)),
                    TeleprompterScrollEasing.SmoothDamp => _currentVelocity + (targetSpeed - _currentVelocity) * Math.Min(1.0, dtSeconds * 7.5),
                    _ => targetSpeed
                };

                double step = Math.Max(1.0, _currentVelocity) * dtSeconds;
                if (!Settings.SmoothScrolling)
                {
                    _lineDistanceAccumulated += step;
                    if (_lineDistanceAccumulated < _lineHeight)
                        return;
                    step = _lineHeight;
                    _lineDistanceAccumulated = 0;
                }

                double prevOffset = _scrollOffset;
                _scrollOffset = reverse
                    ? Math.Max(0, _scrollOffset - step)
                    : Math.Min(_maxOffset, _scrollOffset + step);

                int prevActive = ActiveBlockIndex;
                UpdateActiveBlock();
                OffsetChanged?.Invoke();

                if ((!reverse && _scrollOffset >= _maxOffset) || (reverse && _scrollOffset <= 0))
                {
                    SetState(TeleprompterState.Completed);
                    break;
                }

                // Trigger boundary pauses when crossing into a new block
                if (ActiveBlockIndex != prevActive && ActiveBlockIndex >= 0 && prevActive >= 0 &&
                    ((!reverse && ActiveBlockIndex > _lastCrossedBlockIndex) || (reverse && ActiveBlockIndex < _lastCrossedBlockIndex)))
                {
                    _lastCrossedBlockIndex = ActiveBlockIndex;
                    var crossed = _blocks.FirstOrDefault(b => b.BlockIndex == ActiveBlockIndex);
                    if (crossed is { IsSectionHeader: true } && Settings.PauseAtSectionBoundaries && Settings.SectionPauseMs > 0)
                    {
                        _pauseRemainingMs = Settings.SectionPauseMs;
                        _currentVelocity = 0;
                        SetState(TeleprompterState.SectionPause);
                        break;
                    }

                    if (Settings.ParagraphPauseMs > 0)
                    {
                        _pauseRemainingMs = Settings.ParagraphPauseMs;
                        _currentVelocity = 0;
                        SetState(TeleprompterState.ParagraphPause);
                        break;
                    }
                }

                if (Settings.SmoothScrolling && Settings.LineDelayMs > 0)
                {
                    _lineDistanceAccumulated += Math.Abs(_scrollOffset - prevOffset);
                    if (_lineDistanceAccumulated >= _lineHeight)
                    {
                        _lineDistanceAccumulated -= _lineHeight;
                        _pauseRemainingMs = Settings.LineDelayMs;
                        SetState(TeleprompterState.LineDelay);
                    }
                }
                break;
        }
    }

    private double ComputeTargetSpeed()
    {
        if (Settings.ScrollAcceleration <= 0.001)
            return Settings.ScrollSpeed;

        double boost = Math.Min(1.8, 1.0 + (_activeScrollTime * Settings.ScrollAcceleration * 0.04));
        return Math.Min(280, Settings.ScrollSpeed * boost);
    }

    private static double SmoothStep(double t) => t * t * (3.0 - 2.0 * t);

    private double GetFocalLineY() => _scrollOffset + _viewportHeight * _guideRatio;

    private void UpdateActiveBlock()
    {
        if (_blocks.Count == 0)
        {
            ActiveBlockIndex = -1;
            ActiveBlockProgress = 0;
            ActiveSectionTitle = string.Empty;
            return;
        }

        double focalY = GetFocalLineY();
        int match = 0;
        double matchTop = _blocks[0].Top;
        double matchBottom = _blocks[0].Bottom;
        string currentSection = string.Empty;

        for (int i = 0; i < _blocks.Count; i++)
        {
            var block = _blocks[i];
            if (block.IsSectionHeader && block.Top <= focalY + 12 && !string.IsNullOrWhiteSpace(block.SectionTitle))
                currentSection = block.SectionTitle;

            if (focalY >= block.Top && focalY <= block.Bottom)
            {
                match = block.BlockIndex;
                matchTop = block.Top;
                matchBottom = block.Bottom;
                break;
            }

            if (block.Top <= focalY)
            {
                match = block.BlockIndex;
                matchTop = block.Top;
                matchBottom = block.Bottom;
            }
        }

        ActiveBlockIndex = match;
        double span = Math.Max(1.0, matchBottom - matchTop);
        ActiveBlockProgress = Math.Clamp((focalY - matchTop) / span, 0.0, 1.0);
        ActiveSectionTitle = currentSection;
    }

    private void SetState(TeleprompterState next)
    {
        if (State != next)
        {
            State = next;
            StateChanged?.Invoke();
        }
    }
}
