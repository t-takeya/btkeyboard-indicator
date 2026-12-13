using System.Drawing;
using System.Drawing.Drawing2D;
using BtKeyboardIndicator.Bluetooth;
using BtKeyboardIndicator.Config;
using BtKeyboardIndicator.Core;

namespace BtKeyboardIndicator.Ui;

public sealed class TrayController : IIndicatorView, IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _startupItem;
    private readonly Icon _connectedIcon = CreateIcon(Color.FromArgb(0, 120, 212));
    private readonly Icon _idleIcon = CreateIcon(Color.Gray);

    private readonly Dictionary<BadgeCorner, ToolStripMenuItem> _cornerItems = new();
    private BadgeCorner _corner = BadgeCorner.BottomRight;

    public static IReadOnlyList<int> MarginChoices { get; } = Enumerable.Range(1, 10).Select(i => i * 10).ToArray();
    private readonly Dictionary<int, ToolStripMenuItem> _marginItems = new();
    private int _margin = AppConfig.Default.Margin;

    private readonly Func<IReadOnlyList<DisplayInfo>> _displays;
    private readonly ToolStripMenuItem _displayMenu = new("表示先ディスプレイ");
    private readonly Dictionary<string, ToolStripMenuItem> _displayItems = new();
    private string? _display;

    public event Action<string?>? DisplaySelected;
    public event Action? PickKeyboardRequested;
    public event Action? ExitRequested;
    public event Action<bool>? StartupToggled;
    public event Action<BadgeCorner>? CornerSelected;
    public event Action<int>? MarginSelected;

    internal IReadOnlyDictionary<BadgeCorner, ToolStripMenuItem> CornerItems => _cornerItems;
    internal IReadOnlyDictionary<int, ToolStripMenuItem> MarginItems => _marginItems;

    // 起動時に保存済みの設定を反映するための入口。ユーザー操作ではないのでイベントは発火しない。
    public BadgeCorner Corner
    {
        get => _corner;
        set
        {
            _corner = value;
            foreach (var (corner, item) in _cornerItems) item.Checked = corner == value;
        }
    }

    // 手で編集した選択肢外の値も尊重するため、該当項目が無ければチェックを外すだけで値は変えない。
    public int Margin
    {
        get => _margin;
        set
        {
            _margin = value;
            foreach (var (margin, item) in _marginItems) item.Checked = margin == value;
        }
    }

    internal IReadOnlyDictionary<string, ToolStripMenuItem> DisplayItems => _displayItems;

    public string? Display
    {
        get => _display;
        set
        {
            _display = value;
            CheckDisplay(_displays());
        }
    }

    // 画面の抜き差しで候補が変わるため、項目は使い回さず作り直す。
    internal void RefreshDisplays()
    {
        var displays = _displays();
        var old = _displayMenu.DropDownItems.Cast<ToolStripItem>().ToArray();
        _displayMenu.DropDownItems.Clear();
        foreach (var item in old) item.Dispose();
        _displayItems.Clear();

        foreach (var display in displays)
        {
            var item = new ToolStripMenuItem(DisplaySelection.Label(display));
            item.Click += (_, _) =>
            {
                // メインは名前で固定せず、後でメインが切り替わっても追従させる。
                var selected = display.IsPrimary ? null : display.DeviceName;
                Display = selected;
                DisplaySelected?.Invoke(selected);
            };
            _displayItems[display.DeviceName] = item;
            _displayMenu.DropDownItems.Add(item);
        }
        CheckDisplay(displays);
    }

    private void CheckDisplay(IReadOnlyList<DisplayInfo> displays)
    {
        var shown = DisplaySelection.Resolve(displays, _display)?.DeviceName;
        foreach (var (name, item) in _displayItems) item.Checked = name == shown;
    }

    public bool StartupEnabled
    {
        get => _startupItem.Checked;
        set => _startupItem.Checked = value;
    }

    public TrayController(Func<IReadOnlyList<DisplayInfo>>? displays = null)
    {
        _displays = displays ?? DisplaySelection.Current;
        var menu = new ContextMenuStrip();
        menu.Items.Add("キーボードを選び直す", null, (_, _) => PickKeyboardRequested?.Invoke());
        var cornerMenu = new ToolStripMenuItem("バッジの位置");
        foreach (var (corner, label) in new[]
        {
            (BadgeCorner.TopLeft, "左上"), (BadgeCorner.TopRight, "右上"),
            (BadgeCorner.BottomLeft, "左下"), (BadgeCorner.BottomRight, "右下"),
        })
        {
            var item = new ToolStripMenuItem(label);
            item.Click += (_, _) =>
            {
                Corner = corner;
                CornerSelected?.Invoke(corner);
            };
            _cornerItems[corner] = item;
            cornerMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(cornerMenu);
        Corner = _corner;

        var marginMenu = new ToolStripMenuItem("画面端からの余白");
        foreach (var margin in MarginChoices)
        {
            var item = new ToolStripMenuItem($"{margin}px");
            item.Click += (_, _) =>
            {
                Margin = margin;
                MarginSelected?.Invoke(margin);
            };
            _marginItems[margin] = item;
            marginMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(marginMenu);
        Margin = _margin;

        // 子項目が無いサブメニューは開けずDropDownOpeningが起きないので、ここでも一度作る。
        _displayMenu.DropDownOpening += (_, _) => RefreshDisplays();
        RefreshDisplays();
        menu.Items.Add(_displayMenu);

        _startupItem = new ToolStripMenuItem("Windows起動時に自動で起動") { CheckOnClick = true };
        _startupItem.CheckedChanged += (_, _) => StartupToggled?.Invoke(_startupItem.Checked);
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("終了", null, (_, _) => ExitRequested?.Invoke());

        _notifyIcon = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
        ShowState(WatchState.NotConfigured);
    }

    public void ShowState(WatchState state)
    {
        _notifyIcon.Icon = state == WatchState.Connected ? _connectedIcon : _idleIcon;
        _notifyIcon.Text = state switch
        {
            WatchState.Connected => "キーボード: 接続中",
            WatchState.Disconnected => "キーボード: 非接続",
            _ => "キーボード未選択",
        };
    }

    private static Icon CreateIcon(Color body)
    {
        using var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var bodyBrush = new SolidBrush(body);
            g.FillRoundedRectangle(bodyBrush, new Rectangle(0, 3, 16, 10), 2);
            using var keyBrush = new SolidBrush(Color.White);
            for (var row = 0; row < 2; row++)
                for (var col = 0; col < 4; col++)
                    g.FillRectangle(keyBrush, 2 + col * 3, 5 + row * 3, 2, 2);
        }
        var hIcon = bmp.GetHicon();
        try
        {
            // GetHiconで得たハンドルは自動解放されないため、複製してから元を破棄する。
            return (Icon)Icon.FromHandle(hIcon).Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _connectedIcon.Dispose();
        _idleIcon.Dispose();
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush brush, Rectangle r, int radius)
    {
        using var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }
}
