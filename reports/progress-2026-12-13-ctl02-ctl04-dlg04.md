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
| xUnit | 724/724 |
| headless | `P1A_PASS checks=1201` |
| 场景审计 | `SCENE_AUDIT_PASS checks=220 na=1 failures=0 groups=48/48` |
| 桌面 Medium | 17.96 / 18.26ms（55.7 / 54.8fps），dc 557、prim 1,134,034、VRAM 1797MB |
| 代码几何 | 未新增（只加纯逻辑/音频合成/UI/材质 shader，无 BoxMesh） |

## 7. 本轮未做（明确留给后续）

- **VAL-01 8 天真人通关**：必须 OS 键鼠 + 自然时钟真人输入，自动化不能替代；未跑。
  本轮跑过引擎自检/取证机位，不代表真人通关。
- **ART-02 剩余**：教学楼立面窗洞/空调/管线/雨棚、203 床品/衣柜、教室书包/讲台细节未做。
- **VAL-04 / REL-01**：RMX5010 当前 `adb devices` 为 `unauthorized`，装不了包；
  REL-01 的当前 HEAD debug APK 已重出（见下），但安装/10 分钟未验。
- **PERF-02**：低端机/1% low/30-45-60 三档未测；桌面 Medium 已在 ART-01 减面后
  重跑为 17.96/18.26ms（55.7/54.8fps），但 RMX5010 热稳态仍未测。
- **CTL-02 的 12 帧 walk/run 侧/正录像**：脚步/滑步数值已量（run slip 0.02m/s），
  逐帧录像取证未做。

## 8. REL-01 当前 HEAD debug APK（本轮重出）

```text
builds/android/DormitoryNotes-debug-etc2.apk
```

导出命令：

```powershell
& $godot --headless --path . --export-debug "Android" "builds/android/DormitoryNotes-debug-etc2.apk"
```

大小/SHA256（HEAD `e082283`，2026-12-13 21:17；含 ART-01 减面 NPC + DLG-03 机位）：

```text
bytes  1,123,242,588（1.046 GiB）
sha256 3A823799D8013A348041E04E92B8EE6D60E46E77187DAF8ED620EC4723F6ADFD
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

## 10. DLG-03 双人越肩机位（本轮新增，部分）

- `DialogueCameraRules.Frame` 从“玩家眼睛近景 + 隐藏玩家”改为双人越肩：
  相机落在说话人前 2.25m、向一侧让 0.95m，视线压说话人眼高 1.42m，FOV 50°；
  玩家保留为前景背肩。窄房间按“玩家身后 0.35m”夹到 1.10m，不穿墙。
- `PlayerAvatar.UpdateDialogueCamera` 不再 `Visible=false`，FOV 从 55 改 50；
  对话面板加 5.5% 上下黑边（`LetterboxTop/Bottom`，鼠标穿透）。
- 证据：`--dlg03-shot --dlg03-indoor` 用受控 `npc_lod_v1` 说话人 + 真实
  `StartDialogue(npc, focus)` 路径出 `reports/p1e-dialogue-camera.png`：
  NPC 正脸在画面中心、玩家背肩在右缘，机位距离 2.25m、FOV 50。
- 判据：xUnit 725/725（`DialogueCameraRulesTests` 5 条全部改到新几何），P1A 1201。
- 未达：宿舍/校门/教室/走廊/夜 5 段实拍、NPC 转头 eye line、遮挡淡出仍候补。
