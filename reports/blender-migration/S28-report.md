# S28 — 南门铁栅资产化

> 批次：P1-2「代码几何 → Blender GLB」第 28 批（S27 后续）
> 日期：2026-12-03
> 基线：`432e39f`（S27 屋顶水箱 / 门头雨棚）

## 一、目标与边界

`BuildCampus` 的南门铁栅（`SouthGate_IronPanel`）是 11 根立杆 + 上下横挡共
13 个 `GeometryKit.Box(`，纯视觉、不给碰撞、无审计/路径引用；开口留在中央，
玩家从 x≈0 通过。本批把这 13 个盒体合成一件单 mesh GLB。

不碰：`SouthGate_PostL/R`、`SouthGate_Beam`、`SouthGate_NamePylon`、石材
caps/bases、竖向名牌、门柱灯与 `SouthGateCoolFill` 灯；这些仍由
`BuildCampus` 生成，AUD-431 的按名检查不受影响。

## 二、资产

| 资产 | mesh | verts | tris | 字节 | 碰撞盒 |
|---|---:|---:|---:|---:|---:|
| `site_south_gate_iron.glb` | 1 | 104 | 156 | 17,344 | 0 |

- 源文件：`art/src/site/site_south_gate_iron.blend`；脚本：
  `art/tools/build_south_gate_iron_s28.py`；`export_kit.py --no-tex`，images=0。
- 局部 AABB（Godot 坐标）：x ±1.275、y 0.005..1.955、z ±0.030；pivot 在
  原 `SouthGate_IronPanel` 位置 `(-3.8, 0, 0.15)`，运行时根名保持不变。
- 13 个盒体在 Blender 里 `join` 成 1 个 mesh，原 `IronBar_0..10` /
  `IronRailTop` / `IronRailMid` 节点名不再单独存在；已确认全仓无按名引用。
- 材质：GLB 内 `SouthGateIron`（metallic 0.72 / roughness 0.52）；运行时
  `OverrideAllSiteAssetMaterials` 换回 `BuildCampus` 的共享 Solid，AUD-541 不变。

## 三、代码接线

`CampusSpike.BuildCampus` 的铁栅段：

- 删除 11 次立杆循环 + 两条横挡的 `GeometryKit.Box`，改为
  `InstantiateSiteAsset(SiteAssetDir, "site_south_gate_iron", campus,
  "SouthGate_IronPanel", new Vector3(-3.8f, 0f, 0.15f))`；
- 资产缺失时只保留 `SouthGateIron` 材质、不生成 fallback（GLB 已入库）。

数字：

- `BuildCampus`：11 → 8 处 `GeometryKit.Box(`（铁栅 3 → 0）。
- `src/CampusSpike.cs`：121 → 118。
- 全局 codegeom：133 → **130**（`CampusSpike 118 / ClassroomPilot 11 / PlayerAvatar 1`）。
- 运行时铁栅 13 个 `MeshInstance` → 1 个；`SPIKE_PASS built=1713` 不变
  （该段原本不计入 `BuiltCount`）。

## 四、视觉 A/B

同机、同 `--p1s28-shot`、09:00 近景：

| 机位 | 全图 >8 差 | 铁栅裁切 >8 差 | dc（旧→新） |
|---|---:|---:|---:|
| `s28-south-gate-iron-0900.png` | 0.382% | 0.655% | 1113 → 1113 |
| `s28-south-gate-night-2100.png` | 40.731% | 59.778% | 1373 → 1373 |

- 白天差异集中在铁栅背后的 NPC/树影；铁栅本身逐像素重合，dc 不变——
  `VisualMeshBatcher` 已把 13 个同材质盒合批，本批收益是「资产成为唯一
  几何来源 + 删掉循环」，不是 dc。
- 21:00 全图差异 40.7% 来自云层相位（与 S26/S27 同因），只验铁栅/门柱/
  名牌拓扑，不作像素 A/B。
- `--p1s28-shot` 是 dev-only：`HidePlayerVisuals` 同时隐藏 `PlayerAvatar`
  与玩家子树里所有 `MeshInstance3D`，避免低机位被角色挂件/头发挡住；
  默认玩法路径不变。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build`（clean rebuild） | 0 error / 38 warning |
| `dotnet test` | 605 / 605 |
| `--headless` | `SPIKE_PASS built=1713 waypoints=5 walked=101.3m on_floor=True` |
| 同上 | `DORM2F_WALK 4/4 fell=False` |
| 同上 | `P1A_PASS checks=1096` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom.py` | `CHECK_NO_CODE_GEOM_PASS files=3 hits=130 baseline=130` |
| `--p1perf` | `frame_ms=34.95 dc=1226 prim=1796138 vram=1752 (tex 1575 / buf 54)` |
| `perf_regression -Runs 3` | `PERF_GATE_PASS median=34.22ms base=33.68ms +1.6%`（dc 1226 / prim 1,796,138 / vram 1752） |

## 六、风险 / 未做

1. **dc/prim 不降**：13 个同材质盒早被 `VisualMeshBatcher` 合批；本批只把
   代码侧 3 处 `GeometryKit.Box` 降为 0，铁栅运行时仍是 1 个 draw。
2. **节点名丢失**：`IronBar_*` / `IronRail*` 已合并；全仓确认无按名取用，
   但后续若要做「单根栏杆交互」需要重新拆 mesh。
3. **无 fallback**：GLB 缺失时南门左侧铁栅直接不生成；这是与 S25/S26/S27
   一致的资产化口径，导入失败会在 `--import` 阶段暴露。
4. **夜景不能做像素 A/B**：云层相位是全局环境光变量；只验拓扑。
5. **白天全景未入库**：`(0,0.2,20)` 机位底部会带入近景树影/灌木，改用铁栅
   近景做白天验收；夜景全景仍保留。
6. **未动校门 fallback**：`BuildSchoolGate` 的 10 处盒体仍是 GLB 缺失兜底，
   codegeom 继续计数但正常路径不渲染。
