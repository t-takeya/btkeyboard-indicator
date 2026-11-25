namespace BtKeyboardIndicator.Bluetooth;

// WinRTのイベントはスレッドプールの別スレッドで同時に届くため、読み取りと書き込みを
// 同じロック内で行い、古い世代(切り離し済みデバイス)のイベントは捨てる。
public sealed class ConnectionStateGate
{
    private readonly object _lock = new();
    private long _generation;
    private WatchState _state = WatchState.NotConfigured;

    public WatchState State { get { lock (_lock) return _state; } }

    public long Reset(WatchState initial)
    {
        lock (_lock)
        {
            _generation++;
            _state = initial;
            return _generation;
        }
    }

    public bool IsCurrent(long generation)
    {
        lock (_lock) return generation == _generation;
    }

    public bool TryApply(long generation, Func<WatchState> read, out WatchState state)
    {
        lock (_lock)
        {
            if (generation != _generation)
            {
                state = _state;
                return false;
            }
            _state = read();
            state = _state;
            return true;
        }
    }
}
