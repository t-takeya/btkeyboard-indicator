using BtKeyboardIndicator.Bluetooth;
using BtKeyboardIndicator.Config;

namespace BtKeyboardIndicator.Core;

public interface IIndicatorView
{
    void ShowState(WatchState state);
}

public class IndicatorController
{
    private readonly IKeyboardWatcher _watcher;
    private readonly IIndicatorView _view;
    private readonly Action<Action> _postToUi;

    public IndicatorController(IKeyboardWatcher watcher, IIndicatorView view, Action<Action> postToUi)
    {
        _watcher = watcher;
        _view = view;
        _postToUi = postToUi;
        // watcherのイベントは任意スレッドで来るため、UI操作は必ずpostToUiを経由させる。
        // 通知値は使わず実行時点の状態を読み直す。別スレッド由来の古い値で表示が逆転しないようにするため。
        _watcher.StateChanged += _ => _postToUi(() => _view.ShowState(_watcher.State));
    }

    public async Task StartAsync(AppConfig config)
    {
        await _watcher.StartAsync(config.DeviceId);
        _postToUi(() => _view.ShowState(_watcher.State));
    }

    public async Task SelectKeyboardAsync(KeyboardInfo keyboard, AppConfig current, Action<AppConfig> save)
    {
        var updated = current with { DeviceId = keyboard.Id };
        save(updated);
        await StartAsync(updated);
    }
}

