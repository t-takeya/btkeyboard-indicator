using System.Drawing;
using BtKeyboardIndicator.Config;

namespace BtKeyboardIndicator.Ui;

public static class BadgePlacement
{
    public static Point Compute(Rectangle workArea, Size badge, BadgeCorner corner, int margin)
    {
        var left = workArea.Left + margin;
        var right = workArea.Right - badge.Width - margin;
        var top = workArea.Top + margin;
        var bottom = workArea.Bottom - badge.Height - margin;

        var x = corner is BadgeCorner.TopLeft or BadgeCorner.BottomLeft ? left : right;
        var y = corner is BadgeCorner.TopLeft or BadgeCorner.TopRight ? top : bottom;

        // 作業領域より大きい余白でも、バッジが画面外へ消えないようにする。
        x = Math.Clamp(x, workArea.Left, Math.Max(workArea.Left, workArea.Right - badge.Width));
        y = Math.Clamp(y, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - badge.Height));
        return new Point(x, y);
    }
}
