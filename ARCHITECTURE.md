# 架构 — DormitoryNotes-Godot

> 治理定位：`delivery=service`、`lifecycle=active`（`governance/desired-state.json`）。
> 本文按 2026-11-03 的目录结构生成；2026-12-12 / 2026-12-18 / 2026-12-19 / 2027-01-01 复核（2027-01-01 增补 docs 总索引、画风基准与画风返工交接提示词，docs/ 文件数 9→14）。
> 数据流与边界须由维护者在实现变更时同步复核；文档权威顺序见 [docs/index.md](docs/index.md)。
> 2026-11-29 增补 §7 资产管线（对齐 2026-11-28 建模政策）；2026-12-18 增补 §8 发布边界拆分（`devtools/` 独立程序集）；2027-01-01 增补画风基准引文。

## 1. 定位

《住校手记》Godot 引擎迁移线。立项依据与长线计划见 Unity 仓 `docs/GodotMigration-Plan.md`（拍板结果 §8：P0 先行 / 全量后冻结 Unity 线 / 不要求旧档兼容 / 独立仓库）。

> 校园布局口径（2026-12-30 起）：按上犹中学北校区平面示意图重排（只做北校区；楼名 / 位置 / 相对比例 / 尺寸含进深一律照图），见 [reports/old-campus-relayout-plan-2026-12-30.md](reports/old-campus-relayout-plan-2026-12-30.md)（v1.3）与**数值真源 [reports/relayout-coordinates-freeze-2026-12-30.md](reports/relayout-coordinates-freeze-2026-12-30.md) v1.1 §9 裁决**（地面 x[−112,76]×z[−135,44]、取景 x[−112,76]×z[−58,44]、出生点 (46.98,1.0,31.0)）。此前关于校园布局的描述一律作废（仅作历史存档）。
> ⛔ **北校区专属硬规则（2026-12-31 补充）**：**只做北校区（老校区）；南校区（迎宾大道 199 号/2022 新校区）不参与**——禁止以南校区任何图片、航拍、平面图、楼名、数据作参考/对照/调研依据或生图提示词；子代理与联网调研必须剔除南校区内容。详见 [docs/north-campus-only.md](docs/north-campus-only.md)。
> 🎨 **画风基准（2027-01-01）**：以启动画面/启动动画（`assets/boot/splash_hero.png` / `menu_bg.png`）的电影感写实 3D 夜景校园为全游戏画风目标；旧「风格化低模」C 方案作废。启动画面只作画风/质感/光影参考，不作布局/形制依据；已拍板（2027-01-01）：应用范围＝后续阶段＋已验收全部返工（P2-1~P2-7 建筑、P3-1 路面纳入），保留昼夜循环、只提升材质/光照/后期写实度。详见 [docs/art-style.md](docs/art-style.md)。
> 当前重排进度与验收读数见 [docs/index.md](docs/index.md) §2（2027-01-01：P0–P2 全过、P3-1 PASS；审计失败仅余旧宿舍 9 条挂 P5-1；全量 P1a 挂并行 UI 修复）。

## 2. 组件与依赖方向

```text
应用层：src/ (417；其中 .cs 195)
开发工具层：devtools/ (79；其中 .cs 39) — 独立程序集，仅 Debug/编辑器构建产出
测试层：tests/ (298；其中 .cs 61)
支撑层：.github/ (3)、docs/ (14)
根级层：根级文件 (13)
```

| 组件 | 目录 | 文件数 | 代表文件 |
|---|---|---|---|
| `src` | `src/` | 417 | `src/CampusSpike.cs`, `src/PlayerFactory.cs`, `src/Core/InputActions.cs` |
| `devtools` | `devtools/` | 79 | `devtools/DevToolsEntry.cs`, `devtools/P1aSelfTest.cs`, `devtools/Audit/SceneWiringAudit.cs` |
| `tests` | `tests/` | 298 | `tests/SaveRulesTests.cs`, `tests/Integration/` |
| 根级文件 | `/` | 13 | `.editorconfig`, `.gitattributes`, `.gitignore`, `DormitoryNotesGodot.csproj` |
| `docs` | `docs/` | 14 | `docs/index.md`, `docs/art-style.md`, `docs/handover-art-rework.md`, `docs/agent-contract.md`, `docs/scene-wiring-audit.md` |

依赖方向：入口层（应用 / 页面）调用领域层（业务模块），领域层依赖基础设施层（脚本、配置、模型资产）；反向引用不允许。
开发工具层 `devtools/` 只做单向依赖：它编译期引用主程序集并可见其 `internal`（`InternalsVisibleTo`），主程序集不引用它——
运行时仅由 `src/Core/DevToolLoader.cs` 在 dev 入口按名反射加载，Release/导出不产出也不包含该程序集。

## 3. 数据流

Godot 引擎加载场景与剧本资源 → 运行时按存档分支推进对话 → 写回本地存档。

## 4. 外部依赖

| 依赖 | 用途 | 不可用时 |
|---|---|---|
| Godot 引擎 | 运行本体 | 无法启动 |

## 5. 边界与非目标

- 不承担其他仓的职责；跨仓协作只走文档与接口约定。
- 运行时不把密钥写入仓库或日志。
- 不入库：密钥 / token / 口令 / 连接串、本机绝对路径、`local/` 与 `AGENTS.md`、构建产物。
  `local/` 例外仅两项：`local/agents/GOTCHAS.md` 与 `local/agents/REVISION_LOG.md`
  （§13.1 / ADR-0019 四段式，`.gitignore` 白名单登记）。
- 治理正文只在 `ReSerendipity/.github/governance`，本仓不复制规则正文。

## 6. 变更影响面

| 改什么 | 必须同步 | 由谁校验 |
|---|---|---|
| 目录结构 / 入口 | 本文「组件与依赖方向」与「数据流」 | 维护者 |
| CI 与门禁 | 本仓 `README.md` 的测试命令；治理仓 §20 远端载体口径 | `audit-drift.py` |
| 依赖清单 | 锁文件与 `.github/dependabot.yml` 的生态段 | Dependabot / `lock-consistency` |
| README 展示图 | §8.1 真实性红线（图必须来自真实运行） | 治理仓 `readme-image-provenance` |

## 7. 资产管线（2026-11-28 建模政策，硬约束）

- **画风基准**：以 [docs/art-style.md](docs/art-style.md) 为准（启动画面/启动动画的电影感写实 3D 夜景校园；深蓝夜空、暖金灯光、湿路面反射、PBR 写实材质）；旧「风格化低模」画风作废，面数仍按移动端预算控制。
- **视觉几何走 Blender 收编**：自建件与现成外部 3D 素材都先在 Blender 整理后导出 GLB 进 `assets/art/models/<category>/`
  （2026-12-27 起允许现成外部素材，规则见 `docs/external-assets.md`）；
  C# 只保留碰撞体、语义区、锚点、合批与灯光（细则见 README「建模政策」节）。
- Blender 源文件入库 `art/src/<category>/*.blend`；单位 1 unit = 1 m、pivot 底面中心、
  正面朝 -Z、禁止非均匀缩放。
- 材质走 glTF PBR，单件 ≤2 槽、实例共享；重复件「单 mesh 单材质」以便 MultiMesh。
- 碰撞不用 trimesh：代码包围盒/凸包表驱动 `StaticBody3D`。
- 存量盘点与迁移批次：`reports/archive/legacy/modeling-audit-2026-11-28.md`、
  `reports/archive/blender-migration/`（进行中，产物由对应会话提交）。
- AI 资产工具链（团结 Cowork，与团结引擎无关）：口径、价格与坑见
  `docs/tuanjie-cowork-ai-asset-guide.md`；现行主角资产 `assets/art/ai_avatar_v2_*.glb`
  即该链路产物（绑骨/动作/贴图迁移细节见指南 §4/§7）。

## 8. 开发态与发布边界（2026-12-12 增补；2026-12-18 拆分收口）

- 玩家装配唯一真源 `src/PlayerFactory.cs`：生产 `CampusSpike.SpawnPlayer` 与 P1a 自检共用
  相机高 0.6 / 胶囊 0.35×1.7 / 手电 / 体力，不再各搭一套。
- 单一控制器：运行时只有 `FirstPersonController`；P1b 迁移件 `PlayerController` 已删除。
- 输入动作 `src/Core/InputActions.cs`：移动/跳跃/蹲/交互走 InputMap 动作名，物理键仅作默认绑定；
  改键面板与手柄只需改绑定，不动业务代码。
- 开发态门控 `src/Core/DevMode.cs`：自检、审计、截图、QA 全旅程入口在 release 构建不可达。
- **开发工具独立程序集（2026-12-18）**：自检/审计/截图/QA 全部工具源码在 `devtools/`
  （独立工程 `devtools/DormitoryNotesDevTools.csproj`，输出到 `.godot/mono/temp/bin/Debug/`）；
  主工程 `DormitoryNotesGodot.csproj` 只在 `Configuration=Debug` 的 Build 后自动构建它，
  Release/导出不编、不复制。主程序集唯一入口是 `src/Core/DevToolLoader.cs`：
  `DevMode.Enabled` 为 true 且带 dev 参数时按名加载 `DormitoryNotesDevTools.dll`、
  反射调用 `DevToolsEntry.DispatchHeadless / DispatchGui`；加载失败则 headless 以退出码 2 失败，
  不再静默跑空。`export_presets.cfg` 三个预设均排除 `devtools/*`。
  门禁：`tools/verify.ps1` 与 CI 的 Release 发布边界步骤断言 Release 输出无 DevTools.dll、
  主 DLL 不含工具类型名。
- 仓库卫生：`.gitattributes` 统一 LF，并对资产大二进制配置 Git LFS；2026-12-19 本地 `main` 历史已迁移至 LFS，
  2026-12-27 合并远端并行旧线并完成推送（`origin/main` 与本地一致；推送 1395 个 LFS 对象 / 2.2 GB）；
  CI `verify` job 的 Checkout 设 `lfs: true`（不拉 LFS 实体会让 GLB/贴图/字体变成 pointer 文本，审计缺模型）。
  `tools/migrate_to_lfs.ps1` 默认 dry-run，`-Execute` 前以 `.git/pre-lfs-backup-*.bundle` 备份并随后
  `git lfs checkout` 还原工作树；`tools/check_local_paths.py` 拦截已跟踪文本里的本机用户目录路径；
  `tools/verify.ps1` 一键复跑（Rebuild + xUnit + 代码几何/本地路径门控 +
  Release 发布边界 + `--import` + headless 自检 + 场景审计）。
