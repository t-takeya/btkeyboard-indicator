using System.Drawing;
using BtKeyboardIndicator.Bluetooth;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Core;
using Microsoft.Win32;

namespace BtKeyboardIndicator.Ui;

public sealed class BadgeForm : Form, IIndicatorView
{
    private const int WS_EX_TOPMOST = 0x8;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_LAYERED = 0x80000;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    public const string BadgeText = "KB 接続中";
    public const TextFormatFlags TextFlags =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

    private AppConfig _config = AppConfig.Default;

    // 固定サイズだと高DPIで文字が大きくなったときに切れるため、実測した文字サイズから決める。
    public static Size MeasureBadgeSize(Font font, string text)
    {
        var textSize = TextRenderer.MeasureText(text, font, Size.Empty, TextFlags);
        return new Size(textSize.Width + 24, textSize.Height + 12);
    }

    public BadgeForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(0, 120, 212);
        Size = MeasureBadgeSize(Font, BadgeText);
        Opacity = 0.85;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Size = MeasureBadgeSize(Font, BadgeText);
        if (Visible) ApplyPlacement(_config);
    }

    // Form.TopMostはShowWithoutActivationを無視してフォーカスを奪うことがあるため、拡張スタイルで最前面にする。
    // クリックとフォーカスを奪うと、背後の作業を妨げるため。
    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED;
            return cp;
        }
    }

    public void ApplyPlacement(AppConfig config)
    {
        _config = config;
        // 画面移動時にWindowsの推奨サイズで上書きされるため、置く前に測り直す。
        Size = MeasureBadgeSize(Font, BadgeText);
        var workArea = DisplaySelection.Resolve(DisplaySelection.Current(), config.Display)?.WorkingArea
            ?? new Rectangle(0, 0, 1280, 720);
        Location = BadgePlacement.Compute(workArea, Size, config.Corner, config.Margin);
    }

    public void ShowState(WatchState state)
    {
        if (state == WatchState.Connected)
        {
            ApplyPlacement(_config);
            if (!Visible)
            {
                Show();
                // 表示して初めて移動先の拡大率が反映されることがあるため、確定したサイズで置き直す。
                ApplyPlacement(_config);
            }
        }
        else if (Visible)
        {
            Hide();
        }
    }

    // 拡大率の違う画面へ移るとWindowsの推奨位置が適用され四隅からずれるため、その後で置き直す。
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (IsHandleCreated && !IsDisposed) BeginInvoke(() => ApplyPlacement(_config));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, BadgeText, Font, ClientRectangle, Color.White, TextFlags);
    }

    // この通知は別スレッドから来るため、UIスレッドへ戻して配置し直す。
    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed) BeginInvoke(() => ApplyPlacement(_config));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        base.Dispose(disposing);
    }
}

