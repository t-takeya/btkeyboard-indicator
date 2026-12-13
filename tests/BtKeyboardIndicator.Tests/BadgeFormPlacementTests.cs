using System.Drawing;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class BadgeFormPlacementTests
{
    // 画面移動時はWindowsの推奨サイズで上書きされるため、置き直しで実測値に戻る必要がある。
    [Fact]
    public void ApplyPlacement_RestoresMeasuredSize()
    {
        using var badge = new BadgeForm();
        var expected = BadgeForm.MeasureBadgeSize(badge.Font, BadgeForm.BadgeText);
        badge.Size = new Size(expected.Width + 50, expected.Height + 20);

        badge.ApplyPlacement(AppConfig.Default);

        Assert.Equal(expected, badge.Size);
    }
}
