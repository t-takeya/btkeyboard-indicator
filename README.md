# BtKeyboardIndicator

接続先を切り替えられるBluetoothキーボードが、いま**このPCに接続中か**を、画面上で常に確認できるWindows常駐アプリです。

- 接続中: 画面右下に青い「KB 接続中」バッジを表示し、トレイアイコンを青にします。
- 非接続: バッジを消し、トレイアイコンをグレーにします。
- バッジはクリックもフォーカスも奪わないので、作業の邪魔になりません。

## 動作環境

- Windows 11
- ビルドには .NET 8 SDK が必要です。

## ビルドと起動

```powershell
dotnet build -c Release
src\BtKeyboardIndicator\bin\Release\net8.0-windows10.0.19041.0\BtKeyboardIndicator.exe
```

## 使い方

1. 初回起動時に、ペアリング済みキーボードの一覧が表示されます。監視する1台を選んで OK を押します。選択は保存されます。
2. 以降は、キーボードの接続先を切り替えると、数秒以内にバッジとトレイアイコンが変わります。
3. トレイアイコンの右クリックメニューから、次の操作ができます。
   - キーボードを選び直す
   - Windows起動時に自動で起動する(ON/OFF)
   - 終了

キーボードが見つからない、または未選択のときは、バッジは出ず、トレイアイコンはグレーでツールチップに「キーボード未選択」と表示されます。

## 設定ファイル

`%APPDATA%\BtKeyboardIndicator\config.json` に保存されます。ファイルが無い、または壊れている場合は既定値で起動します。

```json
{
  "DeviceId": "BluetoothLE#...",
  "Corner": "BottomRight",
  "Margin": 12
}
```

| 項目 | 説明 |
|---|---|
| `DeviceId` | 監視するキーボードのID。通常は選択ダイアログが設定します。 |
| `Corner` | バッジの位置。`TopLeft` / `TopRight` / `BottomLeft` / `BottomRight` |
| `Margin` | 画面端(作業領域)からの余白(px) |

位置を変えるには、アプリを終了してから `Corner` を編集し、再起動してください。

## 仕組み

接続状態はWindowsのBluetooth API(WinRT)の接続状態変更イベントで検知します。ポーリングはしません。ペアリングの有無ではなく、接続状態を見ます。

```
src/BtKeyboardIndicator/
  Bluetooth/   WinRTによる一覧取得と接続監視、状態ゲート
  Core/        接続状態から表示への制御
  Config/      設定の読み書き
  Ui/          バッジ、トレイ、選択ダイアログ、配置計算
  Startup/     自動起動(HKCU Run)の登録
tests/         xUnitによる単体テスト
```

## テスト

```powershell
dotnet test
```

WinRT、バッジの見た目、トレイは実機での手動確認が前提で、自動テストの対象外です。

## 既知の制限

- 監視できるキーボードは1台のみです。
- バッジは固定サイズ(84x26)のため、150%以上のDPIでは文字が切れることがあります。
- タスクバーの移動や自動非表示を切り替えても、表示中のバッジは再配置されません(次に接続状態が変わると位置が更新されます)。
