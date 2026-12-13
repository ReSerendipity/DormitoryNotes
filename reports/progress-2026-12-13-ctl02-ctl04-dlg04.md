# 交接文档执行进度：CTL-04 / DLG-04 / CTL-02（2026-12-13）

> 依据：`DormitoryNotes-未完成任务交接-2026-12-13.md` §4 建议顺序。
> 起点 HEAD `3f04cdf`，工作树干净；本批三个任务各自单提交，收口后工作树干净。
> 本文只记本轮真实落地与读数，不含未做的资产/真人验证。

## 0. 起点基线（复跑确认）

| 项 | 读数 |
|---|---|
| Rebuild | 0 错误 / 30 条 addon 警告 |
| xUnit | 691/691 |
| headless | `SPIKE_PASS built=1700 waypoints=5 walked=101.3m on_floor=True` + `P1A_PASS checks=1171` |
| 场景审计 | `SCENE_AUDIT_PASS checks=220 na=1 failures=0 groups=48/48` |

## 1. CTL-04 改键面板（`63edf7a`）

- 新增 `Core/KeyBindingRules.cs`（纯逻辑）与 `UI/KeyBindPanel.cs`（760×640 二级模态）。
- 10 个动作可改键盘主键：前进/后退/左移/右移/冲刺/跳跃/蹲/交互/对话推进/切换视角。
- 规则：Esc 保留给菜单；同键冲突整条拒绝并提示「已被 XX 使用」；恢复默认回 10 键默认值。
- 持久化：`user://ui_settings.cfg` 新增 `keybindings` 段（键名=InputMap 动作名，值=Godot Key 枚举名）；GUI 启动在建场景前读入并 `InputActions.ApplyKeyBindings`。
- 手柄不回归：改键只重写键盘事件，手柄按钮/摇杆轴原样保留；对话推进额外保留回车/空格次键。
- 入口：设置页右上「改键」，与静音/全屏同一行，不挤压既有 8 行设置。
- 判据：xUnit +14（默认表/冲突/Esc/非法键/载入清洗/快照隔离/文案/序列化），P1A +13（面板开合、逐行当前键、冲突拒绝、Esc 拒绝、Jump→F 即时写 InputMap、恢复默认、cfg 往返、手柄不回归）。

## 2. DLG-04 旁白/历史/跳过/自动（`f7dc860`）

- `ContentDrafts.Line` 成为唯一拆句入口：`DialoguePresentation.Normalize` 把
  - 「他揉了揉眼睛：「行，那我等着。」」→ `Narration=他揉了揉眼睛。` + `Text=行，那我等着。`；
  - 「（他正数饭票）……你中午去食堂？」→ 旁白 + 台词；
  - 「他把餐盘接过去……」→ speaker 置空，整句旁白。
  199 行草稿（含运行时跑腿补行）全部走同一口径，`CountPovLeaks` 对 19 份登记对话为 0。
- 呈现：空 speaker 显示「旁白」（灰字），动作 beat 在对话框上缘的独立旁白条显示；台词正文只留可听见的话。
- 历史：`Core/DialogueHistory` 环形缓冲上限 50；H / 「历史」打开 900×620 模态，只读滚动，打开时暂停自动推进。
- 跳过：只对「整段看过一遍」的脚本开放（`_seenDialogues` 判据），快进到下一个选项/结尾；未读对话禁用并给提示。
- 自动：J / 「自动」切换；按字数 1.3s+0.055s/字、夹 1.6–5.0s；选项句与历史打开时停表。
- 证据：`reports/p1e-dialogue-screenshot.png`（旁白条+台词+四键）、`reports/p1e-dialogue-history.png`（历史模态）、`reports/p1e-keybind-panel.png`（改键面板）；均由 `--p1e-shot` 重出，PNG 按 .gitignore 不入库。
- 判据：xUnit +10，P1A +11。

## 3. CTL-02 脚步音/支撑相滑步（`be6ad4b`）

- 新增 `Player/FootstepDriver.cs`：按**实际水平位移**落脚步，走/蹲 0.45m 一脚、跑 0.88m 一脚；离地沿发 Jump、落地沿发 Land（滞空 >0.10s 才算落地）。
- 音效：`ProceduralAudio` 新增 `SfxStep/SfxStepRun/SfxJump/SfxLand`，槽位 8→12；`AudioManager` 订阅 `FootstepEvent`，按档位选素材并轻微变调（蹲 0.88、跑 1.07、落地 0.93）。AUD-512 的槽数文案改为动态。
- 滑步：跑姿播放上限从 3.2× 提到 3.64×（3.2m/s ÷ 0.88m/s），支撑相滑移数学上归零。
- 实测 `--p22-shot --p22-stride`（Arc / Vulkan Forward+）：

```
walk-new  speed=1.15 body=1.15 stride=0.20 proc=True  ground=1.15 slip=0.00 scale=1.72
run-new   speed=3.20 body=3.19 stride=0.87 proc=False ground=3.17 slip=0.02 scale=3.64
```

  run 残余 0.02m/s（支撑相约 0.25s ≈ 0.5cm），walk 0.00；蹲速探针同步改为真实 0.9m/s（旧 1.5 会顶上限，读数不具代表性）。
- 判据：xUnit +8（脚步间距/档位/倍率/滑移公式/音量排序），P1A +3（12 槽全绑、FootstepEvent→素材、走 1m=2 脚/跑 1m=1 脚）。

## 4. 收口读数（本批后）

| 项 | 读数 |
|---|---|
| Rebuild | 0 错误 / 30 条 addon 警告 |
| xUnit | 723/723 |
| headless | `P1A_PASS checks=1198` |
| 场景审计 | `SCENE_AUDIT_PASS checks=220 na=1 failures=0 groups=48/48` |
| 代码几何 | 未新增（只加纯逻辑/音频合成/UI，无 BoxMesh） |

## 5. 本轮未做（明确留给后续）

- **ART-01 NPC 绑骨**：仍需 Blender/Cowork 资产管线；本轮未动 `crowd_v5` 静态网格，避免重蹈「重贴图 FBX 直接转 GLB」的蒙皮错位。
- **VAL-01 8 天真人通关**：必须 OS 键鼠 + 自然时钟真人输入，自动化不能替代；仍未跑。
- **ART-02 剩余立面/203 床品/教室陈设**、**DLG-06 台词终稿**、**VAL-04/REL-01 Android 10 分钟与 debug 包**、**PERF-02 低端机/热稳态**：均未动。
- 交接文档 §1.2 的 7 条发布闸门里，本轮关闭的是 CTL-04（改键）与 DLG-04（旁白/历史/跳过/自动）两条；CTL-02 的「脚步/脚滑」已落地，`12 帧 walk/run 侧/正`的录像取证仍需 GUI 连拍。

## 6. 复跑命令

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
powershell -File tools/verify.ps1                 # 四基线
& $godot --path . -- --p1e-shot                   # HUD/对话/历史/改键证据图
& $godot --path . -- --p22-shot --p22-stride      # 步态/滑移读数
python art\tools\check_no_code_geom.py            # 代码几何 baseline
```
