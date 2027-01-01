# B5e · 两翼夜景亮窗 WGlowT_W0..8 → Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B5e（B5 第 4 批）
> 范围：`BuildTeachingFacadeProps > WingLitPane` 的 9 片 `WGlowT_W*` 亮窗
> （`new BoxMesh 1.26×1.36×0.012`）；换共享原型 `wing_glow_pane_s71.glb`
> （1 mesh / 44 tris / 1 材质名 / images=0 / 附加碰撞 0）。
> 不碰 `WGlowD_0/1`、`WGlowT_0..13`、`DuskPane_*`（仍 audit_locked）、主楼玻璃与
> `WindowLightRules` 抽亮规则；未 commit / 未 push。

## 0. 摘要与锁核对

迁移前逐条核对（结论：无需改锁）：

| 依赖 | 内容 | 迁移后 |
|---|---|---|
| AUD-411 | `CountByPrefix("WGlow") == 25` | 节点名仍为 `WGlowT_W0..8`，计数不变 |
| AUD-412 | 只钉 `WGlowT_0/1`、`WGlowD_0/1` 为 BoxMesh | 不涉及（两翼片不在硬锁名单） |
| P1a | 路径断言只到 `TeachingScaleRoot/WGlowT_0` 与 `WGlowD_0` | 不涉及 |
| DayNightLighting | 按名包含 `WGlowT`/`WGlowD` 收集 | 名字不变，收集不变 |
| VisualMeshBatcher | 跳过 `WGlow*` 前缀、只合 PrimitiveMesh | 名字不变；新 ArrayMesh 本就不在合批路径 |

做法：Blender 建单件 `WGlowTPane`（保留 1.26×1.36×0.012 包络，面板内凹 + 2mm 倒角），
导出时用 `--keep-single-name` 保住网格语义名；运行期 `WingGlowPaneMesh()` 懒加载套件
（kit 根 `WingGlowPaneKit` 用完即释放），`WingLitPane` 仅把 `Mesh = new BoxMesh{...}`
换成 `Mesh = WingGlowPaneMesh()`，其余（命名、父级、`litGlass` 材质、`CastShadow=Off`、
`AttachWindowSpill`、位置）逐行不动。

## 1. 门禁实测（B5e 收口态，日志 `b5abc/final-*`）

| 门禁 | 结果 |
|---|---|
| Rebuild `--no-incremental` | **0 错 / 30 条既有 addon 警告** |
| xUnit | **772/772** |
| gdUnit4Net | **4/4** |
| `check_no_code_geom.py` | **PASS files=2 hits=8 baseline=8** |
| `audit_code_geometry.py --check` | **PASS content_sites=27 baseline=27**（扫描 98；0 stale / 0 unclassified） |
| `check_local_paths.py` | **PASS files=2665** |
| headless | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| `--p22-perf` ×3 | **25.34 / 24.91 / 22.30 ms；dc=673；prim=869,129；vram=1756** |

> 性能：`dc` 由 B4e 基线 691 降到 673；frame_ms 随本机负载回落到 22.3–25.3ms（B4e 基线
> 20.6–22.0ms），无回归迹象；images=0、vram 持平 1756。

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_wing_glow_pane_s71.py` |
| `.blend` | `art/src/teach/wing_glow_pane_s71.blend` |
| GLB | `assets/art/models/teach/wing_glow_pane_s71.glb`（6,256 B） |
| 碰撞表 | `wing_glow_pane_s71.colliders.json`（空盒） |

- `check_glb.py`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT PASS；**PIVOT FAIL 预期**
  （单件局部中心即几何中心，`ymin=-0.006`）。
- 导出命令必须带 `--keep-single-name`，否则 `export_kit.py` 会把单 mesh 根/网格名归一成
  文件 stem（首次导出曾因此找不到 `WGlowTPane`，已修正并重导）。

## 3. 审计同步

- 删除 `WGlowT_W0..W8`（visible_model，runtime 9）锚点；其后 CampusSpike 锚点 +18 重锚。
  content_sites 28→27，扫描 99→98；`visible_model` 分类清零。
- `--audit` 未改锁（AUD-411 25 件、AUD-412 四片硬锁全部原样通过）。

## 4. 截图

`reports/archive/blender-migration/b5abc/{before,after}/wing-glow-{west,right}.png`：
21:00 同机位看两翼立面，亮窗与地面光斑可见；before 临时换回旧 BoxMesh，after 为真模原型。

## 5. 遗留风险

1. 单件原型为轻微内凹面板，非纯平面；包络精确一致，夜间发光表现由共享材质决定，不变。
2. `WingGlowPaneMesh()` 若资产缺失会持续告警（`_wingGlowPane` 保持 null 每次重试），
   与「不回退代码几何」口径一致。
3. 工作区未 commit / 未 push。
