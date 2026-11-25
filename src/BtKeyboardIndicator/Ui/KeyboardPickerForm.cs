using BtKeyboardIndicator.Bluetooth;

namespace BtKeyboardIndicator.Ui;

public sealed class KeyboardPickerForm : Form
{
    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly Button _ok = new() { Text = "OK", DialogResult = DialogResult.OK, Width = 80 };
    private readonly IReadOnlyList<KeyboardInfo> _items;

    public KeyboardInfo? Selected => _list.SelectedIndex >= 0 ? _items[_list.SelectedIndex] : null;

    public KeyboardPickerForm(IReadOnlyList<KeyboardInfo> items)
    {
        _items = items;
        Text = "監視するキーボードを選択";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 220);

        var cancel = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, Width = 90 };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 40, Padding = new Padding(8),
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(_ok);

        if (items.Count == 0)
        {
            Controls.Add(new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Text = "ペアリング済みのキーボードが見つかりません",
            });
            _ok.Enabled = false;
        }
        else
        {
            foreach (var item in items) _list.Items.Add(item.Name);
            _list.SelectedIndex = 0;
            _list.DoubleClick += (_, _) => { if (_list.SelectedIndex >= 0) DialogResult = DialogResult.OK; };
            Controls.Add(_list);
        }
        Controls.Add(buttons);
        AcceptButton = _ok;
        CancelButton = cancel;
    }
}
