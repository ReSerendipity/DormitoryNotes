# S27 — 宿舍屋顶水箱 / 门头雨棚资产化

> 批次：P1-2「代码几何 → Blender GLB」第 27 批（S26 后续）
> 日期：2026-12-03
> 基线：`e74da36`（S26 两翼静态立面）

## 一、目标与边界

S26 后 `BuildFacadeTrim` 仍有 31 处 `GeometryKit.Box(`，是 `CampusSpike.cs` 里最大的
单方法集群。逐项拆分后：

- **宿舍屋顶水箱 9 件**（箱体 / 双腿 / 泛水 / 爬梯 / 三级踏棍 / 出水嘴）与
  **宿舍门头雨棚 3 件**（顶板 / 左右斜撑）是固定尺寸、只宿舍使用、纯视觉、
  无碰撞、无路径依赖的活代码。本批把这两组收成 GLB。
- 女儿墙/压顶（`Parapet*`）、勒脚（`PlinthBand*`）、门廊过梁/名牌
  （`PorchLintel*` / `NamePlaque*`）仍留代码：前两者按楼体尺寸生成，
  且 `AUD-421/422/423/425/427/429` 按节点名/数量逐项钉死；后者宽度随字号变化。
- 教学楼的屋顶天线已由 S24 的 `teach_roof_equip` 覆盖；`roofAntenna` 代码分支
  仅在 `tag=="Teach" && !visualFromAsset` 时可达，当前调用不可达，本批不动。
- `BuildSchoolGate` 的 10 处盒体是 `gate_campus.glb` 的**程序化 fallback**，
  正常加载时被 `BuildGateModel` 隐藏；本批不删 fallback，避免资产缺失时无校门。

本批不碰碰撞、P1a 路径、AUD 规则和任何 GLB 以外的视觉语义。

## 二、资产

| 资产 | mesh | verts | tris | 字节 | 碰撞盒 |
|---|---:|---:|---:|---:|---:|
| `site_dorm_roof_tank.glb` | 9 | 104 | 172 | 21,384 | 0 |
| `site_dorm_door_canopy.glb` | 3 | 24 | 36 | 6,504 | 0 |

- 源文件：`art/src/site/site_dorm_roof.blend`；构建脚本：
  `art/tools/build_dorm_roof_s27.py`；导出统一 `export_kit.py --no-tex`，
  GLB 内 `images=0`，运行期共享材质覆盖。
- 节点名保持审计口径：水箱 9 个节点全部以 `RoofTank` 开头，雨棚 3 个节点
  全部以 `DoorCanopy_` 开头；根节点分别叫 `Vis_RoofTank_Dorm` /
  `Vis_DoorCanopy_Dorm`，不参与前缀计数。
- 材质：水箱 `RoofEquip`，雨棚 `Parapet`；运行时
  `OverrideAllSiteAssetMaterials` 换回 `BuildFacadeTrim` 已缓存的共享 Solid，
  `AUD-541` 不受影响。
- 局部 AABB（Godot 坐标）：
  - 水箱：x ±1.450、y 0..2.050、z ±1.100；pivot 在落地中心。
  - 雨棚：x ±1.500、y −0.405..0.070、z ±0.550；pivot 在顶板中心。

## 三、代码接线

`CampusSpike.BuildFacadeTrim`：

- `if (roofTank)` 内 6 行盒体 + 3 次踏棍循环 + 1 个出水嘴圆柱，替换为
  `InstantiateSiteAsset(SiteAssetDir, "site_dorm_roof_tank", parent,
  "Vis_RoofTank_Dorm", (cx−size.X*0.2, roofTop, cz))`；`BuiltCount += 9` 保持
  运行时可见 mesh 计数。
- `if (tag=="Dorm")` 内 3 行雨棚盒体，替换为
  `InstantiateSiteAsset(..., "site_dorm_door_canopy", parent,
  "Vis_DoorCanopy_Dorm", (cx, 2.78, z1+0.55))`；`BuiltCount += 3`。
- 资产缺失时只打 warning、不生成 fallback；GLB 已入库，运行期没有第二条代码路径。

数字：

- `BuildFacadeTrim`：31 → 22 处 `GeometryKit.Box(`。
- `src/CampusSpike.cs`：130 → 121。
- 全局 codegeom：142 → **133**（`CampusSpike 121 / ClassroomPilot 11 / PlayerAvatar 1`）。
- 运行时 mesh 数：水箱仍 9、雨棚仍 3，`SPIKE_PASS built=1713` 不变。

## 四、视觉 A/B

同机、同 `--p1s27-shot`、09:00：

| 机位 | 全图 >8 差 | 立面裁切 >8 差 | dc（旧→新） |
|---|---:|---:|---:|
| `s27-dorm-canopy-0900.png` | 0.589% | 0.091%（去地面 NPC）/ 0.054%（雨棚中心） | 829 → 829 |
| `s27-dorm-roof-0900.png` | 0.046% | 0.015%（屋顶裁切）/ 0.004%（水箱中心） | 1682 → 1682 |

- 全图差异主要来自宿舍门口 NPC 的呼吸/走动；把裁切抬到立面后降到 0.091%，
  雨棚中心 0.054%，属于同一帧内人物/阴影的正常抖动。
- 屋顶机位把相机抬到 y=14、朝北回看，水箱箱体、双腿、泛水、爬梯和落影完整；
  裁切差异 0.015%，资产与旧盒体逐像素一致。
- 21:00 `s27-dorm-canopy-night-2100.png` 只作亮窗/雨棚拓扑验收：同一资产前后
  两次相隔数分钟，云层相位使全图差异 92.9%，不能作为像素 A/B（与 S26 夜景
  同一结论）。夜景里雨棚、门洞、两排亮窗和 `公共电话` 牌均正常。
- `--p1s27-shot` 是 dev-only：临时隐藏 `PlayerAvatar`，避免第三人称角色头发
  挡住近景；默认玩法路径不变。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 38 warning |
| `dotnet test` | 605 / 605 |
| `--headless` | `SPIKE_PASS built=1713 waypoints=5 walked=101.3m on_floor=True` |
| 同上 | `DORM2F_WALK 4/4 fell=False` |
| 同上 | `P1A_PASS checks=1096` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom.py` | `CHECK_NO_CODE_GEOM_PASS files=3 hits=133 baseline=133` |
| `--p1perf` | `frame_ms=33.16 dc=1225 prim=1797586 vram=1752 (tex 1575 / buf 54)` |
| `perf_regression -Runs 3` | `PERF_GATE_PASS median=33.74ms base=33.68ms +0.2%`（dc 1226 / prim 1,797,598 / vram 1752） |

## 六、风险 / 未做

1. **不是性能批次**：9+3 个 mesh 仍在，dc 与 S26 持平（829/1682）；本批目的是
   把最后两组固定尺寸的活代码视觉搬到 Blender，避免继续在 C# 里叠盒体。
2. **水箱/雨棚只覆盖宿舍**：食堂的 `Parapet/PlinthBand`、两楼的
   `PorchLintel/NamePlaque` 仍按尺寸在代码里生成，未纳入本批。
3. **审计节点数靠“9 个独立 mesh + 3 个独立 mesh”保住**：没有改
   `SceneWiringAudit`；如果以后要把 9 件合并成 1 个 mesh，必须先改
   `AUD-425` 的口径并重跑审计。
4. **夜景不能做像素 A/B**：云层相位是全局环境光变量；S26/S27 都只能验拓扑。
5. **近景有 NPC**：雨棚机位地面会带到 NPC 头顶，报告里的 0.091% 是抬裁切后的
   立面；如果要求“纯净验收图”，需要在 shot 模式里临时隐藏 NPC 组。
6. **校门 fallback 未动**：`BuildSchoolGate` 的 10 处盒体仍是 GLB 缺失时的
   兜底，codegeom 会计数但正常路径不渲染；删它需要单独决定是否放弃 fallback。
