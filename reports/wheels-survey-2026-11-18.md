# 可复用轮子调研报告（2026-11-18）

> 性质：技术调研报告（非立项文档）。为 P7 批 3（3a~3f）与工程外围补件提供候拍板参考；
> 引入任何第三方**运行时库**属架构决策，须走拍板流程后再动生产代码（纪律：只搬语义不改设计）。
> 调研口径：代码轮子仅收 **C# 兼容**（GDScript-only 一律排除，除非有官方 C# 支持）；美术仅 **CC0 优先**（CC-BY 需登记署名）。
> 核实方法：GitHub API（license / 主语言 / pushed_at / star / archived）+ raw README + 官方文档逐项核实；
> 所有 star 数与推送时间均为 2026-11-18 当日快照，推断或未核实处已在 §5 标注。

## 0. 结论速览

| 方向 | 结论 |
| --- | --- |
| 剧情（3a/3c） | 对话运行时唯一值得采纳：**Dialogue Manager 4**（限运行时层）；任务系统 **DotnetQuestSystem** 读源码搬语义/贴合可引。关系三数值、线索五通道、钩子调度：**生态无合格 C# 轮子，自研正确** |
| NPC AI（3b） | **无需引入任何轮子**：Path3D/PathFollow3D + NavigationServer3D 原生 RVO 避让 + 自研 Resource 出勤表已覆盖；LimboAI/Beehave 官方均不可直接 C# 使用，只搬语义 |
| 美术（3f） | 车辆×7 首选 **Kenney Car Kit**（CC0）；窄巷 **Kenney City Kit Roads + Quaternius 单件**（poly.pizza 逐件 CC0）；电池 Quaternius Battery；宣传栏/单杠**程序化**（无 CC0 成品） |
| 工程外围 | **四件套**（全部 MIT、不碰运行时语义）：setup-godot（CI）、gdUnit4Net（集成测试，官方支持 Godot 4.7 mono + .NET 10）、GodotNodeInterfaces（节点 mock）、Cat-Lips SourceGenerators（NodePath 强类型） |

与判据体系的冲突点（若采纳剧情轮子须先解决）：本仓对话是 ContentDrafts.cs 程序化构造 + 逐句计数对账，
Dialogue Manager / Yarn 均为外部 DSL 文本流——须由 ContentDrafts 生成 DSL 文本、单测做计数对账，等于多养一个 DSL 桥。

---

## 1. 批 3 剧情系统（3a 关系+钩子 / 3c 线索）

### 1.1 候选（按推荐度）

1. **Dialogue Manager 4** — <https://github.com/nathanhoad/godot_dialogue_manager>
   MIT；GDScript 504KB + C# 100KB（官方 C# API 文档 `docs/CSharp.md`）；要求 Godot 4.6+；
   pushed 2026-11-16，release v4.2.0（2026-10-30），3,987★。
   C# 证据：`using DialogueManagerRuntime;`、`DialogueManager.ShowDialogueBaloon(...)`、
   `await DialogueManager.GetNextDialogueLine(...)`；支持 C# 状态类注入对话条件与突变。
   契合度：生态里唯一「活跃维护 + 官方文档化 C# API」的对话运行时。模型是 `.dialogue` 文本脚本 + stateless
   运行时 + 状态注入。**建议只采运行时层**（逐句 await 推进 + extraGameStates 注入），由 ContentDrafts.cs
   生成 `.dialogue` 文本、单测逐句计数对账；不引入其编辑器工作流。
2. **YarnSpinner-Godot** — <https://github.com/YarnSpinnerTool/YarnSpinner-Godot>
   MIT；98.6% 纯 C#；官方 YarnSpinnerTool org；README 明说 Godot 4.x (C#)；v0.3.23（2026-10-06）样例
   已对齐 Godot 4.7.2；pushed 2026-10-22，218★。编译器是 NuGet 纯 .NET 库（判据技术上可对账）。
   ⚠️ README 自述 WIP、无官方支持；`.yarn` 工作流与现有架构冲突比 Dialogue Manager 更大。二选一备选。
3. **DotnetQuestSystem** — <https://github.com/TRUINGLol/DotnetQuestSystem>
   MIT；100% C#；Godot addon 目录 + NuGet `DotNetQuestSystem.Core` 双路径；API 用 Xunit 测试（与判据纪律同路）；
   收录 awesome-godot；22★，pushed 2025-11-25（约一年内）。
   契合度：「收集进度 → 结局门控」与 quest 状态机（目标/进度/完成事件/依赖门控）同构——先读源码搬语义，
   抽象贴合可直接 NuGet 引入。
4. **godot-ink** — <https://github.com/paulloz/godot-ink>
   MIT；96.4% C# 包装官方 ink-engine-runtime（NuGet）；追到 Godot 4.4.1，**4.7.2 未核实**；
   release 停在 2024-02，维护降速，792★。不建议现在引入；未来走叙事 DSL 路线时为首选 ink 方案。
5. **Arcweave Godot Plugin** — <https://github.com/arcweave/arcweave-godot-plugin>
   MIT；C#；pushed 2026-10-26；绑定商业 SaaS（剧情数据存第三方云，免费档受限）。不引入。
6. **DialogueNodesForCSharp** — <https://github.com/germanbv/DialogueNodesForCSharp>
   MIT；C# fork（原版 nagidev/DialogueNodes）；pushed 2024-03 停滞近两年、0 fork；图编辑器工作流与
   ContentDrafts 架构最冲突。不推荐。

### 1.2 已核实排除项

| 项目 | 核实结果 | 排除理由 |
| --- | --- | --- |
| Dialogic 2（dialogic-godot/dialogic） | 6,180★，pushed 2026-11-07；languages API：**0 字节 C#** | GDScript-only（硬约束）；timeline/character/event 模型可只读参考 |
| TheWalruzz/godot-questify | MIT，GDScript，257★ | GDScript-only；图编辑器任务语义可参考 |
| shomykohai/quest-system | MIT，GDScript，476★ | GDScript-only；Resource 定义任务语义可参考 |
| AnidemDex/Godot-EventSystem | GDScript，已 ARCHIVED（2023-03） | 停更 + GDScript-only |
| bisterix-studio/parley | 主语言 GDScript，84★ | C# 支持无证据 |
| Asset Library「Dialogue Trees C#」（Ardot） | GitHub 无公开仓库 | 源码不可寻 + 停滞近两年 |

Asset Library 专项核查：Godot 4.7 filter 下对话类 30 条仅 1 条标题含 C#（即上表末行）；任务类 14 条仅
DotnetQuestSystem 含 .NET 字样。**C# 剧情类插件生态基本空白。**

### 1.3 自研区结论（3a/3c 三块核心）

- **关系系统**（Trust/Confidence/Suspicion 0-100 + 5 档阶段 + 门控解锁）：未发现任何 star > 10 的成熟
  C# 关系数值轮子。**自研正确**——三数值 + 档位本质是纯数据/谓词逻辑，正是 dotnet test 判据最擅长部分。
- **线索系统**（五通道 + 真假甄别 + 门控）：Godot 生态无知名 evidence/clue addon；与任务进度门控同构，
  可参考 DotnetQuestSystem 的目标/进度状态机语义。
- **日常钩子事件调度**（6 NPC × 2~3 事件）：找到的 C# 轮子只有 TimerManager 类延时工具（解决「定时」
  而非「触发条件调度」）。触发条件谓词 + 自研 EventBus 即可覆盖，自研成本低于引入成本。

---

## 2. NPC AI 与种群调度（3b）

### 2.1 前置结论

1. 没有「必装」的行为树/群体调度轮子：完全满足「纯 C# + Godot 4 + MIT + 活跃」的 BT 候选有 4 个，
   全部小体量（6~35★）；对「站位 + 环形走 + 三表现」的行为复杂度，引入行为树属重武器。
2. 最成熟的 LimboAI 与 Beehave 均无法在 stock Godot 4.7.2 mono 下直接用 C#（见 2.2 证据），只可搬语义。
3. 寻路与避让：**引擎内置已覆盖**（官方文档 `navigation_introduction_3d` 核实）：NavigationServer3D 原生
   RVO 避让（agents/obstacles 机制；NavigationObstacle3D 只影响避让速度不改寻路路径）；
   NavigationAgent3D 封装寻路 + 避让。
4. NPC 日程/出勤调度：官方 Asset Library 与 GitHub 均无成熟 C# 调度库；社区常规即自研 Resource 型日程表
   ——与已迁移的 CampusPopulationDirector 方向一致。

### 2.2 候选（按推荐度）

1. **GroveGames BehaviourTree** — <https://github.com/grovegs/BehaviourTree>（NuGet：GroveGames.BehaviourTree）
   MIT；纯 C#；35★；pushed 2026-11-10（活跃）。README 有独立 Godot Integration 章节（`GodotBehaviourTree`
   继承 `Godot.Node` + 编辑器 Debugger 面板）；fluent API、强类型 `BlackboardKey<T>` 无装箱。
   **4.7 兼容未实测**（纯 C# 理论 4.x 通用）。唯一「拿来即用」的 C# 行为树，未来复杂自主 NPC 时再评估，现在留档。
2. **TakobiAI** — <https://github.com/AhmedGD1/takobi_ai>
   MIT；纯 C#；12★；pushed 2026-10-22；v2.0.0。内置 HSM、实时调试器、零分配 tick；依赖 Godot 编辑器内部
   API（EditorDebuggerPlugin），跨小版本脆弱。备查。
3. **LimboAI** — <https://github.com/limbonaut/limboai>（已从 limbic-system 迁移，GitHub 自动重定向）
   MIT；C++；3,132★；pushed 2026-10-30（非常活跃）；v1.8.x GDExtension = Godot 4.6+，Module 版 = Godot 4.7。
   **关键证据**（官方文档 C# 页原话）：C# 仅经由模块版 + 本地 NuGet 包可用；
   「Regarding GDExtension, I can only confirm success with the module version and C#… I haven't had any luck
   with the GDExtension version yet」——GDExtension + C# 官方未确认；未发现任何 .NET 版 GDExtension 构建产物。
   结论：直接采纳排除（C# 路线要自编译引擎 + 模板，与 stable mono 工程纪律冲突）；**只搬语义**：
   composite/decorator/condition 节点分类、Blackboard、BTState（BT 嵌 HSM）分层。
4. **Beehave** — <https://github.com/bitbrain/beehave>
   MIT；GDScript-only（API 核实）；3,328★；v2.9.x release 明确兼容 Godot 4.7。
   语义参考：每 NPC 一棵树 + `active_behavior` 概念、性能预算文档。代码不可用。
5. **GDQuest godot-steering-ai-framework** 及 C# 移植 — 均 Godot 3 时代
   （GDScript 版 1,600★，pushed 2024-09 无 Godot 4 移植；C# 移植 xhr-git 已核实 `config_version=4` = Godot 3.x）。
   seek/arrive/flee 概念可映射「疏离三表现」的回避移动，但手写只需十几行向量数学，不值得移植。
6. 备查：CpazR/fluent_behaviour_tree（C#，10★，自述 proof of concept）、Ghogm4/starlight-behavior-tree
   （C#，6★，文档极简）。

### 2.3 3b 四件事的落地口径（不引轮子）

| 需求 | 口径 |
| --- | --- |
| 方阵 12 环形站位 | `Path3D`/`PathFollow3D`（`progress`/`h_offset` 排布） |
| 4 路线日常人流 | `Path3D` + `loop` 循环巡逻 |
| 人流避让 | `NavigationAgent3D.avoidance_enabled`（引擎原生 RVO） |
| 出勤率表（时段逐档） | 自研 Godot `Resource`（.tres）「时段档→出勤率/路线」+ CampusPopulationDirector |

「疏离三表现」（视而不见/停顿/回避）是观感层：不转向/停帧/反向小位移，手写状态机 + 向量数学即可，无需库。

---

## 3. 美术资产（3f）

### 3.1 通用事实

- Godot 4.7.2 格式：glTF/GLB 原生首选；FBX 自 4.3 起 ufbx 原生导入；OBJ 可导入；`.blend` 需本机 Blender，避免优先用。
- Kenney 3D 包按社区与包内容为 OBJ/FBX/glTF 三套目录 + PNG 贴图（Car Kit、Blocky Characters 逐项确认；其余未逐包核实）。
- **Quaternius 许可陷阱**：官网总 license 页现为自定义 QAL v1.0（宽松但禁止单独转售/再分发资产），而各老包页
  （Cars、Public Transport、Furniture、Downtown City MegaKit）仍明标 CC0。落库以**包内 LICENSE 文件**为准；
  对 CC0 硬口径最稳的路径是走 **poly.pizza 的 Quaternius 上传**（逐件明确标 Public Domain (CC0)，本次抽查 6 件均 CC0）。
- Poly by Google 再托管件 license 混杂（多为 CC-BY 3.0），须逐页核对。

### 3.2 整包推荐（按贴合度）

| # | 包 | License | 覆盖 3f | 风格协调 |
| --- | --- | --- | --- | --- |
| 1 | [Kenney Car Kit](https://kenney.nl/assets/car-kit)（v3.1，45 文件） | CC0（页面明示） | **车辆×7**：40+ 方块风轿车/货车/厢车/卡丁挑 7 辆 | ★★★★★ 与 Blocky 同作者同风格 |
| 2 | [Kenney City Kit (Roads)](https://kenney.nl/assets/city-kit-roads)（v2.2，90 文件） | CC0 | **窄巷**：更新日志确认含 dumpster；道路/路牌可做校门口 | ★★★★★ |
| 3 | [Kenney Furniture Kit](https://kenney.nl/assets/furniture-kit)（v1.0，140 文件） | CC0 | 3f 不直接需要；宿舍室内后续可用 | ★★★★☆ |
| 4 | [Quaternius Cars Pack](https://quaternius.com/packs/cars.html)（8 模型） | CC0（包页链接 deed） | 车辆备选（FBX/OBJ/Blend，无 GLB） | ★★★☆☆ 光滑低模 |
| 5 | [Quaternius Public Transport](https://quaternius.com/packs/publictransport.html)（12 车） | CC0 | 含 school bus 校车 | ★★★☆☆ |
| 6 | [Quaternius Downtown City MegaKit](https://quaternius.com/packs/downtowncitymegakit.html)（315 模型，2026-05 新包） | 页面标 CC0；⚠️ 以包内 LICENSE 为准（存疑） | 街景大批量（垃圾桶/路牌未核实） | ★★★☆☆ |
| 7 | [Kenney Mini Skate](https://kenney.nl/assets/mini-skate)（v2.0，40 文件） | CC0 | 体育器材边缘补充（滑板场小品） | ★★★★★ |

已核实补充：Kenney 无 3D 篮球/球架包（Sports Pack 为 2D）；City Kit (Industrial) 为厂房，贴合度低。

### 3.3 单件推荐（poly.pizza 逐页核实 license）

| # | 模型 | License | 覆盖 |
| --- | --- | --- | --- |
| 1 | [Dumpster — Quaternius](https://poly.pizza/m/PKsbolkZSr) | CC0 | 窄巷大型垃圾箱（FBX/glTF） |
| 2 | [Trashcan 大/中/小三件](https://poly.pizza/m/eYNKnGlhon) / [中](https://poly.pizza/m/XSwahu252t) / [小](https://poly.pizza/m/i7HDuYDLkx) — Quaternius | CC0 | 窄巷立式垃圾桶三尺寸 |
| 3 | [Battery — Quaternius](https://poly.pizza/m/MYa3uWdwPU)（[变体](https://poly.pizza/m/OOvs45iGQg)） | CC0 | **墙外窄道可拾取电池，一件到位** |
| 4 | [Sign — Quaternius](https://poly.pizza/m/Kg1kxfrItG) | CC0 | 宣传栏立牌基底 |
| 5 | [Crate — Kay Lousberg](https://poly.pizza/m/yCBoU0iyOk) | CC0 | 窄巷铁箱/木箱堆（KayKit 方正风较搭） |
| 6 | [Car Hatchback — Kay Lousberg](https://poly.pizza/m/BG0KAhmGDt) | CC0 | 车辆补充车种 |
| 7 | [Basket ball and hoop — Armory_3D](https://poly.pizza/m/i3LLacyQP4) | CC0 | 篮球架唯一 CC0 成品；**是场景构成还是独立球架未核实，需下载确认** |
| 8 | [Bulletin board — jeremy](https://poly.pizza/m/9x50CBKNzPq)（Google Poly 遗产） | **CC-BY 3.0（需署名）** | 最字面意义的公告板 |

备选（已核实 license）：Trash Bags（CC0，/m/eitNk4I4R1）、Debris Pile / Debris Papers（CC0，窄巷碎屑）、
Shipping Container / Trash Container Open（CC0，墙外窄道铁箱）、Monkeybars（**CC-BY**，/m/a1zyPAuesMV，近似单杠）、
Blank Billboard（**CC-BY**，/m/1E0d2B7bC8e）。

其他站点结论：OpenGameArt 无 CC0 篮球架/单杠 3D 件（[Park Props Lowpoly](https://opengameart.org/content/park-props-lowpoly)
为 CC0+CC-BY 双许可，FBX，2015，可备选）；Sketchfab 可下载篮球架几乎全为 CC-BY（体素风 Voxel-basketball Hoop 最搭但需署名），
CC0 low poly car 前 24 条均无 CC0。Sketchfab 只作 CC-BY 备胎。

### 3.4 3f 需求逐项结论

| 需求 | 首选 | 备选 | 说明 |
| --- | --- | --- | --- |
| 车辆×7 | Kenney Car Kit（CC0，glTF） | Quaternius Cars / poly.pizza 单件 | 唯一同作者同风格来源，40+ 车挑 7 换色即可 |
| 宣传栏 | 程序化构建（框体+板面，与全程序化方针一致）+ Sign（CC0）点缀 | jeremy Bulletin board（CC-BY 需标注） | 无现成 CC0 校园公告栏成品 |
| 体育器材 | 篮球架：Armory_3D 件（CC0，需下载验证）；单杠：程序化拼装 | Sketchfab（全 CC-BY）；Mini Skate 小品 | **本次调研最大缺口**，CC0 成品近乎空白，程序化是唯一全 CC0 路线 |
| 窄巷道具 | City Kit Roads 的 dumpster + Quaternius Trashcan 三件套 | Trash Bags / Debris（CC0）；KayKit Dumpster+Crate | 覆盖最全、全部 CC0 |
| 墙外电池 | Quaternius Battery ×2 变体（CC0，GLB） | — | 一件到位 |

落地建议：整包统一走 Kenney（CC0+glTF，风格零冲突）；Quaternius 单件一律从 poly.pizza 取；任何 CC-BY 件
入库时在 credits/`LICENSE` 登记（jeremy、Jarlan Perez、sirkitree、Sketchfab 各件）。风格协调红线：Kenney Blocky
为方块低模风，光滑低模（Quaternius/Kay）仅作车种/杂物补充，主体件优先 Kenney。

---

## 4. 通用工程轮子（外围补件，不动自研核心）

### 4.1 候选总览（按推荐度）

| # | 名称 | 组 | License | 语言 | ★ | 最近维护 | 结论 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | chickensoft-games/setup-godot | CI/构建 | MIT | TS | 188 | 2026-11-10 | 值得采纳 |
| 2 | godot-gdunit-labs/gdUnit4Net | 测试 | MIT | C# | 199 | 2026-11-15 | 值得采纳 |
| 3 | chickensoft-games/GodotNodeInterfaces | 测试 | MIT | C# | 42 | 2026-11-12 | 值得采纳 |
| 4 | Cat-Lips/GodotSharp.SourceGenerators | 代码生成 | MIT | C# | 321 | 2026-09-16 | 值得采纳 |
| 5 | chickensoft-games/GodotTestDriver | 测试 | MIT | C# | 63 | 2026-11-11 | 可选（与#2 二选一） |
| 6 | chickensoft-games/AutoInject | 代码生成 | MIT | C# | 244 | 2026-11-16 | 可选（新代码试点） |
| 7 | Cysharp/ZLogger | 运行时 | MIT | C# | 1,790 | 2026-11-11 | 可选（诊断日志） |
| 8 | chickensoft-games/LogicBlocks | 运行时 | MIT | C# | 320 | 2026-11-16 | 可选（按需） |
| 9 | abarichello/godot-ci | CI/构建 | MIT | Dockerfile | 1,159 | 2026-10-20 | 备选（自动出包） |
| 10 | firebelley/godot-export | CI/构建 | MIT | TS | 655 | 2026-05-28 | 备选（自动出包） |

### 4.2 CI/构建

- **setup-godot**（<https://github.com/chickensoft-games/setup-godot>）：仅支持 Godot 4.x；版本输入可直接指定
  `4.7.2`（规则上可指定，README 未逐字列出，见 §5）；C# 默认开启，官方用例即
  `godot --headless --build-solutions --quit`；支持 global.json 固定 SDK、缓存、导出模板、跨三平台 runner。
  契合度：runner 装好 4.7.2 mono 后，现有 `godot --headless` + stdout 判据自检可**原样上 GitHub Actions**，
  改动成本最低。.NET 10 SDK 配官方 `actions/setup-dotnet`（chickensoft-games/setup-dotnet 已 404，核实过）。
- godot-ci（tag `4.7.2-stable` 与项目引擎一致；镜像内 .NET SDK 版本未核实）/ firebelley/godot-export
  （明说支持 Mono 构建）：需要自动出包时再评估，二选一。注意 Godot 4 C# 不支持 Web 导出。

### 4.3 测试

- **gdUnit4Net**（<https://github.com/godot-gdunit-labs/gdUnit4Net>，原 MikeSchulze/gdUnit4Net 已迁组织）：
  MIT；199★；pushed 2026-11-15。README 明言 master 版基于 **Godot v4.7.stable.mono.official**；官方支持表
  master（api v5.1.0-rc7 + adapter v3.2.0 + analyzers v1.1.0）→ **.NET 8 / .NET 10**。完全兼容 VSTest
  （`dotnet test` / VS / Rider 直接跑）+ SceneRunner（模拟输入跑引擎内集成测试）+ 参数化测试。
  契合度：与现有 538 个纯 C# `dotnet test` **同构而非另起炉灶**；可把 stdout 字符串判据的结构化自检升级为
  SceneRunner 断言，存量测试无需迁移。配套 gdUnit4-action（63★，pushed 2026-11-17）支持 Godot 4.x + C#，
  但其 `dotnet-version` 文档只列 net7/net8，**net10 需实测**。
- **GodotNodeInterfaces**（v3.0.47）：接口与适配器**构建期按项目引用的 GodotSharp API 版本生成** → 天然跟随
  4.7.2。解决节点类无接口、无法 mock 的痛点；`FakeNodes` 假节点树让节点脚本逻辑进纯 C# 测试（v3 起
  `RuntimeContext.IsTesting = true`）。低成本高收益，零运行时侵入。
- GodotTestDriver：模拟点击/按键、内置节点 Driver、Fixture 自动建/销场景；**不是测试执行器**（需配 GoDotTest）。
  与 gdUnit4Net SceneRunner 功能重叠，二选一。
- GoDotTest：Chickensoft 路线的执行器；与现有 `dotnet test` 和 gdUnit4Net 均重叠，不同引两套。

### 4.4 运行时工具（均按需）

- **ZLogger**（v2.6.2，1,790★）：支持 ".NET 8 or above"（.NET 10 落在范围内）；零分配 UTF8、源生成器、
  RollingFile/AsyncBatching。引擎无关，接 Godot 控制台需自定义 provider（未核实现成 Godot provider）。
  与审计框架不冲突（诊断日志 ≠ 审计流水）；GD.Print 封装够用则不必引。
- **LogicBlocks**（v6.2.3，320★）：纯 C# 无 Godot 依赖、可序列化层级状态机、AOT 友好。与自研 EventBus
  不重叠但概念叠加；仅当 NPC 行为/游戏流程复杂到需要层级 statechart 才值得引，否则徒增第三套状态语义。
- godot_debug_draw_3d（1,084★）：GDExtension/C++，license GitHub 识别 NOASSERTION，C# 绑定细节未核实。
  热门调试覆盖层 godot-debug-menu（673★）/ monitor_overlay（236★）均 GDScript——违反硬约束，
  仅可参考 FPS/frametime 图表思路自研 DebugOverlay（C# 侧无成熟现成轮子，已核实）。

### 4.5 代码生成/分析器

- **Cat-Lips GodotSharp.SourceGenerators**（v2.7.0，321★）：版本策略 2.x 支持 Godot 3 & 4；个别默认值特性
  建议 LangVersion 14（.NET 10 即 C# 14，满足）。功能：NodePath 强类型、SceneTree（.tscn→C# 类）、
  ResourceTree、SignalReceived、ExportVars、AudioBus、LayerNames、Autoload 等。
  契合度：直击「NodePath 字符串散落 238 个 src 文件」与「场景结构不可重构」两类痛点；编译期生成零运行时
  开销，按需逐类启用。
- AutoInject（v2.14.22，244★）：反射-free DI、`[Node]` 自动绑定、`[Dependency]` 下发，现代 GodotOnReady
  替代；基于 Introspection 源生成器（不再依赖已归档的 SuperNodes）。要求节点脚本采用其范式——对存量
  238 文件是侵入式改造，**仅新代码或小范围试点**。
- 官方 Godot.SourceGenerators（Godot.NET.Sdk 自带）已提供内置 C# 诊断规则（缺 partial、非法导出成员等），
  项目已在用，无需额外引入。

### 4.6 核实过但明确不建议引入

| 仓库 | 核实事实 | 结论 |
| --- | --- | --- |
| chickensoft-games/SuperNodes | MIT, C#, 59★, **archived**（2024-04） | 已归档，被 Introspection/AutoInject 取代 |
| 31/GodotOnReady | 122★，最后 push 2023-03；README 自述仅 Godot 3.x Mono | 不满足 Godot 4 硬约束 |
| godot-debug-menu / monitor_overlay | MIT，GDScript | 违反 C# 硬约束，仅参考思路 |
| chickensoft-games/Serialization（73★）/ SaveFileBuilder（30★） | MIT, C#, pushed 2026-11-16 | 与自研存档**直接重叠**；只可参考 ISaveable/IO provider/压缩分层设计 |
| MessagePack-CSharp（6,814★）/ MemoryPack（4,785★） | C#, 活跃 | 同上；仅当存档遇性能/体积瓶颈作底层替换参考 |
| chickensoft-games/GoDotLog | archived（2025-02） | 日志选 ZLogger |

自研五件套（EventBus、TimeRules、GeometryKit、存档、审计）在 C# 生态没有「直接可替换」的轮子——
工程外围调研结论是**补件（CI/测试/代码生成），不动自研核心**。

---

## 5. 未核实项清单（汇总）

| 项 | 未核实内容 |
| --- | --- |
| setup-godot | 对 4.7.2 的逐字支持（仅按版本规则推断） |
| godot-ci | 镜像内 .NET SDK 版本是否 .NET 10 |
| gdUnit4-action | `dotnet-version` 对 net10 的支持（文档只列 net7/net8） |
| GodotTestDriver | README 的 Godot 4 逐字标注（按生态定位推断） |
| godot-ink | 对 Godot 4.7.2 的实际适配（追到 4.4.1） |
| DotnetQuestSystem | 在 4.7 的实测（纯 dotnet 库层面风险低） |
| grovegs/BehaviourTree、takobi_ai | Godot 4.7 兼容均未实测 |
| godot_debug_draw_3d | C# 绑定细节与 license 分类（NOASSERTION） |
| Quaternius Downtown City MegaKit | 包内 LICENSE 是 CC0 还是 QAL v1.0 |
| Armory_3D 篮球架件 | 是场景构成还是独立球架，需下载确认 |
| Kenney 非逐包核实项 | City Kit Roads / Furniture Kit / Mini Skate 的格式目录组合（按 Kenney 标准推断） |
| Parley | C# 支持传闻（README 无证据） |
| Township for Godot 4（itch.io） | license 与语言未核实，仅参考其「时段→地点→动作表」数据结构 |

## 6. 候拍板参考（若采纳，走既有拍板流程）

1. 工程外围四件套（setup-godot / gdUnit4Net / GodotNodeInterfaces / Cat-Lips 生成器）——不碰运行时语义，建议优先评估。
2. Dialogue Manager 4 运行时层 + ContentDrafts 生成 `.dialogue` 桥——牵动对话表示与计数判据，须先定桥接口径。
3. DotnetQuestSystem——先读源码出搬语义/引包二选一的结论。
4. Kenney Car Kit / City Kit Roads 入库——沿用 P7-1 放行口径（CC0、只读复制、逐文件哈希判据）。
5. 其余（Yarn/ink/BT 类/ZLogger/LogicBlocks/AutoInject）——留档，触发条件出现再评估。

### 6.1 落地校准（2026-11-18 动工执行记录）

- **已采纳**：四件套 1/4 `setup-godot`（`.github/workflows/ci.yml`，治理 §20 对齐候拍板后启用）、
  2/4 `gdUnit4Net` v5.1.0-rc7（`tests/Integration/` 第三轨，官方 Example.MultiProject 独立
  Godot 测试工程布局，3 个链路冒烟 3/3 过；版本三件锁死 csproj，升 stable 候上游发版）。
- **未采纳（有据撤销）**：3/4 GodotNodeInterfaces、4/4 Cat-Lips SourceGenerators——
  调研时「NodePath 字符串散落 238 个文件 / 手写 fake 痛点」的前提与实况不符：全仓非测试代码
  仅 7 个 GetNode 调用点（CampusSpike×2 / FirstPersonController×1 / HudCanvasBuilder×3 /
  PickupBatteryNode×1），UI 走「建造器 + Bind() 注入」，28 个测试文件全为纯逻辑（引擎外碰
  Node 子类即 Fatal 的定式已在 TimeDisplayRulesTests 头注钉死），Main.tscn 仅 5 行薄根——
  两包**无消费方**，按依赖口径（计划内依赖须有计划内消费方）不引入。
- 复评触发条件：未来出现节点脚本 mock 测试需求（配引擎内单测）或 NodePath 字符串量级增长时再评估。
- 本轮收口口径：改动面复跑绿 + 既有判据零退化（failures/警告计数不新增）；工程外围不触碰
  运行时语义，不触发 Play 门槛。
- **基线新发现（调研时未覆盖，2026-11-18 诊断，候拍板）**：HEAD 自检 `P1A_FAIL failures=1`
  （P2 六名命名 NPC「贴地 ≤0.05m」断言时序敏感——原地 NPC 播 walk 动画，抬腿相位模型底面
  +0.18m 超容差；探针实测 frame5 底面 −0.0012 / frame300 +0.1786，walk 循环所致）。
  收口记录 §二十三-3 声称 HEAD `cbc1c3d` 复跑全绿，但其时间距该提交仅 58 秒，装不下完整四条
  基线——读数疑为末次编辑前所跑。修复候选：①语义修复——单点路径（原地）NPC 行为态应落
  idle 而非 Walk（批 3b 接缝核对）；②判据修复——断言前停播动画测 rest 姿态。
  另：Rebuild 基线 1 条既有 CS0219（P1aSelfTest.cs:3200 未用 const plazaScale）。

## 7. 来源

- 剧情：[nathanhoad/godot_dialogue_manager](https://github.com/nathanhoad/godot_dialogue_manager)（[C# 文档](https://github.com/nathanhoad/godot_dialogue_manager/blob/main/docs/CSharp.md)）· [YarnSpinnerTool/YarnSpinner-Godot](https://github.com/YarnSpinnerTool/YarnSpinner-Godot) · [TRUINGLol/DotnetQuestSystem](https://github.com/TRUINGLol/DotnetQuestSystem) · [paulloz/godot-ink](https://github.com/paulloz/godot-ink) · [arcweave 插件](https://github.com/arcweave/arcweave-godot-plugin) · [germanbv/DialogueNodesForCSharp](https://github.com/germanbv/DialogueNodesForCSharp) · [dialogic-godot/dialogic](https://github.com/dialogic-godot/dialogic)（[C# 集成讨论 #2157](https://github.com/dialogic-godot/dialogic/discussions/2157)）· [Questify](https://github.com/TheWalruzz/godot-questify) · [shomykohai/quest-system](https://github.com/shomykohai/quest-system) · [Godot-EventSystem](https://github.com/AnidemDex/Godot-EventSystem) · [parley](https://github.com/bisterix-studio/parley) · [Asset Library（对话 filter）](https://godotengine.org/asset-library/asset?filter=dialogue&godot_version=4.7) / [（任务 filter）](https://godotengine.org/asset-library/asset?filter=quest&godot_version=4.7)
- NPC AI：[limbonaut/limboai](https://github.com/limbonaut/limboai)（[C# 文档](https://limboai.readthedocs.io/en/stable/getting-started/c-sharp.html)）· [bitbrain/beehave](https://github.com/bitbrain/beehave) · [grovegs/BehaviourTree](https://github.com/grovegs/BehaviourTree) · [AhmedGD1/takobi_ai](https://github.com/AhmedGD1/takobi_ai) · [CpazR/fluent_behaviour_tree](https://github.com/CpazR/fluent_behaviour_tree) · [Ghogm4/starlight-behavior-tree](https://github.com/Ghogm4/starlight-behavior-tree) · [GDQuest steering](https://github.com/GDQuest/godot-steering-ai-framework) · [C# steering 移植](https://github.com/xhr-git/godot-steering-ai-framework-CSharp-with-Demo) · [Godot 导航避让文档](https://docs.godotengine.org/en/stable/tutorials/navigation/navigation_introduction_3d.html) · [Godot 论坛 NPC 日程讨论](https://forum.godotengine.org/t/best-way-to-implement-an-npc-schedule/16902)
- 美术：[Kenney](https://kenney.nl/assets)（[Car Kit](https://kenney.nl/assets/car-kit) / [City Kit Roads](https://kenney.nl/assets/city-kit-roads) / [Furniture Kit](https://kenney.nl/assets/furniture-kit) / [Mini Skate](https://kenney.nl/assets/mini-skate) / [Blocky Characters](https://kenney.nl/assets/blocky-characters)）· [Quaternius](https://quaternius.com)（[license](https://quaternius.com/license.html)）· [poly.pizza](https://poly.pizza) 各模型页（见 §3.3 链接）· [OpenGameArt: Park Props Lowpoly](https://opengameart.org/content/park-props-lowpoly) · Sketchfab v3 API（逐条 license 核验）
- 工程：[chickensoft-games/setup-godot](https://github.com/chickensoft-games/setup-godot) · [godot-gdunit-labs/gdUnit4Net](https://github.com/godot-gdunit-labs/gdUnit4Net) · [gdUnit4-action](https://github.com/MikeSchulze/gdUnit4-action) · [chickensoft-games/GodotNodeInterfaces](https://github.com/chickensoft-games/GodotNodeInterfaces) · [chickensoft-games/GodotTestDriver](https://github.com/chickensoft-games/GodotTestDriver) · [GoDotTest (NuGet)](https://www.nuget.org/packages/Chickensoft.GoDotTest) · [chickensoft-games/AutoInject](https://github.com/chickensoft-games/AutoInject) · [chickensoft-games/LogicBlocks](https://github.com/chickensoft-games/LogicBlocks) · [Cysharp/ZLogger](https://github.com/Cysharp/ZLogger) · [Cat-Lips/GodotSharp.SourceGenerators](https://github.com/Cat-Lips/GodotSharp.SourceGenerators) · [abarichello/godot-ci](https://github.com/abarichello/godot-ci) · [firebelley/godot-export](https://github.com/firebelley/godot-export) · [Godot C# 诊断官方文档](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/diagnostics/index.html) · [Godot.SourceGenerators (NuGet)](https://www.nuget.org/packages/Godot.SourceGenerators)
