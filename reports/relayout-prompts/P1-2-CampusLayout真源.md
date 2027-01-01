# P1-2 · `CampusLayout.cs` 真源（DormitoryNotes 校园重排子阶段提示词）

> ✅ **已完成（2027-01-01 索引核对）**：本阶段已 PASS，验收报告见 [`reports/relayout-stages/P1-2.md`](../relayout-stages/P1-2.md)；本提示词保留原文仅作历史，当前进度/口径见 `00-index.md`，画风基准见 `docs/art-style.md`。

> ⛔ **范围硬约束（2026-12-31）**：本任务只做江西省上犹中学**北校区（老校区）**；禁止引入南校区（迎宾大道 199 号/2022 新校区）任何图片、航拍、平面图、楼名、数据作参考、对照、调研结论或生图提示词（详见 `docs/north-campus-only.md`）。汇报时必须自检「本汇报仅涉及北校区，未引用南校区资料」。

> 用法：把本文件全文粘贴到豆包「新工作任务」首条消息；项目工作区选 `C:\Users\<user>\repo\DormitoryNotes`。
> 子阶段：**P1-2** ｜ 所属大阶段：P1 布局真源 + 骨架 ｜ 前置：P1-1（PASS） ｜ 估时：0.5 天

你正在执行 DormitoryNotes 校园重排的 **P1-2 `CampusLayout.cs` 真源**：把 P1-1 冻结的坐标落成无 Godot 依赖的代码真源，并把地面/取景/出生点/东门常量接线。只做本子阶段，完成后立即停下汇报，不进入 P1-3，不 commit / push。

## 工作区与必读
- 工作区：`C:\Users\<user>\repo\DormitoryNotes`（Windows / PowerShell）
- 唯一计划：`reports\old-campus-relayout-plan-2026-12-30.md`（v1.3；§2.1–§2.4、§3 节点名不动、§4 P1-2 行）
- **P1-1 冻结表 v1.1（本阶段唯一数值来源）**：`reports\relayout-coordinates-freeze-2026-12-30.md`（**§9 验收方裁决必须全文遵守**；不存在或未标 PASS 则停下标 BLOCKED；表与计划冲突以表为准并在报告列差异）
- 前序报告：`reports\relayout-stages\P1-1.md`
- 现有代码：`src\UI\MapRules.cs`、`src\Core\GameConstants.cs`、`src\CampusSpike.cs`（含 `Ground_Collider` 等，实查）、`src\World\` 现有类、`tests\MapGeometryTests.cs` 等（了解现有引用）
- 只读禁改：`docs\agent-contract.md`

## 已拍板口径（2026-12-30，用户确认；不得再按草案旧数写）
1. **扩界**：`Ground_Collider` 改为 **x∈[−112, 76]、z∈[−135, 44]**（188×179 m）；`MapRules.World*` 取景改为 **x∈[−112, 76]、z∈[−58, 44]**。旧 x±60 / z[−64,36] 作废。
2. **全按图，含进深**：所有建筑平面 AABB 与进深一律取冻结表值（三栋教学楼 z∈[0.36,4.67] 等 4.23–4.31 m 深；光明院 24.65×2.52；图书馆 20.77×6.79 L 形；服务大楼 14.75×12.03 L 形），**不得沿用旧 12/14m 进深**。高度不冻结（可留高度提示字段，P4-1 定稿）。
3. **图上有的纳入**：东北水体+栈桥、匹克球场、南沿篮球场 3 块、锦绣亭、继春路、风通路（名称暂记「风通路」，注释说明首字被图上箭头遮挡）；风通路东侧 4 个不可辨灰块不建。图上没有的（未名湖、停车场、2026 新教学楼、东扩、春晖院、医务室等旧标注）不写进真源（旧 `MapRules` 过渡成员除外，须注明过渡）。
4. **边界**：北侧不可达边界＝冻结表 §3.4 飞凤山脚线折线（不是 z<−58）。东门开口 x[45.42,50.66]、门线 z=36.89、中心 (48.04,36.89)；西门开口 x[−78.03,−74.73]、门线 z=35.72、中心 (−76.38,35.72)。
5. **出生点**：`Spawn = (46.98, 1.0, 31.0)`、yaw 0（东门内龙门路中心线上）；`EastGate` 相关常量由冻结表派生。
6. **通道**：龙门路 x=46.98、z 4.28→36.89、宽 3.11；蓝田路 z=−4.46、x −41.15→45.42、宽 3.11；教学南步道 z=6.02、x −42.32→33.78、宽 2.72；继春路 z=−24.16、x −50.66→−16.89、宽 4.08；风通路 x=14.17、z −23.87→−5.62、宽 5.44。≥3m 验收线不套用于教学南步道与示意环线。

## 本子阶段要做什么
1. 新建 `src\World\CampusLayout.cs`（**无 Godot 依赖**，纯 C# / `System`；命名空间与 `src\World\` 现有类一致，先看现有类）。至少包含：
   - 坐标/单位/轴说明（x 东、z 南、y 上；单位 m）与真源来源注释（冻结表 v1.1 + 计划 v1.3 §9 裁决）；
   - 地图边界常量：`GroundXMin=-112, GroundXMax=76, GroundZMin=-135, GroundZMax=44`、`ViewXMin=-112, ViewXMax=76, ViewZMin=-58, ViewZMax=44`、实测图幅 `MapExtent` x[−108.12,72.02] z[−54.93,40.96]；出生点 `(46.98,1.0,31.0)`、`SpawnYaw=0`；
   - **冻结表 §3.1 全部 21 栋建筑**：中文键/枚举（汇文楼、鸿文楼、腾文楼、图书馆、厚德楼、尚德楼、思德楼、知行楼、敏行楼、智华楼、体育馆、报告厅、服务大楼、光明院、前进院、向阳院1/2、红专院1/2、人才楼北/南）的中心 (x,z)、w×d、AABB（min/max）、可选高度提示、备注（如 L 形子块：服务大楼上横条+西竖腿、图书馆主条+南门廊、知行楼缺角、红专院1两脚；智华楼等）。数值逐项照抄冻结表（米制 2 位小数，按表给 AABB；不要让四舍五入与表不符）；
   - **§3.2 全部 17 个场地/景观/水体 rect**（田径场、两方池塘、桃李园、桂花园、五人制、西篮球场×2、南沿篮球场×3、匹克球场、排球场、非机动车棚、东北水体、阅读长廊、校友广场、孔子底座）及 4 个点位（孔子雕像 45.81,−7.56；东门门楼图标 52.60,34.07；西门门楼图标 −76.38,34.17；锦绣亭 25.82,−8.15）；
   - **§3.3 五条道路**：中心线起止/宽/名（龙门路、蓝田路、三栋教学楼南侧步道、继春路、风通路），以及“示意、不作≥3m校验”的标注；
   - **§3.4 边界与折线**：东门/西门开口与中心、南墙折线、西界阶梯折线、东界、北侧飞凤山脚线、示意环线、栈桥折线；
   - 分区枚举/表（教学、宿舍、生活、体育、景观、边界等）供后续引用；派生辅助（由中心+尺寸生成 Rect，或直接 min/max，统一风格）。
   - 不得出现旧布局常量残留（未名湖、旧停车场、旧南门中心、旧主干道等）。
2. 修改 `src\UI\MapRules.cs`：公开地标/地图常量数值改为由 `CampusLayout.*` 派生，**`MapRules.*` 公开名字不变**；`MapRules.World*` 取景改为新范围 x[−112,76]、z[−58,44]；旧「停车场」「未名湖」等按计划去掉/改新名，若编译需要保留旧成员仅作过渡并注明（不要大面积删 API 导致编译崩溃；如需删除先 `grep` 全仓引用并在报告说明）。
3. 修改 `src\Core\GameConstants.cs`：`PlayerSpawn*` → `(46.98, 1.0, 31.0)`、yaw 0；新增 `EastGate`（坐标/开口/门线）常量供后续阶段引用；旧常量只做必要兼容。
4. 修改 `Ground_Collider` 的实际创建处（`grep -rn "Ground_Collider" src` 查实，可能在 `src\CampusSpike.cs` 或 `src\World\`）：把碰撞体尺寸/位置改为 **x∈[−112,76]、z∈[−135,44]**，y 厚度/位置保持原逻辑；不新增视觉几何、不改节点名。若该处同时创建了不可分割的视觉地面（需查实），只改碰撞尺寸并在报告说明视觉地面的后续处理（P3-1）。
5. 编译验证：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` 必须 0 error；记录警告数（不高于 P0-2 基线 30）。此时旧坐标测试可能失败，跑一次 `dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo` **仅记录失败数/失败清单**，不要大面积改测试，也不要伪造通过。
6. 核对全仓引用：`Select-String -Path src\*.cs,src\*\*.cs -Pattern "CampusLayout"` 或等价命令列表，证明接线完整；确认 `CampusLayout.cs` 中不存在 `using Godot`。

## 允许改动文件（白名单）
- `src\World\CampusLayout.cs`（新增）
- `src\UI\MapRules.cs`、`src\Core\GameConstants.cs`
- 创建 `Ground_Collider` 的源文件（实查，仅改其尺寸/位置；报告中写明文件与行）
- `src\CampusSpike.cs`（仅限编译必须的最小同步或 `Ground_Collider` 若在此；逐行说明）
- `reports\relayout-stages\P1-2.md`

## 验收门
- `dotnet build` 0 error；警告数记录且不高于 P0-2 基线 30（如增加须说明原因）。
- `CampusLayout.cs` 无 `using Godot`；覆盖冻结表 §3.1–§3.4 全部要素，报告逐项对照（可抽查：汇文楼 (21.68,2.51) 24.00×4.23；鸿文楼 (−4.37,2.51) 24.43×4.31；腾文楼 (−30.30,2.51) 23.99×4.23；田径场 (0,20) 76.87×25.23；服务大楼 (64.64,−15.91) 14.75×12.03；光明院 (39.11,−34.45) 24.65×2.52；图书馆 (−30.77,−9.41) 20.77×6.79；东门 (48.04,36.89)；西门 (−76.38,35.72)；龙门路 x=46.98 宽 3.11）。
- `MapRules` 公开名字未改；`MapRules.World*` == x[−112,76]、z[−58,44]，并与 `CampusLayout` 一致。
- `Ground_Collider` 实查改为 x[−112,76]、z[−135,44]（报告贴代码行）。
- `GameConstants` 出生点 `(46.98,1.0,31.0)` yaw 0、含 `EastGate`。
- 报告给出测试失败清单（仅供 P1-4 重钉），不伪绿；未改 `docs/agent-contract.md`、`tests/`、`assets/`、`art/`；未 commit/push；未进 P1-3。

## 输出
报告写 `reports\relayout-stages\P1-2.md`：改动文件清单、`CampusLayout` 要素清单对照冻结表（逐节计数：21 建筑 / 17 场地 / 4 点位 / 5 路 / 2 门 / 6 折线）、build 读数、测试失败摘要、遗留问题（给 P1-3/P1-4）。结尾 `P1-2 DONE` / `P1-2 BLOCKED` + ≤120 字摘要。

## 通用硬规则
- 已有未提交改动（`M README.md`、`M ARCHITECTURE.md`、`M docs/scene-wiring-audit.md`、`M devtools/DevToolsEntry.cs`、`?? devtools/RelayoutBeforeShot.cs`、计划书、冻结表、基线、`relayout-prompts/`、`relayout-stages/` 及前序阶段改动）原样保留；禁止 `git checkout -- .`、`git reset`、`git clean`、`git add -A`。
- 不改玩法机制/数值/剧情主线/结局/存档；不改节点名/资产名；不新增视觉代码几何（`check_no_code_geom.py` 基线 1 不升）；不生成 release 包；不 commit / push；不启动其它 Agent。
- 坐标/口径冲突：停下记录标 `P1-2 BLOCKED` 等验收方，不自行改比例或猜数。
