# B5a · 室外环带可见件（Tread/Apron/Weed/Blade/Pebble）→ Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B5a（B5 第 1 批）
> 范围：`BuildOutsideRing` 的 4 条踩踏土路、4 条墙根散水、120 簇×3 瓣杂草（UnitSphere ×360）、
> 60 粒碎石；换单套多件真模 `outside_ring_real_s68.glb`（10 mesh / 3,948 tris / 6 材质名 /
> images=0 / 附加碰撞 0）。不碰土带碰撞 `Outside_X`（StaticBody3D+BoxShape3D）、围墙/操场/湖、
> B5b/B5c 及任何锁定项；未 commit / 未 push。

## 0. 摘要

14 个可见构造点（旧护栏 `GeometryKit.Box(` 8 处 + `UnitSphere` 实例 1 处 + 草叶/碎石计数）
升级为 Blender 5.3 真模套件 `outside_ring_real_s68`：

- `Tread_S/N/W/E`、`Apron_S/N/W/E`（8 件）：保留旧盒完整包络，做周边倒角石沿 + 内凹面板
  （落差 2.5mm、倒角 4mm），顶面法线 +Y。
- `BladeProto`（1 件）：有机草丛原型（3 片锥形叶融合，归一化到 1×1×1），替代
  `UnitSphere` 共享球；运行期仍按旧随机种子/缩放逐瓣实例化，360 个 `Blade_j` 节点名与
  父级 `Weed_i` 不变、共享同一网格。
- `PebbleProto`（1 件）：不规则低多边形石块（icosphere 抖动 + 压扁，归一化 1×1×1），
  60 个 `Pebble_i` 仍按旧随机尺寸 `Scale=(sx,sy,sz)` 实例化。

零新增碰撞、零交互；`BuiltCount` 计件口径完全不变（headless `SPIKE_BUILT nodes=1818`）。

## 1. 门禁实测（B5a-c 合并收口态，日志 `b5abc/final-*`）

| 门禁 | 结果 |
|---|---|
| `dotnet build --no-incremental` | **0 错 / 30 条既有 addon 警告**（`final-rebuild.log`） |
| xUnit | **772/772**（`final-xunit.log`） |
| gdUnit4Net | **4/4**（`final-gdunit4.log`） |
| `check_no_code_geom.py` | **PASS files=2 hits=8 baseline=8**（B5a 段 20→11，B5b 段 11→8） |
| `audit_code_geometry.py --check` | **PASS content_sites=28 baseline=28**（扫描 99；0 stale / 0 unclassified） |
| `check_local_paths.py` | **PASS files=2665** |
| headless `--quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| `--p22-perf` ×3 | **28.65 / 29.47 / 28.88 ms；dc=679；prim=867,470；vram=1756** |

> 性能读数说明：本机当前有高占用进程（Doubao/RayLink/audiodg 等），frame_ms 较 B4e 基线
> 20.6–22.0ms 升高 6–9ms；稳定量 `dc` 由 691 降到 679、`vram` 持平 1756，无贴图新增
> （images=0）。`prim` 由 1,326,869 降到 867,470，主要来自 360 个共享球基元改为共享
> GLB 原型后合批/实例口径变化；已在报告中如实记录，不写作“性能全绿”。

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_outside_ring_s68.py` |
| `.blend` 源文件 | `art/src/site/outside_ring_real_s68.blend`（119,458 B） |
| GLB | `assets/art/models/site/outside_ring_real_s68.glb`（226,976 B） |
| 碰撞表 | `outside_ring_real_s68.colliders.json`（`{"units":"m","boxes":[]}`） |
| 导入旁文件 | `outside_ring_real_s68.glb.import` |

- GLB 顶层 10 mesh：`Tread_S/N/W/E`、`Apron_S/N/W/E`、`BladeProto`、`PebbleProto`；
  6 材质名（`OutsideTread`/`OutsideApron`/`BushLeafDark`/`BushLeaf`/`TreeLeafWinter`/
  `OutsidePebble`）；images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；
  每件单材质槽、根无旋转、colliders=0。
- `check_glb.py --max-tris 6000 --require-mesh ...`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/
  ORIENT 全 PASS；**PIVOT FAIL 为预期**（多件套件按各自旧节点中心建，`ymin=-0.5`），不写作全绿。

### 2.1 几何清单（node-local，1 unit = 1m；锚点 = 旧节点中心）

| Mesh | tris | 局部 AABB | 旧等价 |
|---|---:|---|---|
| `Tread_S/N` | 476 | 152×0.015×2.2 | Box 152×0.015×2.2 |
| `Tread_W/E` | 476 | 2.2×0.015×164.6 | Box 2.2×0.015×164.6 |
| `Apron_S/N` | 476 | 152×0.025×0.5 | Box 152×0.025×0.5 |
| `Apron_W/E` | 476 | 0.5×0.025×169 | Box 0.5×0.025×169 |
| `BladeProto` | 60 | 1×1×1 | UnitSphere r0.5 h1（缩放实例） |
| `PebbleProto` | 80 | 1×1×1 | Pebble Box（随机尺寸经 Scale） |
| **合计** | **3,948** | — | 10 mesh |

## 3. C# 接入（`src/CampusSpike.cs`）

- `BuildOutsideRing`：实例化 `outside_ring_real_s68`（kit 根 `OutsideRingKit` 挂 `outside`），
  逐件 `AdoptKitMesh(Tread_/Apron_*)` 并显式重钉旧节点中心；`FindKitMesh` 取
  `BladeProto`/`PebbleProto`；释放 kit 根。
- 杂草循环保留 `Weed_i` 组与 3 个 `Blade_j` 子节点，只把 `Mesh = UnitSphere` 换成
  `Mesh = bladeProto`；碎石循环改为创建 `Pebble_i` + 共享 `pebbleProto` +
  `Scale=(sx,sy,sz)`。
- 删除已无引用的 `private static readonly SphereMesh UnitSphere` 字段。
- 缺失 GLB 时只 `GD.PushError`，不回退代码几何（与 B4a–B4e 一致）。

## 4. 审计同步

- `audit_code_geometry.py`：删除 10 条锚点（Tread×4 / Apron×4 / Weed-UnitSphere / Pebble），
  删除 `UnitSphere` 字段 excluded_infra 锚点；其余 CampusSpike 锚点按新行号重锚。
  content_sites 43→33（B5a 段），扫描 115→104；旧护栏 `GeometryKit.Box(` 20→11。
- 运行期探针（临时 `B5aProbe`，收口前删除）：Tread/Apron 各 4、Weed 120、Blade 360、
  Pebble 60、零碰撞、8 件 AABB/位置逐值、ArrayMesh、共享材质身份、套件根释放，24/24 PASS。
- `--audit` 未改锁（AUD-601~607 全部原样通过：4/4/120/360/60 + 零碰撞 + Outside 碰撞体）。

## 5. 截图（`reports/archive/blender-migration/b5abc/`）

- `before/ring-aerial.png` 与 `after/ring-aerial.png`：临时 `B5Shot`（已删）同机位
  `(0,80,100) / pitch -28°` 俯瞰校园外环；before 按旧包络重建盒/球，after 为真模。
- 另见 B5b/B5c 机位（同一归档目录）。

## 6. 遗留风险

1. `BladeProto`/`PebbleProto` 为归一化单位原型 + 运行期非均匀 `Scale`，与旧
   「UnitSphere/Box 随机缩放」包络等价，但表面细节不同（更规则的低多边形）。
2. 套件含 10 mesh，`check_glb` PIVOT 预期 FAIL；报告不写作全绿。
3. 性能 frame_ms 受本机高负载影响高于 B4e 基线；`dc/vram` 稳定或改善，待机器空闲时复测。
4. 工作区保留 B0–B4e 未提交改动 + B5a/B5b/B5c 改动；**未 commit / 未 push**。

## 7. 可重现命令

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_outside_ring_s68.py -- --out art\src\site\outside_ring_real_s68.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\outside_ring_real_s68.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only outside_ring_real_s68 --no-tex
godot --headless --path . --import
python art\tools\check_glb.py assets\art\models\site\outside_ring_real_s68.glb --max-tris 6000 --require-mesh Tread_S --require-mesh BladeProto --require-mesh PebbleProto
```
