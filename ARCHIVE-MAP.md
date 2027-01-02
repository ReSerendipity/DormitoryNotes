# DormitoryNotes 全仓目录与归档地图（2027-01-01）

> 性质：**全仓归档总表**。2027-01-01 分两轮完成：先逻辑归档（补作废横幅与索引），再物理归档（历史报告整体移入 `reports/archive/`，同步重写全仓相对链接、`.gitignore` 与工具路径，零断链）。
> 分工：本文管**全仓目录、产物与归档分层**；Markdown 文档的权威顺序仍以 [docs/index.md](docs/index.md) 为准，报告目录分层见 [reports/README.md](reports/README.md)，重排阶段状态见 [reports/relayout-prompts/00-index.md](reports/relayout-prompts/00-index.md)。

## 1. 归档分档与两条历史分界线

| 档位 | 判定 | 使用方式 |
|---|---|---|
| **当前有效** | 2026-12-30 北校区重排后的计划/真源/提示词/验收、2027-01-01 画风基准与现行规则、当前源码与资产 | 唯一可执行依据 |
| **当前参考** | 启动画面最终实现、北校区考据调研 | 只作画风/质感/考据参考；启动画面**不作布局或建筑形制依据** |
| **历史存档** | 2026-11～12 的旧布局、旧低模画风、迁移/视觉/性能/玩法记录 | 仅作考据与证据，不删除；与现行口径冲突时以当前有效档为准 |

两条分界线：
1. **2026-12-30 布局分界**：校园按上犹中学**北校区（老校区）**平面示意图重排；旧南门主轴、未名湖、停车场等描述一律作废。硬规则见 [docs/north-campus-only.md](docs/north-campus-only.md)。
2. **2027-01-01 画风分界**：以启动画面/启动动画的电影感写实 3D 夜景校园为唯一画风基准；旧「风格化低模（C 方案）」作废，保留昼夜循环。见 [docs/art-style.md](docs/art-style.md)。

## 2. 顶层目录归口

统计为当前工作区实测（文件数 / 磁盘占用）；「入库」指 `.gitignore` 与 Git LFS 口径，本地产物可能大于已跟踪内容。

| 目录 | 内容 | 入库 | 归档定位与维护规则 |
|---|---|---|---|
| `src/` | Godot 主程序集：场景、第一人称控制器、世界/UI/NPC/任务/压力系统（443 文件） | 是 | **当前有效**；唯一玩家装配真源 `PlayerFactory.cs`、布局真源 `World/CampusLayout.cs` |
| `devtools/` | 自检、审计、截图、QA 工具（独立程序集，118 文件） | 是 | **当前有效**；仅 Debug 构建产出，Release/导出不编不入包 |
| `tests/` | xUnit 双轨 + gdUnit4Net 集成轨（976 文件） | 部分是 | **当前有效**；`Integration/TestResults/`、adapter 暂存类不入库 |
| `assets/` | 运行时资产：GLB 模型、贴图、字体、音频、启动画面（1919 文件 / 1.4 GB） | 是（LFS） | **当前有效**（按重排与画风基准持续返工）；`art/raw` 中间导出副本按 `.gitignore` 排除 |
| `art/` | Blender 源文件 `art/src/**/*.blend`、导出脚本与基线（316 文件 / 61 MB） | 是 | **当前有效**；视觉几何的建模真源，导出 GLB 进 `assets/art/models/` |
| `addons/` | 第三方插件：Dialogue Manager、Debug Draw 3D、Gamepad Glyphs（210 文件） | 是 | **第三方**；自带文档不动，升级走外部件闸门登记 |
| `tools/` | 验证、路径/几何门控、LFS 迁移等脚本（67 文件） | 是 | **当前有效**；`tools/verify.ps1` 为一键复跑入口 |
| `.github/` | CI（DCO、verify）、Dependabot 配置（3 文件） | 是 | **当前有效**；治理正文在治理仓，本仓不复制 |
| `docs/` | 现行规则、画风基准、剧情口径、索引与资产指南（15 篇 md） | 是 | **当前有效**；`agent-contract.md` 不得修改 |
| `reports/` | 当前重排执行材料（顶层 + `relayout-prompts/` + `relayout-stages/`）+ `archive/` 历史归档 + 取证（约 310 篇 md，共 14k+ 文件 / 11 GB） | 部分是 | **分层**：历史已物理归入 `archive/`，见 §3 与 [reports/archive/README.md](reports/archive/README.md)；截图/日志/import/一次性 `_*.md` 等一般不入库 |
| `local/` | 本地容器：Agent 上下文、实验记录、历史（44 文件 / 102 MB） | 仅 2 篇 | **不入库**；白名单仅 `local/agents/GOTCHAS.md`、`REVISION_LOG.md` |
| `builds/` | Windows / Android 导出包与验机产物（301 文件 / 7.9 GB） | 否 | **可再生产物**；`.gitignore` 排除，不作为归档依据 |
| `.godot/` | 引擎导入缓存、Mono 编译中间产物（3036 文件 / 2.2 GB） | 否 | **本地缓存**；排除，勿手工提交 |
| `.codely-cli/`、`.trae/` | 工具/工作区配置 | 否 | 非项目规范，不纳入归档口径 |
| `prev_asset/`、`.screenshots/` | 空目录，历史占位 | — | 保留不清理，无归档内容 |

根级文件：`README.md`、`ARCHIVE-MAP.md`、`ARCHITECTURE.md`、`SECURITY.md`、`CODE_OF_CONDUCT.md`、`LICENSE`、`project.godot`、`export_presets.cfg`、`DormitoryNotesGodot.csproj` / `.sln` / `.slnx`、`.editorconfig`、`.gitattributes`、`.gitignore`。构建以 `.csproj` 为真源（`.slnx` 为空解决方案，Godot 导出认 `.sln`）。

## 3. Markdown 文档归档分层（310 篇，物理归档后；2027-01-02 增补 story-canon）

| 位置 | 篇数 | 档位 | 内容 |
|---|---:|---|---|
| 根目录 | 5 | 当前有效 | README、ARCHIVE-MAP、ARCHITECTURE、SECURITY、CODE_OF_CONDUCT |
| `docs/` | 15 | 当前有效 | 总索引、治理契约、北校区/画风硬规则、剧情口径速览、场景审计、外部素材与 AI 工具链、返工交接 |
| `reports/old-campus-relayout-plan-2026-12-30.md` 等 3 份 | 3 | 当前有效 | 重排计划 v1.3、坐标冻结表 v1.1、P0 基线实测 |
| `reports/relayout-prompts/` | 41 | 当前执行 | 39 子阶段提示词 + `00-index.md` 状态总表 + `ACCEPTANCE.md` 验收红线 |
| `reports/relayout-stages/` | 16 | 当前验收 | 已完成 P0-1～P3-1 的执行报告与独立验收结论 |
| `reports/boot-splash-cover-impl-2026-12-31.md`、`shangyou-north-campus-research-2026-12-31.md` | 2 | 当前参考 | 启动画面最终实现、北校区考据调研 |
| `reports/archive/legacy/` | 83 | 历史存档 | 原 `reports/` 顶层历史报告：P0–P22 / WO / M7 / 玩法剧情 / 质检 / 决策 / 交接 |
| `reports/archive/blender-migration/**` | 128 | 历史存档 | Blender 资产迁移：管线规范、S00–S44 派工与报告、B0–B6 代码几何真模化、V1–V8 视觉批次 |
| `reports/archive/hero-quality/` | 6 | 历史存档 | 主角 HQ 资产审计、PBR 接回、姿态动画、画质档位 |
| `local/agents/` | 2 | 当前有效（白名单） | 跨会话坑清单、治理修订记录 |

其余：`reports/README.md`、`reports/archive/README.md` 为分层索引；`reports/_msg_*.md`（3 篇，本地忽略）为一次性中间件；另有 5 篇第三方插件/工作区说明（`addons/`、`assets/ui/hud_icons/`、`art/`、`.trae/` 等），不纳入项目规范。

## 4. 作废口径与标记

- 既有作废标记：49 篇 md 含作废/取代提示，其中 `reports/archive/legacy/p11-art-direction-2026-11-21.md`（C 方案）与 `reports/archive/legacy/p13-art-acceptance-2026-11-21.md`（低模验收）已明确标注被 [docs/art-style.md](docs/art-style.md) 取代。
- 本轮补标作废横幅（仅文首追加提示，正文证据原样保留）：
  - `reports/archive/legacy/p10-lighting-test-plan-2026-11-21.md`
  - `reports/archive/legacy/p10-lighting-test-closeout-2026-11-21.md`
  - `reports/archive/legacy/p11-closeout-2026-11-21.md`
  - `reports/archive/legacy/p19-release-candidate-2026-11-22.md`（美术口径作废，其余门禁/包体记录存档）
  - `reports/archive/legacy/visual-parity-taskbook-2026-11-30.md`
- 其余历史文档由 [reports/README.md](reports/README.md) 与 [docs/index.md](docs/index.md) 统一声明分层，不逐篇改写，避免污染证据原文。

## 5. 维护约定

1. **历史证据不删除，归档路径集中管理**：历史报告与对应取证统一放 `reports/archive/`（结构见 [reports/archive/README.md](reports/archive/README.md)）；迁移路径时必须同步重写 Markdown 相对链接、`.gitignore`、`art/tools/`、`devtools/` 与索引，校验零断链与路径门控。
2. **一个主题只有一个当前权威文件**；旧文档作废时在文首加「已作废/已被取代，见 XXX」横幅，不回写旧日期内容。
3. **入库边界**：大二进制走 Git LFS；导出包、引擎缓存、批量取证截图/日志不入库；已跟踪文本不得出现真实本机用户目录绝对路径（门控 `python tools/check_local_paths.py`，占位符 `C:\Users\<user>` 放行）。
4. **提交纪律**：新提交需 `Signed-off-by`（DCO）；每次收口跑 `powershell -File tools/verify.ps1` 四链与几何/路径/发布边界门禁。
5. **新会话读取顺序**：[docs/agent-contract.md](docs/agent-contract.md) → [docs/index.md](docs/index.md) → [docs/north-campus-only.md](docs/north-campus-only.md) → [docs/art-style.md](docs/art-style.md) → 剧情相关任务加读 [docs/story-canon.md](docs/story-canon.md) → 当前阶段计划/冻结表/提示词/验收报告。

## 6. 物理归档记录（2027-01-01）

- **移动范围**：`reports/blender-migration/` → `reports/archive/blender-migration/`（含 1.9 GB 取证）、`reports/hero-quality/` → `reports/archive/hero-quality/`（含 95 MB 取证）、`reports/` 顶层 83 篇历史 md → `reports/archive/legacy/`；当前重排链与当前参考文档原位保留。
- **同步改写**：全仓 Markdown 相对链接（含图片与锚点）、文本中的旧报告路径、`.gitignore` 路径规则（含 `reports/archive/legacy/_*.md`）、`art/tools/` 35 个脚本的输出/引用路径、`devtools/P1SiteShot.cs` 取证输出路径、`.github/workflows/ci.yml` 与源码注释中的报告路径；顺带修复 `reports/relayout-stages/P0-1.md` 3 条既有断链。
- **未触碰**：工作区未提交的启动画面/主菜单 UI 改动（`src/UI/`、`project.godot`、`devtools/Dd3dDebugOverlay.cs`、`assets/boot/` 等）、未跟踪的一次性 `_*.log` / `_msg_*.md`、第三方插件说明与历史证据正文。
- **验证结果**：全仓 Markdown 本地链接 417 条仅余 1 条第三方插件既有断链；HEAD 已跟踪 `reports/` 文件 1393 个逐项核对 0 遗漏；`tools/verify.ps1 -SkipHeadless` ALL PASS（Rebuild 0 错 / 31 警、xUnit 907/907、代码几何与本地路径门控、Release 发布边界）。
