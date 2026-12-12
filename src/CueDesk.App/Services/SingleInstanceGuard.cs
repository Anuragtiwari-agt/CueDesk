namespace CueDesk.App.Services;

/// <summary>
/// Prevents duplicate CueDesk instances and wakes the existing window when launched again.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\CueDesk_SingleInstance_Mutex";
    private const string EventName = @"Local\CueDesk_Activate_Event";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activateEvent;
    private readonly CancellationTokenSource _cts = new();

    public bool IsPrimaryInstance { get; }
    public event Action? SecondInstanceActivated;

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        IsPrimaryInstance = createdNew;
        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

        if (IsPrimaryInstance)
            StartListener();
    }

    public void SignalExistingInstance()
    {
        try
        {
            _activateEvent.Set();
        }
        catch
        {
            // Ignore if primary is shutting down
        }
    }

    private void StartListener()
    {
        Task.Run(() =>
        {
            var handles = new WaitHandle[] { _activateEvent, _cts.Token.WaitHandle };
            while (!_cts.IsCancellationRequested)
            {
                int idx = WaitHandle.WaitAny(handles);
                if (idx == 0)
                    SecondInstanceActivated?.Invoke();
                else
                    break;
            }
        }, _cts.Token);
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (IsPrimaryInstance)
        {
            try { _mutex.ReleaseMutex(); } catch { }
        }
        _mutex.Dispose();
        _activateEvent.Dispose();
        _cts.Dispose();
    }
}
