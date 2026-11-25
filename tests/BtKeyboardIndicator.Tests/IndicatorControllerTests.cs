using BtKeyboardIndicator.Bluetooth;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Core;

namespace BtKeyboardIndicator.Tests;

public class IndicatorControllerTests
{
    private sealed class FakeWatcher : IKeyboardWatcher
    {
        public WatchState InitialStateForDevice = WatchState.Disconnected;
        public string? StartedWith;
        public int StartCount;
        public WatchState State { get; private set; } = WatchState.NotConfigured;
        public event Action<WatchState>? StateChanged;

        public Task StartAsync(string? deviceId)
        {
            StartCount++;
            StartedWith = deviceId;
            State = deviceId == null ? WatchState.NotConfigured : InitialStateForDevice;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<KeyboardInfo>> ListPairedKeyboardsAsync()
            => Task.FromResult<IReadOnlyList<KeyboardInfo>>(Array.Empty<KeyboardInfo>());

        public void Raise(WatchState s) { State = s; StateChanged?.Invoke(s); }
        public void RaiseStale(WatchState current, WatchState staleEventValue) { State = current; StateChanged?.Invoke(staleEventValue); }
        public void Dispose() { }
    }

    private sealed class FakeView : IIndicatorView
    {
        public List<WatchState> Shown { get; } = new();
        public void ShowState(WatchState state) => Shown.Add(state);
    }

    private static AppConfig Config(string? id) => new(id, BadgeCorner.BottomRight, 12);

    [Fact]
    public async Task Start_WithNoDeviceId_ShowsNotConfigured()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        await new IndicatorController(w, v, a => a()).StartAsync(Config(null));
        Assert.Equal(WatchState.NotConfigured, v.Shown[^1]);
    }

    [Fact]
    public async Task Start_WhenDeviceDisconnected_ShowsDisconnected()
    {
        var w = new FakeWatcher { InitialStateForDevice = WatchState.Disconnected }; var v = new FakeView();
        await new IndicatorController(w, v, a => a()).StartAsync(Config("dev1"));
        Assert.Equal("dev1", w.StartedWith);
        Assert.Equal(WatchState.Disconnected, v.Shown[^1]);
    }

    [Fact]
    public async Task Start_WhenConfiguredDeviceMissing_ShowsNotConfigured()
    {
        var w = new FakeWatcher { InitialStateForDevice = WatchState.NotConfigured }; var v = new FakeView();
        await new IndicatorController(w, v, a => a()).StartAsync(Config("gone"));
        Assert.Equal(WatchState.NotConfigured, v.Shown[^1]);
    }

    [Fact]
    public async Task StateChanged_Connected_ShowsConnected()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        await new IndicatorController(w, v, a => a()).StartAsync(Config("dev1"));
        w.Raise(WatchState.Connected);
        Assert.Equal(WatchState.Connected, v.Shown[^1]);
    }

    [Fact]
    public async Task RapidFlapping_LastStateWins()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        await new IndicatorController(w, v, a => a()).StartAsync(Config("dev1"));
        w.Raise(WatchState.Connected);
        w.Raise(WatchState.Disconnected);
        w.Raise(WatchState.Connected);
        Assert.Equal(WatchState.Connected, v.Shown[^1]);
    }

    [Fact]
    public async Task StateChanged_FromBackgroundThread_IsMarshalledViaPostToUi()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        var queue = new System.Collections.Concurrent.ConcurrentQueue<Action>();
        var c = new IndicatorController(w, v, queue.Enqueue);
        await c.StartAsync(Config("dev1"));
        while (queue.TryDequeue(out var a)) a();
        v.Shown.Clear();

        await Task.Run(() => w.Raise(WatchState.Connected));

        Assert.Empty(v.Shown);
        while (queue.TryDequeue(out var a)) a();
        Assert.Equal(new[] { WatchState.Connected }, v.Shown);
    }

    [Fact]
    public async Task SelectKeyboard_SavesConfigWithNewDeviceIdAndRestartsWatcher()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        AppConfig? saved = null;
        var c = new IndicatorController(w, v, a => a());
        await c.StartAsync(Config(null));

        await c.SelectKeyboardAsync(new KeyboardInfo("dev2", "KB"), Config(null) with { Margin = 30 }, cfg => saved = cfg);

        Assert.Equal(new AppConfig("dev2", BadgeCorner.BottomRight, 30), saved);
        Assert.Equal("dev2", w.StartedWith);
        Assert.Equal(2, w.StartCount);
        Assert.Equal(WatchState.Disconnected, v.Shown[^1]);
    }

    [Fact]
    public async Task StaleEventValue_UiShowsCurrentWatcherState()
    {
        var w = new FakeWatcher(); var v = new FakeView();
        var queue = new System.Collections.Concurrent.ConcurrentQueue<Action>();
        var c = new IndicatorController(w, v, queue.Enqueue);
        await c.StartAsync(Config("dev1"));
        while (queue.TryDequeue(out var a)) a();
        v.Shown.Clear();

        // 別スレッドで読んだ古い値のイベントが、新しい状態の後にUIへ届いた場合を再現する。
        w.RaiseStale(current: WatchState.Connected, staleEventValue: WatchState.Disconnected);
        while (queue.TryDequeue(out var a)) a();

        Assert.Equal(WatchState.Connected, v.Shown[^1]);
    }
}
