# 新对话开场提示词 — DormitoryNotes（2026-11-27，M7BM 之后）

> 用法：把本文件整段作为新对话的第一条消息发出（或让助手先 `Read` 这个文件）。
> 本文件在 `reports/` 下，按仓库惯例 **不入库**（reports 默认 ignore），内容含本机绝对路径。

---

---

## 状态更新（2026-11-27 深夜，M7BZ 之后 —— 这段最新，往下第二段起都已过期）

- HEAD **`c403bb6`**（本地，未 push）。**六批纯本地/纯视觉/纯代码工作已全部落地**（不碰真机、没打 APK）：
  `740c31c` M7BU 钟塔改浅色 → `a2b9d5b` M7BV 右翼前移 + 2F 连桥 → `90072b1` M7BW 两翼壁柱/窗台
  → `89e43a2` M7BX 烟柱加粗压黑 → **`58c9c42` 外部会话的资产中性改名（旧名→ai，不是本线的）**
  → `f475b5a` M7BY 玩法 22 人换 v2 + 26m LOD → `c403bb6` M7BZ 单测/性能/文档收尾。
- 另有两笔**并行会话**的提交混在这条线上（`58c9c42` 改名、`b5c3a75`+`c40d07d` 文档去品牌），
  不要 revert、不要重复做；它们只改资产名/注释/文档。
- **单测 583 → 596**：`tests/CrouchPoseTests.cs`（锁 40/80、10/6、10/70 与两段速度）、
  `tests/UniformVariantsTests.cs`（锁肤色不染、鞋底 y<0.15 不动、藏青乘算、近白插值、变体回绕）。
  蹲姿数值抽到 `src/Player/CrouchPose.cs`，PlayerAvatar 的私有常量直接指向它。
- **AUD-541 口径变了**：蒙皮网格（`MeshInstance3D.Skeleton` 非空）**不进「应合批集合」**。
  人群换 v2 后 22 张带 Skin 的网格首跑红了 22 件；静态几何一条没动，checks 仍 210。
- **人群 LOD**：`src/NPC/CrowdLod.cs`，26m 切 `Detail`(v2)/`Simple`(胶囊，抬 0.85m 落地)，
  0.25s 轮询。新探针：`--p22-crowdlod`（近/远可见计数，两档和恒等 22）、
  `--p22-crowdperf`（同机位交替全 v2/全胶囊，**这个机位预热必须 180 帧**，否则 65→35ms 的
  就绪过程会造出假差；实测 +2.8ms/帧）。
- `--p22-perf` 复跑：25 盏 Spill 灯 **−0.05ms**（安静那一轮；`m7bz-perf-1.log` 被并行会话污染，
  slope −8.4ms/段，只作原始记录，别引用）。
- `builds/` 原来缺 `.gdignore`（已被 Godot 扫到过），已补；该目录 git-ignored，提交不了，换机要重建。
- 欠账没变：走/跑残余滑步 0.45/0.66（要 run clip 或降速）、黄昏砖体色差、命名 NPC 是否换 v2
  （会动 AUD-257「≥6 mesh」判据）、**22 套蒙皮模型的真机稳态帧率仍未量（当前没设备）**。

## 状态更新（2026-11-27 夜，先读这段，本文其余部分按此校正）

- HEAD **`4e376d9`**（本地，未 push）。M7BH 之后又提交了五个里程碑：
  `715ff16` M7BH → `e6138ad` M7BJ（黄昏窗归位 + 宿舍两片接光源）→ `9fd5e4f` M7BK（18:00 拉幕改 30 分钟换档）
  → `770546e` M7BL（亮窗逐个起亮）→ `aeeb8fe` chore（`tools/duskcurve_metric.py`）→ `4e376d9` M7BM（裤侧白条）。
- 夜景三条欠账（亮窗光溢出 / 黄昏归位 / 18:00 硬切 / 同步起亮）**已全部销账**，五维数字不变（4.20/4.45/4.35/4.20/4.20）。
- 单测已从 573 涨到 **583**（新增 `tests/WindowLightRulesTests.cs` 10 项）；其余门禁数字不变。
- **§3 的基线表（HEAD `715ff16` / 573 单测）已过期**，只作历史参考；§4 的 D1 也已完成（夜景收口做完了）。
- **§6「裤侧白条判废」只对旧 MVP 身体成立**：v2 身体上没有独立裤子槽、图集又是多视图烘焙，
  「画贴图」确实判废；但**运行期沿腿面生成 ribbon（作为 body 的第 4 个 surface 共用 Skin）已经成功**，
  见 GOAL 报告 M7BM 节。不要再走贴图路，也不要重建材质岛。
- **§10 的第 1/2/3/6/7/8 条已销账**；仍在的是第 4、5、9、10 条（建筑体量、walk cycle 的衣褶部分、
  头发 roughness 贴图、builds 里的历史探针）。
- **M7BP 蹲姿屈膝已做（`73d03cd`）**：动画之后叠加骨骼旋转 + 最低脚踝钉回 0.108m。
  **引擎 `TwoBoneIK3D` 在动画播放时会被写回，别再试**；要改姿态就用「`ProcessPriority=1000` 的节点
  在动画后写骨骼」。站立定格同时从第 0 帧换到 `t=0.25`（passing 相，双脚都在地上）。
- **M7BQ 蹲姿深度与上身前倾（`73d03cd` 之后）**：膝角由 104° 收到 80°（大腿 40°/小腿 80°），
  再对 `Spine`/`Spine1` 叠 10°/6°，从「深蹲」变成「潜行蹲」：膝角 155°→78°、头高 1.374→1.103、
  `headZ` 前移 10–13cm（前倾方向 −Z，与朝向一致）。站姿数不变。复验：
  `--p22-shot --p22-crouch --p22-tag=m7bq`；**蹲行时最低脚踝 0.108–0.115 抖 3–7mm 是已知代价**。
- **M7BR 蹲行收臂（`73d03cd` 之后）**：`BendBoneInSkeletonSpace` 绕**骨架空间横轴**转（上臂 10°、
  肘 70°），手抬到胸前、前移 22cm。**左右臂骨的局部轴不镜像**（右侧 Z+ 会把手甩到身后），
  只能按骨架轴向做；且要用 `Vector3.Left`——模型整体转 180°，骨架 +X 落在人物 −X 上，
  第一版用 +X 手往后跑了 22cm。复验：`--p22-shot --p22-crouch --p22-tag=m7br`，
  离线量轴：`godot --headless --path . --script tools/probe_arm_axes.gd -- LeftForeArm Z 30`。
- **M7BO 步态已改（`f8774d9`）**：`SpeedScale` 不再是 `0.85+0.12v`，而是
  `clamp(speed / 0.73, 0.9, 3.2)`（0.73 = 实测步幅 0.73m/周期 2.0s）；clip 改线性循环；
  Hips 位移轨改「去趋势」保住 6.8cm 起伏。滑步比 走 0.77→0.45、跑 0.83→0.66、蹲 0.53→0.06。
  **走/跑残余是物理冲突**：零滑步要么加 run clip，要么降移动速度，别再调倍率了。
  复验：`godot --path . -- --p22-shot --p22-stride --p22-tag=m7bo`；
  离线量步幅：`godot --headless --path . --script tools/probe_stride.gd`。
- 常用命令新增：`python tools/glb_probe.py <glb> --legs`（量腿轴/外缝半径，与 `AddPantsStripe` 同口径）、
  `--p22-stripe`（越肩机位拍走姿/站姿/夜景三张，白条取证）、
  `--p22-stride`（600m 外空地，蹲/走/跑三档 × 旧/新映射的滑步 A/B）。

---

## 0. 你的角色

你是《住校手记》（DormitoryNotes）的接手工程师。仓库在 `C:\Users\<user>\repo\DormitoryNotes`，
Godot 4.7.2 mono（C# / net9.0）。你在**用户本人的 Windows 11 笔记本**上工作，
当前执行模式是「完全访问」（命令直接在真实系统上跑，不需要申请提权）。

开工前按顺序读三份文件，不要凭本提示词复述规则：

1. `docs/agent-contract.md`（治理契约 v2：DCO 提交、禁止入库本机路径、不 `git add -A`）
2. `README.md`（构建/测试/导出命令）
3. `reports/archive/legacy/GOAL-reference-parity-2026-11-22.md`（画面目标主线，**结论节已写「达成」**）

---

## 1. 硬约束（违反即回退）

1. **串行**：同一仓库可以有多个会话，但只允许一个在改；动手前先 `git status` 确认干净。
2. **只本地 commit，绝不 push**；提交带 `-s`（DCO），身份用 noreply。
3. **不 `git add -A`**；`reports/` 里的证据（截图/日志）要用 `git add -f` 逐条指定。
4. **`builds/` 必须有 `.gdignore`**（空文件）。否则 `builds/` 下的 20 个 `.blend` 会让
   Blender 导入器 `query` 报 `Blender path is invalid`，**整批 reimport 被静默掐断**，
   `--headless --import` 只打清单、不产 `.import`，看起来像 Godot 坏了。
5. **每次 `--import` 都会重写 `project.godot`**（删注释、删 `[editor_plugins]`、删 boot_splash），
   跑完必须 `git checkout -- project.godot`。
6. 用户的三条回答原则：**不确定就直说不确定**（不用模糊话术）、**经验判断必须标注**、
   **每次回答结尾列出「确定的 / 需验证的」并把稳定事实写进记忆**。

---

## 2. 项目一句话背景

把一个程序化生成的「方块校园」做到参考图那种**电影感写实 + 第三人称 + 手游 HUD**：
黄昏压城云、真实比例教学楼、可辨认的学生背影与背包、可用 HUD，以及夜景窗光。

- 参考图：`C:\Users\<user>\Pictures\Screenshots\屏幕截图 2026-11-21 103103.png`
  （压缩版 `reports/ref-target-1600.jpg`，局部 `ref-c1-character.png` / `ref-c2-building.png` / `ref-c3-gate-hud.png`）
- 五个验收维度：构图/机位、人物、建筑、天空光照、HUD（人物与建筑权重最高），
  口径是「同构关系」打分，**4/5 是门槛自评，不等于像素级还原**。

---

## 3. 当前基线（2026-11-27，HEAD `715ff16`）

| 项 | 现值 |
| --- | --- |
| 主角资产 | `assets/art/ai_avatar_v2_uni.glb` **7,205,396 B**（v26：写实头 + 旧身体） |
| 材质槽 | `tripo_tex_material` 18,850 tris / `pack_shell` 480 / `head_skin` 42,471；3 primitive 全带 COLOR_0，44,293 顶点 |
| 骨架/动画 | 53 关节，1 条动画 159 通道 |
| 头贴图 | `head_basecolor` 2048² / `head_normal` 2048² / `head_roughness` 1024²（Godot 抽出的旁挂 jpg/png，必须与 glb 一起入库） |
| 已退场槽 | `hair_shell` / `face_line` / `face_skin` 面数为 0（旧头上的 19 片发梢、4 条几何眉眼随旧头删除） |
| 夜景窗光 | **25 件**：宿舍 2 + 主楼南立面 14 + 两翼 9；按 `WindowLightRules` 20% 确定性抽亮 |
| 门禁基线 | build **0 错 / 36 警告**；单测 **573/573**；audit `checks=210 na=1 failures=0 groups=48/48`，`SPIKE_BUILT nodes=1873`；全链 `SPIKE_PASS built=1873 waypoints=5 walked=101.9m on_floor=True`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1080` |
| 五维 | **4.20 / 4.45 / 4.35 / 4.20 / 4.20（均值 4.28）**，本人 2026-11-27 确认，按数字口径已达成 |

---

## 4. 已锁定的决策（写进本轮提示词）

> 这四条是我在 2026-11-27 用提问工具问过、**用户在 120 秒内没有回复**的决策点。
> 下面给的是**默认取值**（依据：用户历史偏好「每轮批量做大、中途不打断」＋ 上一轮口径）。
> 开工第一句先用一行复述这四条，用户不改就照此执行；用户改了以用户为准。

| # | 决策点 | 默认取值 | 备选 |
| --- | --- | --- | --- |
| D1 | 本轮先攻哪一项 | **夜景质感收口**：亮窗光溢出 + 窗顶「黑眉毛」定位 | 建筑体量（楼梯塔/砖砌中央体量）／人物裤侧白条／Android 真机验收 |
| D2 | 视觉目标状态 | **已达成但继续修欠账**：分数只作参照，不再当闸门 | 彻底关闭 GOAL 只做加分／抬高门槛重开一轮 |
| D3 | 验收与取证纪律 | **沿用现口径**：九图 + 四门禁 + 只本地 commit，reports 用 `git add -f` | 轻量（只拍改动机位）／严格（每轮加 Android 真机） |
| D4 | 能否再花积分生成资产 | **允许，积分还够**（AI 资产工具 的 Tripo H3.1，带参考图 200 积分/次） | 只改代码与几何／先报预算再动手 |

**选 D1 的理由（经验判断，不是事实）**：建筑与人物两项的剩余缺口都已判废过两轮以上
（见 §6），重开风险高；夜景这条是上一轮刚接完线、只差「光溢出」与「黑眉毛」两小步，
单位时间收益最高。若用户要攻建筑，见 §6 的判废前提。

---

## 5. 本轮建议目标（D1 默认）与可量化验收

### 5.1 亮窗光溢出

现状：23 块亮玻璃（14+9）只是「自发光的平面」，墙面与地面不被照亮，近看是贴片。

可选做法（按风险从低到高）：

1. **每块亮窗挂一盏低能量 OmniLight3D**（Range 2.5–3.5m、energy 0.15–0.35、暖色、不投影），
   只在该组窗「亮」时开；23 盏点光的性能与 Forward+/Mobile 表现要先量。
2. **在窗下墙面贴一块竖直的暖色渐变面片**（比 light 便宜，纯视觉），
   但容易读成「发光贴纸的影子」，需要实拍判废。
3. 只在主楼 14 格做 1，两翼不做（远景看不出）。

验收：`night-mainblock` 与 `dusk-campus` 两帧实拍；墙面上能看出「窗下有一小片暖光」，
但**不能**出现明显光斑圆环或把窗框照亮成白线；帧率不得低于改动前（桌面同上限）。

### 5.2 窗顶「黑眉毛」定位（M7BD 遗留）

现象：每樘窗正上方一块 0.9×0.3m 的暗斑，整齐重复像污渍。
已排除：空调外机（`--p22-hideac` 隐掉全部 16 台后暗斑仍在）、AC 自发光 0.05→0.16 无变化。
来源未定：壁柱/线脚/窗框都是通长或竖条，形状对不上。

建议做法：**逐类隐藏法**——用 `VisibilityRange` 或临时脚本分批隐藏
`Vis_WinFrameBatch` / `Vis_WinSillBatch` / 壁柱 / 线脚 / 檐口，一次只隐一类，
同一机位 `teach-facade` 连拍，找出暗斑消失的那一类；不要靠猜再改参数。

验收：给出「暗斑由 X 产生」的单因证据（一张隐藏后暗斑消失的对比图），再决定修不修。

---

## 6. 不要重试清单（已逐张渲染判废，节省时间用）

- **颈部接法 v1–v26**：纯权重切、bisect 外扩、bmesh 桥接、自建漏斗、径向加宽、
  逐圈平均 UV、最近邻 UV、32 段颈管、剖面颈管、翻法线……全部失败；
  定型方案是 `builds/head/merge_v26.py`（收颈 + 领口内衬 + 删旧脖 202 面），要动先读它。
- **整圈发带/双层发片**：侧视成「深色硬壳旗子」；发壳只能靠**离散发梢**改。
  但 v26 已经没有发梢了（随旧头删掉），新发型是 Tripo 整块短发。
- **裤侧白条**：几何面片（后视伸白鳍、膝弯断成两截）与材质岛（腿只有约 200 面，必然锯齿）两法都判废；
  要做得先提高裤腿网格密度或改贴图。
- **外凸楼梯塔 / 屋顶阁楼**：正午顶光下没有侧面投影，读成「浅色板 / 电梯井」；
  9×3.4、9×5.2、5.2×4.2、5.2×6.2 四版全删。要再做得换光照前提（凹进式玻璃梯间、挑檐暗槽）。
- **14 片竖向发束**：近景变成一整圈竖条黑筒 + 耳侧银片。
- **相机 1.58m**：人物放大到接近参考，但鞋底切出画、构图变差；现用 `CamSide .75 / CamHeight -.30 / CamDist 1.72 / CamFov 34 / pitch .20`。
- **流星烟带**：已按用户口径「不还原」冻结，别再加。

---

## 7. 常用命令（PowerShell，绝对路径）

```powershell
cd C:\Users\<user>\repo\DormitoryNotes
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;" + $env:PATH
$git    = "C:\Program Files\Git\cmd\git.exe"
$godot  = "C:\Users\<user>\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
$dotnet = "C:\Users\<user>\.dotnet\dotnet.exe"

# 编译（门禁 1）
& $dotnet build DormitoryNotesGodot.csproj -t:Rebuild *> reports\<tag>-build.log

# 单测（门禁 2）
& $dotnet test tests\DormitoryNotesGodot.Tests.csproj *> reports\<tag>-test.log

# 场景审计（门禁 3）
& $godot --headless --path . --quit-after 30000 -- --audit *> reports\<tag>-audit.log

# 全链自检（门禁 4：SPIKE + DORM2F + P1a）
& $godot --headless --path . --quit-after 30000 *> reports\<tag>-selftest.log

# 审计/自检后一定要还原被重写的工程文件
& $git checkout -- project.godot

# 资产有改动才需要导入（约 50s）
& $godot --headless --path . --import *> reports\<tag>-import.log
& $git checkout -- project.godot
```

P22 九图（`--p22-skip=N --p22-take=M` 分段渲染，规避 Intel Arc 连拍第 7 张丢设备）：

```powershell
& $godot --path . -- --p22-shot --p22-tag=<tag> --p22-skip=0 --p22-take=3
```

机位表（0 起）：

| index | label | 分钟 |
| --- | --- | --- |
| 0 | campus-approach | 720 |
| 1 | mainblock-view | 720 |
| 2 | over-shoulder | 720 |
| 3 | teach-facade | 720 |
| 4 | in-noon | 720 |
| 5 | in-dusk | 1070 |
| 6 | over-shoulder-dusk | 1070 |
| 7 | dusk-campus | 1070 |
| 8 | in-night | 1290 |
| 9 | night-mainblock | 1290（21:30） |

其他开关：`--p22-nocrowd`（去掉人群）、`--p22-hideac`（隐藏全部空调外机）。
日志里 `P22_PRIMS` 打当前帧 primitive 数，`SPIKE_BUILT nodes=` 打 built 计数。

Blender（只有改资产时才用）：

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --python builds\head\merge_v26.py
```

---

## 8. 关键文件索引

| 文件 | 作用 |
| --- | --- |
| `src/CampusSpike.cs` | 整个校园的程序化搭建（教学楼缩放根 `_teachingScaleRoot`、窗阵 `BuildFacadeWindows`、两翼 `Wing`、夜景亮玻璃） |
| `src/World/DayNightLighting.cs` | 昼夜曲线、路灯/走廊灯/窗光分组开关（按名收 `WGlow*`，**只收 `MeshInstance3D`**） |
| `src/Core/WindowLightRules.cs` | 纯逻辑：分组灭灯时刻、`IsCellLit(salt,row,col)` 确定性抽亮（有 573 条单测覆盖） |
| `src/Audit/SceneWiringAudit.cs` | 210 项场景审计；**AUD-411 钉 `WGlow` 共 25 件**，改窗阵布局要同步 |
| `src/P1aSelfTest.cs` | P1a 1080 项自检；P1f 断言 `../Campus/TeachingScaleRoot/WGlowT_0` 的路径与昼夜可见性 |
| `src/P22GateShot.cs` | 九图取证脚本与机位表 |
| `src/PlayerAvatar.cs` | 主角材质覆写链（179–248 行）：`AiPack` / `face_skin` / `face_line` / `pack_shell` / `head_skin` |
| `tools/inspect_uni.gd` | 四视角模型取证（`--model=` 换模型，输出 `reports/inspect-uni-{back,front,side,backclose}.png`，必须与 C# 同口径覆写） |
| `builds/head/merge_v26.py` | 头部合并**定稿脚本**（收颈系数、领口内衬分桶、旧脖删除判据都写死在里面） |
| `builds/head/export_glb3.py` | 导出 glb（贴图改名、roughness 降 1024、删 metallic 节点） |
| `reports/archive/legacy/GOAL-reference-parity-2026-11-22.md` | 画面主线全部历史 + 评分 + 欠账清单（**最重要的一份背景**） |
| `（资产报告已移除）` | 主角资产报告（面数/材质/关节/动画/尺寸） |
| `docs/scene-wiring-audit.md` | 审计口径与历史快照（含 draw 构成、合批规则） |

面部对位参考（Godot 绑定空间，判断头位是否漂了）：
眼 y≈1.436、间距 0.070、脸中线 x≈-0.018、眼面 z≈0.10、唇 y≈1.381、下巴 1.36、额顶 1.556、头半宽 0.104、头深 0.114。

---

## 9. 收尾清单（每轮都做）

1. 更新 `reports/archive/legacy/GOAL-reference-parity-2026-11-22.md`：加一节 `## <tag>（日期）：标题`，
   写清「由来 / 做法 / 判废记录 / 结果与门禁 / 评分（经验判断）」；
   结论节的欠账清单同步（做掉的划掉，新发现的补上）。
2. 截图命名 `p22-<tag>-<label>.png`；对照图 `M<tag>-*.png`；日志 `<tag>-{build,test,audit,selftest}.log`。
3. `git status` 只含本轮改动；`reports` 证据 `git add -f` 逐条加。
4. commit message 模板：`<tag>: <一句话>` + 块状说明改动 / 判废 / 门禁数字 / 文档更新；
   `git commit -s`，绝不 push。
5. 回答结尾按用户三原则：确定的、经验判断的、需要验证的分开列，并把稳定事实写进记忆。

---

## 10. 还没解决的（新对话可以挑，但先看 §4 的 D1）

1. ~~亮窗无光溢出~~ → **M7BI/M7BJ 已解决**（23 盏 Spill + 宿舍两片）。
2. ~~窗顶「黑眉毛」来源未定~~ → **M7BI 已解决**（AC 排水管 Cylinder 参数写反）。
3. ~~裤侧白条缺~~ → **M7BM 已解决**（运行期 ribbon 作为 body 第 4 个 surface，共用 Skin）。
4. ~~建筑体量：外凸楼梯塔 / 砖砌中央体量（四版判废）~~ → **M7BT 换路线做成了一半**：
   不再加体量（M7W 电梯井 / M7AY 贴板两次判废都说明加立方体在这个光照下不成立），
   改成中央三开间「读成砖体」——四道壁柱换砖加厚 + 窗间墙高度的砖带 + 钟龛处断开让位。
   正午读得出来，**黄昏色差不足**（暖光把砖与墙拉到一起），要更强得先换光照前提。
5. 主角的步态已在 M7BO 改对、蹲姿已在 M7BP/M7BQ/M7BR 补全（膝角 155°→78°、头高 1.10、
   `headZ` 前移 10–13cm、手抬到胸前 +22cm、脚踝钉在 0.108m），仍在的是：**衣褶**没有（贴图决定）、
   蹲行手臂仍跟着步行 clip 摆（要「端着」得单独做蹲行 arm clip）、走/跑仍有 45%/66% 残余滑步
   （要么加 run clip 要么降速，调倍率已到头）。
6. ~~同框 NPC 只有明度变体~~ → **M7BS 已解决**：校服色在 `COLOR_0`（外套族 #4f575f），
   只重写这一族得到「原色/藏青/深灰/墨绿/酒红」五套（`src/NPC/UniformVariants.cs`），
   皮肤/裤腿/鞋底不动；`VertexColorUseAsAlbedo` 必须显式开，否则顶点色不参与渲染。
   复验：`--p22-shot --p22-crowd --p22-tag=m7bs`。
7. ~~Android：M7BH 的夜景亮窗没上过手机；`builds/android/DormitoryNotes.apk` 仍是旧包~~ →
   **M7BN 已解决**：13:13 重出 debug 包（203,552,946 B，含 M7BG–M7BM），装进 RMX5010 后
   19:05 晚自习 25 块亮窗 + 白条都上机了；截图 `reports/m7bm-android-*.png`。
8. ~~移动端性能无客观实测~~ → **M7BN 已量**：`tools/atrace_fps.py` 解析 `atrace gfx` 的
   `VkThread queueBuffer`，120Hz 屏上两段都 119.5–119.9fps（**atrace 2× 口径，实际 59–60fps**）、>33ms 帧 0；见 `reports/m7bm-android-fps.txt`。
   仍缺：低端机、60Hz 屏、发热 10 分钟后的稳态。
9. 头发的镜面高光由 2048 roughness 贴图决定，几何改不动。
10. `builds/probe_*.gd` 等历史探针脚本仍在 `builds/`（被 ignore，不影响构建）。

---

## 11. 不确定项（不要当事实用）

- AI 资产工具 的积分余额：上次记录 1,525，用过 200（Tripo H3.1 带参考图），之后每天签到 +300；
  **实际余额没有核对**，要生成前先看客户端。
- 写实头的面部细节在不同 FOV/距离下的稳定程度：只在 900×1100 的四视角与 1920×1080 的
  `over-shoulder` 上验过，没有做过近景 1m 的特写。
- `head_skin` 的 roughness 0.78 / specular 0.16 是经验取值，没有 A/B 对照。
- 桌面 4.28 分与「76–80% 观感相似度」都是经验判断，不是测量值。
