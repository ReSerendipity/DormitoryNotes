# DormitoryNotes 文档总索引（整理于 2027-01-01）

> 本文件是仓库 Markdown 的**统一入口与权威顺序说明**。新会话开工前按顺序读：`docs/agent-contract.md` → 本文件 → `docs/north-campus-only.md` → `docs/art-style.md` → 剧情相关任务加读 `docs/story-canon.md` → 当前阶段计划/冻结表/提示词/验收报告。
> 全仓目录、产物与归档分层另见 [ARCHIVE-MAP.md](../ARCHIVE-MAP.md)（逻辑归档总表，不移动任何文件）；本文仍管 Markdown 权威顺序。
> 仓库内 Markdown 数量多（约 300 篇）：**只读当前权威文档；历史报告仅作存档与考据，不得覆盖当前口径**。`reports/README.md` 说明报告目录的分层。

## 1. 权威优先级（冲突时自上而下）

1. **治理契约**：`docs/agent-contract.md`（不得改；由上游治理模板生成）。
2. **北校区专属硬规则**：`docs/north-campus-only.md`（只做上犹中学北校区/老校区，禁止南校区任何资料）。
3. **画风基准**：`docs/art-style.md`（2027-01-01：游戏画风以启动画面/启动动画 `assets/boot/splash_hero.png` / `menu_bg.png` 的电影感写实 3D 夜景校园为准；旧「风格化低模」方向作废）。
4. **校园重排计划与数值真源**：
   - 唯一计划：`reports/old-campus-relayout-plan-2026-12-30.md`（v1.3；原计划 38 子阶段，P2-4R 增补后实际 39 行）
   - 数值唯一真源：`reports/relayout-coordinates-freeze-2026-12-30.md`（v1.1 口径：§9 用户裁决 U1–U7）
   - 唯一蓝本图：`reports/relayout-map-src-2026-12-30.png`（北校区平面示意图）
5. **执行口径与进度**：`reports/relayout-prompts/00-index.md`（39 子阶段总表 + 派单/验收日志）、`reports/relayout-prompts/ACCEPTANCE.md`（MainAgent 验收口径）。
6. **当前阶段验收报告**：`reports/relayout-stages/<ID>.md`（最新为 `P3-1.md`；每个报告含执行证据 + MainAgent 独立验收结论）。
7. **实现与资产规则**：`README.md`（建模政策）、`ARCHITECTURE.md`、`docs/external-assets.md`、`docs/scene-wiring-audit.md`。
8. **剧情现行口径**：`docs/story-canon.md`（21 天学期/五轨判定/人物/线索/校名与年代速览；剧情、文案、叙事相关冲突以本文为当前口径，历史批 3/3e/P8-5/P8-7 文档的 8 天口径已过时）。
9. **历史文档**：仅作背景与考据，与上述冲突处以当前文档为准。

## 2. 当前进度快照（2027-01-01）

- **P0** 3/3 PASS · **P1** 4/4 PASS · **P2** 8/8（含 P2-4R 修订）PASS · **P3-1** 主路网 + 标线 PASS。
- 下一步：**P3-2 田径场按图放大**（等待用户确认后再派新对话）。
- 最新验收读数（`P3-1.md`）：Rebuild **0 error / 31 warning**；xUnit **907/907**；定向 headless **116/116、0 失败**；`SPIKE_PASS built=1800 waypoints=11`；审计 **`SCENE_AUDIT_PASS checks=241 na=1 failures=9`**（仅剩旧宿舍 9 条旧账挂 P5-1；旧主轴/S15 8 条已由 P3-1 清绿）；门控 `CHECK_NO_CODE_GEOM_PASS`、`CHECK_LOCAL_PATHS_PASS`。
- 当前已知阻塞/挂账：
  - ~~全量 P1a 被 `TestP1eHud` NRE 阻塞~~ **已解除（2027-01-02）**：两处夹具漂移随根因修复——①主菜单标题节点 `Box/Title`→`Box/TitleBlock/Title|Subtitle`（ee8a563 主菜单重制）；②手动存档传送位 (16,1,-77)→(39.11,1,-31.2)（P2-5 光明院新门锚，16m 半径判定）。全量 headless `P1A_PASS checks=1471`、`verify.ps1 ALL PASS`；**后续阶段验收可直接跑全量 P1a，无需临时定向门控**。
  - 旧布局视觉残留（旧前庭格子铺装、水磨石广场、旧田径场、旧停车场与白车、旧人工湖等）按计划交后续 P3-2/P3-4/P3-5/P3-7/P6 清理。
  - 蓝田路东北角待 P4-5 孔子底座落位覆盖；风通路名称按 U5 暂记。
  - **校名拍板（2027-01-02 已决）**：校名与北校区蓝本统一为「上犹中学」——`GameConstants.SchoolName` 已改（此前虚构「临江县第一中学」作废）、`ChapterRules` 章首过场与 `NarrativeLintTests` 禁用词同步，xUnit 907/907 全绿；门资产校训刻字未重导。剧情/世界观口径见 [`story-canon.md`](story-canon.md) §1。
  - **CI audit 门销账制白名单（2027-01-02 用户拍板）**：P5-1 清账前 audit 退出码恒为 1（旧宿舍 9 条挂账），CI「Scene wiring audit」步改为断言「PASS 行在 + na=1 + failures 与 FAIL 行数一致 + 无挂账清单（AUD-281/283/284/286/291/301/809）之外的新失败」；**P5-1 清账后必须收回为退出码门控（failures=0）并删除白名单**——ci.yml 该步骤注释已标注，收口时销账。
- 画风基准已拍板（2027-01-01）：**应用范围＝后续阶段＋已验收全部返工**（P2-1~P2-7 建筑、P3-1 路面纳入）；**保留昼夜循环**，只提升材质/光照/后期写实度，不固定全夜景。返工按阶段专项批次排期，详见 `docs/art-style.md` §5。

## 3. 当前权威文档

| 文档 | 作用 |
|---|---|
| [`north-campus-only.md`](north-campus-only.md) | 只做北校区（老校区）；南校区资料零引入 |
| [`art-style.md`](art-style.md) | 游戏画风唯一基准：启动画面/启动动画的电影感写实 3D 夜景风格；旧 C 方案已作废 |
| [`handover-art-rework.md`](handover-art-rework.md) | 画风返工专项交接提示词（新对话首条消息；首批 P3-1 画风返工样板，再按批 P2 建筑） |
| [`external-assets.md`](external-assets.md) | 外部素材许可/台账/收编；画风须匹配 art-style |
| [`scene-wiring-audit.md`](scene-wiring-audit.md) | 场景接线审计；顶部含当前基线（checks=241/failures=9） |
| [`story-canon.md`](story-canon.md) | 剧情现行口径唯一入口：21 天学期/五轨判定/人物/线索/校名年代/口径变更史；改剧情先读它 |
| [`agent-contract.md`](agent-contract.md) | 上游治理模板，仓内副本逐字节一致，**不得修改** |
| [`README.md`](../README.md) | 顶部：当前进度/画风/北校区口径条；下方：建模政策与历史阶段记录 |
| [`ARCHITECTURE.md`](../ARCHITECTURE.md) | 架构、目录与资产管线 |
| [`old-campus-relayout-plan-2026-12-30.md`](../reports/old-campus-relayout-plan-2026-12-30.md) | 校园重排唯一计划（v1.3） |
| [`relayout-coordinates-freeze-2026-12-30.md`](../reports/relayout-coordinates-freeze-2026-12-30.md) | 数值唯一真源（v1.1 口径；§9 裁决） |
| [`relayout-prompts/00-index.md`](../reports/relayout-prompts/00-index.md) | 39 子阶段提示词总表、状态与派单日志 |
| [`relayout-prompts/ACCEPTANCE.md`](../reports/relayout-prompts/ACCEPTANCE.md) | 验收流程与硬红线 |
| [`relayout-stages/`](../reports/relayout-stages) | 各子阶段执行报告与 MainAgent 独立验收结论 |

## 4. 资产与美术相关文档

- **当前有效**：`docs/art-style.md`、`docs/external-assets.md`、`README.md` §建模政策、`ARCHITECTURE.md` §7、`reports/boot-splash-cover-impl-2026-12-31.md`（启动画面最终实现；§1.8 为最终采用的 AI 夜景校门版，早期路线仅过程记录）。
- **历史/仅考据**（其中涉及低模画风/旧布局者不再作为当前依据）：
  - `reports/archive/legacy/p11-art-direction-2026-11-21.md`（旧「C 方案：风格化低模」——**已作废**）
  - `reports/archive/legacy/p13-art-acceptance-2026-11-21.md`（旧低模验收基线——**已作废**）
  - `reports/archive/legacy/p9-visual-upgrade-proposal-2026-11-18.md` 及 P9–P22 各 closeout、`reports/archive/blender-migration/**`、`reports/archive/hero-quality/**`、`docs/hero-*.md`、`docs/tuanjie-cowork-ai-asset-guide.md` 等（资产迁移/角色质量/工具链历史记录）。
- 所有旧布局（南门主轴、未名湖、停车场等）的描述均被 2026-12-30 北校区重排口径覆盖；`reports/boot-splash-cover-*.md` 与 `reports/shangyou-north-campus-research-2026-12-31.md` 属当前参考，但启动画面只作画风基准不作布局依据。

## 5. 目录分层

| 目录/文件 | 性质 | 说明 |
|---|---|---|
| `docs/` | 当前规则与索引 | 治理、北校区、画风、剧情口径（story-canon）、外部素材、审计、资产指南；本索引在此 |
| `README.md` / `ARCHIVE-MAP.md` / `ARCHITECTURE.md` / `SECURITY.md` / `CODE_OF_CONDUCT.md` | 根文档 | 入口、全仓归档地图、架构、安全与行为规范 |
| `reports/relayout-prompts/` | **当前执行** | 39 份提示词 + `00-index.md` + `ACCEPTANCE.md` |
| `reports/relayout-stages/` | **当前验收** | P0-1 … P3-1 报告（后续按阶段追加） |
| `reports/old-campus-relayout-plan...` / `relayout-coordinates-freeze...` / `relayout-baseline...` | **当前重排权威** | 计划、冻结表、基线 |
| `reports/boot-splash-*` / `shangyou-north-campus-research-2026-12-31.md` | 当前参考 | 画风基准来源/北校区调研 |
| `reports/*.md` 其余、`reports/archive/blender-migration/**`、`reports/archive/hero-quality/**` | **历史存档** | 2026-11～12 的迁移/视觉/玩法/验收记录；只做考据，不作当前口径 |
| `local/agents/` | 跨会话坑清单 | `GOTCHAS.md` / `REVISION_LOG.md`（按治理白名单入库） |
| `addons/**/README.md`、`assets/ui/**/README.md`、`.codely-cli/`、`.trae/`、`art/` | 第三方/工作区说明 | 第三方插件自带文档不动；非当前项目规范 |

## 6. 维护约定（防止再乱）

1. 一个主题只有**一个当前权威文件**；旧文档作废时在文首加「已作废/已被取代，见 XXX」横幅，**不要删除历史证据**。
2. 每完成一个子阶段：更新 `reports/relayout-stages/<ID>.md`（追加 MainAgent 验收）+ `00-index.md` 对应行与日志；重大口径变更同步本索引 §1–§3 与 `README.md`/`ARCHITECTURE.md` 顶部口径条。
3. 新增规则/指南放 `docs/` 并在本索引 §3/§4 登记；历史 `reports/` 文件不再回写旧日期内容（除非改事实错误并注明）。
4. markdown 中不要写入本机绝对用户目录以外的敏感信息；链接尽量用仓内相对路径。
