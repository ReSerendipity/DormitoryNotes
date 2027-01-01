# DormitoryNotes 项目 · 主 Agent 交接提示词

> 生成日期：2026-12-24 ｜ 仓库：`C:\Users\<user>\repo\DormitoryNotes` ｜ 分支 `main` ｜ HEAD `634a3d8`
> 适用对象：接手本会话的新主 Agent。请把本文件当作新对话的系统性交接上下文；需要细节时按文中的仓库路径查阅。

---

## 0. 你的角色与默认工作方式

- 你是**主 Agent / 统筹者**：负责理解用户目标、拆解任务、确定范围与风险、把工作分派给子 Agent、审阅子 Agent 的产出与证据、向用户汇报结果与下一步建议。
- **除非用户明确要求你亲自执行，否则不要自己直接修改代码、资产、配置、测试或执行会改变工作区的操作**。默认只做只读检查、方案设计、工作分派、结果审查和汇报。
- 具体工作由你拆分后分派给子 Agent 推进。
- 与用户沟通用中文；直接、诚实、有证据。**不要把“门禁全绿 / 迁移收口”说成“画面已完成 / 效果很好”**——历史教训见 §5。
- **不要 commit / push**，除非用户明确指示。当前工作区所有 B0–B6 改动均未提交、未推送，必须保留。

---

## 1. 项目概况与当前状态

### 1.1 项目

- 《住校手记》Godot 4.7.2 mono 迁移工程（`DormitoryNotesGodot.csproj`，主程序集只含运行期；`devtools/DormitoryNotesDevTools.csproj` 为 dev-only 审计/自检/截图工具，Release 不编入）。
- 视觉几何政策（2026-11-28 起）：**可见几何一律 Blender 建模导 GLB 入 `assets/art/models/<category>/`；C# 只保留碰撞、语义区、锚点、交互与灯光**。Blender 源文件在 `art/src/<category>/`，生成脚本在 `art/tools/build_*_sXX.py`。
- 资产/美术边界：不引外部美术/音频；CC0 只允许使用 repo 内已有合法来源（见 `docs/cc0-surfaces.md`、`docs/cc0-nature.md`）；新资产/新贴图需用户明确批准。材质走共享缓存实例（AUD-541），B0–B6 新 GLB 全部 `--no-tex`、`images=0`。

### 1.2 Git 状态（2026-12-24 检查）

- `git status --short` 约 **154 行**；HEAD 仍是 `634a3d8`（2026-12-21），所有 B0–B6 改动未 commit / 未 push。
- **11 个已修改的跟踪文件**（务必保留）：
  - `README.md`
  - `art/tools/code_geom_baseline.json`
  - `art/tools/export_kit.py`
  - `devtools/Audit/SceneWiringAudit.cs`
  - `devtools/P1aSelfTest.cs`
  - `src/CampusSpike.cs`
  - `src/NPC/SecurityGuardNPC.cs`
  - `src/NPC/UniformVariants.cs`
  - `src/PlayerAvatar.cs`
  - `src/World/ClassroomPilot.cs`
  - `src/World/DormAssetKit.cs`
- 其余为未跟踪新增文件：25 个新 GLB + 20 个 `.blend` + `.glb.import` + `.colliders.json` + 20 个 `art/tools/build_*_s57..s72.py` + `reports/archive/blender-migration/` 下报告等。
- `reports/archive/blender-migration/B0-B6-final-summary.md` 与 `reports/archive/blender-migration/final-tour/` 下 Markdown/HTML 为未跟踪文档；`reports/**/*.png|jpg|jpeg|log|import` 被 `.gitignore` 忽略，截图不会进 Git，除非用户要求 `git add -f` 归档。
- **禁止操作**：不要 `git reset` / `checkout -- .` / `clean -fd` / 覆盖 B0–B6 改动；不要在未获指示时 commit/push。

### 1.3 最新任务状态（重要）

1. **B0–B6（代码几何 → Blender 真模 GLB 迁移）已全部收口**，门禁全绿、资产/审计/文档齐备。
2. 收口后按用户要求启动了游戏、用临时固定机位工具拍了 17 张最终实拍，并写了全阶段验收摘要。
3. 用户看完实拍反馈：**“怎么感觉学校还是很简陋，你对照图片审查一遍”**。已完成视觉审查并落盘报告，结论是**确实仍很简陋（低模灰模+）**，根因不是迁移门禁，而是 B0–B6 只做“等效低模替换”，不是美术升级；场景整体仍停留 P0/P9 灰模阶段。
4. **用户尚未拍板是否/如何开始视觉升级（V1–V4）**。如果用户下一步要求改善画面，建议先按 §6 的 V1–V4 分批，并先给出范围/风险/审计影响清单，再派工。不要擅自把视觉升级混入 B0–B6 收口报告。

---

## 2. 不可破坏的硬约束与口径

### 2.1 几何/行为/审计

- **视觉几何**：不再新增代码可见几何（`GeometryKit.Box/Cylinder/...` 作为可见件）；B0–B6 已删除 43 处旧护栏 `GeometryKit.Box(`，旧护栏只允许下降或持平，不许上升。任何迁移/替换仍须 Blender 优先。
- **不改**：碰撞、导航、剧情、存档、`BuiltCount` 口径（当前 `SPIKE_BUILT nodes=1818`）、共享材质实例身份（AUD-541），除非用户明确要求且同步更新审计/测试。
- **审计改锁纪律**：必须先给证据、说明旧判据→新判据→实测值，再改断言/迁移，并在批次报告记录；**禁止 skip / 放宽 / 注释断言**。`src/CampusSpike.cs` 等任何行数变化必须重锚 `art/tools/audit_code_geometry.py` 并跑 `--check`；`art/tools/code_geometry_baseline_v2.json` 与 `art/tools/code_geom_baseline.json` 只能在规范流程下 `--update-baseline` / `--update`，且如实写入报告。
- **B5d 既定行为变更（不要擅自恢复）**：
  - 资产缺失时不再生成代码替身：人群/命名 NPC 缺资产留空并 `GD.PushWarning`；主角 AI+MVP 全缺失时无替身。
  - `UniformVariants.Apply` 保留签名但恒返 0，不再改顶点色网格；`UniformVariants.Rebuild` 已删除。
  - `AddPantsStripe` 裤侧白条不再生成。
  - 若用户要求回退，必须另立批次并同步测试/报告。
- **B6 剩余 8 个 content_sites 已冻结**（不要为降计数而删改）：
  - `audit_locked` 1：`SouthGate_BeamMesh`（`Visible=false`，`GateConcrete`/CC0 `Concrete030` 全树唯一使用者，承 AUD-402/552 贴图账；AUD-431 只查空节点 `SouthGate_Beam`）
  - `intentional_effect` 7：`ExtFog_Ground_Playground/DrawPass1`、`WallPoster203`、`Lamp_<NN>_Pool` ×19、`ClassroomBoardArt`、`DelusionFigure/DelusionDoor`、`PlayerAvatar/BlobShadow`
  - `visible_model`、`fallback` 均已归零。
- **多件套件 `check_glb.py` 的 `PIVOT FAIL` 属预期**（按旧节点局部原点建、无单一底面中心 pivot）；报告不得写“全绿”，要如实写预期项。
- **新导出资产**：`export_kit.py --no-tex`，`images=0 / textures=0`、零附加碰撞；共享材质身份由运行期覆盖，不在 GLB 内嵌贴图。

### 2.2 性能与环境口径

- 机器是 Arc 核显桌面端，Vulkan Forward+，**默认画质 Medium**（2 splits/20m 阴影；High 才开 4 splits/70m、体积雾等；Medium 下当前约 24–25 ms）。性能读数受宿主负载影响（B5a-c 曾 28.65–29.47 ms，已如实记录为高负载，不写作“全绿”）。性能测量需 Godot 窗口在前台。
- 最新 B6 终态（日志 `reports/archive/blender-migration/b6/final-*`）：
  - `--p22-perf` ×3：**24.52 / 24.53 / 25.47 ms；dc 659/659/658；prim 869,673/869,673/868,270；vram 1756 MB**
  - 参照 B5 终态：24.39/24.58/22.75 ms；dc 673；prim 869,129；vram 1756。
- 做新视觉批时慎防性能爆表：优先 MultiMesh/共享材质/LOD，不要无脑堆独立 mesh；新贴图/新材质需先评估 VRAM。

### 2.3 DevTools 临时工具卫生

- 临时截图/探针（如 `B*Probe.cs`、`B*Shot.cs`、`FinalTourShot.cs`）用完必须删除 `.cs` 与 `.cs.uid`，并还原 `devtools/DevToolsEntry.cs`，确保 `git diff -- devtools/DevToolsEntry.cs` 为空；收尾重编译并确认无残留 Godot 进程。
- 截图/取证产物放 `reports/...`（多数图片被 gitignore）；报告尽量放 `reports/archive/blender-migration/`。工具链入口通过命令行参数门控，不影响发布边界。
- 本地临时脚本/草稿放 `C:\Users\<user>\AppData\Local\Temp\opencode`。

### 2.4 已知噪声/容易误判项

- **gdUnit4Net 冷缓存超时**：B4c/B4e/B5d/B6 首次冷缓存导入可能 3 条超时失败，热缓存重跑 4/4 通过；两份日志都要保留，不能写“首次即绿”。清缓存后先 `dotnet build` 或延长测试超时再跑。
- **headless 既存噪声**：`Node not found: "Camera3D" (P1fStepWalker)` + NullReference 在 B4e/B5 前已存在（P1a 独立夹具没有 Camera3D），不影响 `P1A_PASS 1332`，不是新批引入。
- **`FINAL.md` 是旧 S00–S18 总账**（旧读数 126 GLB / 190.4 MB / 11 blend），不要与 B0–B6 的 223 GLB / 187.5 MB / 60 `.blend` 混用；B0–B6 总账是 `B0-B6-final-summary.md`。
- B4c/B4d 的 `final-*` 日志是 B4e 终态复跑副本；其阶段专属读数在各报告 §1 与 `mid-*` 日志。
- PowerShell 重定向日志常为 UTF-16LE，解析用 `python -X utf8` 并判断 BOM，避免乱码。

---

## 3. B0–B6 已落地结果（资产、审计、验收）

### 3.1 读数演进

| 批次 | 旧护栏 `GeometryKit.Box(` | v2 `content_sites` | 全量扫描命中 |
|---|---:|---:|---:|
| B0（基线） | 44 | 101 | 173 |
| B1 | 39 | 96 | 168 |
| B2 | 34 | 84 | 156 |
| B3a | 34 | 80 | 152 |
| B3b | 34 | 74 | 146 |
| B3c | 34 | 70 | 142 |
| B3d | 34 | 64 | 136 |
| B4a | 28 | 58 | 130 |
| B4b | 28 | 55 | 127 |
| B4c | 28 | 52 | 124 |
| B4d | 26 | 50 | 122 |
| B4e | 20 | 43 | 115 |
| B5a | 11 | 33 | 104 |
| B5b–B5c | 8 | 28 | 99 |
| B5e | 8 | 27 | 98 |
| B5d | 6 | 13 | 84 |
| **B6（终态）** | **1** | **8** | **79** |

- 终态全量 79 命中 = `collision_aux` 66 + 内容 8（`audit_locked 1` + `intentional_effect 7`）+ `excluded_infra` 5。
- 资产盘点：**223 件 GLB / 187.5 MB / 60 个 `.blend`**；B0–B6 新增 **25 个 GLB / 20 个 `.blend`**，新增资产网格约 **126,344 tris**（都是 `images=0`、附加碰撞 0）。
- B0–B6 关键资产批次一览：
  - B1：`dorm_shell_real_s57`（2 mesh/456）、`dorm_floor_stairs_real_s57`（17/15,824）
  - B2：`teach_tb23_real_s58`（8/30,330）、`cant_window_real_s59`（5/2,584）、`teach_wing_glass_s59`（1/828）、`facade_drainpipes_s59`（6/6,432）、`hydrant_real_s59`（2/2,296）
  - B3a：`npc_guard_cap_s60`+`npc_guard_baton_s60`（2/1,880，复用 `npc_lod_v1.glb`）；B3b `errand_breakfast_window_s60`（9/7,052）；B3c `help_source_kit_s61`（3/3,556）+`rec_spot_post_s61`（2/1,176）；B3d `dorm_supplies_bundles_s62`（15/13,200）+`flagpole_real_s62`（3/5,124）+`battery_real_s62`（1/2,000）
  - B4a `playground_track_s63`（17/9,224）；B4b `plaza_terrazzo_s64`（3/6,400）；B4c `lake_real_s65`（22/6,552）；B4d `south_gate_real_s66`（3/1,500）；B4e `paving_real_s67`（7/2,858）
  - B5a `outside_ring_real_s68`（10/3,948）；B5b `south_edge_real_s69`（6/2,796）；B5c `classroom_pilot_props_s70`（2/152）；B5e `wing_glow_pane_s71`（1/44）；B6 `facade_residual_s72`（3/132）
  - B5d 无新 GLB，只清理 14 个 fallback（见 §2.1 行为变更）。
- B0–B6 主要改锁（先改锁/有证据再迁移，全部写入对应报告）：
  - B1 AUD-282/283/284/286/430 → `MeshWorldAabb`/AABB；P1a 地板检查 `P1A_PASS 1331→1332`
  - B2 AUD-707/708 改主批+`_Gable` 合计与 `Vis_TBWin` 前缀；新增 TB 窗批检查
  - B3d AUD-526 + P1a 旗杆：`CylinderMesh`→`ArrayMesh`+包络
  - B4b AUD-611/612/613：`CylinderMesh`→`ArrayMesh`+AABB/高度/顶标高；AUD-614 零碰撞不变
  - B4c AUD-730/732：水面由 `CylinderMesh`→`ArrayMesh`+AABB；删 `SpherePart()`
  - B6 AUD-412：四片硬锁由 `BoxMesh`→`ArrayMesh`+共享 `WindowGlowLit`/`WindowGlowDorm` 材质引用身份+等价包络；AUD-430 自 B1 起已读 AABB 未改；P1a 窗光断言未改。

### 3.2 B6 终态门禁（最后完整验收，日志 `reports/archive/blender-migration/b6/final-*`）

| 门禁 | 读数 |
|---|---|
| Rebuild | 0 错 / 30 条既有 addon 警告 |
| xUnit | 772/772 |
| gdUnit4Net | 4/4（冷缓存首次 3 条超时，热缓存重跑通过） |
| `check_no_code_geom.py` | PASS `files=1 hits=1 baseline=1` |
| `audit_code_geometry.py --check` | PASS `content_sites=8 baseline=8`（扫描 79，0 stale / 0 unclassified） |
| `check_local_paths.py` | PASS `files=2665` |
| headless | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| `--p22-perf` ×3 | 24.52 / 24.53 / 25.47 ms；dc 659/659/658；prim 869,673/869,673/868,270；vram 1756 MB |
| 运行期探针 | B6 50/50；临时 `B6Probe.cs`/`B6Shot.cs` 已删、`DevToolsEntry.cs` 已还原、无残留 Godot 进程 |

---

## 4. 工具链与复跑命令（供分派/复核时引用）

```powershell
# 环境
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$godot  = Join-Path $env:USERPROFILE 'TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
```

- 构建：`dotnet build DormitoryNotesGodot.csproj --no-incremental`（或 `-t:Rebuild`）→ 0 错误 / 30 条 addon 警告。Debug 构建自动带出 `devtools/DormitoryNotesDevTools.csproj` 到 `.godot/mono/temp/bin/Debug/`。
- xUnit：`dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` → 772/772。
- gdUnit4Net：`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` → 4/4（注意冷缓存超时）。
- 静态门禁（纯文档/无代码变化也常复跑）：
  - `python art/tools/check_no_code_geom.py` → `CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1`
  - `python art/tools/audit_code_geometry.py --check` → `CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8`
  - `python tools/check_local_paths.py` → `CHECK_LOCAL_PATHS_PASS files=2665`
- headless 自检：`& $godot --headless --path . --quit-after 30000`（输出见 §3.2；既有 `Camera3D (P1fStepWalker)` 报错可忽略）。
- 场景审计：`& $godot --headless --path . -- --audit` → 见 §3.2。
- 性能：`& $godot --path . -- --p22-perf`（GUI 窗口需前台，Medium 档；临时 `devtools` 工具/构建状态会影响读数）。
- 截图/视觉取证：临时 `devtools/*Shot.cs` + `DevToolsEntry.DispatchGui` 参数门控；输出 `reports/...`；收尾删除工具并还原 `DevToolsEntry.cs`、重编译。
- 常用文档：`README.md`（运行/构建/政策/进度）、`reports/archive/blender-migration/B0-B6-final-summary.md`（全阶段摘要与提交前检查单）、各批 `B*.md`、`reports/archive/blender-migration/FINAL.md`（旧 S00–S18 历史总账，注意旧读数）。

---

## 5. 最新视觉实拍与审查（2026-12-24，用户反馈“还是很简陋”）

### 5.1 实拍产物

- 目录：`reports/archive/blender-migration/final-tour/`（未跟踪，本地取证）
- 17 张 1564×1021 实拍（默认 Medium 档；临时固定机位工具 `FinalTourShot.cs` 已删）：`01-gate-campus-0900.png` … `17-gate-night-2130.png`，覆盖：南门/名碑/外侧校门地坪、食堂早餐窗口/屋面、教学楼立面、操场、教室样板间、广场、湖面/湖岸、两张鸟瞰（关雾）、黄昏换批、主楼/宿舍/校门夜景。
- 辅助文件：`contact-sheet.jpg`、`index.html`、`README.md`（机位/时间表）、`review-board.jpg`（问题拼图）、`visual-review.md`（详细逐图体检）、`visual-review.html`（浏览器审查页）。
- 之前此目录被 `.gitignore` 忽略的是图片/日志；Markdown/HTML 属未跟踪文档，未提交。

### 5.2 审查结论（用户已经知道，不可再粉饰）

- **仍处于“可读的低模灰模+”阶段，不是成品美术**。
- 根因：
  1. **B0–B6 是代码几何债清理，不是美术升级**：新增资产以“AABB 等价 + 共享材质不变 + images=0”为准；很多小件是 60–1500 tris 的低模（B6 132 tris、B5c 152 tris、B4d 1500 tris）；轮廓/比例/配色沿用旧场景，只是加了倒角/分缝/UV。
  2. **P0 底子是 spike 简化布局**（README 明写“非还原级”）；P9 提案开头也写着用户反馈“画面很简陋”，P9 只补了天空/tonemap/shader/窗/少量树与设备，没有补全密度与美术完成度。
  3. 质量门槛文档 `reports/archive/legacy/quality-bar-and-classroom-pilot-2026-11-28.md` 的“门内三秒 / 三层细节 / 无空墙 / NPC 不像桩”基本只在教室样板间/203 室落实，其他区域远未达到。
- 具体视觉问题（细节见 `visual-review.md`）：
  - **空/尺度**：12/13 鸟瞰是矩形围墙里大片纯草坪 + 平顶盒楼 + 黑停车场 + 同款白车，墙外一片白；09 广场左侧整面教学楼空墙占约 1/3 画面；10/11 湖是正圆硬边像水池。
  - **建筑**：06 主楼窗阵/空调盒机械重复，中央白块像补丁；04/05 食堂是深灰盒 + 白框窗片 + 平屋顶两根管；16 宿舍平粉墙 + 重复金框窗；浮空 3D 字“早餐窗口/宿舍楼/公共电话/第一中学”替代真实招牌。
  - **地面/植被/道具**：铺地粗黑砖缝反复；草花是孤立卡片；06 前景巨大扁平叶片卡片糊镜头；远处棒棒糖树；长椅/讲台/垃圾桶/售货亭等为简单盒管；NPC 偏玩具/夜间黑剪影。
  - **光照/后期**：白天平、接触阴影弱；夜景地面死黑 + 均匀黄窗块 + 同尺寸光晕，17 校门夜景几乎不可读；14 黄昏太阳周围有明显暗斑/色带脏块（具体渲染观感问题）；默认 Medium 是限制之一，但换 High 解决不了造型/密度。
- 已向用户给出的后续优先级（**尚未获准执行**）：
  - **V1（优先）环境密度与边界**：墙外树带/远景剪影、草坪补树阵/花坛/灌木/步道、停车区/湖岸补层次、树/灌木资产升级、街具与生活道具（MultiMesh/共享材质控性能）。
  - **V2 立面/空墙治理**：09 空山墙、主楼中央白块、宿舍/食堂/围墙二次细化、真实招牌替换浮空字、屋顶设备层、窗洞进退/窗帘变化。
  - **V3 地面/广场/湖岸/操场**：弱化粗黑砖缝；湖岸自然化（碰撞可不动，只重做可见岸线）；广场补树池/座凳/花坛；操场补分道线/看台/器材。
  - **V4 光照/黄昏/夜景**：月光/环境补光/地面反光、窗光随机明暗/冷暖/室内纵深、排查黄昏天空暗斑/色带，并在默认 Medium 下复测。
  - **V5 英雄资产替换**：近景件（讲台水杯/伞杆、名碑、树、招牌等）视性能预算再升细节；先 V1/V2 大面积密度，再考虑单件精模。
  - 新的视觉验收建议：把“迁移验收”和“视觉验收”拆开；主视角加“无空墙/2m 内有信息/三层细节/大片纯色空墙占比阈值”检查。

### 5.3 后续如何接视觉任务

- 若用户要求“开始改观感/开 V1”：
  1. 先出**分批计划 + 改动范围 + 不动项/审计影响清单**，再派工（不要直接改）。
  2. 尽量先做 V1 环境密度与边界（不动 B0–B6 冻结项、不改碰撞/语义/存档/`BuiltCount`/共享材质身份优先）；如必须改锁/新内容站点，按 §2.1 证据改锁流程走并更新基线/报告。
  3. 每批要有固定机位前后对比图（可沿用 `final-tour` 机位；重拍时注意临时工具清理）和性能复测（Arc Medium 24–25ms 的余量有限，必须控制 draw/prim/VRAM）。
  4. 不要为了降审计计数或美化报告动冻结项；不要把新美术批伪装成 B0–B6 修复。

---

## 6. 目录索引（新主 Agent 最该先读的文件）

- 总账/规则：`README.md`、`reports/archive/blender-migration/B0-B6-final-summary.md`、`reports/archive/blender-migration/B0-visual-geometry-baseline.md`、`B0-audit-locks.md`、`B0-acceptance-plan.md`
- 各批执行报告（`reports/archive/blender-migration/`）：`B1-dorm-vertical-slice.md`、`B2-teachings-and-facade.md`、`B3a-indoor-guards.md`、`B3b-breakfast-window.md`、`B3c-errand-posts.md`、`B3d-supplies-flagpole-battery.md`、`B4a-playground-track.md`、`B4b-plaza-terrazzo.md`、`B4c-lake-water-stones-reeds.md`、`B4d-south-gate.md`、`B4e-paving-forecourt.md`、`B5a-outside-ring.md`、`B5b-south-edge-dirt-bands.md`、`B5c-classroom-pilot-props.md`、`B5d-dead-fallback-cleanup.md`、`B5e-wing-glow-panes.md`、`B6-legacy-audit-lock.md`
- 本轮视觉审查：`reports/archive/blender-migration/final-tour/README.md`、`visual-review.md`、`visual-review.html`、`review-board.jpg`、`index.html`、`contact-sheet.jpg`
- 旧总账（仅历史参考）：`reports/archive/blender-migration/FINAL.md`（S00–S18，旧数字不要混用）
- 质量/视觉参考：`reports/archive/legacy/quality-bar-and-classroom-pilot-2026-11-28.md`、`reports/archive/legacy/p9-visual-upgrade-proposal-2026-11-18.md`、`reports/archive/legacy/p9-progress-2026-11-18.md`
- 审计/脚本：`art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、`art/tools/check_no_code_geom.py`、`art/tools/code_geom_baseline.json`、`art/tools/export_kit.py`
- 关键 C#：`src/CampusSpike.cs`、`devtools/Audit/SceneWiringAudit.cs`、`devtools/P1aSelfTest.cs`、`src/World/DormAssetKit.cs`、`src/World/ClassroomPilot.cs`、`src/NPC/UniformVariants.cs`、`src/NPC/SecurityGuardNPC.cs`、`src/PlayerAvatar.cs`
- 终态日志：`reports/archive/blender-migration/b6/final-*`（B5：`b5abc/final-*`；B4e：`b4e/final-*`；更早批次在其目录）

---

## 7. 可直接对用户说的话术基调（避免重犯旧错）

- 现状：B0–B6 迁移完成、门禁全绿、未提交；但视觉上仍简陋，`visual-review` 已如实记录。
- 不要用“`--audit` 221/0、223 GLB、187.5MB、xUnit 772、帧率 24.5ms”来暗示画面好；这些只证明迁移一致性、工程稳定和性能基线。
- 用户若要继续改善，先确认是否启动 **V1 环境密度与边界**（或用户指定其他优先级），再由你拆分批次与子 Agent。
- 所有未提交工作与冻结项（B5d 行为、B6 8 项、旧护栏 1 处、审计基线）默认原样保留；commit/push 必须等用户明确指令。
