using BtKeyboardIndicator.Config;

namespace BtKeyboardIndicator.Tests;

public class ConfigStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "btki-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static readonly AppConfig Defaults = new(null, BadgeCorner.BottomRight, 15);

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        Assert.Equal(Defaults, ConfigStore.Load(Path.Combine(_dir, "none.json")));
    }

    [Fact]
    public void Load_CorruptJson_ReturnsDefaults()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, "{not json");
        Assert.Equal(Defaults, ConfigStore.Load(path));
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var path = Path.Combine(_dir, "config.json");
        var config = new AppConfig("dev1", BadgeCorner.TopLeft, 20);
        ConfigStore.Save(path, config);
        Assert.Equal(config, ConfigStore.Load(path));
    }

    [Fact]
    public void SaveThenLoad_RoundTripsDisplay()
    {
        var path = Path.Combine(_dir, "config.json");
        var config = Defaults with { Display = @"\\.\DISPLAY2" };
        ConfigStore.Save(path, config);
        Assert.Equal(config, ConfigStore.Load(path));
    }

    [Fact]
    public void Load_ConfigWithoutDisplay_ReadsAsNull()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, """{"DeviceId":"dev1","Corner":"TopLeft","Margin":20}""");
        Assert.Equal(new AppConfig("dev1", BadgeCorner.TopLeft, 20), ConfigStore.Load(path));
    }

    // 書き込み中断で壊れないよう、元のファイルは書き換えず丸ごと差し替える。
    [Fact]
    public void Save_ReplacesFileWithoutModifyingPreviousContent()
    {
        var path = Path.Combine(_dir, "config.json");
        ConfigStore.Save(path, Defaults);
        var before = File.ReadAllText(path);

        using var previous = new StreamReader(
            new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        ConfigStore.Save(path, Defaults with { Display = @"\\.\DISPLAY2" });

        Assert.Equal(before, previous.ReadToEnd());
        Assert.Equal(@"\\.\DISPLAY2", ConfigStore.Load(path).Display);
    }

    // File.Replaceは失敗時にconfig.jsonが消え、一時ファイルだけが残ることがある。
    [Fact]
    public void Load_OnlyStagedFileRemains_RecoversIt()
    {
        var path = Path.Combine(_dir, "config.json");
        var config = new AppConfig("dev1", BadgeCorner.TopLeft, 20);
        ConfigStore.Save(path, config);
        File.Move(path, path + ".tmp");

        Assert.Equal(config, ConfigStore.Load(path));
    }

    [Fact]
    public void Save_OnlyStagedFileRemains_DoesNotOverwriteIt()
    {
        var path = Path.Combine(_dir, "config.json");
        ConfigStore.Save(path, Defaults);
        File.Move(path, path + ".tmp");
        var before = File.ReadAllText(path + ".tmp");

        using var staged = new StreamReader(
            new FileStream(path + ".tmp", FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        ConfigStore.Save(path, Defaults with { Margin = 30 });

        Assert.Equal(before, staged.ReadToEnd());
        Assert.Equal(30, ConfigStore.Load(path).Margin);
    }

    [Fact]
    public void Save_CreatesMissingDirectory()
    {
        var path = Path.Combine(_dir, "a", "b", "config.json");
        ConfigStore.Save(path, Defaults);
        Assert.True(File.Exists(path));
    }
}
