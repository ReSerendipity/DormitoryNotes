# 交接文档执行进度：CTL-04 / DLG-04 / CTL-02 / ART-01 / DLG-06（2026-12-13）

> 依据：`DormitoryNotes-未完成任务交接-2026-12-13.md` §4 建议顺序。
> 起点 HEAD `3f04cdf`，工作树干净；本批逐任务单提交，收口后工作树干净。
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

## 4. ART-01 具名 NPC 绑骨（`ba55de1`，部分）

- **结论**：六名具名 NPC 不再用 `crowd_v5` 静态站桩，改为实例化
  `assets/art/models/npc/npc_lod_v1.glb`（`ai_hero_v4_hq.glb` 的 25% 减面版：
  67 骨、idle/walk/run/look_back/sit/sit_bench/crouch_idle 共 7 动作、1.70m、
  17k+3k 顶点，双材质名仍为 `hero_body/hero_head`）。
- **为什么不是 crowd_v5 重绑**：Blender 两版权重迁移（最近面插值 / 骨骼热力自动权重）
  都把躯干炸成布条（2026-12-13 实测，预览图已删）。crowd_v5 是减面复制，重绑性价比为负；
  直接复用已验收的主角骨架更稳。
- **为什么再减面**：全量 HQ（60k+8k 顶点）×6 同屏，`--p22-perf --quality=Medium`
  实测 23.9–24.4ms（约 41fps），跌破 45fps。减到 25% 并加 28m 可见距离后，
  两次热跑 18.26 / 17.96ms（54.8 / 55.7fps），dc 557、prim 1,134,034、VRAM 1797MB。
- **六套外观**：`NpcRiggedVisual` 按表面覆写材质：
  - `hero_head` → 头部 basecolor + 发色 shader（黑/深棕/栗/冷黑四档），肤色乘色六档；
  - 其余 → 身体图集 + 制服乘色 shader（藏青/米白/墨绿/卡其/酒红/灰蓝），
    `model_pos.y` 遮罩只染 0.72–1.40m 的衣物带，鞋子/裤脚/脸不被染。
- **碰撞**：胶囊按视觉 AABB 重算（h≈1.45、r≈0.30），不再固定 0.18×1.7。
- **AUD 口径**：AUD-259 改判「六名 walk/idle 在位」；AUD-260 新增 rigged 路径
  （`Skeleton3D` + `NpcUniform/NpcHead` 表面），audit 仍 `checks=220 failures=0`。
- **证据**：`--art01-shot` 出
  `reports/art01-npc-lineup-front.png` / `-back.png` / `-side.png` / `art01-npc-walk-closeup.png`；
  `--p2w-shot` 宿舍/教学楼实景里也已是真模型。
- **未达**：发型几何仍共用同一 bob，只差发色/肤色/制服；「六种发型」要另做头模，
  本轮不伪造。

## 5. DLG-06 台词冻结（`01d1bf4`，部分）

- `ContentDrafts.TextVersion = "2026-12-13.1"`，19 份登记对话正文冻结。
- 清掉最后一条草稿残句：周远 press 行「拖着，停顿，在404门口停下」→
  「那脚步拖得很慢，在404门口停下」。
- 新增 xUnit `DialogueTextFreeze_AllNineteenScriptsClosedAndClean`：
  19 份脚本逐行查 TODO/占位/待补/待定 与半句结尾（，、：—-），0 命中。
- **未达**：逐条文学审校（错字/断句/人设统一）仍需人工；本轮只完成机器可判的终稿体检。

## 6. 收口读数（本批后）

| 项 | 读数 |
|---|---|
| Rebuild | 0 错误 / 30 条 addon 警告 |
| xUnit | 725/725 |
| headless | `SPIKE_PASS built=1700 waypoints=5 walked=101.3m on_floor=True` + `P1A_PASS checks=1201` |
| 场景审计 | `SCENE_AUDIT_PASS checks=220 na=1 failures=0 groups=48/48` |
| 桌面 Medium | 18.26 / 17.96 / 18.53ms（54.8 / 55.7 / 54.0fps），1% low 25.08ms（39.9fps） |
| 桌面 Low / High | 14.59ms（68.6fps）/ 25.06ms（39.9fps） |
| 代码几何 | 未新增（只加纯逻辑/音频合成/UI/材质 shader，无 BoxMesh） |

## 7. 本轮未做（明确留给后续）

- **VAL-01 8 天真人通关**：必须 OS 键鼠 + 自然时钟真人输入，自动化不能替代；未跑。
  本轮跑过引擎自检/取证机位，不代表真人通关。
- **ART-02 剩余**：清单多为既有资产（见 §13），仍缺主路 17:50 机位与逐张签收。
- **VAL-04 / REL-01**：已装包并跑 10 分钟（见 §16）；仅对话/跑腿链路与 Godot 侧帧率读数仍缺。
- **PERF-02**：桌面三档已测（§12），Android 热稳态/低端机/30-45-60 锁档未测。

## 8. REL-01 当前 HEAD debug APK（本轮重出）

```text
builds/android/DormitoryNotes-debug-etc2.apk
```

导出命令：

```powershell
& $godot --headless --path . --export-debug "Android" "builds/android/DormitoryNotes-debug-etc2.apk"
```

大小/SHA256（HEAD `47a5e4e`，2026-12-13 23:54；含 ART-01 减面 NPC + DLG-03 五机位 + ART-03 调色）：

```text
bytes  1,123,254,951（1.046 GiB）
sha256 8F497998D7EE9DAA17E203DC2B78FA1F89A6D7EB57F17E0E82980A11D3E53C25
```

详见 `reports/rel01-export-2026-12-13.txt`。当前 `adb devices` 为 `unauthorized`，
安装/启动/10 分钟热测未做；按 DEC-07 不生成 release keystore/正式包。

## 9. 复跑命令

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
powershell -File tools/verify.ps1                 # 四基线
& $godot --path . -- --p1e-shot                   # HUD/对话/历史/改键证据图
& $godot --path . -- --art01-shot                 # NPC 六套外观正/背/侧 + 走姿
& $godot --path . -- --p22-shot --p22-stride      # 步态/滑移读数
python art\tools\check_no_code_geom.py            # 代码几何 baseline
```

## 10. DLG-03 双人越肩机位（`e525d69`）

- 机位参数改成**相对玩家**：身后 1.05m、肩侧 0.72m、眼高 1.52m、视线压说话人眼高 1.42m、FOV 50°。
  旧版按「说话人前 2.25m」定机位，玩家离得近时相机会落到玩家肩上甚至身后（校门实拍暴露）。
- `PlayerAvatar.UpdateDialogueCamera` 不再 `Visible=false`，玩家保留为前景背肩；
  对话面板加 5.5% 上下黑边（`LetterboxTop/Bottom`，鼠标穿透）。
- `--dlg03-five` 五场景实拍（真实 `StartDialogue(npc, focusNode)` + 出厂 `npc_lod_v1`）：
  - `reports/dlg03-dorm-0902.png` 203 宿舍（床/衣柜/海报同框）
  - `reports/dlg03-gate-0912.png` 校门
  - `reports/dlg03-class-0922.png` 教室（课桌/板报同框）
  - `reports/dlg03-hall-1210.png` 2F 走廊
  - `reports/dlg03-night-2105.png` 夜校门（夹具补一盏 3.5m 暖光，不进包）
- 判据：xUnit 725/725（`DialogueCameraRulesTests` 5 条按新几何重写），P1A 1201。
- 未达：NPC 转头 eye line、遮挡淡出、台词口型仍在后续。

## 11. CTL-02 12 帧步态取证（`8859844`）

- 新增 `--ctl02-frames`：主路 (0,-26) 用 `SelfTestDrive` 真实驱动走/跑，专用相机
  在正侧（+X 3.10m）与正前（-Z 3.10m）各拍 12 帧，拼 4×3 contact sheet。
- 四张：`ctl02-walk-side.png` / `ctl02-walk-front.png` / `ctl02-run-side.png` /
  `ctl02-run-front.png`（都是 1564×765）。跑姿侧拍能数清支撑相与腾空相。
- 取证细节：主路人群会横穿镜头，夹具临时隐藏 `CrowdLod`；相机不能用 `LookAt`
  （同一帧刚改 transform 会读到旧矩阵，角色被甩到画面角落），直接写 yaw/pitch。
- 实测位移：walk 1.07–1.15m/组、run 2.67–2.88m/组，与 1.15 / 3.2m/s 吻合。

## 12. PERF-02 桌面三档 + 1% low（本轮部分）

`--p22-perf` 现在除均值外还打印排序后的 p1 / worst（`P22_PERF lows ...`）。桌面 Arc、1291 帧稳态：

| 档 | 均值 ms | fps | 1% low ms | 1% low fps | dc | prim |
|---|---|---|---|---|---|---|
| Low | 14.59 / 15.23 | 68.6 / 65.7 | 20.69 | 48.3 | 462 | 835,266 |
| Medium | 18.26 / 17.96 / 18.53 | 54.8 / 55.7 / 54.0 | 25.08 | 39.9 | 558 | 1,134,038 |
| High | 25.06 / 27.60 | 39.9 / 36.2 | 37.89–45.36 | 22.0–26.4 | 1206 | 1,749,190 |

- 结论：Medium 均值稳过 54fps，但 1% low 只有 39.9fps，长帧来自偶发 hitch；
  High 均值已低于 45fps，属高端档不承诺 45。Low 冷启第一跑 p1 35.6ms（shader 编译），第二跑 20.69ms。
- **未达**：Android/RMX5010 热稳态、30/45/60 目标帧率锁档、低端机仍未测。

## 13. ART-02 置景现状复核（证据，不改资产）

本轮把交接文档列的「还缺」逐项对照场景代码与实拍：

| 项 | 现状 | 证据 |
|---|---|---|
| 教学楼窗洞进深/中挺/窗台 | 已在 `teach_window` 资产内（S11） | `reports/s11-window-closeup-0900.png`：窗洞有进深、双扇中挺、外挑窗台 |
| 空调外机 | S11 立面设备，山墙/立面共 3 台（`build_ac_unit_s41.py`） | 同上，右侧墙面挂机+支架 |
| 竖向管线/雨水管 | `DrainPipe_*` 每段两根 | 同上，钟楼两侧竖管 |
| 门头雨棚 | `teach_canopy.glb` / `site_dorm_door_canopy.glb` | `s11-low-angle-0900.png` |
| 203 床品/衣柜 | `dorm_bed_single+mattress+quilt`、`dorm_wardrobe`、`dorm_shelf` 全部在位 | `p1d-g2-bed-0902.png` |
| 教室陈设 | 课桌/椅/板报/讲台/书包（`classroom_props`） | `p1g-g1-door-0910.png` … `g5-night-2100.png` |
| 校门 09:00 / 主路 | 校门已出图；主路 17:50 的 `--p22-duskcurve` 夹具失效（拍到主菜单键艺，见 §14） | `s13-gate-front-0900.png` |
| 203 夜 | `p1d-g4-night-2100.png` | 已重出 |

结论：交接文档的 ART-02 清单大部分**已是既有资产**，不是缺口；真正还缺的是
「主路 17:50」与「教室 g1–g5 逐张签收」（图已有，未逐张签字）。

## 14. 本轮发现的新缺陷

- `--p22-duskcurve` 六张全部拍到主菜单键艺（`住校手记` 大标题房子图），
  不是游戏内画面——`PrepareProbeScene` 之后主菜单背景仍在前景。属取证夹具缺陷，
  但 ART-03 的 17:30 读数因此拿不到。
- ART-03 现状（p1f 四时段重出）：
  - 06:00 晨：前景压成剪影，黑位死（交接文档「05:30 黑位压死」复现）。
  - 19:00 昏：整帧橙褐、对比低（「17:30 过火」同源，太阳 16:30 起就写死橙红 + 三盏黄昏补光）。
  - 23:00 夜：窗光/路灯可读，但地图边缘以下整块纯黑。
  这三条要动 `DayNightLighting` 的太阳色/补光权重，属美术调色，未在本轮硬改。

## 15. ART-03 调色修正（`7befa66`）

- 黄昏不再是 16:30 就开始的满档橙红：
  - 太阳色 `(0.98,0.56,0.30)` → `(0.96,0.68,0.46)`；
  - 黄昏雾 `(0.55,0.37,0.27)`、环境 `(0.40,0.37,0.34)`、天空 `(0.76,0.55,0.40)`（原三色都更褐）；
  - 三盏黄昏补光 1.05/0.95/0.35 → 0.78/0.70/0.26。
- 晨间：`_dawnAmbientColor` 抬到 `(0.44,0.33,0.26)`，`dawnWarm` 权重 0.65→0.50。
- 重出 `p1f-lighting-dawn/noon/dusk/night`：06:00 主角与路面恢复可读（不再是纯剪影），
  19:00 楼体回到灰蓝底 + 暖侧光，天空仍是橙云但不糊满整帧。
- 判据：xUnit 725/725、P1A 1201、audit 220 PASS（无颜色断言被破坏）。
- **未达**：23:00 地图边缘纯黑、流星尾迹、21:00 五机位矩阵仍未做。

## 16. VAL-04 / REL-01 真机 10 分钟（本轮完成基础版）

设备 RMX5010（`dc57ebe3`，Android 14 / 1264×2780）首次授权可用：

- 安装：`adb install -r builds/android/DormitoryNotes-debug-etc2.apk` → `Success`（增量安装）。
- 启动：`monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1` →
  `topResumedActivity=...GodotAppLauncher`，主菜单正常，键艺/HUD 无黑屏。
- 点击「新开局」→ 覆盖存档确认 → 进入 06:00 第一天，任务「早操任务 → 操场跑道 48m」。
- 触屏驱动：左摇杆区上划 8 次 → 人物前进、06:41 切「早自习 到达教学楼门口」；
  再划 10 次 → 07:37 切「上午课程」；「用」按钮点击无异常；10 分钟后 13:08 仍在「午休时段」。
- 10 分钟浸泡（23:34:54–23:45:08，脚本 `tools/val04-soak.ps1`）：
  - **Thermal Status 全程 0（None）**，电池温度 24.4 → 31.4°C，无降频档触发；
  - 应用全程前台，无崩溃、无软锁、无 ANR；
  - `dumpsys gfxinfo`（窗口内 44 帧）：p50 5ms、p90 6ms、p95 7ms、p99 20ms，janky 1 帧（2.27%）。
- 证据：`reports/val04-shot-1m/5m/10m/final.png`、`val04-shot-play.png`、`val04-shot-walk.png`、
  `_val04-run.log`、`_val04-gfxinfo.txt`。
- **未达**：对话/跑腿全链路未在真机点通（最近具名 NPC 在 203，未走过去）；
  真机帧率仍缺 Godot 侧持续读数（`--print-fps` 传不进 Android），只有 gfxinfo 窗口统计。
- 新缺陷：主路上路灯杆会正插在镜头中心（`val04-shot-interact/final` 同款），
  CTL-01 的 NPC/遮挡淡出仍未覆盖静态杆件。

## 17. ART-04 主角近景体检（证据，未修资产）

`--hero-closeup-shot` 在灰棚里出六张 1.0m/50mm 等效机位：
`hero-closeup-front` / `-three-quarter` / `-side` / `-back` / `hero-full-body` / `hero-backpack-closeup`。

- 正面 39.6° 竖 FOV 下头部占画面 > 50%，五官、鼻影、肤色可读，无明显颈部接缝（被立领遮住）。
- 仍存缺陷：**发丝是整块头盔**，顶面有明显塑料高光；立领/肩线有锯齿状白边；
  背包肩带与衣身交界处有贴图错位。这三条要动头发 shader/卡片与衣领几何，属资产返修，
  本轮只出证据，未改模型。

## 18. ART-03 黄昏取证夹具修复（`eb56142`）

`--p22-duskcurve` 之前六张全是主菜单键艺，根因有两层：
`HUDCanvas` 只是 HUD，主菜单位于 `PanelsCanvas`；开机还有一个 `ZIndex=100` 的 `BootSplash`
（静帧键艺 + 缓推）。现在取证局会同时隐藏 `MainMenuPanel` 并 `QueueFree` 掉 `BootSplash`。

重出 `p22-shot-duskcurve-1035/1055/1070/1080/1095/1110`（17:15→18:30，主路北端朝校门）：

- 17:15 楼体灰蓝、天空初暖；17:50 立面仍读得出窗格，天空橙云但不糊；
  18:00/18:30 过渡到路灯与亮窗接管，没有「一刀切」的黑。
- 这份曲线同时补上了交接文档 ART-02 缺的「主路 17:50」机位。

## 19. CTL-01 静态遮挡（`5ca08a4`）

真机 09:14 站在教学楼柱旁时，第三人称相机整块被柱子占满、主角消失。
根因：射线起点用了 `_camSide` 肩侧偏移，人贴柱时**起点落在柱子内部**，
Godot 默认 `hit_from_inside=false` 直接穿透，相机照旧停在 4m 的柱子里。

修法：起点改到头高（不带肩侧），开 `HitFromInside`；命中后按「命中点占全长比例」
换算回相机距离（原来直接减纵深，会把肩侧横向分量算进去，贴柱时拉过头）。

新增 `--ctl01-pillar` 取证：柱子立在身后 1.4m，
`occluded camDist=0.90（原 4.00）`、移走后 `clear camDist=4.00`，判据 PASS。
证据：`reports/ctl01-pillar-occluded.png` / `ctl01-pillar-clear.png`。

- **未达**：细杆遮挡时相机拉近到 0.9m 会把主角隐藏（退化成肩后第一人称），
  比「被柱子挡没」好，但理想解是让遮挡物半透；这需要给静态件做材质淡出，留后续。

## 20. VAL-04 第二轮真机（最终构建 `5ca08a4`）

设备重新授权后重装 `DormitoryNotes-debug-etc2.apk`（1,123,259,123 B）再跑 10 分钟：

- 19:38:00–19:48:13，**Thermal Status 全程 0（None）**，电池 32.4 → 31.7°C（静置反而降温），
  应用全程前台，无崩溃 / ANR / 软锁；游戏内时钟从 05:55 走到 19:26，
  任务链「清晨洗漱 → 早操 → 早自习 → 上午课程 → 午休 → 晚自习」按点切换。
- `dumpsys gfxinfo`：44 帧、p50 5ms、p95 6ms、p99 23ms、janky 1（2.27%）。
  注：Godot 走自己的 Vulkan surface，HWUI 只统计合成帧，这个 44 帧不能当帧率读数，
  只能作为「无长卡顿」的旁证。
- 证据：`reports/val04c-shot-1m/5m/10m/final.png`、`_val04c-run.log`、`_val04c-gfxinfo.txt`。
- **未达**：真机仍未点通对话与跑腿（触摸导航到具名 NPC 需要连续微操，本轮走到校门/教学楼
  两次都被柱体与门框挡视线）；Godot 侧 `--print-fps` 参数在 Android 传不进去。

## 21. 真机对话/交互（本轮尝试，未点通）

用 `run-as` 灌存档把玩家放到 203 宿舍门口（18, -74.3，朝 -Z），复现到：

- 交互提示正常出现：`[E] 与李笑（值日生）交谈`（`reports/val04e-01-face.png`）；
- 但按移动端「用」按钮（`MobileControls` 实测中心在 2780×1264 视图下 `(2391, 912)`，
  半径 58）连点 4 次都没进对话；`input keyevent 33`（E）同样无效；
- 同一套坐标点「暂停」`(2700,190)` 能正常开合，说明触摸坐标本身没问题。

两种可能，未定论：
① 交互要求目标在准星上，李笑当时在画面左缘、中心射线打在公共电话箱上；
② 移动端「用」按钮的 action 注入在 `InteractionSystem` 里没被消费。

**未改代码、未下结论**，留给下一轮带 Godot 侧日志（`adb logcat -s godot:V`）定位。
设备存档已还原到实验前（`save_auto.json` 备份在 `reports/_dev-save-auto.json`）。

## 22. 真机发现的贴图/材质小问题

- 宿舍门口「宿舍公告」木牌、以及宿舍楼「公共电话」箱体，从背面看文字是镜像的
  （`val04d-04-dialogue.png` / `val04f-04-aim.png`）。说明牌面用了双面材质但只画了正面 UV，
  背面应补一层素色或直接单面渲染。属 ART-02 小项，未改。

## 23. VAL-04 真机「用」键失灵：根因与修复（`92efd7a`）

上一节 §21 的猜测证实是**代码缺陷**，不是准星问题：

- `MobileControls._Ready` 里 `_interaction = Player.GetNodeOrNull<InteractionSystem>(...)`，
  但 `SpawnPlayer()`（`CampusSpike.cs:221`，挂 MobileControls）跑在
  `MountRuntimeSystems()`（`:249`，才把 InteractionSystem 挂到玩家身上）之前，
  缓存一次性写死为 `null`，`case "interact"` 的 `if (_interaction != null)` 永远不成立。
- 真机日志实证：加临时打印后，触摸点**精确落在按钮中心**
  （window 2382,901 → viewport 2034.98,769.84，按钮中心 2035,770，视口 2375×1080），
  仍然没有任何交互日志；把 `_interaction` 改成懒解析后立刻出现
  `[MOBILE] interact target=与李笑（值日生）交谈`。
- 顺带纠正一个误判：Godot 在 `stretch=canvas_items` 下**已经**把触摸换算到视口坐标，
  不需要再乘逆变换（中途加过一次，反而把按钮全点飞，已回退）。

真机端到端（debug 包 + `run-as` 灌存档到 203 门口）：

1. 交互提示 `[E] 与李笑（值日生）交谈`；
2. 点「用」→ 对话打开：旁白条「他正把饭票数了一遍，又折起来塞进笔袋。」+
   李笑「你中午去食堂？」+ 两个选项 + 历史/自动/跳过/告辞；
3. 点一下推进 → 李笑「不用不用……唉，那你看办。素的多半份就行，别加肉。」；
4. 点「历史」→ 900×620「对话记录 最近 3 / 50 条」，三条按旁白/李笑分色；
5. 点「告辞」→ 回到游玩态，交互提示恢复。

证据：`reports/val04h-02-dialogue.png`、`val04h-05-history.png`、`val04h-07-exit.png`，
日志 `reports/_val04h-logcat.txt`。

**遗留**：蹲/跑/跳三个键走的也是同一个 `PadButton` 命中链，本轮未逐个点验；
§22 的镜像贴图未修。

## 24. 真机蹲键与帧率读数补充

- 同一套 `PadButton` 命中链点「蹲」有效：角色明显下蹲（膝弯、重心下降），
  说明按钮层本身没坏，坏的只有 `interact` 分支那个 null 缓存。
  证据：`reports/val04h-08-crouch.png`。
- 设备稳态帧率（Godot 自带 DRS 日志，debug 包）：
  `[DRS] state scale=0.90 frame=16.7ms gpu=11.4–12.5ms`，
  即 **60fps 锁满、GPU 11–12ms**，动态分辨率停在 0.90 档；
  另有 `[P9] quality=Medium average=59.7fps (>=45, player-selected)`。
  这是 VAL-04/PERF-02 第一份真机「持续」帧率读数（此前只有 gfxinfo 窗口统计）。
