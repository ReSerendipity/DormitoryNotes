# B4d · 南门左柱 / 名碑 / 门柱灯头（SouthGate_PostL / SouthGate_NamePylon / SouthGate_PostL_Lamp）→ Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B4d（B4 系列第 4 件；只做南门左柱 / 名碑 / 门柱灯头 3 件）
> 范围：`SouthGate_PostL`、`SouthGate_NamePylon`、`SouthGate_PostL_Lamp` 三个可见盒/灯头
> 换单套多件真模 `south_gate_real_s66.glb`（3 mesh / 1,500 tris / 3 材质名 / images=0 / 附加碰撞 0）。
> 不碰既有 `site_south_gate_stone.glb` 柱帽/柱础（S29）、`SouthGate_IronPanel`（S28 铁栅）、
> 不可见 `SouthGate_BeamMesh`（`GateConcrete` CC0 材质账）、`SouthGate_PostR` / `SouthGate_Beam`
> 节点与碰撞、`SouthGate_VerticalName` Label3D、`SouthGateCoolFill` / `SouthGate_PostL_Light`
> 灯光、B4e 铺地与 B5 批次；未 commit / 未 push。

## 0. 摘要

南门左门柱、右侧竖立名碑与左柱顶灯头由 3 个代码盒（BoxMesh / `GeometryKit.Box`）升级为
Blender 5.3 真模套件 `south_gate_real_s66`：柱身为 5 段倒角石块 + 4 道内凹灰缝，
名碑为倒角整石 + 前后 0.16m 凸边并以 ±0.01m 包络补足到 1.70×4.90×1.70，
灯头为底沿 + 收分灯体 + 顶盖。三件保留原节点名/旧局部原点（= 旧盒中心）/包络
（0.82×3.30×0.82、1.70×4.90×1.70、0.46×0.12×0.46），运行期覆盖回共享材质
`SouthGatePostStoneSmooth` / `SouthGateGraniteSmooth` / `GatePostLampGlow`；
灯头保留 `CastShadow=Off`、`Layers=32` 与自发光，P1a 4227 读其 `MaterialOverride` 不变。

`Pillar` 辅助方法改为只建同名 `StaticBox` 碰撞（`SouthGate_PostL_Collider` /
`SouthGate_NamePylon_Collider`）并保持 `BuiltCount += 2`；删除 2 条 SITES 锚点
（`SouthGate_PostL_Lamp`、`Pillar` 视觉盒）并重锚其后 CampusSpike 锚点；
`audit_code_geometry --check`：**content_sites 52 → 50**、扫描 **124 → 122**；
旧护栏 `GeometryKit.Box(` 命中 **28 → 26**（CampusSpike 27→25 + PlayerAvatar 1）。

收口门禁（B4 最终清理态统一复跑；同份日志归档 `b4d/final-*` 与 `b4e/final-*`）：
Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` 最终 hits=20 baseline=20（B4d 本级 26）；
`audit_code_geometry --check` 最终 content_sites=43 baseline=43（B4d 本级 50）；
`check_local_paths` PASS files=2665；headless `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818`
/ `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` `checks=221 na=1 failures=0 groups=48/48`；
`--p22-perf` 21.73 / 20.57 / 22.04 ms。运行期探针 9/9 通过；南门 before/after 4 机位归档 `b4d/`。

## 1. 门禁实测与口径说明

| 门禁 | B4d 基线（B4c 后读数） | B4d 阶段实测 | 日志 |
|---|---|---|---|
| Rebuild | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（最终清理态复跑） | `b4d/mid-rebuild.log` / `b4d/final-rebuild.log` |
| xUnit | 772/772 | **772/772（失败 0）**（B4 最终统一复跑） | `b4d/final-xunit.log` |
| gdUnit4Net | 4/4 | **4/4**（B4 最终统一复跑） | `b4d/final-gdunit4.log` |
| `check_no_code_geom` | PASS hits=28 baseline=28 | **PASS hits=26 baseline=26**（CampusSpike 25 + PlayerAvatar 1；`mid-check_no_code_geom_update.log`）；最终态 20/20 | `b4d/final-check_no_code_geom.log` |
| `audit_code_geometry --check` | PASS content_sites=52（扫描 124） | **PASS content_sites=50**（扫描 **122**；0 stale / 0 unclassified） | `b4d/mid-audit-check.log` / `b4d/final-audit_code_geometry.log` |
| `check_local_paths` | PASS files=2665 | **PASS files=2665**（B4 最终统一复跑） | `b4d/final-check_local_paths.log` |
| headless | `SPIKE_BUILT 1818` / `P1A 1332` / `DORM2F 4/4` | **逐项相同**（最终清理态复跑） | `b4d/final-headless.log` |
| `--audit` | `checks=221 na=1 failures=0 groups=48/48` | **相同** | `b4d/final-audit.log` |
| `--p22-perf` ×3 | —（B4b 27.18–28.05 ms） | **21.73 / 20.57 / 22.04 ms；dc 691；prim 1,326,869；vram 1756** | `b4d/final-p22-perf-1..3.log` |

**口径说明**：

- B4d 阶段实测包含 `mid-probe.log`（9 项全过）、`mid-audit-check.log`、`mid-audit-update.log`、
  `mid-check_no_code_geom_update.log`、`mid-audit.log`。B4d 落码后未在 B4e 落码前单独跑
  完整 xUnit / gdUnit4Net / `check_local_paths` / `--p22-perf`；这些门禁在 **B4 最终清理态**
  （临时工具已删、`DevToolsEntry.cs` 已还原）统一复跑，原始日志在 `b4e/final-*`，同份归档到
  `b4d/final-*` 与 `b4c/final-*`。报告同时给出 B4d 本级读数与最终态读数，不把最终 `content_sites=43` 写成 B4d 数值。
- B4d 本级审计读数：扫描 **122** = `collision_aux` 66 + 非碰撞 56
  = 内容/锁定/兜底/特效 **50** + `excluded_infra` 6。50 处分类：`audit_locked` **6**、
  `visible_model` **22**（CampusSpike 20 + ClassroomPilot 2；删 `SouthGate_PostL_Lamp`
  与 `Pillar` 两个可见模型锚点）、`intentional_effect` **8**、`fallback` **14**。
  旧护栏口径复核 **26**（CampusSpike 25 + PlayerAvatar 1）。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_south_gate_real_s66.py`（9,763 B） |
| `.blend` 源文件（新增） | `art/src/site/south_gate_real_s66.blend`（120,451 B） |
| GLB（新增） | `assets/art/models/site/south_gate_real_s66.glb`（92,804 B） |
| 碰撞表（新增） | `assets/art/models/site/south_gate_real_s66.colliders.json`（36 B，`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/south_gate_real_s66.glb.import`（1,195 B） |

- GLB 顶层：**3 mesh 节点（`SouthGate_PostL` / `SouthGate_NamePylon` / `SouthGate_PostL_Lamp`）+ 1 根**；
  3 个材质名：`SouthGatePostStoneSmooth` / `SouthGateGraniteSmooth` / `GatePostLampGlow`；
  **images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0**；每件单材质槽、根无旋转；
  `colliders=0`。
- 复现命令见 §11；`check_glb.py --max-tris 4000 --require-mesh SouthGate_PostL --require-mesh
  SouthGate_NamePylon --require-mesh SouthGate_PostL_Lamp`：ROOT / CAMERA / LIGHT / MESH /
  TRIS 1500 / MATERIAL 1 槽 / ORIENT 均 PASS；**PIVOT FAIL 为预期**——三件按旧节点局部原点建
  （node origin = 旧盒中心；`ymin=-2.4500`），套件无单一底面中心 pivot（B3d/B4a/B4b/B4c 同口径），
  报告不写作全绿。

### 2.1 几何清单（node-local，1 unit = 1m；每件包络 = 旧盒包络）

| Mesh 语义名 | tris | 局部 AABB（min..max，m） | 旧盒等价 | 细节 |
|---|---:|---|---|---|
| `SouthGate_PostL` | 716 | x/z ±0.4100，y ±1.6500 | 0.82×3.30×0.82 @ `(-8,1.65,1.5)` | 5 段倒角石块 + 4 道内凹灰缝；保留旧柱包络 |
| `SouthGate_NamePylon` | 460 | x/z ±0.8500，y ±2.4500 | 1.70×4.90×1.70 @ `(6.2,2.45,0)` | 倒角整石 + 前后 0.16m 凸边；±0.01m 包络补足到 1.70×4.90×1.70 |
| `SouthGate_PostL_Lamp` | 324 | x/z ±0.2300，y ±0.0600 | 0.46×0.12×0.46 @ `(-8,3.60,1.5)` | 底沿 + 收分灯体 + 顶盖，单材质槽 |
| **合计** | **1,500** | — | — | 3 mesh |

### 2.2 运行期材质 / 阴影 / layer 口径

- 运行期三件均经 `AdoptKitMesh` 覆盖为共享实例：
  `postStone` = `GeometryKit.Solid("SouthGatePostStoneSmooth", ...)`、
  `granite` = `GeometryKit.Solid("SouthGateGraniteSmooth", ...)`、
  `GeometryKit.Glow("GatePostLampGlow", new Color("ffe2ae"), 1.7f)`；
  探针逐件 `ReferenceEquals` 验证材质引用一致（AUD-541 口径）。
- 左柱与名碑沿用 S29 的 `Layers=32`（冷天光隔离，脚本后段循环统一设置）；
  灯头单独 `Layers=32`、`CastShadow=Off`，并保留 `SouthGate_PostL_Light` 点光。
- 名碑前方仍由既有 `SouthGate_VerticalName` Label3D / 校门组件呈现，未在本批改动；
  柱帽/柱础仍由 `site_south_gate_stone.glb` 的 `SouthGate_PostL_Cap/Base`、
  `SouthGate_NameCap/Base` 承担，仍设 `Layers=32`。

## 3. 运行期探针（`mid-probe.log`，临时 `B4dProbe`，清理前最终接线态）

- `Campus` 在树；三件均为 `MeshInstance3D` + **`ArrayMesh`**、直接子节点 = `Campus`、
  无子节点、`Visible=true`、位置 = 旧锚点：
  `SouthGate_PostL (-8,1.65,1.5)`、`SouthGate_NamePylon (6.2,2.45,0)`、
  `SouthGate_PostL_Lamp (-8,3.6,1.5)`。
- AABB：`(0.82,3.30,0.82)` / `(1.70,4.90,1.70)` / `(0.46,0.12,0.46)`，与旧盒逐值一致。
- 材质：三件 `MaterialOverride` 与重新取回的共享实例 `ReferenceEquals=true`；
  灯头 `CastShadow=Off` 且 `EmissionEnabled=true`；三件 `Layers=32`。
- 碰撞保留：`SouthGate_PostL_Collider` 与 `SouthGate_NamePylon_Collider` 均为 `StaticBody3D`，
  位置/尺寸不变（`0.82×3.30×0.82` / `1.70×4.90×1.70`，单 `BoxShape3D`）。
- 既有石作/铁栅节点仍在树（`Vis_SouthGateStone`、`SouthGate_IronPanel`）。
- `SouthGateRealKit` 根已释放、三件叶子无 `InteractableObject`；收尾
  `B4D_PROBE_DONE ok=True failures=0`（9 项检查全过）。

## 4. C# 接入（`src/CampusSpike.cs`，B4e 后行号）

- `BuildCampus`：L826 `Pillar(campus, "SouthGate_PostL", ..., (-8,1.65,1.5))` 仅建碰撞；
  L840–863 新增接入块：`InstantiateKitAsset(SiteAssetDir, campus, "south_gate_real_s66",
  "SouthGateRealKit")` 先入树，再逐件 `AdoptKitMesh` 钉回旧锚点：
  - `SouthGate_PostL` → `campus`，`postStone`，`(-8,1.65,1.5)`
  - `SouthGate_NamePylon` → `campus`，`granite`，`(6.20,2.45,0)`
  - `SouthGate_PostL_Lamp` → `campus`，`GeometryKit.Glow("GatePostLampGlow", ...)`，`(-8,3.60,1.5)`；
    随后 `CastShadow=Off`、`Layers=32`（L857–861）
  - 末尾 `ReleaseKitRoot(gateKit)`（L862）；缺失时 `GD.PushError`，不回退代码几何。
- L894–895 `Pillar(campus, "SouthGate_NamePylon", ..., (6.20,2.45,0))` 仅建碰撞；
  L899–906 既有 `gateNode` 循环把 `SouthGate_PostL` / `SouthGate_NamePylon` 设 `Layers=32`。
- `Pillar` 辅助方法（现 L6066）：删除视觉盒，只保留
  `parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos)); BuiltCount += 2;`。
  两次调用合计仍 `BuiltCount += 4`（旧口径），灯头未另计；headless `SPIKE_BUILT nodes=1818` 不变。
- 未使用变量/警告：`Pillar` 签名删去 `Material mat`，调用方同步；无 CS0219/CS0169 等新增警告，
  Rebuild 保持 0 错 / 30 条 addon 警告。
- 既有 `SouthGate_BeamMesh`（`GeometryKit.Box`，`Visible=false`，承载 `GateConcrete` CC0 材质账）、
  `SouthGate_PostR` / `SouthGate_Beam` 碰撞与节点、`SouthGateCoolFill` / `SouthGate_PostL_Light`
  未动；`SceneWiringAudit.cs`（AUD-431/AUD-402/AUD-552 等）与 `P1aSelfTest.cs`（4227 读灯头
  `MaterialOverride`）均未改，`--audit` 221/0、`P1A_PASS checks=1332` 通过。

## 5. 移除的可见代码几何与审计同步

| 函数 | 旧节点名（构造点） | 旧行（B4c 后） | 实例数 | 处置 |
|---|---|---|---:|---|
| `BuildCampus` | `SouthGate_PostL_Lamp`（`GeometryKit.Box("SouthGate_PostL_Lamp", 0.46×0.12×0.46, (-8,3.60,1.5), Glow)`） | `src/CampusSpike.cs:826-831`（现 L825–849 接入块） | 1 | 删除；GLB `SouthGate_PostL_Lamp` 经 `AdoptKitMesh` 挂回 `campus` |
| `CampusSpike.Pillar` | `Pillar` 视觉盒（`GeometryKit.Box(name, size, pos, mat)`） | `:6001`（现 helper L6066） | 2（左柱 + 名碑） | 删除；helper 只保留同名 `StaticBox` 与 `BuiltCount += 2` |

- **审计表同步**（`art/tools/audit_code_geometry.py`）：
  - 删除 2 条 SITES 锚点：`SouthGate_PostL_Lamp` 旧 L826（`visible_model`，runtime 1）
    与 `Pillar` 旧 L6001（`visible_model`，runtime 2 = 左柱+名碑）。
  - 文件头补 B4d 说明；reanchor 工具记录 `removed=2 changed=39`（CampusSpike 其后留存
    锚点与当时尚未删除的 B4e 锚点均按 B4d 后行号重锚；例如 `SouthGate_BeamMesh`
    855→873、`WGlowD_0` 2989→3007、`Tread_S` 3383→3401、`UnitSphere 字段`
    5990→6008、`Canteen_RoofTrim` 6892→6911、`Lamp Pool` 8584→8603）。
  - `--check`：0 stale / 0 unclassified；`--update-baseline` 重冻
    `art/tools/code_geometry_baseline_v2.json`：content_sites 52 → **50**（扫描 124 → **122**；
    CampusSpike `visible_model` 22 → 20）。
  - 旧护栏 `art/tools/code_geom_baseline.json` 用 `check_no_code_geom.py --update` 重冻：
    hits **28 → 26**（`src/CampusSpike.cs` 27→25、`src/PlayerAvatar.cs` 1；删除
    2 处源码 `GeometryKit.Box(` 构造点：灯头一处 + `Pillar` 辅助方法视觉盒一处，
    后者运行期为 2 实例但旧护栏只按源码调用点计 1；故按文件计 28→26）。
- **AUD / P1a 未改锁**：`SouthGate_PostL_Lamp` 与 `Pillar` 原本不是 `audit_locked`
  SITES；AUD-431 只检查节点在树，AUD-402/552 的 `GateConcrete` / CC0 材质账仍由
  `SouthGate_BeamMesh` 承担；`P1aSelfTest.cs:4226-4228` 读取
  `SouthGate_PostL_Lamp` 的 `MaterialOverride` 验证 `EmissionEnabled`/暖色，仍通过。

## 6. 截图对照（归档 `reports/archive/blender-migration/b4d/`）

- `b4d/before/` 4 张与 `b4d/after/` 4 张：使用同一临时 `B4Shot`（已删）同机位/同时刻拍摄；
  before 为在相机前隐藏 3 件新 GLB mesh、按旧 `BoxMesh` 尺寸/位置/共享材质临时恢复旧盒视觉
  （灯头保留 `CastShadow=Off`、`Layers=32`）；after 为当前真模。`before-shot.log` /
  `after-shot.log` 记录出图。`b4d/view/` 含 4 组左右并排 JPG 与 `contact-sheet.jpg`。
- 说明：石作新模只在倒角/灰缝/凸边细节与原盒不同，像素平均差约 2/255，属预期的细节升级。

| 视角 | 文件（before / after 同名） | 机位（player 位置 / yaw / pitch） | 观察 |
|---|---|---|---|
| 校门正面 09:00 | `gate-front.png` | `(0,0.2,13) / 0° / 0.03` | 左柱、名碑、灯头位置/包络不变；石缝/倒角细节可读 |
| 名碑近景 09:00 | `gate-pylon.png` | `(4.8,0.2,7) / -11.3° / 0.11` | 1.70×4.90×1.70 竖碑轮廓与旧盒一致，凸边/倒角不穿模 |
| 左柱+灯头 09:00 | `gate-postl.png` | `(-4.5,0.2,7) / 32.5° / 0.17` | 柱身分段灰缝与灯头收分可见；灯头不投影、位置不变 |
| 校门正面 21:00 | `gate-night.png` | `(0,0.2,13) / 0° / 0.03` | 夜间灯头自发光与暖光点位保持，石作受冷天光一致 |

## 7. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位，B4 最终清理态 3 次，
日志 `b4d/final-p22-perf-1..3.log`，与 `b4e/final-*` 同份）：

| 运行 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| #1 | 21.73 | 691 | 1,326,869 | 1756 |
| #2 | 20.57 | 691 | 1,326,869 | 1756 |
| #3 | 22.04 | 691 | 1,326,869 | 1756 |
| B4b 参照 | 27.18–28.05 | 688 | 1,349,524 | 1756 |

- 无新增贴图（images=0），vram 1756 MB 持平；三件共 1,500 tris 属低面数量级，
  在场景百万级 prim 中增量很小；帧时落在近期波动区间内，无回归迹象。
  dc 691 / prim 1,326,869 为 B4 终态读数（含 B4c/B4e），较 B4b 的 dc 688 /
  prim 1,349,524 变化 +3 / −22,655，来自真模替换后的合批/面数重新组合（vram 仍 1756）。

## 8. 遗留风险 / 注意

1. **`check_glb` PIVOT 预期 FAIL**：多件语义套件按各自旧节点局部原点（= 旧盒中心）建，
   无单一底面中心 pivot（`ymin=-2.4500`），其余 6 项 PASS；报告不写作全绿。
2. **名碑 ±0.01m 包络补足**：为把整石倒角后的 AABB 精确保持到旧盒 1.70×4.90×1.70，
   脚本对包络做了 ±0.01m 补足；顶/底/侧不超出旧包络（探针 AABB 逐值核对）。
3. **`Pillar` 语义变化**：helper 不再含视觉盒，只建碰撞与 `BuiltCount += 2`；若 GLB 缺失，
   只 `GD.PushError`，不会回退 BoxMesh（沿用 B4a/B4b/B4c 的“视觉一律 GLB、不回退”口径）。
4. **截图 before 为临时旧盒替身**：不是历史存档图，仅用于同机位 A/B；真实旧视觉可由
   `reports/s29-new-gate-0900.png` 等迁移前存档交叉参照。临时 `B4Shot` 已删。
5. **审计锚点易碎**：B4d 后任何改动 `CampusSpike.cs` 行数的批次必须重锚并跑
   `audit_code_geometry --check`；当前最终基线为 B4e 后 content_sites=43 / 扫描 115 /
   旧护栏 hits=20。
6. **B4d 完整门禁为 B4 终态复跑**：`final-*` 日志含 B4e 的最终行号/计数，B4d 本级数值
   保留在 `mid-audit-*` / §1 表。gdUnit4Net 热缓存直过 4/4；冷缓存首次编译超时
   风险与处理见 B4e 报告 §8.9。
7. **临时工具已清、DevToolsEntry 已还原**：`devtools/B4dProbe.cs(.uid)`、
   `devtools/B4Shot.cs(.uid)` 已删，`git diff -- devtools/DevToolsEntry.cs` 为空；
   `b4d/mid-probe.log` / `before-shot.log` / `after-shot.log` 为清理前本地归档（gitignored）。
8. **导入进程注记**：`headless --import` 完成 `south_gate_real_s66.glb` 重导入并落盘
   `.glb.import` / `.godot/imported/...scn`；收尾停在 `loading_editor_layout` 的进程已清理
   （B4c/B4e 同形），非导入失败；其后 headless/audit/探针均正常加载。
9. **工作区状态**：保留 B0–B4c 未提交改动 + B4d/B4e；**未 commit / 未 push**。

## 9. 涉及文件

- 新增：`art/tools/build_south_gate_real_s66.py`、`art/src/site/south_gate_real_s66.blend`、
  `assets/art/models/site/south_gate_real_s66.{glb,glb.import,colliders.json}`、
  `reports/archive/blender-migration/B4d-south-gate.md`、`reports/archive/blender-migration/b4d/**`。
- 修改：`src/CampusSpike.cs`、`art/tools/audit_code_geometry.py`、
  `art/tools/code_geometry_baseline_v2.json`、`art/tools/code_geom_baseline.json`、`README.md`。

## 10. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_south_gate_real_s66.py -- --out art\src\site\south_gate_real_s66.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\south_gate_real_s66.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only south_gate_real_s66 --no-tex
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import
python art\tools\check_glb.py assets\art\models\site\south_gate_real_s66.glb --max-tris 4000 --require-mesh SouthGate_PostL --require-mesh SouthGate_NamePylon --require-mesh SouthGate_PostL_Lamp   # 仅 PIVOT 预期 FAIL
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo
$env:GODOT_BIN = "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
dotnet test tests\Integration\DormitoryNotesGodot.Integration.Tests.csproj --nologo
python art\tools\check_no_code_geom.py
python art\tools\audit_code_geometry.py --check
python tools\check_local_paths.py
godot --headless --path . --quit-after 30000
godot --headless --path . -- --audit
godot --path . -- --p22-perf
```
