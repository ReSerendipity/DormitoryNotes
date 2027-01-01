# B5d · dead fallback / 遗留兜底清理

> 日期：2026-12-24 ｜ 阶段：B5d（B5 第 5 批）
> 范围：删除 14 个 `fallback` 构造点（人群/命名 NPC 缺盘三件套 ×6、`Building()` 本体盒死分支、
> `PlayerAvatar` 程序化替身 ×5、`AddPantsStripe` 运行期 ArrayMesh 重建、
> `UniformVariants.Rebuild`）。6 个 audit_locked 与 7 个 intentional_effect **保持原状**。
> 未 commit / 未 push。

## 0. 摘要

用户已确认「全部清理」（含三项曾标注风险者），本批按确认执行：

| 项 | 处置 | 证据（主路径不可达） |
|---|---|---|
| CrowdStudent/Simple Body/Head/Backpack | 删代码三件套，缺资产时告警 | `crowd_far.glb` 在盘，`TryAddCrowdFarVisual` 成功 |
| NamedStudent/Student Body/Head/Backpack | 删代码三件套，缺资产时告警 | 命名 NPC 资产在盘，`modelScene != null` |
| `Building()` 本体盒（`!visualFromAsset`） | 删死分支 | 唯一调用 `Canteen` 传 `visualFromAsset: true` |
| PlayerAvatar CuffL/CuffR | 随程序化替身删除 | AI 主资产 `ai_hero_v4_hq.glb` 在盘 |
| PlayerAvatar `Limb`/`Box`/`Sphere` | 删 helper | 仅 Build() 回退路径调用 |
| `AddPantsStripe` 运行期重建 | 删方法/常量/调用 | 主路径材质为 hero_body/hero_head，`tripo_tex_material` 不命中即早退；按确认不再保留 |
| `UniformVariants.Rebuild` | 删方法/缓存；`Apply` 保留签名恒返 0 | 主路径人群用 `crowd_near.glb` 不经过；P22 探针仍可调 `Apply`（签名不变） |

`_procedural` 字段与三处姿态分支一并删除；`PlayerAvatar/BlobShadow` 等有意特效不动。

## 1. 门禁实测（B5d 收口态，日志 `b5abc/final-*`）

| 门禁 | 结果 |
|---|---|
| Rebuild `--no-incremental` | **0 错 / 30 条既有 addon 警告** |
| xUnit | **772/772**（含 `UniformVariantsTests` 5 变体纯函数） |
| gdUnit4Net | **4/4**（首次冷缓存导入 120s 超时失败 3 条，热缓存重跑通过，与 B4e 风险 #9 同因） |
| `check_no_code_geom.py` | **PASS files=1 hits=6 baseline=6**（CampusSpike 6；PlayerAvatar 0） |
| `audit_code_geometry.py --check` | **PASS content_sites=13 baseline=13**（扫描 84；0 stale / 0 unclassified） |
| `check_local_paths.py` | **PASS files=2665** |
| headless | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| `--p22-perf` ×3 | **24.39 / 24.58 / 22.75 ms；dc=673；prim=869,129；vram=1756** |

- headless 中仍有既存 `Node not found: "Camera3D" (P1fStepWalker)` + NullReference 报错；
  按 UTF-16 解析 B4e/B4d 历史日志确认**改动前已存在**（P1a 独立夹具的独立控制器没有 Camera3D），
  `P1A_PASS 1332` 不受影响，非本批引入。

## 2. 审计同步

- 删除 14 条锚点（Crowd ×3、Named ×3、Building 本体盒、PlayerAvatar Cuff ×2/Limb/Box/Sphere/AddPantsStripe、UniformVariants.Rebuild）；
  保留 PlayerAvatar/BlobShadow 并重锚（1003→930）。其后 CampusSpike 锚点整体重锚。
- content_sites 27→13；`fallback` 分类**清零**；旧护栏 8→6（PlayerAvatar 归零）。
- `--audit` 未改任何锁（AUD-411/412 等原样通过）。

## 3. 行为变更与风险（如实记录）

1. **资产缺失不再有代码兜底**：`crowd_far.glb` / 命名 NPC / 主角 AI+MVP 全部缺失时，
   对应视觉留空并 `GD.PushError/Warning`，不再用胶囊/基元/程序化替身补位。这是本批的既定口径。
2. **`UniformVariants.Apply` 不再改写顶点色网格**（恒返 0）：v2/MVP 校服配色变体不再生效；
   `RetintColor`/`DarkTintOf` 纯函数与 `UniformVariantsTests` 不变，P22 取证探针调用签名不变。
3. **`AddPantsStripe` 删除**：v2 裤侧白条不再生成（主路径本来就不触发）。
4. 无视觉变化可对拍：这些分支在资产齐全时不可达，故本批不出 before/after 截图（不伪造对照）。
5. 工作区保留 B0–B5e 未提交改动 + B5d 改动；**未 commit / 未 push**。

## 4. 涉及文件

- 修改：`src/CampusSpike.cs`、`src/PlayerAvatar.cs`、`src/NPC/UniformVariants.cs`、
  `art/tools/audit_code_geometry.py`、`art/tools/code_geom_baseline.json`、
  `art/tools/code_geometry_baseline_v2.json`、`README.md`。
- 新增报告：`reports/archive/blender-migration/B5d-dead-fallback-cleanup.md`。
