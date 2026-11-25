namespace BtKeyboardIndicator.Bluetooth;

public record KeyboardInfo(string Id, string Name);

public enum WatchState { NotConfigured, Disconnected, Connected }

public interface IKeyboardWatcher : IDisposable
{
    event Action<WatchState>? StateChanged;
    WatchState State { get; }
    Task StartAsync(string? deviceId);
    Task<IReadOnlyList<KeyboardInfo>> ListPairedKeyboardsAsync();
}
