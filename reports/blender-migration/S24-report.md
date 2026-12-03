# S24：teach kit 跨件共享材质 + 立面附加件资产化

日期：2026-12-03　范围：`assets/art/models/teach/`（19 件 + 1 件新增）+ `src/CampusSpike.cs`　
上游：S11 教学楼资产落库、S23 `--no-tex` 范式（`S23-report.md`）

## 一、目标与判定

S24 分两段，都是「代码几何 → Blender GLB」主线的收口动作：

1. **teach kit 去内嵌图集**：19 件 GLB 每件内嵌 `teach_{trim,orm,normal}` 三张 2048² 贴图，
   与 S20 的 cls kit 同款欠账；按 S23 已验证的 `--no-tex` + 运行期共享图集范式重导。
2. **立面附加件资产化**：`BuildTeachingFacadeProps` 里 16 处静态石/砖/金属盒体（檐口压顶、
   压顶暗线、砖基座×2、雨棚前檐、钟塔窗间墙×7 + 顶带、屋顶天线×3）合成
   `teach_facade_extra.glb`，代码只留落位与材质映射。

两翼循环窗阵（`wingGlass` / 夜景亮窗）**不拆**：`DayNightLighting` 按 `Vis_WinGlassBatch`
取玻璃材质驱动夜景，`P22GateShot` 按 `Vis_TeachFacade` / `Vis_FacadeWindows` 分组隐藏诊断，
拆成 GLB 会把这两条耦合打断，收益也只有 ~10–25 dc（盘点结论见 §三）。

## 二、teach kit：19 件重导（`--no-tex`）

```
blender -b art/src/teach/teach.blend -P art/tools/export_teach.py -- --no-tex
→ DONE exported=19
```

| 指标 | 改前 | 改后 |
| --- | --- | --- |
| 19 件 GLB 合计 | 36.1 MB | **1.67 MB**（−95.4%） |
| 单件最大（改后） | — | `teach_shell_south.glb` 491 KB |
| GLB 内嵌 images | 每件 3 张（trim/orm/normal） | **0 张** |

`export_teach.py` 原本不透传 `--no-tex`，本轮补上（与 `export_cls.py` 同参数口径）。
重导后按既定坑位删 19 个 `*.glb.import` 再 `--headless --import`（19/19 成功），否则
`GD.Load<PackedScene>` 返回 null、日志刷「S11 teach glb 未导入」。

运行期材质分流（`CampusSpike.ApplySharedTeachMaterial`）：

| 导入材质 | 处理 |
| --- | --- |
| `teach_wall` / `teach_concrete` / `teach_plinth` / `teach_metal` | `TeachAtlas()` → `GeometryKit.AtlasAsset("TeachAtlas", teach_{trim,orm,normal})`，`AlbedoColor=White` |
| `teach_glass`（BLEND α0.12 双面） | 保留克隆口径，不注入图集 |
| `teach_dark`（窗背板）/ `teach_surround`（窗套） | 纯色，保留克隆口径 |

`teach_{trim,orm,normal}.png.import` 的 `mipmaps/generate` 由关改开——运行期 2K 图集铺到
远景墙面必须开 mipmap（与 cls 同判据），代价 +4 MB 显存。

## 三、立面盘点：哪些 `Vis_*` 该拆、哪些留代码

`GeometryKit.Box("Vis_...` 在 `CampusSpike.cs` 共 31 处（运行时实例约 37）：

- **可安全资产化（16 处运行时）**：檐口压顶/暗线、砖基座×2、雨棚前檐、钟塔窗间墙×7、
  塔女儿墙、天线×3。全部静态轴对齐盒体、6 种纯色材质、无审计按名依赖，只有组名
  `Vis_TeachFacade` 被诊断机位使用。
- **留代码（两翼窗阵/窗框/玻璃/窗台/壁柱/连廊）**：循环生成，挂 `wingGlass` 与自发光
  `wingFrame`；`DayNightLighting.cs:606` 按 `Vis_WinGlassBatch` 取玻璃材质、`SceneWiringAudit`
  数 `Vis_*Batch` 与 `Vis_AC_`=6 / `Vis_Hydrant_`=2 / `Vis_Tree_=10`。拆 GLB 会同时打红夜景
  与审计，且 `VisualMeshBatcher` 已按材质合批，dc 收益接近零。

## 四、立面附加件：`teach_facade_extra.glb`

`art/tools/build_teach_extra.py` 用 16 条 spec（尺寸 + 中心 + 材质）在 Blender 里建盒、
按 6 种材质 join 成 6 个 mesh，pivot 固定世界原点，Godot(X,Y,Z) ↔ Blender(X,−Z,Y) 直接换算：

```
S24_EXTRA meshes=6 verts=128 tris=192
aabb_min=(-26.200, 51.840, -0.000)  aabb_max=(-1.800, 54.200, 23.850)   # Blender 系
```

导出：`export_kit.py --out assets/art/models/teach --only teach_facade_extra --no-tex`
→ **26,248 B**、images=0、6 个 mesh 名＝材质名：

| mesh / 材质 | AABB（Godot 系） | 颜色 |
| --- | --- | --- |
| `Vis_TeachParapet` | x[−26.2,−1.8] y[16.2,16.54] z[−54.2,−53.7] | 0.80 / 0.78 / 0.72 |
| `Vis_TeachParapetShadow` | 同上，y[16.167,16.202] | 0.30 / 0.29 / 0.275 |
| `Vis_TeachBrickBase` | x[−26,−2] y[0,1.15] z[−54,−53.7] | 0.405 / 0.235 / 0.185 |
| `Vis_TeachTowerStone` | x[−18.45,−9.55] y[1.13,16.55] z[−54.2,−53.66] | 0.800 / 0.785 / 0.745 |
| `Vis_TeachConcrete` | x[−18.3,−9.7] y[2.65,2.95] z[−52,−51.84] | 0.62 / 0.60 / 0.565 |
| `Vis_TeachAntennaIron` | x[−14.65,−13.35] y[20.2,23.85] z[−54.05,−53.95] | 0.12 / 0.115 / 0.105 |

代码侧：

- `BuildTeachingFacadeProps` 顶部 `InstantiateTeachAsset("teach_facade_extra", group,
  "Vis_TeachFacadeExtra", Vector3.Zero)`，删除 12 条 `GeometryKit.Box` 源码（运行时 16 个盒体，
  其中砖基座是 `foreach` 两段、窗间墙是三个循环/语句）。
- `ApplyTeachFacadeExtraMaterials` 按 mesh 名 switch 回 `GeometryKit.Solid`，颜色逐值照抄；
  共享实例进 `SolidCache`，AUD-541 与合批口径不变。
- **命名坑**：天线原材质名 `Vis_ClockHand` 会被方法末尾的
  `FindChildren("Vis_Clock*") → Layers = 32` 捕获（钟面专用层），故 mesh/材质改名为
  `Vis_TeachAntennaIron`，颜色不变。

## 五、显存与帧时

`--p1perf`（21:30 夜主楼前机位，预热 60 + 采样 240 帧）：

| 指标 | S22 末 | S23 | S24 | 变化（S24） |
| --- | --- | --- | --- | --- |
| vram_mb | 2284 | 1933 | **1753** | **−180 MB** |
| tex_mb | 2106 | 1755 | 1575 | −180 MB |
| distinct_textures | 109 | 92 | **80** | −12 |
| cpu_bytes_mb | 311 | 234 | 202 | −32 MB |
| dc | 1222 | 1224 | 1224 | 持平 |
| prim | 1,797,350 | 1,797,374 | 1,797,374 | 持平 |
| frame_ms | 33.03 | 35.29 | 35.88 | 噪声带内 |

S24 累计自 S22 末 **2284 → 1753 MB（−531 MB）**。teach 图集是最后一块大欠账；后续加件走
`--no-tex` + 共享图集已是零显存增量。

**dc 为什么没降**：`BuildTeachingFacadeProps` 末尾本来就有 `VisualMeshBatcher.Batch(group)`，
16 个盒体早已按材质合批成少量 draw；拆成 6 个 mesh 只是把「代码建盒」换成「资产建盒」，
dc/prim 不变。本段的收益是**代码几何 −12 处（运行时 −16 盒）、资产成为唯一几何来源**，
不是帧率。

**视觉一致性**：同机位前后图像素差 `>8` 占 7.7%（南立面），但同 build 连续两次截图自身差
`>8` 占 18.9%——树影抖动/抗锯齿噪声大于前后差，判定无结构或材质回归；其余三机位
`>8` 均 ≤1.2%。

## 六、门禁

| 门禁 | 结果 |
| --- | --- |
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 38 warning |
| `dotnet test` | 605/605 |
| headless 主场景 | `SPIKE_PASS built=1893 waypoints=5 walked=101.3m on_floor=True` |
| 宿舍 2F 走查 | `DORM2F_WALK 4/4 fell=False` |
| P1a 自检 | `P1A_PASS checks=1096` |
| 场景接线审计 | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| 代码几何护栏 | `CHECK_NO_CODE_GEOM_PASS files=3 hits=182 baseline=182`（`CampusSpike 170`） |
| `--p1perf` | `frame_ms=32.96 dc=1224 prim=1797374 vram=1753 (tex 1575 / buf 54)` |
| `tools/perf_regression.ps1 -Runs 3` | `PERF_GATE_PASS median=35.72ms base=33.68ms +6.1% dc=1225 prim=1797386 vram=1753MB` |

codegeom 基线本轮 `--update` 收口：全局 **194 → 182**、`CampusSpike.cs` **182 → 170**。

## 七、验收图（`--p1t-teach-s11` 四机位）

`--p1t-teach-s11` 会覆盖 `reports/s11-*.png`；本轮先备份现有图，跑完后把新图另存为
`s24-teach-*.png`，再把 `s11-*.png` 还原，避免旧证据被悄悄换掉。

- `reports/s24-teach-south-facade.png`（dc 1368）：南立面正视——檐口压顶/暗线、砖基座、
  钟塔窗间墙、钟面、空调外机、天线均在。
- `reports/s24-teach-south-east-45.png`（dc 1166）：东南 45°——南立面与东山墙转角连续。
- `reports/s24-teach-low-angle.png`（dc 1334）：低角度仰视——窗台板/滴水槽/压顶出挑正常。
- `reports/s24-teach-window-closeup.png`（dc 1044）：单樘窗近景——墙面颗粒、框/中挺/玻璃、
  窗台板、砖基座分色正常。

## 八、问题与风险

1. **资产 pivot 固定世界原点**：`teach_facade_extra` 的 6 个 mesh 顶点已是世界坐标，
   落位必须 `Vector3.Zero`；若有人在 Godot 里移动 `Vis_TeachFacadeExtra`，整组立面件会整体漂移。
   改尺寸/位置要回 `build_teach_extra.py` 改 spec 后重导。
2. **材质映射按 mesh 名**：`ApplyTeachFacadeExtraMaterials` 的 switch 认节点名；Blender 里改名会让
   对应 mesh 落回 GLB 默认灰（不会崩，但近景分色丢失）。但 **`Vis_Clock*` 前缀不可用**——
   会被钟面 `Layers = 32` 循环吞掉，天线因此命名 `Vis_TeachAntennaIron`。
3. **`--no-tex` 后 `baseColorFactor` 变 0.8 灰**：teach 四类图集材质全部由运行期覆盖，不受影响；
   但 `teach_glass` / `teach_dark` / `teach_surround` 走克隆，颜色来自 GLB factor，改这三类要
   同时改 Blender 材质与代码克隆口径。
4. **dc 无收益是预期**：`VisualMeshBatcher` 已合批；本批只减少代码几何与资产副本数。后续若
   想降 dc，要从两翼窗阵（夜景耦合）或 `BuildPlayground` / `BuildOutsideRing` 地面薄板下手，
   两者都已判定低收益/高风险，需单独立项。
