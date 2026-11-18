# 待拍板清单（2026-11-04）

- 用途：把当前仍悬空、需要用户/设计拍板的决策点集中到一处。
- 口径：未决项一律未实施；已决定/已实施项保留在此归档，供后续查阅，不再计为待办。
- 关联：[P1a 收口定稿](p1a-closeout-2026-11-02.md)

| 编号 | 决策点 | 状态 |
|---|---|---|
| D1 | 门厅/室内照明是否补灯位 | **已实施（2026-11-04，源仓直译）** |
| D2 | 按钮 selected 持久态是否需要 | **已实施（2026-11-06，仅视觉态：开关型按钮第五态，不入存档、不升 `CurrentSaveVersion`）** |
| D3 | 对话是否加「告辞」/Esc 退出 | **已实施：加「告辞」按钮，走 EndDialogue；不加 Esc** |
| D4 | 早餐时段 30 秒（真实时间）是否仍嫌短 / 是否调时间倍率 | **已决：维持 1:1（实测够用，不做早餐特例）** |
| D5 | 理智归零是否要加强制后果 | **已决：维持源仓（仅结局结算）** |
| D6 | Bloom / 路灯灯位 / 雾参数是否按 P5 渲染档补齐 | **已实施（2026-11-06 Bloom；2026-11-07 P5 补齐雾/灯位/水面/室内，Bloom 参数未动）** |
| D7 | NPC「同区域换朝向换人」是否改摆位 | **已决：保持源仓语义，不改代码、不挪赵磊** |
| D8 | 光辉/图标资产、`.tres` 落盘、情报余量 | **已决：维持现状（运行期物化/代码图标/情报 20 条；`.tres` 挂 D11 后）** |
| D9 | `EndingContent` 四轨占位文案审改 | **已实施（2026-11-04，初稿待用户审改措辞）** |
| D10 | 课代表摆位右向 13.8m 残差 | **已决：保持现状，不硬补** |
| D11 | SDK 8 构建口径 | 未决 |
| D16 | AUD-402：是否允许从 Unity 源仓搬运 6 张 CC0 原图 | **已实施（2026-11-07，D16 放行；6 张复制+哈希核对+材质挂接+AUD-402 转真）** |
| D17 | AUD-501：是否扩建到三栋教学楼×2 层并建走廊语义体积 | **已决定：不做（只为一条 NA 扩建两栋楼不值当；AUD-501 永久 NA）** |
| D18 | AUD-582：三档后处理 Profile 是否移植（继承 D6） | **已决定：不做（会推翻刚验收的 D6 渲染口径；AUD-582 永久 NA）** |
| D19 | 出货包独立导出（exe + .NET 运行时，约 213MB） | **已实施（2026-11-08，README「导出 Windows 可执行版本」节实测；编号当时只记在 README，此处补记入账）** |
| D20 | 轻量分发（PCK + 本机编辑器，约 40MB） | **已实施（2026-11-08，README「轻量分发」节实测；补记同上）** |
| D21 | 应用图标是否自绘 | **已决（2026-11-16）：不发明——源仓无自定义图标，Godot 走引擎默认，语义等价** |
| D22 | 窗口标题/工程名是否改源仓 productName（`DormitoryNotes`） | **已实施（2026-11-16，见下方定稿节）** |
| P7 | 还原级升级立项（批1 Kenney 模型 / 批2 布局全量 / 批3 剧情量产） | **已拍板（2026-11-17）并执行：批 1+批 2 完成（验收报告 §二十一/§二十二），批 3 立项见 P8** |
| P8 | 批 3 剧情内容量产立项（3a 关系系统 / 3b 种群 / 3c 线索 / 3d 学期口径 / 3e 主线+E5 / 3f 场景件） | **已拍板（2026-11-17）并执行：3a/3b/3c/3f 完成（验收报告 §二十三）+台词审改（dialogue-review）；3d 定 A；3e 大纲立卷候拍板** |
| P8-5 | 3e 主线+E5 拍板拆解（轨道对齐五轨制/考前夜事件/E5 门控/实现授权） | **候拍板：P8-5a~d 四件，大纲见 [3e 主线大纲](p7-3e-mainstory-outline-2026-11-19.md)** |
| P9 | 视觉升级立项（P9-A 环境/后期 / B 材质 / C 几何 / D HUD / E 资产并行） | **已拍板（2026-11-18）：A/B/C/D 全部立项；风格 A+B；默认高档；高度雾+高档体积雾；开局 05:30 不改；判据重定授权；E 与 A 并行。详见 [P9 提案](p9-visual-upgrade-proposal-2026-11-18.md)** |

---

## D1 门厅/室内照明是否补灯位

- **是什么**：宿舍门厅与室内此前只沿用昼夜环境光，门厅内部没有额外补光；夜间进门厅偏暗。
- **为什么需要拍板**：属于美术/设计亮度取向，不是移植缺陷；补灯会改变夜间氛围与理智/压抑的观感。
- **现状（已实施，2026-11-04）**：宿舍楼 F1 门厅新增 2 盏灯（`宿舍楼_F1_Bulb_00/01`），数值按 Unity `InteriorKit.BuildCorridorLighting` 直译：强度 0.85 / 范围 7 / 颜色 (1, 0.9, 0.7) / 不投射阴影 / y=2.66；位置按源仓 ±0.31×纵深比例落在 spike 3.2m 门厅的入口内与纵深。教学楼门厅经 23:00 实拍确认已有走廊灯与窗光覆盖，不重复叠灯。未改雾、昼夜曲线、Bloom。
- **证据**：`reports/d1-hall/`（before/after × 12:00/23:00 × 门厅内两视角 + 教学楼门厅）。

## D2 按钮 selected 持久态是否需要

- **是什么**：按钮当前只有 normal / hover / pressed 反馈；`selected` 状态不保留，点击后不呈现「已选中」。
- **为什么需要拍板**：只有开关型/多选型按钮（设置项、难度、页签）才需要 selected 持久态；普通一次性按钮加了反而会产生「按完一直亮」的误解。源仓 ColorBlock 的 selected 色存在，但本轮按 B5 只钉住字体色与 hover 方向。
- **定案（2026-11-06，只做 UI 视觉态）**：开关型按钮（设置面板的静音、全屏）在「开」时呈现 selected 第五态，与 normal/hover/pressed/disabled 并列；**不写入存档、不升 `CurrentSaveVersion`、不做 v10→v11 迁移**。
- **现状（已实施，2026-11-06）**：
  - `src/UI/PanelFactory.cs`：`TintState` 增 `Selected`，新增 `SetSelected` / `IsSelected`；selected 底色取源仓 selectedColor（与 highlighted 同为 `0.9607843`）× `baseAlpha`，不另造配色；selected 与 hover 同时成立时底色保持 selected，hover 只把字体色抬到纯白（不整钮带亮）；`SetSelected` 直接写 StyleBox 并 kill 旧 Tween，保证同帧可读。
  - `src/UI/SettingsPanel.cs`：`Refresh()` 按 `_muted` 与 `DisplayServer.WindowGetMode()` 每次重算，选择不记在按钮实例上。
  - `src/P1aSelfTest.cs`：新增 8 条断言（初始未选中、选中底色为乘法值、切回关恢复 `1×baseAlpha`、重开按当前设置重算、重开不被实例旧态覆盖等）；`P1A_PASS checks 898→906`。
  - 未改 `src/Core/Data/SaveData.cs`，无存档字段变化。

## D3 对话是否加「告辞」/Esc 退出

- **是什么**：对话目前只能按源仓流程走到结束/选项，未提供「告辞」按钮或 Esc 直接退出。
- **为什么需要拍板**：源仓没有这两个入口，加上属于**新增设计**；Esc 还会与暂停面板的 Esc 路径冲突，需要定优先级。
- **定案（2026-11-06，已实施）**：在对话面板右上角加「告辞」按钮，点击调用
  `DialogueSystem.RequestFarewell()`，内部只走 `EndDialogue()` 正常收尾（与脚本走完/选项结束同一出口），
  不改 `_Process` 推进逻辑、不另开旁路。**不加 Esc 退出**，不动 `PausePanel` 的 `ui_cancel` 优先级。
  - UI：`HudCanvasBuilder.BuildDialoguePanel` 新增 `FarewellButton`（96×30，右上角）；全屏宿主
    `DialoguePanel` 保持 `MouseFilter=Ignore`，面板 `Box` 改为 `Stop`，按钮默认 `Stop`，保证点击可命中且不穿透。
  - 断言：`P1aSelfTest` P2i 真实鼠标链路新增 7 条——对话开始态、按钮可命中（`GuiGetHoveredControl`）、
    按钮文案、点击后退出+面板隐藏+回 Playing+玩家操作恢复、`CurrentNpcId` 复位、可再次开启、二次告辞。
  - GUI 证据：`C:\Users\user\TODO\reports\scene-props-batch\d3-dialogue-farewell-2026-11-06.png`（不入库）。

## D4 早餐时段 30 秒（真实时间）是否仍嫌短 / 是否调时间倍率

- **是什么**：当前 `1 真实秒 = 1 游戏分钟`，早餐时段 07:00–07:30 对应 **30 真实秒**。
- **为什么需要拍板**：30 秒是否够玩家走到食堂并完成早餐，属于节奏/难度取向；改倍率会同时影响上课、宵禁、跑腿等所有时段。
- **实测（2026-11-06，headless walker，临时测量件验后删除、未入库）**：
  - 路线：宿舍门厅内 `(16,0,-80.5)` → 出宿舍南门 `(16,0,-75)` → 食堂西南侧步道 `(9.6,0,-60)` → 食堂打饭窗口西侧站位 `(9.6,0,-49)`。
  - 按默认步行速度（4.0m/s）实测：**31.4m / 7.9s**，均速 3.98m/s，终点 `(9.64,0,-50.18)`，距 `CanteenWindow (11.2,-49)` 约 1.96m（在 2.5m 交互半径内），`on_floor=True`。
  - 延长同一路线到早餐取物窗口 `ErrandSource_CanteenWindow (11.2,-41)` 实测：**39.4m / 9.9s**，均速 3.99m/s，终点距窗口约 1.97m。
- **定案（2026-11-06，维持 1:1）**：30 真实秒足够从宿舍门厅走到食堂窗口（步行余量约 20 秒）。打饭交互按 `CanteenQueueMinutes(8) + MealEatMinutes(15) = 23` 游戏分钟推进，07:xx 到达并在窗口开启时开始交互后，用餐可跨过 07:30 边界正常结算（时段门控在交互开始时判定，窗口结束后无追加惩罚），因此不触发「早餐特例」。若要求「到窗口 + 整餐吃完」全部落在 07:00–07:30 内，7.9+23≈30.9 秒会擦边多约 0.9 秒，但这不属于失败路径。**不改 `_realSecondsPerGameMinute`、不改 `TimeRules` 早餐边界。**
- **若日后反悔**：优先改 `src/Core/TimeManager.cs`（倍率）或 `src/Core/TimeRules.cs`（早餐时段边界）；同步 `tests/` 的时间相关用例与 `src/P1aSelfTest.cs` 时段断言。若只延长早餐，则需在 `TimeRules` 做特例，影响面更小。

## D5 理智归零是否要加强制后果

- **是什么**：当前理智归零只在结局结算体现，没有中途强制后果（强制回房/扣行动/直接结局等）。
- **为什么需要拍板**：源仓没有中途强制后果；新增会改变核心循环与难度，属于设计决策。
- **代码核对（2026-11-06）**：
  - `SanityManager.Drain` 归零只是 `Mathf.Max(0f, _sanity - amount)`，`ApplySave` 夹在 `0.._maxSanity`；全仓无 `Sanity == 0 / <= 0` 触发强制结局、强制回房或扣行动的分支。
  - 归零与低理智只发事件：`SanityChangedEvent` 供 `StatsBar` 显示、`EndingPanel` 记录谷值；`SanityTierChangedEvent` 供 `DelusionSystem`（Breaking 档妄念）与 `MonsterAI` 响应；`_sanity < LowSanityThreshold(40)` 时 `Pressure.NotifyLowSanityDay`。这些是表现/压力联动，不是强制后果。
  - 结局结算在 `EndingPanel` 期末出分时调用 `EndingRules.Resolve`：`pressureMax >= CollapsePressureLine(90) || sanityMin <= CollapseSanityLine(10)` 判 `E1_Collapse`。计数口径与 `EndingContent.BasisText` 的「压抑峰值/理智谷值/崩溃线」文案一致。
- **定案（2026-11-06，维持源仓）**：不加中途强制后果，保持「理智归零只在结局结算按谷值 ≤10 或压抑峰值 ≥90 判 E1」。不改 `SanityManager` / `EndingRules` / `GameManager`。
- **若日后反悔**：改 `src/Core/SanityManager.cs`（归零触发）、`src/Core/EndingRules.cs` / `src/Core/EndingFlowRules.cs`（结局分支）、`src/Core/GameManager.cs`（状态迁移）、`src/UI/EndingPanel.cs`（呈现）；并补归零链路断言。

## D6 Bloom / 路灯灯位 / 雾参数是否按 P5 渲染档补齐

- **是什么**：Bloom、路灯灯位数量与雾浓度目前是 P1f 的可运行档，不是 P5 的最终渲染档。
- **为什么需要拍板**：属于观感/性能取舍（Bloom 强度、灯位数量、雾密度会同时影响夜间可读性与帧率）。
- **定案（2026-11-06，本轮只补 Bloom）**：只开 glow + 自发光阈值，**路灯灯位数量/位置与雾参数一律不动**；三档后处理 Profile 的完整移植留给 P5 与 AUD-582 那次评审。
- **现状（已实施，2026-11-06）**：在 `src/CampusSpike.cs` 的 `BuildEnvironment` 运行期 `Environment` 上开启 Bloom（不走 `project.godot` 键）：
  `GlowEnabled=true`、`GlowNormalized=true`、`GlowIntensity=0.5`、`GlowStrength=1.0`、`GlowBloom=0.03`、
  `GlowHdrThreshold=1.2`、`GlowHdrScale=2.0`、`GlowHdrLuminanceCap=8.0`，mip 层级只开 2..5（normalized 均分）。
  阈值卡在普通受光表面之上，只让自发光（窗光 energy 3、灯头 energy 2）进光晕；白天窗面/夜间灯头均未过曝。
- **证据**：`C:\Users\user\TODO\reports\scene-props-batch\d6-bloom-on-{day,night}-2026-11-06.png` 与
  `d6-bloom-off-{day,night}-2026-11-06.png`（同日同机对照，不入库）。
- **未动**：路灯灯位/数量、雾密度/雾色、`EnvironmentManager` 的雾与环境光插值、`project.godot`。

## D7 NPC「同区域换朝向换人」是否改摆位

- **是什么**：在周远与赵磊的可达球交集区，镜头朝向决定按 E 命中谁；第三/四轮复测出现「同区域命中不同人」。
- **为什么需要拍板**：改摆位会偏离 Unity 源仓相对几何；改算法会偏离两边源仓的「单射线首命中」。
- **现状（未做）**：**已决：保持源仓语义，不改代码、不挪赵磊**。诊断结论见 [P1a 收口定稿 §3.3](p1a-closeout-2026-11-02.md#33-第四轮仅诊断无代码改动)。
- **若日后反悔**：改 `src/CampusSpike.cs`（命名 NPC 摆位）与 `src/P1aSelfTest.Wiring.cs`（摆位/命中断言）；不建议改成「遍历取最近」（会同时偏离 Godot 与 Unity 源仓）。

## D8 光辉/图标资产、`.tres` 落盘、情报余量

- **是什么**：UI 图标/光辉资产仍未导入；内容资产目前是运行时物化，尚未生成 `.tres` 落盘；情报已直迁 20 条，是否还有扩展余量未定。
- **为什么需要拍板**：图标/光辉涉及美术资源与版权；`.tres` 落盘依赖 SDK 8 口径；情报扩展涉及内容量。
- **代码核对（2026-11-06）**：
  - 内容资产为运行期物化：`CampusSpike._Ready` 调 `ContentAssets.EnsureAll(library, errors)` 建 27 件内容库，`ContentPipeline` 无 `ResourceSaver`/`.tres` 写出，仅注释提到「`.tres` 批次落盘沿用同一份登记」。
  - 物品图标为纯代码生成：`ItemIconFactory.Apply(library)` 给 12 件目录物品挂 64×64 `ImageTexture`，零资源、不落盘；未知 id 返回 `null` 走面板首字回退。
  - 情报固定 20 条：`InfoCatalog.All.Length == 20`（AUD-171 直接钉条数）。
  - 不引外部美术/音频资源；光辉仍走昼夜环境光与既有点光件，不新增 Bloom/glow 资产。
- **定案（2026-11-06，维持现状）**：内容资产继续运行期物化、图标继续纯代码 64×64、情报保持 20 条；`.tres` 落盘明确挂到 D11（SDK 8 构建口径）之后再评估；本轮不引资源、不下载、不改 `ContentPipeline`。
- **若日后推进**：改 `src/Core/Data/ContentAssets.cs`、`src/Core/Data/ContentPipeline.cs`（`.tres` 写出）、`src/UI/PanelFactory.cs` / `src/UI/InventoryPanel.cs`（图标）、`src/Core/InfoCatalog.cs` / `src/Core/Data/InfoDef.cs`（情报扩展）；依赖 D11。

## D9 `EndingContent` 四轨占位文案审改

- **是什么**：四条结局轨道的文案目前是直迁占位文本，未做中文润色/一致性审校。
- **为什么需要拍板**：文案属于创作内容，需要设计确认语气、长度与结局指向。
- **现状（已实施，2026-11-04，初稿待用户审改措辞）**：源仓 Unity `EndingContent.cs` 与 Godot 占位文本逐字相同且自述「占位文案候用户审改」，源仓无真文案，故按 D9 任务写四轨初稿（每段 80~150 字，语义对齐 E1 崩溃 / E2 逃离 / E3 平凡 / E4 破茧的触发条件）。标题与「判定依据」四行未改；E5 仍不判定、不展示。代码正文与 `reports/ending-content-draft-2026-11-04.md` 逐字一致。
- **证据**：`reports/ending-content-draft-2026-11-04.md`；GUI 结局面板实拍 `reports/d9-ending/`。
- **若用户审改措辞**：改 `src/Core/EndingContent.cs` 的 `BodyFor` 四段与草案文档同一段文本，并保持长度断言（`tests/EndingFlowTests.cs`，80~150 字）同步。

## D10 课代表摆位右向 13.8m 残差

- **是什么**：P2 直迁后课代表相对源仓摆位存在约 13.8m 的右向坐标残差（其余命名 NPC 已按 Unity 数据落位）。
- **为什么需要拍板**：修正会移动场景 NPC，属于摆位/关卡设计；也可能是 Unity 场景层级换算的已知差异。
- **现状核对（2026-11-06）**：`NPC_ClassRep` 落在 `(-14, 0.85, -44.5)`、yaw `270`。源仓 Unity 值为 `ClassRep(-28.5, 0.85, 24) yaw90`（教学楼一门前步道），按「语义锚 + 局部系偏移 + yaw=360−yaw_unity」映射到 spike 教学楼门前中轴线。13.8m 右向残差对应 Unity「一号楼与二号楼门之间」的水平分量；spike 场景只有三栋楼（教学/食堂/宿舍），**没有二号楼、也没有该段步道**，因此该分量按 0 落位，属场景压缩布局的已知残差，不是坐标算错。
- **定案（2026-11-06，保持现状）**：不硬补二号楼或虚构步道、不挪课代表；保持 `(-14, 0.85, -44.5)` / yaw270。改摆位或补几何都会偏离「P0 压缩自定布局 + 不发明布点」纪律。
- **若日后反悔**：改 `src/CampusSpike.cs`（课代表摆位）、`src/Core/SpawnAnchors.cs`（锚点数据）、`src/P1aSelfTest.Wiring.cs`（摆位断言）。

## D11 SDK 8 构建口径

- **是什么**：当前以现有 SDK 构建（0 警 0 错）；SDK 8 的目标口径与 `.tres` 生成能力尚未切换。
- **为什么需要拍板**：切换 SDK 会影响构建脚本、CI 与 `.tres` 落盘（D8），属于工程口径决策。
- **现状（未做）**：未切 SDK 8，`.tres` 未落盘。
- **若拍板切换**：改 `README.md`、`docs/` 构建说明、`.github/` 工作流（如有）；与 D8 一起验收全量重建与测试。

## D12 清晨直射光过曝与 Bloom 强度（试玩缺陷 6，暂缓）

- **是什么**：GUI 试玩 `74-dawn-npc-prompt.png` 中清晨直射光把建筑立面冲成米白，窗洞/墙缝细节丢失，Bloom 泛光偏强。
- **为什么需要拍板**：这属于画面调校，不是判据错误。D6 已拍板「只补 Bloom（glow + 自发光阈值），灯位/雾不动」；
  压曝光需要调 `EnvironmentManager` 的太阳能量/环境光/tonemap 或 Bloom 强度，会改动 D6 已验收的渲染值，且 Godot
  无 Unity PostFx Volume 对应件（AUD-582 NA），没有 1:1 源仓数值可直迁。
- **现状（2026-11-07，已实施 `76cc55b`）**：开发会话复核后按「只改晨间曲线、不动 D6 Bloom」处理：
  `DayNightLighting` 的 05:00–07:00 太阳强度由线性改为 `t²` 缓升，07:00 仍连续到白天 1.0；
  正午/夜间曲线与 D6 Bloom 参数原样保留。06:00 实拍立面均亮 58.6→52.4（-11%）。
- **证据**：`C:\Users\user\TODO\reports\playtest-2026-11-07\report.md` 缺陷 6 与 `shots/74-dawn-npc-prompt.png`。
- **若仍需继续压过曝**：改 `src/Core/EnvironmentManager.cs`（环境光/tonemap）或 `project.godot` 的 glow 强度；
  需同日同机 before/after 截图对照（D6 同口径），并重新走 P1F 截图脚本。

## D13 贴墙整屏纯色（试玩缺陷 7，暂缓）

- **是什么**：面向近墙持续前进时画面变为整屏单一颜色（`43–46`、`55-enter-203.png`、`68–71`），后退才恢复。
- **为什么需要拍板**：试玩报告自述「部分由注入视角俯仰漂移放大，未能在本轮区分正常贴墙与穿入几何」。
  候选修法各有权衡：加踢脚线/墙面色带属新增视觉件（偏离「不发明布点/不新增资源」），
  改胶囊半径或相机近裁剪属手感/碰撞参数，可能影响既有走点断言与贴墙体验。
- **现状（2026-11-07，不修，`76cc55b` 复核）**：开发会话核对源仓后确认贴墙时的 capsule radius /
  相机近裁剪 / FOV 三者语义一致，属正常贴墙观感，**不改相机与碰撞**；本轮无代码改动。
- **若日后仍要改善观感**：优先加踢脚线/墙面色带（视觉件，需用户批布点），或调整近裁剪/半径（手感项）；
  无论哪种都先补受控复测断言：固定俯仰为 0、脚本推进到碰撞稳态，记录相机到墙面距离。
- **证据**：`C:\Users\user\TODO\reports\playtest-2026-11-07\report.md` 缺陷 7 与 `shots/43–46/55/68–71`。

## D14 P5 视觉批四项的启动前置（2026-11-07，已实施，保留观察项）

- **是什么**：backlog 4：路灯灯位与数量、雾密度与颜色、水面、建筑内部置景。
- **为什么需要拍板**：四项都会直接改动已入库的审计判据或既有拍板值，按纪律不得擅自改：
  1. **路灯**：`AUD-432` 硬判「主干道路灯 4 盏」（`SceneWiringAudit.cs:896`）；源仓 `PropBuilder`
     全表 21 盏（5×2 主路 + 4 环湖 + 4 操场/停车场 + 3 宿舍/教学楼前）。spike 无操场/停车场几何
     （`CampusSpike.cs:978` 自述）、未迁环湖广场，其中 8 盏无落点；改数量必须同步改 AUD-432，
     且 `P1aSelfTest` 的 P1f 断言引用 `Lamp_00`/`Lamp_03` 与「点光≥6」，需一并核对。
  2. **雾**：D6 已拍板「只补 Bloom，灯位/雾不动」；雾密度/雾色由 `DayNightLighting` 与
     `Environment` 插值控制，改动即改 D6 已验收值与 `docs/scene-wiring-audit.md:155` 的现状记录。
  3. **水面**：`AUD-701~706` 锁定 `WaterSurface` 半径/高度/材质与阻挡盒同心；改水面必须同步改判据。
  4. **内部置景**：spike 无源仓室内家具布点表，平铺新增属「发明布点」；宿舍 2F 细节件已由
     `SceneWiringAudit` 按实际件数核对，新增会动 NA/计数口径。
- **现状（2026-11-07，已实施）**：四项均已单条提交并推送——
  1. 雾：`b6f11a2` 关闭体积雾，改回非体积指数雾，density/color 1:1 直写（昼 0.005/夜 0.013、压抑 +0.13）；
  2. 路灯：`ae18760` 主干道 4→10 盏交错（x=±4.333、11m 间距按 89/62 比例映射），range 9、色温 (1,0.88,0.68)、无阴影；后续 `33fdce9` 补齐其余 11 盏可见件，AUD-432 由 4→10→21（精确计数，非放宽）；
  3. 水面：`fa69898` UV 漂移接线到共享 `MaterialOverride`，补 tint `(0.95,0.98,1)`；
  4. 室内：`b6dc54b` 水房补源仓晾衣绳 4 件 + 「水房」门牌，其余对照后不补。
  另：南端外侧过渡 `6f17101`（中性土坎+土台，零碰撞）。四项均未放宽判据，四条基线全绿。
- **已决定（2026-11-07，非待办）**：场景摆件三条**明确决定不摆**——源仓无直译依据：
  ① 教学楼内部家具/走廊内景（spike 教学楼为实心 Box，只有 1F 门厅，无走廊/2F 体积可落）；
  ② 宿舍公共区座椅/室内公告（源仓 `InteriorKit` 公共区只有走廊灯与门槛石，无座椅/公告件）；
  ③ 水房外其他细节件（源仓水房可直译件仅晾衣绳/门牌，已补）。
  不再作为遗漏或待办反复提出。
- **保留观察项**：21 盏路灯已全部落地（主干道 10 + 环湖 4 + 操场/停车场 4 + 宿舍/教学楼前 3；
  环湖按宿舍前广场替位、操场/停车沿用主干道线性映射、宿舍/教学前按门位偏移，依据见
  `CampusSpike` 注释）；源仓 2 盏坏灯（主干道西段 i=3、停车场侧）已于 2026-11-08 补齐坏灯态
  （`Lamp_06`/`Lamp_17` 只挂 `LightOff`、灯头无自发光，AUD-616 精确到盏；见验收报告 §十七）。
  水面源仓本身无法线/透明/反射；水房洗衣盆与第三台 0.36m 叠压为源仓同口径。
- **推进所需输入（剩余）**：无（D14 四项与 11 盏路灯均已收口）。

### 只读盘点（2026-11-07，未改任何代码/场景件）

**路灯 21 盏源仓坐标**：`SampleScene.scene` 中 21 个 `StreetLamp` 组（局部坐标，y=0），分组照
`docs/M5-VisualBaseline.md` A1g「主干道 5×2＋环湖 4＋操场 4＋宿舍楼前 3」。

- 主干道 10：西侧 (-6.5,-46) (-6.5,-35) (-6.5,-24) (-6.5,-13) (-6.5,-2)；
  东侧 (6.5,-40.5) (6.5,-29.5) (6.5,-18.5) (6.5,-7.5) (6.5,3.5)，间距 11m。
- 环湖 4：(-14,12) (14,14) (-13,32) (13,33)；湖心 (0,22)、距湖心 16.1~17.1m、源仓环湖广场 r=21。
- 操场 4＋宿舍楼前 3（源仓未按组命名，坐标合列）：(-31,22) (-8,41) (12,41) (-52,-14) (52,-14)
  (22,-44) (-22,-44)。其中 3 盏可按 spike 教学/宿舍楼语义锚落位；操场/停车场 4 盏在 spike
  无几何（`CampusSpike.cs:978` 自述），属真缺位。另：源仓 2 盏为坏灯（LightOff 不收集），spike 已于
  2026-11-08 补齐坏灯态（AUD-616）。
- spike 现状：`src/CampusSpike.cs:294-300` 4 盏，x=±4，z=-15/-25/-35/-45；灯头点光 Range=14，
  energy 由 `DayNightLighting` 写回。判据：AUD-432 钉 4 盏（`src/Audit/SceneWiringAudit.cs:896`）、
  AUD-531 钉点光≥6（:1112）、P1f 引用 `Lamp_00`/`Lamp_03`（`src/P1aSelfTest.cs:2682-2683`）。

**候选（均未实施）**：A 维持 4 盏；B 补主干道到 10 盏（AUD-432 4→10、AUD-531 6→12、P1f 命名连续）；
C 13 盏（主干道 10＋宿舍/教学楼前 3，环湖/操场 8 盏仍缺位）；D 全 21 盏（须先迁环湖广场 r=21
与操场/停车场几何，与 P0「压缩自定布局、不发明布点」冲突，不推荐）。选 B/C 还需定每对灯在
spike 89m 主路上的 z 起止与间距（源仓 11m 不能直接照搬）。

**雾**：spike 与源仓数值已逐项一致（日 0.005/夜 0.013；日色 0.62/0.65/0.70、黄昏 0.45/0.31/0.26、
夜色 0.07/0.09/0.13；压抑附加 0.13、臆想 +0.06；`src/World/DayNightLighting.cs:50-68`、
`EnvironmentManager.cs:26`），并由 P1a 断言钉住（`P1aSelfTest.cs:1605/1618/2728/2754/2776`）。
P5「雾密度与颜色」若指观感调优，须给目标值并说明与 D6 的关系；若指源仓一致，现状已一致、无需改。

**水面**：`src/CampusSpike.cs:1733-1759` 已按源仓 `CampusBuilder.cs:307-417` 直译（湖心 (-6,-102)、
水面 r14/h0.1/顶 0.35、驳岸 r15.6、阻挡盒 22×3×22、LakeZone r11），材质 `SurfaceTextures.Water`，
全部由 AUD-701~706 钉住。P5 若指反射/波纹等新观感，须先定目标与是否接受改判据。

**室内置景**：spike 现有 203 房床/水房 3 盆/走廊 2 灯（`DORM2F_BUILT` 日志口径），源仓 InteriorKit
家具表未迁。新增属布点决策，须给源仓坐标或批准的新布点，且会计入 `SceneWiringAudit` 件数/NA 口径。

### P5 待办补充（2026-11-07 复测）

- **南端外侧景观（已实施 `6f17101`）**：南边界已生效（`5e85f9c`）；边界外补 0.75m 中性土坎 +
  土台（零碰撞），隐形墙保留，玩家撞墙时眼前是土坎而非空气墙。未搬围墙、未造建筑（源仓无
  「世界外沿」对应物）。复测所指散落灰白块经 `109b268` 软边雾粒子修复后不再成块。

## D16 AUD-402：从 Unity 源仓搬运 6 张 CC0 原图（已实施，2026-11-07）

- **拍板**：放行——**只允许**从自家 Unity 源仓（只读参考，不删不改）复制已落盘的
  6 张 CC0 原图；不下载、不改源仓；新图仍需单独拍板。边界说明见
  [docs/cc0-surfaces.md](../docs/cc0-surfaces.md)。
- **落地**：复制到 `assets/art/surfaces/`（与源仓同名同构，含两份许可留痕），逐文件
  核对字节数+SHA256；Godot `--import` 生成 `.import`；6 张图统一走
  `GeometryKit.TexturedAsset` / `TexturedGlow` 共享缓存，不逐实例克隆。
- **挂接**：Asphalt009→`MainRoad`（3m×3m）、Concrete030→`GateConcrete`（4m×4m）、
  Tiles038→`WashTile`（2m×1m）、Bark004→`TreeBark`（1.5m×1.5m，源仓旧版 BuildTree
  位置表第 5 棵）、brown_mud_03→`ShoreWet`（2m×0.35m）、PaintedMetal003→`LampGlow`
  （2m×2m）。源仓无直译位的 Concrete030 做了就近推导，已在 docs 写明。
- **判据**：AUD-402 由 NA 转真，逐张核对 ①在盘 ②字节数 ③SHA256 ④导入像素尺寸
  ⑤`AlbedoTexture` 指向该资源 ⑥至少被一个 `MeshInstance3D` 使用；缺一张/挂错即 FAIL。
- **基线**：AUD-401（11 张程序化贴图）保持 11/11，`T_Asphalt` 保留在源仓既有停车场
  `ParkingPad` 的真实 Mesh 上；AUD-541 共享材质零违规。

## D17 AUD-501：扩建到三栋教学楼×2 层并建走廊语义体积（已决定：不做）

- **决定**：不做。只为一条 NA 补建两栋教学楼 shell + 两层走廊语义体积，代价与场景规模
  远超收益，且会牵动既有压缩布局、走点、性能与 AUD-541 应合批口径。
- **现状**：AUD-501 永久保留 NA，文案改为「已决定不扩建」，不再作为待办追逐。
- **若未来反悔**：需重新拍板并重跑走点/2F 三段走位/AUD-541 基线，不在本清单待办内。

## D18 AUD-582：三档后处理 Profile 是否移植（已决定：不做，继承 D6）

- **决定**：不做。Godot 无 Unity PostFx Volume/Profile/PostProcessLayer 与 Earth/Glow
  参数；移植 1:1 三档会推翻刚验收的 D6 渲染口径与压抑表现，属得不偿失的口径变更。
- **现状**：AUD-582 永久保留 NA，文案改为「已决定不移植」，当前
  `EnvironmentManager` 连续插值口径固定。
- **若未来反悔**：须作为新的渲染口径决策重新拍板，不在本清单待办内。

## D15 旧档槽 3 偶发极远坐标（2026-11-07 复测，待观察，未改代码）

- **现象**：复测首次读旧档槽 3，画面纯黑、DEBUG 宿舍门距读数 12826.9/16m；随后重试与新档均正常，
  未再复现。
- **本轮复现尝试（2026-11-07）**：取复测留下的真实 `save_3.json`（位置 (12.133, 0.850, -74.018)，
  含 `PlayerPosition`），在 headless 主场景连续读槽 3 共 20 次，起始点交替置于主路/2F 水房/南端/
  存档点；20 次全部还原到存档坐标，`far=0`，无 NaN/Inf。
- **缺字段分支检查**：`SaveData.HasPlayerPosition` 由读档时 JSON 字段存在性判定
  （`SaveSystem.cs:422`）；缺字段时 `FirstPersonController.ApplySave` 保持当前位置，
  `SerializableVector3` 的 (0,0,0) 默认值不会被使用，未发现未初始化值路径。
- **结论**：当前无法稳定复现，触发条件未知（疑似一次性时序/物理下坠，未取证）。按纪律不硬改；
  若再次出现，请保留当时 `save_3.json`、DEBUG 叠加层整屏与出现前后的位置/物理日志，再按证据定位。

## D21 应用图标是否自绘（2026-11-16，已决：不发明）

- **是什么**：P6 打包出货清单含「图标」项；Godot 仓库当前无 `config/icon`、无 icon.svg，导出包用引擎默认图标。
- **源仓核对（2026-11-16）**：Unity `ProjectSettings.asset` `m_BuildTargetIcons: []`、`m_BuildTargetPlatformIcons: []`
  （:341-342）——源仓出货包同样用 Unity 引擎默认图标。`Assets/Art/Icons/` 12 件全部是目录物品图标
  （Godot 侧已按 D8 以纯代码 64×64 等价物化，与应用图标无关）。
- **定案**：不自绘、不下载、不设 `config/icon`——两边同为「引擎默认图标」，语义等价；自绘属新增设计，
  违反「只搬语义不改设计」。证据与冒烟清单见验收报告 §十九。
- **若日后反悔**：作为新设计决策拍板图标源（自绘/委托/素材），改 `project.godot` `config/icon` 并重跑 D19 导出冒烟。

## D22 窗口标题/工程名是否改源仓 productName（未决）

- **是什么**：Godot `config/name="Dormitory Notes · Godot Spike"` 是 P0 spike 自述口径；源仓
  `ProjectSettings.asset` `productName=DormitoryNotes`、`companyName=ReSerendipity`。出货包窗口标题当前带
  「Godot Spike」字样。
- **为什么需要拍板**：改标题属品牌/发行口径（影响窗口标题与导出元数据），且 `assembly_name`
  （`DormitoryNotesGodot`）与导出 data 目录名（取工程名）联动，牵动 D19 交付物结构，不能擅自改。
- **现状（未做）**：维持 spike 自述；版本号已按源仓直迁（`config/version="0.1.0"`，验收报告 §十九-1）。
- **若拍板改名**：改 `project.godot` `config/name`（注意 data 目录名随工程名变化，需重跑 D19/D20 冒烟与
  README 结构说明）；`assembly_name` 是否同步另议。

### D22 定案（2026-11-16，已实施）

- **拍板**：用户同意改源仓 productName——`config/name` 改为 `DormitoryNotes`（窗口标题随行）。
- **落地**：`project.godot` `[application]` `config/name="DormitoryNotes"`；`assembly_name`
  （`DormitoryNotesGodot`）维持不动（影响 .NET 程序集与 .sln，另行口径）；README 首行
  「Dormitory Notes · Godot 迁移仓」为游戏英文名描述，不属于窗口标题口径，不改。
- **验证**：重导出 D19 出货包实机核窗口标题（见验收报告 §二十）；导出 data 目录名是否随动
  以实测为准（README 若有出入随之修正）。

### P7 拍板（2026-11-17，用户「同意」按建议全部通过）

- **P7-1 放行**：Kenney BlockyCharacters 12 款 FBX 从 Unity 仓只读复制（D16 口径）。
- **P7-2 立项**：校园布局全量还原；**D17 撤销**（AUD-501 回待办）；D14 替位映射重算；
  受影响判据按 P7-3 销账制重钉。
- **P7-3 授权**：判据迁移性重定（销账制，逐条留痕不静默放宽）。
- **P7-4**：批 3 剧情量产候批 2 收口后另立阶段。
- **P7-5 暂缓**：FurnitureKit 扩充/新资产类别，批 1 验证后再议。
- 执行顺序：批 1（character-a 试点 → 12 款铺开）→ 批 2（一段一提交）。

### P9 视觉升级拍板（2026-11-18）

- **P9-1 批准**：P9-A 环境/后期立项（天空/tonemap/阴影/SSAO/高度雾/质量档）。
- **P9-2 风格**：A+B 混合（清晨冷蓝 + 黄昏暖橙）。
- **P9-3 雾**：允许高度雾；体积雾仅高档可选。
- **P9-4~P9-6 立项**：B 材质批（AUD-551/552 重定）、C 几何细节（设上限）、D HUD/UI。
- **P9-7 默认高档**：设置持久化；实测 <45 fps 自动降中档并记录。
- **P9-8 不改开局 05:30**：只把 05:30 做对。
- **P9-9 P9-E 与 A 并行**：CC0 资产独立提交、不阻塞 A。
- **P9-10 授权**：判据迁移性重定（销账制）。
- 详见 [P9 提案](p9-visual-upgrade-proposal-2026-11-18.md)。
