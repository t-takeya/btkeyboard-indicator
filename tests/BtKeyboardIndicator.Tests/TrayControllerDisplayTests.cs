using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class TrayControllerDisplayTests
{
    private static readonly DisplayInfo Main = new(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), true);
    private static readonly DisplayInfo Sub = new(@"\\.\DISPLAY2", new(-2560, -200, 2560, 1440), new(-2560, -200, 2560, 1400), false);

    private static string[] Checked(TrayController tray)
        => tray.DisplayItems.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToArray();

    [Fact]
    public void Default_ChecksPrimary()
    {
        using var tray = new TrayController(() => [Main, Sub]);
        Assert.Equal(new[] { Main.DeviceName }, Checked(tray));
        Assert.Equal("ディスプレイ2 (2560x1440)", tray.DisplayItems[Sub.DeviceName].Text);
    }

    [Fact]
    public void ClickingSub_RaisesDeviceNameAndChecksIt()
    {
        using var tray = new TrayController(() => [Main, Sub]);
        string? selected = null;
        tray.DisplaySelected += d => selected = d;

        tray.DisplayItems[Sub.DeviceName].PerformClick();

        Assert.Equal(Sub.DeviceName, selected);
        Assert.Equal(Sub.DeviceName, tray.Display);
        Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
    }

    [Fact]
    public void ClickingSubWithMonitorId_RaisesMonitorId()
    {
        var sub = Sub with { MonitorId = "id-sub" };
        using var tray = new TrayController(() => [Main, sub]);
        string? selected = null;
        tray.DisplaySelected += d => selected = d;

        tray.DisplayItems[sub.DeviceName].PerformClick();

        Assert.Equal("id-sub", selected);
        Assert.Equal(new[] { sub.DeviceName }, Checked(tray));
    }

    [Fact]
    public void SettingProperty_UpdatesChecksWithoutRaisingEvent()
    {
        using var tray = new TrayController(() => [Main, Sub]);
        var raised = false;
        tray.DisplaySelected += _ => raised = true;

        tray.Display = Sub.DeviceName;

        Assert.False(raised);
        Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
    }

    [Fact]
    public void Refresh_AfterUnplug_ChecksPrimaryAndKeepsValue_ThenRestores()
    {
        DisplayInfo[] displays = [Main, Sub];
        using var tray = new TrayController(() => displays);
        tray.Display = Sub.DeviceName;

        displays = [Main];
        tray.RefreshDisplays();
        Assert.Equal(new[] { Main.DeviceName }, tray.DisplayItems.Keys);
        Assert.Equal(new[] { Main.DeviceName }, Checked(tray));
        Assert.Equal(Sub.DeviceName, tray.Display);

        displays = [Main, Sub];
        tray.RefreshDisplays();
        Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
    }

    [Fact]
    public void ClickingPrimaryWhileSavedIsUnplugged_RaisesNull()
    {
        using var tray = new TrayController(() => [Main]);
        tray.Display = Sub.DeviceName;
        string? selected = "unset";
        tray.DisplaySelected += d => selected = d;

        tray.DisplayItems[Main.DeviceName].PerformClick();

        Assert.Null(selected);
        Assert.Null(tray.Display);
    }
}
