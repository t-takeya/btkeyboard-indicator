using BtKeyboardIndicator.Bluetooth;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Core;
using BtKeyboardIndicator.Startup;
using BtKeyboardIndicator.Ui;

namespace BtKeyboardIndicator;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\BtKeyboardIndicator", out var isFirstInstance);
        if (!isFirstInstance) return;

        ApplicationConfiguration.Initialize();

        var configPath = ConfigStore.DefaultPath;
        var config = ConfigStore.Load(configPath);

        // watcherのイベントは別スレッドから来るため、UIスレッドへ戻す足場として非表示のControlを使う。
        using var uiThreadAnchor = new Control();
        _ = uiThreadAnchor.Handle;

        using var badge = new BadgeForm();
        badge.ApplyPlacement(config);
        using var tray = new TrayController();
        using var watcher = new WinRtKeyboardWatcher();
        var controller = new IndicatorController(
            watcher, new CompositeView(badge, tray), action => uiThreadAnchor.BeginInvoke(action));

        tray.Corner = config.Corner;
        tray.CornerSelected += corner =>
        {
            config = config with { Corner = corner };
            badge.ApplyPlacement(config);
            try { ConfigStore.Save(configPath, config); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "BtKeyboardIndicator"); }
        };

        tray.Margin = config.Margin;
        tray.MarginSelected += margin =>
        {
            config = config with { Margin = margin };
            badge.ApplyPlacement(config);
            try { ConfigStore.Save(configPath, config); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "BtKeyboardIndicator"); }
        };

        tray.Display = config.Display;
        tray.DisplaySelected += display =>
        {
            config = config with { Display = display };
            badge.ApplyPlacement(config);
            try { ConfigStore.Save(configPath, config); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "BtKeyboardIndicator"); }
        };

        tray.StartupEnabled = StartupRegistration.IsEnabled();
        tray.StartupToggled += enabled =>
        {
            if (enabled) StartupRegistration.Enable(Environment.ProcessPath!);
            else StartupRegistration.Disable();
        };
        tray.ExitRequested += Application.ExitThread;

        var pickerOpen = false;
        async Task PickKeyboardAsync()
        {
            // トレイメニューはモーダルの外で押せるため、二重起動でStartAsyncが並走しないようにする。
            if (pickerOpen) return;
            pickerOpen = true;
            try { await PickCoreAsync(); }
            finally { pickerOpen = false; }
        }

        async Task PickCoreAsync()
        {
            var keyboards = await watcher.ListPairedKeyboardsAsync();
            using var dialog = new KeyboardPickerForm(keyboards);
            if (dialog.ShowDialog() == DialogResult.OK && dialog.Selected is { } selected)
            {
                await controller.SelectKeyboardAsync(selected, config, updated =>
                {
                    config = updated;
                    ConfigStore.Save(configPath, updated);
                });
            }
        }

        async void RunGuarded(Func<Task> work)
        {
            try { await work(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "BtKeyboardIndicator"); }
        }

        tray.PickKeyboardRequested += () => RunGuarded(PickKeyboardAsync);
        uiThreadAnchor.BeginInvoke(() => RunGuarded(async () =>
        {
            await controller.StartAsync(config);
            if (config.DeviceId == null) await PickKeyboardAsync();
        }));

        Application.Run(new ApplicationContext());
    }

    private sealed class CompositeView(params IIndicatorView[] views) : IIndicatorView
    {
        public void ShowState(WatchState state)
        {
            foreach (var view in views) view.ShowState(state);
        }
    }
}

