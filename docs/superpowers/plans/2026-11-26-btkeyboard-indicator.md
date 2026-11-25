# Bluetoothキーボード接続インジケータ Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 指定したBluetoothキーボードがこのPCに接続中かを、トレイアイコンと画面隅のバッジで常時表示するWindows常駐アプリを作る。

**Architecture:** 純粋なロジック(設定、バッジ配置計算、状態から表示への制御)とWinRT/WinForms依存部分を分離する。前者はxUnitで単体テストし、後者は実機で手動確認する。接続状態はWinRTの接続状態変更イベントで受け取り、UIスレッドへ戻して反映する。

**Tech Stack:** C# / .NET 8 (`net8.0-windows10.0.19041.0`、WinRT投影はSDK内蔵)、WinForms、xUnit。

**Spec:** `docs/superpowers/specs/2026-11-26-btkeyboard-indicator-design.md`

## Global Constraints

- 対象OSはWindows 11。.NET 8 SDK使用。
- 判定するのは「接続状態」であり、ペアリングの有無ではない。
- 常時ポーリングはしない。イベント駆動を基本とし、起動時に現在状態を1回取得する。
- 監視対象は1台のみ。キーボード以外のBluetooth機器は扱わない。
- バッジは枠なし・常に最前面・クリック透過・フォーカスを奪わない・タスクバーに出ない。
- 設定はJSONファイルに保存する。位置(画面隅)は設定で変更可能。
- 自動起動はユーザー単位のスタートアップ登録(HKCU Run)で行う。
- トレイアイコンは接続中が緑、非接続がグレー。バッジは接続中のみ表示。
- コード内コメントは「なぜ」のみ書く。
- git commit / push は依頼があるまで行わない(本プロジェクトはgit未初期化)。各タスクの区切りはビルドとテストの成功とする。
- xUnit等のNuGetパッケージ追加は、事前にユーザーの確認を得てから行う。

## Review Focus

- 起動時にキーボードが別のPCへ接続されている: バッジは出さず、トレイはグレー。
- 接続・切断が短時間に連続する: 最後の状態が表示に残り、UIスレッド違反で落ちない。
- 設定済みデバイスがペアリング解除されて見つからない: 落ちずに「未選択」状態になり、トレイメニューから選び直せる。
- 設定ファイルが無い・壊れている: 既定値で起動し、落ちない。
- マルチモニタ・DPI・タスクバー位置が違う: バッジはプライマリ画面の作業領域内に収まる。

---

## File Structure

```
BtKeyboardIndicator.sln
src/BtKeyboardIndicator/
  BtKeyboardIndicator.csproj
  Program.cs                      起動と配線のみ
  Config/AppConfig.cs             設定モデル + ConfigStore
  Ui/BadgePlacement.cs            バッジ位置の純粋関数
  Ui/BadgeForm.cs                 クリック透過バッジ
  Ui/TrayController.cs            トレイアイコンとメニュー
  Ui/KeyboardPickerForm.cs        キーボード選択ダイアログ
  Bluetooth/IKeyboardWatcher.cs   監視の抽象 + KeyboardInfo
  Bluetooth/WinRtKeyboardWatcher.cs  WinRT実装
  Core/IndicatorController.cs     接続状態 -> 表示の制御(純粋)
  Startup/StartupRegistration.cs  HKCU Run の登録/解除
tests/BtKeyboardIndicator.Tests/
  BtKeyboardIndicator.Tests.csproj
  ConfigStoreTests.cs
  BadgePlacementTests.cs
  IndicatorControllerTests.cs
```

---

### Task 1: プロジェクト雛形と設定

**Files:**
- Create: `BtKeyboardIndicator.sln`, `src/BtKeyboardIndicator/BtKeyboardIndicator.csproj`, `tests/BtKeyboardIndicator.Tests/BtKeyboardIndicator.Tests.csproj`
- Create: `src/BtKeyboardIndicator/Config/AppConfig.cs`
- Test: `tests/BtKeyboardIndicator.Tests/ConfigStoreTests.cs`

**Interfaces:**
- Produces:
  - `enum BadgeCorner { TopLeft, TopRight, BottomLeft, BottomRight }`
  - `record AppConfig(string? DeviceId, BadgeCorner Corner, int Margin)`、既定値は `DeviceId=null, Corner=BottomRight, Margin=12`
  - `static class ConfigStore { static string DefaultPath { get; }  static AppConfig Load(string path);  static void Save(string path, AppConfig config); }`
  - `DefaultPath` は `%APPDATA%\BtKeyboardIndicator\config.json`

- [ ] **Step 1: ユーザーにxUnit(`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`)の追加可否を確認する**

承認が出るまでテストプロジェクトのパッケージ参照は追加しない。

- [ ] **Step 2: ソリューションと2つのcsprojを作る**

アプリは `OutputType=WinExe`、`UseWindowsForms=true`、`TargetFramework=net8.0-windows10.0.19041.0`、`Nullable=enable`。テストはアプリを参照する。

- [ ] **Step 3: 失敗するテストを書く(`ConfigStoreTests.cs`)**

- `Load_MissingFile_ReturnsDefaults`: 存在しないパス -> `new AppConfig(null, BadgeCorner.BottomRight, 12)` と等しい
- `Load_CorruptJson_ReturnsDefaults`: 中身が `{not json` -> 既定値
- `SaveThenLoad_RoundTrips`: `new AppConfig("dev1", BadgeCorner.TopLeft, 20)` を保存後に読むと等しい
- `Save_CreatesMissingDirectory`: 存在しない親ディレクトリを含むパスへ保存できる

- [ ] **Step 4: `dotnet test` で失敗を確認する**

Expected: コンパイルエラーまたはFAIL(型未定義)。

- [ ] **Step 5: `AppConfig.cs` を実装する**

`System.Text.Json` を使う。`Load` は例外を握りつぶして既定値を返す(破損設定で常駐アプリが起動不能になるのを避けるため)。`BadgeCorner` は文字列でシリアライズする。

- [ ] **Step 6: `dotnet test` で全件PASSを確認する**

---

### Task 2: バッジ位置の計算

**Files:**
- Create: `src/BtKeyboardIndicator/Ui/BadgePlacement.cs`
- Test: `tests/BtKeyboardIndicator.Tests/BadgePlacementTests.cs`

**Interfaces:**
- Consumes: `BadgeCorner` (Task 1)
- Produces: `static class BadgePlacement { static Point Compute(Rectangle workArea, Size badge, BadgeCorner corner, int margin); }`

- [ ] **Step 1: 失敗するテストを書く**

`workArea=(0,0,1920,1040)`、`badge=(60,28)`、`margin=12` で:
- `TopLeft` -> `(12,12)`
- `TopRight` -> `(1848,12)`
- `BottomLeft` -> `(12,1000)`
- `BottomRight` -> `(1848,1000)`

作業領域の原点が非ゼロ (`(1920,0,1920,1040)`) でも、原点を加味した位置になる。`margin` が大きすぎて作業領域からはみ出す場合 (`margin=2000`) も、結果が作業領域内にクランプされる。

- [ ] **Step 2: `dotnet test --filter BadgePlacementTests` で失敗を確認する**

- [ ] **Step 3: `Compute` を実装する**

結果は `workArea` 内にクランプする。作業領域(タスクバーを除く領域)を前提にするのは、バッジがタスクバーに隠れないようにするため。

- [ ] **Step 4: 同テストでPASSを確認する**

---

### Task 3: 状態から表示への制御

**Files:**
- Create: `src/BtKeyboardIndicator/Bluetooth/IKeyboardWatcher.cs`, `src/BtKeyboardIndicator/Core/IndicatorController.cs`
- Test: `tests/BtKeyboardIndicator.Tests/IndicatorControllerTests.cs`

**Interfaces:**
- Produces:
  - `record KeyboardInfo(string Id, string Name)`
  - `enum WatchState { NotConfigured, Disconnected, Connected }`
  - `interface IKeyboardWatcher : IDisposable { event Action<WatchState>? StateChanged; WatchState State { get; } Task StartAsync(string? deviceId); Task<IReadOnlyList<KeyboardInfo>> ListPairedKeyboardsAsync(); }`
  - `interface IIndicatorView { void ShowState(WatchState state); }` (UIスレッド側の実装が受け取る)
  - `class IndicatorController { IndicatorController(IKeyboardWatcher watcher, IIndicatorView view, Action<Action> postToUi); Task StartAsync(AppConfig config); Task SelectKeyboardAsync(KeyboardInfo kb, AppConfig current, Action<AppConfig> save); }`

- [ ] **Step 1: 失敗するテストを書く(偽のwatcher/viewを使う)**

- `Start_WithNoDeviceId_ShowsNotConfigured`
- `Start_WhenDeviceDisconnected_ShowsDisconnected` (Review Focus: 起動時に別PCへ接続中)
- `StateChanged_Connected_ShowsConnected`
- `RapidFlapping_LastStateWins`: 接続->切断->接続を連続発火し、最後に `Connected` が表示されている
- `StateChanged_FromBackgroundThread_IsMarshalledViaPostToUi`: イベントを別スレッドから発火しても、`view.ShowState` が `postToUi` 経由でのみ呼ばれる
- `Start_WhenConfiguredDeviceMissing_ShowsNotConfigured`: watcherが `NotConfigured` を返した場合に落ちない (Review Focus)
- `SelectKeyboard_SavesConfigWithNewDeviceIdAndRestartsWatcher`

- [ ] **Step 2: `dotnet test --filter IndicatorControllerTests` で失敗を確認する**

- [ ] **Step 3: `IndicatorController` を実装する**

watcherのイベントは任意スレッドで来るため、`view.ShowState` は必ず `postToUi` 経由で呼ぶ。直近の状態のみ反映すればよいので、キューイングやデバウンスは行わない。

- [ ] **Step 4: 同テストでPASSを確認する**

---

### Task 4: WinRT実装(接続監視と一覧)

**Files:**
- Create: `src/BtKeyboardIndicator/Bluetooth/WinRtKeyboardWatcher.cs`

**Interfaces:**
- Consumes: `IKeyboardWatcher`, `KeyboardInfo`, `WatchState` (Task 3)
- Produces: `class WinRtKeyboardWatcher : IKeyboardWatcher`

WinRTは実機とBluetooth無線に依存するため、自動テストの対象外とし、手動確認で検証する。

- [ ] **Step 1: `ListPairedKeyboardsAsync` を実装する**

ペアリング済みデバイスのうちキーボードだけを返す。LE機器はHIDサービス(0x1812)を持つもの、Classic機器はClass of Deviceが周辺機器(キーボード)のものを対象にする。どちらで列挙しても実機で取れる方を採る。

- [ ] **Step 2: `StartAsync(deviceId)` を実装する**

`deviceId` が `null` なら `NotConfigured`。デバイスが見つからない場合も `NotConfigured`(例外にしない)。見つかったら現在の接続状態を1回取得し、その後は `ConnectionStatusChanged` イベントで `StateChanged` を発火する。再度 `StartAsync` が呼ばれたら前回のハンドラを解除する。

- [ ] **Step 3: 手動確認(実機)**

一時的なコンソール出力(または既存のデバッガ出力)で、一覧にキーボードが出ること、キーボードの接続先切り替えで `Connected`/`Disconnected` が数秒以内に変わることを確認する。結果をユーザーに報告する。切り替えで検知できない場合は、Classic/LEのもう一方の経路を試す。

---

### Task 5: UI(バッジ、トレイ、選択ダイアログ)

**Files:**
- Create: `src/BtKeyboardIndicator/Ui/BadgeForm.cs`, `src/BtKeyboardIndicator/Ui/TrayController.cs`, `src/BtKeyboardIndicator/Ui/KeyboardPickerForm.cs`

**Interfaces:**
- Consumes: `IIndicatorView`, `WatchState`, `BadgePlacement.Compute`, `AppConfig`, `KeyboardInfo`
- Produces:
  - `class BadgeForm : Form` (`void ApplyPlacement(AppConfig config)`)
  - `class TrayController : IIndicatorView, IDisposable` (`event Action? PickKeyboardRequested; event Action? ExitRequested;`、メニューは「キーボードを選び直す」「終了」)
  - `class KeyboardPickerForm : Form` (`KeyboardPickerForm(IReadOnlyList<KeyboardInfo> items); KeyboardInfo? Selected { get; }`)

- [ ] **Step 1: `BadgeForm` を実装する**

枠なし、`TopMost`、`ShowInTaskbar=false`。拡張スタイルに `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED` を指定する(クリック透過とフォーカス非奪取のため)。`ShowState` が `Connected` のときだけ表示し、それ以外は隠す。表示時と `SystemEvents.DisplaySettingsChanged` 時に `ApplyPlacement` で再配置する(Review Focus: マルチモニタ・DPI・タスクバー位置)。

- [ ] **Step 2: `TrayController` を実装する**

`NotifyIcon` と緑/グレーのアイコン(コードで描画するか、リソースにする)。`NotConfigured` のときはツールチップに「キーボード未選択」と出す。

- [ ] **Step 3: `KeyboardPickerForm` を実装する**

一覧が空のときは「ペアリング済みのキーボードが見つかりません」を表示してOKを無効にする。

- [ ] **Step 4: 手動確認**

`dotnet build` が通ること。バッジがクリックを奪わず(背後のウィンドウをクリックできる)、フォーカスも奪わないことを、Task 6の配線後にまとめて確認する。

---

### Task 6: 自動起動と配線

**Files:**
- Create: `src/BtKeyboardIndicator/Startup/StartupRegistration.cs`
- Modify: `src/BtKeyboardIndicator/Program.cs`

**Interfaces:**
- Consumes: Task 1〜5の全て
- Produces: `static class StartupRegistration { static void Enable(string exePath); static void Disable(); static bool IsEnabled(); }` (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` に値名 `BtKeyboardIndicator`)

- [ ] **Step 1: `StartupRegistration` を実装する**

- [ ] **Step 2: `Program.cs` を配線する**

単一インスタンス(名前付きMutex)にする。`ConfigStore.Load` -> watcher/BadgeForm/TrayController/IndicatorController を生成 -> 起動時に `DeviceId` が未設定ならピッカーを表示 -> `Application.Run`。トレイの「キーボードを選び直す」でピッカーを開き、`SelectKeyboardAsync` を呼ぶ。トレイメニューに「Windows起動時に自動で起動」のチェック項目を追加し `StartupRegistration` を切り替える。

- [ ] **Step 3: 検証**

`dotnet build -c Release` と `dotnet test` が成功すること。手動確認: 初回にピッカーが出る、選択後に接続中はバッジ+緑、接続先を切り替えるとバッジが消えグレー、再起動後も選択が保持される、設定ファイルを壊しても起動する、自動起動のON/OFFがレジストリに反映される。未実施の項目があれば「未実施」と明記して報告する。
