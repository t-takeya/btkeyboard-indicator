using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class TrayControllerMarginTests
{
    private static int[] CheckedMargins(TrayController tray)
        => tray.MarginItems.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToArray();

    [Fact]
    public void Items_AreTenToHundredInStepsOfTen()
    {
        using var tray = new TrayController();
        Assert.Equal(new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 }, tray.MarginItems.Keys.OrderBy(k => k));
        Assert.Equal("10px", tray.MarginItems[10].Text);
    }

    [Fact]
    public void Default_NoItemChecked()
    {
        using var tray = new TrayController();
        Assert.Empty(CheckedMargins(tray));
    }

    [Fact]
    public void ClickingItem_RaisesEventAndChecksOnlyThatItem()
    {
        using var tray = new TrayController();
        int? selected = null;
        tray.MarginSelected += m => selected = m;

        tray.MarginItems[30].PerformClick();

        Assert.Equal(30, selected);
        Assert.Equal(30, tray.Margin);
        Assert.Equal(new[] { 30 }, CheckedMargins(tray));
    }

    [Fact]
    public void ClickingSameItemTwice_RaisesEachTimeAndKeepsSingleCheck()
    {
        using var tray = new TrayController();
        var count = 0;
        tray.MarginSelected += _ => count++;

        tray.MarginItems[50].PerformClick();
        tray.MarginItems[50].PerformClick();

        Assert.Equal(2, count);
        Assert.Equal(new[] { 50 }, CheckedMargins(tray));
    }

    [Fact]
    public void SettingMarginProperty_UpdatesChecksWithoutRaisingEvent()
    {
        using var tray = new TrayController();
        var raised = false;
        tray.MarginSelected += _ => raised = true;

        tray.Margin = 70;

        Assert.False(raised);
        Assert.Equal(new[] { 70 }, CheckedMargins(tray));
    }

    [Fact]
    public void SettingOutOfRangeMargin_ClearsChecksAndKeepsValue()
    {
        using var tray = new TrayController();
        tray.Margin = 40;

        tray.Margin = 12;

        Assert.Empty(CheckedMargins(tray));
        Assert.Equal(12, tray.Margin);
    }
}
