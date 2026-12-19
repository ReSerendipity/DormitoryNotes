# M7AN：P1a 基线对照 + 修绿（2026-11-24）

- 仓库：`C:\Users\<user>\repo\DormitoryNotes`
- 分支：`main`，本轮基准：`e909b80`（M7AM 文档提交）
- 对照基准：`25adc79`（M7AL，M7AM 的父提交）
- 收尾时间：2026-11-25 凌晨（跨日；文件名沿用开工日 11-24）
- 结论：**P1a 全量已绿（`P1A_PASS checks=1080`）**。M7AM 那 6 条失败全部是**基线既有**（引入提交都在 25adc79 之前），M7AM 没有引入其中任何一条；修法是「1 个真实功能 bug + 5 处过期断言/路径 + 1 处门禁加固」，不是放宽门禁。

---

## 1. 归属判定（基线对照结论）

在 `25adc79` 的 detached worktree 上跑同一条 `godot --headless --path .`，得到**与 M7AM 完全相同的 6 条失败**（含末尾同一处 `NullReferenceException`，且同样没有打印 `P1A_FAIL`）：

| 失败项 | 引入提交（均早于 25adc79） | 性质 |
|---|---|---|
| 新开局首帧任务面板即有标题与目标 | `7fe65c0` | 断言过期：HUD 任务卡给标题加了装饰前缀「◆ 」 |
| 缺陷 6 前置：新开局面板显示黎明任务 | `7fe65c0` | 同上 |
| 读档后重播当前时段任务，不残留「已完成」提示 | `7fe65c0` | 同上 |
| P1e 任务弹窗 0.3s 淡入完成+标题描述 | `7fe65c0` | 同上 |
| `Node not found: ../Campus/教学楼_走廊灯_00/Light` 与 `../Campus/WGlowT_0` | `b39ffd2`（M7X） | 路径过期：教学楼灯件/窗光片已收进 `Campus/TeachingScaleRoot` |
| `P1f 白昼太阳角度：正午顶点仰角 48°` | `82e03bf`（M6W） | 断言过期：日落基线 8°→5°，正午由 48°变 45° |

基线证据：`reports/m7an-baseline-25adc79-selftest.log`（对照 worktree 用完已 `git worktree remove`，未留残骸）。

> 因此 M7AM 交接文档里「是否本轮引入未判定」这一条已可判定：**不是 M7AM 引入**。6 条失败在 `25adc79` 上逐字复现。

---

## 2. 修了什么

### 2.1 真实功能 bug：路灯灯头材质的收集被校门门柱灯劫持

`src/World/DayNightLighting.cs` 的 `FindLampGlowRecursive()` 旧判据是「名字含 `Lamp` 且材质 `EmissionEnabled`」。

`M7Z`（`ff07183`）给校门矮门柱加了自发光片 `SouthGate_PostL_Lamp`（`GatePostLampGlow`），它同时满足旧判据，且在树序上排在所有 `Lamp_XX_Head` 之前。结果：

- `_lampGlowMaterial` 指向的是**门柱灯材质**；
- 白昼「关灯头 Emission」实际关的是门柱灯，**21 盏路灯灯头白昼一直亮着**；
- 门柱灯反而被当成路灯，白天被关掉。

修法：判据加后辍约束——只认路灯规范名 `…Lamp…_Head`（`Lamp_00_Head` … `Lamp_20_Head`），门柱灯 `SouthGate_PostL_Lamp` 不满足。门柱灯恢复常量常亮。

配套回归断言：P1f 白昼块新增「校门门柱灯常亮」一条——若它白昼被关，说明材质收集又收错了对象（旧 bug 下这条和「路灯灯头白昼熄」会同时红）。

这条不是断言问题，是**画面问题**：白昼路灯灯头曾是常亮白块；修后白昼熄、夜间亮的分档恢复。

### 2.2 断言/路径过期（5 处）

`src/P1aSelfTest.cs`：

1. 新增 `QuestTitleText(Label)`：剥掉「◆ 」装饰前缀再比语义标题。用在 4 条任务面板断言（新开局首帧、缺陷 6 前置、读档重播、P1e 任务弹窗），并补上「实 title/desc/alpha」到失败消息——下次再红能直接读到实际值。
2. 走廊灯路径 → `../Campus/TeachingScaleRoot/教学楼_走廊灯_00/Light`；教学楼窗光 → `../Campus/TeachingScaleRoot/WGlowT_0`。
3. 1F 教学楼地板路径 → `../Campus/TeachingScaleRoot/Teach1F_Floor`（P1f 的 NRE 修好后才会跑到这一段，原先一并是盲区）。
4. 正午太阳仰角断言 48° → **45°**（公式 `sin(dayProgress·π)·40 + 5`），失败消息带实测值。
5. P2w 跑腿标题断言走 `QuestTitleText`。

> 这 5 处都是「跟着已拍板的美术/UI 改动更新断言」，没有改任何产品行为；改的是测试对**新**口径的表述。

### 2.3 一个被掩盖的结构问题

M7AM 交接文档说「结局按钮的 P1a 断言尚未执行到」。实测不成立：`_Ready` 里 `TestUiAccessibility()`（含 `ClickControl(continueButton)`）在 `TestP1fLighting()` **之前**（第 67 行 vs 第 68 行），M7AM 的失败日志里也没有这条断言的失败行——它执行了，也通过了。

真正被掩盖的是**反面**：`TestP1fLighting` 抛 NRE 后 `_Ready` 整条链中断，`_Ready` 第 69–98 行的 **30 个测试块**（P1fAreas、P1fAudio、P2 全家、场景道具、宿舍 2F 三块、GUI 栈、宵禁、黑暗、臆想、DebugTool、输入冒烟、假任务、Wiring、P1g 两段…）在 M7AM 状态下**一次都没跑过**，也没有任何日志说明它们没跑。修绿后这 30 块全部执行并全部通过（`checks=1078`）。

这条写进交接，是因为它比「某条断言没跑到」更危险：**门禁红在一个会中断链条的位置，等于后面一大段门禁静默失效**。

### 2.4 加固：单点缺失不再中断整条链

`RequireNode<T>(path, label)`：`GetNodeOrNull` + 一条「在树」断言，缺了只记一条红，不抛 NRE。P1f 的走廊灯/教学楼窗光改走它，四处依赖断言加 `!= null` 守卫。之后再出现路径漂移，症状是**一条可读的失败**（带节点路径），不是静默中断 + 后面 30 块集体消失。

---

## 3. 门禁结果（本轮实测）

| 门禁 | 命令 | 结果 | 证据 |
|---|---|---|---|
| 构建 | `dotnet build DormitoryNotesGodot.csproj -v q` | **0 errors / 36 既有 warning** | `reports/m7an-build.log` |
| 单元测试 | `dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q` | **573 / 573** | `reports/m7an-unit-test.log` |
| 场景审计 | `godot --headless --path . -- --audit` | `checks=210 na=1 failures=0 groups=48/48` | `reports/m7an-audit.log` |
| P1a 全量 | `godot --headless --path .` | **`P1A_PASS checks=1080`** | `reports/m7an-selftest-run6.log` |
| P1e 截图/点击 | `godot --windowed --resolution 1600x900 --position 0,0 --path . -- --p1e-shot` | `P1E_ENDING_CLICK_OK state=MainMenu`、`P1E_MAINMENU_CLICK_OK` | `reports/m7an-p1e-shot.log` |
| P22 九图 | `godot --windowed --resolution 1600x900 --path . -- --p22-shot --p22-tag=m7an-final` | 九图全出 | `reports/m7an-p22-final.log` |
| P1a 基线对照 | 同上，路径换成 25adc79 worktree | 6 条失败逐字复现 | `reports/m7an-baseline-25adc79-selftest.log` |
| 干净快照复验 | 在 `ff62f8c` 的 detached worktree 上跑 P1a | **`P1A_PASS checks=1078`**（不含并行会话的 WIP） | `reports/m7an-clean-snapshot-selftest.log` |
| 加固后干净复验 | `e378f72` worktree + 本轮 P1f 加固，冷缓存导入后跑 | **`P1A_PASS checks=1080`** | `reports/m7an-clean-snapshot-2-selftest.log` |

### 3.1 复验陷阱：空 `.godot` 缓存会让 P2 NPC 模型断言假红

干净 worktree 第一次跑 P1a 时，`.godot/imported` 是空的（`godot --headless --path .` 只跑工程，不导入资源），P2「六名命名 NPC 真模型挂接」直接 0/6、其余全绿。先跑一次导入再跑就全绿：

```powershell
& $godot --headless --editor --quit --path .   # 冷缓存必须先导入；本次产出 .godot/imported 895 个文件
& $godot --headless --path .
```

这不是代码问题，是**复验手册缺了一步**：新克隆/新 worktree 直接跑 P1a 会看到与代码无关的 P2 假红。

### 3.2 并发导入导致的偶发假红（已复跑排除）

加固后第一次运行（`m7an-selftest-run5.log`）出现 3 条 P1d 夜巡断言失败；同一二进制立刻复跑（`run6`）全绿。原因：那次运行期间另一个会话正在导入 `avatar_ai.glb`（`.godot/imported` 被同时改写），资源装载抖动影响了 1.2s 级别的时序断言。随后在完全独立的干净 worktree 上复验也是 `P1A_PASS checks=1080`，可排除代码因素。

> 教训：**同一工作区不要和导入/编辑器进程并行跑门禁**。要么串行，要么用独立 worktree。

仍**没做**（不要误读成全绿）：

- 真实 OS 鼠标点结局按钮（远程 CU 注入问题的真机复测）。**本轮主动推迟**：共享工作区已切到对方的 AI 主角，且 `user://`（`AppData\Roaming\Godot\app_userdata\DormitoryNotes`）与对方共用，贸然开窗口可能覆盖对方试玩档，测到的也不是本轮构建。等对方收口后再做，或另开独立 user:// 目录。
- Android 导出/真机。
- 自然时间 8 天通关。
- 主菜单/暂停/设置统一（需用户确认范围）、展示字体拍板。

---

## 4. 本轮没动的、以及需要你知道的并发状态

- **没有改相机、没有改结局面板、没有改台词**：M7AM 的代码与证据仍是当前口径。
- 工作区里有**另一个会话未提交的 M7AS 改动**：`src/PlayerAvatar.cs`（`TryLoadAiModel()` 优先加载 `assets/art/avatar_ai.glb`）+ 未跟踪的 `assets/art/avatar_ai.glb`（1.77 MB）。本轮**没有提交、没有回退、没有改动**它们。
  - 本轮截图与门禁（run1–run4）拍摄时它还**惰性**：`avatar_ai.glb` 没有 `.import` 旁车文件，运行时仍走 `TryLoadMvpModel()`；本轮九图与 M7AM 的差异均值 ≈ 2（天空/人群噪声量级）。
  - **2026-11-25 00:31 对方完成导入**：`assets/art/avatar_ai.glb.import` 已生成，`.godot/imported` 有 6 个产物。也就是说**共享工作区现在跑到主角是 AI 模型**，`src/PlayerAvatar.cs` 仍处于未提交状态。此后共享工作区的任何截图/门禁都不再等同 M7AN 口径；本轮结论只以 `e378f72` 干净快照的复验为准。
  - 这是另一条线的工作，别和本轮混在一起提交。
- 这个仓库正在被多个会话推进，**同一工作区并发写**：本轮启动时 `PlayerAvatar.cs` 的 mtime 仍在我之后被改过。后续如果要串行推进，建议先把 M7AS 收进独立分支或提交，再开 M7AO。

---

## 5. 下一步（按优先级）

1. **真实 OS 鼠标复测**：启动桌面窗口 → 到结局 → 用真鼠标点「返回主菜单」。P1e 只证明 Viewport 输入链路。本轮推迟原因见 §4（共享工作区已换主角 + `user://` 共用）。
2. **P1a 守护方式已改（本轮完成）**：P1f 节点解析改 `RequireNode`（`GetNodeOrNull` + 一条断言），单点缺失不再吞掉后面 30 块。剩余风险：其他测试块仍可能抛异常中断链，后续可把 `_Ready` 的 await 逐个包进 try/catch 计数。
3. **UI 家族范围**：MainMenu/Pause/Settings 是否按结束页语言统一——需用户拍板，别自作主张扩范围。
4. **字体拍板**：Windows 回退 SimSun 的观感是否保留。
5. **Android**：重出 APK + 真机验证移动端相机与结局页触控。

---

## 6. 证据索引（本轮）

| 文件 | 内容 |
|---|---|
| `reports/m7an-baseline-25adc79-selftest.log` | 25adc79 基线的 6 条失败（对照） |
| `reports/m7an-selftest-run1.log` | 修前在 e909b80 的复现（同 6 条） |
| `reports/m7an-selftest-run2.log` | 修到一半：剩 2 条（灯头材质 + P2w 标题） |
| `reports/m7an-selftest-run3.log` | 中途通过版（`checks=1077`，加门柱灯断言前） |
| `reports/m7an-selftest-run4.log` | 加门柱灯断言后 `checks=1078` |
| `reports/m7an-selftest-run5.log` | 加固首跑：3 条 P1d 偶发假红（并发导入，见 §3.2） |
| `reports/m7an-selftest-run6.log` | 终版 `P1A_PASS checks=1080` |
| `reports/m7an-clean-snapshot-selftest.log` | `ff62f8c` 干净快照 `checks=1078` |
| `reports/m7an-clean-snapshot-2-selftest.log` | `e378f72`+加固 干净快照 `checks=1080` |
| `reports/m7an-build.log` | 0 errors / 36 warnings |
| `reports/m7an-unit-test.log` | 573/573 |
| `reports/m7an-audit.log` | 210 checks / na=1 / failures=0 |
| `reports/m7an-p1e-shot.log` | 两个点击 OK + 截图落盘 |
| `reports/m7an-p22-final.log` | 九图（tag=m7an-final）|
| `reports/M7AN-contact-sheet-2026-11-24.png` | 九图 3×3 拼版（未入库，本地） |

