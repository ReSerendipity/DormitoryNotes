# 主角质量优先精修工单（HQ-01～HQ-12）

> 日期：2026-12-06
> 状态：执行中（2026-12-07）。HQ-01 完成；HQ-02/03 收口为「只保留 basecolor + 头部亮度着色器」，烘焙 normal/AO 均判弃；HQ-06 已落地零积分前片修复（删除胸前重复背包 + 弧形拉链前片 + 背侧旧包缩比），领口/肩带边缘与方正背包仍未达参考；HQ-09 已完成 HQ GLB 首选加载与头部材质；HQ-10 已落地默认 Medium、设置面板 Low/Medium/High 循环与 quality 持久化，自动调档只提示不强制。配件/LOD 仍未接。未消耗 Cowork 积分。
> 范围：只做主角。人群、NPC、场景、道具、音频不在本单。
> 关联验收：[hero-quality-acceptance-2026-12-06.md](hero-quality-acceptance-2026-12-06.md)
> 关联任务书：[visual-parity-taskbook-2026-11-30.md](../reports/archive/legacy/visual-parity-taskbook-2026-11-30.md) P3
> 关联报告：[wo08-hero-v3-firstpass-2026-11-30.md](../reports/archive/legacy/wo08-hero-v3-firstpass-2026-11-30.md) §10–§11
> 阶段收口：[reports/archive/hero-quality/hq02-03-closeout.md](../reports/archive/hero-quality/hq02-03-closeout.md)

## 0. 复核结论：先纠正三个事实

1. **v4 GLB 没有内嵌贴图。**
   `assets/art/models/avatar/ai_hero_v4_all.glb` 为 5,344,216 B、119,500 tris、67 骨、7 条 clip、2 个网格 / 2 个材质（`hero_body`、`hero_head`）；GLB 的 `images` 为空，材质也没有 `normalTexture` / `metallicRoughnessTexture`。

2. **运行时目前只绑了 basecolor。**
   身体用 `ai_hero_v4_basecolor.jpg`（2048²），头部用 `ai_hero_v4_head_basecolor.png`（2048²）。`src/PlayerAvatar.cs` 的 `ApplyHeroV3Material()` 新建 `StandardMaterial3D`，只传 `AlbedoTexture`；身体 roughness 0.62、头部 0.78，没有 normal/ORM 绑定。因此“头 GLB 自带 normal/roughness”的说法在运行时并不成立，必须重新接回。

3. **原始 PBR 素材还在，不需要重生成。**
   `assets/art/raw/ai_hero_v4_headed_rigged.fbm/` 里有 2048² 的 `tripo_model_basecolor.jpg`、`tripo_model_normal.jpg`、`tripo_model_metallic.jpg`、`tripo_model_roughness.jpg`；`ai_hero_v4_head_bust.fbx` 是高模头源。身体 normal 可用高模 `ai_hero_v4_tripo.fbx` 重新烘 4K；头部 normal/roughness 需从头部源提取或高模重烘。

4. **骨架已含手指和眼球，但没有下颌/眼睑。**
   67 骨中有 `Left_Eye` / `Right_Eye`、左右手五指（Thumb/Index/Middle/Ring/Pinky）；没有 `Jaw`、`Brow`、`Eyelid` 骨。近景表情只能走 blend shape 或补骨，不能假设现成面部绑定。

5. **材质不能按面拆槽。**
   `docs/tuanjie-cowork-ai-asset-guide.md` §7 已记录：Tripo 网格是大量碎片岛，按面/按权重切“袖子”会切进躯干并产生锯齿、白斑。上一轮口头方案里的“5–6 个材质槽”作废；改为**一个身体材质 + normal/ORM 贴图分区**，只有背包、头发这类完整岛或独立覆盖件才单独加材质。

## 1. 已锁定决策

- 路线：**零积分精修**，不重生成全身。
- 脸部：**做剧情近景**，按 1 米内可读验收。
- 平台：**PC 优先**，4K 贴图 + 三级 LOD；安卓后续单独降档。
- 画质：**玩家可选**，PC 默认 Medium，High 可选，Low 保底；不再自动强制降档。
- 动作：**不买 Cowork 动作**；UniMate/HYMotion 已实测给不出 4–6.5 m/s 的长步幅，改用 Mixamo/Blender。只替换 walk/run/sprint，姿态类 clip 保留。
- 预算：HQ-01～HQ-11 为 0 积分；HQ-12 为唯一可选付费闸门。

## 2. 冻结规格

| 项 | 目标 |
|---|---|
| 身高/原点 | 1.70 m，脚底原点，scale=1，不改朝向约定（v4 仍 270°） |
| LOD0 | ≤120,000 tris；身体+头仍 119,500，新增发片/背包/鞋/领口预算 ≤8,000；超出则减身体到 111,500，**不减头** |
| LOD1 | 55,000–60,000 tris，2K 贴图 |
| LOD2 | 18,000–20,000 tris，1K 贴图，静态脸 |
| 材质数 | ≤4：身体 1、头 1、头发 1、配件 1（配件尽量并进身体图集） |
| 身体贴图 | basecolor 2K（源只有 2K；4K 仅超分/手修）、normal 4K（高模烘）、ORM 2K（R=AO/G=roughness/B=metallic） |
| 头部贴图 | basecolor 4K（2K 超分+手修）、normal 4K（高模烘）、roughness 2K |
| 头发 | 1K alpha 发片；≤4,000 tris；独立 alpha 材质 |
| 配件 | 背包+鞋+领口共 2K atlas；≤5,000 tris |
| 显存 | 运行期 ≤100 MB；4K 仅 PC；安卓后续 2K |
| 动画 | 保留 7 条 clip；只替换 walk/run/sprint；无 root motion |
| 步态目标 | 4.0 m/s 滑步比 ≤0.12；6.5 m/s ≤0.18；蹲姿 ≤0.12 |
| 性能目标 | 本机 Arc 集显 1080p Medium ≥35 fps（可玩线，相对 v4 基线下降 ≤10%）；RTX 3060 级 1080p High 60 fps 为目标 |

> 说明：任务书旧口径是 12 万 tris。本单把 LOD0 硬上限设为 120k，新增配件只给 8k；若配件超预算，优先减身体，不减头部——近景脸优先于身体剪影。

## 3. 视觉基线（来自 `wo08c-hero-v4-compare-2026-12-01.png`）

| 项 | 参考图 | 当前 v4 | 本单目标 |
|---|---|---|---|
| 头发 | 蓝黑直发波波头，发尾齐、侧面有体积 | 暖光下偏棕，顶部略塌 | 冷黑发色，发尾利落；发片补侧面体积 |
| 背包 | 方正直立，顶边近肩胛，前袋/拉链清楚，肩带贴肩 | 偏圆、偏大、下坠到腰下，肩带粗且外浮 | 硬壳 8 件套，整体上移，肩带贴肩 |
| 领口 | 藏青内领清楚 | 领口偏白/偏细 | 补藏青领口壳或贴图带 |
| 外套 | 白身 + 藏青袖，分界干净 | 大体接近，暖光下袖色偏灰 | 颜色分界锐利，白身不被暖光染黄 |
| 裤子 | 藏青直筒，裤脚利落 | 接近 | 保留，修裤脚与鞋口衔接 |
| 鞋 | 白色低帮，鞋底干净 | 画面下缘被裁，未确认 | 白色低帮鞋壳，鞋底接地，不糊白 |
| 脸 | 参考图未给正脸 | 写实头已合并，2K 无 normal | 1 米近景五官可读、皮肤不塑料 |

## 4. 工作分解

| ID | 任务 | 产物 | 负责 | 积分 | 依赖 | 完成判据 |
|---|---|---|---|---|---|---|
| HQ-01 | 资产/PBR/骨骼事实锁定 | `reports/archive/hero-quality/asset-audit.md` | Code/QA | 0 | 无 | 数字、贴图尺寸、骨骼名与 GLB 解析一致 |
| HQ-02 | 身体 PBR 接回 + 4K normal 烘培 | `body_basecolor` / `body_normal` / `body_orm` | Blender | 0 | HQ-01 | normal 有布料/接缝细节；无接缝；metallic=0 |
| HQ-03 | 头部 PBR + 4K 近景贴图 | `head_basecolor` / `head_normal` / `head_roughness` | Blender | 0 | HQ-01 | 1 米脸不糊、不塑料；颈缝隐藏 |
| HQ-04 | 近景面部：注视/眨眼/下颌 | GLB morph targets + `FaceController.cs` | Blender + Code | 0 | HQ-03 | 眨眼 0.15–0.2 s；下颌 8–12°；注视 ±8° |
| HQ-05 | 头发发片 | 3 层发片 + 1K alpha | Blender | 0 | HQ-03 | 侧面体积成立；无 z-fight/秃块 |
| HQ-06 | 背包/鞋/领口覆盖件 | `pack_shell` / `shoe_shell` / `collar` | Blender | 0 | HQ-02 | 5 姿态不穿模；肩带贴肩；鞋底接地 |
| HQ-07 | walk/run/sprint 替换 | `ai_hero_v4_hq.glb` 动作轨 | Blender + Code | 0 | HQ-01 | 7 clip 保留；滑步比达标；冲刺有腾空 |
| HQ-08 | 三级 LOD | `ai_hero_v4_hq_lod1/2.glb` | Blender | 0 | HQ-02–06 | 8 m/20 m 切换无跳变；蒙皮不炸 |
| HQ-09 | 运行时材质/加载接入 | `src/PlayerAvatar.cs` | Code | 0 | HQ-02/03/08 | v4_hq 优先，v4/v3 兜底；按表面覆写 |
| HQ-10 | 画质可选 + 设置持久化 | `SettingsPanel` / `UiSettings` / `VisualQualityAutoTuner` | Code | 0 | 无 | 默认 Medium；切换生效；不自动强降 |
| HQ-11 | 证据包与全量回归 | 图/日志/构建/测试/P1A | QA | 0 | 全部 | 验收清单全绿 |
| HQ-12 | 可选：只重做头（唯一付费闸门） | 头部重贴图或头模 | Cowork + Blender | 60 或 200 | HQ-03/04 未达标 + 用户批准 | 1 米脸达标即停；不动身体/动作 |

### HQ-02 身体 PBR（零积分）

- 先从 `assets/art/raw/ai_hero_v4_headed_rigged.fbm/` 核对 2K basecolor/normal/roughness 与 v4 身体 UV 是否对齐；用棋盘格/UV 检查，不靠肉眼猜。
- 对齐：直接接回 2K normal/roughness，并用 `ai_hero_v4_tripo.fbx` 高模对 119.5k 低模烘 4K normal；不对齐：以高模重烘为准，`.fbm` 只作参考。
- normal 贴图确认切线空间与绿通道方向；Godot 用 OpenGL 约定，DirectX 烘出的图要翻绿。
- basecolor 用 sRGB，normal/ORM 用 Non-Color；材质标量 roughness 设为 1.0，避免压掉 ORM 的 G 通道。
- 生成 `body_orm.png`：R=AO、G=roughness、B=metallic；metallic 全 0；布料 roughness 0.55–0.75，鞋/包区域按材质再调。
- 保持**一个身体材质**；裤子白条仍由现有 `AddPantsStripe` 独立表面处理，不并进身体图集。
- 禁止按面切“袖子/皮肤/裤”材质槽；禁止把 v3 的 2K normal 直接套到 v4（UV 不同）。

### HQ-03 头部 PBR（零积分）

- 从 `ai_hero_v4_head_bust.fbx` 提取/重烘 4K normal；若源没有 normal，用高模头对 11.8k 头低模烘。
- `head_basecolor` 从 2K PNG 超分到 4K 后手修眼周、唇、鼻翼；不要只做无脑超分。
- `head_roughness` 2K：皮肤 0.55–0.68、唇 0.35–0.45、发际/眉毛 0.5–0.6；不要全身一个 0.78。
- 头部继续用 PNG，不走 JPEG；Godot 对 Tripo JPEG 解码失败是老坑。
- 颈部和身体肤色要对齐；颈缝用贴图/权重过渡隐藏，不能出现一圈亮线。

### HQ-04 近景面部（零积分）

- 先验证 `Left_Eye` / `Right_Eye` 是否真的带眼球权重；有权重就做注视，没有就补眼球/权重，不直接假定可用。
- 做 3 个 morph target：`Blink`、`JawOpen`、`BrowDown`；如果眼睑拓扑闭不上，补上下眼睑片，不硬做全脸绑定。
- `FaceController.cs`：随机眨眼 2–6 s、注视目标夹在 ±8°、对话情绪只做 Blink/Jaw/Brow 三个通道；不做完整表情系统。
- 下颌优先用 blend shape；blend shape 拉扯下巴时再考虑补 Jaw 骨。
- 验收镜头：1.0 m、50 mm 等效、1080p、脸占画面高度 ≥25%；眼睛/嘴可读，不能黑眼窝或塑料高光。

### HQ-05 头发（零积分）

- 保留原发体，不做“切头 mesh”；在外面加 3 层发片：后发块、侧发束、前刘海。
- 6–10 张 card，1K RGBA，alpha scissor；发片不投影，原发体保留投影。
- 发色改冷黑：basecolor 亮度压到 ≤0.10，避免黄昏暖光下读成棕发；高光走各向异性，不靠提高亮度。
- 发尾要齐，侧面要有体积；不要做成一根根细发丝，当前面数和风格不需要。

### HQ-06 背包/鞋/领口（零积分）

**2026-12-06 执行现状（零积分，已落地）**

- 根因：v4 低模的身体前侧生成了**完整重复背包**，不是独立配件；删除前包会留下胸口大洞，洞后直接看到背侧包体。
- 已判弃：删前包裸洞、背面外套镜像补片、平板前襟、椭圆穹顶、包裹式前襟、前包压扁成衣襟、取前包贴身体背面当胸襟；`holes_fill` 只补 1 个面（最大环 126 边，不是单环）。
- 已落地：按连通块删除胸前重复背包 **8,825 顶点 / 约 15,250 tris**；新增 **170 顶点弧形前片（288 tris）+ 28 顶点中央拉链（26 tris）**，前片 UV 取身体图集白布料区，权重按 Hips/Spine/Chest/UpperChest/Neck 渐变；背侧旧包 **3,856 顶点** 以 `(0.15, 1.30)` 为 pivot，宽/厚 ×0.85、高 ×0.80。
- 结果：`ai_hero_v4_hq.glb` 5,261,028 B（2026-12-07 动画修复后；旧 4,917,608 B 为 REST 静止动作版）；身体 92,450 tris、头 11,800 tris、`Icosphere` 80 tris，合计 104,330 tris；2 材质、67 骨、7 clip、无内嵌图片；LOD0 ≤120,000 达标。
- 仍不足：前片是拓扑修补而非参考款前襟，领口/肩带边缘仍有锯齿，背侧仍是缩比旧软包而非方正 8 件套硬壳；鞋壳、藏青立领未做。近景侧后仍有一块深色阴影/侧片，需走跑蹲姿态确认是否穿模/破洞。

- 背包：保留原包作内衬，外面加重建硬壳 8 件套（主壳、前袋、两条肩带、提手、扣件、侧袋、反光条）；整体上移到肩胛—腰线之间，底边不低过腰线。
- 肩带：贴肩，不外浮；绑到 Chest/Spine/Shoulder，走/跑/蹲/坐四个姿态检查穿模。
- 鞋：保留脚部网格，加白色低帮鞋壳（鞋底、鞋面、鞋头、鞋带）；鞋底接地，不穿地。
- 领口：原模型没有立起的藏青内领就补一圈 200–400 tris 的领口壳；有贴图带就修贴图，不叠加两层。
- 配件尽量并进一张 2K atlas，减少 draw call；不要为每个小件开新材质。

### HQ-07 位移动作（零积分）

**2026-12-07 执行现状（动画已恢复，滑步未达标）**

- 根因：`build_hero_v4_hq_frontfix.py` 为改 rest pose 几何设置了 `arm.data.pose_position="REST"`，导出前未复位，`ACTIONS` 模式把 7 条 clip 全烘成静止姿态。
- 已修复：导出前切回 `"POSE"` 并 `view_layer.update()`；HQ GLB 重导为 5,261,028 B，Godot 强制重导入 `.scn` 3,003,278 B。
- 已复核：Blender 逐帧对比 HQ 与原始 v4 的 67 骨 × 7 clip，最大平移差 0.00033 m、最大旋转差 0.00276 rad（浮点误差级）；walk/run 脚踝行程与 v4 完全一致。
- 仍失败：Godot `--p22-stride` 实测 `walk 0.45`、`run 0.66`、`crouch 0.04`；蹲行已过 0.12，walk/run 未达 0.12/0.18。现有 clip 步幅不足以覆盖 4.0/6.5 m/s，不能靠 `SpeedScale` 硬追。
- 下一步：按工单用 Mixamo/Blender 替换 walk/run/sprint（步幅 0.75–1.0 / 1.2–1.6 m，冲刺带腾空），重定向到 67 骨并开脚部 IK；旧 UniMate/HYMotion sprint 已在本仓证伪，不接。

**2026-12-07 第二轮执行现状（正常走/跑/跳已可用，走速下调）**

- 用户反馈「正常行走、跳跃都太奇怪」后重新诊断：正常 W 4.0 m/s 因 `LocomotionRunSpeed=1.2` 直接播 run clip；跳跃没有动作分支；HQ walk/run 实测步幅与旧 0.427/1.062 常量不符。
- 已改：正常 W 走 walk clip，Shift 才走 run；`WalkSpeed 4.0→2.0`、`SprintSpeed 6.5→3.2`；walk/run 常量改为实测 0.67/0.88，蹲行单独 0.45。
- 步态：`--p22-stride` 实测 walk **0.01**、run **0.12**、crouch **0.04**，分别过 0.12/0.18/0.12。
- 跳跃：无独立 clip，空中以 walk passing 相为底、髋/脊柱/腿回绑定姿态后叠对称收腿，落地回 locomotion；不再“端着 idle 飘起来”。
- 代价：跑图速度明显变慢。要恢复 4.0/6.5 且不滑步，仍需新 walk/run/sprint clip（步幅 0.75–1.0 / 1.2–1.6 m）。
- 验证：`dotnet build` 0 错误；`dotnet test` 613/613；headless 30000 帧 `P1A_PASS checks=1130`、`SPIKE_PASS built=1699`。

- 只替换 walk / run / sprint；`idle`、`crouch_idle`、`look_back`、`sit`、`sit_bench` 保留，禁止重做姿态类。
- 用 Mixamo 或 Blender 动作重定向到 67 骨；优先选步幅 0.75–1.0 m 的走路、1.2–1.6 m 的跑步、带腾空相的冲刺。
- 重定向后重新量 clip 地速，更新 `PlayerAvatar.cs` 的 walk/run 步幅常量；不要沿用旧的 0.427 / 0.584。
- 打开脚部 IK/grounding，压脚底滑动；冲刺必须能看出腾空和摆臂，不能是“快放走路”。
- 用 `--p22-stride` 做 A/B；4.0 m/s 目标 ≤0.12，6.5 m/s 目标 ≤0.18；不达标先调 clip/倍率，不靠无限加 `SpeedScale`。

### HQ-08 三级 LOD（零积分）

- 从 HQ 成品减面：LOD1 55–60k、LOD2 18–20k；保留 UV、权重、材质分区。
- LOD1 头发减到 2 层发片，背包减到主壳+肩带；LOD2 头发改 1 张 billboard，面部 morph 关闭，鞋/包合并。
- Godot 用独立 `MeshInstance3D` + `visibility_range`；8 m / 20 m 切换，阴影 LOD 同步。
- 检查蒙皮 AABB、脚底接地、材质不丢；LOD 切换不能出现爆点/黑块。

### HQ-09 运行时材质/加载接入（零积分）

- `src/PlayerAvatar.cs` 新增 `ApplyHeroV4HqMaterial()`；按**表面材质名**分流 `hero_body` / `hero_head`，保持现有双表面结构。
- 加载顺序：`ai_hero_v4_hq.glb` → `ai_hero_v4_all.glb` → v3 → v2；HQ 资产缺失时静默回退，但日志必须打印实际资产名。
- HQ 基础 GLB 加载后，实例化 `ai_hero_v4_hq_lod1.glb` / `_lod2.glb` 作为同骨架子节点，按 `visibility_range` 绑定 8 m / 20 m；LOD2 关闭面部 morph。
- 材质：身体 basecolor+normal+ORM，头部 basecolor+normal+roughness；metallic=0；粗糙度/metallic 走贴图，不再全身一个标量。
- 保留 `AddPantsStripe` 的独立白条表面；不要节点级 `MaterialOverride` 把身体/头两张图压成一张。
- 旧 `ApplyHeroV3Material()` 保留给 v3 兜底，不要删。

### HQ-10 画质可选 + 设置持久化（零积分，2026-12-07 完成）

- `VisualQualitySettings.Current` 默认 `Medium`；`High` 可选，`Low` 保底；PC 不再默认 `High` 后又被自动降到 `Low`。
- `SettingsPanel` 把“画质档：后续版本”改成可点击按钮 `QualityButton`，循环 `Low → Medium → High`；`SaveSettingsRules.IsSettingSupported(Quality)` 改为 true，`UnsupportedSettingLabel` 只保留音量。
- `UiSettings` 在现有 `user://ui_settings.cfg` 增加 `quality` 键；不改存档结构；GUI 启动建造前读取并应用。缺键/损坏回退 Medium，避免 Enum 0=Low。
- `VisualQualityAutoTuner` 改为只提示：进入 Playing 后预热 2.5s、采样 3s，低于 45 fps 只发一次 `NoticeEvent`“帧率偏低，可在设置中降低画质”，不写 `Current`、不改渲染比例。
- `VisualQualitySettings.ApplyRuntime()` 统一切换环境/太阳；PC 3D 比例 Low=0.8、Medium/High=0.9，移动端仍交给 `DynamicResolution`。
- 同步更新 `src/P1aSelfTest.cs` 的画质按钮循环/持久化断言，并新增 `tests/VisualQualitySettingsTests.cs`。
- 证据：`reports/p1e-settings-screenshot.png`、`reports/p1e-a11y-settings-150.png`、`reports/archive/hero-quality/hq10-headless-30000.log`。

### HQ-11 证据与回归（零积分）

- 新增 `--hero-closeup-shot`（窗口模式）：固定 1.0 m / 50 mm 机位，拍 `closeup-1m`、`closeup-blink`、`closeup-jaw`、`closeup-gaze`；如果来不及新增，先用 P1e 截图流程临时拍，但正式验收必须固定机位。
- 证据包按验收清单 §10 落 `reports/archive/hero-quality/`：正/侧/背三视图、越肩、背包侧面、鞋底接触、领口、LOD0/1/2、画质设置面板。
- 跑 `dotnet build`、`dotnet test`、headless P1A、`--p22-stride`、`--p22-perf`、`--ui-panels-shot`、`--p1e-shot`，全部留日志。
- 性能采样预热 60 帧，Low/Medium/High 交替至少两轮，避免单次漂移。
- 更新 README 当前阶段、`ARCHITECTURE.md` §7、AUD-255～260 / AUD-541、任务书 P3 状态。

### HQ-12 付费闸门（只有这一种情况才花积分）

- 触发条件：HQ-03 + HQ-04 完成后，1 米近景仍不达标（五官糊、皮肤塑料、颈缝明显、眨眼/下颌不可用）。
- 方案 A：只对头部做 Tripo 重贴图，**60 积分**；产物必须走 UV/贴图迁移，不能直接转 GLB。
- 方案 B：Tripo H3.1 只生成头部，**200 积分**；合并进现有 67 骨，不买全身绑骨、不买动作。
- 开跑前必须打开用量页核对余额/到期日；失败不退。任何情况下不升级为全身重生成。

## 5. 执行顺序

1. **Phase 0**：HQ-01 事实锁定。先确认贴图尺寸、UV 对齐、眼球权重，再动 Blender。
2. **Phase 1（可并行）**：HQ-02 身体 PBR、HQ-03 头部 PBR、HQ-07 动作、HQ-10 画质设置。
3. **Phase 2**：HQ-04 面部、HQ-05 头发、HQ-06 背包/鞋/领口。
4. **Phase 3**：HQ-08 LOD、HQ-09 运行时接入。
5. **Phase 4**：HQ-11 证据与回归；HQ-12 只在闸门触发且用户批准后执行。

## 6. 预算

| 项 | 积分 |
|---|---|
| HQ-01～HQ-11 | **0** |
| HQ-12 头部重贴图 | 60（可选） |
| HQ-12 头部模型 | 200（可选） |
| 全身重生成 | 不做 |
| 动作生成 | 不做 |
| 全身重贴图 | 不做 |

## 7. 风险与回退

| 风险 | 处理 |
|---|---|
| `.fbm` normal/roughness 与 v4 UV 不对齐 | 以高模重烘为准；`.fbm` 只作参考；先做棋盘格验证 |
| 头部 normal 烘出接缝 | 加 cage、margin ≥8 px、分 UV 岛检查；颈缝用贴图过渡 |
| 眼睑拓扑闭不上 | 补上下眼睑片；不硬做全脸绑定 |
| 发片 alpha 排序/闪烁 | alpha scissor，不用透明排序；发片不投影 |
| 背包覆盖件穿模 | 5 姿态检查（idle/walk/run/crouch/sit）；肩带权重单独调 |
| 4K 显存超预算 | 先压 VRAM 压缩；仍超则降 2K；不做 8K 运行期 |
| 画质设置改动引发 P1A 回归 | 先加纯逻辑测试，再改 UI；默认 Medium，不强制 |
| 自动降档与玩家选择冲突 | AutoTuner 只提示不写 `Current`；保留 `--print-fps` 诊断 |
| 动作重定向破坏姿态 clip | 只出新文件，不覆盖 v4；姿态 clip 原样拷贝 |

## 8. 交付物

- 资产：`assets/art/models/avatar/ai_hero_v4_hq.glb`、`ai_hero_v4_hq_lod1.glb`、`ai_hero_v4_hq_lod2.glb`
- 贴图：`assets/art/models/avatar/hero_v4_hq/` 下 body/head/hair/accessory 贴图与 `.import`
- Blender 源：`art/src/hero/hero_v4_hq.blend`
- 代码：`src/PlayerAvatar.cs`、`src/UI/SettingsPanel.cs`、`src/Core/SaveSettingsRules.cs`、`src/UI/UiSettings.cs`、`src/World/VisualQualityAutoTuner.cs`、`src/World/VisualQualitySettings.cs`、`src/P1aSelfTest.cs`、新增 `src/Player/FaceController.cs`、`src/HeroQualityShot.cs`
- 报告：`reports/archive/hero-quality/` 下资产审计、对比图、步态日志、性能日志、P1A 日志
- 文档：README 当前阶段、`ARCHITECTURE.md` §7、AUD-255～260 / AUD-541 口径、任务书 P3 状态

## 9. 一句话交接

**先做 HQ-01 事实锁定和 HQ-02/03 的 PBR 接回；不要先开 Cowork。** 身体和头部的原始 PBR 素材已经在仓库里，最大的一块质量提升是零积分的。
