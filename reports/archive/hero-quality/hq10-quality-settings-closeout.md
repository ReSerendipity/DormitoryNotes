# HQ-10 画质可选与设置持久化收口（2026-12-07）

> 范围：主角质量工单 HQ-10；只改画质档位、设置面板、配置持久化与自动调档提示。  
> 结论：**零积分完成。PC 默认 Medium，设置面板可循环 Low/Medium/High，选择写入 `ui_settings.cfg`；自动调档只提示、不覆盖玩家选择。**

## 1. 改动

### 1.1 默认档与运行时应用

- `VisualQualitySettings.Current` 默认从 `High` 改为 `Medium`（`Default = Medium`）。
- 新增 `Next()`（Low → Medium → High → Low）、`Parse()`（缺键/损坏回退 Medium）、`ButtonLabel()`（画质：低/中/高）。
- 新增 `ApplyRuntime(Node root)`：统一切换 `WorldEnvironment`、`SunLight` 与 PC 3D 渲染比例。
- PC 比例：Low `0.8`，Medium/High `0.9`（项目原基线）；移动端仍由 `DynamicResolution` 独占，避免两套缩放互抢。

### 1.2 设置面板

- `SettingsPanel` 的旧 `QualityLabel` 说明文本改为 `QualityButton`。
- 点击循环 Low → Medium → High；立即调用 `ApplyRuntime()`，并刷新按钮文案与选中态。
- `SaveSettingsRules.IsSettingSupported(Quality)` 改为 `true`；`UnsupportedSettingLabel` 只保留音量占位。
- 150% 字号/高对比下按钮不溢出，提示行改为“字号 / 对比 / 动效 / 画质可点击切换”。

### 1.3 持久化与启动读取

- `UiAccessibilityRules` 增加 `QualityKey = "quality"`，继续使用 `user://ui_settings.cfg` 的 `accessibility` 段，不改存档结构。
- `UiSettings.TryLoadQuality()` / `SaveQuality()` 只读写 quality 键，不影响字号/对比/动效。
- `CampusSpike` 在 GUI 建造环境前读取；headless/截图门控不读玩家档。启动日志：`[HQ-10] quality=Medium persisted=False`。

### 1.4 自动调档改为提示

- `VisualQualityAutoTuner` 不再写 `Current`、不再改 `Scaling3DScale`。
- 仅在 `Playing` 状态采样：预热 2.5s、采样 3s；低于 45 fps 只发一次 `NoticeEvent`“帧率偏低，可在设置中降低画质”。
- 进入主菜单/暂停/对话会重置采样，避免把菜单帧率当成游戏负载。

## 2. 验证

| 项 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj --nologo` | **0 error / 38 warning**（与基线相同） |
| `dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo` | **613/613 通过**（新增 8 条画质纯逻辑用例） |
| `--headless --quit-after 30000` | **P1A_PASS checks=1130**；`SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True` |
| `--p1e-shot` | 设置面板截图生成；`QualityButton` 显示“画质：中” |
| 临时写入 `quality="High"` 后启动 GUI | 日志 `[HQ-10] quality=High persisted=True`；随后恢复为无配置（默认 Medium） |
| 150% + 高对比 | `reports/p1e-a11y-settings-150.png` 无溢出、无遮挡 |
| Cowork 积分 | **0** |

日志与截图：

- `reports/archive/hero-quality/hq10-headless-30000.log`
- `reports/archive/hero-quality/hq10-p1e-shot.log`
- `reports/archive/hero-quality/hq10-quality-load.log`
- `reports/p1e-settings-screenshot.png`
- `reports/p1e-a11y-settings-150.png`

## 3. 剩余风险

- `SettingsPanel` 画质按钮只做了 headless 信号点击与截图验证，未做真实鼠标点击录屏；按钮与静音/全屏同一套 `PanelFactory` 路径，风险低。
- Low/Medium/High 的实际帧率差与画质差未在本轮重跑 `--p22-perf`；验收清单中的性能项仍未测。
- 主角配件材质、LOD `visibility_range` 仍属 HQ-09/HQ-08，未在本轮接入。

## 4. 复现

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet9"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD="LatestMajor"
Set-Location "C:\Users\<user>\repo\DormitoryNotes"

dotnet build DormitoryNotesGodot.csproj --nologo
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo

& "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --path . --headless --quit-after 30000 *> reports\hero-quality\hq10-headless-30000.log

& "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --path . --windowed --resolution 1600x900 --position 0,0 -- --p1e-shot
```
