# バッジ表示先ディスプレイ選択 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** トレイメニューでバッジの表示先ディスプレイを選べるようにする。

**Architecture:** 画面の決定を純粋な関数(`DisplaySelection`)に切り出し、`BadgeForm`(配置)と `TrayController`(チェック表示)が同じ関数を使う。保存・再配置は、既存の余白・四隅と同じく `Program` が受け持つ。

**Tech Stack:** .NET 10 / Windows Forms / xUnit 2.5.3

**Spec:** `docs/superpowers/specs/2026-12-14-badge-display-menu-design.md`

## Global Constraints

- メニュー名は「表示先ディスプレイ」、「画面端からの余白」の直後に置く。
- 項目名は `ディスプレイ2 (2560x1440)`、メイン画面は `ディスプレイ1 (1920x1080) - メイン`。
- `Display` は画面のデバイス名、`null` はメイン。メインを選んだら `null` を保存する。
- 保存した画面が無いときはメインに表示し、保存値は書き換えない。
- パッケージは追加しない。コメントは「なぜ」を日本語で書く。
- commit は依頼があるまで行わない。

## Review Focus

1. 保存した画面が外れている: メインに表示し、メニューはメインにチェック(Task 1, 2 のテスト)。
2. 起動後に画面を抜き差しする: メニューを開き直すと項目が更新される(Task 2)。
3. 画面が外れている状態でメインを選ぶ: `null` が保存される(Task 2)。
4. メインより左や上にある画面(負の座標): その画面の四隅に出る(Task 1)。
5. 画面一覧が空(RDP切断など): 例外を出さない(Task 1)。

---

### Task 1: 設定と画面の決定

**Files:**
- Modify: `src/BtKeyboardIndicator/Config/AppConfig.cs`
- Create: `src/BtKeyboardIndicator/Ui/DisplaySelection.cs`
- Test: `tests/BtKeyboardIndicator.Tests/DisplaySelectionTests.cs`(新規)、`ConfigStoreTests.cs`

**Interfaces:**
- Produces:
  - `record AppConfig(string? DeviceId, BadgeCorner Corner, int Margin, string? Display = null)`
  - `public record DisplayInfo(string DeviceName, Rectangle Bounds, Rectangle WorkingArea, bool IsPrimary)`
  - `public static class DisplaySelection`
    - `IReadOnlyList<DisplayInfo> Current()`(`Screen.AllScreens` を変換)
    - `DisplayInfo? Resolve(IReadOnlyList<DisplayInfo> displays, string? saved)`(一致 → 無ければメイン → 空なら `null`)
    - `string Label(DisplayInfo display)`(番号はデバイス名の末尾の数字、数字が無ければデバイス名)

- [ ] **Step 1: 失敗するテストを書く**

`DisplaySelectionTests.cs`:

```csharp
private static readonly DisplayInfo Main = new(@"\\.\DISPLAY1", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), true);
private static readonly DisplayInfo Sub = new(@"\\.\DISPLAY2", new(-2560, -200, 2560, 1440), new(-2560, -200, 2560, 1400), false);

[Fact] public void Resolve_SavedPresent_ReturnsIt() => Assert.Equal(Sub, DisplaySelection.Resolve([Main, Sub], Sub.DeviceName));
[Fact] public void Resolve_SavedMissing_ReturnsPrimary() => Assert.Equal(Main, DisplaySelection.Resolve([Main], Sub.DeviceName));
[Fact] public void Resolve_NotSaved_ReturnsPrimary() => Assert.Equal(Main, DisplaySelection.Resolve([Sub, Main], null));
[Fact] public void Resolve_NoDisplays_ReturnsNull() => Assert.Null(DisplaySelection.Resolve([], null));

[Fact]
public void Label_ShowsNumberResolutionAndPrimary()
{
    Assert.Equal("ディスプレイ1 (1920x1080) - メイン", DisplaySelection.Label(Main));
    Assert.Equal("ディスプレイ2 (2560x1440)", DisplaySelection.Label(Sub));
}

[Fact]
public void Placement_OnDisplayWithNegativeOrigin_StaysOnThatDisplay()
    => Assert.Equal(new Point(-115, 1145),
        BadgePlacement.Compute(Sub.WorkingArea, new Size(100, 40), BadgeCorner.BottomRight, 15));
```

`ConfigStoreTests.cs` に追加:

```csharp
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
```

- [ ] **Step 2: 失敗を確認する** — `dotnet test` が `DisplayInfo` 未定義のコンパイルエラーになる。
- [ ] **Step 3: Interfaces のとおり実装する**
- [ ] **Step 4: `dotnet test` が全件成功することを確認する**

### Task 2: トレイメニュー

**Files:**
- Modify: `src/BtKeyboardIndicator/Ui/TrayController.cs`
- Test: `tests/BtKeyboardIndicator.Tests/TrayControllerDisplayTests.cs`(新規)

**Interfaces:**
- Consumes: Task 1 の `DisplayInfo`、`DisplaySelection`
- Produces:
  - `TrayController(Func<IReadOnlyList<DisplayInfo>>? displays = null)`(既定は `DisplaySelection.Current`)
  - `string? Display { get; set; }`(設定してもイベントは出さない)
  - `event Action<string?>? DisplaySelected`
  - `internal IReadOnlyDictionary<string, ToolStripMenuItem> DisplayItems`(キーはデバイス名)
  - `internal void RefreshDisplays()`

- [ ] **Step 1: 失敗するテストを書く**

`Main` と `Sub` は `DisplaySelectionTests` と同じ値。

```csharp
private static string[] Checked(TrayController tray)
    => tray.DisplayItems.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToArray();

[Fact]
public void Default_ChecksPrimary()
{
    using var tray = new TrayController(() => [Main, Sub]);
    Assert.Equal(new[] { Main.DeviceName }, Checked(tray));
    Assert.Equal("ディスプレイ2 (2560x1440)", tray.DisplayItems[Sub.DeviceName].Text);
}

[Fact]
public void ClickingSub_RaisesDeviceNameAndChecksIt()
{
    using var tray = new TrayController(() => [Main, Sub]);
    string? selected = null;
    tray.DisplaySelected += d => selected = d;

    tray.DisplayItems[Sub.DeviceName].PerformClick();

    Assert.Equal(Sub.DeviceName, selected);
    Assert.Equal(Sub.DeviceName, tray.Display);
    Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
}

[Fact]
public void SettingProperty_UpdatesChecksWithoutRaisingEvent()
{
    using var tray = new TrayController(() => [Main, Sub]);
    var raised = false;
    tray.DisplaySelected += _ => raised = true;

    tray.Display = Sub.DeviceName;

    Assert.False(raised);
    Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
}

[Fact]
public void Refresh_AfterUnplug_ChecksPrimaryAndKeepsValue_ThenRestores()
{
    DisplayInfo[] displays = [Main, Sub];
    using var tray = new TrayController(() => displays);
    tray.Display = Sub.DeviceName;

    displays = [Main];
    tray.RefreshDisplays();
    Assert.Equal(new[] { Main.DeviceName }, tray.DisplayItems.Keys);
    Assert.Equal(new[] { Main.DeviceName }, Checked(tray));
    Assert.Equal(Sub.DeviceName, tray.Display);

    displays = [Main, Sub];
    tray.RefreshDisplays();
    Assert.Equal(new[] { Sub.DeviceName }, Checked(tray));
}

[Fact]
public void ClickingPrimaryWhileSavedIsUnplugged_RaisesNull()
{
    using var tray = new TrayController(() => [Main]);
    tray.Display = Sub.DeviceName;
    var selected = "unset";
    tray.DisplaySelected += d => selected = d;

    tray.DisplayItems[Main.DeviceName].PerformClick();

    Assert.Null(selected);
    Assert.Null(tray.Display);
}
```

- [ ] **Step 2: 失敗を確認する** — `dotnet test` がコンパイルエラーになる。
- [ ] **Step 3: 実装する**

余白メニューと同じ形にする。`RefreshDisplays` はコンストラクタと `DropDownOpening` の両方で呼ぶ(子項目が無いサブメニューは開けず、`DropDownOpening` が起きないため)。作り直す前の項目は破棄する。

- [ ] **Step 4: `dotnet test` が全件成功することを確認する**

### Task 3: バッジの配置、Program、README

**Files:**
- Modify: `src/BtKeyboardIndicator/Ui/BadgeForm.cs`
- Modify: `src/BtKeyboardIndicator/Program.cs`
- Modify: `README.md`

**Interfaces:**
- Consumes: `DisplaySelection.Current` / `Resolve`、`TrayController.Display` / `DisplaySelected`、`AppConfig.Display`

- [ ] **Step 1: `BadgeForm` を変更する**
  - `ApplyPlacement(AppConfig)`: 作業領域を `DisplaySelection.Resolve(DisplaySelection.Current(), config.Display)?.WorkingArea` から取る。`null` のときの既定矩形は今のまま。
  - `ShowState`: `Show()` の後にもう一度 `ApplyPlacement` する。
  - `OnDpiChanged` を上書きし、`base` の後に `BeginInvoke` で `ApplyPlacement` する。
  - 理由: 拡大率の違う画面へ移るとサイズが後から変わり、Windowsの推奨位置で四隅からずれるため。
- [ ] **Step 2: `Program` を配線する**
  - `tray.Display = config.Display;` と、`DisplaySelected` で `config with { Display = d }` → `badge.ApplyPlacement` → `ConfigStore.Save`(失敗時は MessageBox)。`MarginSelected` と同じ形。
- [ ] **Step 3: README を更新する**
  - 使い方のメニューに「バッジの表示先ディスプレイを選ぶ」を追加する。
  - 設定例に `"Display": null`、表に `Display` の行を追加する。
  - 「バッジはプライマリ画面にのみ表示し」を、選んだ画面(外れている間はメイン)に表示する説明へ直す。
  - メニューの番号がWindowsの「ディスプレイ設定」の番号と一致しないことがある、と書く。
- [ ] **Step 4: 検証する**
  - `dotnet test` が全件成功、`dotnet build -c Release` が警告・エラーなし。
  - 実機で手動確認(実行できなければ「未実施」と報告する):
    1. サブを選ぶと、接続中のバッジがすぐサブの四隅に移る。
    2. 拡大率の違う画面を行き来しても、文字が切れず、余白どおりの位置に出る。
    3. 非接続の状態でサブを選び、接続するとサブに出る。
    4. サブを抜くとメインに移り、差し直すと戻る。
    5. 再起動後も選んだ画面に出る。
