using System.Drawing;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator.Tests;

public class BadgePlacementTests
{
    private static readonly Rectangle Work = new(0, 0, 1920, 1040);
    private static readonly Size Badge = new(60, 28);

    [Theory]
    [InlineData(BadgeCorner.TopLeft, 12, 12)]
    [InlineData(BadgeCorner.TopRight, 1848, 12)]
    [InlineData(BadgeCorner.BottomLeft, 12, 1000)]
    [InlineData(BadgeCorner.BottomRight, 1848, 1000)]
    public void Compute_PlacesBadgeInCorner(BadgeCorner corner, int x, int y)
    {
        Assert.Equal(new Point(x, y), BadgePlacement.Compute(Work, Badge, corner, 12));
    }

    [Fact]
    public void Compute_NonZeroWorkAreaOrigin_IsOffsetByOrigin()
    {
        var second = new Rectangle(1920, 0, 1920, 1040);
        Assert.Equal(new Point(1920 + 12, 12), BadgePlacement.Compute(second, Badge, BadgeCorner.TopLeft, 12));
    }

    [Fact]
    public void Compute_HugeMargin_IsClampedInsideWorkArea()
    {
        var p = BadgePlacement.Compute(Work, Badge, BadgeCorner.BottomRight, 2000);
        Assert.InRange(p.X, Work.Left, Work.Right - Badge.Width);
        Assert.InRange(p.Y, Work.Top, Work.Bottom - Badge.Height);
    }
}
