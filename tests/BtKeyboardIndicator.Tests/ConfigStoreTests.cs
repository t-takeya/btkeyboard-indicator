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

    [Fact]
    public void Save_CreatesMissingDirectory()
    {
        var path = Path.Combine(_dir, "a", "b", "config.json");
        ConfigStore.Save(path, Defaults);
        Assert.True(File.Exists(path));
    }
}
