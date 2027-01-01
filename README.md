# Dormitory Notes · Godot 迁移仓

> 治理规范：[ReSerendipity/.github/governance](https://github.com/ReSerendipity/.github/tree/main/governance)

《住校手记》Godot 引擎迁移线。立项依据与长线计划见 Unity 仓 `docs/GodotMigration-Plan.md`（拍板结果 §8：P0 先行 / 全量后冻结 Unity 线 / 不要求旧档兼容 / 独立仓库）。
- docs 总索引：[docs/index.md](docs/index.md) · 画风基准：[docs/art-style.md](docs/art-style.md) · 治理契约：[agent-contract.md](docs/agent-contract.md) · 场景审计：[scene-wiring-audit.md](docs/scene-wiring-audit.md) · 重排进度：[00-index.md](reports/relayout-prompts/00-index.md)。
- 许可：[LICENSE](LICENSE)（专有，All rights reserved；第三方组件按各自许可文件独立授权）。

> **⚠️ 校园布局口径（2026-12-30 起，覆盖此前全部校园布局文档与描述）**
> 校园按**上犹中学北校区（老校区）平面示意图**重排：**楼名、位置、相对比例、尺寸（含建筑进深）一律照图**（含田径场、食堂按图放大）；**只做北校区**。唯一计划：[reports/old-campus-relayout-plan-2026-12-30.md](reports/old-campus-relayout-plan-2026-12-30.md)（**v1.3**，P0–P6 逐阶段停等确认）；**数值唯一真源**：[reports/relayout-coordinates-freeze-2026-12-30.md](reports/relayout-coordinates-freeze-2026-12-30.md) v1.1（§9 用户裁决：地面扩至 x[−112,76]×z[−135,44]，全建筑含进深按图，东门 (48.04,36.89)、西门 (−76.38,35.72)、田径场 76.87×25.23 @(0,20)、服务大楼 14.75×12.03 L 形 @(64.64,−15.91)）。**此前本仓关于校园布局的文档 / 描述（南门主轴、未名湖、停车场等）一律作废，仅作历史存档**；实现阶段按计划逐条重接。
> ⛔ **北校区专属（2026-12-31 补充硬规则）**：**只做北校区（老校区，上西村路 66 号）；南校区（迎宾大道 199 号，2022 新校区）不参与项目**——禁止把南校区的平面图、航拍、照片、楼名、面积/层数数据用作参考、对照、调研结论或生图提示词；联网调研与所有子代理同样必须剔除南校区内容，不得写「用南校区做外观参考」。详见 [docs/north-campus-only.md](docs/north-campus-only.md)。
> 🎨 **画风基准（2027-01-01 用户指令）**：游戏画风以**启动画面/启动动画**为准——`assets/boot/splash_hero.png` / `assets/boot/menu_bg.png` 呈现的电影感写实 3D 夜景校园（深墨蓝夜空、暖金校名与灯带、暖黄路灯、湿沥青反光、薄雾暗角、写实 PBR 材质与树冠）；**旧「风格化低模（C 方案）」画风作废**（`docs/art-style.md`）。启动画面只作画风/质感/光影参考，**不作布局/建筑形制依据**（布局仍以冻结表+北校区图为准）；**2027-01-01 已拍板**：应用范围＝后续阶段＋已验收全部返工（P2-1~P2-7 建筑、P3-1 路面纳入）；**保留昼夜循环**，只提升材质/光照/后期写实度，不固定全夜景。返工按阶段专项批次排期。

## 当前进度与读数（2027-01-01）

- **校园按北校区重排**：P0 3/3、P1 4/4、P2 8 行（含 P2-4R）全部 PASS、**P3-1 主路网+标线 PASS**；实际 39 子阶段（原计划 38，P2-4R 为修订增补）。当前停在 P3 段内，下一步 **P3-2 田径场按图放大（待用户确认）**；详见 [reports/relayout-prompts/00-index.md](reports/relayout-prompts/00-index.md)。
- **最新验收读数（P3-1，2027-01-01）**：Rebuild **0 error / 31 warning**；xUnit **907/907**；定向 headless **116/116、0 失败**；`SPIKE_PASS built=1800 waypoints=11`；`DORM2FR 6/6`、`CANTEEN 5/5`、`LIBRARY 7/7`、`DORM2F_ROOM 2/2`、`CLASSROOM 4/4`；审计 **`SCENE_AUDIT_PASS checks=241 na=1 failures=9`**（仅剩旧宿舍 9 条旧账挂 P5-1；旧主轴/S15 8 条旧账已由 P3-1 清绿）；几何/本地路径门控绿。
- **全量 P1a 挂账**：并行 UI 改动导致 `TestP1eHud` NRE（非重排阶段引入）；各阶段用临时定向门控 + 恢复原文件验收，最终树无门控残留；待并行 UI 修复后由 MainAgent 复跑全量 `P1A_PASS`。未回滚/未修改并行 UI 文件。
- **文档分层**：[docs/index.md](docs/index.md)（权威顺序/总索引）、[reports/README.md](reports/README.md)（报告目录：当前重排 vs 历史存档）。

## 历史读数（2026-12-19 桌面端复核，仅存档，非当前状态）

- 构建：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` → 0 错误 / 30 条 addon 警告（`addons/dialogue_manager` 第三方可空性；`src/` 与 `devtools/` 均 0 条）。
- xUnit：772/772（`tests/DormitoryNotesGodot.Tests.csproj`；含 addon 双副本哈希一致性与 `.bak` 备份恢复测试）。
- headless：`P1A_PASS checks=1332`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True` + `DORM2F_WALK 4/4`（2026-12-22 B1 宿舍垂直切片：+1 条复验#6 教学楼地板 Terrazzo 材质判据）。
- **发布边界拆分（2026-12-18）**：自检/审计/截图/QA 工具已拆到独立程序集 `devtools/DormitoryNotesDevTools.csproj`（Debug 构建自动带出；Release/导出不编、不入包），主程序集只留 `src/Core/DevToolLoader.cs` 反射入口。Release 输出无 `DormitoryNotesDevTools.dll`、主 DLL 无工具类型；`tools/verify.ps1` 与 CI 已加同口径门禁。
- **存档健壮性（2026-12-18）**：原子写 + `.bak` 自动恢复（主档损坏或缺失时用上一份 `.bak` 重建主档；写回失败不虚报成功且不覆盖好 `.bak`）；读档还原期间锁自动存档，时段事件不反写自动槽。
- 场景审计：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`（2026-12-19 外观审查修复：AUD-261 具名 NPC 身高/胶囊 1.70m）。
- gdUnit4Net 集成轨：4/4（1 纯逻辑 + 3 Godot 运行时冒烟）；测试工程在构建前自动为 `builds/`、`reports/` 生成嵌套 `project.godot` 跳过标记，避免打包扫描大目录与被占用日志。
- 画质：默认 Medium（HQ-10）；2026-12-13 VIS-01 基准：Arc 核显 1920×1080 High 34.5fps / Medium 41.1fps / Low 65.3fps，详见 `reports/` 与交付报告。
- VIS-02：Medium/High 均挂 PostGrade，Low 不挂；Medium 阴影改 2 splits / 20m。ART-01 后（六个减面 NPC）两次热跑 `--p22-perf --quality=Medium` 17.96/18.26ms（55.7/54.8fps、dc 557、prim 1,134,034、VRAM 1797MB）；全量 HQ NPC 版本曾 23.9–24.4ms（41fps），已用 25% 减面 + 28m 可见距离压回。High 保持 4 splits / 70m。
- **CTL-04 改键面板（`63edf7a`）**：前进/后退/左移/右移/冲刺/跳跃/蹲/交互/对话推进/切视角 10 个动作可改键盘主键；Esc 保留、同键冲突整条拒绝并提示占用者；`ui_settings.cfg` 新增 `keybindings` 段，启动在建场景前读入。手柄按钮/摇杆轴保持默认。xUnit +14、P1A +13。
- **DLG-04 旁白/历史/跳过/自动（`f7dc860`）**：`ContentDrafts.Line` 单一入口把「他…：「…」」混写句拆成 `Narration` + 台词，纯第三人称动作句转旁白（199 行 POV 混写清零）；空 speaker 按「旁白」灰字渲染并加独立 beat 条。历史环形缓冲 50 条（模态 H 打开）；跳过只对已读脚本开放；自动推进按字数 1.6–5.0s，历史打开时暂停。xUnit +10、P1A +11。
- **CTL-02 脚步层/滑步（`be6ad4b`）**：`FootstepDriver` 按实际位移落脚步（走/蹲 0.45m、跑 0.88m）并发布起跳/落地沿；音效槽 8→12（走/跑/起跳/落地）。跑姿倍率上限 3.2×→3.64×，`--p22-shot --p22-stride` 实测 run slip 0.02m/s（支撑相约 1cm），walk 0.00；蹲速探针按真实 0.9m/s 复测。xUnit +8、P1A +3。
- **ART-01 具名 NPC 绑骨（`ba55de1`，部分）**：六名 NPC 改用已验收的主角 v4 HQ 骨架（67 骨、idle/walk/run 7 动作、1.70m）；六套外观按「制服乘色 + 4 档发色 + 6 档肤色」区分，衣物染色走 y 遮罩 shader，不染鞋子/脸。碰撞胶囊按视觉体宽重算（2026-12-19 修：h=1.70、r≈0.29；旧读数 h≈1.45 为半身缩放 bug 期）。`--art01-shot` 出正/背/侧 + 走姿近景四张。**遗留**：发型几何仍共用同一 bob，AUD-257~260 已改判 rigged 路径。
- **DLG-06 台词冻结（`01d1bf4`，部分）**：`ContentDrafts.TextVersion=2026-12-13.1`；清掉最后一条「拖着，停顿」残句；新增 19 份脚本终稿体检（无 TODO/占位/待补/半句结尾）。文学审校仍候人工。
- AUD-02：设置面板新增主/音乐/音效三档滑杆（0..1、步进 0.05），写 `user://ui_settings.cfg`；AudioManager 环境声走 Music、单发走 SFX 代码总线。
- DLG-05：对话选项从 4 行扩到 6 行（框高 370），键盘 1–6、手柄十字键/肩键可选；仍不滚动，超过 6 条才丢弃。
- PERF-01：新增诊断开关 `--perf-no-shadows/-ssao/-glow/-postgrade/-fog`；Arc 1920×1080 Medium 拆解见交付报告，阴影 −4.0ms、SSAO −1.4ms、辉光 −0.9ms，后期/雾方向相反未定论。
- PERF-02：移动端 `Engine.MaxFps=60`；RMX5010 出生点静置从未锁帧 5 分钟 Thermal 3 降到锁帧 10 分钟 Thermal 2（电池 38.7°C），仍未回到 NONE。
- ART-02 续：Cowork 3D 生成书桌生活件（台灯/课本/搪瓷杯/笔筒/便签/充电线，3808 tris），GLB 接入 203 `DeskPropSet`；Cowork 2D 生成 1024² 旧校园海报贴到北墙 `WallPoster203`；教室后墙 `ClassroomBoardArt` 贴“学习园地”板报；`p1d`/`p1g` 机位复验，P1A/audit 保持绿。
- 一键复跑四条链：`powershell -File tools/verify.ps1`（详见本文「运行」节）。


## 建模政策（2026-11-28 起，硬约束；2026-12-02 S18 收口；2026-12-27 外部素材口径修订；2027-01-01 画风基准见 [docs/art-style.md](docs/art-style.md)）

- **画风基准**：所有新建/返工的模型、贴图、材质与灯光以 [docs/art-style.md](docs/art-style.md) 为准（启动画面的电影感写实 3D 夜景校园）；旧「风格化低模」C 方案已作废；面数仍按移动端预算控制，不把低面数等同于平涂低模。
- **视觉几何走 Blender 收编**：自建件与现成外部 3D 素材都先在 Blender 整理（口径见下）再导出 GLB 进 `assets/art/models/<category>/`；外部素材的许可、登记与收编流程见 [docs/external-assets.md](docs/external-assets.md)。C# 只保留碰撞体、语义区、锚点、合批与灯光。
- **收口现状（2026-12-24 复核，含未提交的 B0–B6）**：223 件 GLB / 187.5 MB / 60 个 `.blend` 源文件（cls·dorm·hall·npc·teach·lib·cant·gate·veg·site·_sample 等）/ 38 张图集，覆盖教室、宿舍 203、水房·门厅、教学楼壳与立面、图书馆、食堂·门卫·校门、植被、场地道路广场、围墙操场停车场、湖与市政件。
- **剩余代码几何 1 处 / 1 个文件**（`src/CampusSpike.cs` 1 = `SouthGate_BeamMesh` 不可见贴图载体；`src/PlayerAvatar.cs` 0；B1 后 39 处，B2 立面收口、B3a/B3b/B3c/B3d、B4a 操场跑道/草皮、B4b 广场圆盘、B4c 湖面/芦苇、B4d 南门柱/名碑/灯头、B4e 铺地/地坪逐步重冻；B6 删 `WGlowD_0/1`、`WGlowT_0..13`、`DuskPane_<i>`、`Canteen_RoofTrim` 共 5 处 `GeometryKit.Box(` 构造点（换 `facade_residual_s72.glb`），hits 6→1，仅剩承载 `GateConcrete`(CC0 Concrete030) 使用账的不可见梁体；B3a 删的 CapsuleMesh/SphereMesh/CylinderMesh/BoxMesh 四件套、B3b 的 8 个 BoxMesh、B3c 的 19 个 BoxMesh、B3d 的 22 个 Cylinder/Sphere/Torus、B4b 的 3 个 `GeometryKit.Cylinder(`、B4c 的 `WaterSurface`/汀步石 `SphereMesh`/18 株 `Reed_` 均不在旧护栏 `GeometryKit.Box(` 口径内），按文件计数冻结在 `art/tools/code_geom_baseline.json`。**提交前跑 `python art\tools\check_no_code_geom.py`**：只许降不许升；白名单（纯碰撞/自检/取证）为 `devtools/P1aSelfTest.cs`、`devtools/P22GateShot.cs`、`src/World/PropColliders.cs`（前两项已随工具拆出到 `devtools/`）。
- **B0 全量视觉代码几何基线（2026-12-24，B6 后读数）**：旧护栏只覆盖 `GeometryKit.Box(`（B0 时 44 处，B1 后 39 处，B2/B3a/B3b/B3c/B3d 后 34 处，B4a 后 28 处，B4d 后 26 处，B4e 后 20 处，B5a/B5b 后 8 处，B5d 后 6 处，B6 后 1 处）。全量扫描 `src/**/*.cs` 命中 **79 处**（B0 时 173 处，B4a 后 130，B4b 后 127，B4c 后 124，B4d 后 122，B4e 后 115，B5a 后 104，B5b/B5c 后 99，B5e 后 98，B5d 后 84，B6 后 79）＝`GeometryKit.StaticBox(` 碰撞 66（不算缺陷）＋非碰撞 13＝内容/锁定/兜底/特效 **8 处**（B0 时 101 处，B1 后 96，B3a 后 80，B3b 后 74，B3c 后 70，B3d 后 64，B4a 后 58，B4b 后 55，B4c 后 52，B4d 后 50，B4e 后 43，B5a 后 33，B5b/B5c 后 28，B5e 后 27，B5d 后 13，B6 后 8）＋工厂/合批器/占位排除 5 处；8 处分类：可见低质模型 **0**、降级/兜底 **0**、被审计锁定 **1**（`SouthGate_BeamMesh` 不可见贴图载体，B6 固化保留）、有意特效/贴花 **7**（逐条见 `reports/archive/blender-migration/B0-visual-geometry-baseline.json`；B6 后重冻值见 `art/tools/code_geometry_baseline_v2.json`）。**报告模式复跑 `python art\tools\audit_code_geometry.py`**（默认恒 exit 0，不破坏旧 CI；`--check` 才按新基线 `art/tools/code_geometry_baseline_v2.json` 判红，`--update-baseline` 重冻）。统计口径、全量清单、审计锁与各批验收建议见 `reports/archive/blender-migration/B0-visual-geometry-baseline.md`、`B0-audit-locks.md`、`B0-acceptance-plan.md`，执行记录见 `B1-dorm-vertical-slice.md`、`B2-teachings-and-facade.md`、`B3a-indoor-guards.md`、`B3b-breakfast-window.md`、`B3c-errand-posts.md`、`B3d-supplies-flagpole-battery.md`、`B4a-playground-track.md`、`B4b-plaza-terrazzo.md`、`B4c-lake-water-stones-reeds.md`、`B4d-south-gate.md`、`B4e-paving-forecourt.md`、`B5a-outside-ring.md`、`B5b-south-edge-dirt-bands.md`、`B5c-classroom-pilot-props.md`、`B5e-wing-glow-panes.md`、`B5d-dead-fallback-cleanup.md`、`B6-legacy-audit-lock.md`。
- **贴图导入**：`assets/art/models/**` 全部 `compress/mode=2`（VRAM 压缩 / BC7，法线图 `normal_map=1` 走 BC5，mipmap 保持开）；`assets/art/surfaces/AC_*` 6 张 CC0 地面图按 AUD-551 保持**无损**（压缩会在整片路面/广场上出带状）。改口径：`python art\tools\set_tex_import.py --apply` 再 `godot --headless --path . --import`，源图不动、可 `git checkout` 回退。收口实测显存 5535 → **1922 MB**（models 297 张 → 2026，再 `assets/art/textures/**` 33 张图集 → 1922）。
- 口径总账与风险（S00–S18）：[reports/archive/blender-migration/FINAL.md](reports/archive/blender-migration/FINAL.md)；**B0–B6 全阶段最终验收摘要与提交前检查清单**：[reports/archive/blender-migration/B0-B6-final-summary.md](reports/archive/blender-migration/B0-B6-final-summary.md)。
- Blender 源文件必须入库 `art/src/<category>/*.blend`（60 个，逐批复现命令见各批 `Sxx-report.md`/`B*.md` §可重跑命令）。
- 单位 1 unit = 1 m、pivot 在底面中心、正面朝 -Z、**禁止非均匀缩放**（教学楼 `_teachingScaleRoot` 1.25× 在资产化时撤掉）。
- 材质走 glTF PBR（albedo/normal/roughness/metallic/AO），单件 ≤2 槽、实例共享（AUD-541）；重复件须"单 mesh 单材质"以便 MultiMesh。
- 碰撞不用 trimesh：由代码包围盒/凸包表驱动 `StaticBody3D`；AUD 计数判据随批次按实测改口径。
- 存量盘点与迁移批次：[reports/archive/legacy/modeling-audit-2026-11-28.md](reports/archive/legacy/modeling-audit-2026-11-28.md)（436 处代码调用点 / 1979 mesh）。
- 迁移执行：[reports/archive/blender-migration/README.md](reports/archive/blender-migration/README.md)（19 个会话的派工包，先读 `PIPELINE.md`）。

## 历史阶段记录（2026-11～12 月，按时间倒序，仅存档；当前口径见文首「当前进度」）

> 以下为旧迁移/体验批的流水记录，其中旧布局（南门主轴/未名湖/停车场）与旧低模画风描述均已被 2026-12-30 北校区重排及 2027-01-01 画风基准覆盖；保留仅作考据，不再作为当前执行依据。

- **M7CG 质量样板间·教室（2026-11-28）**：按 [质量样板间决策](reports/archive/legacy/quality-bar-and-classroom-pilot-2026-11-28.md) §4
  阶段 1–3 落地教学楼 1F 西端教室——楼壳上切两跨**真窗洞**（局部 1.9×1.6，窗心 y=2.4）与 1.0×2.1 教室门，
  三面隔墙/吊顶/横梁/绿墙裙/黑板+木框+粉笔槽/投影幕（深色幕框）/讲台/24 座 4 列×6 排课桌椅/窗下书包柜/
  教师柜/清扫柜/板报/课程表/荣誉栏/挂钟/生活件；座位子件走 VisualMeshBatcher 合批（2 draw），
  碰撞逐桌逐椅留名。教室两格换**透明玻璃**（立面玻璃 111→109，框 666/台 111 不变），
  门头压梁按窗洞切断（原 18.6m 通长梁会横穿两窗）。新增语义区 `TeachingBuildingClassroom`、
  `ClassroomDoorKey` 门锚点、两盏教室吊灯 + 白天补光（07:30–17:30 满档、夜里归零）。
  五机位验收图：`reports/p1g-g1-door-0910.png` / `g2-podium-0912` / `g3-backrow-0914` /
  `g4-window-1200` / `g5-night-2100`；判据 `--p1g-shot` 门控。
  **S04（2026-11-29）教室家具已资产化**：S01–S03 的 15 件 cls kit glb 替掉灰模盒体
  （24 桌 + 24 椅各 1 个 MultiMesh=2 draw、讲台/黑板/三类柜/门套/门扇/两樘窗/两盏吊灯），
  碰撞改由 `PropColliders` 读 `.colliders.json` 生成（24+24 逐件留名 + 讲台/柜/门扇）。
  门禁：build 0 错（36 警告基线）/ audit `210·48 组 na=1` / `SPIKE_PASS built=1925` /
  `P1A_PASS checks=1093`（新增桌椅资产来源 + 玻璃共享材质两条判据，行走路线绕开敞开门扇真实碰撞）。
- **S07（2026-11-29）水房 + 门厅走廊已资产化**：hall kit 7 件 glb（长条水槽/鹅颈龙头×3/立管横管卡箍/
  公告栏/信箱墙/消防栓箱/楼梯扶手一段×6）替掉水房三台盥洗柜代码盒与走廊栏板/公告板盒体；
  1F 门厅隔墙新增信箱墙 + 消防栓箱（PropColliders 可挡人），交互节点 `Dorm2F_Water_Cabinet_i`
  原位保留。AUD-285/AUD-521 判据按资产化改口径（扶手段数 6、碰撞盒尺寸角度原样）。
  门禁：build 0 错（36 警告）/ xUnit 602 / audit `210·48 组 na=1 failures=0` /
  `SPIKE_PASS built=1935` / `P1A_PASS checks=1093`；取证 `--p1h-hall` 四机位。
- **S08（2026-11-29）学生校服三套已资产化（废运行期 ribbon）**：Blender 贴壳建模
  夏/秋/体育三套 `uni_*.glb`（各 ≤3.5k tris、单材质共用 `npc_uni_atlas` 2K、只含衣服），
  骨骼名/层级/rest 对齐 Kenney character-a.fbx；命名学生挂接时把 `MeshInstance3D.Skeleton`
  指向学生现有 `Skeleton3D`（复用 walk/idle），蒙皮件不进静态合批（AUD-541 口径）。
  Kenney 12 款 FBX 导入开关 `import_as_skeleton_bones` 打开（原 false 会把骨节点拍平成
  Node3D、且首骨名随文件变化）；运行期 ribbon（`PlayerAvatar.AddPantsStripe`）与
  `--p22-stripe` 探针一并删除，白条改为几何压条。
  门禁：build 0 错（36 警告）/ xUnit 605 / audit `211·48 组 na=1 failures=0` /
  `SPIKE_PASS built=1935` / `P1A_PASS checks=1094`（新增 AUD-260 与 P1a 校服挂接两条判据）；
  取证 `--p1i-uniform`（三室友正面/侧面 + 走/站/起立九张姿态图）。
- **S10（2026-11-29）教学楼外壳 B + 集成**：新增 `teach_partition`（门厅隔墙+教室三面墙，648 面）/
  `teach_stairs`（主楼梯含 3mm 踏步倒角+防滑槽，1052 面）/`teach_hall_ceiling`（门厅吊顶+梯井洞+
  灯孔+风管，328 面），连同 S09 六件外壳一起重导出；`BuildingWithDoor` 加 `visualFromAsset`
  开关（跳过外壳视觉三角面、碰撞逐面不动），六件外壳 + 三件室内按真实坐标落位。
  **撤销 `_teachingScaleRoot` 的 1.25×**（缩放根退化为单位阵），教室全部世界坐标与
  `CLASSROOM_WALK`/门洞断言换算为真实坐标（隔墙视觉盒撤除、`_Body` 碰撞保留）。
  门禁：build 0 错 / xUnit 605 / audit `211·48 组 na=1 failures=0` /
  `SPIKE_PASS built=1939` / `P1A_PASS checks=1094`（CLASSROOM_WALK 4/4）；
  取证 `--p1t-teach`（南立面 09:00 / 门厅内 / 走廊内）。详见 `reports/archive/blender-migration/S10-report.md`。

- **P7 批 1（2026-11-17）**：Kenney Blocky 学生真模型 12 款（命名 NPC 主分支轮转+胶囊兜底）
  + FBX 动画库解扣（walk/idle 驱动）；判据 AUD-255~259。
- **P7 批 2（2026-11-17，七段一段一提交）**：校园布局全量还原——操场/停车场/图书馆/
  围墙+校门+翻墙交互（E2 实机路径）/二三号楼+走廊体积+室内门卫 6 名（AUD-501 转真）/
  玩家房间家具/路灯语义真位（D14 替位撤销）；built 933→1488；审计 43→48 组
  （na 2→1，仅剩 AUD-582 永久 NA）；落位残差与销账清单见验收报告 §二十一/§二十二。
- 候用户：Play 亲手走一圈（新校区观感/翻墙交互/帧率）；批 3 剧情量产候拍板另立。（2026-12-30 起该布局已作废，改按北校区平面图重排，见文首口径）
- 2026-11-17：**批 3 立项计划书立卷**（剧情内容量产：3a 关系系统+日常钩子 / 3b 种群调度 /
  3c 线索系统 / 3d 学期口径 / 3e 主线+E5 / 3f 场景内容件，候拍板 P8-1~P8-7）：
  [reports/archive/legacy/p7-batch3-narrative-proposal-2026-11-17.md](reports/archive/legacy/p7-batch3-narrative-proposal-2026-11-17.md)。
- 2026-11-18：**批 3 机制三批落地**（P8-1/2/3/6 立项执行；3d 定 A 保持 8 天压缩、3e 候拍板）：
  3a 关系系统+12 段台词初稿（候审改）、3b 种群 22 人+疏离三表现收敛版、3c 线索系统（真 4+假 4+
  佐证行）、3f 场景内容件（车辆×7/宣传栏/单杠/电池×4）；built 1864、P1a 1065、审计 186/48 组。
  详见验收报告 §二十三。
- 2026-11-20：**批 3e 主线+E5 收口**（并行会话完成+本会话验证，验收报告 [p7-3e-closeout-2026-11-20.md](reports/archive/legacy/p7-3e-closeout-2026-11-20.md)）：
  结局判定对齐 GDD §12 五轨制（有人陪着→崩溃边缘→臆想回响→正常发挥→麻木收束，E2 逃离降级佐证）、
  E5《回响》正式轨、考前夜三选一（day7 熄灯）、压抑事件表 ×4；四条基线复跑全绿
  （Rebuild 0 错 / xUnit 573 / audit 210·48 组 na=1 / SPIKE built=1873+P1A 1074）。
  **未决**：Replay 路径 E5 挡回残留（缺口 E5-R1，一行修）；台词初稿候审改。
- 2026-11-18：**P9 视觉升级立项拍板**（P9-A 环境/后期、B 材质、C 几何、D HUD 全部立项；
  风格 A+B 混合；默认高档；高度雾+高档体积雾；开局 05:30 不改；P9-E CC0 资产与 A 并行）：
  [reports/archive/legacy/p9-visual-upgrade-proposal-2026-11-18.md](reports/archive/legacy/p9-visual-upgrade-proposal-2026-11-18.md)。
- 2026-11-18：**P9-A1/A2 首收口**：程序化 Sky shader（渐变/太阳/月亮/星点/薄云）+ AgX tonemap
  + SSAO/SSIL + 4 splits 软阴影 + 高度雾/体积雾；默认高档实测约 51 fps；四时段截图
  `reports/p1f-lighting-*.png`。详见 [首收口报告](reports/archive/legacy/p9-a1a2-closeout-2026-11-18.md)。
- 2026-11-18：**P9-B1 首收口**：三栋楼壳换世界空间程序化外墙（颗粒/潮渍/雨痕），
  主路补沥青修补块与井盖；AUD-541 扩认共享 ShaderCache，新增 AUD-706（192 checks）。
  详见 [材质批报告](reports/archive/legacy/p9-b1-materials-closeout-2026-11-18.md)。
- 2026-11-18：**P9-C1 首收口**：三栋楼开窗 47 樘（正面 19 + 山墙 28，玻璃/框/中梃/窗台，
  纯视觉零碰撞），按材质合成 3 个 MultiMesh；4 片夜间窗光缩到窗洞内；默认高档实测
  47.2 fps（<45 自动降中档的 tuner 同批落地）；新增 AUD-707/708（194 checks）。详见
  [开窗批报告](reports/archive/legacy/p9-c1-facade-windows-closeout-2026-11-18.md)。
- 2026-11-18：**P9-D1 首收口**：HUD 暗玻璃底衬（时间/状态/交互提示）、文字投影、
  任务面板暖橙强调条、屏幕中心准星、体力条圆角外框；新增 AUD-709（195 checks）。
  详见 [HUD 主题报告](reports/archive/legacy/p9-d1-hud-theme-closeout-2026-11-18.md)。
- 2026-11-18：**P9-C2 首收口**：主路两侧 + 湖岸补 10 棵程序化树（复用旧树形/
  Bark004，树干碰撞保留），叶色两档交替；新增 AUD-710（196 checks）。详见
  [校园树报告](reports/archive/legacy/p9-c2-campus-trees-closeout-2026-11-18.md)。
- 2026-11-18：**P9-C3 首收口**：三栋楼山墙补 6 台空调外机 + 2 个消防栓，长椅金属件
  改深铁灰并减薄；新增 AUD-711/712（198 checks）。详见
  [立面设备报告](reports/archive/legacy/p9-c3-facade-equipment-closeout-2026-11-18.md)。
- 2026-11-18：**P9-D2 收口**：设置/存读档/背包窗口、对话框、提示条、二次确认卡
  全部圆角化（`MakeRoundedPanel`）；新增 AUD-713（199 checks）。详见
  [窗口面板报告](reports/archive/legacy/p9-d2-window-panels-closeout-2026-11-18.md)。
- 2026-11-18：**P9-D3 收口**：字号 100/125/150%、高对比、动效开关三键进设置面板，
  `user://ui_settings.cfg` 持久化；新增 AUD-714（200 checks）。详见
  [可访问性报告](reports/archive/legacy/p9-d3-accessibility-closeout-2026-11-18.md)。
- 2026-11-19：**P9-B2 收口**：草地/主路改世界空间 shader（大尺度色差、路缘磨白、
  轮迹带），运行时 128² 噪声图；AUD-401/402/552 销账重定 + AUD-715（201 checks）。
  同场景 A/B 40.0→40.7 fps。详见
  [地面/主路报告](reports/archive/legacy/p9-b2-ground-road-closeout-2026-11-19.md)。
- 2026-11-19：**P9-B3 收口**：路灯杆/灯臂与长椅铁架改金属磨损 shader（底部锈迹/
  雨痕），南门内补斑马线 6 道 + 停止线；新增 AUD-716/717（203 checks）。
  同机位 39.9 fps（B2 40.7，抖动内）。详见
  [金属/标线报告](reports/archive/legacy/p9-b3-metal-road-markings-closeout-2026-11-19.md)。
- 2026-11-19：**P9-E 收口**：Quaternius CC0 自然资产 4 模型 × 7 实例（5 树 + 2 灌木），
  只读复制自家 Unity 源仓；D16 六项核对 + AUD-718/719（205 checks）。同机位 40.6 fps。
  详见 [CC0 自然资产报告](reports/archive/legacy/p9-e-cc0-nature-closeout-2026-11-19.md)。
- 2026-11-19：**P9-E2 收口**：追加 3 张树皮法线、Pine ×3、碎石 ×24、花 ×36、
  草 ×110；源包无岩石/花草网格，用同一批 CC0 贴图驱动程序化低模/卡片。
  AUD-718 从 10 文件扩到 18 文件，新增 AUD-721/722（208 checks），AUD-719 不动。
  前台 probe 49.4–55.0 fps、auto 48.4–51.3（3/3 保持高档）；0.95/TAA/FSR2 均未
  在保住 45 余量的前提下胜出，FSR1 0.9 与 AUD-720 保持。详见
  [E2 收口](reports/archive/legacy/p9-e-addon-closeout-2026-11-19.md)。
- 2026-11-19：**P9-PERF 收口**：高档关 SSIL（SSAO 保留）+ FSR1 0.9，保留体积雾/
  4 splits/2× MSAA；正常启动 auto 48.1–55.0 fps，5/5 保持高档。AUD-704 销账 +
  AUD-720（206 checks）。详见 [性能批报告](reports/archive/legacy/p9-perf-high45-closeout-2026-11-19.md)。
- 2026-11-19：**P9 进度总览**（A1/A2/A3、B1/B2/B3、C1/C2/C3、D1/D2/D3、E/E2、PERF 已落地）：
  [reports/archive/legacy/p9-progress-2026-11-18.md](reports/archive/legacy/p9-progress-2026-11-18.md)。

**P0 目标**：验证唯一结构性赌注——"校园 100% 程序化构建在 Godot 运行时成立"。验收口径：第一人称能从南门走到宿舍楼走一圈。（历史口径；2026-12-30 起布局按计划重排，见文首「校园布局口径」）
当前已收口：迁移系统清单见 [交付前验收报告](reports/archive/legacy/acceptance-2026-11-07.md)，四条基线全绿（D16 落地后读数见下）。

**P0 范围（spike 级，非还原级）**：

- `src/GeometryKit.cs` —— Unity 仓同名基元的 Godot 移植（Solid 纯色盒/柱，`GeometryKit.Solid(name,color)` 按名复用语义保留）
- `src/CampusSpike.cs` —— 简化校园布局（南门→主干道→教学楼→宿舍楼），坐标为 spike 自定，**不**对应 Unity 场景真实坐标（2026-12-30 起该布局作废，按北校区平面图重排，见文首）
- `src/FirstPersonController.cs` —— CharacterBody3D 第一人称（WASD/鼠标/跳跃），手感候选 P1b 正式校准
- headless 自检 —— 程序化建校 + 脚本化走点 + 退出码判定，`godot --headless` 可跑

**依赖（本机 per-user，不入库）**：

- .NET SDK（dotnet-install 脚本装在 `~/.dotnet`）
- Godot .NET 版（mono zip 解压在 `TODO/tools/godot-<版本>/`，版本锁定后回写计划 §3）

**迁移进度（截至 2026-11-08）**：

- 已落地系统：P1a 核心骨架 → P1b 玩家层 → P1c 世界层 → P1d NPC 层 → P1e UI 层 → P1f 呈现/生产摆放
  → P2 内容管线 + 场景接线 → P4 测试移植/阻塞补齐（先于 P3 落地）→ P3 审计链 42/42 组。
- 宿舍 2F 室内五阶段：楼体与通行 → 203 房/床位 → 水房/盥洗台 → 走廊语义区/走廊灯 → AUD-501 文案修正。
- P5 视觉批：雾、主干道路灯 10 盏、其余 11 盏可见件、水面、建筑内部置景、南端边界收边（六项均已单条提交并推送）。
- P5 坏灯态（2026-11-08）：源仓 21 盏中 2 盏坏灯（`Lamp_06`/`Lamp_17`）只挂 `LightOff`、灯头无自发光，
  亮/坏态由 AUD-616 精确到盏（见验收报告 §十七）。
- 2026-11-08 二轮（9 条：任务面板淡出/补发/读档重播、星期补刷、任务底板不透明度、玩家手电补挂、
  三餐营业尾巴、早餐跑腿截止放宽、学期压缩到 8 天并 day8 17:30 期末出分）已收口，清单见验收报告 §十八。
- 2026-11-16 P6 打包出货机器侧收口（验收报告 §十九）：`config/version="0.1.0"`（源仓 bundleVersion 直迁）、
  图标按源仓语义走引擎默认（D21 已决不发明）、主菜单居中与源仓偏移逐值核对一致、
  P0–P6 全队列四条基线复跑全绿；窗口标题是否改源仓 productName 候拍板（D22）。
- 2026-11-16 二轮（验收报告 §二十）：D9 四轨文案经授权审改定稿（时间口径对齐压缩学期）；
  D22 拍板落地 `config/name="DormitoryNotes"`（窗口标题实测无 DEBUG 标记）；
  出货包重导出并实机 Play 取证 8/8（截图 `builds/windows/shot-final-*.png`，不入库）。
- 2026-11-16：**P7 还原级升级提案立卷**（「建模简陋/剧情简陋」的解法与资产放行边界，
  候拍板 P7-1~P7-5）：[reports/archive/legacy/p7-restoration-proposal-2026-11-16.md](reports/archive/legacy/p7-restoration-proposal-2026-11-16.md)。
- 2026-11-17 **P7 批 1 落地**（还原级升级·资产批）：Kenney Blocky 学生真模型 12 款从源仓只读
  复制入库（P7-1 放行，哈希逐文件判据 AUD-255），命名 NPC 主分支按名稳定哈希轮转实例化
  （proto.114 同构：自适应缩放 1.45m、脚底贴地、胶囊降级兜底保留、FBX 动画库闲置候批）；
  审计 43→44 组（AUD-255~258），GUI 截图 `builds/windows/shot-p7-*.png`（不入库）。
  详见验收报告 §二十一。
- 当前读数（2026-12-12 复核，取代 2026-11-19 P9-E2 读数）：Rebuild 0 错 / 30 条 addon 警告、
  `dotnet test` 633/633、headless
  `SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True` + `DORM2F_WALK 4/4` +
  `P1A_PASS checks=1144`、
  `--audit checks=220 na=1 failures=0 groups=48/48`。画质默认 Medium（HQ-10），
  AutoTuner 低于 45fps 只提示不降档；旧读数 49.4–55.0 fps 为 P9 高档时期，仅作历史对照。
  性能读数必须让 Godot 窗口在前台；未聚焦时 Windows 会压到 35–42 fps。
- AUD-402（D16）与 AUD-551（本轮）均已转真：前者判磁盘哈希/尺寸/材质指向/实际使用，
  后者判 6 张 `.import` 规格账 + 导入材质账（AUD-552），判据均做过注入负向验证；
  D17/D18 已决定不做并归档，NA 仅剩 AUD-501/582 两条。
- 逐项收口读数与剩余 2 条 NA（已定案不做）见 [交付前验收报告](reports/archive/legacy/acceptance-2026-11-07.md)。

## 运行

### 构建口径（D11，2026-11-05 实测钉死）

本机环境事实：

- 系统级 `C:\Program Files\dotnet` 只有 8.0.28 运行时、**没有 SDK**；裸跑 `dotnet` 报
  `No .NET SDKs were found`。
- per-user SDK **10.0.403** 在 `%USERPROFILE%\.dotnet`（dotnet-install 脚本安装），必须设
  `DOTNET_ROOT` 才会被 MSBuild 与 GodotTools 发现。
- **SDK 8 未安装且按用户决定不下载**；本仓不宣称「已支持 SDK 8」。

正式构建路径（唯一验证口径，实测 0 错误 / 30 条第三方 addon 警告，`src/` 0 条）：

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
```

为什么用 csproj 而不是 slnx：`DormitoryNotesGodot.slnx` 当前是空 `<Solution>`（未登记任何项目），
`dotnet build DormitoryNotesGodot.slnx` 会报 warning `找不到可还原的项目!` 并只做空构建；
项目真源是 `DormitoryNotesGodot.csproj`。

单元测试必须显式指定 tests 项目（同一原因：裸跑 `dotnet test` 会走空 slnx，只打印
`找不到可还原的项目!` 后以退出码 0 结束，0 个测试也会「看起来通过」）：

```powershell
dotnet test tests/DormitoryNotesGodot.Tests.csproj
```

四条基线 + 代码几何/本地路径/发布边界/import 一键复跑（Rebuild + xUnit + 代码几何门控 + 本机路径门控 + Release 发布边界门禁 +
`--import` + headless 自检 + 场景审计，约 3–4.5 分钟；`-SkipHeadless` 只跑 Rebuild/xUnit/代码几何/本机路径/发布边界并确认 DevTools 程序集已产出）：

```powershell
powershell -File tools/verify.ps1
```

### 集成测试（gdUnit4Net 第三轨，2026-11-18 接入）

`tests/Integration/` 为独立 Godot 测试工程（gdUnit4Net 官方 Example.MultiProject 布局：测试工程
自带 project.godot + SmokeScene.tscn；adapter 以该目录为工作目录暂存运行器类并编辑器重编译，
运行时以本工程启动 Godot、经 ProjectReference 挂载游戏资源）。分工：xUnit 双轨管纯逻辑（引擎外），
gdUnit4Net 管引擎内集成（节点操作/SceneRunner 模拟帧），互不迁移。

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
# Godot 可执行文件（.NET 版 console exe）按本机实际路径注入环境变量，绝对路径不入库
$env:GODOT_BIN = "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj
```

- 版本（三件锁死于 csproj，2026-11-18 实测 3/3 过）：`gdUnit4.api 5.1.0-rc7` / `gdUnit4.test.adapter 3.2.0`
  / `gdUnit4.analyzers 1.1.0`——master 线为唯一官方同时支持 Godot v4.7.2 mono + .NET 8/10 的版本线；
  升 stable 候上游发版。依赖依据 [wheels-survey](reports/archive/legacy/wheels-survey-2026-11-18.md) §6 第 2 项。
- 未设 `GODOT_BIN` 时 `[RequireGodotRuntime]` 用例被适配器跳过，LogicOnly 用例仍可跑（官方降级语义）。
- 判据铁律：本轨只证「框架 × 引擎」链路可用（当前 4 个用例：1 纯逻辑 + 3 Godot 运行时冒烟），不新增域判据——域判据归属仍在
  xUnit 双轨与 P1a（判据只增不减）。
- `tests/Integration/gdunit4_testadapter_v5/` 为 adapter 运行时暂存类（每次自动生成），已 .gitignore。
- gdUnit Packer 会跳过 `.godot`/`bin`/`obj`/含 `project.godot` 的嵌套工程，但不认 `.gdignore` 或 Windows Hidden；因此
  `tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` 在 Build/VSTest 前自动确保 `builds/project.godot`
  与 `reports/project.godot` 存在，两个标记均已 .gitignore，`tests/Integration/TestResults/` 亦不入库。

### CI（GitHub Actions，已启用）

`.github/workflows/ci.yml`：
- `dco` job：对 push/PR 新提交逐条校验 `Signed-off-by`（`tools/check_dco.py`；只约束新提交、
  不回溯改写历史，merge commit 自动跳过；force-push 后旧 tip 在新克隆不可达时打印 `DCO_NOTE` 并回退只检查末尾提交）。
- `verify` job（windows-latest）：Checkout 带 `lfs: true`（2026-12-27 起资产走 Git LFS，不拉实体会导致审计缺模型）+
  Rebuild（Debug 下自动构建 `devtools/DormitoryNotesDevTools.csproj`）+
  xUnit（含 addon 双副本哈希一致性）+ 代码几何门控（`art/tools/check_no_code_geom.py`）+
  本机路径门控（`tools/check_local_paths.py`）+
  Release 发布边界门禁（`-c Release` 输出无 DevTools.dll、主 DLL 无工具类型）+ `--import` + `--audit`。**不含** 30000 帧走点全量自检（P1a 等待上限/Deadline 为本机
  墙钟标定，且 P2 贴地断言存在动画相位时序敏感抖动——见 2026-11-18 诊断），走点全量仍走本机链
  （`tools/verify.ps1`）。

备选路径（原 Godot 驱动构建，保留为「需 SDK 8 环境」的兼容备选，不作为本机验证口径）：

```powershell
godot --headless --path . --import
godot --headless --path . --build-solutions
```

本机未设 `DOTNET_ROOT` 时跑 `--build-solutions` 会先报
`ERROR: .NET Sdk not found. The required version is '8.0.28'.`，随后报
`ERROR: System.IO.FileNotFoundException: Could not load file or assembly 'Microsoft.Build, Version=15.1.0.0'`
（实测退出码 1；系统只有 8.0.28 运行时、没有 SDK）。
设好 `DOTNET_ROOT` 后可执行，但 headless 编辑器会驻留，需追加 `--quit` 才退出。

### 自检与运行

```
# headless 自检（判定口径：必须看到 SPIKE_PASS 且 waypoints=5 才算通过；
# 退出码 0 不足以判定——配额被引擎掐断时退出码同样是 0）
# P1a 起自检还含 P1A_PASS（Core 纯逻辑断言：EventBus/TimeRules），同样必须出现
godot --headless --path . --quit-after 30000
# 配额依据：自检 DeadlineSec=45s，实测 headless 物理 ~235fps，30000 帧 ≈ 128s ≈ 2.8×deadline；
# 配额必须大于 deadline 对应帧数，保证退出由自检自决（PASS=0 / FAIL=1）而非引擎掐断
#
# P1a 等待上限（SpikeSelfTest.P1aWaitLimitSec=120s）：实测 SPIKE_PASS → P1A_PASS 约 31.9s
# （2026-11-07，checks=906；轮询 stdout 打时间戳测得，见 reports/_p1a_timing.log），取 3.76 倍
# 留整 120s。旧值 30s 曾截断链尾（实测 50.67s > 18.76s+30s）。它是夹具保险，不是判据阈值：
# 通过/失败仍由 SPIKE_PASS、P1A_PASS 与 checks 决定；超时只会缺 P1A_PASS 由验证链判失败，
# 不会把失败变成通过。

# Play（GUI）
godot --path .
```

### 导出 Windows 可执行版本（D19，2026-11-08 实测通过）

前置：安装与编辑器**同版本同渠道**的导出模板 `4.7.2.stable.mono`（编辑器
`4.7.2.stable.mono.official.ed1daf0bf`）。模板未装时导出会报
`... export_templates/4.7.2.stable.mono/windows_release_x86_64.exe` 缺失。

模板来源与校验（走 Godot 官方 Hetzner 对象存储，避开 GitHub 直连）：

```text
https://godot-releases.nbg1.your-objectstorage.com/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz
SHA256 92F8681E349EF1F90891B792DA95E3B2B0BD1ED610B78018C58FEB2D87E15A9D
大小   1,202,598,411 字节
```

等价入口 `https://downloads.godotengine.org/?version=4.7.2&flavor=stable&slug=mono_export_templates.tpz&platform=templates`
会 302 到上面那个桶地址。下载后先核哈希再安装；`.tpz` 即 zip，解压出的 `templates/` 内容放到
`%APPDATA%\Godot\export_templates\4.7.2.stable.mono\`（`version.txt` 应为 `4.7.2.stable.mono`）。
本机装好该目录为 27 个文件 / 约 1.86GB，含 `windows_release_x86_64.exe`、`windows_debug_x86_64.exe`。

注意：Godot 导出 .NET 项目只认经典 `.sln`，仓库原有的 `DormitoryNotesGodot.slnx`（.NET 10 新格式）不被识别，
缺 `.sln` 时会逐文件报 `This project contains C# files but no solution file was found` 且不产出 `data_*` 目录。
因此仓库补了只含主工程的 `DormitoryNotesGodot.sln`。

导出命令（预设已入库：`export_presets.cfg`，Windows Desktop / x86_64 / .NET / `embed_pck=true`）：

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import
godot --headless --path . --export-release "Windows Desktop" "builds/windows/DormitoryNotes.exe"
```

产物位置 `builds/windows/`（`.gitignore` 已忽略，不入库）：

- `DormitoryNotes.exe` — 142,178,512 字节 ≈ 135.6MB（pck 已内嵌，单文件，无需外置 `.pck`）；
- `data_DormitoryNotesGodot_windows_x86_64/` — 81,565,435 字节 ≈ 77.8MB，.NET 运行时与程序集，
  **必须与 exe 同级**（目录名取 `[dotnet] project/assembly_name` 程序集名，不随 `config/name` 变，
  2026-11-16 D22 改名实测确认）。
- 合计 223,743,947 字节 ≈ 213.4MB。

实测（2026-11-08）：把 exe 与 data 目录单独拷到空目录启动，窗口标题无 `(DEBUG)`；主菜单五项可点；
新开局（覆盖自动存档确认）后按 W 走动，时间由 05:31 推进到 06:08，出现「早操」「操场跑道 35m」。
截图 `builds/windows/shot-01-main-menu.png`、`shot-02-newgame-walk.png`（不入库）。
若只拷 exe 而漏掉 data 目录，启动会因缺 .NET 程序集失败，属正常 .NET 导出结构。

### 轻量分发：PCK + 本机编辑器（D20，2026-11-08，无需导出模板）

`--export-pack` 不需要平台导出模板，只产出资源包；再用本机已有的 Godot 4.7.2 .NET 编辑器以
`--main-pack` 加载即可运行。适合「本机已有编辑器、只想双击开玩」的场景。

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --export-pack "Windows Desktop" "builds/windows/DormitoryNotes.pck"
```

.NET 项目单独 pck 会因找不到程序集而启动失败；实测需把本机编译产物按下列结构放在 pck 旁（`builds/` 已被忽略）：

```text
builds/windows/
  DormitoryNotes.pck                 # 33,854,876 字节 ≈ 32.3MB
  .godot/mono/temp/bin/Debug/        # 复制自仓库同名目录，8,134,792 字节 ≈ 7.8MB
    DormitoryNotesGodot.dll
    DormitoryNotesGodot.deps.json
    DormitoryNotesGodot.runtimeconfig.json
    GodotSharp.dll
    GodotSharpEditor.dll
    DormitoryNotesGodot.pdb
  启动游戏.bat                        # 双击入口，约 1KB
```

`启动游戏.bat` 以相对路径找本机编辑器，缺省回落到本机安装路径；可用 `GODOT_EXE` 覆盖。产物合计约 40MB，
比 D19 的 exe + data 约 213MB 小得多。已实测：主菜单（新开局/继续/读档/设置/退出）→ 新开局 → 按 W 走动，
时间由 05:33 推进到 06:25。

两条路径的取舍：D20 体积小、但**目标机器必须已装同版本 Godot 4.7.2 .NET 编辑器**（窗口标题带 `(DEBUG)`，
不是独立发行版）；要换机器双击即玩、不依赖编辑器，走上一节 D19 的 `--export-release`（约 213MB 自带 .NET 运行时）。



### 交付前验收（2026-11-07）

- 试玩：本地留档 `playtest-2026-11-07/report.md`（首轮，不入库）与
  `report-retest.md`（复测），截图目录 `shots/`、`shots-retest/`（本机产物不入库）。
- 基线（HEAD `e120c99`）：Rebuild 0 警 0 错；`dotnet test` 538/538；headless
  `SPIKE_PASS built=933 waypoints=5 walked=101.4m on_floor=True` + `DORM2F_WALK 4/4` + `P1A_PASS checks=1042`；
  `--audit checks=159 na=2 failures=0 groups=43/43`。
- P5 视觉批已落地：雾（`b6f11a2`）、主干道路灯 10 盏（`ae18760`）、其余 11 盏可见件（`33fdce9`）、
  水面 UV 漂移 + tint（`fa69898`）、水房晾衣绳/门牌（`b6dc54b`）、南端中性土坎收边（`6f17101`）。
- 缺陷：首轮 8 条 + 复测 6 条已按严重度处理；7（贴墙纯色）复核为源仓语义一致、不修；
  旧档槽 3 偶发极远坐标登记 D15 待观察。决策记录见 [D12/D13](reports/archive/legacy/open-decisions-2026-11-04.md)。
- 明细与未验证项：[acceptance-2026-11-07.md](reports/archive/legacy/acceptance-2026-11-07.md)。
- D16：源仓 6 张 CC0 贴图只复制落地（[docs/cc0-surfaces.md](docs/cc0-surfaces.md)），AUD-402 转真；
  P9-E/E2 按同一口径追加 Quaternius 自然模型与贴图 18 文件
  （[docs/cc0-nature.md](docs/cc0-nature.md)），AUD-718/719/721/722 转真；D17/D18 已决定不做并归档
  （[open-decisions-2026-11-04.md](reports/archive/legacy/open-decisions-2026-11-04.md)）。
- 下一步：D11（SDK 8 网络受阻）、D15 旧档观察、AUD-501/582 已定案不做；AUD-551 已于本轮转真（判据见验收报告 §十六），
  P5 坏灯态已补齐（判据见验收报告 §十七）。

## 纪律

- 外部素材按 [docs/external-assets.md](docs/external-assets.md) 执行（2026-12-27 起）：先查现成、再自建；入库前登记来源 / 许可 / 哈希，许可白名单外不收，不再逐件拍板
- 只搬语义不改设计（计划 §2 非目标 3）；命名/注释沿用 Unity 仓 `docs/Conventions.md`
- 每收口 = headless 自检绿 + 用户 Play 对照；不做静默取舍，改动回写 Unity 仓计划 §10
- 已跟踪文本不得写本机用户目录路径（`tools/check_local_paths.py` 门控；历史 `reports/` 当前树已脱敏为 `C:\Users\<user>`）
- 大二进制（png/jpg/glb/fbx/blend/wav/ogg/mp3/ttf/otf）走 Git LFS（`.gitattributes`）；2026-12-19 本地 `main` 历史已迁移（重写时 617 个提交中的 1302 个文件转 LFS 指针，工作树用 `git lfs checkout` 还原）；2026-12-27 已合并远端并行旧线并推送（1395 个 LFS 对象 / 2.2 GB，`origin/main` 与本地一致）；迁移/回退见 `tools/migrate_to_lfs.ps1`（默认 dry-run，`-Execute` 先建 `.git/pre-lfs-backup-*.bundle` 完整备份）；CI `verify` job 的 Checkout 已设 `lfs: true`
