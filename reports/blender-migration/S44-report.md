# S44 · 灯泡发光体资产化（P1-2 第五批之一）

日期：2026-12-05
上批：S43（`611f5b9`，203/水房 10 段墙壳，57 → 47）
本批：**47 → 44**（−3 处源码调用点）

---

## 1. 目标与边界

`check_no_code_geom.py --list` 的 47 处里，按 `p1-2-geom-batch` §1 逐簇筛了一遍，
可动的只剩「发光体」这一小撮：

| 簇 | 处 | 结论 |
|---|---|---|
| `BulbGlobe` | 3 | **本批做**（零耦合：`src/Audit/`、`src/P1*.cs`、`src/World/` 全域 grep 无引用） |
| `WGlowD` | 2 | **试了，撤回**——AUD-412 要求 `Mesh is BoxMesh`，见 §6 |
| `Tread`/`Apron` | 8 | 地面薄板族（土路/散水），skill §1「不要碰」 |
| `Track`/`Field`/`Surface` | 9 | 操场/停车场地面，同上 |
| `Vis_GateApronRoad`/`OuterGround` | 2 | 同上 |
| `Step_*`/`StairRampVis`/`Dorm1F_Floor`/`Teach1F_Floor` | 7 | AUD-282/283 钉 `BoxMesh` 与板面 y，行走依赖 |
| `Pebble_` | 1 | AUD-605 按前缀数 60 粒，且逐粒随机尺寸 |
| `SouthEdgeShelf`/`Berm` | 2 | P1a 直读 `../Campus/SouthEdgeBerm` |
| `*_RoofTrim` | 4 | AUD-430 判 `BoxMesh` 薄板 |
| `SouthGate_BeamMesh` | 1 | `Visible=false` 的 `GateConcrete` 材质账（AUD-402/552），换成 GLB 无意义 |
| `SouthGate_PostL_Lamp` | 1 | P1a 读 `.MaterialOverride`；DayNightLighting 收集组边界 |
| `Path_TB2/TB3` | 2 | 带 UV scale 的水泥步道（地面薄板族） |
| `PlayerAvatar.Box()` | 1 | 整套角色衣饰，不按单件处理 |

本批只做 `BulbGlobe` 3 处（运行时 9 个灯泡：宿舍 F1 门厅 ×2、宿舍 F2 走廊 ×2、教学楼 ×5）。

## 2. 资产表

| 文件 | 内容 | 大小 |
|---|---|---|
| `assets/art/models/prop/prop_bulb_globe.glb` | 1 mesh `BulbGlobe`，0.16×0.22×0.16，网格中心在原点 | 2,596 B |
| `assets/art/models/prop/prop_bulb_globe.glb.import` | Godot 导入旁车 | 1,183 B |
| `assets/art/models/prop/prop_bulb_globe.colliders.json` | 空（无碰撞件） | 36 B |
| `art/src/prop/bulb_s44.blend` | 源场景（1 集合） | 见 `git show --stat` |
| `art/tools/build_bulb_s44.py` | 建件脚本，`(x,-z,y)` 映射、只应用 scale | — |

单 mesh 件：Godot 导入后根节点本身就是 `MeshInstance3D`（名为 `prop_bulb_globe`），
`OverrideAllSiteAssetMaterials` 的「单 mesh 收回根」分支直接覆盖材质。

## 3. 接线

`CampusSpike.BuildLightingProps` 三处（宿舍 F1 / 宿舍 F2 / 教学楼灯组）原本各写一遍：

```csharp
bulb.AddChild(GeometryKit.Box("BulbGlobe", new Vector3(0.16f, 0.22f, 0.16f),
    new Vector3(0, -0.1f, 0), GeometryKit.Glow("InteriorBulb", new Color(1f, 0.93f, 0.72f), 1f)));
```

现在统一走：

```csharp
AddBulbGlobe(bulb);   // 实例化 prop_bulb_globe，位置 (0,-0.1,0)，按名换回 InteriorBulbMaterial
```

- 灯节点名（`宿舍楼_F1_Bulb_00` 等）与 `OmniLight3D` 一律不动；
- `BuiltCount` 只数灯节点（`+= 1`），本批不变，仍是 `built=1699`；
- `InteriorBulb` 自发光改为一份共享实例（原来三个调用点各 new 一份，颜色/强度完全相同）。

## 4. 计数

- 源码调用点：3 → 0（`hits` 47 → 44）；
- 运行时盒：9 个灯泡（2 + 2 + 5），仍是 9 个 `MeshInstance3D`，dc 不变。

## 5. 等价证据

**无像素 A/B**（灯泡 0.16×0.22×0.16，headless 没有合适机位；按 skill §4 用数值核对）：

- GLB 顶点包围盒 `min(-0.08,-0.11,-0.08) / max(0.08,0.11,0.08)` → 恰为 0.16×0.22×0.16；
- 代码里的下挂偏移 (0,-0.1,0) 由实例根 `Position` 承担，与旧 `GeometryKit.Box(..., pos)` 同值；
- 材质：`InteriorBulb` Glow 1.0 / 色 (1,0.93,0.72)，实例化后 `OverrideAllSiteAssetMaterials` 覆盖，
  与旧调用点传入的是同一套参数（现在还是同一个 `Material` 对象）；
- `SPIKE_PASS built=1699` 与上批逐字相同，说明建件计数口径未漂。

## 6. 撤回的尝试：WGlowD 亮窗片（重要）

先把宿舍南立面两片亮窗也做成了 `dorm_glow_panes.glb`（2 mesh，节点 translation
`(11,6.4,-78.9905)` / `(23,6.4,-78.9905)` 逐位保留），P1a 的
`../Campus/WGlowD_0` 直接路径用 `AdoptDormShell` 提升满足。结果：

```
SCENE_AUDIT_FAIL AUD-412 窗光片均为 BoxMesh（发光材质语义）
SCENE_AUDIT_PASS checks=218 na=1 failures=1
```

`SceneWiringAudit` 的 AUD-411/412 是**成对钉死**的：411 数 `WGlow` 前缀 25 件，
412 再要求 `WGlowT_0/1`、`WGlowD_0/1` 的 `Mesh` 必须是 `BoxMesh`。GLB 进来是 `ArrayMesh`，
412 必红，且这条判据不允许放宽（发光材质的语义靠 `BoxMesh` 面 UV 兜住）。

**处置**：撤掉窗光片资产（`dorm_glow_panes.glb/.import/.colliders.json` 已删，blend 与脚本
只留灯泡），代码恢复原 `GeometryKit.Box` 两片，并在原地留注释写明「S44 边界」。
`hits` 因此是 44 而不是 42。

`AdoptDormShell` 顺带修了一个真坑：它原来只扫 GLB 根的**直接子级**，而 glTF 常出现
「导入根 → 资产名 Node3D → mesh」两层（`dorm_glow_panes` 就是），结果一个都匹配不上、
整包被 `QueueFree`，P1a 报 `Node not found: "../Campus/WGlowD_0"`。现在改成
`FindChildren(..., recursive:true)` + `mesh.GetParent()?.RemoveChild(mesh)`。
S43 的 10 段墙壳在每次 headless 里都走这条路径，已随之复验（P1a 1102 / 三条行走全绿）。

## 7. 门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error / 38 警告（基线） |
| `dotnet test` | 605/605 |
| `godot --headless` | `SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True` |
| P1a | `P1A_PASS checks=1102` |
| 行走 | `DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2`、`DORM2F_WATER_WALK 2/2`、`CLASSROOM_WALK 4/4`，全 `fell=False` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom` | `hits=44 baseline=44` |
| 性能 | 见 §8 |

## 8. 性能（含同机对照）

| 组 | 采样 | frame_ms | dc | prim | vram |
|---|---|---|---|---|---|
| 本批 | 3 | **35.60 / 35.94 / 39.09** | **1174** | 1,785,212–1,789,436 | 1726 |
| 对照（`git stash` 撤回本批两个源码文件，重建后同机 1 次） | 1 | **35.34** | **1189** | 1,789,436 | 1726 |
| 基线（2026-12-04 23:31 干净树） | 9 | 30.96 | 1188 | 1,789,424 | 1726 |

- **帧时**：对照 35.34 → 本批 35.60/35.94，差 +0.3~0.6 ms，落在取基线时 30.29–32.02 的同量级
  抖动里，**不算回归**；但整机此刻仍比 23:31 慢约 14%（对照自己也 35.34），与 S43 判定的
  「机器漂移」一致，基线仍保留 30.96，不按漂移状态重取。
- **dc 1174 vs 1189（−15）**：方向是降的，`prim` / `vram` 与对照逐位相同，说明内容没变、
  只是 9 盏灯泡改由同一份 GLB 网格承担后渲染项少了；**−15 没有逐项归因**（9 盏灯泡本身
  只解释 9 项，余下部分可能是 shadow 列表变化），记录在案不做推断性结论。
- 结论：**本批不升 dc、不升 vram、帧时在噪声内**，`PERF_GATE` 的绝对值红是机器状态问题，
  与 S43 同口径处理。

## 9. 风险与未做

- 灯泡是自发光小件，夜里有 `OmniLight3D` 在旁，GLB 的 `Principled BSDF` 材质在运行期被
  完全覆盖，不存在「导入材质泄漏」风险；但**如果哪天有人删掉 `OverrideAllSiteAssetMaterials`，
  灯泡会变成灰白 Principled 件**——已在 `AddBulbGlobe` 注释里写明这层依赖。
- 窗光片、地面薄板、楼板/踏步、`RoofTrim`、`Pebble`、`SouthEdge*`、`Path_TB*`、
  `PlayerAvatar.Box()` 一律未动，理由见 §1 表。
- 未跑真机，未做像素 A/B。
