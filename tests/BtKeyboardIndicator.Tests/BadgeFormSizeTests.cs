using System.Drawing;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class BadgeFormSizeTests
{
    [Fact]
    public void MeasureBadgeSize_LargerFont_GivesLargerBadge()
    {
        using var small = new Font("Segoe UI", 9f);
        using var large = new Font("Segoe UI", 14f);
        var a = BadgeForm.MeasureBadgeSize(small, BadgeForm.BadgeText);
        var b = BadgeForm.MeasureBadgeSize(large, BadgeForm.BadgeText);
        Assert.True(b.Width > a.Width);
        Assert.True(b.Height > a.Height);
    }

    [Fact]
    public void Form_AfterFontScaledUp_BadgeStillFitsText()
    {
        // 150%以上のDPIでは文字が大きくなるため、固定サイズだと切れる。それを再現する。
        using var badge = new BadgeForm();
        var before = badge.Size;
        using var scaled = new Font(badge.Font.FontFamily, badge.Font.Size * 1.5f);
        badge.Font = scaled;

        var textSize = TextRenderer.MeasureText(BadgeForm.BadgeText, scaled, Size.Empty, BadgeForm.TextFlags);
        Assert.True(badge.Size.Width >= textSize.Width);
        Assert.True(badge.Size.Height >= textSize.Height);
        Assert.True(badge.Size.Width > before.Width);
    }
}
