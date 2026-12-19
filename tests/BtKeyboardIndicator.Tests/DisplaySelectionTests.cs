using System.Drawing;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class DisplaySelectionTests
{
    private static readonly DisplayInfo Main = new(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), true);
    private static readonly DisplayInfo Sub = new(@"\\.\DISPLAY2", new(-2560, -200, 2560, 1440), new(-2560, -200, 2560, 1400), false);

    [Fact]
    public void Resolve_SavedPresent_ReturnsIt()
        => Assert.Equal(Sub, DisplaySelection.Resolve([Main, Sub], Sub.DeviceName));

    [Fact]
    public void Resolve_SavedMissing_ReturnsPrimary()
        => Assert.Equal(Main, DisplaySelection.Resolve([Main], Sub.DeviceName));

    [Fact]
    public void Resolve_SavedMonitorId_FollowsMonitorEvenWhenDeviceNumbersSwap()
    {
        var mainWithId = Main with { MonitorId = "id-main" };
        var subWithId = Sub with { MonitorId = "id-sub" };
        // 起動順で番号が入れ替わった状態。
        var swappedMain = mainWithId with { DeviceName = @"\\.\DISPLAY2" };
        var swappedSub = subWithId with { DeviceName = @"\\.\DISPLAY1" };

        Assert.Equal(swappedSub, DisplaySelection.Resolve([swappedMain, swappedSub], subWithId.Key));
    }

    [Fact]
    public void Resolve_LegacyDeviceName_StillMatchesByDeviceName()
        => Assert.Equal(Sub.DeviceName, DisplaySelection.Resolve([Main with { MonitorId = "id-main" }, Sub with { MonitorId = "id-sub" }], Sub.DeviceName)?.DeviceName);

    [Fact]
    public void Key_FallsBackToDeviceNameWithoutMonitorId()
    {
        Assert.Equal(Sub.DeviceName, Sub.Key);
        Assert.Equal("id-sub", (Sub with { MonitorId = "id-sub" }).Key);
    }

    [Fact]
    public void Resolve_NotSaved_ReturnsPrimary()
        => Assert.Equal(Main, DisplaySelection.Resolve([Sub, Main], null));

    [Fact]
    public void Resolve_NoDisplays_ReturnsNull()
        => Assert.Null(DisplaySelection.Resolve([], null));

    [Fact]
    public void Label_ShowsNumberResolutionAndPrimary()
    {
        Assert.Equal("ディスプレイ1 (1920x1080) - メイン", DisplaySelection.Label(Main));
        Assert.Equal("ディスプレイ2 (2560x1440)", DisplaySelection.Label(Sub));
    }

    [Fact]
    public void Placement_OnDisplayWithNegativeOrigin_StaysOnThatDisplay()
        => Assert.Equal(new Point(-115, 1145),
            BadgePlacement.Compute(Sub.WorkingArea, new Size(100, 40), BadgeCorner.BottomRight, 15));
}
