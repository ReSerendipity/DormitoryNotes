# B3b · 早餐窗口（8 个 BoxMesh → Blender 真模 GLB）

> 日期：2026-12-23 ｜ 阶段：B3b（B3 系列第 2 件，只做食堂西墙早餐取物窗口）
> 范围：`ErrandSource_CanteenWindow` 的 8 个可见 `BoxMesh`（6 个代码构造点）迁 Blender 真模套件
> `errand_breakfast_window_s60.glb`。不碰 HelpSource、活动点立柱、被褥卷、旗杆、电池或任何其他
> 场地/补件；不改碰撞语义、交互时段/文案、节点根位置、`BuiltCount` 口径；未 commit / 未 push。

## 0. 摘要

早餐窗口从「8 个代码盒（框 + 台面 + 暗板 + 两侧衬板 + 菜单牌 + 2 张纸）」升级为单套多件真模 GLB：
**9 mesh / 7,052 tris / 4 个共享材质槽 / images=0 / 附加碰撞 0**。保留原 8 个语义名与全部原节点锚点，
并新增 `SvcWin_Menu_Clips` 五金件（纸夹 + 挂墙木垫块）。`Frame` 仍是 `StaticBody3D + BoxShape3D (0.3,1.8,2.4)`，
取物点仍在 `(10.8,0,-41)`、物品 `canteen_breakfast`、Breakfast 时段 + `MealTailMinutes` 尾窗、
prompt/closedNotice、`SetHideAfterCompleted(false)`、`WindowSign` Label3D 全部原样。

收口门禁全绿：Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` hits=34 不变；`audit_code_geometry --check` **content_sites 80 → 74**（0 stale / 0
unclassified）；headless `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
`--audit` `checks=221 na=1 failures=0 groups=48/48`。截图近景/同机位前后对照归档 `b3b/`。

## 1. 门禁实测（B3b 开工基线 → 收口）

| 门禁 | B3b 基线 | B3b 收口 | 日志（`reports/archive/blender-migration/b3b/`） |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（全在 `addons/dialogue_manager`） | `baseline-rebuild.log` / `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `baseline-xunit.log` / `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4** | `baseline-gdunit4.log` / `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS files=2 hits=34 baseline=34 | **PASS files=2 hits=34 baseline=34** | `baseline-check_no_code_geom.log` / `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=80 baseline=80 | **PASS content_sites=74 baseline=74**（0 stale / 0 unclassified） | `baseline-audit_code_geometry.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `baseline-check_local_paths.log` / `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `baseline-headless.log` / `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **相同** | `baseline-audit.log` / `final-audit.log` |

- `audit_code_geometry --check` 收口读数：扫描命中 **146** = `collision_aux` 66 + 非碰撞 80 = 内容/锁定/兜底/特效 **74**
  + `excluded_infra` 6。74 处分类：`visible_model` 41（CampusSpike 39 + ClassroomPilot 2）、`audit_locked` 11、
  `intentional_effect` 8、`fallback` 14。
- 临时近景取证工具 `devtools/B3bShot.cs` 已删除、`devtools/DevToolsEntry.cs` 已还原（`git status` 无该文件）；
  截图/日志均落在 `reports/archive/blender-migration/b3b/`（`reports/**/*.png`、`*.log` 被 gitignore）。
- 未修改 `devtools/Audit/SceneWiringAudit.cs` 与 `devtools/P1aSelfTest.cs` 的任何断言（本阶段），
  现有 AUD-221/222/223/224/225 与 P1a 1332 项全过。未 commit / push。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_errand_breakfast_window_s60.py`（25,184 B） |
| `.blend` 源文件（新增） | `art/src/site/errand_breakfast_window_s60.blend`（215,337 B） |
| GLB（新增） | `assets/art/models/site/errand_breakfast_window_s60.glb`（850,324 B） |
| 碰撞表（新增） | `assets/art/models/site/errand_breakfast_window_s60.colliders.json`（`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/errand_breakfast_window_s60.glb.import`（Godot headless `--import` 生成） |

- GLB 顶层：**9 mesh / 10 node（1 根 `errand_breakfast_window_s60` + 9 mesh 子节点）/ 4 material / 0 image /
  0 texture / 0 animation / 0 camera / 0 light**；每件单材质槽。根无旋转，正面 -Z 口径不变。
- 三角面清单（`S60_TRIS_TOTAL 7052 meshes=9`）：

| Mesh 语义名 | tris | 对象锚点（窗口局部，m） | 运行期世界 AABB（m；X 朝墙内 +，墙 x=11） |
|---|---|---|---|
| `FrameMesh` | 1,816 | `(0, 0.9, 0)`（挂 `Frame` 局部 0） | x 10.650..10.950，y 0.000..1.800，z -42.200..-39.800（`0.3×1.8×2.4` 原盒包络） |
| `Counter` | 768 | `(-0.35, 0.95, 0)` | x 10.250..10.650，y 0.893..1.010，z -42.000..-40.000（原 `0.4×0.12×2.0` 内） |
| `SvcWin_Open_A` | 500 | `(-0.17, 1.15, 0)` | **孔内深处** x 10.805..10.880，y 0.604..1.696，z -41.696..-40.304 |
| `SvcWin_Jamb_A_L` | 808 | `(-0.17, 1.15, -0.85)` | x 10.620..10.640，y 0.500..1.800，z -41.940..-41.760（`0.02×1.3×0.18`） |
| `SvcWin_Jamb_A_R` | 808 | `(-0.17, 1.15, +0.85)` | x 10.620..10.640，y 0.500..1.800，z -40.240..-40.060 |
| `SvcWin_Menu_Board` | 680 | `(0.175, 1.6, 1.7)` | x 10.965..10.985，y 1.325..1.875，z -39.575..-39.025（`0.02×0.55×0.55`） |
| `SvcWin_Menu_Paper1` | 612 | `(0.15, 1.72, 1.62)` | x 10.945..10.955，y 1.655..1.785，z -39.430..-39.330（`0.01×0.13×0.10`） |
| `SvcWin_Menu_Paper2` | 612 | `(0.15, 1.48, 1.78)` | x 10.945..10.955，y 1.415..1.545，z -39.270..-39.170 |
| `SvcWin_Menu_Clips`（新增五金） | 448 | `(0.155, 1.6, 1.7)` | x 10.938..10.998，y 1.409..1.840，z -39.535..-39.065（纸夹 + 墙垫块，距墙 2 mm） |

> 世界坐标 = 窗口根 `(10.8,0,-41)` + 局部坐标。`SvcWin_Open_A` 由旧的
> 前表面 0.02 薄盒改为洞口内 6~8 cm 深处的暗色内衬背板 + 两道内搁板 + 3 根竖向分格筋 + 底部横档，
> 这是本阶段有意的「真进深」改动；其余 7 件的世界包围盒均落在旧盒尺寸内（`Counter` 因圆角/倒角
> 略收 3 mm）。

- 建模要点：`FrameMesh` 做 0.3 m 实厚贯通框 + 真 1.4×1.1 m 洞口（y 0.60..1.70、z ±0.70）+ 叠级外脸/
  内圈压条/下裙板嵌线/两侧竖嵌板/锁孔石/顶部滴水檐线/洞口内侧压口；`Counter` 圆角前缘 + 底部滴水线 +
  两只浅托盘围边 + 两只三角托架；`Jamb` 两片镶板窗扇（凸框/退芯板/腰档/两枚铰链轴与合页片/执手）；
  `Menu_Board` 凸框木牌 + 退芯背板 + 3 道横向压条 + 上下托线；`Paper1/2` 双面有厚度（7.5 mm）、
  一角轻卷 2.5 mm、表面压印标题粗线 + 3~4 行细线；`Menu_Clips` 每张纸一只前夹板 + 顶部折弯跨片 +
  两侧弹簧圈 + 下沿挡纸钩 + 菜单牌背面 2 处挂墙垫块。
- `check_glb.py`（`--max-tris 8000`）结果：`ROOT 单根 / 无相机 / 无灯光 / TRIS 7052<=8000 / MATERIAL 1 槽 /
  ORIENT 根无旋转` 均 PASS；`PIVOT 底面中心` FAIL 为**预期**——套件是多件语义件按原 8 个锚点分散摆放的
  多 mesh kit（B2/B3a 多件套件同口径），不存在单模型底面中心 pivot，不是缺陷。
- 复现命令（Blender 5.3）：
  `blender.exe -b --factory-startup -P art\tools\build_errand_breakfast_window_s60.py -- --out art\src\site\errand_breakfast_window_s60.blend`
  再 `blender.exe -b art\src\site\errand_breakfast_window_s60.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only errand_breakfast_window_s60 --no-tex`，
  最后 `godot --headless --path . --import`。

## 3. C# 接入（`src/CampusSpike.cs` `BuildErrandSources`）

- 删除 8 个可见 `BoxMesh`（6 个代码构造点；开工前锚点行 L1179/L1187/L1194/L1201/L1207/L1214）：
  `FrameMesh`、`Counter`、`SvcWin_Open_A`、`SvcWin_Jamb_A_L/R`（循环 ×2）、`SvcWin_Menu_Board`、
  `SvcWin_Menu_Paper1/2`（循环 ×2）。不再创建任何 `new BoxMesh` 视觉盒。
- 保留原样：
  - `ErrandSource_CanteenWindow`（`Player.ErrandItemSource`）根位于 `(10.8,0,-41)`，`Configure(canteen_breakfast, 1, ErrandBreakfastId)`；
  - `SetPromptText("从窗口要一份早餐")`、Breakfast 时段 + `GameConstants.MealTailMinutes`（07:49 尾窗）、
    `SetClosedNotice("窗口收了，餐盘都摞起来了。明天早起再来。")`、`SetHideAfterCompleted(false)`；
  - `Frame` = `StaticBody3D { Name="Frame", Position=(0,0.9,0) }` + `CollisionShape3D { BoxShape3D Size=(0.3,1.8,2.4) }`；
  - `WindowSign` = `Label3D`（Text "早餐窗口"，局部 `(-0.3,2.15,0)` yaw -90，PixelSize 0.005）；
  - 末尾 `BuiltCount++`（`Built=1818`、`SPIKE_BUILT nodes=1818` 不变）。
- 接入方式：`InstantiateKitAsset(SiteAssetDir, window, "errand_breakfast_window_s60", "BreakfastWindowKit")`，
  逐件 `AdoptKitMesh`（`FrameMesh → windowBody` 局部 0；其余 8 件 → `window`；新增 `SvcWin_Menu_Clips` 也挂
  `window`），末尾 `ReleaseKitRoot(windowKit)`；缺失时 `GD.PushError`。材质仍取 `GeometryKit` 共享实例：
  `CanteenWindowFrame`（FrameMesh/Jamb×2）、`CanteenWindowTray`（Counter/Paper×2）、
  `DoorDark`（`GeometryKit.Textured("DoorDark", SurfaceTextures.WindowGlass, Vector3.One)` → Open_A）、
  `BoardFrame`（Menu_Board/Menu_Clips）。
- **关键实现注记（已修）**：`sources.AddChild(window)` 原先在 `BuildErrandSources` 末尾；首次接线时
  `AdoptKitMesh` 在窗口/kit 尚未入树时读取 `GlobalTransform`，导致除 `FrameMesh` 外的 8 件位移丢失、
  全部跌回窗口原点（运行期探针抓到所有 mesh `GlobalPosition==(10.8,0,-41)`、AABB 落在窗口原点附近）。
  现已把 `sources.AddChild(window)` 提前到 kit 实例化/摘取之前（现 L1171，注释说明依赖），重跑探针：
  9 件均回到各自锚点，见下表。
- 运行期探针（临时 `B3bShot`，`after-b3b.log`，最终代码状态同源）：
  - `ErrandSource_CanteenWindow` 子节点 10 个：`Frame`(StaticBody3D) + 8 个直接挂在 window 下的 MeshInstance3D +
    `WindowSign`(Label3D)；`Frame` 下 `FrameMesh`。
  - 9 个 `MeshInstance3D` 全为 **`ArrayMesh`**（`kinds=[ArrayMesh, 9]`，零 `BoxMesh/CapsuleMesh/CylinderMesh/SphereMesh/TorusMesh`）；
    `shared=True` ×9，材质实例 ID 与再次调用 `GeometryKit.Solid/Textured` 取回的缓存实例一致（非逐实例克隆，AUD-541 口径）；
    可见性全 `True`，世界坐标/AABB 见 §2 表。
  - 碰撞体：`box_shapes=1`，仅 `Frame` 的 `StaticBody3D` + `BoxShape3D (0.3,1.8,2.4)` @ `(10.8,0.9,-41)`；
    GLB `.colliders.json` `boxes=[]`，套件不新增碰撞。
  - 交互射线：从 `(9.0,1.3,-41)` 向 +X 发射物理射线，命中 `Frame`（`StaticBody3D`）于 `(10.650,1.3,-41)`，
    父链 `Frame/ErrandSource_CanteenWindow/` —— 与旧「射线先命中 Frame、经父链找到取物点」语义一致。
  - `WindowSign`：Label3D，世界位置 `(10.5,2.15,-41)`、yaw -90、PixelSize 0.005、可见；截图 06 可读「早餐窗口」。

## 4. 审计同步

| 文件 | 改动 | 实测 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 删除早餐窗口 6 条构造点锚点（8 个可见 BoxMesh 实例）；`CampusSpike` 窗口之后 59 条 CS 锚点整体上移并重锚（相对 B3b 前净 −17 行；文件头注记更新）；其余 HelpSource/活动点/被褥/旗杆/电池锚点不动 | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | `--update-baseline` 重冻：content_sites 80 → **74**；hits 146（collision_aux 66、non_collision 80、excluded_infra 6）；visible_model 45→39（CampusSpike，总 47→41） | `CHECK_CODE_GEOM_V2_PASS content_sites=74 baseline=74` |
| `art/tools/code_geom_baseline.json`（旧护栏） | **未改**（B3b 删的 `new BoxMesh` 不在旧护栏 `GeometryKit.Box(` 口径内，hits 仍 34：CampusSpike 33 + PlayerAvatar 1） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=34 baseline=34` |
| `README.md` | 剩余代码几何段补 B3b；B0 全量基线读数更新为 **146 命中 / 74 内容点**（B3a 后 152/80），分类改可见低质模型 41 等；执行记录列表加本报告 | `git diff -- README.md` 仅该两处段落（连同此前批次遗留改动） |
| `devtools/Audit/SceneWiringAudit.cs` / `devtools/P1aSelfTest.cs` | 本阶段**未改**；AUD-221/222/223/224/225（打饭窗/早餐取物点 8m 净空）与 P1a 1332 项全过 | `--audit 221/0` / `P1A_PASS 1332` |

> 提示：`audit_code_geometry.py` 是**按 file+line 精确锚定**的；以后任何改动 `src/CampusSpike.cs` 行数的批次，
> 必须同步重锚并跑 `--check`，否则会出现 unclassified / stale（本阶段已踩过一次行号差 1 的漂移，已按实际
> 扫描命中行逐条重锚至 0 stale）。

## 5. 截图对照（归档 `reports/archive/blender-migration/b3b/`）

归档结构：`b3b/before/`（B3b 前旧盒窗口参照）、`b3b/after/`（B3b 收口实拍近景/同机位），均为 1564×1021 PNG
（gitignored，未入库）。`b3b/before/canteen-front-0900.png` 取自 `b2/after-gui/s13-canteen-front-0900.png`
（2026-12-23 11:12，B2 收口后、B3b 前，B3a 不动食堂；与 after 同机位/同时刻 09:00/同画质）；
`b3b/before/s18-canteen-0900.png` 取自 `b2` 收口归档 `final/s18-canteen-0900.png` 的副本（仓库跟踪原件未动）。

| 视角 | before（旧代码盒） | after（B3b 真模） | 观察 |
|---|---|---|---|
| 食堂西立面全貌（`--p1site-shot` 同机位 `(3,0.2,-33)` yaw −50） | `b3b/before/canteen-front-0900.png` | `b3b/after/canteen-front-0900.png` | 旧：浅色大框盒 + 纯黑平板 + 单块台面盒 + 两个小白方片菜单；新：窗框有叠级线脚/侧镶板/下裙板，洞口有进深与内衬，台面带圆角/浅托盘，菜单牌成深木框带纸夹，墙垫块/五金可见；招牌「早餐窗口」位置不变 |
| 食堂全貌（B2 收口归档同机位） | `b3b/before/s18-canteen-0900.png` | `b3b/after/canteen-front-0900.png`（同机位 09:00） | 验证外立面其他构件未受 B3b 影响 |
| 早餐窗口正面 3/4 | 旧盒见上 | `b3b/after/01-front-three-quarter.png` | 0.3 m 实厚框 + 0.48 m 字高招牌 + 菜单牌在窗右侧墙面，无悬空/穿模 |
| 早餐窗口正正面 | 旧盒见上 | `b3b/after/02-front-straight.png` | 1.4×1.1 洞口 + 两侧镶板窗扇 + 圆角台面含两只浅托盘围边；窗框底落 y=0 地面 |
| 洞口/台面近景 | 旧：0.02 黑色平板贴框面 | `b3b/after/03-opening-counter-close.png` | 真实洞深（0.265 m 内壁）+ 内压口 + 暗色背板 + 内搁板/竖筋；台面前缘圆鼻与倒角可见 |
| 台面侧视 + 窗扇 | 旧：单层盒 + 无窗扇 | `b3b/after/04-counter-side-shutters.png` | 台面前挑 0.39 m 且带滴水线，两侧镶板窗扇（凸框/腰档/铰链/执手）层次清楚 |
| 菜单牌（墙面中景） | 旧：0.02 薄黑盒 + 2 张白片 | `b3b/after/05-menu-board-papers-clips.png` | 凸框木牌 + 退芯板 + 横压条；两张纸有厚度/压印行线/顶部纸夹/下挡钩；牌背墙垫块与墙 2 mm 缝 |
| 墙角与招牌 | 旧：Label3D 同位置 | `b3b/after/06-window-sign.png` | Label3D「早餐窗口」仍在 y=2.15、yaw −90，清晰可读；旧代码盒无残留 |
| 台面底部仰视 | — | `b3b/after/07-under-counter-brackets.png` | 两只三角托架托住台面，背板/搁板/竖筋在洞内，无穿出框外 |
| 菜单牌极近景 | — | `b3b/after/08-menu-board-close.png` | 纸夹折弯跨片/弹簧圈/纸面压印行线/卷角与木框横压条可辨；贴墙无浮空 |
| 两窗分工（`--p2p-shot` `(5,3.6,-45)`） | `b3b/before/old-two-windows-1219.png`（B2/B3b 前旧两窗，非单变量） | `b3b/after/two-windows.png` | 早餐窗（右）与打饭窗（左，B2 真模）同墙并存、间距 8 m；旧两窗新窗前后的累计对照 |
| 打饭窗回归（`--p2p-shot` / `--p1site-shot`） | `b3b/before/old-lunch-window-1219.png`、`b2/after-gui/s13-canteen-window-0900.png` | `b3b/after/lunch-window.png`、`b3b/after/lunch-window-0900.png` | B3b 不改打饭窗；同机位 09:00 p1site 前后图差异（灰度级 >12）仅 249/1,596,844 px（0.016%，渲染噪声级），目视完全一致 |

- `--p1site-shot`、`--p2p-shot` 均在最终接线修复后重拍；临时 `B3bShot` 的 8 张近景为同一最终代码状态。
- 视觉检查结论：无旧 `BoxMesh` 残留、无部件丢失/跌回原点、无悬浮或穿出框面；`Frame` 底边与地面齐平；
  菜单牌/纸夹贴墙 2 mm 不穿墙；台面托架与窗框前脸衔接；内部暗色背板在洞内可见但不过深（明亮
  环境光下仍读作暗窗）。未发现 z-fighting 或漏光。

## 6. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位 `(-14,1.7,-30)`，机位背对食堂西墙；
B3b 测 3 次，首次为冷态/预热噪声，后两次稳态；原始日志 `p22-perf-after*.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | p1_ms | drift slope |
|---|---:|---:|---:|---:|---:|---:|
| B3b #1 | 33.17 | 691 | 1,327,479 | 1754 | 36.27 | −5.962 ms/段（首段 gpu 82 ms 冷态） |
| B3b #2 | 32.73 | 689 | 1,327,143 | 1754 | 38.67 | −0.199 ms/段 |
| B3b #3 | 32.44 | 689 | 1,327,143 | 1754 | 34.64 | +0.033 ms/段 |
| B3a 参照 | 29.31 | 689 | 1,328,522 | 1754 | 38.13 | +2.326 ms/段 |

- Draw call 持平（689，±2 首跑噪声）；显存持平 **1,754 MB**（无新贴图，images=0）；三角面 **−1,379（−0.1%）**
  至持平（该机位看不见早餐窗口；差异来自场景统计/裁切，不是新增模型导致的上涨）。
- 帧时三次均值 32.4–33.2 ms，比 B3a 参照 29.31 ms 高约 3.1–3.9 ms（约 +11~13%），但 dc/prim/vram 无对应增量，
  且 B3a 自身多次运行在 29–33 ms 区间漂移（Arc 集显频率/热态）；本次不构成可归因于本套件的几何/dc 回归，
  列为**后续观察项**。窗口仅 7,052 tris（旧 8 盒合计 96 tris），只在靠近食堂西墙时进入视锥。

## 7. 遗留风险 / 注意

1. **碰撞仍为整块 `0.3×1.8×2.4` BoxShape**：`Frame` 碰撞体与旧代码完全一致，视觉上的 1.4×1.1 洞口不是
   物理洞（取物射线/玩家碰撞保持旧语义）。若未来要做「洞可穿过/贴洞碰撞」必须连同交互审计与断言一起改，
   不在本阶段红线内。
2. **套件贴墙方式未变**：食堂壳西墙仍是实心壳（x=11），套件背板 x=10.95 距墙 5 cm（与旧 Frame 节点同距）；
   洞口进深是在框体内部到 x=10.88 的暗衬，而不是在食堂壳上开洞。正面/斜侧实拍无漏光，但若将来从食堂
   室内侧或极端仰角观察仍需注意（旧资产同口径）。
3. **`SvcWin_Open_A` 包围盒与旧不同是设计改动**：由前表面 x 10.62..10.64 的 0.02 薄盒移入洞内深处
   x 10.805..10.88；旧代码盒包围盒要求对 7 件保持，唯独此件按「真进深」方案迁移。`SvcWin_Menu_Clips` 为
   新增第九件（纸夹 + 墙垫块），x 最远 10.998（距墙 2 mm）。
4. **性能观察项**：见 §6；下一步（B3c）若同机位复测，建议新开进程/冷机对比，以判断 +3 ms 是否设备态噪声。
5. **审计锚点易碎**：`CampusSpike.cs` 后续批次每次增删行都要重锚 `audit_code_geometry.py`；当前 v2 基线
   content_sites=74 / hits=146、旧护栏 hits=34。`check_glb.py` 对多件套件 PIVOT 预期 FAIL，报告引用时
   不应写成全绿。
6. 工作区仍含 B0/B1/B2/B3a/B3b 未提交改动；本阶段未 commit / 未 push。临时 `B3bShot.cs` 与
   `DevToolsEntry` 分支已清理，`final-*` 门禁为清理后的最终代码实测。

## 8. 下一阶段（候选）

按既定拆分推进 **B3c：5 个 HelpSource + 4 个活动点立柱**（`BuildOneHelpSource` 的 PostMesh/Cab_Skirt/Cab_Cap
及活动点立柱的代码盒 → Blender 真模），保持 B3b 窗口资产与共享材质/审计口径不动。开工前先复读本报告并跑基线。
