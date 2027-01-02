# 剧情对话桥设计：Dialogue Manager 4 运行时层接入（2026-11-19，候拍板）

> **状态注记（2027-01-02 补）**：本文 §6 候拍板项 Q1–Q5 未走正式拍板记录，但落地事实如下
> （已按代码与资产现状核对）——**Q1/Q4 已落地**（spike 通过：`src/Core/DialogueBridgeGenerator.cs`
> 生成器单测 + `assets/dialogue/bridge_smoke.dialogue` 快照对账 + gdUnit4Net 第三轨 4/4，见 §8）；
> **Q3 已采纳**（.dialogue 产物入库，沿 AUD-255 口径）；**Q2 未引入**（§8-c：DM v4.2 C# 静态门面
> 不可达，YAGNI，候条件内容接线时再评）；**Q5 未迁移**（Legacy 6+12 段走原 DialogueSystem）。
> **游戏链接线未启用**：截至 2027-01-02 游戏链仍无 DM 对话（ContentDrafts 单一真源不变），
> §4-② 的 P1a DM 解析 probe 仍未计入。本文状态＝**已 spike 落地、候游戏链接线**；
> 后续接入（3e 条件内容/新分支）时先补拍板记录再动生产代码。

> 性质：设计文档（只立方案与候拍板项，**未拍板不动一行生产代码**——D9/批 3 先例）。
> 依据：[wheels-survey](wheels-survey-2026-11-18.md) §6 候拍板第 2 项；用户 2026-11-19
> 拍板「下一动工方向 = 剧情对话桥设计（先出桥接口径设计文档）」。
> 选型结论沿用调研报告 §1：Dialogue Manager 4（MIT，GDScript+C# 官方 API，要求 Godot 4.6+，
> pushed 2026-11-16，3,987★）为唯一「活跃维护 + 官方文档化 C# API」选项；YarnSpinner-Godot
> 为 fallback（官方 C# 但 WIP 无支持承诺）。

## 0. 结论速览

- **只采 DM 的运行时层**（逐句 await 推进 + 状态注入），**不引入其编辑器工作流**（.dialogue 手写）。
- **ContentDrafts 仍是唯一对话真源**：既有「C# 程序化构造 + 逐句计数判据」总架构不动；
  桥 = 一台纯 C# 生成器，把 DialogueScript 编译成 .dialogue 文本供 DM 解析。
- **双路径并存**：既有 6 条默认对话 + 12 段钩子/深交段继续走现有 DialogueSystem（零迁移）；
  新剧情内容（3e 主线候拍板 / 深交段扩展）走 DM 路径，由内容侧标记路由。
- **判据只增不减**：现有全部对话判据原样保留；新增三判据见 §4。
- 估时（agent 派单口径）：spike 0.5 天 + 桥生成器与判据 1 天 + 呈现接线 1 天 + 冒烟收口 0.5 天 ≈ 3 天。

## 1. 为什么需要桥（现状账）

| 现状 | 缺口 |
| --- | --- |
| ContentDrafts.cs 程序化构造对话（逐句计数判据、P8-7 审改流程在批 3 收口） | 无分支选项运行时（深交段选择、主线分支候 3e） |
| DialogueSystem 单线程推进，无变量/数值条件行 | 深交段 Trust≥51 解锁目前靠对话选择器外置（批 3a），主线需要行内条件与 mutation |
| 对话选择器：钩子一次性→深交→默认（CampusSpike 侧） | 主线/E5 的叙事分支、跨段变量无法承载 |

DM 运行时层提供：`.dialogue` 脚本解析、逐句 `await GetNextDialogueLine` 推进、行内条件
`if Trust >= 51`、mutation `$> Trust += 10`、选项分支、C# 状态注入（extraGameStates）。

## 2. 架构与数据流

```text
ContentDrafts.cs（唯一真源，判据锚点）
        │  ①桥生成器 DialogueBridgeGenerator（纯 C#，dotnet test 可判）
        ▼
*.dialogue 文本（运行时资源，生成产物不入库 or 入库候拍板——见 Q3）
        │  ②DM 解析/运行时（GDScript 侧解析器 + C# API）
        ▼
DialogueManagerRuntime（C#）：GetNextDialogueLine 逐句 await / 选项 / mutation
        │  ③状态注入：DialogueStateFacade（静态门面，见 §3-c）
        ▼
现有 DialoguePanel / 选择 UI（呈现层复用，不引 DM 示例 balloon 场景）
```

### 3. 关键设计点

- **a. 生成器输入输出**：输入=现有 DialogueScript/Lines/Choices 模型（ContentDrafts 同源）；
  输出=DM DSL 文本（title/行/选项缩进/条件/mutation）。映射规则逐条钉判据（§4-①）。
- **b. 判据保全**：ContentDrafts 逐句计数对账、P8-7 台词审改逐字一致（D9 流程）全部不动——
  桥只读 ContentDrafts，不反向改写。
- **c. 状态门面**：DM 的 C# 状态注入要求可从 GDScript 侧访问的状态（autoload/静态成员）。
  新增 `DialogueStateFacade`（静态门面：Trust/Confidence/Suspicion 透读 RelationshipSystem、
  当前日/时段透读 GameManager）作为 DM 脚本可见的唯一状态面——**不允许 DM 脚本直接摸
  游戏单例**，门面即边界（审计可对门面成员逐一盘点）。
- **d. 呈现复用**：不用 DM 自带 balloon 示例场景；C# 侧 `GetNextDialogueLine` 逐句取行喂给
  现有 DialoguePanel（BBCode 语法已对齐 TMP→Label 迁移口径，DM markup 子集 spike 核对，见 R4）。
- **e. 路由标记**：DialogueScript 增可选运行时标记（默认 Legacy 路径不变）；DM 路径仅新内容
  显式开启。**零存档变更**：标记为内容常量不进存档（存档三闸门不触发）。

## 4. 判据口径（只增不减）

1. **桥生成器单测**（xUnit 第三轨沿用）：输入代表性 DialogueScript → 输出文本快照/逐规则计数
   （标题数=段数、行数=Lines.Count、条件行数=期望、mutation 与 HookRewards 表逐条一致——
   mutation 单一真源=既有数值奖励表，防双路径数值漂移）。
2. **DM 解析 probe**（P1a/headless 链新增 Check）：DM 运行时装载全部生成的 .dialogue 资源
   零错误——DM 解析器在 GDScript 侧，dotnet test 够不着，解析判据落 headless（本判据只在
   DM 路径启用后计入，属「只增不减」的增量）。
3. **DM 路径冒烟**（gdUnit4Net 第三轨）：SceneRunner 装载含 DM 对话的最小场景，逐句推进+
   条件分支断言（Trust 阈值两侧各一跑）。

## 5. 风险登记

| # | 风险 | 缓解 |
| --- | --- | --- |
| R1 | DM 解析器在 GDScript 侧，纯 C# 测试无法编译期验证 .dialogue | 解析判据落 headless probe（§4-②）；生成器单测锁文本形状降间接风险 |
| R2 | 双对话路径并存期数值奖励漂移 | mutation 从 HookRewards 表推导（单一真源），生成器单测逐条对账 |
| R3 | DM v4.2.0 与 Godot 4.7.2 mono 的实际兼容未实测 | spike 先行（0.5 天）：装载/解析/C# API 三点冒烟，失败则切 Yarn fallback 复评 |
| R4 | 现有 DialoguePanel 的 BBCode 与 DM markup 标签集差异 | spike 内核对；不兼容子集由生成器降级改写（规则入判据） |
| R5 | P8-7 台词审改正在改 ContentDrafts（并行批次） | 桥生成器只依赖 DialogueScript 模型不依赖台词内容；审改落地后桥随模型走，设计本档不含任何台词文本 |
| R6 | 引 DM 后 .dialogue 产物是否入库（审计在盘哈希口径） | 候拍板 Q3：入库（判据沿 AUD-255 口径）vs 运行时生成（不入库）——建议入库（可审计、可 diff） |

## 6. 候拍板项

| # | 项 | 建议 |
| --- | --- | --- |
| Q1 | 立项引入 DM 运行时层（本设计前提；spike 先行验证 R3） | 立项，spike 通过后才进实现 |
| Q2 | DialogueStateFacade 归属（src/Core/ 与 RelationshipSystem 同层） | src/Core/ |
| Q3 | .dialogue 生成产物入库口径 | 入库（沿 AUD-255 哈希判据） |
| Q4 | spike 范围授权（DM 装载/解析/C# API/BBCode 四点，0.5 天） | 授权 |
| Q5 | 既有 6+12 段是否迁移到 DM 路径 | 不迁移（Legacy 常驻，迁移候 3e 立项时按需） |

## 7. 验收口径（沿用）

spike 收口 = headless 冒烟绿 + spike 记录（兼容矩阵原文）入库；实现收口 = §4 三判据全绿 +
既有判据零退化 + 台词计数对账逐字（P8-7 流程不变）+ Play 对照（DM 路径对话可推进、分支可走、
数值奖励到账）。

## 8. 落地校准（2026-11-19 实现日）

- **已落地**：§4-① 生成器单测（R1~R5 逐规则 + `assets/dialogue/bridge_smoke.dialogue` 快照对账，
  xUnit 5 判据）＋ §4-②③ 合并落**第三轨**（gdUnit4Net 引擎内：CreateResourceFromText 解析 +
  GetNextDialogueLine 逐句推进 + responses 分支 + 收束，双轮 4/4）——P1a 解析 probe 候 3e 内容
  进游戏链时再增（本轮游戏链无 DM 对话）。
- **§3-c 门面未引入（YAGNI，有据）**：DM v4.2 `include_classes` 仅解析 **GDScript 全局类清单**
  （`ProjectSettings.get_global_class_list()`），C# 静态类不可达；C# 对象方法 mutation 经
  `ResolveThingMethod` 单帧等待，派发时序不稳定（含一次两绿后持续红的复现）——**数值结算不进
  .dialogue**：TrustDelta 结算留在模型侧（DialogueData.Choices 单一真源），运行时接线按 Legacy
  同路径在选项选中时记账。门面（条件行/Trust 读）候 3e 条件内容接线时引入，届时先以同款
  第三轨用例验证 DM 条件解析通道。
- **R3 响应语法要点**（实测）：响应行**不得带尾随 `=>`**（会被解析进选项文本）；DM v4.2 行字段
  更名 `character`/`responses`（v3 为 character_name/choices）。
- 留待项：DialoguePanel 呈现接线（DM 路径逐句喂现有面板）、游戏链 .dialogue 导入与 P1a probe、
  ContentDrafts 真实分段过桥（候并行批次 P8-7 审改落地后）。
