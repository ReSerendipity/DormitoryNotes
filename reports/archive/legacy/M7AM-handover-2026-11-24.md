# M7AM 交接文档：结局面板 UI 重设计 + 第三人称相机收口

> 后续：本文 §3 / §6 的 P1a 结论已过期。P1a 已在 M7AN 修绿（`P1A_PASS checks=1077`），
> 6 条失败判定为基线既有（引入提交均早于 `25adc79`），详见
> `reports/archive/legacy/M7AN-p1a-baseline-repair-2026-11-24.md`。

- 日期：2026-11-24
- 仓库：`C:\Users\<user>\repo\DormitoryNotes`
- 分支：`main`
- 本轮基准：`25adc79`（M7AL）
- 代码与首批证据提交：**`5fe7527`**（`M7AM: 结局面板 UI 重设计与第三人称相机收口`）
- 本文件所在提交：文档提交（`git log -1 --oneline` 可见）
- 远端状态：**只本地 commit，未 push**。在 `5fe7527` 时 `main...origin/main [ahead 25]`；本文档提交后为 **ahead 26**。
- 结论：M7AM 的**结局面板**与**第三人称相机**已达到可维护、可复验、可交接状态；**P1a 全量自检仍未绿**，不能把本轮描述成“全门禁通过”。

---

## 0. 接手先读什么

| 顺序 | 文件 | 用途 |
|---|---|---|
| 1 | 本文件 | 当前状态、边界、门禁、坑与下一步 |
| 2 | `reports/archive/legacy/M7AM-ending-camera-2026-11-24.md` | UI/相机/门禁的详细设计与实测 |
| 3 | `reports/archive/legacy/GOAL-reference-parity-2026-11-22.md` 的 M7AM 段 | 与长期参考图目标的口径衔接 |
| 4 | `reports/archive/legacy/playtest-desktop-2026-11-24.md` | 第 8 天结局实机链路与旧版面板问题 |
| 5 | `reports/m7am-selftest-final.log` | P1a 未绿的原始证据，修基线前必看 |

最短路：`git status` → `git log -3 --oneline` → 读 §3 门禁 → 读 §6 已知问题 → 再决定先修 P1a 还是继续 UI 家族。

---

## 1. 任务边界

### 本轮做了

- 重设计**结局面板 / 完成页**的版式、视觉层级、数值卡、按钮与可访问性。
- 收口**第三人称相机**：侧移、高度、距离、FOV、俯仰。
- 修复结局面板作为全屏模态层时的**焦点/点击生命周期**问题。
- 增加 P1e 的**真实 Viewport 点击探针**，覆盖「返回主菜单」与「主菜单设置」两条链路。
- 记录真实桌面结局试玩、九图、对照图与门禁日志，并完成本地提交。

### 本轮明确没做

- 主菜单、暂停、设置、存档、背包页的视觉重设计；它们仍是旧版灰按钮。
- 任何台词/剧情文案改动。`EndingContent.BasisText` 原文保留，只新增眉签 `TagFor()`。
- Android 导出与真机验证。
- 完整自然时间 8 天通关；试玩用调试键跳过了中间天数。
- 远程 CU（Computer Use）鼠标注入问题的真实 OS 鼠标复测。
- 不买资产包、不靠遮挡取巧、不拉宽角色刷屏占比。

> “页面 UI 优化”最初没有锁定范围。本轮按上下文只落到**结局面板**，没有扩成全 UI 家族；下一轮需要用户确认是否继续 MainMenu/Pause/Settings。

---

## 2. 完成内容

### 2.1 结局面板

基准 1920×1080：

- 全屏暗底 `0.015 / 0.020 / 0.025 / 0.965`，运行时渐变叠标题暖光与四周暗角；
- 顶部/底部短金线，两侧淡竖线；
- 页眉「学期结束」18pt；
- 标题 80pt 展示字体（`HudTheme.CreateDisplayFont()`）；
- 眉签「结局 04 · 麻木收束」17pt；
- 正文 24pt、宽 880、左对齐，左侧 3px 暖色竖线；
- 四张 210×160 暗玻璃数值卡：压抑峰值、理智谷值、期末排名、社交参与；
- 线索脚注 14pt；
- 主按钮 340×64，暖色描边，文案「返回主菜单」；
- 页脚 `DORMITORY NOTES / END OF SEMESTER` 12pt。

数据仍来自 `EndingRules.Resolve` 与 `EndingContent`；`Basis` 节点保留完整 `BasisText` 但 `Visible=false`，用于兼容 P1a 旧断言/读屏路径。四项卡片值与口径标签由 `ShowEnding()` 一次性写入。

### 2.2 输入、焦点与一个关键副作用

- host `MouseFilter` 从 `Ignore` 改为 **`Stop`**：结局面板是模态收尾页。
- 打开时 `GrabFocus()` 主按钮；关闭时 `ReleaseFocus()`。
- `_UnhandledInput` 增加 `ui_accept` 兜底，防焦点丢失后 Enter/Space 完全无响应。
- **修复的副作用**：host 是全屏 Stop 层，旧实现只隐藏 `PanelRoot` 会让 host 继续存在并吞掉关闭后的主菜单点击。现在 `Bind` 时连 host 一起 `Visible=false`，`ShowEnding`/`ContinueToMainMenu` 同步开关 host。
- P1e 真实 Viewport 点击结果：
  - `P1E_ENDING_CLICK_OK state=MainMenu`
  - `P1E_MAINMENU_CLICK_OK`
- 这两条证明**Viewport 输入链路**与“host 收起后不吞主菜单点击”成立；**不等于**远程 CU 注入问题已修复。详见 §6。

### 2.3 相机

最终常量（`src/PlayerAvatar.cs`）：

| 参数 | 值 |
|---|---|
| `CamSide` | `0.75f` |
| `CamHeight` | `-0.30f` |
| `CamDist` | `1.72f` |
| `CamFov` | `34f` |
| `CamPitch` | `0.20f` |

移动端保持 `.50 / .55 / 4.00 / 60` 不变。

`FirstPersonController` 新增 `_cameraPitchOffset` 与 `SetCameraPitchOffset()`；第三人称启用时叠加 `+0.20`，关闭/移动端归零。`ApplySave()` 重置视角时也写入该偏移，避免读档首帧回到平视、下一次鼠标移动才跳回俯仰。

实测（`p22-m7am-final-over-shoulder-dusk.png`，1600×900）：

- 主角头顶约 18.3%、脚底约 97.3% → 屏高约 **79%**；
- 横向中心约 **31%**；
- 参考 `ref-target-1600.jpg`（1600×1067）约 76.5% / 31%；
- 横向构图对齐，人物比参考高约 2.5 个百分点，脚底留白略少。

候选 A（84% 屏高，头偏高）已淘汰；候选 B 为本轮采用值。早期“横向中心 26%”是测量错误，已用百分比栅格复测并改为 31%。

---

## 3. 门禁结果（真实状态）

| 门禁 | 命令 | 结果 | 证据 |
|---|---|---|---|
| 构建 | `dotnet build DormitoryNotesGodot.csproj -v q` | **0 errors / 36 个既有 warning** | `reports/m7am-build.log` |
| 单元测试 | `dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q` | **573 / 573 通过（net9.0）** | `reports/m7am-unit-test.log` |
| 场景审计 | `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48 unimplemented=0` | `reports/m7am-audit.log` |
| P1e 截图/点击 | `godot --windowed --resolution 1600x900 --position 0,0 --path . -- --p1e-shot` | 截图全出；`P1E_ENDING_CLICK_OK state=MainMenu`；`P1E_MAINMENU_CLICK_OK` | `reports/m7am-p1e-shot.log` |
| P22 九图 | `godot --windowed --resolution 1600x900 --path . -- --p22-shot --p22-tag=m7am-final` | 九图生成 | `reports/m7am-p22-final.log` |
| P1a 全量 | `godot --headless --path .` | **未绿** | `reports/m7am-selftest-final.log` |
| 真实 OS 鼠标点击 | 手动 | **未复测** | — |
| Android 导出/真机 | — | **未做** | — |
| 自然时间 8 天通关 | — | **未做** | — |

### P1a 未绿的准确内容

`reports/m7am-selftest-final.log` 里依次出现：

1. 3 条任务面板断言：
   - 新开局首帧任务面板即有标题与目标；
   - 缺陷 6 前置：新开局面板显示黎明任务；
   - 读档后重播当前时段任务，不残留「已完成」提示。
2. `P1e 任务弹窗 0.3s 淡入完成+标题描述`。
3. `Node not found: "../Campus/教学楼_走廊灯_00/Light"`。
4. `Node not found: "../Campus/WGlowT_0"`。
5. `P1A_ASSERT_FAILED P1f 白昼太阳角度：正午顶点仰角 48°`。
6. 最终 `NullReferenceException` 在 `src/P1aSelfTest.cs:3255`，`TestP1fLighting()` 内。

这些失败发生在 Ending 段之前；因此 P1a 里新加的 `ClickControl(continueButton)` 结局按钮断言**尚未执行到**。本轮结局面板的真实点击只由 P1e 覆盖，不能据此宣称 P1a 通过。

> 收尾时在去掉临时输入补丁后的干净源码上复跑了一次 P1a，失败集合与 `m7am-selftest-final.log` 一致；本次输出另存为 `reports/m7am-selftest-clean.log`（未入库）。

> 归因说明：日志是 M7AM 工作区的真实结果。P1f 节点缺失、任务面板逻辑不在 M7AM 的改动目标内，但**没有在 `25adc79` 上重跑同一条 P1a 做基线对照**，所以“是否本轮引入”未判定。下一轮修基线时，应先跑基线对照，不要把全部失败直接归给 M7AM，也不要把它们当成已修。

---

## 4. 关键代码位置

| 文件 | 作用 | 交接注意 |
|---|---|---|
| `src/UI/EndingPanel.cs` | `EndingPanelView` 节点束、`Bind()`、`ShowEnding()`、`Replay()`、`ContinueToMainMenu()`、`_UnhandledInput` | host 可见性必须与 `PanelRoot` 同步；`Basis` 不要删 |
| `src/UI/HudCanvasBuilder.cs` | `BuildEndingPanel()` 新版布局、固定深玻璃数值卡底板、渐变、按钮 | 卡片不要挂 `p9_bg_alpha` 元数据 |
| `src/UI/HudTheme.cs` | `CreateDisplayFont()`：宋体/思源宋体链，缺字体回退黑体 | Windows 回退 SimSun，风格仍待视觉拍板 |
| `src/Core/EndingContent.cs` | 新增 `TagFor()`，只生成轨号/眉签 | 不改任何台词 |
| `src/PlayerAvatar.cs` | 相机常量与第三人称启用 | 移动端常量独立，不要一起改 |
| `src/FirstPersonController.cs` | `_cameraPitchOffset`、`SetCameraPitchOffset()`、鼠标/移动端 rotation、`ApplySave()` 重置 | 只保留 M7AM 相机改动；临时 `IsHeld` 已回退 |
| `src/P1eHudScreenshot.cs` | `ClickViewport()`、两个点击探针、150% 结局截图 | 真实 Viewport 输入，不是 OS 级注入 |
| `src/P1aSelfTest.cs` | 结局按钮改为 `ClickControl(continueButton)` | 该断言当前执行不到，因 P1f 先炸 |
| `src/P22GateShot.cs` | 越肩取证 pitch `.15 → .20` | 若改相机 pitch，需重跑九图，否则截图与真实机位不一致 |

---

## 5. 复验手册

### 5.1 环境

```powershell
$env:DOTNET_ROOT='C:\Users\<user>\.dotnet9'
$env:PATH="C:\Users\<user>\.dotnet9;$env:PATH"
Set-Location 'C:\Users\<user>\repo\DormitoryNotes'
```

Godot：

```text
C:\Users\<user>\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe
```

### 5.2 构建 / 单测 / 审计

```powershell
dotnet.exe build DormitoryNotesGodot.csproj -v q
dotnet.exe test tests\DormitoryNotesGodot.Tests.csproj -v q
& $godot --headless --path . -- --audit
```

### 5.3 结局页与点击回归

```powershell
& $godot --windowed --resolution 1600x900 --position 0,0 --path . -- --p1e-shot
```

预期输出包含：

```text
P1E_ENDING_CLICK_OK state=MainMenu
P1E_MAINMENU_CLICK_OK
```

截图：

- `reports/p1e-ending-screenshot.png`（被 `.gitignore` 忽略）
- `reports/p1e-a11y-ending-150.png`（被忽略）
- 入库副本：`reports/m7am-ending-page.png`、`reports/m7am-ending-page-a11y.png`、`reports/m7am-mainmenu-after-ending.png`

> P1e fixture 值为 **40 / 55 / 3 / 61**；真实桌面试玩值为 **51.5 / 84 / 24 / 7**（压抑峰值 / 理智谷值 / 排名 / 社交），两者版式相同。UI 截图里的数值是 fixture，不要当成玩家真实存档。

### 5.4 相机九图

```powershell
& $godot --windowed --resolution 1600x900 --path . -- --p22-shot --p22-tag=m7am-final
```

主验收图 `reports/p22-m7am-final-over-shoulder-dusk.png`；拼版 `reports/M7AM-contact-sheet-2026-11-24.png`；参考对照 `reports/m7am-ref-vs-final.png`。

### 5.5 P1a 全量

```powershell
& $godot --headless --path .
```

当前会失败，先读 §3 与 `m7am-selftest-final.log`，不要用“跑过了”代替“通过了”。

### 5.6 结局存档与自动档

- 自动档：`C:\Users\<user>\AppData\Roaming\Godot\app_userdata\DormitoryNotes\save_auto.json`，第 8 天 05:30。
- 结局持久化：`C:\Users\<user>\AppData\Roaming\Godot\app_userdata\DormitoryNotes\ending_state.cfg`：
  - `Reached=1`
  - `Track=3`（E4 麻木收束）
  - `PressurePeak=51.5`
  - `SanityMin=84.0`
  - `Rank=24`
  - `SocialCount=7`
- 当前无运行中的 Godot 游戏进程。

---

## 6. 已知问题与风险（按优先级）

### P1：P1a 全量未绿，且结局按钮的 P1a 断言未执行

- 失败点见 §3，最终 NRE 在 `src/P1aSelfTest.cs:3255`。
- 先修 P1f 节点缺失/太阳角与任务面板断言，再让流程走到 Ending 段；否则 `ClickControl` 断言只是“写在代码里”，没有回归价值。
- 未做基线对照，不要直接把失败定性为 M7AM 引入或 M7AM 已修复。

### P1：远程 CU 鼠标点击失败未用真实 OS 鼠标复测

- 旧桌面窗口中，远程 CU 左键/双击/Tab/Enter 都未收起旧版面板；hover 可高亮。
- 本轮 P1e 只证明 Viewport 真实输入链路；`MouseFilter=Stop` 后还没在真实窗口用 OS 鼠标点一次。
- 下一步：启动桌面窗口 → 到达结局 → 用真实鼠标点「返回主菜单」；若仍失败，再查窗口焦点/命中/注入层，而不是先改 UI 逻辑。

### P2：主菜单/暂停/设置与新版结束页风格不统一

- 这些页面仍是旧版灰按钮；本轮范围只到结局面板。
- 是否继续做全 UI 家族，需要用户确认；不要默认扩范围。

### P2：展示字体在 Windows 回退宋体

- `CreateDisplayFont()` 优先宋体/思源宋体链；Windows 上回退 SimSun，观感像纪念页。
- 是否保留、是否换字体，待用户看图拍板；不要未经确认就引入字体资产包。

### P2：Android 未导出/未真机验证

- 移动端相机常量未改（`.50/.55/4.00/60`），但这只是代码层结论，不是真机结论。
- 上一轮 M7AL APK 为 `builds/android/DormitoryNotes.apk`，182,416,764 bytes，未安装；M7AM 没有新 APK。

### P3：未做完整自然时间 8 天通关

- 试玩用调试键推进到第 8 天 17:30，验证了考试结算→结局→持久化；不是 3 小时 12 分的自然跑局。
- 自然时间下的任务面板/弹出节奏仍应另测。

---

## 7. 不要踩的坑

1. **不要把 `Basis` 删掉**：P1a 旧断言/读屏路径仍读完整判定文本；视觉隐藏即可。
2. **不要让全屏 host 在关闭后继续可见**：`MouseFilter=Stop` 会吞主菜单点击；`Bind`/`ShowEnding`/`ContinueToMainMenu` 必须同步 host 与 `PanelRoot`。
3. **不要给数值卡加 `p9_bg_alpha`**：150% 高对比档会把卡片抬成浅灰块；固定深玻璃底是刻意设计。
4. **不要单独改 P22 pitch**：`P22GateShot` 的 `.20` 与真实第三人称一致；改了要重跑九图。
5. **不要把移动端相机常量一起改**：桌面越肩参数与移动端是两套。
6. **不要把临时输入补丁带回提交**：`src/Core/DebugTool.cs`、`src/Player/InteractionSystem.cs` 的 `IsHeld`/双读已在提交前回退；它们只是远程桌面试玩临时补丁，不属于 M7AM。
7. **不要 push**：用户要求只本地 commit。
8. **不要 force-add `p1e-*.png` 绕过 `.gitignore`**：入库证据用 `m7am-ending-page*.png` 副本；原图留本地。

---

## 8. 证据索引（已入库）

| 文件 | 内容 |
|---|---|
| `reports/m7am-ending-page.png` | 新版结局面板 1600×900（P1e fixture 值） |
| `reports/m7am-ending-page-a11y.png` | 150% + 高对比结局页 |
| `reports/m7am-mainmenu-after-ending.png` | 真实点击「返回主菜单」后的主菜单 |
| `reports/m7am-ending-before-after.png` | M7AL 黑色旧版 vs M7AM 新版 |
| `reports/p22-m7am-final-over-shoulder-dusk.png` | 相机主验收图（1600×900） |
| `reports/p22-m7am-final-over-shoulder.png` | 正午越肩，pitch .20 |
| `reports/p22-m7am-final-mainblock-view.png` | 主楼机位 |
| `reports/p22-m7am-final-dusk-campus.png` | 黄昏校门 |
| `reports/M7AM-contact-sheet-2026-11-24.png` | 九图 3×3 拼版 |
| `reports/m7am-ref-vs-final.png` | 参考 vs 相机 B（原始比例、未拉伸） |
| `reports/m7am-build.log` | 0 errors / 36 warnings |
| `reports/m7am-unit-test.log` | 573/573 |
| `reports/m7am-audit.log` | 210 checks / na=1 / failures=0 |
| `reports/m7am-p1e-shot.log` | 两个点击 OK |
| `reports/m7am-p22-final.log` | 九图生成 |
| `reports/m7am-selftest-final.log` | P1a 未绿/NRE |
| `reports/archive/legacy/M7AM-ending-camera-2026-11-24.md` | 详细报告 |
| `reports/archive/legacy/M7AM-handover-2026-11-24.md` | 本文件 |

未入库但仍在磁盘的中间产物：`reports/m7am-cam-a.log`、`m7am-cam-b.log`、`m7am-selftest.log`、候选 A/B 图、未选中的 p22 九图分张、`p1e-*.png`（被 `.gitignore` 忽略）、试玩截图/日志。它们不是交付依赖。

---

## 9. 工作区与提交状态

- 代码/证据提交：`5fe7527`。
- 本文件与 `GOAL`/试玩记录追加在**文档提交**中入库；最终以 `git log -1 --oneline` 为准。
- `main...origin/main`：文档提交后 **ahead 26**，未 push。
- 提交前已回退：
  - `src/Core/DebugTool.cs`
  - `src/Player/InteractionSystem.cs`
  - `src/FirstPersonController.cs` 的 `IsHeld` 双读
- `FirstPersonController.cs` 提交内容只剩 M7AM 相机改动：`_cameraPitchOffset`、`SetCameraPitchOffset()`、两处 `+ _cameraPitchOffset`、`ApplySave()` 的 `_camera.Rotation`。
- 仍有未跟踪的 `.codely-cli/`、Godot 生成目录、试玩截图/日志、部分候选图；不要为了“干净”误删用户文件。

---

## 10. 建议的下一轮

1. **先修 P1a 基线**：在 `25adc79` 上跑一次 P1a 做对照；修 P1f `教学楼_走廊灯_00/Light`、`WGlowT_0`、太阳角与任务面板断言，让流程走到 Ending 段，再让 `ClickControl(continueButton)` 真正执行。
2. **真实 OS 鼠标复测**结局按钮：确认 `MouseFilter=Stop` 后的实际窗口命中；保留 P1e 作为 Viewport 层回归。
3. **确认 UI 家族范围**：若用户要继续，按结束页的字体/金线/深玻璃语言统一 MainMenu/Pause/Settings；不要顺手改台词。
4. **Android**：重新导出 APK、安装真机、验证移动端相机与结局页触控。
5. **字体拍板**：保留宋体展示字体，或换更接近参考的字体；先给用户看图。

---

## 11. 交接检查表

- [x] 结局面板新版代码已提交
- [x] 第三人称相机参数与读档俯仰修正已提交
- [x] host 全屏层吞点击副作用已修
- [x] P1e 结局/主菜单真实 Viewport 点击通过
- [x] build 0 errors、unit 573/573、audit 0 failures
- [x] 九图/对照图/前后对照已生成
- [x] 临时输入补丁已回退，提交未污染
- [x] 详细报告与交接文档已生成
- [ ] P1a 全量通过（**未完成，失败点见 §3**）
- [ ] 真实 OS 鼠标点击结局按钮（**未复测**）
- [ ] 主菜单/暂停/设置统一（**未做，待用户确认范围**）
- [ ] Android 导出/真机（**未做**）
