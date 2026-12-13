using System.Drawing;

namespace BtKeyboardIndicator.Ui;

// Screenはテストで生成できないため、必要な値だけを持つ型に写し取る。
public record DisplayInfo(string DeviceName, Rectangle Bounds, Rectangle WorkingArea, bool IsPrimary);

public static class DisplaySelection
{
    public static IReadOnlyList<DisplayInfo> Current()
        => Screen.AllScreens.Select(s => new DisplayInfo(s.DeviceName, s.Bounds, s.WorkingArea, s.Primary)).ToArray();

    // 保存した画面が外れている間もバッジが見えるよう、メインへ退避する。
    public static DisplayInfo? Resolve(IReadOnlyList<DisplayInfo> displays, string? saved)
        => displays.FirstOrDefault(d => d.DeviceName == saved)
           ?? displays.FirstOrDefault(d => d.IsPrimary);

    public static string Label(DisplayInfo display)
    {
        var name = display.DeviceName;
        var digits = name[name.TrimEnd("0123456789".ToCharArray()).Length..];
        var label = $"ディスプレイ{(digits.Length > 0 ? digits : name)} ({display.Bounds.Width}x{display.Bounds.Height})";
        return display.IsPrimary ? label + " - メイン" : label;
    }
}
