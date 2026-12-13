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

    public static AppConfig Load(string path)
    {
        // 常駐アプリなので、設定が壊れていても起動不能にならないよう既定値へ戻す。
        try
        {
            if (!File.Exists(path)) return AppConfig.Default;
            return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), Options) ?? AppConfig.Default;
        }
        catch (Exception)
        {
            return AppConfig.Default;
        }
    }

    public static void Save(string path, AppConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(config, Options));
    }
}
