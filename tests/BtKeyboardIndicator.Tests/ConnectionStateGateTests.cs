using BtKeyboardIndicator.Bluetooth;

namespace BtKeyboardIndicator.Tests;

public class ConnectionStateGateTests
{
    [Fact]
    public void TryApply_CurrentGeneration_UpdatesState()
    {
        var gate = new ConnectionStateGate();
        var gen = gate.Reset(WatchState.Disconnected);
        Assert.True(gate.TryApply(gen, () => WatchState.Connected, out var state));
        Assert.Equal(WatchState.Connected, state);
        Assert.Equal(WatchState.Connected, gate.State);
    }

    [Fact]
    public void TryApply_StaleGeneration_IsIgnored()
    {
        var gate = new ConnectionStateGate();
        var old = gate.Reset(WatchState.Disconnected);
        gate.Reset(WatchState.Connected);
        Assert.False(gate.TryApply(old, () => WatchState.Disconnected, out _));
        Assert.Equal(WatchState.Connected, gate.State);
    }

    [Fact]
    public void TryApply_ReadsInsideLock_SoLastAppliedWins()
    {
        var gate = new ConnectionStateGate();
        var gen = gate.Reset(WatchState.Disconnected);
        gate.TryApply(gen, () => WatchState.Connected, out _);
        gate.TryApply(gen, () => WatchState.Disconnected, out _);
        Assert.Equal(WatchState.Disconnected, gate.State);
    }

    [Fact]
    public void IsCurrent_FalseAfterNewerReset()
    {
        var gate = new ConnectionStateGate();
        var first = gate.Reset(WatchState.NotConfigured);
        var second = gate.Reset(WatchState.NotConfigured);
        Assert.False(gate.IsCurrent(first));
        Assert.True(gate.IsCurrent(second));
    }
}
