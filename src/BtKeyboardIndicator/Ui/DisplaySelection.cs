using System.Drawing;

namespace BtKeyboardIndicator.Ui;

// Screenはテストで生成できないため、必要な値だけを持つ型に写し取る。
public record DisplayInfo(string DeviceName, Rectangle Bounds, Rectangle WorkingArea, bool IsPrimary, string? MonitorId = null)
{
    // 保存・照合に使う値。モニターIDが取れない場合だけ、番号が入れ替わりうるデバイス名で代用する。
    public string Key => MonitorId ?? DeviceName;
}

public static class DisplaySelection
{
    public static IReadOnlyList<DisplayInfo> Current()
    {
        var displays = Screen.AllScreens
            .Select(s => new DisplayInfo(s.DeviceName, s.Bounds, s.WorkingArea, s.Primary, MonitorIdProvider.Get(s.DeviceName)))
            .ToArray();

        // 同型番を同じポート位置で見分けられない場合にIDが衝突するため、衝突したものはデバイス名で区別する。
        var duplicated = displays.Where(d => d.MonitorId != null)
            .GroupBy(d => d.MonitorId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return displays.Select(d => d.MonitorId != null && duplicated.Contains(d.MonitorId) ? d with { MonitorId = null } : d).ToArray();
    }

    // 保存した画面が外れている間もバッジが見えるよう、メインへ退避する。
    // 旧版はデバイス名を保存していたため、モニターIDで一致しなければデバイス名でも探す。
    public static DisplayInfo? Resolve(IReadOnlyList<DisplayInfo> displays, string? saved)
        => displays.FirstOrDefault(d => d.MonitorId != null && d.MonitorId == saved)
           ?? displays.FirstOrDefault(d => d.DeviceName == saved)
           ?? displays.FirstOrDefault(d => d.IsPrimary);

    public static string Label(DisplayInfo display)
    {
        var name = display.DeviceName;
        var digits = name[name.TrimEnd("0123456789".ToCharArray()).Length..];
        var label = $"ディスプレイ{(digits.Length > 0 ? digits : name)} ({display.Bounds.Width}x{display.Bounds.Height})";
        return display.IsPrimary ? label + " - メイン" : label;
    }
}
