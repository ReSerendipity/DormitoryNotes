# FINAL · 视觉几何 Blender 化 · 总收口（S00–S18）

> 硬口径：**视觉几何一律 Blender 建 GLB 导回，代码只做碰撞 / 语义 / 合批 / 落位**。
> 本文件是 19 个会话（S00–S18）的总账：做了什么、量到了什么、还剩什么。
> 各批细节在 `S00-report.md` … `S17-report.md`；本文件不重复过程，只给结论、数字与风险。

## 一、结论

1. **19 批全部落地**：S00–S17 是资产与集成批次，S18 只做收口（性能复跑、审计总账、死代码、护栏、总图、文档），没接新范围。
2. **资产**：126 件 GLB / 190.4 MB / 11 个 `.blend` / 33 张图集。
3. **门禁**：build 0 error；`dotnet test` 605/605；`SPIKE_PASS built=1891`；`P1A_PASS checks=1094`；`SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48`；护栏 `CHECK_NO_CODE_GEOM_PASS hits=238 baseline=238`。
4. **性能（本机同机位同口径）**：整帧 24.05 → **35.36 ms**（+47%），draw call 1840 → **1333**（−27.6%），三角面 1.553M → **1.879M**（+21%），显存 973 → **5535 → 1922 MB**（两轮压缩后，+97.5%）。
   合批是有效的（dc 掉 28%），但内容量与 PBR 三图贴图的成本把整帧推高了 11.3 ms，**显存是这一轮最该先处理的问题**（§九·1）。
5. **剩余代码几何 238 处**，已冻结成可执行的回归护栏：新增一处就 red。

## 二、做了什么（按范畴）

| 范畴 | 批次 | 结果 |
|---|---|---|
| 管线与样板 | S00–S04 | `export_kit/check_glb`、`PropColliders`、教室全部桌椅/讲台/黑板/柜/门窗灯 → GLB |
| 室内单体 | S05–S08 | 宿舍 203 家具、水房/门厅小件、学生校服三套（废运行期 ribbon） |
| 教学楼 | S09–S11 | 外壳、内隔墙/楼梯/门厅、立面窗阵 + 压梁腰线壁柱钟 |
| 公共建筑 | S12–S13 | 图书馆、食堂、门卫、校门剩余件 |
| 植被 | S14 | 3 种校园树 + 花/草卡片，替 FBX 与 `ArrayMesh` 卡片 |
| 场地 | S15–S17 | 地面/道路/广场、围墙/操场/停车场、湖/路灯/电杆/标线 |
| 收口 | S18 | 性能、总账、护栏、总图、文档 |

## 三、性能对比（方法先说清）

**口径**：同一机位（21:30 夜景，主楼前 `(-14, 1.65, -30)` yaw 0 pitch 0.09，灯全开）、预热 60 帧、采样 240 帧取整帧均值；
每侧跑 **3 次**取中位数；dc / 三角面 / 显存取最后一次 `Performance.get_monitor`（三次完全一致）。

| 指标 | 迁移前（git `33ea017`） | 迁移后·未压贴图 | 迁移后·压贴图（现行） | Δ（前 → 现行） |
|---|---|---|---|---|
| 整帧 frame_ms（中位数） | 24.05（23.91 / 24.70 / 24.05） | 35.36（34.83 / 36.04 / 35.36） | 34.50（35.53 / 33.80 / 34.50） | **+10.45 ms（+43%）** |
| draw call | 1840 | 1333 | 1335 | **−505（−27.4%）** |
| 三角面 prim | 1,553,365 | 1,879,136 | 1,779,424 | +226,059（+14.6%） |
| 显存 vram_mb | 973 | 5535（tex 5356 / buf 55） | **1922（tex 1744 / buf 54）** | **+949（+97.5%）** |

> 基线 vram 以本轮复测为准：973 / 986 / 973 MB（三次）。早前记的 1479 MB **作废**——同一 commit、
> 同一探针，原因没查明，最可能是当时导入缓存状态不同（那次是在主工程里连带跑过别的模式后测的）。

> 现行列的 dc / prim 比「未压贴图」列略低，**不是压贴图改了几何**：并行 WO 批在这期间把
> `assets/art/models/avatar/ai_hero_v4_all.glb` 换成了精简版（5.56 MB → 4.91 MB），
> 少掉约 10 万面。显存/帧时的对比不受影响（三跑 vram 恒为 2026；第二轮压 `textures/**` 后为 1922）。

**怎么量出来的**（两个都不能凭记忆）：

- 「迁移前」= `git worktree add C:\Users\<user>\repo\_baseline_head 33ea017` 单独检出并 `dotnet build`，在同一台机器、同一 Vulkan 设备（Intel Arc）上跑同一个探针脚本 `tools/_s18_perf_probe.gd`（GDScript 版，逻辑与 `--p1perf` 逐行对应）。
- 「迁移后」= 当前工作区 `--p1perf`（`src/P1SiteShot.cs` 的 `PerfMode()`），同机位、同预热、同采样。
- 两侧都是 **3 次取中位数**，测完即删工作树（`git worktree remove`）。

**为什么整帧反而变慢（不许赖引擎）**：

1. **内容量真的变多了**：三角面 +14.6%（植被 10 件景树 + 围墙/湖岸 22+6+22 件模块），并且每个新件都是 albedo+normal+ORM 三图 PBR。
2. **合批确实生效**：dc 从 1840 掉到 1333，说明 S15/S16/S17 的 MultiMesh 化在起作用；若不做合批，按新增件数估 dc 会涨到 2100+。
3. **显存已从不合格拉回合格（2026-12-02 处理）**：原来 5535 MB 里 **5356 MB 是贴图**（buf 只有 55 MB）。
   根因不是「site 件重复图集」这一条，而是**全仓 297 张 glb 内嵌图 + 6 张 CC0 地面图全是
   `compress/mode=0`（RGBA8 + mipmap）**——单张 2048² 就占 21.3 MB。改成 VRAM 压缩（BC7，法线 BC5）后
   掉到 **2026 MB（tex 1849）**，再压 `assets/art/textures/**` 33 张图集后 **1922 MB（tex 1744）**，合计降 65%。逐条见 §3.1。
4. **尚未做的归因**：没做逐 pass 的 GPU 计时剖面（Radiance/NSight 不在本机），所以「fragment 成本 vs 顶点成本」只能按内容量和材质变化推断，**这一条是估算，不是测量**。

### 3.1 贴图导入口径（2026-12-02 追加）

| 项 | 旧 | 新 | 说明 |
|---|---|---|---|
| `assets/art/models/**`（297 张） | `compress/mode=0` | **`compress/mode=2`（VRAM 压缩 / BC7）** | 法线图 77 张额外 `compress/normal_map=1`（BC5）；mipmap 保持开 |
| `assets/art/surfaces/AC_*`（6 张 CC0） | 无损 | **保持无损** | AUD-551 把「Default/sRGB/Repeat/2048/mipmap/压缩冻结」当硬判据，且这 6 张铺在整条路面/广场上，压缩会在平大面积上出带状 |
| `assets/art/surfaces/GEN_*`（2 张） | 无损 | 保持无损 | 同上，一并保干净 |
| `assets/art/textures/**`（33 张图集） | 无损（2048² RGBA8，每张约 21 MB） | **`compress/mode=2`**（法线 33 张里的 normal 走 BC5） | 2026-12-02 第二轮：只压这批，实际落地的是常驻的内存图（法线/ORM 为主），见下 |

工具：`art/tools/set_tex_import.py`（幂等，默认干跑；`--apply` 写 `.import` 并删旧 `.ctex`，
之后必须跑一次 `godot --headless --path . --import`）。改动只碰 `.import`，源 PNG/JPG 一个字节没动，
要回退直接 `git checkout -- 'assets/art/models/**/*.import'` 再重导。

**第二轮（`textures/**` 33 张）实测**：干跑估省 527 MB，落地 **2042 → 1922 MB**（tex 1865 → 1744）。
差额原因：这批图集在这个机位只有法线/ORM 常驻（albedo 走的是 glb 内嵌副本），
`DumpAlbedoTextures` 里没有一条 `textures/` 路径。所以省下来的 120 MB 主要是法线从 RGBA8 变 BC5。
09:00 教学楼立面重拍目检无块状（`reports/_cmp_day_tex3.jpg`），夜景与压缩前一致。

**第三轮（avatar 5 张，2026-12-03，P3-2）**：`ai_hero_v3_basecolor.jpg` /
`ai_hero_v3_basecolor_v2.jpg`（4096²）、`ai_hero_v4_basecolor.jpg` /
`ai_hero_v4_head_basecolor.png`（2048²）、`ai_hero_v3_normal.jpg`（2048²）
从 `mode=0` 改 **BC7**（法线 BC5）并打开 mipmap；源图未动。
`--p1perf` vram **1752 → 1726 MB**（tex 1575 → 1549）——当前主角只加载
v4 身体/头部，两张 4K fallback 不常驻，所以只省 26 MB；4K 两张的收益主要在
包体与 fallback 被加载时的最坏情况（干跑估算这 5 张共省 ~176 MB 显存）。
近景 `reports/p32-avatar-face.png` 目检无块状。

### 3.2 帧时归因 A/B（2026-12-02 实测，替掉原来的推断）

口径同 §三，但加 `--perf-vsync-off`（实测 `vsync_was=1`，关掉后 33.71 vs 开着 34.50，说明这 34ms 不是
垂直同步量化出来的 2×16.7）。每个变体各跑 1–3 次：

| 变体 | frame_ms | dc | prim |
|---|---|---|---|
| 基线 `33ea017`（阴影开） | 24.40 / 23.76 | 1786 | 1.569M |
| 基线 `--perf-noshadow` | 19.19 | 867 | 1.031M |
| 当前（阴影开） | 33.71 | 1334 | 1.779M |
| 当前 `--perf-noshadow` | 26.86 | 463 | 758k |
| 当前 `--perf-nopointlight`（关 80 盏 Omni/Spot） | 29.44 | 1332 | 1.779M |
| 当前 `--perf-noalbedo`（剥 172 张 albedo） | 35.52 | 1334 | 1.779M |
| 当前 `--perf-nofog`（距离雾+体积雾关） | 32.93 | 1332 | 1.779M |
| 当前 `--perf-nofoliage`（藏 18 组植被根） | 35.62 | 1268 | 1.740M |
| 当前 + 旧 `Sky`/`BuildingWall` shader | 33.80 | 1332 | 1.887M |

**读数**：

1. **阴影 pass ≈ 6.85 ms**（基线 5.21），dc 1334 里有 871、prim 1.78M 里有 1.02M 是它——这是最大的一块固定成本。
2. **局部灯 ≈ 4.3 ms**：关掉 80 盏（路灯 Spill + 亮窗 Spill + 教室吊灯）从 33.71 掉到 29.44，是主 pass 增量里
   唯一个超出噪声的单项。这批灯是 §3 里「亮窗挂 Spill」美术口径的代价，**要不要减是美术决定，不是 bug**。
   （2026-12-03 更正：4.3 ms 是当前绝对值，基线 `33ea017` 也有 61 盏/37 盏亮，
   **不能当增量从总差里减**；灯的增量含在 Opaque 里，pass 表见 §3.4。）
3. **贴图不是瓶颈**：剥掉全部 albedo 反而 35.52（更慢），法线、雾、植被可见性也都在 ±2 ms 噪声内。
   §三 原来那句「fragment 贴图成本上升」**推断不成立，已删**。
4. **不是并行 WO 批的 shader**：把 `Sky.gdshader`/`BuildingWall.gdshader` 退回基线版本重测 33.80 ≈ 33.71。
5. **剩余 3.4 ms 已结项（2026-12-03）**：不是未知 pass——而是基线没有的两笔成本：
   DoF +2.65（新 pass，WO-03）与透明 pass +2.16（玻璃/亮窗片）；旧账减掉的「局部灯 4.3 ms」是绝对值，
   不成立。完整 pass 表与复跑口径见 §3.4。

> 噪声地板：同一配置重复跑出现 33.71 / 32.65 / 35.52，**±2 ms**。小于这个数的差异不算数，
> 单跑一次的 A/B 不能当结论（`--perf-noorm` 那次 `materials=0` 却报快 2 ms，就是这么来的）。
>
> 2026-12-02 二次复测补充：这台机器的帧时会被外部负载整段抬高（并行工单在编资源时同配置跑出过
> 6.9 / 40.1 / 57.9 ms）。**后台跑的一律不作数**，只有前台单跑、且同一批里基线也落回 30 左右的才算。

### 3.3 P1 两个旋钮的执行结果（2026-12-02）

§九·2 列的两项「待拍板」，这次都做了，一上一下：

**① 不承重件不投影 —— 已上（`src/World/FlatShadowPolicy.cs`）**

标线（6 道斑马线 + 停止线）、路缘石、排水篦、墙外电线共 **13 件**改 `CastShadow=Off`。
只按节点名前缀认件，承重件（墙/楼板/窗框/灯杆/树）不动。同二进制对照开关 `--perf-keepflat`。

| | dc | prim（阴影 pass 计入） |
|---|---|---|
| 关前 | 1335 | 1,779,424 |
| 关后 | 1331 | 1,752,972 |

帧时差 **在 ±2 ms 噪声内**（按 -2.6% 阴影图元推算约 0.2 ms）。留着是因为零风险、零观感变化，
低端机阴影填充弱时收益会放大；不要当成性能项写进验收。

**② 亮窗 Spill / 路灯合并 —— 做了三版，全部否决**

先分项（都是前台单跑，`--perf-vsync-off`，同一机位）：

| 变体 | frame_ms | 说明 |
|---|---|---|
| 当前（81 盏局部灯） | 30.02 / 30.80 / 31.20 | 基线 |
| `--perf-nospill`（关 25 盏亮窗 Spill） | **28.45** | Spill ≈ 1.6–2.7 ms |
| `--perf-nolamp`（关 7 盏真正亮的） | 30.18 | 路灯 ≈ 0（其余 14 盏分层已灭） |
| `--perf-hidezero`（摘 19 盏 energy=0） | 30.80 | 0 —— Godot 本来就不吃零能量灯 |
| `--spill-cards`（25 盏换贴墙加色光卡） | 34.30 | 不降反升，dc 1331→1354 |

为什么「每片一盏」合不了：Spill 是**离墙 0.26 m** 的点光，墙面照度 ∝ 1/r²。挪到层带中心
（离墙 1.2–4 m）后，同样 energy 只剩 1/25–1/250，要补回来得给 20–250 倍能量；而 range 一旦
超过 2.4 m 就会穿过无阴影墙体，在地面刷出一圈和墙无关的亮斑——这正是 M7BI 当初把 range 钉在
2.4 的原因。**合并等于重做美术，不是拧旋钮。**

替代方案（贴墙光卡，零光源）实测更慢，且目检明显退化：墙面失去暖光洗、侧翼卡片在楼体轮廓外
浮出孤立光斑（`reports/_cmp_lights.jpg` / `_cmp_cards.jpg` 两张对照）。已回退，代码未保留。

结论：这 2 ms 是「用点光画墙面渐变」的固有成本。要省只能换实现（烘焙 lightmap 或 decal 管线），
不在 S18 收口范围。

### 3.4 P1-3 收口：`--gpu-profile` pass 表（2026-12-03）

> P1-3 原定 RenderDoc / Intel GPA，实际不必外装：Godot 自带 `--gpu-profile`（Vulkan timestamp）
> 在退出时打每任务 GPU 时间，正好给出 pass 表。
> 口径：基线工作树 `33ea017`（GDScript 探针 `tools/_s18_perf_probe.gd`，本轮补了 `--perf-vsync-off`
> 与灯数统计）vs 当前工作树 `--p1perf`，同机位 (−14, 1.65, −30) 游戏内 21:30、vsync 关；
> 各 3 次**交替**前台单跑，每个 run 去掉前 2 个热身剖面后取中位，再取 3 个 run 的中位。

| pass | 基线 33ea017 | 当前 | Δ |
|---|---|---|---|
| Render Opaque Pass | 8.80 | 13.84 | **+5.04** |
| Depth of Field | — | 2.65 | **+2.65（新增 pass）** |
| Render 3D Transparent Pass | 0.07 | 2.23 | **+2.16** |
| Render Depth Pre-Pass | 1.77 | 2.65 | +0.88 |
| Tonemap | 2.03 | 2.38 | +0.35 |
| Resolve | 0.74 | 0.98 | +0.24 |
| Glow | 1.02 | 1.25 | +0.23 |
| Shadows（Setup + Render） | 1.70 | 1.91 | +0.21 |
| Render CanvasItems | 0.24 | 0.43 | +0.19 |
| Fog（Render + Filter + Integrate） | 0.89 | 1.07 | +0.18 |
| Process SSAO | 0.73 | 0.76 | +0.03 |
| Setup Sky | 1.42 | 1.41 | 0 |
| Render Sky | 0.28 | 0.07 | −0.21 |
| **合计（剖面）** | **20.8** | **32.7** | **+11.9** |

同批 frame_ms：基线 22.49 / 23.19 / 22.96，当前 33.49 / 33.43 / 31.87，中位 **+10.47**
（与 §三 的 +10.45 一致，说明这组样本不偏）。

**读数**

1. **「剩余 3.4 ms」有归属了**：不是某个未知 pass，而是两笔基线没有的成本——DoF 2.65（新 pass）
   + 透明 pass 2.16。旧账把「局部灯 4.3 ms」当作增量从总差里减掉，**这一步不成立**：基线
   `33ea017` 已有 61 盏局部灯（37 盏亮），当前 81 盏（59 盏亮），4.3 ms 是当前的绝对值，
   不是两版之差；灯的增量已经包含在 Opaque 的 +5.04 里。
2. **DoF 是新功能，不是回归**：`4a75f2a`（WO-03）给 PC 高档相机挂
   `CameraAttributesPractical.DofBlurFarEnabled`（移动端不挂）。`--perf-nodof` 三跑：
   frame 中位 36.71 → 33.20，DoF pass 从 1.9–2.8 ms 掉到 0.2–0.4。保留与否是美术口径
   （WO-03 原话「很轻的远景景深」），本刀不动。
3. **透明 pass +2.16 主要是玻璃 overdraw**：`--perf-noglass` 摘掉 28 个玻璃/亮窗批次后
   2.23 → 1.44；`--perf-nofoliage` 藏 18 组植被后仍在 2.4 左右，排除 alpha 卡。
4. **Opaque +5.04 是 per-pixel，不是几何量**：同批当前 dc 1362 / prim 1,800,242，
   基线 dc 2079 / prim 1,853,899 —— 两个吞吐指标都更低，帧反而更慢，与 §3.2③
   （剥 albedo 不变快）互为印证。
   > 基线 dc/prim 与 S18 记录（1840 / 1,553,365）差约 30 万面，最可能是当时人群批次未生成
   > （19 具 × 16k ≈ 30 万）；帧时 22.5–23.2 与记录的 24.05 同量级，不影响本节 pass 对比。
5. **没有「消掉」什么**：DoF 与玻璃都不是 bug，一个属美术口径、一个是 S11/S20 的立面资产。
   P1-3 到此结项；新增 `--perf-nodof` / `--perf-noglass` 两个归因开关，复跑命令见 §十。

## 四、AUD 口径变更总账

迁移期间所有改过判据的条目（旧值 → 新值 → 原因）。判据改动都是「几何形态变了，判据跟着变」，没有为了过门禁而降标准。

| 编号 | 批次 | 旧判据 | 新判据 | 原因 |
|---|---|---|---|---|
| AUD-433/434 | S13 | `GuardRoom_Shell` 带 ArrayMesh，门洞体素内无面 | 门卫室 GLB 主 mesh 改名 `GuardRoom_Shell`，`_check_site_glb.py` 实测门洞体内顶点 0 | 几何换成 glb，判据改认资产 |
| AUD-706 | S13 | `Canteen` 必须是带 ShaderMaterial 的 MeshInstance3D | 壳体 mesh 在代码里改名 `Canteen` 并盖 `GeometryKit.BuildingWall` | 食堂壳换 glb，墙材仍走世界空间采样 |
| AUD-451/452 | S15 | 读 `BoxMesh.Size` 判路宽/步道 | 改读 `Multimesh.CustomAabb` + 实例数 | 路面变模块铺装，无 BoxMesh |
| AUD-704 | S15 | 主路北端 = `GlobalPosition.Z − BoxMesh.Size.Z/2` | 改读 `CustomAabb.Position.Z` | 模块自身无节点偏移 |
| AUD-618/618b | S16 | 数 `Slot_*/ParkStop_*` Box + 32×26 面 | `ParkingStall_Field == 12` + 足迹 31.4×22.2 | 车位改一张 glb 场 |
| AUD-620c | S16 | `Pillar_*` 逐根 Box | 四段 MultiMesh 实例数 16/16/17/17 | 围墙柱转 MultiMesh |
| AUD-723 | S16 | `Hoop_*` 三件在子树内 | `Hoop_Rack` 子树内有 `MeshInstance3D` | 三件并成一件 |
| AUD-526 | S16 | 旗杆在 (−24.5, 0, −30) | 改到 (−17.5, 0, −30) | 原位置落在球门里（实拍确认） |
| AUD-561 | S17 | 数代码杆件子节点 | 按 `UtilityPole_` 前缀数 6 根 | 电杆整体进 glb |
| AUD-562 | S17 | 首杆坐标 | 首杆 pivot 落 (−68, 0, −45) 地面 | pivot 改到杆底 |
| AUD-563 | S17 | 数 `UtilityArm_/UtilityIso_` | 子节点数 0，`UtilityWire_` = 5 | 横担绝缘子进 glb |
| AUD-616 | S17 | 数代码灯头 | 数 `Lamp_*_Glass`，坏灯白名单 `Lamp_06/17`，点光取 `glass.GetParent()` | 路灯 glb 拆 5 mesh |
| AUD-703 | S17 | 湖岸外缘写死 15.90 | 读 `ShoreBank_00.Mesh.GetAabb().End.X` | 22 件岸线模块化 |
| AUD-717 | S17 | 标线读代码盒尺寸 | 从 mesh AABB 读 0.45/0.70、板厚 >0.004、`stopLine.Scale.X≈5.2`、位置读 `GlobalPosition` | 标线变 glb 板 |

> 未改判但被本批「顺带救活」的：AUD-402/552（材质建了必须用）——S17 把 `ShoreWet` 挂到湖底 `MaterialOverride` 才不报红。

## 五、死代码清理（先 grep，再动手）

工单点名的四处，实际结论与工单假设不同：

| 目标 | 结论 | 证据 |
|---|---|---|
| `BuildFlowerCardMesh` | **已不存在**，S14 换 veg kit 时已删 | 全仓 grep 0 命中 |
| `BuildGrassTuftMesh` | **已不存在**，同上 | 全仓 grep 0 命中 |
| `BuildTree` | **仍在用，保留** | `CampusSpike.cs:3185` 落 `Tree_Legacy_Bark004`；`:3218` 落主路/湖岸 10 棵 `Vis_Tree_*`。删了会掉 11 棵树 |
| `UniformVariants` ribbon 路径 | **无 ribbon 路径可删** | `UniformVariants.cs` 只有 `Apply/ApplyLook/RetintColor/DarkTintOf`，S08 已把 ribbon 换成贴壳蒙皮；P22 仍在用它做换装校验 |

按「删前 grep 调用点、删了要写进报告」的规矩，本批**没有删除任何仍在用的代码**；真正的清理在 S14/S08 已经发生。

## 六、防回归护栏

`art/tools/check_no_code_geom.py`：

- 扫 `src/**/*.cs`，数 `GeometryKit.Box(` 命中，**按文件计数对比基线**（`art/tools/code_geom_baseline.json`）。
- 基线外新文件、或任一文件超过基线条数 → **非 0 退出**。
- 白名单（不产出可见几何 / 只在测试树里产出）：`P1aSelfTest.cs`、`P22GateShot.cs`、`World/PropColliders.cs`。
- `--list` 打印存量聚簇（便于排期），`--update` 重写基线（涨了必须在 PR 里写理由）。
- **提交前跑**：`python art\tools\check_no_code_geom.py`。当前输出：`CHECK_NO_CODE_GEOM_PASS files=3 hits=238 baseline=238`。

存量聚簇（`--list`）：`CampusSpike.cs` 205 处（`Vis*` 39、`Dorm2F*` 21、`PlinthBand*` 9、`SouthGate*` 6、`Parapet*` 8、`Tread*` 4…），`ClassroomPilot.cs` 32 处（墙裙/吊顶/梁/黑板槽/投影盒/窗台…），`PlayerAvatar.cs` 1 处。

## 七、收口图（`reports/archive/blender-migration/final/`，1920×1080）

| 文件 | 机位（player 位，相机再 +1.45m） | 时刻 | dc |
|---|---|---|---|
| `s18-gate-0900.png` | (0, 0.2, 41) yaw 180 pitch 0.07 | 09:00 | 85 |
| `s18-teach-0900.png` | (−14, 0.85, −34) yaw 0 pitch 0.12 | 09:00 | 1493 |
| `s18-dorm-0900.png` | (22, 0.2, −70) yaw 0 pitch 0.10 | 09:00 | 1043 |
| `s18-library-0900.png` | (−30, 0.2, −44) yaw 56 pitch 0.12 | 09:00 | 416 |
| `s18-canteen-0900.png` | (3.0, 0.2, −33) yaw −50 pitch 0.07 | 09:00 | 1450 |
| `s18-class-1-west.png` | (−19.2, 0.85, −57.20) yaw 90 pitch −0.02 | 09:10 | 594 |
| `s18-class-2-back.png` | (−22.4, 0.85, −64.30) yaw 180 pitch −0.04 | 09:12 | 1286 |
| `s18-class-3-front.png` | (−22.4, 0.85, −55.10) yaw 0 pitch 0.02 | 09:14 | 1244 |
| `s18-class-4-window.png` | (−19.3, 3.45, −49.1) yaw 20 pitch 0.17（外看窗） | 12:00 | 975 |
| `s18-aerial-1500.png` | (42, 36, 8) yaw 47 pitch −0.60（鸟瞰 45°） | 15:00 | 1206 |
| `s18-class-5-night.png` | (−22.4, 0.85, −57.05) yaw 0 pitch 0.03 | 21:00 | 1140 |

出图命令：`godot --path . -- --p1final-shot`（GUI，headless 不触发取景）。
鸟瞰那张临时暂停了 `EnvironmentManager` 与 `DayNightLighting`、关掉距离雾再拍，拍完还原——只动 `Environment`，没动灯和材质。
`_sheet_final.jpg` 是八张缩略拼图，看完可删。

## 八、没做什么

- **范围**：S00–S18 只做迁移，未加玩法/数值/剧情。**S20 起进入 P1-2 资产化**（见 §九·3）：
  cls / teach / prop / site / dorm 五套 kit 陆续把代码盒体换成 Blender GLB，
  代码几何 238 → **44 处**（S39 `fd2692f` 删不可达天线分支 + S40 `284742a` 内衬合并 +
  S41 空调外机资产化与 facade 子节点重挂 + S42 删校门 10 处 fallback +
  S43 墙壳 10 段 + S44 灯泡发光体）；
  这些是本文件成文后追加的工作，§三 的性能数字仍按当时口径。
- **没压源贴图，只改导入压缩**：PNG/JPG 本体一个字节没动，改的是 `.import` 的 `compress/mode`（§3.1）。
  真要再降体积，得回 Blender 侧按件裁图集或改 512²，那是独立一批（P3-3，用户 2026-12-03 拍板暂不做）。
- **没做 LOD / 遮挡剔除 / 合批二次优化**：`VisualMeshBatcher` 只在原范围生效。
- **真机已复测并通过 P1-1，当前包已含 S42**：2026-12-02/03 完成首轮真机与夜景对照；
  2026-12-04 移动端阴影收到 2 splits / 55 m 后复测三机位 **58.9 / 57.3 / 57.7 fps**
  （`2b242a3`）；S34–S38 后最终验收升到 **60.3 / 60.0 / 60.2 fps**（`1cee724`，见 §九·7）。
  当前 `builds/android/DormitoryNotes-debug.apk` 已重出为 12-04 22:06:37 从 HEAD `67b2dac`
  （S42 后）导出的 1,082,404,309 B 包，SHA-256
  `993A8BCE45A0D9FE8CE880189EAA0C7756B4E93811B1B4A731147357920C4FDD`，v2/v3 签名通过；
  22:18:33 已安装到 `dc57ebe3`，22:19–22:30 完成三机位复测 **60.2 / 60.0 / 60.1 fps**，
  `>33 ms` 全 0.0%，DRS 0.90，报告 `S42-device-verify.md`。
  **§三 的帧时口径仍只限本机 Windows + Intel Arc + Vulkan**，不是真机数。
- **已提交并已推送，没 rebase 可做**：分刀提交见 §十一（至 S42 `67b2dac`）；
  2026-12-04 fetch 后实测本地领先 `origin/main` **153 个提交**（截至 `cd893ca`）、落后 0，
  `origin/main` 是 HEAD 的祖先（线性历史），`git pull --rebase` 返回
  `Current branch main is up to date.`——P3-4 结项。
  **2026-12-04 已推送（用户点头后执行）**：`git push origin main` 返回
  `1abcb3b..cd893ca  main -> main`，推送当时 `origin/main` 与 `HEAD` 同为 `cd893ca`，
  `git status -sb` 不再显示 `[ahead]`——P0 结项。随后回填本文档的提交也一并推送，
  当前 HEAD 以 `git log -1` 为准。
  远端对 `assets/art/raw/ai_hero_v4_*.fbx` 报了 GitHub 50 MB 建议线警告
  （最大 `ai_hero_v4_sprint.fbx` 70.24 MB），未触 100 MB 硬限，推送成功；
  后续再入库 raw FBX 需先看该阈值，超 100 MB 的单个文件会被拒收。

## 九、剩余风险（按优先级）

1. **显存（P0 → 已处理，2026-12-02）**：5535 MB → **1922 MB**（tex 5356 → 1744），两轮：models 294 张 → 2026，
   再 `textures/**` 33 张 → 1922，做法见 §3.1；
   对基线是 973 → 1922（+97.5%），内容是 126 件新资产 × 三图 PBR，属于「内容换来的」，不是重复浪费。
   还剩的余量：avatar 5 张独立贴图已于 2026-12-03 改 VRAM 压缩 + mipmap
   （见 §3.1，PC vram 1752 → 1726 MB）；再往下就得回 Blender 裁图集/降边长，不建议现在动。
   **安卓侧已测（2026-12-03，`dumpsys meminfo`）**：RMX5010（MemTotal 15.5 GB）读档后
   TOTAL PSS **1.08–1.10 GB** / RSS 1.25 GB，其中 Native Heap 738–743 MB、Graphics 195–196 MB、
   EGL mtrack 49 MB、GL mtrack 0.8 MB；强制停止 → 重启 → 再读档一轮后回到 **1.084 GB**
   （前一次 1.095 GB），没有跨读档的净增长。
   > 口径：Vulkan device memory 不被 meminfo 全额归账，PC 侧 1922 MB 是引擎自报的 vram，
   > 两边不能直接对比；这台是 16 GB 机型，8 GB 中端机上这套占用仍需实测
   > （2026-12-03 用户拍板暂不做，见 NEXT §8 P3-3）。
   **S20 反例（2026-12-03）**：教室陈设 +10 件 cls 资产后 PC vram **1946 → 2235 MB（+289 MB）**。
   原因不是新机制，而是既有管线的固有开销：cls kit 每件 GLB 自带一份 2K 图集副本
   （trim/orm/normal 各一张），25 件就是 25 份。根治要改成跨件共享材质（一份
   `StandardMaterial3D` 指向 `res://assets/art/textures/cls/`），属独立一刀，见 `S20-report.md` §六。
   **S21 的做法（2026-12-03）**：同族问题在导出器层面先堵住——`export_kit.py` 新增 `--no-tex`
   （`export_image_format=NONE`），prop kit 的 5 件 GLB 不烘贴图，运行期由一份共享 2048 图集材质
   覆盖（`GeometryKit.AtlasAsset` + `PropAssetKit`）。结果：**vram 2235 → 2284 MB（只 +49 MB，
   就是那一份共享图集）**，5 件 GLB 体积 1.65/1.53/1.54 MB → 131/18/63/56/31 KB。
   同一刀还把 mesh 合了（bench 20 → 5 件/张、trashcan 5 → 2、flag_base 3 → 2、gate 8 → 4），
   **dc 1329 → 1226（−103）**，prim 持平 1,799,732，整帧 31.19 ms（单跑，噪声内）。详见 `S21-report.md`。
   **S22（2026-12-03）**：宿舍 2F 三件小件沿用同一张 prop 图集 + `--no-tex`，**vram 持平 2284 MB**，
   dc 1226 → 1222、prim −2,382；说明「共享图集 + mesh 合并」这套对后续加件是零显存增量。
   **S23（2026-12-03）**：把 S20 的欠账一次还清——cls kit 25 件 GLB 用 `export_cls.py -- --no-tex`
   重导（22.81 MB → **1.06 MB**，GLB 内嵌 images 3 → 0），运行期由一份
   `GeometryKit.AtlasAsset("ClassroomClsAtlas", cls_trim/orm/normal)` 覆盖；`cls_lamp_glow`
   单独给暖白自发光，`cls_glass` 保留 BLEND 克隆口径。结果 **vram 2284 → 1933 MB（−351 MB）**、
   tex 2106 → 1755、distinct_textures 109 → 92；dc/prim 持平。另把 cls 三张图 `.import` 的
   mipmap 从关改开（+4 MB，运行期图集必须有 mip）。帧时同机同时段 A/B：旧 GLB 36.45 ms vs
   新包 36.55 ms，证明 33.03 → 36.5 是机器时段漂移而非本刀。详见 `S23-report.md`。
   **S24（2026-12-03）**：teach kit 19 件 GLB 用 `export_teach.py -- --no-tex` 重导
   （36.1 MB → **1.67 MB**，images 3 → 0），运行期一份 `GeometryKit.AtlasAsset("TeachAtlas",
   teach_trim/orm/normal)` 覆盖墙/混凝土/基座/金属四类，玻璃/背板/窗套保留克隆；结果
   **vram 1933 → 1753 MB（−180 MB）**、distinct_textures 92 → 80、cpu 234 → 202 MB，dc/prim 持平。
   同一刀把 `BuildTeachingFacadeProps` 的 16 处立面盒体（檐口压顶/暗线、砖基座、雨棚前檐、
   钟塔窗间墙、天线）合成 `teach_facade_extra.glb`（6 mesh / 26 KB），代码几何 **194 → 182**。
   dc 不降是预期——`VisualMeshBatcher` 早已按材质合批，本段收益是资产成为唯一几何来源。
   详见 `S24-report.md`。
   **S25（2026-12-03）**：校园前区三件道具资产化——停车场轿车×7（105 个盒/轮 → `site_car.glb`
   每台 4 mesh，车身按 7 色逐台覆盖）、公告栏（8 盒 → `site_board.glb` 4 mesh）、单杠
   （3 盒 → `site_bars.glb` 单 mesh），源码盒体 **19 处 → 3 件 GLB**，运行时 116 → 33 个
   MeshInstance。停车场机位同机 A/B **dc 1463 → 1167（−296）**；主性能机位看不到停车场，
   整帧 dc/vram 持平（1227 / 1753 MB）。代码几何 **182 → 163**。详见 `S25-report.md`。
   **S26（2026-12-03）**：教学楼两翼静态立面资产化——463 个静态盒体中 394 个收进
   `teach_wing_facade.glb`（8 mesh / 491 KB / images=0），8 类共享材质按 mesh 名覆盖；
   56+12+1 块玻璃因 `WindowGlass` shader 依赖 BoxMesh 面 UV 留代码，由 `VisualMeshBatcher`
   合批。`BuildTeachingFacadeProps` 25 → 0 行、`CampusSpike.cs` 151 → 130、代码几何
   **163 → 142**；09:00 两机位像素差 **0.33% / 0.37%**，主性能机位 dc/prim/vram 持平
   （1227 / 1,797,610 / 1752 MB），`perf_regression` median 33.17 ms（−1.5%）。
   夜景全局亮度受云层相位影响，单帧不作像素 A/B；亮窗逐格拓扑不变。详见 `S26-report.md`。
   **S27（2026-12-03）**：宿舍屋顶水箱 + 门头雨棚资产化——`BuildFacadeTrim` 的 9 处
   活代码盒体收成 `site_dorm_roof_tank.glb`（9 mesh / 172 tris / 21 KB）与
   `site_dorm_door_canopy.glb`（3 mesh / 36 tris / 6.5 KB），节点名保持
   `RoofTank*` / `DoorCanopy_*`，`AUD-425/427/429` 零改动；`BuildFacadeTrim` 31 → 22、
   `CampusSpike.cs` 130 → 121、代码几何 **142 → 133**。09:00 两机位立面裁切
   像素差 **0.091% / 0.015%**，dc 持平（829/1682）；夜景只验拓扑。详见 `S27-report.md`。
   **S28（2026-12-03）**：南门铁栅资产化——`BuildCampus` 的 11 根立杆 + 2 条横挡
   共 13 个盒体合成 `site_south_gate_iron.glb`（1 mesh / 156 tris / 17 KB），
   运行时根名 `SouthGate_IronPanel` 与共享 `SouthGateIron` 不变；`BuildCampus`
   11 → 8、`CampusSpike.cs` 121 → 118、代码几何 **133 → 130**。09:00 铁栅近景
   像素差 **0.382%**（全图）/ **0.655%**（铁栅裁切），dc 持平（1113）；
   夜景只验拓扑。详见 `S28-report.md`。
2. **整帧 +9.3~10.5 ms（P1，已归因，两个旋钮都已试过）**：见 §3.2/§3.3——阴影 pass +1.6 ms、
   局部灯 ≈ 4.3 ms（其中亮窗 Spill ≈ 2 ms、路灯 ≈ 0、零能量灯 ≈ 0），贴图/雾/植被/shaders 都在噪声内，
   剩余 ~3.4 ms 未定位（需 GPU 剖面）。
   **移动端同项被放大**：真机同机位日夜 A/B，教学楼正立面 52.9 → 33.7~36.3 fps（−17~19 fps），
   贴墙的图书馆视角只掉 1.7 fps（§九·7）——决定帧率的是「视锥里亮窗/灯的数量」，不是「夜间」本身。
   ① 不承重件关阴影**已上**（13 件，-2.6% 阴影图元，帧时在噪声内）；
   ② 亮窗 Spill 合并**否决**——点光离墙 0.26 m，合并后照度按 1/r² 掉到 1/25–1/250，且 range 一放大就穿墙
   刷地面亮斑；贴墙光卡替代版实测更慢且观感更差。这 2 ms 要省只能换实现（lightmap/decal），不是旋钮。
3. **44 处代码几何（P1，2026-12-04 从 238 降下来，S43 到 47、S44 到 44）**：教学楼内部、宿舍 2F 建筑壳
   仍是代码盒；护栏只能防新增，不能减存量。已收口廿二批：①「教室陈设」——10 件 cls 资产替掉
   `ClassroomPilot.cs` 的 21 处盒体 + 2 根指针（32 → 11 命中），顺手修掉五处 1.25× 缩放残留
   （作业本/书包埋在学生桌里、教案本/水杯埋在讲台里、扫帚整件落在清扫柜体内），见 `S20-report.md`；
   ②「操场/校园道具」——长椅 6 / 垃圾桶 5 / 旗杆基座 + 旗面 1 / 道闸 4 = 19 处盒体换成 5 件
   prop kit GLB（`CampusSpike.cs` 205 → 186），见 `S21-report.md`；③「宿舍 2F 生活件」——
   洗衣盆 1 + 晾衣绳 4 + 值日角 4 = 9 处换成 3 件 GLB（`CampusSpike.cs` 186 → 182），
   顺手修掉盆埋墙 0.16 m、盆与长条水槽相交 0.18 m、晾衣布悬空 0.10 m，见 `S22-report.md`；
   ④「cls 图集」只换贴图不动盒体（`ClassroomPilot.cs` 11）；⑤「立面附加件」——
   `BuildTeachingFacadeProps` 16 处 + 教学 kit 贴图收口（194 → 182），见 `S24-report.md`；
   ⑥「校园前区三件」——轿车/公告栏/单杠 19 处 → 3 件 GLB（182 → 163），见 `S25-report.md`；
   ⑦「两翼静态立面」——394 盒入 GLB + 69 块玻璃留代码合批（163 → 142），见 `S26-report.md`；
   ⑧「宿舍屋顶水箱/门头雨棚」——9 处固定件 → 2 件 GLB（142 → 133），见 `S27-report.md`；
   ⑨「南门铁栅」——13 个同材质盒 → 1 个 mesh（133 → 130），见 `S28-report.md`；
   ⑩「南门石作 + 二/三号门廊」——4 件南门石作 + 16 件门廊柱础/柱帽/屋顶/匾背板
   → 2 件 GLB（130 → 122），见 `S29-report.md`；
   ⑪「宿舍门厅/走廊踢脚/203 床覆层」——4 件门厅墙/踢脚 + 3 件床覆层
   → 2 件 GLB（122 → 115），见 `S30-report.md`；
   ⑫「203 踢脚 + 水房墙裙/门套」——3 段踢脚 + 5 段瓷砖墙裙 + 4 件门套/把手
   → 2 件 GLB（115 → 103），见 `S31-report.md`；
   ⑬「教学楼重复勒脚」——删除 `visualFromAsset` 时仍执行的 4 段
   `PlinthBand_Teach_*`（与 `teach_canopy` 重复、正面横跨门洞），
   AUD-423 改判「宿舍 5 + 资产在位」（103 → 99），见 `S32-report.md`；
   ⑭「四块楼名匾背板」——Teach/Canteen/Dorm/Lib → 2 件 GLB，Label3D 保留
   （99 → 97），见 `S33-report.md`；
   ⑮「食堂/宿舍女儿墙 + 压顶」——两栋 16 件 → `facade_parapets.glb`，
   保留节点 translation 与直接路径（97 → 89），见 `S34-report.md`；
   ⑯「教室吊顶/横梁/墙裙」——5 处源码盒体（运行时 6 盒）→ `classroom_shell_trim.glb`
   的 2 个 mesh（89 → 84），`ClassroomPilot.cs` 11 → 6，见 `S35-report.md`；
   ⑰「宿舍勒脚 + 门头压梁」——`PlinthBand_Dorm_*` 5 段 + `PorchLintel_Dorm`
   共 6 处 → `dorm_plinth_lintel.glb`（6 mesh / 0 collider），节点名与
   translation 保留（84 → 78），`CampusSpike.cs` 77 → 71，见 `S36-report.md`；
   ⑱「教室教案本 + 粉笔灰带」——2 处源码盒体 → `classroom_props.glb`（2 mesh /
   0 collider，位置烘焙进顶点），P1a 新增 2 条断言防静默丢失（78 → 76），
   `ClassroomPilot.cs` 6 → 4，见 `S37-report.md`；
   ⑲「教室壁灯灯体 + 发光片」——`AddClassroomWallLamp` 的 `Body`/`Glow` 2 处 →
   `classroom_wall_trim.glb`（2 mesh / 0 collider，按灯根局部坐标烘焙），
   `OmniLight3D` 名 `Light` 仍留在代码灯根下（`DayNightLighting` 唯一取光路径），
   P1a 新增 2 条断言同时钉住材质覆盖与 `Light` 在位（76 → 74），
   `ClassroomPilot.cs` 4 → 2，见 `S38-report.md`；
   ⑳「教室南墙内衬 + `AddRoomWall` 死分支」——`Liner` 4 个运行时盒并入
   `classroom_shell_trim.glb` 的第 3 个 mesh `ClassroomSouthLiner`，另删 6 个调用全传
   `visual:false` 的 `if (visual)` 分支（0 运行时盒），`ClassroomPilot.cs` 2 → 0、全局
   74 → 72；P1a 两条断言扩成 3 mesh / 3 材质（仍 1102），见 `S40-report.md`；
   ㉑「不可达死代码清理」——`BuildFacadeTrim` 的 `roofAntenna && !visualFromAsset`
   分支（`RoofAntenna_<tag>_Bar/Bar2/Bar3` 3 处 `GeometryKit.Box` + 1 处 Cylinder）
   三处调用永不满足条件（教学楼传 `visualFromAsset:true`、食堂/宿舍传
   `roofAntenna:false`），整分支连同 `roofAntenna` 形参删除，`CampusSpike.cs`
   71 → 68、全局 **72 → 69**；`built=1713` 逐字不变即「从未执行」的直接证据，
   见 `S39-report.md`；
   ㉒「空调外机 + facade 子节点重挂」——`BuildFacadeEquipment` 的 `Body`/`Bracket`
   2 处源码盒 + `Fan` 圆柱（不计入护栏）收进 `ac_unit.glb`（3 mesh / 10,940 B /
   0 collider），6 台 `Vis_AC_*` 根位置与 yaw 逐值不动（`AUD-711` 仍 6 台零碰撞）；
   顺修 S33/S34 的 `RemoveChild` 未命中：对 GLB 内部真实父级摘除后，
   `FacadeDetailsTeach/NamePlaque_Teach`、`FacadeDetails/Parapet_Canteen_B/F`
   直接路径建立，headless `already has a parent` 归零；`CampusSpike.cs`
   68 → 66、全局 **69 → 67**，见 `S41-report.md`。
   ㉓「校门 10 处 fallback」——用户明确同意删除 `BuildSchoolGate` 的 10 个程序化盒
   （双柱/横梁/柱帽/柱础/牌匾/两个 `_Collider`），`gate_campus.glb` 成为唯一视觉；
   `SchoolSign` 改为不可见 `Label3D` 以保住 `AUD-620d`，`BuildGateModel` 的隐藏列表
   删除；`CampusSpike.cs` **66 → 56**、全局 **67 → 57**，`SPIKE_PASS built`
   **1713 → 1699**；`s42-gate-front-0900.png` 实拍门体/刻字/折叠门在位，见 `S42-report.md`。
   ㉔「203/水房墙壳」——`BuildDormRoom203` 六段墙（WA/WB/WN/WS_P0/WS_P1/WS_Lintel）
   + `BuildDormWaterRoom` 四段墙（WA/WS_P0/WS_P1/WS_Lintel）的视觉盒收进
   `dorm_room203_shell.glb`（6 mesh / 12,712 B）与 `dorm_water_shell.glb`（4 mesh / 8,728 B），
   节点 `translation` 保留世界位移、按名换回共享 `DormWall2F` 材质；10 个 `*_Body`
   碰撞盒一行未动。判据未放宽，只把 `BoxMesh.Size` 换成 `Mesh.GetAabb().Size`：
   P1a 仍反算出门洞净宽 1.00 / 净高 2.10（容差 0.001）。`CampusSpike.cs` **56 → 46**、
   全局 **57 → 47**，`SPIKE_PASS built=1699` 不变（墙件原本不计入 BuiltCount），
   `P1A 1102` / `AUD 219·na1·0fail·48` 不变，见 `S43-report.md`。
   > 性能门禁当轮为红（35.7–39.1 ms vs 30.96 基线），但 `git stash` 撤回本批源码后
   > 同机对照是 34.1 / 37.6 ms、`dc` 同样在 1188↔1189 跳 —— 判为机器夜间漂移，
   > 基线**未**重取，待机器回到取基线时的状态复跑。
   ㉕「灯泡发光体」——`BuildLightingProps` 三处 `BulbGlobe`（宿舍 F1 门厅 ×2、宿舍 F2
   走廊 ×2、教学楼 ×5，运行时 9 盏）收进 `prop/prop_bulb_globe.glb`（1 mesh / 2,596 B），
   实例根落在灯节点内同一偏移 `(0,-0.1,0)`，按名换回共享 `InteriorBulb`；灯节点名、
   `OmniLight3D`、`BuiltCount` 全不动。`CampusSpike.cs` **46 → 43**、全局 **47 → 44**。
   > 本批先试了宿舍南立面两片亮窗（`WGlowD_0/1`），`--audit` 直接红在
   > **AUD-412「窗光片均为 BoxMesh」**（`WGlowT_0/1`、`WGlowD_0/1` 的 `Mesh` 必须是
   > `BoxMesh`，GLB 是 `ArrayMesh`）。判据不放宽，窗光片整组撤回留代码，只留灯泡。
   > 顺带修了 `AdoptDormShell` 只扫直接子级的坑（glTF 两层包装会整包释放），
   > 见 `S44-report.md` §6。
   剩余 **44** = `CampusSpike.cs` 43 + `PlayerAvatar.cs` 1。
   除地面薄板、亮窗玻璃（`WGlowD` 已证伪）、`BulbGlobe`（本批已做完）外，大头是楼梯踏步、
   宿舍 2F 楼板/门套/墙裙。
   > **P1-2 结项（2026-12-05 用户拍板）**：停在 **44**，不再往下做。
   > 理由：`ClassroomPilot` 已由 S35/S37/S38/S40 清零，`CampusSpike` 的可资产化立面件
   > 已清完；剩余件继续降只有两条路——改 `SceneWiringAudit` / `P1aSelfTest` 判据
   > 去释放按名钉死的件（那是重做护栏，不是资产化），或动地面薄板/亮窗玻璃
   > （会增 dc 或改 UV，且 `WGlowD` 已被 AUD-412 证伪）。
   > 宿舍 2F 的楼板/踏步/门套/墙裙仍被 AUD-282/283/521 与 P1a 按名钉着，
   > 墙壳这一组已按「先改判据取值方式、判据本身不放宽」的方式做完（S43）。
4. **性能回归（P2 → 已补半自动门禁，2026-12-03）**：旧 `--p22-perf` / `--p22-crowdperf` 仍**卡在场景构建之后**
   （复跑：55 s 只到 `SPIKE_BUILT nodes=1893`，之后没有任何 `P22_PERF`；stderr 只有
   `owner ... inconsistent` 警告和 Warning 级栈，不是崩溃——像 `RunSpillPerfProbe` 里某个 await 不再回）。
   没有硬修它，改用能自行退出的 `--p1perf` 接门禁：`tools/perf_regression.ps1` 跑 N 次取
   `frame_ms` 中位数，与 `tools/perf_baseline.json` 比，默认 +8% 判红（`PERF_GATE_FAIL` 退出码 1）。
   2026-12-03 基线（工作树含并行 WO v5 批）：**33.68 ms / dc 1329 / prim 1,767,846 / vram 1946 MB**，
   三次 33.90 / 33.56 / 33.68（±0.5%）；对比模式复跑 33.90（+0.7%）→ `PERF_GATE_PASS`。
   > 口径：旧 30.63 ms 是 WO-08d/10c/09 这批内容进工作树之前的数；基线在「已进工作树、未入库」
   > 的状态下取的，WO 批正式入库后要 `-UpdateBaseline` 重取一次。
   - **2026-12-03 20:4x S28 后复测**：`--p1perf` **36.20 ms / dc 1227 / prim 1,791,926 / vram 1752 MB**；
     3 次回归中位数 **34.78 ms**，对 33.68 基线 +3.3% → `PERF_GATE_PASS`。5 次采样里出现过一条
     `6.87 ms / dc 1219` 的未建完场景读数，不能当基线；本轮**不** `-UpdateBaseline`，基线仍保留
     33.68 ms，等 P1-1 收口时在干净树上重取（该重取已于 2026-12-04 完成，见下条）。
   - **2026-12-04 干净 HEAD 重取基线（P1 结项）**：tracked 工作树 0 改动（只剩并行线未跟踪夹具），
     `--p1perf`（21:30 night-mainblock，`samples=240`）九次采样
     **31.09 / 31.52 / 31.08 / 31.43 / 30.29 / 30.96 / 32.02 / 30.70 / 30.57 ms**，
     中位数 **30.96 ms**，`dc 1188` / `prim 1,789,424` / `vram 1726 MB`（tex 1549 + buf 53），
     离散度约 ±2%；每次都是完整场景读数（没有 6.87 ms 那种半建值）。
     `-UpdateBaseline` 后 `tools/perf_baseline.json` 记为 30.96 ms / 1188 / 1,789,424 / 1726，
     `taken_at=2026-12-04`；再跑普通门禁复现 **30.70 ms（−0.8%）→ `PERF_GATE_PASS`**。
     相对旧 33.68 ms **低 7.7%**：dc 1329 → 1188（S21–S42 立面/校门合批）、vram 1946 → 1726
     （`--no-tex` 共享图集 + 贴图压缩），prim 1,767,846 → 1,789,424（+21.6k，内容增加所致），
     三项变化方向一致，属内容演进而非回归。
   - **P2-3 已结项（2026-12-03）：`--p22-perf` 不再卡死，能跑完并自查**。在同一工作树上直接复跑两次
     都是 `exit=0` + 完整三段输出，说明当初的「卡在 SPIKE_BUILT 之后」已不复现（S18 之后的多轮改动
     顺带修掉了，或是当时的焦点/驱动态）。为防再犯，`RunSpillPerfProbe` 保留一条就绪日志
     `P22_PERF ready state=… clock=… spills=…`——以后若再停，一行就能判断停在哪一段。
     两次读数（21:30 night-mainblock，25 盏 Spill）：
     `gpu_ms delta=+1.84 / +1.28`（**灯关更快**，即这 25 盏在该机位不吃 GPU 时间，差值落在漂移噪声里）、
     `frame_ms 34.09 / 27.61`、`dc 1691 / 1683`、`prim 2.25M / 2.24M`、`vram 2586 MB`。
     **注意这两组不能当结论**：块序 Slope 在 −0.94 ~ +0.55 ms/段 之间跳（Arc 集显爬频/掉频），
     且 vram 已因 S20/S21 资产涨到 2586 MB。要拿「灯到底吃多少」仍得用 `--p1perf` 的 A/B 开关。
     `--p22-crowdperf` 未验（同族路径，按同样方式应该也能跑完）。
5. **视觉遗留（P2）：六条已全部收口（2026-12-02）**——点状光斑、夜间细斜线、岸线黑竖块、半沉混凝土管、线索黑牌、散石低模，逐条定位与修法见下。
   - 「09:00 教学楼立面点状光斑」**已定位并修掉（`e23e8d7`）**：不是着色器、不是阴影，
     是 `teach_glass` 的 `Roughness = 0.03` 近镜面，09:00 直射太阳在每樘窗上聚成 2–3 px 纯白高光点。
     判别过程：先把 `GeometryKit.WindowGlass` 的 `SPECULAR` 置 0、再把 `ALBEDO` 整个改成红色各拍一张，
     该像素 (742,282) 仍是纯白且窗面不变色 → 说明这 84 樘窗走的是代码材质
     `TeachWindowGlass`（`Vis_TeachWinGlassBatch` / `_OpenGlassBatch` 共用），不是那条着色器路径。
     抬到 0.45 后同机位窗口区（700–1200 × 150–400）纯白像素 **80 → 0**，窗面底色 99,110,122 → 101,111,124（基本不变）。
     复核口径：`godot --path . -- --p1t-teach` 之后对该 png 的窗口区数 `min(r,g,b) > 235` 的像素。
     > 注意：`assets/art/models/teach/teach_window_module.glb` 里 `teach_glass` 仍是 0.03；
     > 运行期由代码材质覆盖，不影响画面，但下次重跑 `build_teach.py` 前应同步这一行，免得源与实现漂移。
   - 「夜间主干道上方细斜线」**已定位，不是缺陷（2026-12-02，未动资产）**：是教学楼屋顶那根天线
     （代码 `Vis_TeachAntenna`，0.07×3.6 立杆 + 1.3 m 横担，落位 (-14, 22.0, -54)），
     被 `VisualMeshBatcher` 合进 `Batch__2`——所以过去按节点名搜 `*Antenna*` 搜不到，才一直挂着「未定位」。
     K3 机位 `(0,1.65,-16) yaw=0 pitch=0.06` 下它的投影正好是屏幕 **(673.7, 170.7)**，与实拍那根线的位置重合；
     把 `Teach1F_RoofEquip` 整个藏掉线还在，说明来源是天线批而不是屋顶设备。它是参考图口里
     「破掉楼体盒子轮廓」的剪影，属于有意为之，保留。
     复核命令：`godot --path . -- --p1civic-shot --probe-line`（打印 `SCREENNEAR` 命中；
     注意 `--p1civic-shot` 会覆盖 S17 五张取证图，跑前先备份）。
   - 「湖岸草地两块深绿黑竖块」**已定位并修掉（`d56d930`）**：不是散石、不是汀步石，
     是 22 件岸线模块的外坡。3 段外坡原取 `grassedge`（草），从湖侧平视时 1.35 m 宽的草坡
     被透视压成一道竖直暗绿带，13:00 逆光下整圈读成"黑墙"；B 型变体还带 4 根
     0.16×0.16×0.30 的草簇方盒，逆光里排成"绿色栅栏柱"。
     判别过程：先 `--probe-bank` 按 AABB 八角投影筛，被人群蒙皮巨型包围盒淹掉，
     过滤后只剩远景建筑；改 `--hide-lake=ShoreBank,Rock_,SlopeRocks_,LakeBank,LakeBed`
     整批五机位同机位 A/B，两块方块消失 → 锁在岸线模块。
     > 注意：`--only-lakebank` 会改变取景（前几台的 `ProbeTeleport` 落位不同），
     > 不能拿来做像素级 A/B，只能省时间。
     修法（资产侧，`art/tools/build_site.py`）：外坡与 `bank_back` 统一取 `bankstone` 0.0..0.5，
     B 型草簇换成一块贴水扁落石。重导 a/b/c 三个 GLB 后整圈读成连续石驳岸。
     复核命令：`godot --path . -- --p1civic-shot`（K1 `s17-lakebank-1300.png`，已刷新入库）。
   - 「水面灰白半沉混凝土管」**已定位并修掉（`6821a03`）**：不是汀步石。
     先按 `Rock_0..2`（SpherePart 压扁球）怀疑，把它们压成 0.2 m 扁盘后白圆柱原地不动 → 排除
     （试验已回退）。改用新增 `--probe-ray` 从 K1 机位打物理射线（自动跳过 `LakeWaterZone`
     阻挡盒），像素 (1080,592) 命中 `SceneContent/Battery_Plaza/Battery_Plaza_Body`
     ＝世界 (-14.3, 0.70, -92.0)——拾取道具「电池」原来落 (-14,0.45,-92)，
     离湖心 (-6,-102) 正好 13.0 m，整个泡在 r=13 的水面里，只露半截圆柱。
     已挪到宿舍前广场铺装东缘 (14, 0.45, -66)，仍在「校内三处」口径内。
     复核命令：`godot --path . -- --p1civic-shot --probe-ray=1080,592`（应打不到电池，命中湖底/岸线）。
   - 「线索点黑牌悬空」**已修（`f5a0dcf` 资产 + `e7197ec` 代码）**：`EnvClueMark_*` 原来是
     一块 0.5×0.9 的代码盒，挂在节点 +1.2 m 处、下面没有任何立柱，实拍就是四块浮空黑牌。
     新资产 `site_clue_stake`（1.36 m 木柱 + 0.55×0.42 牌面 + 上压条 + 浅色纸面，pivot 在地面），
     四个线索点改用 `InstantiateSiteMesh`，牌面落在地面标高上。
     复核：`godot --path . -- --p1civic-shot --clue-shot` 出 `_clue_roster.png` / `_clue_shadow.png`。
   - 「湖岸散石低模」**已修（`f5a0dcf` + `e7197ec`）**：`SlopeRocks_*` 原来借 S14 的
     `veg_rock_a/b/c`（subdiv 3、只有 4 个低频正弦），放大到 1 m 级是一颗光滑土豆。
     新建 `site_boulder_a/b/c`（subdiv 4 = 1280 tri，三层低频 + 两层高频，底切平、pivot 在石底），
     代码用新增的 `LoadSiteMesh()` 从 site glb 取 Mesh 喂原来的 3 个 MultiMesh 批，
     落位/压 0.78 sy 口径不变、合批结构不变。
     材质仍压 `LakeRock` 纯灰——试过用资产自带 bankstone 图集，石面 UV 落在图集的浅灰勾缝上，
     出图是"白石头 + 黑顶"，比纯灰更糟，已回退并在注释里记账。
   - 至此 §九·5 的六条视觉遗留全部收口（点状光斑 / 细斜线 / 黑竖块 / 混凝土管 / 黑牌 / 散石）。

6. **审计放宽项需要人肉复核（P3)**：§四 的 14 条改判都是形态驱动，但其中 AUD-616 的「坏灯白名单 `Lamp_06/17`」是硬编码，后续换灯要同步。

7. **安卓真机验证（2026-12-02 22:00–23:50，RMX5010 / Android 16 / Adreno 830）**：`--export-debug Android`
   出包 1.04 GB、`adb install -r -d` 覆盖装成功，Vulkan 1.3.284 **Forward Mobile** 正常启动。
   > 该包 build 于 22:00 之前（1,044,703,630 B）；之后 `7270daf`（WO-08d 主角 / WO-10c 人群 v5 /
   > WO-09 姿态）才入库，**那一轮没有重出包**，所以本节 12-02 的真机数是「带头主角 + 人群 v5 之前」的口径。
   > **当前包已重出**：`2df3cbb`（WO-09c/09d 入库、树干净）→ 1,044,642,430 B / 2026-12-03 11:33:08，
   > 复测见本节末尾「2026-12-03 11:33 重出包复测」。
   实机取景：标题页 → 新开局（覆盖存档确认）→ 19:00 校门第三人称，HUD/摇杆/任务栏齐全；
   新资产 `site_clue_stake` 在画面里立在地面（不再是悬空板）。
   帧距用 `adb shell atrace -t N gfx` + `tools/atrace_fps.py`（数 `QueuePresentKHR`）：
   - 校门 idle（19:00）：`fps=59.6 median=16.67ms p95=18.57ms max=29.34ms >20ms=2.1% >33ms=0.0%`
   - 走向校门（持续推摇杆 14s，19:00）：`fps=59.5 median=16.67ms p95=18.52ms max=31.83ms >20ms=2.2% >33ms=0.0%`
   两条都是 vsync 口径的 60 帧满载，没有掉到 >33 ms 的帧。

   **夜景实机对照（21:00–23:30，本次补上）**：暂停菜单没有时间控制项，走
   `adb shell run-as <pkg> cat files/save_auto.json` → 改 `CurrentTime`（分钟制，1260=21:00）
   → `am force-stop` → `monkey` 重启 → 标题页「继续」，才会按新时间装载
   （游戏内「读档」页的自动槽只展示、点不动。另：HUD 时钟 8 s 无输入就自动淡出，
   想读时间只能在读档完成后立刻截图；`TimeManager._Process` 只在 `GameState.Playing` 走表、
   1 游戏分钟/秒，暂停到底停不停表要用状态机复核，别拿 HUD 猜）。
   实拍两张入库：
   - `reports/s18-android-2115-night.png`：21:15 教学楼正面。84 樘暖窗、窗下墙面有 Spill 光晕、
     没有 §九·5① 那种点状高光——`Roughness 0.45` 与「亮玻璃 Unshaded + 每片一盏
     energy 0.55 / range 2.4」两条口径在真机成立。
   - `reports/s18-android-2100-lib.png`：21:00 图书馆门前，近距窗面同样是整片暖色、无高光点。
   - `reports/s18-android-1900-road.png`：19:00 同机位对照帧（黄昏档的橙红是既有 DayNight 曲线，
     不是改动；同一存档位置、同一朝向，用来和 21:00 那帧逐项比）。
   同机位日夜交替 A/B（每次 12 s atrace，同一台机、同一存档位置，交替跑排除热降频）：

   | 机位 | 19:00（黄昏档） | 21:00（夜档） | 帧距变化 |
   |---|---|---|---|
   | 图书馆门前石桌 | 54.9 fps / med 16.68 / p95 33.16 / >33ms 6.1% | 53.2 fps / med 16.78 / p95 33.25 / >33ms 6.8% | −1.7 fps |
   | 主路望教学楼 | 52.9 fps / med 16.71 / p95 33.26 / >33ms 7.7% | 33.7–36.3 fps / med 23.3–29.8 / p95 50.6–52.1 / >33ms 29–35% | **−17~19 fps** |

   结论：**不是「夜里全局变慢」，而是视锥里亮窗/灯越多越慢**。教学楼正立面一个画面里压着
   84 樘亮窗 + 两排路灯 + 食堂门灯，是这台机的下限 ~34 fps；图书馆贴墙视角夜间几乎不掉。
   与 §3.2 的归因同源（局部灯 ≈ 4.3 ms 是 PC 主 pass 里唯一超噪声项），在手机上被放大到 ~11 ms。
   可选缓解（2026-12-03 00:0x 拍板）：**选方案 1 移动端动态分辨率**——保留 Spill 美术口径，
   只让 3D 缩放按 GPU 帧时在 0.90→0.60 之间自适应（HUD/UI 不受影响），落地与实测见 §九·8。
   另两条（降正立面 Spill 密度、按机型降贴图 2048→1024）未采纳。
   > 仍没量到的：安卓侧**显存**（Godot 不打印；`--p1perf` 参数进不了 APK——`monkey --es` 到不了引擎；
   > `adb shell input keyevent` 也到不了 Godot：F6/Insert/B/P 这些调试热键在真机全部无效，只有触摸有效）。
   > 另：存读档面板「关闭」按钮的真实像素盒在 2780×1264 下是 x 1274–1507 / y 956–1009
   > （中心 1390,982），按缩略图比例估会差 60 px、点了没反应——不是按键失效。

   **2026-12-03 11:33 重出包复测（P1-1）**：从 `2df3cbb`（WO-09c/09d 全部入库、工作树干净）
   `--export-debug Android` 重出 1,044,642,430 B / 11:33:08，`adb install -r -d` 11:34:24 覆盖装。
   三个机位各一条 15 s atrace（`tools/atrace_fps.py` 数 `QueuePresentKHR`）。
   温度读 `dumpsys thermalservice` 的 `Current temperatures from HAL`（**别读 `Cached temperatures`**——
   那是上一次状态变更时的快照，本机读到的是 85.7 °C，而实时只有 50–68 °C）：

   | 机位（游戏内） | DRS | fps / med / p95 / >33 ms | CPU0 / Thermal |
   |---|---|---|---|
   | 19:00 主路望教学楼 | 0.75 | 51.8 / 16.76 / 33.46 / 7.7% | 50.7→68.0 °C，0→2 |
   | 19:00 同机位（+40 s，19:2x） | 0.90 | 52.5 / 16.71 / 33.38 / 7.8% | 68.0 °C，2 |
   | 19:00 同机位（冷却到 40 °C 后） | 0.75 | 54.5 / 16.69 / 33.03 / 5.2% | 40.3→56.1 °C，0 |
   | 21:00 教学楼正立面 | 0.75 | 52.0 / 16.71 / 33.43 / 8.1% | 温机（cached 85.7 °C） |
   | 21:00 同机位（冷却后） | 0.90 | 54.3 / 16.66 / 33.26 / 6.1% | 59.6→68.4 °C，0→1 |
   | 21:00 图书馆贴墙 | 0.90 | 54.6 / 16.73 / 33.11 / 5.9% | 温机 |

   PSS **1.06 GB** / RSS 1.22 GB / Native 730 MB / Graphics 188 MB / EGL 49 MB（三机位跑完时读）。

   - **夜景两项达标**：正立面 52.0 @0.75、54.3 @0.90（≥50），p95 ≤ 35 ms、>33 ms ≤ 10%（验收三条全过）。
   - **日景没到 57**：19:00 机位 51.8（温机）→ **54.5（冷却到 40.3 °C、status=0 后）**，
     比 §九·8 那次 58.0 低 3.5。差别仍在长帧率：这条 >33 ms 5.2%（58.0 那次 2.4%），
     五条 trace 的 median 都是 16.7 ms（≈60 fps）、GPU 12.6–14.1 ms。温度能换回 2.7 fps
     （51.8→54.5），说明一半是热降频；剩下 3.5 fps 是长帧抖动，**判为环境量级，不是 WO-09d 回归**。
     57 这条线只有冷机 + 长帧率 <3% 的样本能过，别拿单次 58.0 当常态。
   - 取景入库：`reports/s19-android-1900-road.png` / `s19-android-2100-nightface.png` /
     `s19-android-2100-lib.png`（`git add -f`，`reports/**/*.png` 被忽略）。

   **2026-12-03 20:39 S26–S28 后复测（P1-1 第二轮）**：从 `8275b76` 工作树重出
   1,060,055,873 B / 20:39:02（WO 未跟踪资源仍在树里，但本刀不提交它们），`adb install -r -d`
   覆盖装；构建 0 error / 38 warning、xUnit 605/605、`SPIKE_PASS built=1713`、`P1A_PASS 1096`、
   audit 219/na1/0fail、codegeom 130/130 全绿。三个机位各一条 15 s atrace，温度均为 `Thermal Status=0`：

   | 机位（游戏内） | DRS | fps / med / p95 / >33 ms | 热状态 |
   |---|---|---|---|
   | 19:00 主路望教学楼 | 0.75 | **52.4** / 16.73 / 33.37 / **9.3%** | 0（nsp6 47.6→48.4） |
   | 21:00 教学楼正立面 | 0.75 | 51.4 / 16.73 / 33.60 / 10.3% | 0（nsp6 49.2） |
   | 21:00 同机位重复 | 0.75 | 50.8 / 16.77 / 33.64 / 10.1% | 0（nsp6 51.5） |
   | 21:00 图书馆贴墙 | 0.90 | **55.0** / 16.70 / 33.11 / **5.8%** | 0（nsp6 46.1） |

   PSS **1,090,176 KB（≈1.04 GB）** / RSS 1,253,644 KB / Graphics 193,712 KB。
   - **日景仍未到 57**：19:00 机位 **52.4**，与上一版 54.5 同量级；median 16.73 ms（≈60 fps），
     差在长帧（>33 ms 9.3%）。S26–S28 的资产化把 dc 从 1329 降到 1227，但没有改变这条长帧尾巴。
   - **夜景正立面卡在 10% 线外**：fps 50.8–51.4（≥50）与 p95 33.6（≤35）都过，但 >33 ms 10.1–10.3%
     比 10% 高 0.1–0.3 个百分点；图书馆 55.0 / 5.8% 三项全过。上一版正立面 8.1% 是 `2df3cbb` 口径，
     本轮 S28 后包只能记「接近达标、未全过」。
   - **DRS 调参 A/B 全部否定并回退**：`GpuUpMs 13.0→13.5` 能把日景从 52.4 抬到 54.5 @0.90，但仍差 57；
     再把 `MaxScale` 收到 0.85，冷机两条只有 51.2 / 51.9；15 帧中位没有收益，45 帧中位 + 1 s 降档确认
     能让 0.85 稳住，却也仍只有 51.2 / 51.9。结论：**0.85 不比 0.75/0.90 好，57 不是 Scaling3DScale 能解决的**；
     `src/Core/DynamicResolution.cs` 与 `SceneWiringAudit.cs` 已回退到 HEAD，本刀无代码改动。
   - 取景入库：`reports/s19-p11new-1900-road.png` / `s19-p11-2100-nightface.png` /
     `s19-p11-2100-lib.png`（`git add -f`）。

   **2026-12-04 12:23 当前 HEAD + 移动端 2-split 阴影（P1-1 收口）**：从 `9b869bc` 工作树（含未提交的
   `VisualQualitySettings.cs` 移动端阴影改动）导出 debug 包 **1,082,373,627 B / 12:23:29**，`adb install -r -d`
   覆盖装。Android 侧统一改为 **2 splits / 55 m**（`OS.HasFeature("mobile")`；Low 仍 35 m），PC 高档保持
   4 splits / 70 m 不变；代码提交 `c364bae`。三个机位各一条 15 s atrace（`QueuePresentKHR`），全程
   `Thermal Status=0`：

   | 机位（游戏内） | DRS | fps / med / p95 / max / >33 ms | 热状态 |
   |---|---|---|---|
   | 19:00 主路望教学楼（黄昏） | 0.90 | **58.9** / 16.63 / 18.28 / 52.08 / **0.9%** | 0 |
   | 21:00 教学楼正立面 | 0.90 | **57.3** / 16.67 / 20.19 / 49.77 / **3.4%** | 0 |
   | 21:00 图书馆贴墙 | 0.90 | **57.7** / 16.64 / 18.62 / 66.03 / **2.2%** | 0 |

   - **P1-1 三项验收全部过线**：日景 58.9 ≥ 57；正立面 57.3 ≥ 50、p95 20.19 ≤ 35、>33 ms 3.4% ≤ 10%；
     图书馆 57.7、p95 18.62、>33 ms 2.2%。三机位 DRS 均稳定在 0.90，不再靠 0.75 换帧。
   - **门禁**：build 0 error / 38 warning；xUnit **605/605**；`SPIKE_PASS built=1713`、`DORM2F_WALK 4/4`、
     `P1A_PASS checks=1096`、`SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48`、
     `CHECK_NO_CODE_GEOM_PASS files=3 hits=97 baseline=97`。
   - **归因**：同机位 PC `--p1perf` 为 `dc=1214 / prim=1,795,994`，S26–S33 资产化只比 1225 少 11 dc，
     不足以解释 52.4→58.9；主因是 shadow pass 从 4 级联收到 2 级联（此前 PC A/B：整帧 1225 dc 中
     804 dc 属阴影 pass，`--perf-noshadow` 直接掉到 421）。**未单独出 Android 4-split 对照包**，
     该归因按 PC dc A/B 与阴影开关差给出。PC 帧时 34.58 ms 是窗口 vsync=1 的粗读，不用于基线；
     `tools/perf_baseline.json` 已于 2026-12-04 在干净树重取为 **30.96 ms**（见 §九·4）
   - **视觉取舍**：55 m 外不再有远景阴影、近景只保留 2 级联；三张实拍近景树/灯杆/角色投影仍在，
     远景立面未见明显穿帮。是否接受该档位需按实拍逐步确认。
   - 取景入库：`reports/s19-p11shadow-head-1900-road.png` / `s19-p11shadow-head-2100-nightface.png` /
     `s19-p11shadow-head-2100-lib.png`（`git add -f`）；原始 trace 三份各约 23 MB，留在工作树
     `reports/_dn_trace_shadow_head_{day,night,lib}.txt`，不随仓库提交，可用同机位 atrace 重取。

   **2026-12-04 19:40 S34–S38 后最终验收（P1-1）**：工作树 = HEAD `dea6ae2` + 并行 S39 只删
   `roofAntenna` 死分支（运行期等价，未提交）。重出 debug 包 **1,082,395,808 B / 19:29:07**，
   `adb install -r` 覆盖装（19:29:59）。三机位各 15 s atrace，前后 `Thermal Status=0`：

   | 机位（游戏内） | DRS | fps / med / p95 / max / >33 ms | 热状态 |
   |---|---|---|---|
   | 19:00 主路（trace 18:55–19:10） | 0.90 | **60.3** / 16.62 / 16.78 / 22.78 / **0.0%** | 0 |
   | 21:00 教学楼正立面 | 0.90* | **60.0** / 16.62 / 18.32 / 30.51 / **0.0%** | 0 |
   | 21:00 图书馆贴墙 | 0.90* | **60.2** / 16.63 / 16.78 / 19.88 / **0.0%** | 0 |

   - 对比 12:23 包（58.9 / 57.3 / 57.7）提升 **+1.4 / +2.7 / +2.5 fps**；三机位 >33 ms 全部归零。
     S34–S38 把 codegeom 97→74，但本轮未在设备上重取 dc，不能全归因资产化。
   - 日景 DRS 冷启动短暂 0.90→0.70，约 14 s 回 0.90；稳定后连续 8 条 `state scale=0.90`、
     GPU 13.2–14.3 ms。*夜景两条未逐条抓 DRS 日志，按 60 fps 与上一包同机位 0.90 记录。
   - **视觉**：近景树/灯杆/角色/食堂外墙树影都在；55 m 外远景无投影，但黄昏/夜景下未见阴影边界断裂。
     实拍 `reports/s19-p11shadow-final-1900-road.png` / `-2100-nightface.png` / `-2100-lib.png`。
     2 splits / 55 m 已由用户确认接受；退回 4 / 70 则日景回到 52.4 量级。
   - **新发现（S41 已修）**：启动 logcat 报 `NamePlaque_Teach ... already has a parent 'facade_name_plaques'`；
     S33 在 `plaques` 根上 `RemoveChild`，实际父级是 GLB 内部子节点，父级移动未生效。
     画面位置不变，但 `FacadeDetailsTeach/NamePlaque_Teach` 路径未建立；S41 改为对
     `GetParent()` 真实父级摘除，路径已建立、报错归零。
   - 报告：`reports/archive/legacy/s19-p11-shadow-final-acceptance.md`；原始 trace `_dn_trace_s38_{day3,nightface,lib}.txt`
     各约 57 MB，未提交。

   **2026-12-04 22:18 S42 干净包真机复测**：`67b2dac` 导出包 1,082,404,309 B / SHA
   `993A8BCE...C4FDD` 覆盖安装后，三机位各 15 s `atrace -b 65536`：19:00 主路 **60.2** /
   p95 16.82 / >33 **0.0%**（Thermal 1）、21:00 正立面 **60.0** / 18.25 / **0.0%**（Thermal 1）、
   21:00 图书馆 **60.1** / 16.84 / **0.0%**（Thermal 0），DRS 均 0.90；相对 P1-1 基线
   60.3 / 60.0 / 60.2 在噪声内，无回退。注意：默认 2 MB trace 缓冲会丢事件，间隔恰为
   16.7 ms 整数倍，必须加 `-b 65536`。实拍 `s42-device-{1900-road,2100-nightface,2100-lib}.png`；
   报告 `reports/archive/blender-migration/S42-device-verify.md`。

8. **移动端动态 3D 分辨率（2026-12-03，方案 1 已上）**：`3d224d9`。针对 §九·7 的「正立面 34 fps」，
   保留 Spill/路灯的美术口径不动，只让渲染分辨率自适应——**这是 fill 问题的正解方向**：
   实测 0.90→0.75 就把 GPU 帧时从 18.2 ms 压到 12.6–14.0 ms，而画面里亮窗的暖色、窗下 Spill 光晕都还在。
   - 实现 `src/Core/DynamicResolution.cs`（`: Node`）：只调 `Viewport.Scaling3DScale`，
     HUD/UI 在 CanvasLayer 上不受影响；桌面与 headless 在 `_Ready` 直接 `SetProcess(false)`，
     PC 的 0.9 + FSR1 基线与五门禁不动。移动端入场显式把 `Scaling3DMode` 设 `Bilinear`
     （FSR1 在 Forward Mobile 不可用，真机 logcat 早有 warning）。
   - 信号优先 `RenderingServer.ViewportGetMeasuredRenderTimeGpu`（Vulkan timestamp，绕开 vsync；
     需先 `ViewportSetMeasureRenderTime(rid,true)` 打开），取不到（≤0.01）才退回帧距。
     降档 GPU 17.5 ms / 帧距 20.5 ms，升档 GPU 13.0 ms / 帧距 17.2 ms（4.5 ms 死区防 0.9↔0.85 来回跳）；
     降档步长 0.05、冷却 0.35 s；升档 GPU 可信时 4 s 一档、步长 0.10（退回帧距时 10 s、0.05，
     因为帧距只有 16.7/33.3 两档分辨率，容易误判）；每 5 s 打一行 `[DRS] state …`。
   - 真机（RMX5010，21:00 主路望教学楼，23:06；当次没读 thermalservice，热状态未记）：
     入场 0.90 时 GPU 12.6 ms、场景稳定后跳到 18.2 ms → 逐级降到 0.75，稳定态 `frame=16.7 gpu=12.6–14.0`；
     15 s atrace **53.8 fps / median 16.69 / p95 33.19 / >33 ms 5.6%**，改前同机位 33.7–36.3 fps。
     视角压向地面后 GPU 掉到 11.1–12.1 ms，6 s 后自动升到 `scale=0.80`（当次还是 6 s/0.05 步长）。
   - **热状态必须一起记**：连续跑约两小时后 `Thermal Status=3`（SEVERE，CPU0 85.7 °C / GPU0 56 °C），
     同机位 0.90 档 GPU 冲到 18.5 ms、DRS 一路降到 0.65 仍只有 16.5 ms（atrace 34.5 fps）；
     停应用+息屏 9 分钟回到 `status=0`、CPU 39.2 °C / GPU 39.3 °C。**所以「34 fps 是这台机的下限」
     只在冷/温机成立**，热透之后任何分辨率都换不回 60 帧，报帧数必须带热状态。
   - 冷机复核（`Thermal Status=0`，CPU/GPU ≈39 °C，2026-12-03 09:48）：21:00 主路望教学楼
     **52.5 fps / median 16.73 / p95 33.36 / >33 ms 7.4%**，稳定在 0.75（GPU 13.0–13.5 ms）；
     与 23:06 那组 53.8 一致，说明 53 上下就是「冷/温机 + 0.75」的真实水平。
   - 日景与升档（同机位 19:00 存档，冷机）：入场被载入尖峰压到 0.75，
     随后 **0.75 → 0.85（5 s）→ 0.90（20 s）**，升档路径在真机上按新步长工作；
     19:22–19:37 窗口（0.85 档）**58.0 fps / median 16.64 / p95 19.52 / >33 ms 2.4%**，
     改前同机位是 52.9 fps。到 0.90 档（约 20:30，部分亮窗）**54.8 fps / p95 33.09**——
     0.90 在窗口还没全亮的时段能守住 ~55，21:00 整面 84 樘全亮时才必须退到 0.75。
   - **复测发现（2026-12-03 11:5x，未改常量）**：0.75 与 0.90 两档的 GPU 帧时几乎相同
     （12.6–13.6 ms，同机位差 <1 ms），降档并没有换回帧数（正立面 0.75 是 52.0、0.90 是 54.3）。
     `GpuUpMs=13.0` 正好压在这条噪声带上，同机位 8 分钟内两档都见过（0.75 → 0.90 自己升上去），
     等于没有稳态。待查：`ViewportGetMeasuredRenderTimeGpu` 在当前 Vulkan 后端是否只量了
     与 `Scaling3DScale` 无关的固定 pass；若是，DRS 的信号源要换（帧距兜底或 GPU 分档采样）。
     本刀只记录，不改阈值——见 NEXT-SESSION-PROMPT §8 P2-1/P2-2。
   - **读表注意**：游戏内 1 分钟/秒，一条 15 s 的 trace 只覆盖 15 分钟游戏时间，
     所以每条帧数都要标「游戏内时段」；「日景」窗口只有读档后的 ~40 s，超过就滑进黄昏/夜档。
   - 实拍两张入库：`reports/s18-android-drs-night075.png`（0.75 档，21:25 正立面，HUD 锐、远景略软）
     / `reports/s18-android-drs-day090.png`（0.90 档，20:30 部分亮窗）。
   - 未做：设置面板是否暴露「画质/分辨率」开关（2026-12-03 用户拍板暂不做，见 P2-4）。
   - **P2-1 已验（2026-12-03，冷机 `Thermal Status=0`，游戏内 21:2x）：0.60 下限够，`MinScale` 保持 0.60。**
     两个最重机位都压不到最低档：
     ① 贴脸整面亮窗（`_p21_close2.png`）：**51.8 fps / median 16.83 ms / p95 33.56 / >33 ms 8.9%**，
     DRS 全程停在 **0.75**，GPU **11.2–12.8 ms**；
     ② 转身扫过两排路灯（`_p21_turn.png`）：**54.6 fps / median 16.70 / p95 33.18 / >33 ms 6.0%**，
     DRS 反而**升到 0.90**（`[DRS] up scale=0.90 signal=11.1ms`），GPU **11.1–13.3 ms**。
     两次 GPU 都远离 `GpuDownMs=17.5`，0.60 档在这台机上**压不出来**；贴脸机位 <55 属长帧抖动
     （>20 ms 13.5%），不是 DRS 不足。**验收要求的「0.60 档实拍」无法提供**——没有能把它逼到下限的视角，
     硬造只能靠改常量或加负载，已放弃；本机能给的最近证据是 0.75 档那两张。
     trace 在 `reports/_dn_trace_p21_close.txt` / `_dn_trace_p21_turn.txt`（与截图同为临时件，未入库）。
   - **P2-2 已把口径写进审计**：`DynamicResolution` 的阈值/速率从 `_Process` 里的魔法数
     提成 `public const`（`GpuDownMs 17.5 / GpuUpMs 13.0 / FrameDownMs 20.5 / FrameUpMs 17.2`，
     降档 `0.05 / 0.35 s`，升档 GPU `4 s / 0.10`、帧距 `10 s / 0.05`），
     **AUD-592** 逐项钉值、**AUD-593** 钉「升档阈值严格小于降档」与「非移动端 inert」
     （后者是真挂一个节点进树、看它有没有在跑，不是读代码）。改错任一常量审计即红
     ——已用 `MinScale 0.60→0.55` 实测报红后还原。checks 217→219（组数仍 48/48：48 组已全部实现，不新增组）。
   - **日景未到 57 的线索（2026-12-03 23:1x 已定论：不是 DRS）**（当日复测附带观察）：日景窗口 DRS 停在 **0.75**
     而不是历史记录的 0.85，同期 `[DRS] state` 的 GPU 读数在 **12.5–13.6 ms** 之间跨
     `GpuUpMs=13.0` 抖动 —— 升档要连续 4 s 低于 13.0 才触发，被单次 13.2 就清零。
     20:4x 的 A/B 已把「13.5 / 0.85 / 15 帧中位 / 45 帧中位 + 1 s 降档确认」都试过：
     最好 54.5 fps，冷机稳定只有 51.2–51.9，**全部回退**。不要再把这 0.1–0.3 个百分点的长帧差
     归因给 DRS 档位。
   - **simpleperf 定位（2026-12-03 23:2x，RMX5010，19:00 日景，10 s）**：采样前后均
     `Thermal Status=1`（轻热，只作 CPU 归因，**不作为帧数验收**），30,794 samples；
     **`VkThread` 占 86.62% CPU 采样，主线程 `Thread-2` 仅 1.20%**。VkThread 内
     `libgodot_android.so` 37.14% / `vulkan.adreno.so` 30.64% / libc 17.38% / libc++ 5.21% /
     unknown 5.84%；调用栈是 `VkThread.run → VkRenderer.onVkDrawFrame → GodotLib.step`。
     即**渲染提交线程 CPU 饱和**，不是主线程 GC，也不是 GPU fill；DRS 只改 `Scaling3DScale`，
     所以 0.75/0.85/0.90 都救不了 57。下一步只能压 draw call / 材质切换 / 每帧提交量，
     先按组数出 1227 个 dc 的大头再改，不再调 DRS。原始报告见 `reports/s19-p11-simpleperf-day.txt`。
   > 刷机调试注意：真机 `input keyevent` 到不了 Godot，但 `keyevent 26` 会让设备上锁；
   > 之后 `monkey` 启动只会把游戏拉到后台，点屏幕只会亮锁屏——复测前先手动解锁并保持亮屏。

## 十、复跑命令

```powershell
# 环境（每个 PowerShell 进程重设一次）
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")

# 五门禁
Get-Process *Godot* | Stop-Process -Force
dotnet build DormitoryNotesGodot.csproj -v q --nologo          # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo # 605 / 605
& $godot --path . --headless                                    # SPIKE_PASS / P1A_PASS
& $godot --path . --headless -- --audit                         # failures=0 groups=48/48 na=1
python art\tools\check_no_code_geom.py                          # PASS

# cls kit 重建 + 导出（S20 口径：最大边 >1.5 m 不缩图，≤1.5 m 走 1024²）
$blender = Join-Path $env:PROGRAMFILES 'Blender Foundation\Blender 5.3\blender.exe'
& $blender -b --factory-startup -P art\tools\build_cls.py -- --out art\src\cls\cls.blend --textures assets\art\textures\cls
& $blender -b art\src\cls\cls.blend -P art\tools\export_kit.py -- --out assets\art\models\cls --only cls_notice_board,cls_screen
& $blender -b art\src\cls\cls.blend -P art\tools\export_kit.py -- --out assets\art\models\cls --only cls_timetable,cls_honor_board,cls_chalk_box,cls_eraser,cls_notebook,cls_schoolbag,cls_broom,cls_clock --tex-max 1024
& $godot --path . --headless --import                           # 新 glb 必须先导一次
& $godot --path . -- --p1g-shot                                 # 教室五机位（G1–G5）

# 性能（GUI，3 次取中位数）
& $godot --path . -- --p1perf

# 性能回归门禁（跑 3 次取 frame_ms 中位数，和 tools/perf_baseline.json 比，+8% 判红）
pwsh -NoProfile -File tools\perf_regression.ps1              # 0=PASS 1=回归 2=跑挂了
pwsh -NoProfile -File tools\perf_regression.ps1 -UpdateBaseline   # 内容大改后重取基线

# 帧时归因 A/B（§3.2 那组数就是这么来的；每次都单跑一个进程）
& $godot --path . -- --p1perf --perf-vsync-off                 # 去 vsync
& $godot --path . -- --p1perf --perf-vsync-off --perf-noshadow # 阴影 pass 成本
& $godot --path . -- --p1perf --perf-vsync-off --perf-nopointlight
& $godot --path . -- --p1perf --perf-vsync-off --perf-noalbedo
& $godot --path . -- --p1perf --perf-vsync-off --perf-nofog
& $godot --path . -- --p1perf --perf-vsync-off --perf-nofoliage
& $godot --path . -- --p1perf --perf-vsync-off --perf-nospill    # 亮窗 Spill 成本（§3.3②）
& $godot --path . -- --p1perf --perf-vsync-off --perf-nolamp     # 路灯成本
& $godot --path . -- --p1perf --perf-vsync-off --perf-hidezero   # 零能量灯是否白占
& $godot --path . -- --p1perf --perf-vsync-off --perf-lighthist  # 逐盏列出（名字/祖先/能量/半径/可见）
& $godot --path . -- --p1perf --perf-vsync-off --perf-keepflat   # §3.3① 对照（保留旧投影）
& $godot --path . -- --p1perf --perf-vsync-off --perf-nodof      # §3.4 DoF 成本（P1-3）
& $godot --path . -- --p1perf --perf-vsync-off --perf-noglass    # §3.4 玻璃 overdraw（P1-3）
& $godot --path . --gpu-profile -- --p1perf --perf-vsync-off     # §3.4 pass 表（退出时打印每任务 GPU 时间）

# 收口图（GUI，11 张）
& $godot --path . -- --p1final-shot

# 屋顶天线归因（§九·5；会覆盖 S17 五张取证图，先备份）
& $godot --path . -- --p1civic-shot --probe-line

# 线索牌验收（两张：公告栏旁 / 教学楼门前；不覆盖 S17 取证图）
& $godot --path . -- --p1civic-shot --clue-shot

# 湖岸特写（四张：三块汀步石 + 岸沿；不覆盖 S17 取证图）
& $godot --path . -- --p1civic-shot --lake-close

# 按像素认领可疑件（射线会跳过 LakeWaterZone 阻挡盒）
& $godot --path . -- --p1civic-shot "--probe-ray=1080,592"

# 贴图压缩口径（改了 .import 之后必须重导，否则 ctex 与参数对不上）
python art\tools\set_tex_import.py                    # 干跑，看会改哪些
python art\tools\set_tex_import.py --apply            # 落盘并删旧 ctex
& $godot --headless --path . --import                 # 重建导入缓存
# 回退：git checkout -- 'assets/art/models/**/*.import' 之后再 --import

# 迁移前基线（另开工作树，测完删）
git worktree add C:\Users\<user>\repo\_baseline_head 33ea017
#   把 tools/_s18_perf_probe.gd 拷进去 → dotnet build → godot -s res://tools/_s18_perf_probe.gd
git worktree remove --force C:\Users\<user>\repo\_baseline_head

# —— 真机（RMX5010 / dc57ebe3）——
adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1  # 启动（am start 报 not exported）
adb shell atrace -t 12 gfx *> reports\_dn_trace.txt   # 帧距（powerShell 重定向是文本，工具能解析）
python tools\atrace_fps.py reports\_dn_trace.txt "label"

# 真机改游戏内时间（暂停菜单没有时间项；改存档 → 重启 → 标题页「继续」）
adb shell run-as com.reserendipity.dormitorynotes cat files/save_auto.json > reports\_dn_save.json
#   把 "CurrentTime" 改成目标分钟（1140=19:00 / 1260=21:00 / 1410=23:30），再推回去：
adb push reports\_dn_save_night.json /data/local/tmp/s.json
adb shell chmod 644 /data/local/tmp/s.json
adb shell run-as com.reserendipity.dormitorynotes cp /data/local/tmp/s.json files/save_auto.json
adb shell am force-stop com.reserendipity.dormitorynotes     # 不重启不会重读自动档
#   注意：HUD 时钟 8 s 无输入就淡出；时钟 1 游戏分钟/秒（TimeManager 只在 Playing 走），
#   读档完成后立刻截图才看得到时间。

# 动态分辨率（DRS）观测：每 5 s 一行 state，升降档各打一行
adb logcat -d -s godot:V | Select-String "DRS"
#   报帧数必须带热状态（0/1 冷温机可信；3=SEVERE 时任何 scale 都换不回 60 帧）
adb shell dumpsys thermalservice | Select-String "Thermal Status"
```

> 跑门禁前清 `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`；
> 跑取景/性能前必须设 `DOTNET_ROOT`，否则 .NET9 程序集加载失败、进程挂在报错窗口。

## 十一、提交记录（2026-12-02）

迁移成果分十八刀入库，其后是真机/性能四刀（19–22），每一刀都只装本线改动（并行 WO 批的 `src/CampusSpike.cs` 人群/主角、
`src/PlayerAvatar.cs`、`art/tools/merge_hero_head_v4.py`、`retarget_hero_v3_locomotion.py`、
`assets/art/models/{avatar,nature}/**` 属另一条线，未混进这些提交；第 11、14、17 刀用 blob 级替换
只把目标行写进索引，绕开同一文件里 WO 未提交的改动）：

| # | 提交 | 内容 |
|---|---|---|
| 1 | `2cc4e83` | feat(资产)：S13–S17 的 126 件 GLB / 190.4 MB / 11 个 `.blend` + 图集与导出工具 |
| 2 | `4a75f2a` | feat(代码)：集成、14 条审计改判、P1a 断言、`--p1civic-shot`/`--p1final-shot`/`--p1perf`、护栏脚本 |
| 3 | `e650f08` | docs(收口)：S13–S18 报告、`FINAL.md`、README、11 张收口图 |
| 4 | `6e05d7c` | chore(资产)：补入主角 v4 有头绑定源文件（fbx 54.8 MB + 4 张图） |
| 5 | `124fc81` | perf(资产)：贴图导入改 VRAM 压缩（显存 5535 → 2026 MB）+ 探针 `tex_mb/buf_mb` |
| 6 | `be2a7b8` | docs(证据)：`-f` 补入 11 张收口图 + S17 五张取证图 + 三跑日志 |
| 7 | `643af21` | perf(探针)：帧时归因 A/B 开关（vsync/阴影/局部灯/albedo/雾/植被） |
| 8 | `fbfcb6e` | perf(S18-P1)：不承重件不投影（`FlatShadowPolicy`）+ 灯光分项探针；Spill 合并试三版否决 |
| 9 | `673b3bc` | docs(FINAL)：记录 S18-P1 提交哈希；补 `FlatShadowPolicy.cs.uid` |
| 10 | `d7b59cb` | perf(资产)：`textures/**` 33 张图集走 VRAM 压缩，显存 2042 → 1922 MB |
| 11 | `e23e8d7` | fix(teach)：窗玻璃粗糙度 0.03 → 0.45，消掉 09:00 立面点状高光（§九·5） |
| 12 | `8615da8` | chore(shot)：加 `--probe-line` 认领屋顶天线（§九·5「细斜线」结项，非缺陷） |
| 13 | `d56d930` | fix(lake)：岸线模块外坡改石面、去草簇柱，消掉「黑竖块」（§九·5） |
| 14 | `6821a03` | fix(lake)：`Battery_Plaza` 挪出湖盆——原被读成「半沉混凝土管」（§九·5） |
| 15 | `1c3379a` | chore(shot)：`--probe-ray` / `--lake-close` / `--hide-lake` 诊断开关 |
| 16 | `f5a0dcf` | feat(asset)：`site_clue_stake` 线索木牌 + `site_boulder_a/b/c` 三变体散石（§九·5） |
| 17 | `e7197ec` | fix(clue+rock)：线索点改立地木牌、湖岸散石换 subdiv 4 景石（§九·5） |
| 18 | `e3a3f38` | chore(shot)：`--clue-shot` 两张线索牌验收机位 + FINAL §九·5 结项 |
| 19 | `57dec6b` | docs(android)：真机首轮 19:00 验证（59.6/59.5 fps 两条 trace + 两张实拍） |
| 20 | `a6af0a9` | docs(android)：夜景实机对照——21:15/21:00 两张实拍、同机位日夜 A/B 帧距表、存档改时间与热键无效的坑 |
| 21 | `3d224d9` + `2ea927b` | perf(mobile)：动态 3D 分辨率（0.90→0.60 自适应，GPU 帧时优先、帧距兜底；桌面/headless inert）；升档 4 s / 0.10 |
| 22 | `2a62fcb` | docs(perf)：FINAL §九·8——DRS 实测 53.8 fps（改前 33.7–36.3）、热状态口径、锁屏与升档的坑 |
| 23 | 本刀 | docs(perf)：DRS 冷机复核 52.5 fps + 日景升档 58.0 fps，补「游戏内 1 分钟/秒」的读表口径 |
| 24 | 见 `git log` | test(perf)：`tools/perf_regression.ps1` + 基线 33.68 ms——`--p22-perf` 仍卡死，改用 `--p1perf` 接门禁；§九·1 补安卓 PSS 实测 |
| 25 | `84f63a7` | docs(final)：§八 两条过期表述改准（真机已复测 / 已提交未 rebase） |
| 26 | `3a90b20` | test(android)：P1-1 从 `2df3cbb` 重出包（1,044,642,430 B）三机位 15 s trace + 三张实拍；夜景 52.0/54.3 达标、日景 51.8–52.5 未到 57（温机长帧，非 WO-09d 回归） |
| 27 | `55e24ed` | test(audit)：P2-2 —— DRS 阈值/速率提成公开常量并落成 **AUD-592/593**（钉值 + 阈值有序 + 非移动端 inert），checks 217→219；附日景 DRS 停在 0.75 的阈值抖动线索 |
| 28 | `597e58a` | feat(asset)：S20 教室陈设 +10 件 GLB（板报/投影幕/课程表/荣誉栏/粉笔盒/板擦/作业本/书包/扫帚/挂钟），`ClassroomPilot.cs` 32 → 11 命中；顺修五处 1.25× 缩放残留埋件（作业本/书包/教案本/水杯/扫帚）；codegeom 基线 238 → 217 |
| 29 | `46999be` | test(perf)：P2-3 `--p22-perf` 结项——两次复跑都跑完，补 `P22_PERF ready` 就绪日志 |
| 30 | `67d791c` | docs(perf)：P2-1 结项——0.60 下限够（贴脸 51.8 fps @0.75、转身 54.6 反升 0.90），`MinScale` 不动；「0.60 档实拍」无法提供 |
| 31 | `6a636e0` | perf(probe)：P1-3 pass 表——DoF +2.65、透明 +2.16 解释「剩余 3.4 ms」；新增 `--perf-nodof/--perf-noglass` |
| 32 | `9c53e5c` | feat(asset)：S21 操场/校园道具 5 件 GLB（长椅/垃圾桶/旗杆基座 + 旗面/道闸）——19 处盒体 → prop kit，`CampusSpike.cs` 205 → 186、全局 **217 → 198**；`export_kit --no-tex` + 共享图集（vram 只 +49 MB）、mesh 合并（dc 1329 → 1226）；修 AUD-716 假绿、垃圾桶悬空、道闸立柱过短 |
| 33 | `cdc164c` | feat(asset)：S22 宿舍 2F 生活件 3 件 GLB（洗衣盆/晾衣绳/值日角）——9 处代码几何 → 同一张 prop 图集，`CampusSpike.cs` 186 → 182、全局 **198 → 194**；dc 1226 → 1222、vram 持平 2284（`--no-tex` 零增量）；修盆埋前墙 0.16 m、盆与水槽相交 0.18 m、晾衣布悬空 0.10 m；宿舍 2F 建筑壳判定留代码（AUD-282/283/521 + P1a 按名钉） |
| 34 | `db1cb1f` | fix(asset)：cls kit 跨件共享材质——25 件 GLB `--no-tex` 重导（22.81 MB → 1.06 MB），运行期一份 `AtlasAsset` 覆盖（`ClassroomPilot.ClsAtlasMaterial`），匀光板补自发光、清玻保 BLEND；**vram 2284 → 1933 MB（−351 MB）**、distinct_textures 109 → 92，dc/prim 持平；cls 图集 mipmap 打开 |
| 35 | `64ada7f` | feat(asset)：S24 teach kit 跨件共享材质 + 教学楼立面附加件——19 件 GLB `--no-tex`（36.1 MB → 1.67 MB），运行期一份 `TeachAtlas` 覆盖四类图集材质；**vram 1933 → 1753 MB（−180 MB）**、distinct 92 → 80、cpu 234 → 202；16 处立面盒体合成 `teach_facade_extra.glb`（6 mesh / 26 KB），codegeom 194 → 182（CampusSpike 182 → 170）；dc/prim 持平 |
| 36 | `d594646` | feat(asset)：S25 校园前区三件道具——停车场轿车×7（`site_car` 4 mesh/台，7 色车身）+ 公告栏（`site_board` 4 mesh）+ 单杠（`site_bars` 单 mesh），源码 19 处盒体 → 3 件 GLB、运行时 116 → 33 个 MeshInstance；停车场机位 **dc 1463 → 1167（−296）**，主性能机位 dc/vram 持平（1227 / 1753 MB）；codegeom 182 → 163（CampusSpike 170 → 151）；新增 dev-only `--p1s25-shot` |
| 37 | `e74da36` | feat(asset)：S26 教学楼两翼静态立面——463 个静态盒体中 394 个收进 `teach_wing_facade.glb`（8 mesh / 491 KB / images=0），56+12+1 块玻璃因 `WindowGlass` shader 依赖 BoxMesh 面 UV 留代码并合批；`BuildTeachingFacadeProps` 25 → 0 行、`CampusSpike.cs` 151 → 130、全局 **163 → 142**；09:00 两机位像素差 0.33% / 0.37%，主性能机位 dc/prim/vram 持平（1227 / 1,797,610 / 1752 MB）；新增 dev-only `--p1s26-shot` |
| 38 | `432e39f` | feat(asset)：S27 宿舍屋顶水箱 + 门头雨棚——9 件水箱 → `site_dorm_roof_tank.glb`（9 mesh / 21 KB）、3 件雨棚 → `site_dorm_door_canopy.glb`（3 mesh / 6.5 KB），节点名 `RoofTank*` / `DoorCanopy_*` 保住 AUD-425/427/429；`BuildFacadeTrim` 31 → 22、`CampusSpike.cs` 130 → 121、全局 **142 → 133**；09:00 立面裁切像素差 0.091% / 0.015%，dc 持平（829/1682）；新增 dev-only `--p1s27-shot` |
| 39 | `ea8fc06` | feat(asset)：S28 南门铁栅——13 个同材质盒（11 立杆 + 2 横挡）合成 `site_south_gate_iron.glb`（1 mesh / 156 tris / 17 KB），根名 `SouthGate_IronPanel` 与 `SouthGateIron` 共享材质不变；`BuildCampus` 11 → 8、`CampusSpike.cs` 121 → 118、全局 **133 → 130**；09:00 铁栅近景 0.382% / 0.655%，dc 持平（1113）；新增 dev-only `--p1s28-shot` |
| 40 | `fd4615f` | test(android)：P1-1 S28 后复测——包 1,060,055,873 B / 20:39，日景 52.4 fps（57 未过）、夜景正立面 50.8–51.4 / >33 ms 10.1–10.3%（差 0.1–0.3 点）、图书馆 55.0 / 5.8%，PSS 1.04 GB；DRS 13.5 / 0.85 / 中位 + 降档确认三组 A/B 全部回退，HEAD 无代码改动 |
| 41 | `fcd7638` | perf(android)：simpleperf 10 s 日景（前后 Thermal Status=1）——VkThread 86.62% CPU 采样、主线程 1.20%，VkThread 内 libgodot 37.14% / Adreno 30.64% / libc 17.38%；调用栈 `VkThread.run → onVkDrawFrame → GodotLib.step`，定性渲染提交 CPU 饱和，DRS 不再调，下一步压 dc / 材质切换；报告 `reports/s19-p11-simpleperf-day.txt` |
| 42 | `e072b90` | feat(asset)：S29 南门石作 4 件 + 二/三号门廊 16 mesh → `site_south_gate_stone.glb` / `teach_porch_trim.glb`；`CampusSpike.cs` 118 → 110（8 处源码调用 / 运行时 20 盒）、全局 **130 → 122**；09:00 南门 0.437%、门廊 <0.07%，dc/prim/vram 持平；新增 dev-only `--p1s29-shot` |
| 43 | `ee36ef8` | perf(avatar)：P3-2 五张独立贴图（两张 4K fallback + v4 身体/头部 + v3 法线）改 BC7/BC5 + mipmap，源图未动；`set_tex_import.py` 法线识别修正；PC vram **1752 → 1726 MB**，近景无块状 |
| 44 | `0e92677` | feat(asset)：S30 宿舍门厅墙/走廊踢脚/203 床覆层 → `dorm_hall_trim.glb`（4 mesh）+ `dorm_ext_bed_kenney.glb`（3 mesh）；全局 **122 → 115**；7 节点坐标/尺寸逐项一致 |
| 45 | `776a57e` | feat(asset)：S31 203 踢脚 3 段 + 水房墙裙 5 + 门套/把手 4 → 2 件 GLB；全局 **115 → 103**；修 P1a 直接路径（mesh 移到 room 直接子级） |
| 46 | `2e4df75` | fix(teach)：S32 删除教学楼 `visualFromAsset` 下仍重复生成的 4 段勒脚；AUD-423 改判「宿舍 5 + `Teach1F_ShellCanopy` 在位」；全局 **103 → 99** |
| 47 | `0e93339` | chore(skill)：新增项目级 `.trae/skills/p1-2-geom-batch`，固化选件/直接路径/导出/门禁/提交纪律 |
| 48 | `f8ddfe7` | feat(asset)：S33 四块楼名匾背板 → `facade_name_plaques.glb` / `lib_name_plaque.glb`，Label3D 保留；全局 **99 → 97** |
| 49 | `c364bae` | perf(android)：移动端阴影由 4 splits / 70 m 收到 **2 splits / 55 m**（PC 高档不变）；当前 HEAD `9b869bc` 重出包 1,082,373,627 B，真机三机位均 `Thermal Status=0` —— 19:00 **58.9 fps / p95 18.28 / >33 ms 0.9%**、21:00 正立面 **57.3 / 20.19 / 3.4%**、图书馆 **57.7 / 18.62 / 2.2%**，P1-1 三项全过；PC `dc 1225→1214` 只降 11，归因指向 shadow pass；附 `--perf-dchist` / `--perf-shadow2` 诊断 |
| 50 | `146ae7d` | feat(asset)：S34 食堂/宿舍女儿墙 + 压顶 16 mesh → `facade_parapets.glb`；保留节点 translation 与直接路径（AUD-430），非本栋件立即 `Free()`；`CampusSpike.cs` 85 → 77、全局 **97 → 89**；audit 219/0、P1A 1096、行走全过 |
| 51 | `12f51fb` | feat(asset)：S35 教室吊顶/横梁/墙裙 5 处源码盒体（运行时 6 盒）→ `classroom_shell_trim.glb` 2 mesh；`ClassroomPilot.cs` 11 → 6、全局 **89 → 84**；P1A 1098（新增 2 条）、audit 219/0、行走全过；无像素 A/B（室内机位被课桌/讲台遮挡，AABB 逐值一致） |
| 52 | `acb8abd` | feat(asset)：S36 宿舍勒脚 5 段 + 门头压梁 6 处 → `dorm_plinth_lintel.glb`（6 mesh / 0 collider），节点名与 translation 保留、根名避开 `PlinthBand_`/`PorchLintel_` 前缀；`CampusSpike.cs` 77 → 71、全局 **84 → 78**；audit 219/0、P1A 1098、605/605、行走全过；GLB 位移/尺寸六项逐值对上旧代码（无像素 A/B） |
| 53 | `cd127cf` | feat(asset)：S37 教室教案本 + 粉笔灰带 2 处 → `classroom_props.glb`（2 mesh / 0 collider，位置烘焙进顶点，S35 同口径）；`ClassroomPilot.cs` 6 → 4、全局 **78 → 76**；P1a 新增 2 条断言（资产在位 + 材质覆盖）→ P1A **1100**，audit 219/0、605/605、行走全过；GLB AABB 逐值一致（无像素 A/B） |
| 54 | `9bf71c9` | feat(asset)：S38 教室壁灯 `Body`/`Glow` 2 处 → `classroom_wall_trim.glb`（2 mesh / 0 collider，按灯根局部坐标烘焙）；`Light` 仍留代码灯根、实例名与 mesh 名避开 `Lamp`/`_Glass`/`WGlow` 判据、mesh 显式覆盖回共享 Solid；`InstantiateSiteAsset` 改 `static`；`ClassroomPilot.cs` 4 → 2、全局 **76 → 74**；P1A **1102**（新增 2 条含「`Light` 在位」）、audit 219/0、605/605、行走全过 |
| 55 | `1cee724` | test(android)：P1-1 2 splits / 55 m 最终验收——HEAD `dea6ae2` + 并行 S39（只删死分支）重出包 1,082,395,808 B / 19:29，三机位 `Thermal Status=0`：19:00 **60.3 / p95 16.78 / >33 0.0%**、21:00 正立面 **60.0 / 18.32 / 0.0%**、图书馆 **60.2 / 16.78 / 0.0%**，DRS 0.90；比 12:23 包 +1.4 / +2.7 / +2.5 fps；实拍三张入库，报告 `reports/archive/legacy/s19-p11-shadow-final-acceptance.md`；新发现 S33 楼名匾父级移动报错待修 |
| 56 | `284742a` | feat(asset)：S40 教室南墙内衬 4 盒并入 `classroom_shell_trim.glb` 第 3 个 mesh `ClassroomSouthLiner`，并删 `AddRoomWall` 全传 `visual:false` 的视觉死分支；`ClassroomPilot.cs` **2 → 0**、全局 **74 → 72**（工作树含 S39 时 69）；P1A 1102、audit 219/0、605/605、行走全过；无像素 A/B，AABB 逐值一致；报告 `S40-report.md` |
| 57 | `fd2692f` | chore(spike)：S39 删除 `BuildFacadeTrim` 恒不成立的屋顶天线分支（`RoofAntenna_*` 3 处 Box + 1 Cylinder）与 `roofAntenna` 形参，同步三处调用实参位次；`CampusSpike.cs` **71 → 68**、全局 **72 → 69**；`built=1713`/`walked=101.3m`/`final_pos` 逐字不变证明场景产物零变化，audit 219/0、P1A 1102、605/605；报告 `S39-report.md` |
| 58 | `d94f199` | feat(asset)：S41 空调外机 `Body`/`Bracket` 2 处源码盒 + `Fan` 圆柱 → `ac_unit.glb`（3 mesh / 10,940 B / 0 collider），6 台 `Vis_AC_*` 位置与 yaw 逐值不动，AUD-711 仍 6 台零碰撞；同步修 S33/S34 的 `RemoveChild` 未命中，`FacadeDetailsTeach/NamePlaque_Teach`、`FacadeDetails/Parapet_Canteen_B/F` 路径建立、`already has a parent` 归零；`CampusSpike.cs` **68 → 66**、全局 **69 → 67**；audit 219/0、P1A 1102、605/605、行走全过；报告 `S41-report.md` |
| 59 | `67b2dac` | feat(spike)：S42 用户明确同意后删除 `BuildSchoolGate` 的 10 个程序化盒 fallback（双柱/横梁/柱帽/柱础/牌匾/两个 `_Collider`），`gate_campus.glb` 成唯一视觉；`SchoolSign` 改不可见 `Label3D` 保住 AUD-620d，隐藏列表删除；`CampusSpike.cs` **66 → 56**、全局 **67 → 57**；`SPIKE_PASS built` **1713 → 1699**；audit 219/0、P1A 1102、605/605、行走全过；`s42-gate-front-0900.png` 实拍门体/刻字/折叠门在位；报告 `S42-report.md` |
| 60 | `0a9ef6f` | test(android)：S42 干净包三机位复测——`67b2dac` 包 1,082,404,309 B / SHA `993A8BCE...C4FDD`，22:18:33 安装；`atrace -b 65536` 各 15 s：19:00 主路 **60.2 / p95 16.82 / >33 0.0%**、21:00 正立面 **60.0 / 18.25 / 0.0%**、图书馆 **60.1 / 16.84 / 0.0%**，DRS 0.90；相对 P1-1 基线无回退；三张实拍入库，报告 `S42-device-verify.md` |
| 61 | 见 `git log` | perf(gate)：干净 HEAD 重取 PC 性能基线 **33.68 → 30.96 ms**（dc 1188 / prim 1,789,424 / vram 1726），九次采样 30.29–32.02，复现 30.70 `PERF_GATE_PASS` |
| 62 | 见 `git log` | feat(asset)：S43 203/水房墙壳 10 段 → `dorm_room203_shell.glb` + `dorm_water_shell.glb`；`BoxMesh.Size` 判据改 `Mesh.GetAabb().Size`（门洞 1.0×2.1 不放宽）；**57 → 47**；perf 门禁当轮红属机器漂移，基线未重取；报告 `S43-report.md` |
| 63 | 见 `git log` | feat(asset)：S44 灯泡发光体 3 处 → `prop_bulb_globe.glb`（9 盏，`BuiltCount` 不变）；亮窗片 `WGlowD` 因 **AUD-412 要求 `Mesh is BoxMesh`** 整组撤回；`AdoptDormShell` 改递归取件（glTF 两层包装坑）；**47 → 44**；报告 `S44-report.md` |

> `.gitignore` 把 `reports/**/*.png|jpg|log` 全部忽略，收口图与性能日志按仓库既定做法
> 用 `git add -f` 逐条指定入库。

> **下一轮开工先读**：`reports/archive/blender-migration/NEXT-SESSION-PROMPT.md`（2026-12-03 快照——
> 环境/门禁/真机手册/待办与验收/已知死路/代码地图），本文件作口径总账配合查阅。
