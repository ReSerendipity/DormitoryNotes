# B5b · 南缘土台/土坎 + 土带视觉盖片 → Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B5b（B5 第 2 批）
> 范围：`BuildSouthBoundary` 的 `SouthEdgeShelf` ×2 / `SouthEdgeBerm` ×2，
> `AddBand` 的 `Outside_<S|N|W|E>_Mesh` ×4；换单套件 `south_edge_real_s69.glb`
> （6 mesh / 2,796 tris / 1 材质名 / images=0 / 附加碰撞 0）。
> 不碰 `SouthBoundary` 隐形判定体、`Outside_X` 碰撞本体（AUD-607）、校门/围墙；未 commit / 未 push。

## 0. 摘要

- `SouthEdgeShelf`（71.4×0.06×3，两段）与 `SouthEdgeBerm`（71.4×0.75×2，两段）换真模：
  土台为倒角+内凹面板薄板；土坎保留 0.75m 全高但顶部改为不规则圆冠（P1a 读
  `GetAabb().Size.Y ≤ 1`，实测 0.75 保持）。
- 4 条土带视觉盖片（`Outside_*_Mesh`）换真模倒角土板；`AddBand` 改为只建
  `StaticBody3D`+`BoxShape3D` 碰撞本体，视觉由套件按名提供，`BuiltCount += 2` 口径不变。
- 零新增碰撞；`Outside_S/N/W/E` 碰撞体与尺寸逐值不动（AUD-607 PASS）。

## 1. 门禁实测

与 B5a-c 合并收口态一致，见 `reports/archive/blender-migration/B5a-outside-ring.md` §1 与
`b5abc/final-*`：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4 4/4；
`check_no_code_geom` hits=8 baseline=8；`audit_code_geometry --check` content_sites=28 baseline=28
（扫描 99）；`check_local_paths` 2665；headless `built=1818 / P1A 1332 / DORM2F 4/4`；
`--audit` 221/0/48；`--p22-perf` 28.65/29.47/28.88 ms（dc 679 / prim 867,470 / vram 1756）。

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_south_edge_s69.py` |
| `.blend` | `art/src/site/south_edge_real_s69.blend`（116,751 B） |
| GLB | `assets/art/models/site/south_edge_real_s69.glb`（155,192 B） |
| 碰撞表 | `south_edge_real_s69.colliders.json`（空盒） |

- 顶层 6 mesh：`SouthEdgeShelf`、`SouthEdgeBerm`、`Outside_S_Mesh`、`Outside_N_Mesh`、
  `Outside_W_Mesh`、`Outside_E_Mesh`；材质 `OutsideDirt`；images=0 / cameras=0 / lights=0 /
  colliders=0。
- `check_glb.py`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT PASS；**PIVOT FAIL 预期**
  （土坎按局部中心建）。

### 2.1 几何清单

| Mesh | tris | 局部 AABB | 旧等价 |
|---|---:|---|---|
| `SouthEdgeShelf` | 476 | 71.4×0.06×3 | Box 71.4×0.06×3 |
| `SouthEdgeBerm` | 416 | 71.4×0.75×2 | Box 71.4×0.75×2 |
| `Outside_S_Mesh` | 476 | 152×0.06×16 | Box 152×0.06×16 |
| `Outside_N_Mesh` | 476 | 152×0.06×16 | Box 152×0.06×16 |
| `Outside_W_Mesh` | 476 | 16×0.06×170 | Box 16×0.06×170 |
| `Outside_E_Mesh` | 476 | 16×0.06×170 | Box 16×0.06×170 |
| **合计** | **2,796** | — | 6 mesh |

## 3. C# 接入

- `BuildOutsideRing`：实例化 `south_edge_real_s69`（kit 根 `SouthEdgeKit`），取 4 个
  `Outside_*_Mesh` 网格；`AddBand(..., visual)` 增加可选视觉参数（为空只告警不回退）。
- `BuildSouthBoundary`：取 `SouthEdgeShelf`/`SouthEdgeBerm` 网格，仍按 `sign ∈ {-1,+1}`
  建两段（Godot 对同名兄弟自动改 `@Node3D@N`，与旧代码同口径），位置/材质不变。

## 4. 审计同步与探针

- 删除 3 条锚点（SouthEdgeShelf/Berm/Outside_Mesh），其后 CampusSpike 锚点整体 +36 重锚。
  content_sites 33→28（B5b 段 5 个构造点中 3 条锚点，含 2+2+4 实例）；
  旧护栏 11→8（AddBand 1 处 + SouthEdge 2 处 `GeometryKit.Box(`）。
- 运行期探针：两段土台/土坎按位置在树、ArrayMesh、AABB/位置正确；`Outside_X` 碰撞
  StaticBody3D+BoxShape3D 保留；`Outside_*_Mesh` ArrayMesh；套件根释放；全部 PASS。

## 5. 截图

`reports/archive/blender-migration/b5abc/{before,after}/south-edge.png`：机位 `(0,2.5,38) / yaw 180°`
从校内向南看校门与南缘；before 为旧盒，after 为真模。

## 6. 遗留风险

1. 土坎顶面为程序化不规则网格，非像素级复刻旧盒平面；包络 0.75m 精确保持。
2. 同名兄弟节点的 `@Node3D@N` 改名行为与旧代码一致（Godot 运行时规则），P1a 只读第一条。
3. 工作区未 commit / 未 push。
