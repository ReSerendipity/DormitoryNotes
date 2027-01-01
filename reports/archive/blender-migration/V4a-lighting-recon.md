# V4a 光照 / 后期 侦察 + 基线实拍 + 方案（V4 第一批）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（只读侦察 + before 实拍 + 提案；未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告）**
> 本批交付：本报告 + `reports/archive/blender-migration/v4a/`（6 张 before + 4 张黄昏归因诊断 + 1 张 High 对照 + day/dusk/night 状态 dump + shot.log + quant.txt）。
> 临时工具 `devtools/V4aShot.cs` / `devtools/V4aDayDump.cs` 已删除；`devtools/DevToolsEntry.cs` git diff = **0 行**；重编译 0 错 / 30 警；`--audit` = **PASS checks=233 na=1 failures=0 groups=48/48**；无残留 Godot 进程；未 commit / 未 push。

---

## 0. 口径与取证方法（先读）

- 运行栈：真实 `Main.tscn`（CampusSpike）+ 完整 `MountRuntimeSystems`；默认 **Medium**；`--resolution 1564x1021`；GUI 前台。
- 自由机位：临时脚本新建独立 `Camera3D`（FOV 取玩家相机同值），玩家可视子树（PlayerAvatar）与全部 UI CanvasLayer 隐藏；**保留 PostGradeOverlay**（后期层，不是 UI）。
- 时钟单调推进 09:00 → 18:00 → 21:30；每次推到位后静置 1.5 s（EnvironmentManager 雾密度按 `delta*2` 平滑，需收敛）。
- **重要修正**：首轮实测发现 `game.StartNewGame()` 触发序章对话把状态机切到 `Dialogue`，`EnvironmentManager._Process` 因 `CurrentState != Playing` 早退，雾/环境光**没有应用**（dump 实证 `fog_enabled=False`、ambient 停在 0.72 默认）。临时脚本改为开局后 `MarkHookDone(dlg_prologue)` + 禁用 `PrologueDirector` + `ChangeState(Playing)`，复跑后 dump `game_state=Playing`、`fog_enabled=True`、ambient/fog 与源码曲线一致。**本报告所有数值与截图均为修正后的 Playing 态**。
- 机位（与 `final-tour/README.md` 的 14/15/16/17 逐值一致；箭头端为 look-at 目标点）：
  - 14 `(-2,1.7,9)` → `(-14,5.5,-54)`，18:00
  - 15 `(-8,2.2,-25)` → `(-14,7,-54)`，21:30
  - 16 `(17,2,-68)` → `(17,6.4,-79)`，21:30
  - 17 `(0,1.65,13)` yaw 0° pitch 0.03 rad，21:30
  - 06 `(-14,2.3,-34)` yaw 0° pitch 0.12，09:00（白天对照）
  - 09 `(28,2.0,-63.5)` → `(16,2.2,-71)`，09:00（白天对照；final-tour 原片为 13:00，本批按工单取 09:00）

---

## 1. 现状参数读数表（实测 dump + 源码行号）

来源：`v4a/day-state.txt` / `dusk-state.txt` / `night-state.txt`（dump 时刻 = 截图时刻）。源码：`src/World/DayNightLighting.cs`（下称 **DNL**）、`src/World/EnvironmentManager.cs`（**EM**）、`src/World/VisualEnvironment.cs`（**VE**）、`src/World/VisualQualitySettings.cs`（**VQS**）、`src/Shaders/Sky.gdshader`（**SKY**）。

| 量 | 白天 09:00 | 黄昏 18:00 | 夜晚 21:30 | 来源 |
|---|---|---|---|---|
| game_state | Playing | Playing | Playing | dump |
| 画质 / 渲染比 | Medium / 0.90 | Medium / 0.90 | Medium / 0.90 | dump；VQS L23 |
| 太阳能量 | 1.1500 | 1.1500 | **0.0000** | dump；DNL L37/L642 |
| 太阳颜色 | (0.95,0.93,0.88) | (0.96,0.68,0.46) | (0.96,0.68,0.46) | dump；DNL L646-651 |
| 太阳朝向 rot | (-38.0°, -26.7°, 0) | (-5.0°, 70.0°, 0) | (24.9°, 107.7°, 0) | dump；DNL L635-641 |
| 太阳阴影 | 2 splits / 20 m | 2 splits / 20 m | 2 splits / 20 m | dump；VQS L153-156/L198-205 |
| 基线雾密度 | 0.00400 | 0.00400 | **0.01300** | dump；DNL L52-53 |
| 基线雾色 | (0.56,0.66,0.80) | (0.56,0.66,0.80) | **(0.07,0.09,0.13)** | dump；DNL L73-75 |
| 基线环境光色 | (0.42,0.50,0.62) | (0.42,0.50,0.62) | **(0.17,0.20,0.27)** | dump；DNL L76-78 |
| 环境光能量 | 1.000 | 1.000 | 1.000 | dump；EM L170-171 |
| 雾（实际写入） | on, 0.00423, LightColor=(0.56,0.66,0.80) | on, 0.00400, LightColor=(0.56,0.66,0.80) | on, **0.01000**, LightColor=(0.518,0.553,0.608) | dump；EM L157-166 |
| 高度雾 / 空气透视 | 0.030 / 0.30 | 0.030 / 0.30 | 0.030 / 0.30 | dump；VQS L103-107 |
| 体积雾 | off | off | off | dump；VQS L100-101（High-only） |
| Tonemap / 曝光 | AgX / **0.9798** | AgX / **1.1500** | AgX / **1.2617** | dump；VE L47；DNL L101-102 |
| 调色对比 / 饱和 | 1.0839 / 1.15 | 1.1000 / 1.15 | 1.0800 / 1.15 | dump；DNL L107 |
| Glow(Bloom) | on, int 0.60, bloom 0.06, HDR 阈 1.05 | 同左 | 同左 | dump；VE L61-68 |
| SSAO / SSIL | on / off | on / off | on / off | dump；VQS L91-97 |
| 天空背景能量 | 1.150 | 0.920 | **0.150** | dump；DNL L519-520/L554 |
| 天空 zenith / horizon | (0.13,0.34,0.68)/(0.62,0.78,0.94) | (0.044,0.044,0.046)/(0.868,0.314,0.174) | (0.015,0.03,0.09)/(0.05,0.08,0.16) | dump；DNL L569-580 |
| sky sun_energy | 1.0 | 1.0 | 0.0 | dump；DNL L593 |
| sky glow_strength | 0.0 | **1.0** | 0.0 | dump；DNL L598 |
| sky cloud_cover | 0.44 | **0.97** | 0.34 | dump；DNL L619-620 |
| sky storm_mix | 0.0 | **0.72** | 0.0 | dump；DNL L621 |
| sky meteor_strength | 0.0 | **1.0** | 0.0 | dump；DNL L624 |
| sky moon_energy / night_factor | 0 / 0 | 0 / 0 | **1.0 / 1.0** | dump；DNL L600-604 |
| 路灯（点光） | off | off（t=0，18:00 未过 0.4） | on，19 盏（Lamp_00=0.069，其余多数 0） | dump；DNL L706-738 |
| 灯下光斑 | off | off | on，19 池（Lamp_00=0.019，其余 0） | dump；DNL L143/L736 |
| 夜景窗光 | off | 6/25 可见（WGlow 接管瞬间） | **25/25 可见** | dump；DNL L770-797 |
| 走廊灯 | off | off | on 0.85 ×2 | dump；DNL L754-760 |

### 1.1 Medium 档后处理开关清单（「避免只在 High 好看」的基线）

| 效果 | Medium | High | 依据 |
|---|---|---|---|
| SSAO | 开 | 开 | VQS L91-94 |
| SSIL | 关（永久，性能销账 AUD-704） | 关 | VQS L97 |
| 体积雾 | 关 | 开 | VQS L100-101 |
| 指数雾视觉层（高度 2m / 密度 0.03 / 空气透视 0.30 / 天空 0.05） | 开 | 开 | VQS L103-107 |
| PostGrade 全屏后期 | 开（Low 才关） | 开 | `CampusSpike.cs` L735-738；`VisualQualitySettings.PostGradeEnabled` |
| Bloom/Glow | 开 | 开 | VE L61-68 |
| 方向光阴影 | 2 splits / 20 m / SoftHigh | 4 splits / 70 m / SoftHigh | VQS L153-156 / L198-205 |
| 3D 渲染缩放 | 0.90 Bilinear | 0.90 Bilinear | VQS L23；AUD-720 |

> 实测 High 对照（同 15 机位 21:30）：`diag-night-high-2130.png`，ground 平均亮度 31.8→33.5、dark<16 24.4%→14.1%（体积雾抬升），但仍偏暗，说明「死黑」不是 Medium 独有的开关问题。

### 1.2 关键链路（谁写什么、何时写）

- **昼夜真源**：DNL `Refresh()`（L379-479）按分钟分四支（深夜 / 晨间 / 白天 / 黄昏→夜），写 `AtmosphereState.BaselineFog/FogColor/AmbientColor`（L471-472），并调用 `ApplySun`（L466）、`ApplyFog`（L467）、`ApplySkybox`（L473）、`ApplyGrading`（L474）、`ApplyStreetlights/CorridorLights/WindowGlow`（L476-478）。事件驱动：`TimeChangedEvent` → `Refresh()`（L184-191），同分钟去重。
- **环境合成**：EM `_Process`（L135-172）每帧把 `AtmosphereState.TotalFog` 平滑写入 `env.FogDensity`（`delta*2`），写 `FogLightColor`/`AmbientLightColor`/`AmbientLightEnergy`（压抑值插值），并调 `VQS.ApplyFog`（雾的视觉层）。**仅在 `CurrentState==Playing` 时执行**（L137-139）。
- **曝光/对比**：DNL `ApplyGrading`（L485-500）按 9 关键帧线性插值 `TonemapExposure`（0.94–1.75）与 `AdjustmentContrast`（1.06–1.12）。
- **天空**：DNL `ApplySkybox`（L511-625）写 BackgroundColor/Energy + SKY 全部 uniform（zenith/horizon/sun/glow/cloud/storm/meteor/moon/night）；暖权重 `warm = max(dawnWarm, duskWarm)`（L528-540），18:00 时 `duskWarm=1`、`s1=0` → 18:00 取值等于白天档（M7BK 平滑起点），18:30 才到黄昏档。
- **后处理**：VE 建 AgX + Glow（L45-69）；`PostGradeOverlay`（CanvasLayer 0）全屏 grade（`PostGrade.gdshader`：冷阴影/暖高光 + 暗角 0.18 + 颗粒 + 1.2px 色差）。

---

## 2. 四类问题根因诊断（数值 + before 证据 + 量化）

量化口径：PIL 对 before PNG 转灰度；`dark<16`、`dark<32` 为像素占比；ground = 下 1/3 画幅，sky = 上 1/3。原始表见 `v4a/quant.txt`。

### 2.1 夜景死黑（15/16/17）

**根因（一句）**：21:30 环境光基线只有 (0.17,0.20,0.27)×1.0、天空背景能量 0.15、雾色 (0.07,0.09,0.13)，太阳能量为 0 且**没有月光照明**（moon 只是天空 shader 的视觉贴片），AgX + 对比 1.08 + 暗角 0.18 把本就接近 0.1 的环境反射压到近黑；路灯虽 19 盏「点亮」，但能量按玩家距离 15/28 m 分层，固定机位下离灯稍远就归零（17 机位最近 Lamp_00 26.7 m → 0.069，GateLamp 在 z=51 → 0），光斑同源归零，前景因此无补光。

**数值证据**
- `night-state.txt`：sun energy=0；ambient=(0.17,0.20,0.27)；bg_energy=0.15；exposure=1.2617、contrast=1.08；sky zenith=(0.015,0.03,0.09)；moon_energy=1.0（仅 shader）。
- `night-state.txt` 灯表：19 盏 `Light` 全在，但能量除 Lamp_00=0.069 外全 0.0；19 个 pool 同理（Lamp_00=0.019）。依据 DNL L713-714（near 15 / far 28）与 L729-731（SmoothStep）。
- 机位距离：15 机位最近 Lamp_02 (-4.33,-28.71) 约 5.2 m（有光，画面左侧可见光斑）；16 机位最近 Lamp_19 (26,-76.5) 约 12.4 m（半亮）；17 机位最近 Lamp_00 约 26.7 m（近灭）。
- 地面反照率：`MainRoadSurface`/`GroundGrass` 为 detail 贴图 ×0.86–1.12（`GeometryKit.cs` L264-298/L231-258），albedo 约 0.5–0.85；夜间漫反射 ≈ albedo×0.2 ≈ 0.10–0.17，再经 AgX/对比/暗角 → 画面暗部。

**before 证据 + 量化**
| 图 | 全图均值 | 地面均值 | 地面 dark<16 | 地面 dark<32 | 天空 dark<16 |
|---|---:|---:|---:|---:|---:|
| `15-mainblock-night-2130.png` | 24.7 | 31.8 | 24.4% | 64.3% | 78.0% |
| `16-dorm-night-2130.png` | 37.4 | 42.0 | 11.1% | 38.7% | 49.5% |
| `17-gate-night-2130.png` | 24.9 | 24.6 | 25.3% | 75.1% | 61.0% |
| `diag-night-high-2130.png`（对照） | 29.7 | 33.5 | 14.1% | 59.8% | 71.9% |

> High 对照证明「换档」不足以解决死黑。

### 2.2 窗光均匀（15/16）

**根因（一句）**：25 片亮窗共用两种 Unshaded 自发光材质（教学楼/两翼 `WindowGlowLit` 能量 1.15、宿舍 `WindowGlowDorm` 1.2，emission=albedo=(1,0.863,0.659) 完全同亮同暖），每片挂一个同款 Spill（0.55 / range 2.4 / (1,0.78,0.52)），屏幕空间 Glow 阈值 1.05 又给每扇窗同样大的光晕；`_windowStaggerMinutes=18` 只错开「起亮分钟」（且只影响亮灭时序），不做亮度/冷暖/分组熄灯分级。

**数值证据**
- `night-state.txt`：`mat WindowGlowLit emission_energy=1.15`、`WindowGlowDorm=1.2`、`DuskWindowGlow=0.45`，三者均 `shading=Unshaded`；25 片全部可见；`spill_lights=25` 全为 0.55/range2.4/同色（dump 逐条列出）。
- 源码：`CampusSpike.cs` L2979-3001（WGlowD ×2）、L6291-6306（WGlowT 主楼 14）、L6833-6848（两翼 9）、L6423-6424（材质）、L6436-6452（Spill 参数）；`WindowLightRules.cs` L64-80（`OnMinuteForPiece`：教学 0/3/6/9/12 固定 18:00，其余 `18:00+1+(idx*5)%18`；宿舍第二片 +2 min）；`DayNightLighting.cs` L70/L770-816。
- before：`16-dorm-night-2130.png` 仅 2 扇窗亮且光晕同尺寸同色；`15-mainblock-night-2130.png` 亮窗为均匀暖黄块。

**不做几何/不新增节点时的可用手段**
1. **每片 Spill 的 energy / LightColor / OmniRange 分级**（Spill 已是每片独立节点，纯运行期参数）：可做出墙面光晕的明暗/冷暖/大小层次。代价：0 节点、0 dc、0 资产；只影响窗周墙面，不影响玻璃芯。
2. **扩展 `WindowLightRules` 分组时序**（纯逻辑 + xUnit）：把 25 片分成 2–3 批不同起亮/熄灭窗口（例如教学楼 22:30 后只留一半、宿舍 23:30 前逐层灭），做「随机亮灭」。代价：0 节点；需同步既有单测（允许新增用例）。
3. **玻璃芯亮度/冷暖分级**：AUD-412 钉死 `MaterialOverride == GeometryKit.GetCached("WindowGlowLit"/"WindowGlowDorm")`（`SceneWiringAudit.cs` L1585-1612），共享材质无法 per-instance；复制材质或改 ShaderMaterial 都会 FAIL。**动它必须改 AUD-412（需批准）**。
4. 窗帘贴片 / 室内纵深：需新几何 → 违反「不新增可见节点」，本批不做。

### 2.3 路灯无地面光斑层次

**根因（一句）**：每盏灯只有一个 5×5 m 贴地（y=0.14）加色 Quad，径向渐隐、同尺寸同色同强度（instance `pool_strength`），且强度与灯头能量同源、随玩家距离 SmoothStep 到 0；因此固定机位下远处灯池整片归零，近处也只有一层圆斑，没有层次/色温/衰减梯度。

**数值证据**
- `CampusSpike.cs` L8716-8727：Quad 5.0×5.0、y=0.14、`LampPoolBaseStrength=0.45`（DNL L143）；`LampPool.gdshader` L22-27（单圈 smoothstep）、L10-15（3–9 m 视角淡出）。
- `night-state.txt`：19 池可见，但强度仅 Lamp_00=0.019，其余 0.0（因玩家锚在 17 机位，距离分层所致）；灯头能量同样只有 Lamp_00=0.069。
- before `17-gate-night-2130.png`：路面大面积平暗，仅右侧建筑底商一条灯带；`15` 左侧有零星光斑但形状单一。

**可用手段（不新增节点）**：per-lamp `pool_strength` 已支持 instance uniform → 可按灯序号做确定性强度/色温差异；shader 内加同心双环/非对称衰减（一层高光核 + 一层宽晕）即可出「层次」；把分层系数改为「距离系数 + 常数地板」，让远机位的灯保留基础光斑。

### 2.4 黄昏暗斑 / 色带（14）

**根因（一句）**：画面里那颗「太阳」不是太阳——18:00 真实太阳在相机后方（`sun_dir=(0.936,0.087,0.341)`，画面朝 -Z），可见的亮团是 **Sky.gdshader 的流星烟带弹头 + 深色烟芯**（`sl_meteor_trail`，L62-176；烟芯 `smokeCol≈(0.010,0.008,0.007)` 在近黑范围内，L126-133）；它在 `meteor_strength=1`（=18:00 的 `duskWarm`，DNL L624）时被画在构图破口方向，深黑烟体叠在橙红 `glow_burst`（L203-208）与 `storm` 石板灰（L293-296，storm_mix=0.72）之间，形成脏块/暗斑/硬边色带。

**归因实测（同机位 18:00，运行时只改 shader 参数，拍完还原）**
| 变体 | 操作 | 天空均值 | 全图 dark<32 | 目视 |
|---|---|---:|---:|---|
| `14-dusk-handoff-1800.png` | 原样 | 76.3 | 1.9% | 太阳处橙团 + 深黑烟块/硬边 |
| `diag-dusk-nometeor.png` | `meteor_strength=0` | **83.7** | **0.9%** | 橙团与黑块**全部消失**，天空平滑暖渐变 |
| `diag-dusk-nostorm.png` | `storm_mix=0` | 86.7 | 1.6% | 烟块仍在，背景 Slate 灰减轻 |
| `diag-dusk-thincloud.png` | `cloud_cover=0.30` | 80.6 | 1.8% | 烟块仍在 |
| `diag-dusk-nometeor2.png` | meteor+storm 都关 | **99.4** | **0.9%** | 最干净（对照组，损失黄昏氛围最多） |

> 结论：主因是 **meteor 烟带**，`storm_mix` 与云量只影响背景脏度，不是暗斑本体。diagnostic 参数仅存在于该次进程，未改任何源码。

---

## 3. 分阶段建议与选项（含审计锁、节点、性能）

> 原则：全部走「Environment / shader / 既有节点参数 / 纯逻辑」，**不新增可见节点、批次、灯光节点、材质槽、Label3D、资产**；四条红线（dc ≤699、prim ≤1,049,673、vram ≤1800 MB、frame 中位 ≤27.5 ms）与冻结项不动。

### 3.1 审计锁清单（光照 / 天空 / 雾 / 后处理 / 灯相关）

| 断言 | 判据摘要 | 与本批关系 | 动它需要什么 |
|---|---|---|---|
| AUD-491/492/493（L1945-1947） | DayNightLighting=1、DirectionalLight3D=1、WorldEnvironment=1 | **不可动**：禁止新增第二个方向光（含「月光灯」） | 若坚持新增月光 DirectionalLight → 必须新增/修改断言 + 主 Agent 批准 |
| AUD-494/495（L1948-1970） | 走廊灯 2+2 盏、能量 0.85/7m/常亮、名称不入收集组 | 无关（不动灯数/名/能量） | — |
| AUD-411/412（L1580-1612） | WGlow 25 件；逐片 = ArrayMesh + **共享** `WindowGlowLit/Dorm` + 等价包络 | **部分可动**：可改节点可见性时序（逻辑），**不可**改材质身份/几何 | 窗芯分级需改 AUD-412 → 批准 |
| AUD-432/615/616（L1776-1815） | 灯头 21、杆碰撞 21、19 亮/2 坏（Lamp_06/Lamp_17） | **不可动**：不得改灯数/坏灯态/名 | 只改能量/光斑参数不触发 |
| AUD-531（L2183） | OmniLight3D ≥6 | 现 89 盏（含 25 Spill + 走廊 + Fill）；增减需同步 | 不新增灯则不动 |
| AUD-581/582（L3117/L3125） | Environment 非空；三档 Profile **永久 NA** | 不可动（NA 固定） | — |
| AUD-591（L3343） | 地面雾粒子链在树 | 白昼已被路灯开关隐藏，夜间恢复；本批不动 | — |
| AUD-701/702/703（L3137-3150） | Sky+ShaderMaterial+BGMode.Sky；AgX + 曝光∈(0.5,2.0) + contrast>1.0 + sat>1.0；sun_dir/zenith/sun_energy 已写回 | **约束**：调曝光/对比必须留在区间内 | 超区间才需改断言 |
| AUD-704/705/705h（L3162-3182） | 当前档 SSAO 开 / SSIL 关；高度雾+天空雾+空气透视>0；High 体积雾能力 | 切档复核时必须复验 | — |
| AUD-720（L3197） | 3D 缩放 0.9 + Bilinear | 不动 | — |
| AUD-541（L2272） | 应合批静态网格全用共享材质 | 约束：不得逐实例复制地面/窗材质 | 地面反射改 shader uniform，不破 |
| AUD-401/402/552/716（L1196/L1267/L2426/L1402） | 程序化贴图覆盖与共享材质账 | 改 shader **参数值** 不触发；新增材质/贴图才触发 | — |
| AUD-805（L3789，V1_Shore 芦苇/卵石/花/草计数） | 湖岸地被实例数 | 光照改动不碰几何 | 冻结 |
| AUD-733/734（L4639/L4655） | LakeWaterZone 22×3×22、LakeZone r=11 | 不碰 | 冻结 |
| AUD-617b（L3216） | `site_track_line` 36 实例 | 不碰 | 冻结 |
| 其他冻结项 | 8 个 content_sites、B5d、`final-tour/` 原图、V1_Shore 68/47/17/17/115 | 全部不在光照链路 | 不动即保持 |

### 3.2 V4b（推荐第一批）：夜晚死黑 + 窗光分级 + 路灯光斑

| # | 改动文件 | 具体改法 | 预估收益 | 风险 | 审计锁 | 新增节点 |
|---|---|---|---|---|---|---|
| B1a | `DayNightLighting.cs` L78/L87（+可选 L75） | 夜间环境光 (0.17,0.20,0.27)→约 (0.26,0.30,0.40)；`nightSkyExposure` 0.15→0.28；夜段 exposure 关键帧微升（保持 <2.0） | 15/17 地面 dark<32 预计 75%→<40% | 夜色变灰蓝、压抑/恐怖氛围减弱（`GetDarknessFactor` 按时间，不受影响） | AUD-702（曝光区间） | 否 |
| B1b | `EnvironmentManager.cs` L165-171 | `AmbientLightEnergy` 在夜段乘 1.2–1.4（或把正常端强度按时段化） | 与 B1a 叠加更柔和 | 与 B1a 重复过量 → 需 A/B 取一档 | 无 | 否 |
| B1c | `Sky.gdshader`（DNL 传参） | 夜段把 moon 从纯视觉转为「天光贡献」：`nightFade` 抬高 horizon/zenith 与背景能量（等效月光，但不新增 DirectionalLight） | 天空与地面同时提亮、有方向感 | 过亮会洗掉星点 | AUD-701/703 | 否 |
| B2 | `GroundAsphalt/PlazaPaving/GroundGrass` shader 参数（`GeometryKit.cs` 工厂或 DN L 传参） | 按夜段降低 roughness / 提高 specular（仅湿区），让灯/窗在地面形成可读反射 | 地面层次、湿光感 | 湿区过大 → 白天反光假 | AUD-401/541（不改材质实例） | 否 |
| B3a | `DayNightLighting.cs`/`CampusSpike.cs`（Spill 赋值处） | 25 个既有 Spill 按序号确定性分 3 档：energy 0.35/0.55/0.8、色温暖→中性、range 1.8/2.4/3.0 | 墙面光晕有明暗/冷暖/大小层次 | 色温分级过度会显脏 | AUD-531 只计数 | 否 |
| B3b | `WindowLightRules.cs` + 新单测 | 扩展为 2–3 个「亮灯波次」：分片起亮窗口 + 22:30 后教学楼逐批熄灭（保留 23:30 宿舍整栋黑信号） | 「随机亮灭」时序 | 规则改动需同步既有 xUnit 期望值 | 新增用例允许 | 否 |
| B4 | `LampPool.gdshader` + `DayNightLighting.cs` L143/L729-736 | shader 加同心双环衰减（亮核+宽晕）；per-lamp `pool_strength` 按序号确定性抖动；分层系数加常数地板（远机位不全灭） | 地面光斑层次、可读性 | 加色面片总量上升，需防过曝/帧率 | AUD-541 不管 FX 面片（既有先例 L8599-8605） | 否 |
| **B5（不推荐本批）** | 新增 DirectionalLight3D 月光 | 真实月光 + 投影 | 方向感最强 | 违 AUD-492（DirectionalLight3D==1）、增阴影 pass、需改断言 | **需批准** | **是（禁）** |

**推荐组合**：B1a（或 B1b 二选一）+ B1c + B3a + B3b + B4；B2 作为备选。全部零节点、零资产、零 dc/prim 增量。

### 3.3 V4c：黄昏暗斑

| # | 改动文件 | 具体改法 | 预估收益 | 风险 | 审计锁 | 新增节点 |
|---|---|---|---|---|---|---|
| C1（推荐） | `DayNightLighting.cs` L624 + `Sky.gdshader` L62-176/L293-296 | `meteor_strength` 峰值 1.0→≈0.45（或把烟带尾部/弹头移出 `glow_dir` 构图中心）；`storm_mix` 0.72→≈0.45；`cloud_cover` 上限 0.97→0.85；云洞边缘 smoothstep 放宽 | 暗斑/脏边基本消除，保留流星锚点 | 参考图「流星烟带」辨识度下降 | AUD-703 只看参数存在 | 否 |
| C2（最简） | `DayNightLighting.cs` L624 | `meteor_strength` 恒 0（黄昏不画流星），星月保留 | 最干净 | 丢掉参考图最显眼的天空锚点 | 同上 | 否 |
| C3（保守） | `Sky.gdshader` | 只柔化 `cov`/`storm` 的 smoothstep 边界、提高 `smokeCol` 下限（0.010→0.030） | 减轻硬边与纯黑芯 | 烟带仍在，暗斑减轻有限 | 无 | 否 |

**推荐 C1**（先 A/B 0.45 / 0.6 两档）。

### 3.4 V4d：Medium 三轮 A/B 复核（每批收尾必做）

- 用同 6 机位（06/09/14/15/16/17）复拍 after，与本批 before 同口径量化（mean / dark<16 / dark<32 / 地面分区），要求：Medium 达标且 High 不退化。
- 同步 `--p22-perf` ×3（固定 1564×1021 + Medium + GUI 前台）与 `--audit`。
- 判定门：15/17 地面 dark<32 < 40%；窗光分档可辨；14 天空 dark<32 ≤ 1.0%；dc/prim/vram/frame 不触红线。

### 3.5 性能预期（相对 V3 终态：dc 697、prim 898,549、vram 1758 MB、frame 中位 25.78 ms）

| 改动类别 | dc | prim | vram | frame | 说明 |
|---|---:|---:|---:|---:|---|
| Environment/曝光/雾色/环境光 | 0 | 0 | 0 | ≈0（ALU 微增 <0.1 ms） | 纯参数 |
| Sky shader 曲线/云/烟带参数 | 0 | 0 | 0 | <0.2 ms（shader ALU） | 若加复杂噪声需复测 |
| 25 个既有 Spill 能量/颜色/范围 | 0 | 0 | 0 | ≈0 | 灯数不变 |
| 光斑 shader 加环 | 0 | 0 | 0 | ≤0.2 ms（fill） | 需实测 |
| 地面 roughness/specular 参数 | 0 | 0 | 0 | ≈0 | — |
| 新增 1 盏 DirectionalLight（月光） | +1 pass | 0 | 微增 | +阴影开销（估 1–3 ms） | **且触 AUD-492，需批准** |
| 新增窗帘几何 / MultiMesh | +dc | +prim | +贴图 | 增 | **禁止（新增可见节点）** |

> 本批 before 各图 dc（591–900）为**自由机位取景**读数，与 `--p22-perf` 的固定机位口径不可直接比较，不作为红线判据。

---

## 4. 风险与回滚

1. **夜环境光抬起会改变氛围基调**：夜色变灰蓝可能削弱压抑/恐怖表达。缓解：B1a/B1b 只取一档、先做 25%/50% 两档 A/B；`DarknessDrain` 按时间判定，玩法不受影响。
2. **AUD-702 硬区间**：曝光必须留在 (0.5,2.0)、对比 >1.0、饱和 >1.0；任何「抬高光/压对比」的手法前先核对断言，否则 `--audit` 立刻红。
3. **AUD-412 是窗芯分级的硬墙**：共享 `StandardMaterial3D` 身份不可破；如必须做玻璃芯明暗，需先改 AUD-412（属「旧断言只增不改」的例外，须主 Agent 批准）。
4. **光斑加色叠加**：灯池是加色面片，multiple pools 重叠 + 湿区反射容易局部过曝；B4 需限制单灯峰值与总量，并在 17/15 复核。
5. **回滚**：所有建议均为**参数/曲线/纯逻辑**级，无资产与节点结构变更；回滚 = 还原对应常量或恢复原 shader 分支（建议改动集中在 1–2 个文件 + 1 个 shader，便于 `git diff` 复核）。若误触审计，`--audit` 会给出首违条目定位。
6. **本批未做（如实）**：未改任何产品代码/资产/审计/测试/既有报告；before 图仅本地 gitignored 证据；工作区仍未提交（HEAD 634a3d8）。

---

## 5. 本批产物与清洁确认

- `reports/archive/blender-migration/v4a/before/`：`06…`、`09…`、`14…`、`15…`、`16…`、`17…`（6 张基线）+ `diag-dusk-nometeor/nostorm/thincloud/nometeor2`、`diag-night-high-2130`（5 张诊断）。
- `reports/archive/blender-migration/v4a/`：`shot.log`（每张时刻/机位/dc/prim/结果）、`day-state.txt`、`dusk-state.txt`、`night-state.txt`、`quant.txt`、`run.log`、`audit-after.log`。
- 临时工具：`devtools/V4aShot.cs`、`devtools/V4aDayDump.cs`（含 `.uid`）已删除；`git diff -- devtools/DevToolsEntry.cs` = **0 行**。
- 重编译：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` = **0 错 / 30 警**；`--audit` = **PASS checks=233 na=1 failures=0 groups=48/48 unimplemented=0**；Godot 进程计数 **0**。
- git status porcelain：**227 行**（B0–B6+V1–V3 既有 226 行 + 新增未跟踪目录 `reports/archive/blender-migration/v4a/`；png/log 被 `.gitignore` 覆盖，txt/md 为可跟踪证据）。未 commit / 未 push。

---

*V4a 为侦察 + before + 提案批；所有 after 改动属 V4b/V4c/V4d，需按本节建议与决策批准后另立工单执行。*

---

## 6. 决策记录（2026-12-25，主 Agent 已确认）

| 问题 | 选择 | 对后续批次的口径 |
|---|---|---|
| 黄昏流星烟带 | **A 保留但大幅减弱** | V4c：`meteor_strength` 峰值 ≈0.45、`storm_mix` ≈0.45、`cloud_cover` 上限 0.85、云洞边缘放宽；先 A/B 0.45 / 0.6 两档再定档。 |
| 夜空补光 | **A 温和档** | V4b：night ambient → 约 (0.26,0.30,0.40) + `nightSkyExposure` 0.15→0.28 + 夜段曝光微升（保持 AUD-702 区间）；B1a/B1b 只取一档，不叠加。 |
| 窗芯分级 | **A 不改 AUD-412** | V4b：只用既有 25 个 Spill 做能量/冷暖/范围分级 + 扩展 `WindowLightRules` 分波次亮灭；窗芯材质身份不动。 |

> 上述三项确认后，V4b 推荐范围 = B1a + B1c + B3a + B3b + B4；V4c = C1；V4d 为每批收尾复核。执行时另立工单，仍守「不新增可见节点 / 批次 / 灯光节点 / 材质槽」与四条红线。
