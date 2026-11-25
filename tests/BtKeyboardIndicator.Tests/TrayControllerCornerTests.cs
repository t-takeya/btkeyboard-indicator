using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class TrayControllerCornerTests
{
    private static BadgeCorner[] CheckedCorners(TrayController tray)
        => tray.CornerItems.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToArray();

    [Fact]
    public void Default_BottomRightIsTheOnlyCheckedCorner()
    {
        using var tray = new TrayController();
        Assert.Equal(new[] { BadgeCorner.BottomRight }, CheckedCorners(tray));
    }

    [Fact]
    public void ClickingCornerItem_RaisesEventAndChecksOnlyThatItem()
    {
        using var tray = new TrayController();
        BadgeCorner? selected = null;
        tray.CornerSelected += c => selected = c;

        tray.CornerItems[BadgeCorner.TopLeft].PerformClick();

        Assert.Equal(BadgeCorner.TopLeft, selected);
        Assert.Equal(BadgeCorner.TopLeft, tray.Corner);
        Assert.Equal(new[] { BadgeCorner.TopLeft }, CheckedCorners(tray));
    }

    [Fact]
    public void SettingCornerProperty_UpdatesChecksWithoutRaisingEvent()
    {
        using var tray = new TrayController();
        var raised = false;
        tray.CornerSelected += _ => raised = true;

        tray.Corner = BadgeCorner.TopRight;

        Assert.False(raised);
        Assert.Equal(new[] { BadgeCorner.TopRight }, CheckedCorners(tray));
    }
}
