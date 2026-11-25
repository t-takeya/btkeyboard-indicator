using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Foundation;

namespace BtKeyboardIndicator.Bluetooth;

public sealed class WinRtKeyboardWatcher : IKeyboardWatcher
{
    private static readonly Guid HidServiceUuid = new("00001812-0000-1000-8000-00805f9b34fb");
    private const string LeIdPrefix = "BluetoothLE#";
    private const uint PeripheralMajorClass = 5;
    private const uint KeyboardBit = 0x40;

    private readonly ConnectionStateGate _gate = new();
    private BluetoothDevice? _classic;
    private BluetoothLEDevice? _le;
    private TypedEventHandler<BluetoothDevice, object>? _classicHandler;
    private TypedEventHandler<BluetoothLEDevice, object>? _leHandler;

    public event Action<WatchState>? StateChanged;
    public WatchState State => _gate.State;

    public async Task StartAsync(string? deviceId)
    {
        Detach();
        var generation = _gate.Reset(WatchState.NotConfigured);
        if (deviceId == null) return;

        // ペアリング解除などで取得できない場合も、常駐を止めず「未選択」として扱う。
        try
        {
            if (deviceId.StartsWith(LeIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var device = await BluetoothLEDevice.FromIdAsync(deviceId);
                if (device == null) return;
                // await中に別のStartAsyncが走った場合、このデバイスは不要なので捨てる。
                if (!_gate.TryApply(generation, () => Map(device.ConnectionStatus), out _))
                {
                    device.Dispose();
                    return;
                }
                _le = device;
                _leHandler = (sender, _) => Update(generation, () => Map(sender.ConnectionStatus));
                device.ConnectionStatusChanged += _leHandler;
            }
            else
            {
                var device = await BluetoothDevice.FromIdAsync(deviceId);
                if (device == null) return;
                if (!_gate.TryApply(generation, () => Map(device.ConnectionStatus), out _))
                {
                    device.Dispose();
                    return;
                }
                _classic = device;
                _classicHandler = (sender, _) => Update(generation, () => Map(sender.ConnectionStatus));
                device.ConnectionStatusChanged += _classicHandler;
            }
        }
        catch (Exception)
        {
            Detach();
            _gate.Reset(WatchState.NotConfigured);
        }
    }
    public async Task<IReadOnlyList<KeyboardInfo>> ListPairedKeyboardsAsync()
    {
        var result = new List<KeyboardInfo>();

        foreach (var info in await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(true)))
        {
            try
            {
                using var device = await BluetoothDevice.FromIdAsync(info.Id);
                if (device != null && IsClassicKeyboard(device.ClassOfDevice))
                    result.Add(new KeyboardInfo(info.Id, $"{device.Name} (Classic)"));
            }
            catch (Exception) { }
        }

        foreach (var info in await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)))
        {
            try
            {
                using var device = await BluetoothLEDevice.FromIdAsync(info.Id);
                if (device != null && await IsLeKeyboardAsync(device))
                    result.Add(new KeyboardInfo(info.Id, $"{device.Name} (LE)"));
            }
            catch (Exception) { }
        }

        return result;
    }

    private static bool IsClassicKeyboard(BluetoothClassOfDevice cod)
        => ((cod.RawValue >> 8) & 0x1F) == PeripheralMajorClass && (cod.RawValue & KeyboardBit) != 0;

    private static async Task<bool> IsLeKeyboardAsync(BluetoothLEDevice device)
    {
        var appearance = device.Appearance;
        if (appearance.Category == BluetoothLEAppearanceCategories.HumanInterfaceDevice
            && appearance.SubCategory == BluetoothLEAppearanceSubcategories.Keyboard)
            return true;

        // Appearanceを公開しない機種があるため、未設定のときだけHIDサービスの有無で補う。
        if (appearance.RawValue != 0) return false;
        var services = await device.GetGattServicesForUuidAsync(HidServiceUuid, BluetoothCacheMode.Cached);
        var hasHid = services.Status == GattCommunicationStatus.Success && services.Services.Count > 0;
        foreach (var s in services.Services) s.Dispose();
        return hasHid;
    }

    private static WatchState Map(BluetoothConnectionStatus status)
        => status == BluetoothConnectionStatus.Connected ? WatchState.Connected : WatchState.Disconnected;

    private void Update(long generation, Func<WatchState> read)
    {
        if (_gate.TryApply(generation, read, out var state)) StateChanged?.Invoke(state);
    }

    private void Detach()
    {
        if (_le != null)
        {
            _le.ConnectionStatusChanged -= _leHandler;
            _le.Dispose();
            _le = null;
        }
        if (_classic != null)
        {
            _classic.ConnectionStatusChanged -= _classicHandler;
            _classic.Dispose();
            _classic = null;
        }
    }
    public void Dispose() => Detach();
}

