# 外部件闸门登记：Dialogue Manager addon v4.2.0（2026-11-20）

> 闸门状态：**已通过（2026-11-20 用户确认）**（本登记为补录台账；落库与验证由并行会话批次
> `8fb2628`/`91b9cb5`/`1c39e35` 完成，本文件只做治理口径闭合，未改任何代码）。
> 依据：3e 收口报告 §四候补记录 + 对话桥设计档（dialogue-bridge-design-2026-11-19.md）§5/§6/§8
> + DM4 spike（dm4-spike-2026-11-19.md）。

## 一、外部件事实

| 项 | 值 | 证据 |
| --- | --- | --- |
| 件名 | Dialogue Manager（Godot 对话系统插件） | `addons/dialogue_manager/plugin.cfg` name 字段 |
| 版本 | **4.2.0** | 同上 version 字段 |
| 作者 | Nathan Hoad and contributors | LICENSE 版权行 |
| 许可证 | **MIT**（LICENSE 随目录入库） | `addons/dialogue_manager/LICENSE` |
| 来源 | 上游社区插件（NathanHoad/dialogue_manager）；经并行会话落库，**原始获取渠道候补注记** | 落库提交 `8fb2628` |
| 落库路径 ×2 | `addons/dialogue_manager/`（游戏工程，190 文件/57 gd/1.1MB）+ `tests/Integration/addons/dialogue_manager/`（第三轨冒烟用**同版本复制**，1.1MB） | 8fb2628「落库×2」+ dm4-spike §1 |
| 接线 | autoload 运行时单例 `DialogueManager="*res://addons/dialogue_manager/dialogue_manager.gd"`（project.godot:24）+ 编辑器插件启用（:19 enabled） | project.godot 实读 |

## 二、已验证判据（只增不减账目）

| 判据 | 提交 | 内容 |
| --- | --- | --- |
| DM4 spike 四点 | `8fb2628` | ①装载②解析③分支④C# 编译全 PASS；⑤运行时端到端曾被 EndingRules 编辑中间态阻塞（候树恢复，后由后续批次覆盖） |
| 第三轨运行时 | `91b9cb5` | CreateResourceFromText 解析/逐句推进/responses 分支/收束，**双轮 4/4**；桥生成器 R1~R5 逐规则判据+`assets/dialogue/bridge_smoke.dialogue` 快照对账（xUnit 5 判据） |
| 工程卫生 | `1c39e35` | 对话桥三文件 .uid 入库（--import 生成惯例） |
| 基线 | `633a2da`/`c9253e5` | audit 210 判据 48/48 组 failures=0；P1A 1077；Rebuild 0 错（2026-11-20 复跑同值） |

## 三、Q1~Q5 结论对照（设计档 §6 拍板建议 → 实现日结果）

| # | 项 | 建议 | 实际结果 | 状态 |
| --- | --- | --- | --- | --- |
| Q1 | 立项引入 DM 运行时层（spike 先行验证 R3） | 立项 | spike 通过后进实现（91b9cb5） | 闭合 |
| Q2 | DialogueStateFacade 归属 | src/Core/ | **门面未引入（YAGNI，有据）**：DM v4.2 include_classes 仅解析 GDScript 全局类，C# 静态类不可达；Mutation 时序不稳定——TrustDelta 结算留在模型侧（DialogueData.Choices 单一真源），运行时记账走 Legacy 同路径 | 闭合（结论=暂缓，有据） |
| Q3 | .dialogue 生成产物入库口径 | 入库（AUD-255 哈希判据） | `assets/dialogue/bridge_smoke.dialogue` 已入库+快照对账 | 闭合 |
| Q4 | spike 范围授权 | 授权 | dm4-spike 完成（8fb2628） | 闭合 |
| Q5 | 既有 6+12 段是否迁移到 DM 路径 | 不迁移 | Legacy 常驻；迁移候后续按需 | 闭合（维持不迁移） |

## 四、R3~R6 风险闭合表（设计档 §5 → §8 校准）

| # | 风险 | 结论 |
| --- | --- | --- |
| R3 | DM v4.2.0 × Godot 4.7.2 mono 兼容未实测 | **闭合**：spike 通过。实测要点留档：响应行不得带尾随 `=>`（解析进选项文本）；v4.2 行字段更名 character/responses（v3 为 character_name/choices） |
| R4 | 现有 DialoguePanel BBCode 与 DM markup 标签集差异 | **闭合**：不兼容子集由生成器降级改写（R1~R5 规则入判据+快照对账） |
| R5 | 与 P8-7 台词审改并行冲突 | **闭合**：生成器只依赖 DialogueScript 模型不依赖台词内容；P8-7 已收口（0700ede），桥随模型走 |
| R6 | .dialogue 产物是否入库（审计在盘哈希口径） | **闭合**：Q3 定入库（快照对账沿 AUD-255 口径先例） |

## 五、边界与使用口径（登记随件生效）

1. **数值结算不进 .dialogue**：TrustDelta 结算留在模型侧单一真源（DialogueSystem 既有账本），
   DM 路径选项选中时按 Legacy 同路径记账（§8 YAGNI 有据，含双绿转红复现留档）。
2. **Legacy 常驻**：既有 6+12 段对话不迁移（Q5）；DM 路径与 Legacy 并行，互不挤占判据。
3. **同版本复制口径**：游戏工程与第三轨冒烟两份 addon 必须同版本（升级时两处同步+判据复跑）。
4. **升级边界**：版本变更/重新下载/引入其他外部件，均须按本闸门格式重新登记拍板；
   不经闸门的插件落库视为违规。

## 六、状态

**已通过（2026-11-20 用户确认）。** 本登记生效为治理台账条目（外部件清单 +1）；
未确认期间 DM 路径判据继续有效（已入库已验证），但升级/扩散须回本闸门。

> 确认记录：2026-11-20 用户对“建议通过，候用户确认”回复“同意”，闸门状态转为“已通过”；技术判据与边界口径不变。
