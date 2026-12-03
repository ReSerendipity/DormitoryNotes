# S29 — 南门石作 + 教学楼二/三号门廊资产化

> 批次：P1-2「代码几何 → Blender GLB」第 29 批（S28 后续）
> 日期：2026-12-03
> 基线：`bed1f14`（S28 后 HEAD，含并行线 P1-1 simpleperf 文档）

## 一、目标与边界

S28 后 `CampusSpike.cs` 剩 118 处 `GeometryKit.Box(`。本批挑出两组
**固定尺寸、无碰撞、无审计按名计数依赖** 的盒体：

- **南门石作 4 件**：左门柱柱帽/柱础、右侧名碑压顶/碑座。
  `SouthGate_PostL_Cap/Base`、`SouthGate_NameCap/Base` 在全仓没有任何
  按名读取（`P1aSelfTest` 只取 `SouthGate_PostL_Lamp`），可以整组进 GLB。
- **教学楼二/三号门廊 12 件**：两栋楼各 3 个柱础 + 3 个柱帽 + 1 个门廊屋顶；
  另带 2 块楼名匾背板（`NamePlaque_TB2/3`），共 16 mesh。
  `ColBase_* / ColCap_* / PorchRoof_* / NamePlaque_TB*` 在 `src/Audit`
  与 `P1aSelfTest` 中均无引用。

明确不动：

- 左门柱灯头 `SouthGate_PostL_Lamp`：`P1aSelfTest` 按路径
  `../Campus/SouthGate_PostL_Lamp` 取材质，必须保留代码节点。
- 门廊圆柱 `Pillar_<index>_<p>` 仍是 `GeometryKit.Cylinder`（护栏只数 Box）；
  楼名 `Label3D` 保留。
- `BuildSchoolGate` 的 10 处盒体是 `gate_campus.glb` 缺失时的 fallback，
  正常路径被 `BuildGateModel` 隐藏，不删（同 S27/S28 结论）。
- 女儿墙/压顶/勒脚（`Parapet*` / `PlinthBand*`）仍受 `AUD-421/422/423/430`
  按名计数与 `BoxMesh` 尺寸约束，留代码。

## 二、资产

| 资产 | mesh | verts | tris | GLB 字节 | 碰撞盒 |
|---|---:|---:|---:|---:|---:|
| `site_south_gate_stone.glb` | 4 | 32 | 48 | 8,696 | 0 |
| `teach_porch_trim.glb` | 16 | 128 | 192 | 28,364 | 0 |

- 源文件：`art/src/site/site_s29_porch_gate.blend`；构建脚本：
  `art/tools/build_s29_porch_gate.py`；导出统一 `export_kit.py --no-tex`，
  GLB 内 `images=0`，运行期按 mesh 名换回原有共享材质。
- 两件都以 **campus 世界坐标**烘焙顶点（glTF 根节点在原点），运行时
  `Position=Vector3.Zero`。门廊的 x 取 `basePos.X + p*(size.X/4)`，
  z 取 `basePos.Z + size.Z/2 + 1.4`（二/三号均为 −67.1）。
- 材质分流：
  - 南门：`PostL_*` → `gateCap`（`SouthGateCapStone`），`Name*` → `granite`
    （`SouthGateGranite`）；四件 mesh 全部 `Layers=32`，与门柱/名碑一致
    只吃冷天光。
  - 门廊：柱础/柱帽 → `DoorDark`；`PorchRoof_2/3` → 各自 `TBRoof2/3`；
    匾背板 → `BoardFrame`。

## 三、代码接线

`src/CampusSpike.cs`：

- `BuildCampus` 南门段：删掉 4 次 `GeometryKit.Box` 与对应 `AddChild`，
  改为一次 `InstantiateSiteAsset(..., "site_south_gate_stone", campus,
  "Vis_SouthGateStone", Vector3.Zero)`；layer 32 改为遍历新根下的
  `MeshInstance3D` 设置。
- `BuildTeachingShell`：删掉每栋 2×3 个柱础/柱帽盒体 + 屋顶 + 匾背板
  （8 处/栋），改为 `index==2` 时一次性实例化含两栋全部 16 mesh 的
  `teach_porch_trim.glb`，再按 `ColBase_<building>_<p>` 等名字覆盖材质。
  只实例化一次，避免二号楼/三号楼各建一份重复节点。

数字：

- `src/CampusSpike.cs`：118 → **110**。注意护栏数的是**源码调用点**：
  柱础/柱帽各有 3 次循环但只算 1 处，所以本批删掉 8 处 `GeometryKit.Box(`
  源码调用（南门 4 + 门廊 4），对应运行时 **20 个盒体**（南门 4 + 两栋门廊 16）。
- 全局 codegeom：130 → **122**（`CampusSpike 110 / ClassroomPilot 11 / PlayerAvatar 1`）。
- 运行时可见 mesh 数不变（4 + 16 与原盒体一一对应），
  `SPIKE_PASS built=1713` 不变。

## 四、视觉 A/B

同机、同 `--p1s29-shot`、09:00，新旧两版各跑一次（旧版用临时回退
`CampusSpike.cs` 后重编，探针与机位完全相同）：

| 机位 | 全图 >8 差 | 局部 >8 差 |
|---|---:|---:|
| 南门全景 `s29-new-gate-0900.png` | 0.437% | 左柱 0.271% / 名碑 0.435% |
| 二号楼门廊 `s29-new-porch2-0900.png` | 0.063% | 屋顶 0.023% / 柱列 0.026% |
| 三号楼门廊 `s29-new-porch3-0900.png` | 0.008% | 中心 0.012% |

- 南门差异来自 NPC 走动、树叶与云层；门廊差异与 S26/S27 同量级
  （<0.1%），资产与旧盒体重合。
- **门廊取证的限制**：二/三号楼紧贴一号楼北墙（间隙约 2.5 m），
  地面正面机位会被一号楼包住。`--p1s29-shot` 在拍门廊时临时隐藏
  `TeachingBuilding` 节点，拍完恢复；这是 dev-only 探针行为，
  默认玩法路径不变。
- 节点级核验（调试打印后已删除）：`ColBase_2_0` 中心 `(-14, 0.17, -67.1)`、
  `PorchRoof_2` 中心 `(-14, 4.4, -67.1)`、`NamePlaque_TB2` 中心
  `(-14, 5.6, -68.1)`，尺寸分别为 0.72×0.34×0.72、9.36×0.35×3、
  2.1×0.85×0.06，与旧代码逐值一致；16 个 mesh 均 `visible=True`。
- 21:00 南门 `s29-new-gate-night-2100.png` 只验 topology：柱帽/柱础、
  名碑压顶/碑座与门柱、铁栅、亮窗、路灯均正常；夜景不做像素 A/B
  （云层相位，与 S26–S28 同因）。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error / 38 warning |
| `dotnet test` | 605 / 605 |
| `--headless` | `SPIKE_PASS built=1713 waypoints=5 walked=101.3m on_floor=True` |
| 同上 | `DORM2F_WALK 4/4 fell=False` |
| 同上 | `P1A_PASS checks=1096` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom.py` | `PASS files=3 hits=122 baseline=122` |
| `--p1perf` | `frame_ms=34.01 dc=1226 prim=1796138 vram=1752 (tex 1575 / buf 54)` |

dc/prim/vram 与 S28（1226 / 1,796,138 / 1752）完全一致：这些盒体早已被
`VisualMeshBatcher` 合批，本批收益是「资产成为唯一几何来源 + 删 8 处
源码盒调用」，不是帧率。

## 六、风险 / 未做

1. **门廊资产是两栋合一**：以后若要单独隐藏二号楼或三号楼门廊，需要按
   mesh 名筛；当前没有这种需求。
2. **无 fallback**：GLB 缺失时南门四件石作与门廊 16 件直接不生成，
   与 S25–S28 口径一致；导入失败会在 `--import` 阶段暴露。
3. **夜景未做像素 A/B**：云层相位是全局环境变量，只验 topology。
4. **校门 fallback 未动**：`BuildSchoolGate` 10 处继续计入 codegeom，
   删它需要单独决定是否放弃资产缺失兜底。
5. **剩余 122 处的大头仍是审计钉死件与地面薄板**：宿舍 2F 墙/楼板/踏步、
   水房门套/墙裙、操场/外环地面等，判定留代码（见 S22 §七与 NEXT §8 P1-2）。
