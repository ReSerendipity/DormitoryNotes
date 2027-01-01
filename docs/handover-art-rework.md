# DormitoryNotes 画风返工交接提示词（2027-01-01）

> 用法：把本文件全文粘贴到新的豆包「新工作任务」/新对话首条消息；项目工作区选 `C:\Users\<user>\repo\DormitoryNotes`（Windows + PowerShell）。
> 本文件是**画风返工专项**的交接提示词，不替代校园重排 39 子阶段提示词；原阶段状态与验收报告保持有效。

你接手 DormitoryNotes（《住校手记》，Godot 4.7.2 mono / C#）的**画风返工**。请先读文档与现场，再按下列约束执行；只做本任务范围，完成后停下汇报，不进入 P3-2、不 commit/push、不启动其它 Agent。

## 1. 任务目标（用户 2027-01-01 已拍板）

把游戏既有视觉向**启动画面/启动动画的画风**返工：

- **唯一画风基准**：`assets/boot/splash_hero.png` 与 `assets/boot/menu_bg.png` 呈现的**电影感写实 3D 夜景校园**——深墨蓝夜空、暖金色校名与门楣灯带、暖黄路灯纵深、湿润沥青镜面反光、薄雾与暗角、写实 PBR 石材/瓷砖/金属/木/玻璃/树冠材质；整体如电影过场，不是简化低模/平涂/卡通。文字细则见 [`docs/art-style.md`](art-style.md)。
- **启动画面只作画风、质感、光影与氛围参考**，**不作布局、建筑形制或校门样式依据**；楼名、位置、尺寸一律以冻结表与北校区平面示意图为准。
- **应用范围**：后续阶段 + 已验收全部返工——`P2-1~P2-7` 已验收建筑（东门/传达室、三栋教学楼、光明院、服务大楼、图书馆等）与 `P3-1` 主路网/铺地/路缘/标线/场地模块均纳入返工总范围。
- **昼夜口径**：**保留现有昼夜循环**（清晨/白天/黄昏/夜晚时间系统与玩法时段不改），只把材质、光照、后期、天气与细节向写实电影感靠拢；**不固定成全夜景**，夜景是画风基准氛围。

## 2. 本提示词的首批交付（先做这一个批次）

本次先做**批次 A：P3-1 主路网/铺地/标线画风返工样板**，不要直接动 P2 建筑或 P3-2：

1. 按 `docs/art-style.md` 与 `docs/scene-wiring-audit.md` 复核 P3-1 现状（路网、Ground、缘石/篦子/井盖/修补块、东门标线、共享材质/着色器与昼夜光照）。
2. 在**不改冻结布局、碰撞、节点名/资产名、玩法时段、审计硬判据**的前提下，对上述表面材质、着色、光照/反射/雾/后期等做写实化返工，让画面在夜景/黄昏/清晨至少明显向启动画面的质感靠拢（保留昼夜循环；不靠堆高面数或 4K 贴图）。
3. 交付前复跑并记录：
   - `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` 0 error、`dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo` 全绿；
   - `--audit` 不新增红（当前基线 `SCENE_AUDIT_PASS checks=241 na=1 failures=9`，仅剩旧宿舍 9 条挂 P5-1 不得动）、`SPIKE_PASS`/定向走点不回归、`python art\tools\check_no_code_geom.py` 不升、`python tools\check_local_paths.py` 绿；
   - 截图：至少夜景、黄昏、清晨/白天与日间近景各一张（建议 `reports/art-rework-P3-1-*.png`），并与 `assets/boot/splash_hero.png` / `menu_bg.png` 的质感/色光方向做对比说明；
   - 报告：`reports/relayout-stages/ART-Rework-P3-1.md`，写清改动文件/材质/着色/光照参数、旧→新对照、读数、截图路径、遗留与是否建议继续下一批。
4. 完成后立即停下汇报 `ART-Rework-P3-1 DONE` / `BLOCKED` + ≤120 字摘要，等待验收；**不要自行开始 P2 建筑或 P3-2**。

> 批次 A 通过验收后，再由验收方按 `docs/art-style.md` §5 分批派后续：建议依次为 P2-1 东门/传达室 → P2-2/P2-3 三栋教学楼 → P2-4R/P2-5 光明院 → P2-6 服务大楼 → P2-7 图书馆；每栋仍需保持节点/资产名、碰撞、冻结尺寸与审计。

## 3. 必读文档（按序）

1. `docs/agent-contract.md` — 治理契约；**只读禁改**。
2. `docs/index.md` — 文档总索引与权威顺序。
3. `docs/north-campus-only.md` — **只做北校区（老校区）**；严禁引入南校区（迎宾大道 199 号/2022 新校区）任何图片、航拍、平面图、楼名、数据作参考/对照/调研结论/生图提示词；汇报必须自检「本汇报仅涉及北校区，未引用南校区资料」。
4. `docs/art-style.md` — 画风基准与已拍板口径（重点 §2–§5）。
5. `docs/external-assets.md`、`README.md`（顶部口径/当前进度/建模政策）、`ARCHITECTURE.md`（顶部口径/§7 资产管线）。
6. `reports/old-campus-relayout-plan-2026-12-30.md`（v1.3）、`reports/relayout-coordinates-freeze-2026-12-30.md`（v1.1，§9 用户裁决）。
7. `reports/relayout-prompts/00-index.md`、`ACCEPTANCE.md`；`reports/relayout-stages/P3-1.md`（最新验收）及 `P2-1.md`~`P2-7.md`（涉及批次 B 时必读）。
8. `docs/scene-wiring-audit.md`（审计基线）、`reports/README.md`（当前 vs 历史分层）。
9. 启动画面素材与实现：`src/UI/BootSplash.cs`（只读理解，本任务不改它）、`assets/boot/splash_hero.png`、`assets/boot/menu_bg.png`、`reports/boot-splash-cover-impl-2026-12-31.md` §1.8。

## 4. 当前项目状态快照（2027-01-01，最新整理提交）

- **进度**：校园按北校区重排：P0 3/3、P1 4/4、P2 8 行（含 P2-4R）、**P3-1 主路网+标线 PASS**；原计划 38 + P2-4R = **实际 39 子阶段**。下一步原路线为 P3-2（但本任务是画风返工，不派 P3-2）。
- **最新验收（P3-1）**：Rebuild 0 error / 31 warning；xUnit 907/907；定向 headless 116/116、0 失败；`SPIKE_PASS built=1800 waypoints=11`；`DORM2FR 6/6`、`CANTEEN 5/5`、`LIBRARY 7/7`、`DORM2F_ROOM 2/2`、`CLASSROOM 4/4`；审计 `SCENE_AUDIT_PASS checks=241 na=1 failures=9 groups=48/48`；几何/本地路径门控绿。
- **全量 P1a 挂账**：并行 UI 改动使 `devtools/P1aSelfTest.cs` 的 `TestP1eHud` 抛 NullReferenceException（非重排阶段引入）。**禁止修改/回滚并行 UI**；验收用临时定向门控（如 `P31_ACCEPT=1`/`P27_ACCEPT=1`，先备份 `P1aSelfTest.cs`，跑完恢复原文件并确认最终树无门控残留）并挂账「并行 UI 修复后由 MainAgent 复跑全量 P1a」。
- **已知旧视觉残留（非本批默认范围，但返工 P2/P3-1 时不要误删）**：旧前庭格子铺装 `Vis_WetForecourt`（AUD-811 锁定，P3-2/P3-5 处理）、旧水磨石广场、旧田径场、旧停车场与白车、旧人工湖/驳岸/栈桥、旧树列/旧灯柱、旧植被排除区；蓝田路东北角待 P4-5 孔子像底座覆盖；风通路名称按 U5 暂记；示意环线 0.90m 无碰撞。
- **关键冻结值（不得改）**：Ground x[−112,76] z[−135,44]；东门开口 x[45.42,50.66] z=36.89；西门 x[−78.03,−74.73] z=35.72；龙门路 x=46.98 宽3.11 z4.28→36.89；蓝田路 z=−4.46 宽3.11 x−41.15→45.42；教学南步道 z=6.02 宽2.72 x−42.32→33.78；三栋教学楼中心 z=2.51（腾 −30.30/鸿 −4.37/汇 21.68）、进深 4.23–4.31；光明院 (39.11,−34.45) 24.65×12×2.52；服务大楼 (64.64,−15.91) 14.75×12.03 L 形；图书馆 (−30.77,−9.41) 20.77×6.79 L 形；田径场 (0,20) 76.87×25.23。
- **关键节点名（审计按名取件，不得改名）**：`MainRoad_Collider`（名沿用=龙门路主段）、`MainRoad`、`LanTianRoad`、`JiChunRoad`、`FengTongRoad`、`Path_Teaching`、`Ground`、`Path_*`、`Site_CurbLine`、`Site_DrainGrates`、`Vis_RoadMarkings`/`Vis_StopLine`/`Vis_Crosswalk_*`、`Library`/`Library_Collider`/`NamePlaque_Lib`、`DormitoryBuilding`、`Canteen`、`TeachingBuilding`/`Teaching2/3` 等；改任何名/层级须同步审计并先行报告。

## 5. 画风返工规则（实现口径）

- **可改方向**：材质/着色器参数与贴图（共享图集/PBR/法线/粗糙度/金属度）、灯光色温/强度/范围、雾/反射/曝光/色调映射/后期、表面细节（如湿沥青反射、石/瓷砖/金属质感、树冠材质）——在现有资产管线与性能预算内实现。
- **不可做**：不新增 `GeometryKit.Box/Cylinder` 等视觉代码几何（门控只许降不许升）；不内嵌贴图到每件 GLB；不引入未登记外部素材（须按 `docs/external-assets.md` 先登记再入库，禁止 GPL/AGPL/NC/ND/来源不明）；不改布局/尺寸/碰撞/玩法数值/剧情时段/存档结构；不改并行 UI 文件；不生成 release 包/keystore；不 commit/push（除非验收方另行指示）。
- **资产管线**：Blender 源在 `art/src/<category>/*.blend`；导出统一 `python art/tools/export_kit.py --no-tex`（1 unit=1 m、pivot 底面中心、正面 -Z、禁止非均匀缩放、单件 ≤2 材质槽、`--no-tex`，记录源/输出/命令/SHA256）；贴图最大边 ≤1.5m 用 1024²、>1.5m 用 2048²（走 `--tex-max`）；`AC_*` 六张 CC0 地面图保持无损（AUD-551）；模型贴图 VRAM 压缩（BC7/BC5）。
- **性能**：桌面端不劣于 P0-2 基线（`reports/relayout-baseline-2026-12-30.md`）；移动端按既有预算；FPS 不低于基线 −2%；不靠删图上要素、放宽审计或删测试达成效果。
- **环境**：`dotnet` 在 `%USERPROFILE%\.dotnet\dotnet.exe`（设 `DOTNET_ROOT=%USERPROFILE%\.dotnet` 并加入 `PATH`）；Godot console `%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`；Blender 5.3 `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`；跑 Godot 前先执行 `%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe start-server`（否则 `--import` 可能挂起）。截图参考 `devtools\P1LibShot.cs` / `P26CanteenShot.cs` / `P31RoadShot.cs` 模板；新增截图入口须在 `devtools\DevToolsEntry.cs` 注册。

## 6. Git 与工作区状态（必须遵守）

- **HEAD 已含最新整理提交**：用 `git log -1 --oneline` 确认，提交信息为 `feat(relayout): P0-P3.1 north-campus relayout and docs/art baseline`（本地提交，未 push）。
- **工作区仍有并行 UI 的未提交改动，禁止修改/回滚/暂存/清理**：
  - `M assets/boot/menu_bg.png`、`M assets/boot/splash_hero.png`
  - `M devtools/Dd3dDebugOverlay.cs`
  - `M project.godot`
  - `M src/UI/BootSplash.cs`、`M src/UI/HudCanvasBuilder.cs`、`M src/UI/MainMenuPanel.cs`
  - `?? reports/boot-splash-cover-impl-2026-12-31.md`、`?? reports/boot-splash-cover-review-2026-12-31.md`
  - `?? src/UI/MenuItem.cs(.uid)`、`?? src/UI/MenuSkin.cs(.uid)`
  - 另有被忽略的 `reports/boot-splash-gui.*`、`reports/main-menu-gui.*` 等，同样不要动。
- 禁止 `git add -A` / `git add .` / `git reset` / `git checkout -- .` / `git clean`；不得把并行 UI 改动混入返工提交；本任务默认**不 commit、不 push**，除非验收方明确批准。需要截图/生成报告直接落 `reports/`（纳入版本库的图片用 `git add -f` 由验收方决定，当前任务只落盘）。
- 本任务开始前先 `git status --short` 记录基线；如果与上面不一致，先停下报告，不要覆盖他人改动。

## 7. 汇报要求

- 报告路径：`reports/relayout-stages/ART-Rework-P3-1.md`（首个批次）；后续批次按验收方指定的同目录文件命名。
- 必须含：改动与旧→新对照、材质/光照/后期参数、截图（含夜景+非夜景对比启动画面）、build/xUnit/定向 headless/审计/门控读数、文档/资产 SHA256（若重导）、性能对照、遗留与风险、**北校区自检句**。
- 结尾：`ART-Rework-P3-1 DONE` 或 `BLOCKED` + ≤120 字摘要；遇到口径/冲突/需改冻结值的地方立即标 `BLOCKED` 等验收方，不擅自决定。

## 8. 第一条回复要求

开始前先简短报告你将读的文档/检查的现状（不要复述本提示词全文）；读完 `docs/index.md`、`docs/art-style.md`、`docs/north-campus-only.md` 与 `P3-1.md` 后，先给出批次 A 的具体返工清单（文件/材质/光照/截图机位/风险），再开始实施。**不要先写代码再补文档。**
