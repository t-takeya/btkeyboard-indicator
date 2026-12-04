# バッジ余白のトレイメニュー設定 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** トレイの右クリックメニューからバッジの余白(10〜100px、10刻み)を即時変更・保存できるようにし、既定値を15にする。

**Architecture:** 既存の「バッジの位置」サブメニューと同じパターン。`TrayController` が `Margin` プロパティと `MarginSelected` イベントを持ち、`Program` が設定更新・再配置・保存を行う。

**Tech Stack:** .NET 8 WinForms, xUnit

**Spec:** `docs/superpowers/specs/2026-12-04-badge-margin-menu-design.md`

## Global Constraints

- 選択肢は 10, 20, …, 100 の10項目。ラベルは `10px` 形式。サブメニュー名は「画面端からの余白」で、「バッジの位置」の直後に置く。
- 既定値は `AppConfig.Default` の Margin = 15。
- 選択肢外の値(15、手編集値)はチェックなしで、値は書き換えない。
- コメントは「なぜ」のみ。git commit はユーザーの依頼があった場合のみ行う(各タスクの commit ステップは依頼時のみ実施)。

## Review Focus

- 選択肢外の値(15 や 12)を `Margin` に設定 → どの項目もチェックされず、例外も出ない。(Task 2 のテストで確認)
- 同じ項目を2回クリック → イベントは発火し、チェックはその項目のみのまま。(Task 2 のテストで確認)
- 保存失敗(書き込み不可) → MessageBox を出し、表示中のバッジ位置は更新済みのまま。(四隅と同じ扱い、手動確認)
- バッジ非表示中の余白変更 → 次回表示時に新しい余白で配置される(`_config` 更新で担保、手動確認)。
- 大きい余白(100px)でも画面外に出ない → 既存の `BadgePlacement` のクランプで担保済み。

---

### Task 1: 既定値を15に変更

**Files:**
- Modify: `src/BtKeyboardIndicator/Config/AppConfig.cs:10`
- Test: `tests/BtKeyboardIndicator.Tests/ConfigStoreTests.cs:14`

- [ ] **Step 1:** `ConfigStoreTests` の `Defaults` を `new(null, BadgeCorner.BottomRight, 15)` に変更する。
- [ ] **Step 2:** `dotnet test --filter ConfigStoreTests` → `Load_MissingFile_ReturnsDefaults` と `Load_CorruptJson_ReturnsDefaults` が FAIL する。
- [ ] **Step 3:** `AppConfig.Default` の Margin を 15 にする。
- [ ] **Step 4:** `dotnet test --filter ConfigStoreTests` → PASS。
- [ ] **Step 5 (依頼時のみ):** commit `feat: change default badge margin to 15`

### Task 2: トレイメニューに余白サブメニューを追加

**Files:**
- Modify: `src/BtKeyboardIndicator/Ui/TrayController.cs`
- Modify: `src/BtKeyboardIndicator/Program.cs:33-40` 付近
- Modify: `README.md`(使い方の箇条書き、設定ファイル例の `Margin` を 15、表の説明、「余白はファイル編集して再起動」の段落をメニューから変更できる旨へ)
- Create: `tests/BtKeyboardIndicator.Tests/TrayControllerMarginTests.cs`

**Interfaces:**
- Produces (TrayController):
  - `public static IReadOnlyList<int> MarginChoices` = 10..100 step 10
  - `public int Margin { get; set; }` — setter はチェック更新のみ、イベントなし
  - `public event Action<int>? MarginSelected;`
  - `internal IReadOnlyDictionary<int, ToolStripMenuItem> MarginItems`
- 初期値: `_margin = AppConfig.Default.Margin`

- [ ] **Step 1: テストを書く** (`TrayControllerMarginTests`、`TrayControllerCornerTests` と同じ書き方)

```csharp
private static int[] CheckedMargins(TrayController tray)
    => tray.MarginItems.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToArray();

[Fact] public void Items_AreTenToHundredInStepsOfTen()
    => Assert.Equal(new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 }, tray.MarginItems.Keys.OrderBy(k => k));
    // ラベルも確認: tray.MarginItems[10].Text == "10px"

[Fact] public void Default_NoItemChecked()          // 既定15は選択肢外
    => Assert.Empty(CheckedMargins(tray));

[Fact] public void ClickingItem_RaisesEventAndChecksOnlyThatItem()
    // MarginItems[30].PerformClick() → selected == 30, tray.Margin == 30, CheckedMargins == [30]

[Fact] public void ClickingSameItemTwice_RaisesEachTimeAndKeepsSingleCheck()
    // 50 を2回クリック → 発火回数 2, CheckedMargins == [50]

[Fact] public void SettingMarginProperty_UpdatesChecksWithoutRaisingEvent()
    // tray.Margin = 70 → 未発火, CheckedMargins == [70]

[Fact] public void SettingOutOfRangeMargin_ClearsChecksAndKeepsValue()
    // tray.Margin = 40; tray.Margin = 12 → CheckedMargins 空, tray.Margin == 12
```

- [ ] **Step 2:** `dotnet test --filter TrayControllerMarginTests` → ビルドエラー(`MarginItems` 未定義)。
- [ ] **Step 3:** `TrayController` に上記 Interfaces を実装。サブメニューは `cornerMenu` 追加直後に `menu.Items.Add`。
- [ ] **Step 4:** `dotnet test` → 全件 PASS。
- [ ] **Step 5:** `Program` に `tray.Margin = config.Margin;` と `tray.MarginSelected` ハンドラを追加。処理は `CornerSelected` と同じ(`config with { Margin = m }` → `badge.ApplyPlacement` → `ConfigStore.Save`、失敗時 MessageBox)。
- [ ] **Step 6:** README を更新。
- [ ] **Step 7:** `dotnet build -c Release` → 警告・エラーなし。手動確認: 起動 → 余白メニューで 100px を選ぶとバッジが即移動し、config.json の Margin が 100 になる。
- [ ] **Step 8 (依頼時のみ):** commit `feat: select badge margin from tray menu`
