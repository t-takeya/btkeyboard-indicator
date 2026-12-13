using System.Text.Json;
using System.Text.Json.Serialization;

namespace BtKeyboardIndicator.Config;

public enum BadgeCorner { TopLeft, TopRight, BottomLeft, BottomRight }

public record AppConfig(string? DeviceId, BadgeCorner Corner, int Margin, string? Display = null)
{
    public static AppConfig Default { get; } = new(null, BadgeCorner.BottomRight, 15);
}

public static class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BtKeyboardIndicator", "config.json");

    private static string TempPath(string path) => path + ".tmp";

    public static AppConfig Load(string path)
    {
        // 常駐アプリなので、設定が壊れていても起動不能にならないよう既定値へ戻す。
        try
        {
            // 差し替えの失敗でconfig.jsonが消えた場合は、書き終えてある一時ファイルから復旧する。
            var source = File.Exists(path) ? path : TempPath(path);
            if (!File.Exists(source)) return AppConfig.Default;
            return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(source), Options) ?? AppConfig.Default;
        }
        catch (Exception)
        {
            return AppConfig.Default;
        }
    }

    public static void Save(string path, AppConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // 直接上書きすると中断時に壊れて次回が既定値になるため、書き終えた一時ファイルと差し替える。
        var temp = TempPath(path);
        // 一時ファイルが唯一の設定になっている場合に、上書きで失わないようにする。
        if (!File.Exists(path) && File.Exists(temp)) File.Move(temp, path);
        using (var stream = File.Create(temp))
        {
            JsonSerializer.Serialize(stream, config, Options);
            // 電源断で中身が空のまま差し替わらないよう、先にディスクへ書き切る。
            stream.Flush(flushToDisk: true);
        }
        // File.Moveは読み取り中のファイル(ウイルス対策など)を差し替えられないため、既存があればReplaceを使う。
        if (File.Exists(path)) File.Replace(temp, path, destinationBackupFileName: null);
        else File.Move(temp, path);
    }
}
