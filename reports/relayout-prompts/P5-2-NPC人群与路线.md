# P5-2 · NPC / 人群 / 路线（DormitoryNotes 校园重排子阶段提示词）

> ⛔ **范围硬约束（2026-12-31）**：本任务只做江西省上犹中学**北校区（老校区）**；禁止引入南校区（迎宾大道 199 号/2022 新校区）任何图片、航拍、平面图、楼名、数据作参考、对照、调研结论或生图提示词（详见 `docs/north-campus-only.md`）。汇报时必须自检「本汇报仅涉及北校区，未引用南校区资料」。
> 🎨 **画风基准（2027-01-01 用户指令）**：本阶段产出（模型/材质/灯光/贴图/截图）向启动画面/启动动画的电影感写实 3D 夜景校园靠拢，唯一画风基准见 `docs/art-style.md`（基准图 `assets/boot/splash_hero.png`、`assets/boot/menu_bg.png`；旧「风格化低模」C 方案作废；低面数仅指性能预算，不等于低模平涂画风）。启动画面只作画风/质感/光影参考，**不作布局/建筑形制依据**；已拍板（2027-01-01）：应用范围＝后续阶段＋已验收全部返工（P2-1~P2-7 建筑、P3-1 路面纳入），昼夜＝保留昼夜循环、只提升材质/光照/后期写实度。本阶段先完成本阶段白名单内容；未列入本阶段白名单的已验收资产返工由后续专项批次处理，不放松本阶段验收门。

> 用法：把本文件全文粘贴到豆包「新工作任务」首条消息；项目工作区选 `C:\Users\<user>\repo\DormitoryNotes`。
> 子阶段：**P5-2** ｜ 所属大阶段：P5 语义 / 文案 / UI 地图重接 ｜ 前置：P5-1 ｜ 估时：0.25 天

你正在执行 DormitoryNotes 校园重排的 **P5-2 NPC / 人群 / 路线**：把 7 名具名 NPC、人群生成与散步、夜巡/早操路线、值日站位按新锚点重摆。只做本子阶段，完成后立即停下汇报，不进入 P5-3，不 commit / push。

## P1-1 裁决补丁（2026-12-30，优先于下文草案旧数）
> 数值真源＝`reports\relayout-coordinates-freeze-2026-12-30.md` v1.1（§3 冻结表 + **§9 用户裁决 U1–U7**）。下文凡出现草案旧坐标/旧尺寸/「约 54×28」「22×14」「±60」「z<−58」「≥3m 通用线」等，一律以冻结表为准：
> ① 扩界：Ground x[−112,76]、z[−135,44]；可玩区与 MapRules 取景 x[−112,76]、z[−58,44]；北界为飞凤山脚线折线。
> ② **全部建筑含进深严格按图**（三栋教学楼深 4.23–4.31m、光明院 2.52m、图书馆 20.77×6.79 L 形、服务大楼 14.75×12.03 L 形）：可进入建筑外壳与室内按冻结轮廓重导/压缩，不保留旧 12/14m 进深。
> ③ 图上既有通道宽度按冻结表（龙门路 3.11、蓝田路 3.11、教学南步道 2.72、继春路 4.08、风通路 5.44）；教学南步道与示意环线不套 ≥3m 验收线；主线东门→龙门路→校友广场→蓝田路→图书馆必须连通，0.78m 西缝不设通行验收。
> ④ 图上新增要素按图纳入：东北水体+栈桥、匹克球场、南沿篮球场 3 块、锦绣亭、继春路/风通路（示意）；风通路东侧灰块×4 不建。
> ⑤ 高度不冻结（P4-1 定稿；汇文楼 16.2、光明院 4 层 12m 沿用）；东门 (48.04,36.89)、西门 (−76.38,35.72)、田径场 (0,20) 76.87×25.23、服务大楼 (64.64,−15.91)、光明院 (39.11,−34.45)、图书馆 (−30.77,−9.41)、三栋教学楼中心 z=2.51（腾 −30.30 / 鸿 −4.37 / 汇 21.68）。
## 工作区与必读
- 工作区：`C:\Users\<user>\repo\DormitoryNotes`（Windows / PowerShell）
- 唯一计划：`reports\old-campus-relayout-plan-2026-12-30.md`（§2.4、§4 P5-2 行、§6 D1）
- 冻结表：`reports\relayout-coordinates-freeze-2026-12-30.md`
- 前序报告：`reports\relayout-stages\P5-1.md`（锚点表）
- 现有代码：`src\CampusSpike.cs`（7 名命名 NPC、`BuildPopulation`、`BuildPopulationStroll`、`DutyStation`、夜巡/早操路线相关）、`src\World\DutyStation.cs`、可能的人群/路径辅助类（grep `BuildPopulation`、`DutyStation`、`Patrol` 等定位）
- 只读禁改：`docs\agent-contract.md`

## 本子阶段要做什么
1. 用 `Select-String` / grep 拉出 `src\CampusSpike.cs` 中所有 `Vector3(` 的清单（含行号），逐条区分哪些是 NPC/人群/路线/站位坐标（P5-2 范围），哪些属后续（P5-3/P5-4）；把属于本阶段的重摆到新坐标并逐条销账（旧→新/仍有效理由）。
2. **7 名命名 NPC**：逐个按新布局重摆到合理位置（教学区、图书馆、服务大楼、光明院、田径场、校友广场/东门等，依角色既有语义与 P5-1 锚点；不落到建筑碰撞内/不悬空/不站到飞凤山背景带）；保持其节点名/角色 id 不变。
3. **人群与路线**：
   - `BuildPopulation` / `BuildPopulationStroll`：人群出生点/散步路径改到新路网与广场（龙门路、蓝田路、教学南步道、校友广场、田径场周边、服务大楼/光明院前），路径不穿墙、不进入不可走区域；
   - **早操路线**：按新布局接到田径场（宿舍/光明院 → 田径场），距离/时长满足 §2.4 与 `CampusLayoutTests`（≤30s）；路径沿可走通道；
   - **夜巡路线**：按新布局沿龙门路/蓝田路/教学区/田径场等可走通道重排，不穿墙、不悬空；如现有多条路线，逐条列旧→新。
4. `DutyStation` 值日站位：按新锚点重摆（教学区/食堂/宿舍/操场等，按现有值日点语义），保持 `DutyStation` 名/逻辑不变。
5. 验证与取证：
   - `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` 0 error；`dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo` 绿（坐标断言逐条记）；
   - headless `P1A_PASS checks=…` 不降、走点不回归；`godot --headless --path . -- --audit` 的 `SCENE_AUDIT_PASS … failures=0`（含 NPC 相关判据，如红按新坐标改判并登记）；
   - 截图 `reports\relayout-P5-2-npc.png`（有 NPC/人群/路线可见的校园视角；如截图工具无法显示人群，可用现有 NPC 截图入口，报告说明）；
   - 报告附 `Vector3(` 清单销账表；`python art\tools\check_no_code_geom.py` 不升。

## 允许改动文件（白名单）
- `src\CampusSpike.cs`（NPC/人群/路线/站位相关）
- `src\World\DutyStation.cs` 及人群/路径辅助类（如坐标/接线需要）
- `src\World\CampusLayout.cs`（仅派生字段）
- `devtools\Audit\SceneWiringAudit.cs`、`tests\` 中 NPC/人群/路线相关断言（逐条记旧→新）
- `reports\relayout-P5-2-*.png`、`reports\relayout-stages\P5-2.md`
- 仅当必须：`devtools\` 只读截图辅助

## 验收门
- 7 名 NPC + 人群 + 早操/夜巡路线 + DutyStation 全部按新坐标落地，清单逐项有旧→新；不悬空/不卡墙/不穿建筑（审计 + 截图/走点证据）。
- 早操路线满足 ≤30s 约束（引用测试或实测）。
- build 0 error、xUnit 绿、`P1A_PASS` 不降、审计 failures=0、几何门控不升。

## 输出
`reports\relayout-stages\P5-2.md`：NPC/路线/站位对照表、`Vector3(` 销账表、审计原文行、测试读数、截图、遗留。结尾 `P5-2 DONE` / `P5-2 BLOCKED` + ≤120 字摘要。

## 通用硬规则
- 已有未提交改动原样保留；禁止 `git checkout -- .`、`git reset`、`git clean`、`git add -A`。
- 不改玩法机制/数值/剧情/存档；不改既有节点名/角色名；不新增代码几何；不生成 release 包；不 commit / push；不启动其它 Agent。
- 路线/站位语义不明或审计无法清零：标 `P5-2 BLOCKED` 停下等验收方。
