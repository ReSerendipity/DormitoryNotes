# P9 视觉升级提案（渲染管线 + 程序化材质，对标 Saltline-plus）

> ⚠️ **历史提案（仅存档）**：其中 P9-A~E 的渲染管线/材质/环境实现记录仍可考据；但文中「不做写实 AAA、不做照片级材质」等美术风格判断已被 2027-01-01 用户画风指令取代——游戏画风以启动画面/启动动画为准（[docs/art-style.md](../../../docs/art-style.md)，电影感写实 3D 校园）；画风升级不得违反性能/门禁硬约束。

> 日期：2026-11-18
> 性质：**已拍板（2026-11-18）**——P9-A/B/C/D 全部立项，P9-E 与 A 并行；
> 拍板结果见 §0.0。落地仍按「一批一收口」纪律执行。
> 背景：用户 Play 反馈「画面很简陋」；参考样本 `ReSerendipity/Saltline-plus` 已在本次分析中
> clone（HEAD `e918711`，本地路径不入库）。
> 结论：差距不在「有没有 Blender」，而在**天空 / 色调 / 阴影 / 材质 / 后期 / 构图**六层。
> 本提案不引新资产、不改玩法数值，按 A→B→C→D 四批推进；A 批按「只增不改」设计，
> 现有 P1a 色彩/雾断言可保持绿。

> **编号说明**：`P8-1~P8-7` 已被 2026-11-17「批 3 剧情内容量产」占用，本提案顺延为 **P9**，
> 避免与既有拍板项冲突。P9 只覆盖视觉/渲染，不覆盖剧情与玩法。

---

## 0. 结论速览

### 0.0 拍板记录（2026-11-18）

| 项 | 拍板结果 |
|---|---|
| P9-1 P9-A 立项 | **批准** |
| P9-2 风格方向 | **A+B 混合**（清晨冷蓝 + 黄昏暖橙） |
| P9-3 高度雾/体积雾 | **允许高度雾；体积雾仅高档可选** |
| P9-4 P9-B 材质批 + AUD-551/552 重定 | **立项并授权** |
| P9-5 P9-C 几何细节规模 | **立项，设上限** |
| P9-6 P9-D HUD/UI 范围 | **立项** |
| P9-7 默认画质 | **默认高档**（实测不达标时自动降中档并记录） |
| P9-8 开局 05:30 | **不改**，只把 05:30 做对 |
| P9-9 P9-E 可选资产 | **与 A 并行**（原建议暂缓，用户改为并行） |
| P9-10 判据迁移性重定 | **授权（销账制）** |

> 与提案原建议的差异：P9-7 由「默认中档」改为「默认高档」；P9-9 由「暂缓」改为
> 「与 A 并行」。其余按建议通过。

### 0.0.1 落地进度（2026-11-18）

| 批次 | 状态 | 收口 |
|---|---|---|
| P9-A1/A2/A3 天空/tonemap/阴影/SSAO/雾/画质/固定机位 | 完成 | [首收口](p9-a1a2-closeout-2026-11-18.md) |
| P9-B1 外墙/路面天气化 | 完成 | [B1](p9-b1-materials-closeout-2026-11-18.md) |
| P9-C1 开窗 47 樘 | 完成 | [C1](p9-c1-facade-windows-closeout-2026-11-18.md) |
| P9-C2 校园树 10 棵 | 完成 | [C2](p9-c2-campus-trees-closeout-2026-11-18.md) |
| P9-C3 空调/消防栓/长椅 | 完成 | [C3](p9-c3-facade-equipment-closeout-2026-11-18.md) |
| P9-D1 HUD 主题/准星 | 完成 | [D1](p9-d1-hud-theme-closeout-2026-11-18.md) |
| P9-D2 窗口面板圆角化 | 完成 | [D2](p9-d2-window-panels-closeout-2026-11-18.md) |
| P9-D3 字号/高对比/动效 | 完成 | [D3](p9-d3-accessibility-closeout-2026-11-18.md) |
| P9-B2 草地/主路世界空间 shader | 完成 | [B2](p9-b2-ground-road-closeout-2026-11-19.md) |
| P9-B3 金属磨损 + 路面标线 | 完成 | [B3](p9-b3-metal-road-markings-closeout-2026-11-19.md) |
| P9-E Quaternius CC0 自然资产 7 实例 | 完成 | [E](p9-e-cc0-nature-closeout-2026-11-19.md) |
| P9-E2 树皮法线/Pine/碎石/花草/草丛 | 完成 | [E2](p9-e-addon-closeout-2026-11-19.md) |
| P9-PERF 高档 ≥45 fps（SSIL 关 + FSR1 0.9） | 完成 | [性能批](p9-perf-high45-closeout-2026-11-19.md) |

> 执行口径说明：P9-B2 按「草地/主路世界空间 shader」落地；原提案 7.2 的窗玻璃与
> 墙面污渍已分别由 C1 / B1 覆盖，7.3 的金属/灯具/贴花由 B3 覆盖
> （路灯/长椅金属 + 斑马线/停止线；路牌/横幅留后续）。P9-E/E2 只从自家 Unity 源仓
> 复制 CC0 树木/灌木/Pine/贴图，D16 六项核对见 [docs/cc0-nature.md](../../../docs/cc0-nature.md)；
> 岩石/花草/草丛在源包无网格，用同一批 CC0 贴图驱动程序化低模/卡片。
> P9-PERF 保留体积雾/阴影/MSAA，只关 SSIL 并加 FSR1 0.9；AUD-704 显式销账，
> AUD-720 钉住渲染缩放。P9-E2 复核了 0.95 / TAA / FSR2，均未能在保住
> 45 fps 余量的同时带来决定性观感提升，故 FSR1 0.9 与 AUD-720 不动。

当前基线：`SPIKE_PASS built=1864`、`P1A_PASS checks=1073`（磁盘有自动档分支）、
`SCENE_AUDIT_PASS checks=208 na=1 failures=0 groups=48/48`、xUnit 574/574
（含并行对话桥测试；P9 批本身不加 xUnit）。
P9-E2 后高档 probe 49.4–55.0 fps、正常启动 auto 48.4–51.3（3/3 保持高档）；
中/低档 120 fps（vsync 上限）。47.2/39.3/40.2 均为性能批前旧读数。

### 0.1 三个根因

1. **渲染管线只用了 Godot 能力的一小部分**
   - 天空：`BGMode.Color` 平涂色，没有 `Sky`、没有云、没有太阳盘/星空；
   - 色调：未显式设置 tonemap，走默认线性映射；只有基础 `Glow`；
   - 阴影：只有太阳一盏方向光投影，默认 PCF；路灯/走廊灯全部 `ShadowEnabled=false`；
   - 环境：指数雾 + 环境光，无 SSAO、无 SSIL、无高度雾、无体积雾、无反射；
   - 后期：没有 bloom 调校、没有调色、没有暗角、没有曝光控制。
2. **材质是「纯色 + 一张 diffuse」**
   - `GeometryKit` 只建 `StandardMaterial3D` 的 `AlbedoColor` / `AlbedoTexture` / `Uv1Scale`；
   - 全项目没有任何 `NormalTexture` / `OrmTexture`（`SceneWiringAudit` 甚至在 AUD-552 里
     禁止把颜色图挂进 normal/ORM 槽）；
   - 地面、墙面、金属、玻璃共用同一套平铺逻辑，没有世界空间细节、没有粗糙度变化、没有水洼。
3. **首屏构图与时段吃亏**
   - 开局 05:30，天未亮；现有截图 05:40/06:02 是「黑天 + 浓雾 + 巨大门框」；
   - 参考样本的截图是黄昏逆光 + 雨雾 + 前景遮挡，同样的几何也会显得高级得多。

### 0.2 推荐顺序与估时

| 批次 | 内容 | 新增资产 | 估时（agent 派单口径） | 观感收益 | 风险 |
|---|---|---|---|---|---|
| **P9-A** | 天空 / tonemap / 阴影 / SSAO / 高度雾 / 质量档 | 0 | 3–5 天 | ★★★★★ | 中 |
| **P9-B** | 程序化地面/墙面/金属/玻璃材质 | 0（运行时生成） | 4–6 天 | ★★★★☆ | 中 |
| **P9-C** | 窗框/门框/路缘/植被/街道家具等几何细节 | 0 | 5–8 天 | ★★★☆☆ | 高（件数） |
| **P9-D** | HUD/UI 主题、字体层级、镜头与可访问性 | 0 | 3–4 天 | ★★★☆☆ | 低 |
| **P9-E** | 可选 CC0 资产批 | 有 | 与 A 并行 | ★★☆☆☆ | 合规 |

- **总计约 15–23 天**，不含 P9-E；按 P9-A 实测速率重估后续批次。
- **P9-A/B/C/D 已全部立项**；默认高档（P9-7），P9-E 与 A 并行（P9-9）。
- 若只能做一件事：**先做 P9-A**。它不改一件几何、不引一张图，观感提升最大。
- 若只能做半天：**先做 A1 天空 + A2 tonemap + 保留现有数值写回**，首屏立刻不再是纯黑平涂。

### 0.3 判据影响一句话

- **P9-A 可做到「只增不改」**：保留 `DayNightLighting` 对 `BackgroundColor` / 雾 / 太阳 / 环境光的
  现有写回值，新增 `Sky`、tonemap、SSAO、阴影与高度雾层；P1a 现有 8 条颜色/雾断言可继续绿。
- P9-B/C/D 会触碰 AUD-401/402/541/551/552 与 UI 布局组；P9-10 已授权「迁移性重定 +
  销账」，逐条留痕、不静默放宽。

---

## 1. 背景与问题定义

### 1.1 用户反馈与截图证据

现有出货截图（`builds/windows/`，不入库）：

| 截图 | 时刻 | 观感问题 |
|---|---|---|
| `shot-p7b-01-campus.png` | 05:40 | 天空纯黑、雾带明显、门框占满画面、地面无细节 |
| `shot-p7b-02-library.png` | 06:02 | 仍偏黑，建筑立面平、窗洞平、路灯只是一团光 |
| `shot-p7-02-npc-models-day.png` | 06:53 | 平涂蓝天、平涂草地、白墙无污渍、无接触阴影 |
| `shot-final-02-ingame-hud.png` | 05:38 | HUD 纯文本 + 黑底 + 蓝条；信息层级弱 |

共同点：**几何并不缺，缺的是光、色、材质与构图**。同一批盒子，换一套渲染管线就会完全不同。

### 1.2 参考样本说明

`Saltline-plus` 是 HTML/Three.js 单文件游戏，画面**没有任何外部图片/模型/音频**，
所有天空、材质、贴花、雨、枪械、集装箱、龙门吊都由代码在浏览器里实时生成。
它证明的不是「代码比 Blender 强」，而是：

> 当渲染管线（sky / PBR 注入 / 软阴影 / 后期 / 调色）做到位时，程序化几何也可以很精致。

它的代价是：`game.js` 约 997 KB + `three.min.js` 约 706 KB，大量手写 GLSL 与逐材质调参。
这不是「省掉建模」，而是把成本转移到了**技术美术**。

### 1.3 本项目约束

- **只搬语义不改设计**：视觉升级可以新增表现层，但不能改玩法、数值、时间表、事件触发。
- **零资产优先**：P9-A/B/C/D 不下载、不引入任何非 CC0 资产；运行时生成纹理不落盘。
- **判据只增不减**：需要改旧判据时走「迁移性重定 + 销账制」，逐条留痕，不静默放宽。
- **性能可回退**：所有高成本效果必须有质量档与开关，默认档不能低于当前帧率。
- **许可**：Saltline-plus 为 **No license**，不能复制其代码/着色器；只能学习思路并用
  Godot shading language / C# 重写。

---

## 2. 参考样本实锚（Saltline-plus）

### 2.1 仓库事实

| 项 | 值 |
|---|---|
| 仓库 | `ReSerendipity/Saltline-plus`（原作为 Claude Artifact 上的 Saltline，非官方改版） |
| 本地路径 | `C:\Users\<user>\repo\Saltline-plus` |
| HEAD | `e918711` |
| 主逻辑 | `src/game.js`（997,351 B） |
| 渲染库 | `src/vendor/three.min.js`（705,651 B） |
| 构建产物 | `dist/Saltline.html`（1,792,508 B，单文件） |
| 外部美术资产 | **0**（仓库内无 png/jpg/glb/fbx/音频；`docs/screenshots/` 仅 3 张宣传截图） |
| 许可 | No license（README 第 11、174–176 行），不授予复制/再分发 |

### 2.2 技术拆解

| 层 | Saltline 做法 | 代码证据（`src/game.js`） | Godot 对应 |
|---|---|---|---|
| 天空 | 手写 sky shader：天顶/地平线渐变、太阳盘、mie 光晕、fbm 云层、云缝、闪电 | 546–562（噪声/颜色 helper）、572–660（sky shader） | `Sky` + `ShaderMaterial`（`shader_type sky;`） |
| 色调 | AgX + ACES 混合、split-tone、S 曲线、暗部抬升、饱和度 | 1120–1145（AgX/ACES/toSRGB）、1195–1217（grade） | `Environment.TonemapMode` + `Adjustment`；复杂调色用 `CompositorEffect` |
| 后期 | bloom、镜头脏污、anamorphic streak、太阳 flare、色差、暗角、受伤红边 | 1112–1218（post shader） | `Environment.Glow` + `CompositorEffect` |
| 阴影 | 注入 Three.js shadow chunk，Vogel 采样 + blocker search 的 PCSS 软阴影 | 764–828 | `DirectionalLight3D` 的 `LightAngularDistance` / `ShadowBlur`；PCSS 需自定义 shader |
| 地面 | 世界坐标程序化：6 m 伸缩缝、裂缝、油污、标线磨损、水洼、雨滴涟漪、roughness/normal | 14777–14889 | `ShaderMaterial`（spatial）+ 运行时 mask/normal 纹理 |
| 集装箱 | 实际几何（门/锁杆）+ `surf` shader 的波纹 bump、锈迹、铭牌 | 2797–2805、4957–4959、5429–5445 | 几何 + 程序化材质/贴花 |
| 材质注入 | `onBeforeCompile` 改写 PBR 材质 | 12818、14313、14976、15212、23137 | `ShaderMaterial` / `next_pass` / 自定义 shader |
| 贴花/文字 | canvas 生成铭牌、标线、污渍 mask | 106、3059、10900、14634、15807、22824 | 运行时 `ImageTexture`、`Label3D`、`Decal` |
| 雨/粒子 | 屏幕空间雨丝、地面涟漪、火花、烟 | 14760–14775 等 | `GPUParticles3D` / 自定义 shader |

### 2.3 成本真相

- Saltline 的「全代码」不是「随便摆几个盒子」，而是**一个为单关卡手写的渲染管线**：
  自定义天空、PCSS、PBR 注入、后期栈、程序化地面、程序化集装箱、雨/水洼/标牌。
- 它的关卡尺度约 80×60 m，英雄物件（枪、炮塔、集装箱）占比极高；DormitoryNotes 是整座校园
  1,864 件物件。**同样的技术密度，全场景铺开的成本高一个数量级**。
- 因此本提案不追求 1:1 复刻 Saltline，而是提取**高性价比的六层**：
  天空、tonemap、SSAO/软阴影、地面材质、几何细节、HUD。

### 2.4 许可边界

- **禁止**复制 `game.js` / shader 代码 / 贴图生成函数到本仓。
- **允许**学习其分层思路、参数取向、构图与调色，用 Godot 原生能力重写。
- 本仓仍执行 D16 资产口径：只从自家 Unity 仓只读复制 CC0 资产；不下载、不引非 CC0。

---

## 3. 现状盘点（DormitoryNotes 渲染基线）

### 3.1 渲染配置

`project.godot` 的 `[rendering]` 只有一行：

```ini
[rendering]
anti_aliasing/quality/msaa_3d=1
```

即：仅 2× MSAA；未显式声明 renderer（桌面默认 Forward+）；未设置 tonemap、sky、SSAO、
SSIL、volumetric fog、shadow quality、texture filtering。

### 3.2 环境与昼夜

`src/CampusSpike.cs` `BuildEnvironment()`（277–319）：

- 1 盏 `DirectionalLight3D`：`RotationDegrees=(-50,-30,0)`、`LightEnergy=1.2`、`ShadowEnabled=true`；
- 1 个 `WorldEnvironment`：
  - `BackgroundMode=Color`，`BackgroundColor=#87a5c4`；
  - `AmbientLightSource=Color`，`AmbientLightColor=#b8c4d4`，`AmbientLightEnergy=1.0`；
  - `GlowEnabled=true`，阈值 1.2，强度 0.5，bloom 0.03，2–5 层 mip。

`src/World/DayNightLighting.cs`（36–80）：

| 参数 | 值 |
|---|---|
| 破晓 / 晨雾散尽 | 05:00 / 07:00 |
| 正午 / 黄昏 / 夜幕 | 12:00 / 18:00 / 21:00 |
| 最大太阳强度 | 0.8 |
| 白昼 / 夜间雾密度 | 0.005 / 0.013 |
| 白昼 / 黄昏 / 夜间天空色 | (0.55,0.66,0.80) / (0.80,0.50,0.32) / (0.12,0.16,0.30) |
| 白昼 / 夜间天空曝光 | 1.15 / 0.18 |
| 太阳仰角 | 08°–48°（正弦） |
| 路灯 | 1.2 强度、范围 9、暖色、无阴影 |
| 走廊灯 | 0.85 强度、范围 7、常亮/分档 |

`src/World/EnvironmentManager.cs`（135–173）：

- `FogEnabled=true`，`FogMode=Exponential`；
- `FogSkyAffect=0`（天空不受雾影响）；
- `FogHeight/FogHeightDensity` 保持默认 0；
- `VolumetricFogEnabled=false`；
- 雾色/环境光按压抑值向深渊色插值；
- 水面只做 UV 滚动。

### 3.3 材质与贴图

- `src/GeometryKit.cs`：
  - `Solid(name,color)`、`Textured(name,def,uvScale)`、`TexturedAsset(...)`、`Glow(...)`、
    `GlowWithBase(...)`、`TexturedGlow(...)`；
  - 全部产出 `StandardMaterial3D`，只有 `AlbedoColor` / `AlbedoTexture` / `Uv1Scale` /
    `Emission`；
  - 无 `NormalTexture` / `OrmTexture` / `RoughnessTexture` / `MetallicTexture`。
- `src/SurfaceTextures.cs`：11 张 512×512 程序化贴图，固定种子，运行时 `ImageTexture`，不落盘。
- `src/Cc0SurfaceTextures.cs`：6 张 CC0 JPG（沥青/树皮/泥/混凝土/漆金属/瓷砖），最大导入 2048。
- `SceneWiringAudit.AUD-552` 现行口径：共享材质必须指向导入资源、wrap=Repeat，
  且 **normal/ORM 槽不得挂颜色贴图**。

### 3.4 场景规模

- `built=1864` 件（README 2026-11-18 读数）；
- 审计 `checks=186`、`groups=48/48`、`na=1`（仅 AUD-582 永久 NA）；
- P1a `checks=1065`；xUnit `538/538`；
- 场景主要是 `BoxMesh` / `CylinderMesh` / `SphereMesh`，1 个场景文件 `src/Main.tscn`
  只有 6 行（一个 `Node3D` + `CampusSpike.cs`）。

### 3.5 UI/HUD

- 代码创建 Control；`UI.HudTheme.CreateUiFont()` 用 `SystemFont` 引系统黑体，零字体资源；
- 主菜单五項、任务面板、设置、对话、道具图标（`ItemIconFactory` 64×64）；
- HUD 目前是纯文本 + 半透明黑底 + 蓝色进度条，层级与对比度都弱。

### 3.6 差距总表

| 维度 | Saltline-plus | DormitoryNotes 现状 | 差距性质 |
|---|---|---|---|
| 天空 | 渐变 + 云 + 太阳 + 闪电 | 平涂色，三档 | 管线缺失 |
| 色调 | AgX/ACES + 调色 | 默认 + 基础 Glow | 管线缺失 |
| 阴影 | PCSS 软阴影 | 太阳 PCF | 参数/技术 |
| 环境光遮蔽 | 有（PCSS + 材质阴影） | 无 SSAO/SSIL | 管线缺失 |
| 材质 | 程序化 PBR（roughness/normal/污渍/水洼） | 纯色 + diffuse | 管线缺失 |
| 几何细节 | 集装箱门/锁杆、桁架、枪械 | 盒/柱 | 内容量 |
| 后期 | bloom/flare/CA/暗角/调色 | 仅 glow | 管线缺失 |
| 构图 | 黄昏逆光 + 雨雾 + 前景 | 05:40 黑天 + 空旷门框 | 美术方向 |
| HUD | 罗盘/目标/弹药/道具 | 纯文本 + 蓝条 | 设计 |

---

## 4. 目标与非目标

### 4.1 目标（可验收）

| # | 目标 | 验收方式 |
|---|---|---|
| G1 | 首屏不再是「黑天 + 平涂」：05:30 有深蓝天光、星/月、暖灯池、层次雾 | 固定机位 before/after 截图 |
| G2 | 白昼 / 黄昏 / 夜间三档无过曝、无死黑，建筑有体积感 | 四时段截图 + 直方图目检 |
| G3 | 1080p 默认高档 ≥45 fps（实测约 51）；中档 ≥60；低档 ≥45 | GUI Play 帧时间记录 |
| G4 | A/B/C/D 零新增外部资产；运行时贴图不落盘 | 仓库资产清单 + 审计 |
| G5 | 现有判据 0 failures；改动的判据逐条销账 | headless + `--audit` |
| G6 | 所有效果可回退：质量档 / 开关 / 保留 `BGMode.Color` 回退路径 | 设置项 + 代码开关 |

### 4.2 非目标

- 不做写实 AAA、不做照片级材质、不做角色骨骼动画；
- 不重做全场景高模、不为每栋楼做室内精装；
- 不复制 Saltline 代码/着色器；不引入 Three.js；
- 不改玩法数值、时间表、事件触发、NPC 行为；
- 不改变开局 05:30（早操/早自习/门禁等排期依赖它）；
- 不重开 AUD-582（Unity 三档 PostFx Profile 的移植），本提案的后期是**新的连续视觉层**，
  不是源仓 Volume/Profile 语义。

---

## 5. 总体方案

```text
P9-A 环境与后期（先做，零资产）
  ├─ A1 天空 shader + tonemap + 曝光
  ├─ A2 SSAO/SSIL + 阴影 + 高度雾
  └─ A3 质量档 + 固定机位截图 + 判据
P9-B 程序化材质（零资产）
  ├─ B1 地面/道路：水洼、裂缝、标线、路缘
  ├─ B2 建筑：窗玻璃、污渍、勒脚、雨痕
  └─ B3 金属/灯具/贴花
P9-C 几何细节（零资产）
  ├─ C1 建筑：窗框/门框/压顶/雨水管/空调
  ├─ C2 道路：路缘/井盖/斑马线/减速带
  └─ C3 植被/街道家具
P9-D HUD/UI 与镜头（零资产）
P9-E 可选资产批（另拍板，默认不做）
```

依赖关系：A 独立；B 依赖 A 的 tonemap/曝光（否则材质调了也会被线性映射压平）；
C 依赖 B 的材质命名与共享规范；D 可与 B/C 并行；E 最后。

---

## 6. P9-A：环境与后期（最高性价比）

### 6.1 A1 天空

**现状**：`Environment.BackgroundMode=Color`，`DayNightLighting.ApplySkybox` 只写
`BackgroundColor` 和 `BackgroundEnergyMultiplier`（386–394）。

**目标**：

- 05:00–07:00：深蓝天顶 → 青灰地平线，星点渐隐，月亮低垂，太阳将出未出；
- 07:00–17:00：淡蓝天顶 → 暖白地平线，少量薄云；
- 17:00–19:00：暖橙地平线 → 紫灰天顶，长影；
- 21:00–05:00：深蓝黑天顶，星/月，地平线保留一点城市/校园暖光。

**实现**：

1. 新建 `Sky` 资源 + `ShaderMaterial`（`shader_type sky;`），挂到
   `Environment.Sky`，`BackgroundMode = Sky`。
2. 保留 `DayNightLighting` 对 `BackgroundColor` 的写回（作为 fallback 与 P1a 兼容值），
   新增 sky uniform 写回：
   - `zenith_color`、`horizon_color`、`horizon_away_color`；
   - `sun_direction`、`sun_color`、`sun_energy`；
   - `moon_direction`、`moon_energy`；
   - `cloud_cover`、`cloud_sharpness`、`time`；
   - `night_factor`、`star_intensity`。
3. 天空 shader 只做「渐变 + 太阳/月亮 + 星 + 2–4 octave 云」；不做 Saltline 级别的
   云缝/闪电/6 octave fbm（性能与维护成本不值）。
4. 天空辐照度更新：`Sky.ProcessMode` 默认用 `Incremental`（uniform 每分钟更新，radiance
   分帧烘焙）；只有云层需要连续流动时才用 `Realtime`。`RadianceSize` 用
   `Sky.RadianceSizeEnum.Size256`（512 以上对部分硬件不友好）。
5. 环境光：保持 `AmbientLightSource=Color` 与现有 `AmbientLightColor` 写回，避免
   与 P1a 的环境光断言冲突；后续可在 B 批评估 `AmbientLightSource=Sky`。

**实现示意（C#）**：

```csharp
var skyMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Shaders/Sky.gdshader") };
var sky = new Sky
{
    SkyMaterial = skyMat,
    ProcessMode = Sky.ProcessModeEnum.Incremental,
    RadianceSize = Sky.RadianceSizeEnum.Size256,
};
worldEnv.Environment.Sky = sky;
worldEnv.Environment.BackgroundMode = Godot.Environment.BGMode.Sky;
// tonemap：Environment.ToneMapper.Agx（C# 枚举名以 4.7 为准）
```

**天空 shader 骨架**：

```glsl
shader_type sky;

uniform vec3 zenith_color;
uniform vec3 horizon_color;
uniform vec3 sun_direction;
uniform vec3 sun_color;
uniform float sun_energy;
uniform float night_factor;
uniform float cloud_cover;

void sky() {
    vec3 d = normalize(EYEDIR);
    float h = max(d.y, 0.0);
    vec3 col = mix(horizon_color, zenith_color, pow(h, 0.55));
    float mu = max(dot(d, normalize(sun_direction)), 0.0);
    col += sun_color * sun_energy * (pow(mu, 8.0) * 0.12 + pow(mu, 64.0) * 0.45);
    // 星：hash(EYEDIR) 稀疏点，乘 night_factor
    // 云：value noise fbm 2–4 octave，按 cloud_cover 混合
    COLOR = col;
}
```

**风险**：

- `BackgroundColor` 在 Sky 模式下不再可见，但保留写回不会报错；P1a 的 8 条颜色断言仍读属性值，
  不会失败。
- 天空 shader 的 banding：在 shader 里加一点 dither，或让 tonemap 的 AgX 处理。
- 云动画每帧更新 uniform 成本低；真正贵的是 radiance 重算，限制到每分钟。

**新增判据**：`AUD-701` 天空资源存在、`SkyMaterial` 非空、`BackgroundMode=Sky`、
`zenith/horizon` uniform 随时间变化且非纯色。

### 6.2 A1 色调映射与曝光

**现状**：未显式设置 tonemap；`Glow` 参数固定。

**建议**：

- `TonemapMode = AgX`（高光滚降柔和，适合 05:30 的暖灯 + 冷天光）；
  若觉得画面偏灰，可切 `ACES` 做 A/B 对比，二选一后写死。
- `TonemapExposure = 1.0` 起步；按四时段截图微调 0.9–1.15。
- `AdjustmentEnabled = true`：
  - `AdjustmentBrightness = 1.0`；
  - `AdjustmentContrast = 1.05–1.10`；
  - `AdjustmentSaturation = 1.05–1.12`。
- `Glow` 重调：
  - `GlowHdrThreshold = 0.9–1.1`（让灯头/窗光进入，不让白墙进入）；
  - `GlowIntensity = 0.5–0.7`；
  - `GlowBloom = 0.03–0.06`；
  - 保留 2–5 层 mip。

**注意**：D6/D12 曾拍板「只补 Bloom，雾/灯位不动」。本批不动物理灯位与雾密度，
只调 tonemap/曝光/glow 阈值；属于 D6 的视觉调校延伸，需在拍板项 P9-1 中明确授权。

**新增判据**：`AUD-702` tonemap 非默认、曝光在合理区间、glow 阈值/强度在范围内。

### 6.3 A2 阴影

**现状**：太阳 `ShadowEnabled=true`，默认 PCF；路灯/走廊灯全部无阴影；无 `LightAngularDistance`。

**建议**：

- `DirectionalLight3D`：
  - `DirectionalShadowMode = Parallel4Splits`（中/高档）；
  - `DirectionalShadowBlendSplits = true`；
  - `LightAngularDistance = 1.0–2.0°`（软阴影半影）；
  - `ShadowBias = 0.03–0.08`；`ShadowNormalBias = 1.0–2.0`；
  - `ShadowBlur = 1.0–1.5`。
- 路灯：
  - A2 先只给 **2 盏主路近灯** 开 `ShadowEnabled`（玩家常经过的灯），测帧时间；
  - 不全开 21 盏；如性能允许，B/C 批再扩到 4 盏。
- 走廊灯：保持无阴影（室内小范围，收益低）。

**为什么重要**：现在建筑与地面之间没有接触阴影，盒子像「贴纸」；方向光软阴影 + SSAO
是让盒子「落地」的最便宜手段。

**新增判据**：`AUD-703` 阴影模式/角度/偏置在档位范围内；路灯阴影数量不超过档位上限。

### 6.4 A2 SSAO / SSIL

**现状**：无。

**建议**：

- SSAO（中档起）：
  - `SsaoEnabled = true`；
  - `SsaoRadius = 0.8–1.5`；
  - `SsaoIntensity = 1.5–2.5`；
  - `SsaoPower = 1.5`；
  - `SsaoDetail = 0.5`；
  - `SsaoHorizon = 0.06`；
  - `SsaoSharpness = 0.98`；
  - `SsaoLightAffect = 0.2`。
- SSIL（仅高档）：
  - `SsilEnabled = true`；
  - `SsilRadius = 2.0`；
  - `SsilIntensity = 1.0–1.5`；
  - `SsilSharpness = 0.98`；
  - `SsilNormalRejection = 0.95`。

**预期**：墙角、窗洞、门洞、屋檐、桌腿、树根出现接触阴影；画面的「塑料感」显著下降。

**风险**：SSAO 在低端 GPU 上掉帧；必须跟质量档绑定；SSIL 默认关闭。

**新增判据**：`AUD-704` 质量档与 SSAO/SSIL 开关一致；低档必须关闭。

### 6.5 A2 高度雾 / 体积雾

**现状**：指数雾，`FogSkyAffect=0`，`FogHeight=0`，`VolumetricFogEnabled=false`；
注释明确「源仓无高度雾/体积雾」。

**建议分两级**：

1. **高度雾（推荐，中/高档；默认高档也开）**：
   - 保留现有 `FogDensity` 基线 0.005/0.013（P1a 值不动）；
   - 新增 `FogHeight = 1.5–3.0`，`FogHeightDensity = 0.01–0.03`；
   - `FogSkyAffect = 0.2–0.4`，让地平线与天空过渡；
   - `FogAerialPerspective = 0.2–0.4`。
   - 效果：贴地雾在操场/湖面/主干道上形成层次，远处建筑淡出，而不是整屏均匀灰。
2. **体积雾（仅高档，可选）**：
   - `VolumetricFogEnabled = true`；
   - `VolumetricFogDensity = 0.01–0.02`；
   - `VolumetricFogAnisotropy = 0.5–0.7`；
   - `VolumetricFogLength = 64`；
   - `VolumetricFogSkyAffect = 0.1–0.2`；
   - 只在 05:00–07:00 与 17:00–19:00 提高密度，形成灯柱光轴/晨光。
   - 风险：半透明重叠、性能、与现有贴地雾粒子重复；默认关闭。

**拍板点**：这是对「源仓无高度雾」语义的偏离。建议 P9-3 允许**高度雾**，体积雾仅作为
高档可选。若不允许，A 批仍可只做天空/tonemap/SSAO/阴影。

**新增判据**：`AUD-705` 高度雾参数与档位一致；低档 `FogHeightDensity=0`；
体积雾仅在允许档位开启。

### 6.6 A3 构图与首屏

**不改开局 05:30**。05:30 是早操/早自习/门禁排期的锚点，改它会连带任务、事件、测试。
改为「把 05:30 做对」：

- 05:30 的天空是**深蓝**，不是纯黑；有星、有月亮、地平线有一线暖色；
- 路灯与窗光形成暖色光池，地面有湿润反光（B 批）；
- 贴地雾分层，而不是一条均匀灰带；
- 南门内视线里增加近景层次（C 批：门卫室、宣传栏、树、路缘），避免「巨大门框 + 空路」。

**主菜单**：可选把主菜单背景切到 17:30 的黄昏机位（只影响菜单，不改游戏内时间）；
这需要主菜单相机/场景状态与 `GameManager` 解耦，属 D 批可选项。

**验收截图位**（固定机位、固定时间、固定天气）：

| 编号 | 时间 | 机位 | 目的 |
|---|---|---|---|
| V1 | 05:40 | 南门内主干道 | 首屏观感 |
| V2 | 07:10 | 主干道中段 | 晨光/雾散 |
| V3 | 12:00 | 教学楼前 | 白昼/阴影/材质 |
| V4 | 17:40 | 操场/湖面 | 黄昏/长影 |
| V5 | 23:00 | 宿舍楼前 | 夜景/灯池/窗光 |

### 6.7 A3 质量档

| 档位 | MSAA | SSAO | SSIL | 阴影 | 高度雾 | 体积雾 | 天空云 octave | 目标 |
|---|---|---|---|---|---|---|---|---|
| 低 | 2× | 关 | 关 | 2 splits / 2048 | 关 | 关 | 3 | ≥45 fps |
| 中 | 2× | 开 | 关 | 4 splits / 2048 | 开 | 关 | 4 | ≥60 fps |
| 高（默认） | 2× | 开 | 关（PERF） | 4 splits / 70m | 开 | 开（40m） | 5 | ≥45 fps（实测 probe 55.4 / auto 48.1–55.0） |

> P9-PERF（2026-11-19）：三档统一 **FSR1 0.9**（`rendering/scaling_3d`，AUD-720）；
> 高档关闭 SSIL（AUD-704 销账）、保留体积雾/4 splits/2× MSAA。中/低档实测
> 120 fps（vsync 上限）。

- 设置入口：主菜单「设置」新增「画质」三档；保存到设置持久化（具体字段与版本按
  `SaveSettingsRules` 现状定）。
- **默认高档（P9-7）**；若当前机器实测高档平均 <45 fps，则自动降中档并在设置页提示，
  同时把实测数据记入验收报告。
- 所有高档效果必须能在运行时切换，不需要重启。

### 6.8 A 批 DoD

1. `dotnet build -t:Rebuild` 0 警 0 错；
2. `dotnet test tests/DormitoryNotesGodot.Tests.csproj` 538/538；
3. headless `SPIKE_PASS` + `DORM2F_WALK` + `P1A_PASS` 全绿；
4. `--audit` 0 failures，新增 AUD-701~705 全绿；
5. V1–V5 截图 before/after 各一组；
6. 1080p 默认高档帧时间记录（平均/1% low）；
7. 无新增外部资产；无逐实例材质克隆；
8. 保留 `BGMode.Color` 回退开关（`VisualQuality=Off` 时回到当前表现）。

---

## 7. P9-B：程序化材质

### 7.1 B1 地面/道路

**目标**：把「一张沥青贴图平铺」升级为「世界空间程序化路面」。

**要素**：

- 6 m 伸缩缝 + 沥青灌缝；
- 裂缝、修补块、油污、轮胎印；
- 白色/黄色标线，边缘磨损、掉漆；
- 水洼：世界空间 mask 决定深度；水洼内 roughness≈0.05，干燥处 0.7–0.8；
- 湿滑带：水洼边缘的 damp→soaked 渐变；
- 雨滴涟漪：`TIME` 驱动的法线扰动（只在湿区）；
- 路缘石/排水沟（几何在 C 批，材质在 B 批）。

**实现路线（推荐）**：

- 用 `ShaderMaterial`（`shader_type spatial;`）替换 `MainRoad` / `ParkingPad` / 部分地面的
  `StandardMaterial3D`；在 fragment 里按世界坐标 `world_pos.xz` 采样/计算：
  - `ALBEDO`：基础沥青/混凝土 + 标线 + 污渍；
  - `ROUGHNESS`：干/湿/水洼三段；
  - `NORMAL_MAP`：细节法线 + 涟漪；
  - `SPECULAR`：水洼高光。
- 世界坐标：`varying vec3 world_pos;` 在 `vertex()` 里 `world_pos = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz;`
- mask 生成：运行时 `Image` 1024×1024：
  - R = 水洼高度；
  - G = 湿度；
  - B = 油污；
  - A = 磨损/裂缝；
  - 用 `FastNoiseLite` 或自定义 hash/fbm 生成，固定种子，缓存。
- 细节法线：512×512 运行时生成，或直接用 shader 噪声求导；前者更可控。
- 标线：优先做进 shader mask（避免 z-fighting 与额外 draw call）；若需要清晰文字/箭头，
  用 `Decal` 或薄片 mesh。

**材质示意**：

```glsl
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D mask_tex : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform sampler2D detail_normal : hint_normal, filter_linear_mipmap, repeat_enable;
uniform float wetness : hint_range(0.0, 1.0) = 0.6;
uniform float time_sec;

varying vec3 world_pos;

void vertex() { world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
    vec4 m = texture(mask_tex, world_pos.xz * 0.02);
    float puddle = smoothstep(0.55, 0.75, m.r) * wetness;
    // ALBEDO / ROUGHNESS / NORMAL_MAP ...
}
```

**风险**：

- `ShaderMaterial` 不是 `StandardMaterial3D`，会打破 AUD-552 的「共享 StandardMaterial3D」
  口径；需要把 AUD-552 改为「共享材质 + 正确的 albedo/normal/ORM 槽」。
- 透明/半透明与雾、SSAO 的排序问题；水洼建议不透明 + 高光，而不是真透明。
- 世界坐标 UV 在远处会闪烁；用 `fwidth`/mip 或距离淡出。

**新增判据**：`AUD-706` 地面材质为共享实例、mask 非纯色、湿区/干区 roughness 范围正确。

### 7.2 B2 建筑立面

- **窗玻璃**：`StandardMaterial3D`：
  - `Transparency=Alpha`（或 `Opaque` + 深色反光）；
  - `Roughness=0.05–0.15`，`Metallic=0.1–0.3`；
  - `AlbedoColor` 深蓝绿（白天反射天空），夜间由现有 `WGlow` 片提供暖光；
  - 不要新增 `WGlow` mesh（AUD-411 钉死 4 片）。
- **墙面污渍**：
  - 窗下垂直雨痕、墙根返潮、转角磨损；
  - 用 `Decal` 或 shader 三平面投影；不要给每面墙单独材质（AUD-541）。
- **勒脚/压顶/雨水管**：几何在 C 批，材质在 B 批统一。
- **室内**：走廊/门厅保持现有灯位；可加顶灯灯罩、门套、踢脚线（C 批）。

### 7.3 B3 金属/灯具/贴花

- 金属：`Metallic=0.6–0.9`，`Roughness=0.25–0.5`，边缘磨损用 shader/贴花；
- 灯头：现有 `GlowWithBase` 保留；夜间 emission 不过曝（配合 A 的 glow 阈值）；
- 贴花：
  - 楼名/门牌/教室号：`Label3D`（已有）或运行时 canvas 贴图；
  - 宣传栏、横幅、路牌、限速/禁停：薄片 mesh + 生成贴图；
  - 不要使用外部字体文件，沿用 `SystemFont`。

### 7.4 B 批纹理预算

| 项 | 尺寸 | 数量 | 说明 |
|---|---|---|---|
| 地面 mask | 1024² RGBA | 1 | 水洼/湿度/油污/磨损 |
| 地面 detail normal | 512² | 1 | 沥青颗粒 |
| 墙面污渍 mask | 1024² | 1 | 雨痕/返潮 |
| 金属磨损 | 512² | 1 | 可选 |
| 标线/贴花 | 1024² | 1–2 | 路牌/横幅 |

- 运行时未压缩 RGBA 1024² ≈ 4 MB/张；总计 < 30 MB。
- 固定种子，缓存，不落盘；审计按 `SurfaceTextures` 的 `IsGenerated/IsNonFlat` 模式扩展。
- 共享材质按名缓存，禁止逐实例 `Duplicate()`（AUD-541）。

### 7.5 B 批判据影响

- `AUD-401`（11 张程序化贴图）：保持；新增纹理用新 ID，不混入旧账。
- `AUD-402`（6 张 CC0）：保持；若为 CC0 材质新增 normal/ORM，必须是**独立生成图**，
  不能把颜色图塞进 normal 槽。
- `AUD-551/552`：需要重定「导入材质账」，允许独立的 normal/ORM 槽；
  新增检查：albedo 与 normal/ORM 不是同一张图。
- `AUD-541`：扩展到 `ShaderMaterial` 共享实例。

---

## 8. P9-C：几何细节

### 8.1 C1 建筑

| 件 | 估算数量 | 做法 | 是否碰撞 |
|---|---|---|---|
| 窗框（四边） | 3 栋 × 20 窗 × 4 = 240 | 细 Box，共享材质 | 否 |
| 窗台/窗楣 | 60 | 薄 Box | 否 |
| 门框/门套 | 10 | 细 Box | 否 |
| 屋顶压顶/女儿墙 | 8 | 长 Box | 否 |
| 雨水管/落水口 | 12 | Cylinder + 弯头 | 否 |
| 空调外机/表箱 | 20 | Box + 格栅 | 否 |
| 室外台阶/坡道 | 6 | Box | 是（保留现有） |

- 命名统一用 `Vis_` 前缀（如 `Vis_WinFrame_...`），**不要**用 `Lamp` / `WGlow` / `Track_`
  等既有审计前缀，避免污染计数。
- 窗框不必每窗四段独立节点：同尺寸的窗框可以合成一个 mesh，或用 `MultiMeshInstance3D`。
- 细节件不挂碰撞，避免走点/贴地断言变化。

### 8.2 C2 道路

| 件 | 估算 | 做法 |
|---|---|---|
| 路缘石 | 200 m | 长 Box / 分段 |
| 排水沟/雨水篦子 | 20 | Box + 细格栅 |
| 井盖 | 10 | Cylinder + 贴花 |
| 斑马线/导向箭头 | 20–30 | shader mask 或薄片 |
| 减速带 | 4 | 长 Box |
| 路桩/隔离墩 | 20 | Cylinder |

### 8.3 C3 植被与街道家具

| 件 | 估算 | 做法 |
|---|---|---|
| 行道树 | 20 | 树干 Cylinder + 3–4 层球/锥树冠；共享材质 |
| 灌木 | 40 | 2–3 个球/盒组合 |
| 草簇 | 2000 instances | `MultiMeshInstance3D`，无碰撞 |
| 路灯底座/灯臂 | 21 | 细 Box/Cylinder，不改灯位 |
| 垃圾桶/长椅/单车架/宣传栏 | 12/8/6/4 | Box/Cylinder 组合 |
| 旗帜/横幅 | 4 | 薄片 + 生成贴图 |

**件数预算**：+800–1,500 件，`built` 从 1,864 到约 2,700–3,400。
**性能**：draw call 是主要风险；重复件优先 `MultiMesh`；同材质合并；必要时距离剔除。
**判据**：新增件用 `Vis_` 前缀；既有计数类 AUD（432/561/617 等）不变；若必须新增灯/树
并进入既有前缀，逐条重钉。

---

## 9. P9-D：HUD/UI 与镜头

### 9.1 主题 token

| token | 建议 |
|---|---|
| 底色 | `#0d1117` / `#141a22`，不用纯黑 |
| 面板 | 70–85% 不透明，1 px 边框，8 px 圆角 |
| 主文字 | `#e6edf3` |
| 次文字 | `#9aa7b4` |
| 强调色 | 暖橙 `#e8a34a`（与路灯/黄昏一致） |
| 危险色 | `#d9534f`（理智低/受伤） |
| 字号 | 12 / 14 / 18 / 24 / 32 |
| 字体 | `SystemFont`：Microsoft YaHei UI → Noto Sans CJK SC → Segoe UI |

### 9.2 常驻 HUD

- 左上：时间、星期、时段（现有）；
- 右上：理智 / 体力 / 手电（现有，改为图标 + 数值 + 细条）；
- 左上任务卡：目标 + 进度（现有，改为标题/正文两级）；
- 中下：交互提示（`E` 开门/拾取/对话）；
- 底部：字幕/对话（现有面板）；
- 可选：目标方向指示（不是 FPS 罗盘；校园模拟不需要常驻罗盘）。

### 9.3 图标

- 现有 `ItemIconFactory` 64×64 代码图标；
- 新增状态图标（电池/手电/理智/体力）沿用同一工厂或新 `StatusIconFactory`；
- 不引入 icon 字体/外部 SVG。

### 9.4 镜头

- 当前 `Camera3D` 未显式设 FOV，Godot 默认 75°；建议保持 75 或降到 70（减少边缘畸变），
  二选一后写死；
- `Near=0.05`（现有手感不动）；
- 手电光锥已有 `SpotLight3D`；
- 可选：静止时轻微呼吸、走路轻微 bob；必须可关（可访问性）；
- 不做运动模糊（晕动症 + 性能）。

### 9.5 可访问性

- 字号 100%/125%/150% 三档；
- 高对比模式（面板更不透明、文字更亮）；
- 减少动态效果（关 bob/呼吸/闪光）；
- 这些设置与质量档分开，写入设置持久化。

### 9.6 D 批判据影响

- UI 布局断言（`AUD-471~481` 等）按实际改动逐条重钉；
- 新增 `AUD-707`：HUD 主题 token 生效（字号/颜色/面板不透明度）；
- 新增 `AUD-708`：质量档/可访问性设置持久化并在启动时应用。

---

## 10. P9-E：可选 CC0 资产批（与 A 并行，已拍板 P9-9）

P9-9 已拍板：资产批与 P9-A 并行，但不阻塞 A、不混提交。资产批独立收口：

- 只允许从自家 Unity 仓只读复制 CC0 资产（D16 口径）；
- 不下载、不引非 CC0；
- 每份资产带许可文件 + SHA256 + 审计判据（沿用 AUD-402 的六项核对）；
- 优先顺序：树木/灌木 → 街道家具 → 车辆 → 建筑构件；
- 每批资产一个提交，先落 `assets/art/` 与许可，再接线、再审计；
- 资产清单、来源、哈希、落位写入 `docs/` 或验收报告；
- 角色骨骼动画仍不在本阶段。

> 风险：资产批与 A 并行会拉长判据工作量；若与 A 的提交冲突，A 优先，资产批让路。

**P9-E2 追加（2026-11-19）**：树皮法线 3 张 + Pine ×3 + 碎石 24 + 花 36 + 草 110；
AUD-718 从 10 个文件扩到 18 个，新增 AUD-721/722，AUD-719 不动。
岩石/花草/草丛在源包只有贴图、没有网格，故用程序化低模/卡片承载；
详见 [E2 收口](p9-e-addon-closeout-2026-11-19.md)。

---

## 11. 判据与测试影响清单

### 11.1 现有 AUD 逐条

| 判据 | 现行口径 | P9-A | P9-B | P9-C | P9-D |
|---|---|---|---|---|---|
| AUD-401 | 11 张程序化贴图 | 不变 | 新增纹理用新 ID | 不变 | 不变 |
| AUD-402 | 6 张 CC0 导入 | 不变 | 若加 normal/ORM 需重定 | 不变 | 不变 |
| AUD-411/412 | WGlow 4 片 | 不变 | 不新增 WGlow | 不变 | 不变 |
| AUD-432 | 主路路灯 4 盏 | 不变 | 不变 | 新增件用 `Vis_` | 不变 |
| AUD-492 | 1 盏方向光 | 不变 | 不变 | 不变 | 不变 |
| AUD-493 | 1 个 WorldEnvironment | 不变 | 不变 | 不变 | 不变 |
| AUD-494 | 走廊灯 2 盏 | 不变 | 不变 | 不变 | 不变 |
| AUD-495 | 宿舍 2F 灯 2 盏 | 不变 | 不变 | 不变 | 不变 |
| AUD-531 | 点光 ≥6 | 不变 | 不变 | 不变 | 不变 |
| AUD-541 | 静态几何共享材质 | 新增材质也共享 | 扩到 ShaderMaterial | 新件共享 | 不变 |
| AUD-551/552 | 导入规格/材质账 | 不变 | 需重定 | 不变 | 不变 |
| AUD-581 | Environment 非空 | 仍成立 | 仍成立 | 仍成立 | 仍成立 |
| AUD-582 | 三档 PostFx Profile | 永久 NA，不重开 | 不重开 | 不重开 | 不重开 |

### 11.2 P1a 精确值断言

P1a 目前钉死以下值（`src/P1aSelfTest.cs` 3113–3178、3259–3266）：

| 断言 | 当前值 | P9-A 处理 |
|---|---|---|
| 白昼 `BackgroundColor` | (0.55, 0.66, 0.80) | 保留写回，断言可不动 |
| 深夜 `BackgroundColor` | (0.12, 0.16, 0.30) | 保留写回，断言可不动 |
| 白昼 `BackgroundEnergyMultiplier` | >1（1.15） | 保留 |
| 深夜 `BackgroundEnergyMultiplier` | <0.3（0.18） | 保留 |
| 白昼基线雾 | 0.005 | 保留；高度雾是附加层，不改基线 |
| 深夜基线雾 | 0.013 | 保留 |
| 白昼环境光 | R≈0.62，能量 1 | 保留 |
| 深夜环境光 | R≈0.13 | 保留 |
| 太阳能量/角度 | 0.8 / -48° | 保留 |
| 路灯/走廊灯/窗光/雾粒子 | 现有分档 | 保留 |

> 结论：**A 批按增量设计可以不动 P1a 的任何精确值断言**；新增天空/tonemap/SSAO 判据只增不减。

### 11.3 需要重定的判据

| 判据 | 重定原因 | 处理 |
|---|---|---|
| AUD-551/552 | B 批新增独立 normal/ORM 槽 | 允许 normal/ORM 非空，但必须是独立生成图；颜色图不得进 normal/ORM 槽 |
| AUD-541 | B 批引入 `ShaderMaterial` | 扩展共享实例检查到 ShaderMaterial |
| UI 布局组 | D 批改字号/面板尺寸 | 逐条重钉，留 before/after |
| 计数类 AUD | C 批新增件 | 用 `Vis_` 前缀规避；若改既有前缀，逐条重钉 |

### 11.4 新增判据建议

| 新 ID | 判据 |
|---|---|
| AUD-701 | Sky 资源存在、`SkyMaterial` 非空、`BackgroundMode=Sky`、uniform 非纯色 |
| AUD-702 | Tonemap 非默认；曝光/对比/饱和度在档位范围 |
| AUD-703 | 方向光阴影模式/角度/偏置在档位范围；路灯阴影数 ≤ 档位上限 |
| AUD-704 | 质量档与 SSAO/SSIL 开关一致；低档关闭 |
| AUD-705 | 高度雾参数与档位一致；低档 `FogHeightDensity=0`；体积雾仅高档 |
| AUD-706 | 地面材质共享、mask 非纯色、湿/干 roughness 范围 |
| AUD-707 | HUD 主题 token 生效（字号/颜色/面板不透明度） |
| AUD-708 | 质量档/可访问性设置持久化并在启动应用 |
| AUD-709 | 新增视觉件不使用既有审计前缀（`Lamp`/`WGlow`/`Track_` 等） |

### 11.5 判据纪律

- 旧判据不静默删除；能保留的保留，必须改的走「迁移性重定」并在验收报告销账；
- 新增判据只增不减；每条判据必须有正/负向自证（P7 先例）；
- 每批结束更新 `docs/scene-wiring-audit.md` 与 README 读数。

---

## 12. 性能预算

### 12.1 目标

- 当前机器、1920×1080、窗口前台、**默认高档（P9-7）**：**平均 ≥45 fps**
  （2026-11-19 P9-E2 后 probe 49.4–55.0、正常启动 auto 48.4–51.3，观感优先）；
- 中档：平均 ≥60 fps（P9-E2 后实测 120，vsync 上限）；
- 低档：平均 ≥45 fps（P9-E2 后实测 120，vsync 上限）；
- 窗口未聚焦时 Windows 会把本机压到 35–42 fps，性能读数必须以前台窗口为准；
- 若默认高档实测平均 <45 fps：自动降中档并记录，作为 P9-7 的例外处理；
- 加载时间不增加（所有纹理运行时生成，注意首次进入的卡顿）。

### 12.2 预算拆分（相对当前基线）

| 项 | 预算 | 说明 |
|---|---|---|
| 天空 shader | +0.5 ms | radiance 每分钟更新，不每帧 |
| Tonemap/Glow | +0.3 ms | 已有 glow，参数调整 |
| SSAO | +1.0–1.5 ms | 中档 |
| SSIL | +1.5–2.0 ms | 仅高档 |
| 软阴影 | +1.0–2.0 ms | 4 splits + 2 盏路灯 |
| 高度雾 | +0.5 ms | 非体积 |
| 体积雾 | +3–5 ms | 仅高档 |
| 地面 shader | +0.5–1.0 ms | 全屏地面 |
| 几何细节 | +1.0–2.0 ms | 视 draw call 而定 |

> 总预算控制在 +4–6 ms（中档），高档允许 +8–10 ms。必须实测，不以估算代替。

### 12.3 测量方法

- GUI Play，固定机位 V1–V5，每处静止 30 s + 直走 30 s；
- 记录 `Performance` 的 `TIME_FPS`、`TIME_PROCESS`、`TIME_PHYSICS_PROCESS`、
  `RENDER_TOTAL_DRAW_CALLS_IN_FRAME`、`RENDER_TOTAL_PRIMITIVES_IN_FRAME`；
- 用外部帧时间工具（PresentMon 或 Godot 自带 monitors）记录 1% low；
- 结果写入验收报告，作为质量档默认值的依据。

### 12.4 回退

- `VisualQuality=Off`：`BackgroundMode=Color`、tonemap 默认、SSAO/SSIL/高度雾/体积雾全关、
  阴影回到当前 PCF；
- 任何新效果导致 <45 fps，默认档自动降级（可选）或提示用户。

---

## 13. 里程碑与提交粒度

| 里程碑 | 内容 | 判据 | 估时 |
|---|---|---|---|
| M0 | 风格板：按 A+B 混合出「清晨 05:30」与「黄昏 17:40」两套基准帧/参数 | 用户确认 | 0.5 天 |
| M1 | A1 天空 + tonemap + 曝光 | AUD-701/702；V1–V5 | 1–1.5 天 |
| M2 | A2 阴影 + SSAO + 高度雾 + 质量档 | AUD-703~705；帧时间 | 1.5–2.5 天 |
| M3 | A3 固定机位截图 + 验收报告 §二十四 | 全绿 | 0.5–1 天 |
| M4 | B1 地面/道路 shader | AUD-706；V1/V3/V4 | 2–3 天 |
| M5 | B3 金属/贴花 + 立面细化（B2 草地/主路已于 2026-11-19 收口） | AUD-551/552/541 重定 | 2–3 天 |
| M6 | C1 建筑细节 | 计数不变；帧时间 | 2–3 天 |
| M7 | C2/C3 道路/植被/家具 | 计数不变；帧时间 | 3–5 天 |
| M8 | D1 HUD/UI + 可访问性 | AUD-707/708 | 3–4 天 |
| M9 | 总验收 + README/文档回写 | 四基线全绿 | 0.5–1 天 |

**P9-E 并行**：资产批不占 M1–M9 的收口门；每批资产单独提交、单独审计，A 批优先。

**提交纪律**：

- 一个里程碑一个提交（或一段一提交），不混批；
- 每个提交必须 Rebuild + xUnit + headless + audit 全绿；
- 截图与帧时间记录进 `reports/archive/legacy/acceptance-2026-11-07.md` 新章节（§二十四起）；
- 不静默改判据；每条重定在验收报告留 before/after。

---

## 14. 风险登记

| 风险 | 影响 | 缓解 |
|---|---|---|
| 改天空/tonemap 导致 P1a 精确值断言红 | 阻断 | A 批保留 `BackgroundColor`/雾/太阳/环境光写回；新增 sky uniform 不断旧值 |
| SSAO/SSIL/体积雾掉帧 | 体验 | 质量档 + 默认高档但设自动降档；实测后定默认 |
| 地面 shader 与雾/SSAO 排序问题 | 画面瑕疵 | 水洼不透明 + 高光；必要时 `render_mode` 调整 |
| 几何细节件数爆炸、draw call 高 | 性能 | MultiMesh + 共享材质 + 距离剔除；C 批设件数上限 |
| 判据重定工作量超估 | 排期 | 一段一提交；每段先跑审计再进下一段；M3 后重估 |
| 风格方向不符合用户预期 | 返工 | M0 先出 A+B 两套基准帧，用户确认后再写代码 |
| 天空 shader banding/云层闪烁 | 观感 | dither + mip + 限制 octave；保留 `BGMode.Color` 回退 |
| UI 字号/对比度影响可读性 | 体验 | 可访问性三档 + 高对比模式；截图目检 |
| 许可/资产越界 | 合规 | P9-A~D 零资产；P9-E 与 A 并行但独立提交；不复制 Saltline 代码 |
| 运行时生成纹理首次进入卡顿 | 体验 | 预生成/异步生成；加载画面；缓存 |

---

## 15. 拍板项（P9-1 ~ P9-10）

| # | 项 | 拍板结果 |
|---|---|---|
| P9-1 | P9-A 环境与后期立项（天空/tonemap/阴影/SSAO/高度雾/质量档） | **已批准** |
| P9-2 | 风格方向：A 清晨冷蓝 / B 黄昏暖橙 / C 阴雨灰绿 / A+B 混合 | **A+B 混合**（清晨冷蓝 + 黄昏暖橙） |
| P9-3 | 高度雾/体积雾（偏离源仓「无高度雾」口径） | **允许高度雾；体积雾仅高档可选** |
| P9-4 | P9-B 材质批 + AUD-551/552 重定授权 | **已立项并授权** |
| P9-5 | P9-C 几何细节规模（+800~1,500 件） | **已立项，设上限** |
| P9-6 | P9-D HUD/UI 改造范围（主题/字号/图标/可访问性） | **已立项** |
| P9-7 | 质量档默认值与设置持久化 | **默认高档；设置持久化** |
| P9-8 | 是否调整开局 05:30 | **不改**（只把 05:30 做对） |
| P9-9 | P9-E 可选资产批 | **与 A 并行**（独立提交、不阻塞 A） |
| P9-10 | 判据迁移性重定授权（销账制） | **已授权** |

---

## 16. 验收口径

每批收口 = 以下全部成立：

1. `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` 0 警 0 错；
2. `dotnet test tests/DormitoryNotesGodot.Tests.csproj` 538/538（或更多）；
3. headless：
   - `SPIKE_PASS built=... waypoints=5/5 walked=... on_floor=True`
   - `DORM2F_WALK 4/4`
   - `P1A_PASS checks=...`
4. `--audit checks=... na=1 failures=0 groups=48/48`（或新增组后更多）；
5. V1–V5 固定机位截图 before/after；
6. 1080p 默认高档帧时间记录；
7. 无新增外部资产（P9-E 除外）；
8. 判据重定逐条销账，验收报告与 `docs/scene-wiring-audit.md` 同步；
9. README 读数更新（built/P1a/audit/tests）。

---

## 附录 A：Saltline 技术证据

| 主题 | `src/game.js` 行号 | 说明 |
|---|---|---|
| 噪声/天空 helper | 546–562 | value noise、fbm3/fbm5、地平线颜色 |
| 天空 shader | 572–660 | 渐变、太阳盘、云层、云缝、闪电、海雾 |
| PCSS 软阴影 | 764–828 | Vogel 采样、blocker search、penumbra |
| AgX/ACES | 1120–1145 | AgX fit、RRTODT、toSRGB |
| 后期主函数 | 1170–1218 | bloom、flare、CA、vignette、grade、受伤红边 |
| 地面材质 | 14777–14889 | 伸缩缝、裂缝、油污、标线、水洼、roughness、normal、涟漪 |
| 集装箱材质 | 2797–2805 | `surf` 波纹 bump、锈迹、雨痕 |
| 材质注入 | 12818、14313、14976、15212、23137 | `onBeforeCompile` 改写 PBR |
| canvas 贴图 | 106、3059、10900、14634、15807、22824 | 铭牌、mask、污渍 |
| 集装箱规格 | 4957–4959、5429–5445 | 20/40/40HC 尺寸与材质键 |

> 行号以 HEAD `e918711` 为准；仅作技术阅读，**不得复制代码**（No license）。

## 附录 B：Three.js/WebGL → Godot 映射

| Saltline | Godot 4.7 |
|---|---|
| `ShaderMaterial` + GLSL | `ShaderMaterial` + Godot shading language |
| `onBeforeCompile` | 自定义 `ShaderMaterial` / `next_pass` / `BaseMaterial3D` 参数 |
| `DataTexture` / canvas 纹理 | `ImageTexture`、`FastNoiseLite`、`NoiseTexture2D` |
| PCSS | `LightAngularDistance` + `ShadowBlur`；PCSS 需自定义 shader |
| AgX/ACES | `Environment.TonemapMode` |
| Bloom/streak/flare | `Environment.Glow`；复杂效果用 `CompositorEffect` |
| 屏幕空间雨 | `GPUParticles3D` + 屏幕 shader |
| 平面反射 | `Environment.SsrEnabled`（高档）或假反射 |
| Decal | `Decal` 节点 |
| 程序化地面 | `ShaderMaterial` + 世界坐标 UV |
| HUD | `Control` + `Theme` + `StyleBoxFlat` |

## 附录 C：参考截图

DormitoryNotes 现状：

- `builds/windows/shot-p7b-01-campus.png`（05:40）
- `builds/windows/shot-p7b-02-library.png`（06:02）
- `builds/windows/shot-p7-02-npc-models-day.png`（06:53）
- `builds/windows/shot-final-02-ingame-hud.png`（05:38）

Saltline 参考（本地同级 clone，路径不入库）：

- `Saltline-plus/docs/screenshots/title.jpg`
- `Saltline-plus/docs/screenshots/turret.jpg`
- `Saltline-plus/docs/screenshots/breach-12.jpg`

## 附录 D：术语

| 术语 | 含义 |
|---|---|
| tonemap | 高动态范围到显示范围的映射；AgX/ACES 是两种 filmic 曲线 |
| SSAO | 屏幕空间环境光遮蔽；给墙角/缝隙加接触阴影 |
| SSIL | 屏幕空间间接光照；更贵，通常只在高档开 |
| PCSS | Percentage-Closer Soft Shadows；随遮挡距离变化的软阴影 |
| PBR | 基于物理的渲染；albedo/roughness/metallic/normal |
| ORM | Occlusion-Roughness-Metallic 打包贴图 |
| Decal | 投影贴花；用于污渍、标线、铭牌 |
| CompositorEffect | Godot 4.3+ 的自定义后处理回调 |

## 附录 E：许可与合规

- Saltline-plus 为 **No license**：不复制代码、着色器、贴图生成函数；只学习分层与参数取向。
- 本提案 P9-A/B/C/D 不引入任何外部资产；运行时生成纹理不落盘、不入库。
- P9-E 若启动，严格执行 D16：自家 Unity 仓只读、CC0、许可留痕、SHA256、审计判据。
- 所有改动遵守治理仓 §20 与 `docs/agent-contract.md`；不把本机绝对路径写入仓库；
  参考样本路径按工作区同级目录书写（`Saltline-plus/...`），仅作外部参考。
