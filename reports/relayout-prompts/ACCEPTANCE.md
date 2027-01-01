# 校园重排 · 验收口径（MainAgent 用）

> 对应计划：[`reports/old-campus-relayout-plan-2026-12-30.md`](../old-campus-relayout-plan-2026-12-30.md) v1.3 + 冻结表 v1.1（`reports/relayout-coordinates-freeze-2026-12-30.md` §9 用户裁决）
> 提示词总表：[`00-index.md`](00-index.md)（实际 39 行：原 38 + P2-4R 修订）
> ⛔ **北校区专属硬规则（2026-12-31 补充）**：只做北校区（老校区）；**禁止以南校区（迎宾大道 199 号/2022 新校区）任何图片、航拍、平面图、楼名、数据作参考、对照、调研结论或生图提示词**；子代理与联网调研必须主动剔除南校区内容。详见 [`../../docs/north-campus-only.md`](../../docs/north-campus-only.md)。
> 🎨 **画风基准（2027-01-01）**：所有阶段的建模/材质/灯光/截图向 [`docs/art-style.md`](../../docs/art-style.md) 的电影感写实 3D 校园画风靠拢（启动画面 `splash_hero.png`/`menu_bg.png`）；启动画面只作画风/质感/光影参考，不作布局/建筑形制依据；已拍板（2027-01-01）：后续阶段＋已验收全部返工（P2-1~P2-7 建筑、P3-1 路面纳入），保留昼夜循环、只提升材质/光照/后期写实度；返工按专项批次派单并在该批次白名单内执行，不因此放松验收门。
> **当前挂账基线（2027-01-01）**：全量 P1a 仍被并行 UI `TestP1eHud` NRE 阻塞；MainAgent 验收可用临时定向门控跑相关断言/走点（跑完恢复原文件、最终树无门控残留），报告注明「全量 P1a 挂并行 UI 修复后复跑」。审计当前基线 `checks=241 na=1 failures=9`（仅旧宿舍 9 条挂 P5-1；旧主轴/S15 8 条由 P3-1 清绿）。

## 1. 角色与流程

- **执行方**：豆包「新工作任务」对话，一个子阶段一个**全新**对话；工作区固定 `C:\Users\<user>\repo\DormitoryNotes`；首条消息粘贴对应 `reports/relayout-prompts/<ID>-*.md` 全文。
- **验收方**：MainAgent（本窗口）。执行对话只在 `reports/relayout-stages/<ID>.md` 交证据；**不采信自评**，必须由 MainAgent 看 diff、读报告、核产物/命令。
- **用户**：每个大阶段（P0–P6）收口停等确认；P6-4 用户 Play 验收并明确同意后才允许 `git commit -s`（不 push）。
- **默认节奏**：按 `00-index.md` 顺序**串行**（上一子阶段 PASS 后才开下一个对话）；同一工作区不并发多个执行对话。

## 2. 对话启动 checklist（MainAgent）

1. 确认上一子阶段状态为 `PASS`（P0-1 除外，首轮即可开）；若是大阶段第一个子阶段，确认用户已说「继续」。
2. 打开豆包桌面端（主桌面，仅主桌面）→ 点「新工作任务」→ 工作区选/填 `C:\Users\<user>\repo\DormitoryNotes`。
3. 读 `reports/relayout-prompts/<ID>-*.md` 全文，原样粘贴为第一条消息（不改写、不省略“通用硬规则”）。
4. 在 `00-index.md` 把该行状态改为 `进行中`，并在更新记录里写一行「YYYY-MM-DD 开启 P?-?」。

## 3. 子阶段轻检（每个子阶段都做）

逐项打勾，任一不过即不通过：

- [ ] 执行对话回报 `P?-? DONE`；`reports/relayout-stages/<ID>.md` 存在且含：改动、命令原文/读数、截图路径、遗留。
- [ ] `git -C C:\Users\<user>\repo\DormitoryNotes status --short`：新增/修改文件在提示词白名单内；没有清掉前序未提交改动、没有 commit/push、没有 release keystore / 新 release 包。
- [ ] 查看 `git diff --stat`（必要时逐文件 `git diff`）；与子阶段目标/计划 §4 对应行一致；无越界改其它阶段。
- [ ] 子阶段声明的验收门逐条复核：
  - build：报告中有 `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` 0 error（必要时重跑）；
  - 测试：相关 xUnit 结果/变更表存在，旧→新断言变更逐条登记；必要时代跑 `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo`；
  - 走点/headless：出现对应原始行（如 `CLASSROOM_WALK 4/4`、`DORM2F_WALK 4/4`、`P1A_PASS checks=…`），checks 不低于前序阶段；
  - 审计：`SCENE_AUDIT_PASS … failures=0` 或挂账清单明确（P1–P4 允许旧判据挂账，但必须逐条销账；P5-1 起必须 failures=0）；
  - 门控：`python art\tools\check_no_code_geom.py` 不升（基线 1 处 `SouthGate_BeamMesh`）；`python tools\check_local_paths.py` 绿（文档阶段）。
- [ ] 截图类：文件存在、大小 >0；用 Read 目检非黑屏、能辨认对应内容；before/after 命名符合提示词。
- [ ] 没有用「删测试/放宽断言/静默改阈值」变绿；审计/测试改判均有旧→新记录。
- [ ] 没有修改 `docs/agent-contract.md`；没有改玩法机制/数值/剧情主线/存档结构。

**轻检通过** → 更新 `00-index.md` 状态 `PASS`、更新记录写一行（含关键读数）；**不通过** → 状态 `BLOCKED`，记录失败点。

## 4. 返工循环

1. 轻检不通过：优先在**同一对话**发送问题清单（引用失败证据与期望），要求修复并重交 `reports/relayout-stages/<ID>.md`；最多 3 轮。
2. 3 轮仍不过，或执行对话上下文已乱：结束使用该对话（不改其历史），在原提示词末尾追加「返工说明」后**新开一个**对话（仍是该子阶段，不跳到下一子阶段）；新对话需读前一份失败报告（若存在）。
3. 属于前序子阶段缺陷导致：把问题反馈到对应子阶段对话修复并重验，后续子阶段不得带病继续。
4. 任何回退都不由执行对话擅自 `git reset`/`checkout -- .`；需要丢弃某文件改动时由 MainAgent 按文件精确处理并记入报告，用户未提交改动一律不动。
5. 遇到需用户拍板的问题（口径、比例、范围变化）：暂停并把选项/证据列给用户，用提问工具让用户选。

## 5. 大阶段收口（P0–P6 每个都做）

前置：该大阶段所有子阶段 `PASS`。MainAgent 执行（或复核 P3-8 / P5-6 / P6-1 的既有输出）：

1. 先起 adb：`& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" start-server`。
2. 全量：`powershell -File tools/verify.ps1` → 必须 `ALL PASS`；记录 exit code 与原文行。
3. 抄录/核对：`SPIKE_PASS`、`P1A_PASS checks=…`、`DORM2F_WALK 4/4`、`CLASSROOM_WALK 4/4`、`SCENE_AUDIT_PASS checks=… failures=0`、xUnit 总数、`check_no_code_geom.py` hits、`check_local_paths.py`。
4. 性能：按 P0-2 口径复测桌面端（Medium/High）与 P0-2 基线对比（不劣于 −2%）；RMX5010 在线则测（P1-1 线：日 ≥57fps、夜 ≥50fps、p95≤35ms、>33ms ≤10%），不在线写 N/A + 原因。
5. 对照 P0-2 基线：warnings 不超、xUnit 全绿、checks 只增不减、failures=0、几何门控不升。
6. 收口交付给用户：读数 + 截图 + 遗留清单；在 `00-index.md` 更新阶段状态；**等用户明确说「继续」** 才开启下一大阶段第一个对话。

### 各阶段专项验收门（在通用门之外）

| 阶段 | 必须额外确认 |
|---|---|
| P0 | `reports/relayout-baseline-2026-12-30.md` 数字项齐全；`relayout-before-01..06` + `-07-map` 共 7 图可读 |
| P1 | `reports/relayout-coordinates-freeze-2026-12-30.md` v1.1（§9 裁决）+ 叠图；`CampusLayout.cs` 无 Godot 引用、覆盖全要素；`CampusLayoutTests` 含扩界 bounds（x[−112,76]、z[−58,44]）/不重叠/按图通道宽（龙门 3.11、蓝田 3.11、教学南步道 2.72，≥3m 线不套步道/示意环线）/不压田径场/主线连通/`MapRules` == `CampusLayout`/宿舍→田径场 ≤30s；P1a 新路径走点 PASS；Ground_Collider x[−112,76]×z[−135,44] |
| P2 | 东门可进；`CLASSROOM_WALK 4/4`；`DORM2F_WALK 4/4`；`DORM_SAVE` 回归；`cant_shell` 重导实测≈冻结表；图书馆在新位 |
| P3 | 6 机位 P3-8 图 + P1a 走点 PASS；田径场/食堂尺寸=冻结表；未名湖/停车场/旧主轴视觉清零；FPS ≥ P0-2 −2% |
| P4 | 15 栋背景楼（4+4+7）+ 3 小品 GLB/落位；台账 SHA256 与磁盘一致、无内嵌贴图；`check_no_code_geom` 不升；全景图 |
| P5 | 锚点/区域/地图地标 = `CampusLayout`；`CampusLayoutTests`、地图/罗盘/导航全绿；`SCENE_AUDIT_PASS failures=0`；旧档三类失效回退东门单测通过；文案无旧方位词 |
| P6 | P6-1 读数表；P6-2 after×7 与 before×7 对照；P6-3 三份文档；P6-4 用户 Play 路线走通 + §5 12 项全绿 + 用户同意后 `git commit -s`（无 push） |

## 6. 总验收口径（计划 §5 速查）

| # | 项 | 通过线 |
|---|---|---|
| 1 | 编译 | 0 error，warning ≤ P0-2 基线 |
| 2 | 单测 | xUnit 全绿，条数 ≥ P0-2 基线 + 新增 |
| 3 | headless | `SPIKE_PASS`、`P1A_PASS checks=…`（≥1381 且只增不减）、`DORM2F_WALK 4/4`、`CLASSROOM_WALK 4/4` |
| 4 | 全量 | `tools/verify.ps1` ALL PASS |
| 5 | 审计 | `SCENE_AUDIT_PASS checks=… failures=0` |
| 6 | 零代码几何 | `python art\tools\check_no_code_geom.py` 不升（基线 1 处 `SouthGate_BeamMesh`） |
| 7 | 地图 | `MapGeometryTests` 等 + 面板截图不压字，地标=场景真源 |
| 8 | 走点 | 东门→广场→图书馆→三栋教学楼→田径场→服务大楼→光明院→早操 不卡无穿模；早操步行 ≤30s |
| 9 | 性能 | 桌面高档不劣于 P0-2 基线；移动端（在线时）日 ≥57fps、夜 ≥50fps、p95≤35ms、>33ms ≤10% |
| 10 | 存档 | 旧档失效位置回退东门，不崩溃；存档结构不变 |
| 11 | 资产 | 新 GLB 台账 SHA256/来源/许可齐全；`--no-tex` + 共享材质 |
| 12 | 照图口径 | 楼名/地标/比例逐项对照北校区图；田径场、食堂按图放大；无图外新建（2026 新教学楼/东扩/停车场）；**无南校区资料混入（调研/参考/生图/素材均仅北校区）** |

## 7. 状态与记录

- 每子阶段验收结论写进 `reports/relayout-stages/<ID>.md` 末尾（MainAgent 可追加「验收方结论」小节）和 `00-index.md` 表格状态列。
- 更新记录格式：`- YYYY-MM-DD P?-? PASS：关键读数（build/xUnit/P1A/audit/几何 hits）；截图路径；备注`。
- 本文件不替代计划书；计划书 v1.3 + 冻结表 v1.1（§9 用户裁决：扩界、全建筑含进深按图、通道按图宽、新增要素纳入、山脚折线为界）是唯一布局口径，冲突时以冻结表为准并停下问用户。

## 8. 硬红线（每次验收必查）

- 不 commit / push（P6-4 经用户明确同意后 `git commit -s` 除外，且不 push）。
- 不 `git add -A`、不 `git checkout -- .`、不 `git reset`、不删用户未提交改动。
- 不改 `docs/agent-contract.md`。
- 不生成 release keystore / 正式包（只做 debug）。
- 不新增 `GeometryKit.Box/Cylinder` 视觉代码几何（`check_no_code_geom.py` 不升）。
- 不新增非合规外部素材（按 `docs/external-assets.md`；本计划 P4 自建为主）。
- 不改玩法机制/数值/剧情主线/结局/存档结构；不改节点名/资产名（审计按名取件）。
- **只做北校区（老校区）；不得以南校区（2022 新校区/迎宾大道 199 号）任何资料作参考/对照/调研依据（2026-12-31 新增，见 `docs/north-campus-only.md`）。**
