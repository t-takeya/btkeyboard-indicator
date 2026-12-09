# BtKeyboardIndicator

接続先を切り替えられるBluetoothキーボードが、いま**このPCに接続中か**を、画面上で常に確認できるWindows常駐アプリです。

- 接続中: 画面右下に青い「KB 接続中」バッジを表示し、トレイアイコンを青にします。
- 非接続: バッジを消し、トレイアイコンをグレーにします。
- バッジはクリックもフォーカスも奪わないので、作業の邪魔になりません。

## 動作環境

- Windows 11
- 実行には .NET 10 Desktop Runtime が必要です。
- ビルドには .NET 10 SDK が必要です。

## ビルドと起動

```powershell
dotnet build -c Release
src\BtKeyboardIndicator\bin\Release\net10.0-windows10.0.19041.0\BtKeyboardIndicator.exe
```

## インストーラーの作成

管理者権限なしでユーザー領域(`%LOCALAPPDATA%\Programs`)に入るインストーラーを作成します。Inno Setup 6(`winget install JRSoftware.InnoSetup`)が必要です。

```powershell
pwsh installer\build-installer.ps1 -Version 1.0.0
```

`artifacts\BtKeyboardIndicator-Setup-<バージョン>.exe` が出力されます。スタートメニューへの登録とアンインストールに対応しています。設定ファイルはアンインストール後も残ります。

## 使い方

1. 初回起動時に、ペアリング済みキーボードの一覧が表示されます。監視する1台を選んで OK を押します。選択は保存されます。
2. 以降は、キーボードの接続先を切り替えると、数秒以内にバッジとトレイアイコンが変わります。
3. トレイアイコンの右クリックメニューから、次の操作ができます。
   - キーボードを選び直す
   - バッジの位置を変える(左上、右上、左下、右下)
   - 画面端からの余白を変える(10px〜100px、10px刻み)
   - Windows起動時に自動で起動する(ON/OFF)
   - 終了

キーボードが見つからない、または未選択のときは、バッジは出ず、トレイアイコンはグレーでツールチップに「キーボード未選択」と表示されます。

## 設定ファイル

`%APPDATA%\BtKeyboardIndicator\config.json` に保存されます。ファイルが無い、または壊れている場合は既定値で起動します。

```json
{
  "DeviceId": "BluetoothLE#...",
  "Corner": "BottomRight",
  "Margin": 15
}
```

| 項目 | 説明 |
| --- | --- |
| `DeviceId` | 監視するキーボードのID。通常は選択ダイアログが設定します。 |
| `Corner` | バッジの位置。`TopLeft` / `TopRight` / `BottomLeft` / `BottomRight`。トレイメニューからも変更できます。 |
| `Margin` | 画面端(作業領域)からの余白(px)。既定値は15。トレイメニューからも変更できます。 |

位置と余白はトレイメニューから変更でき、すぐに反映されます。メニューの選択肢(10px刻み)に無い余白を使いたい場合は、アプリを終了してからファイルを編集し、再起動してください。その場合、メニューの余白にはチェックが付きません。

## 仕組み

接続状態はWindowsのBluetooth API(WinRT)の接続状態変更イベントで検知します。ポーリングはしません。ペアリングの有無ではなく、接続状態を見ます。

画面の拡大率はディスプレイごとに扱います(PerMonitorV2)。拡大率が異なる複数のディスプレイでも、トレイメニューが正しく表示されます。バッジはプライマリ画面にのみ表示し、大きさは文字の実測サイズから決めるので、高DPIでも文字が切れません。

```text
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
- タスクバーの移動や自動非表示を切り替えても、表示中のバッジは再配置されません(次に接続状態が変わると位置が更新されます)。
