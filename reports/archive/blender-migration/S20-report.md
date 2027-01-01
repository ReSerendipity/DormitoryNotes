# S20 · 教室陈设资产化（P1-2 第一刀）

2026-12-03。P1-2「238 处代码几何 → Blender 件」的第一批：**教学楼一层教室内剩余盒体**。
本刀只动教室陈设，不碰看台/跑道、停车道闸、宿舍 2F（留给后面三批）。

## 一、结果

| 口径 | 改前 | 改后 |
|---|---|---|
| `check_no_code_geom` | hits=238 / baseline=238 | **hits=217 / baseline=217** |
| `src/World/ClassroomPilot.cs` 命中 | 32 | **11** |
| cls kit 件数 | 15 | **25**（+10） |
| cls kit 三角 | 10,072 | 14,816（+4,744） |
| glb 体积 | 14.3 MB | 22.8 MB（+8.5 MB） |
| 引擎自报 vram（PC） | 1,946 MB | **2,235 MB（+289 MB）** |
| 帧时中位数（3 跑） | 33.68 ms | **35.19 ms（+4.5%，PASS）**；三跑 33.24–36.89，最好一跑已低于基线 → 真实成本落在噪声内 |

## 二、新资产（`art/tools/build_cls.py`，导出 `assets/art/models/cls/`）

| 资产 | 尺寸 (W×H×D, m) | 网格 | 三角 | 贴图 | 说明 |
|---|---|---|---|---|---|
| `cls_notice_board` | 2.66×1.46×0.05 | 3 | 652 | 2048² | 深木框 + 墨绿毡面 + 三张通知（A/B/C 位照抄原盒体） |
| `cls_screen` | 3.42×1.82×0.26 | 3 | 824 | 2048² | 吊箱 + 深框 + 冷白幕面 + 下配重杆（三层前后关系照抄原盒体） |
| `cls_timetable` | 0.96×1.26×0.03 | 2 | 520 | 1024² | 深木框 + 纸面（文字仍由 `WallLabel` 叠） |
| `cls_honor_board` | 1.10×0.86×0.03 | 2 | 520 | 1024² | 同上，小一号 |
| `cls_chalk_box` | 0.30×0.12×0.08 | 2 | 496 | 1024² | 四壁+底板+三支粉笔 |
| `cls_eraser` | 0.14×0.07×0.05 | 2 | 152 | 1024² | 木背 + 毡底 |
| `cls_notebook` | 0.30×0.22×0.03 | 2 | 176 | 1024² | 硬壳（含书脊）+ 纸芯；三本实例共用同一材质键 |
| `cls_schoolbag` | 0.32×0.20×0.40 | 2 | 492 | 1024² | 圆角包体 + 前袋/翻盖 + 双肩带 |
| `cls_broom` | 0.10×0.34×1.17 | 2 | 228 | 1024² | 鬃头 + 木柄（一并替掉原 `Cylinder` 柄） |
| `cls_clock` | Ø0.68×0.05 | 3 | 684 | 1024² | 钢圈 + 白盘 + 时/分针 + 轴帽（含原两根指针盒体） |

口径沿用 PIPELINE：pivot 在底面中心、**-Y 面朝室内**；一张 mesh 只挂一种材质
（`PlaceCls.ApplySharedMaterials` 是整网格覆写，多材质同 mesh 会被压成单色，S03 窗的
`cls_glass` 就是这个先例）。Atlas 未改（仍是 2 行×4 列八区），颜色全部取现有分区：
`darkwood` 框 / `board` 毡面与毡底 / `label` 纸面与粉笔 / `paint` 幕框与包体 / `steel` 钢件 / `wood` 木背与鬃。

## 三、代码接法（`src/World/ClassroomPilot.cs`）

- 教学件：`PlaceCls(room, "cls_notice_board", "ClassroomNoticeBoard", (wx1-0.03, 0.79, -60.4), -90f, …)`
  —— 东墙朝 -X 用 yaw -90，西墙朝 +X 用 yaw +90；pivot 在底边中心，落位 y = 原盒心 − 高/2。
- 挂钟/扫帚/作业本/书包同理；三本作业本用**同一个 materialKey**，共享同一份材质。
- 删掉的局部材质：`ClassroomDarkWood` / `ClassroomChalkTray` / `ClassroomScreen` / `ClassroomCabinet`
  （只被本批盒体用到，随盒体一起退场）。

## 四、顺手修掉的三处缩放残留（本轮真正的"看不见的东西"）

S10 撤销 1.25× 缩放根时，下列生活件的 y 没跟着换算，**一直埋在实体里**：

| 件 | 旧 y | 实体顶面 | 结果 | 新 y |
|---|---|---|---|---|
| 作业本 A/B/C | 0.628 | 学生桌面 0.76 | 埋在桌斗里，从来没渲染出来 | **0.76**（底面贴桌面） |
| 书包 | 0.544 | 学生桌面 0.76 | 同上 | **0.76** |
| 教案本 / 水杯 | 0.792 / 0.824 | 讲台面 0.97 | 埋在讲台体内 | **0.985 / 1.03** |
| 扫帚 | 头 0.048、柄心 0.464（1.15 m 长） | 地面 0 | 柄底 -0.11 插进地板，且整件落在清扫柜体内（柜 z −56.63…−55.97） | **头底 0，挪到柜南侧 (wx0+0.22, −55.55)** |
| 雨伞柄 | 0.368（0.92 m 长） | 地面 0 | 底端 -0.09 插进地板 | **0.46** |

> 这几件以前在 G1–G5 五机位里一律看不见，所以历轮验收都没发现；本次资产化后按
> 「底面贴承托面」重算落位才暴露。**未改任何玩法/碰撞/交互坐标。**

## 五、门禁（2026-12-03 12:40 前后，Windows / Intel Arc / Vulkan）

```
dotnet build DormitoryNotesGodot.csproj        → 0 error / 38 warning（与基线同）
dotnet test  tests\...Tests.csproj             → 605 / 605
godot --path . --headless                      → SPIKE_PASS built=1893 walked=101.3m on_floor=True
                                                 DORM2F_WALK 4/4；P1A_PASS checks=1096
godot --path . --headless -- --audit           → SCENE_AUDIT_PASS checks=217 na=1 failures=0 groups=48/48
                                                 （并行 P2-2 刀补 AUD-592/593 后复跑为 checks=219，failures 仍 0）
python art\tools\check_no_code_geom.py         → CHECK_NO_CODE_GEOM_PASS files=3 hits=217 baseline=217
godot --path . -- --p1perf ×3                  → 36.89 / 35.19 / 33.24 ms，中位数 35.19（+4.5%）
                                                 dc 1332/1332/1331，prim 1,777,052，vram 2235 MB
```
> 三跑离散 3.6 ms（机器上同时有 Trae CN 与多个 Doubao 进程），中位数带波动的方向是「贵一点」，
> 但最好一跑 33.24 已低于基线 33.68：**加 10 件 GLB 的帧时代价在噪声内，真正代价是 vram**。

AUD-541（应合批集合共用材质）在新增 27 张 GLB 网格后仍绿：`PlaceCls` 把每个 mesh 的
`MaterialOverride` 换成 `GeometryKit.Solid` 缓存实例，判据按引用身份比对。

## 六、代价与遗留

1. **显存 +289 MB（PC 口径，tex 1744 → 2057 MB）**：cls kit 每件 GLB 自带一份 2K 图集副本，
   本次 10 件 × 3 张（trim/orm/normal）又复制了 10 份；2048² 两件各 +48 MB、1024² 八件各 +12 MB。
   这是既有管线（每 glb 嵌贴图）的固有开销，不是本刀引入的新机制——15 件老资产已经复制了 15 份。
   **根治办法是把 cls 图集做成跨件共享材质（代码侧一份 `StandardMaterial3D` 指向
   `res://assets/art/textures/cls/cls_{trim,orm,normal}.png`），预计 2057 → 约 2000 MB 以下**；
   属独立一刀，未在本轮动（会改全部 25 件的材质来源，需单独 A/B）。
   移动端走 VRAM 压缩，实测影响要等下一次真机包。
2. **配色退化**：atlas 没有蓝色/深灰分区，原代码里「蓝色作业本 C」「深蓝灰书包」现在都取
   `paint`（灰绿）。要还原得在 atlas 加 `cloth` 分区——加分区会改所有既有件的 UV rect，
   必须整批重导，故本轮不做。
3. **看台/跑道弧段、停车道闸、宿舍 2F 仍未动**（剩余 217 处的大头仍在 `src/CampusSpike.cs`：**205 → 205 未动**，
   本刀只减了 `ClassroomPilot.cs` 的 32 → 11）。
4. 取证特写（`reports/p1g-t-*.png`）是临时机位，验完已从 `P1gClassroomShot.cs` 撤回，不入库。

## 七、复跑命令

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"
$blender = Join-Path $env:PROGRAMFILES 'Blender Foundation\Blender 5.3\blender.exe'

& $blender -b --factory-startup -P art\tools\build_cls.py -- --out art\src\cls\cls.blend --textures assets\art\textures\cls
# 大件（最大边 >1.5 m）不缩图
& $blender -b art\src\cls\cls.blend -P art\tools\export_kit.py -- --out assets\art\models\cls --only cls_notice_board,cls_screen
# 小件（≤1.5 m）走 1024²
& $blender -b art\src\cls\cls.blend -P art\tools\export_kit.py -- --out assets\art\models\cls --only cls_timetable,cls_honor_board,cls_chalk_box,cls_eraser,cls_notebook,cls_schoolbag,cls_broom,cls_clock --tex-max 1024

& $godot --path . --headless --import        # 新 glb 必须先导，否则运行期加载失败
```
