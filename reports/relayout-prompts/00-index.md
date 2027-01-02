# 校园重排 39 子阶段提示词总表（DormitoryNotes；原计划 38，P2-4R 修订增补后 39 行）

> **当前进度（2027-01-01）**：P0 3/3、P1 4/4、P2 8 行（含 P2-4R）、**P3-1 PASS**（P3 已做 1/8）；下一步 **P3-2 田径场按图放大（待用户确认）**。验收基线：Rebuild 0 error/31 warning、xUnit 907/907、定向 headless 116/116、SPIKE_PASS built=1800、审计 `checks=241 na=1 failures=9`（仅旧宿舍 9 条挂 P5-1；旧主轴 8 条已由 P3-1 清绿）、几何/本地路径门控绿；全量 P1a 仍挂并行 UI 修复后复跑。
> 计划唯一来源：[`reports/old-campus-relayout-plan-2026-12-30.md`](../old-campus-relayout-plan-2026-12-30.md) **v1.3**（7 大阶段 / 原 38 子阶段 + P2-4R 增补＝39）。**数值唯一真源＝[`reports/relayout-coordinates-freeze-2026-12-30.md`](../relayout-coordinates-freeze-2026-12-30.md) v1.1**（§9 用户裁决 U1–U7：扩界至 188m、全建筑含进深严格按图、通道按图宽、山脚折线为界）。
> 用法：每个子阶段**新开一个豆包「新工作任务」对话**，工作区选 `C:\Users\<user>\repo\DormitoryNotes`，把对应提示词文件**全文**粘贴为首条消息；完成后由 MainAgent 验收并在下表登记状态。
> 验收规则见 [`ACCEPTANCE.md`](ACCEPTANCE.md)。默认按表**串行**（上一行验收通过再开下一行）；大阶段收口（P0/P1/P2/P3/P4/P5/P6）需停下等用户确认后再进下一大阶段。
> ⛔ **北校区专属硬规则（2026-12-31 补充）**：本项目只做江西省上犹中学**北校区（老校区）**；**禁止任何子代理/联网调研/外部素材/生图提示词引入南校区（迎宾大道 199 号，2022 新校区）的平面图、航拍、照片、楼名、数据作参考、对照或调研结论**（含「用南校区做外观参考」）。每个任务必须自检并在报告写明「仅涉及北校区，未引用南校区资料」。详见 [`../../docs/north-campus-only.md`](../../docs/north-campus-only.md)。
> 🎨 口径条（布局/北校区/画风）：唯一源＝[../../README.md](../../README.md) 顶部口径条与 [../../docs/index.md](../../docs/index.md) §1，本文不复述；画风基准细则见 [../../docs/art-style.md](../../docs/art-style.md)。返工按阶段专项批次排期，不改变既有 PASS 的布局/功能验收记录。
> 📚 文档总索引/权威顺序：[`docs/index.md`](../../docs/index.md) · 报告目录说明：[`reports/README.md`](../README.md)。

## 状态图例

- `待开`：尚未开对话
- `复核中` / `进行中`：对话已开、执行中
- `PASS`：MainAgent 验收通过（子阶段轻检）
- `BLOCKED`：执行或验收失败，已记录原因等待处理
- `WAIT_USER`：大阶段收口/需用户拍板

## 总表（38 子阶段）

### P0 口径与基线冻结（3）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P0-1 | 口径封板复核 | [P0-1-口径封板复核.md](P0-1-口径封板复核.md) | — | 已做 | D1–D10 与三份文档口径条逐条复核；只写报告 | PASS |
| P0-2 | 基线实测 | [P0-2-基线实测.md](P0-2-基线实测.md) | P0-1 | 0.25 天 | `reports/relayout-baseline-2026-12-30.md`；build/xUnit/verify/headless/audit/FPS 原始读数 | PASS |
| P0-3 | 现状对照取证 | [P0-3-现状对照取证.md](P0-3-现状对照取证.md) | P0-2 | 0.15 天 | `relayout-before-01..06` 6 机位 + `-07-map` 地图（共 7 图） | PASS |

**P0 收口 → 停等用户确认**

### P1 布局真源 + 骨架（4）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P1-1 | 按北校区图量取 | [P1-1-按北校区图量取.md](P1-1-按北校区图量取.md) | P0-3 | 0.5 天 | `relayout-coordinates-freeze-2026-12-30.md` 坐标冻结表 v1.1（§9 裁决）+ 叠图 PNG | **PASS**（2026-12-30） |
| P1-2 | `CampusLayout.cs` 真源 | [P1-2-CampusLayout真源.md](P1-2-CampusLayout真源.md) | P1-1 | 0.5 天 | 新增无 Godot 依赖真源（21 建筑/17 场地/4 点位/5 路/2 门/6 折线+扩界）；MapRules/GameConstants/Ground_Collider 接线；build 0 错 | **PASS**（2026-12-30） |
| P1-3 | 骨架碰撞 | [P1-3-骨架碰撞.md](P1-3-骨架碰撞.md) | P1-2 | 0.25 天 | 停旧主轴碰撞；按冻结表建龙门路(46.98,3.11)/蓝田路(−4.46,3.11)/教学南步道(6.02,2.72)/门洞/21 楼占位碰撞；出生点 (46.98,1,31) 不卡 | **PASS**（2026-12-30） |
| P1-4 | 测试重钉 | [P1-4-测试重钉.md](P1-4-测试重钉.md) | P1-3 | 0.5 天 | 新增 `CampusLayoutTests`（22 条）；旧测试/P1a/Spike 走点表换新；build 0 错；SPIKE_PASS、P1A_PASS 1401；xUnit 899/900（1 条 defer:P2-3）；审计 8 红 defer:P3-1 | **PASS（接受挂账）**（2026-12-31） |

**P1 收口 → 4/4 子阶段 PASS（2026-12-31），用户已确认继续，进入 P2**

### P2 核心可进入建筑平移（8，含 P2-4R 修订；P2-1..P2-7 共 7 个编号）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P2-1 | 东门 + 传达室 + 门前地坪 | [P2-1-东门传达室地坪.md](P2-1-东门传达室地坪.md) | P1-4 | 0.5 天 | 旧南门组迁东门 (48.04,36.89)、开口 x[45.42,50.66]；传达室/柜台/家书/包裹迁 (53.10,34.00) 恢复碰撞；局部地坪补 z>35 缺口；东门走点+两联截图；旧南门无残留 | **PASS**（2026-12-31） |
| P2-2 | 三栋教学楼：外壳与立面 | [P2-2-三栋教学楼外壳与立面.md](P2-2-三栋教学楼外壳与立面.md) | P2-1 | 0.5 天 | 腾/鸿/汇落冻结位 (z=2.51)、面朝田径场；**外壳/立面严格按图压到 4.23–4.31m 深（重导优先，不保留 12m）**；单位阵；截图 | **PASS**（2026-12-31） |
| P2-3 | 三栋教学楼：室内与锚点 | [P2-3-三栋教学楼室内与锚点.md](P2-3-三栋教学楼室内与锚点.md) | P2-2 | 0.5 天 | `CLASSROOM_WALK 4/4`、`P1A_PASS`；教室样板间/走廊/门锚点 | **PASS**（2026-12-31） |
| P2-4 | 光明院：外壳、楼板、楼梯、走廊 | [P2-4-光明院外壳楼板楼梯走廊.md](P2-4-光明院外壳楼板楼梯走廊.md) | P2-3 | 0.5 天 | 宿舍落 (39.11,−34.45)、**24.65×2.52 严格按图**；`DormOrigin+偏移`；2F/4F 结构；截图 | **PASS**（2026-12-31） |
| P2-4R | 光明院修订：楼梯贴北墙 + 南侧通长走道（含清 Car_4/5/6） | [P2-4R-光明院楼梯贴北墙与南侧走道修订.md](P2-4R-光明院楼梯贴北墙与南侧走道修订.md) | P2-4（P2-5 BLOCKED 触发） | 0.5–0.75 天 | 用户拍板 1A/2A/3A：`Car_4/5/6` 隐藏+关碰撞；方案 A 落地（梯宽应急 1.10、井 3.08×1.10 z[-35.41,-34.31]、南带 z[-34.31,-33.49] 0.82m 通长）；`DORM2FR_WALK` 7/7 上 2F 跨井走通；定向 `P1A_PASS checks=66`；全量 P1a 被并行 UI 改动阻塞 | **PASS（定向；全量 P1a 待 UI 修复复跑）**（2026-12-31） |
| P2-5 | 光明院：房间、门厅、体积与锚点 | [P2-5-光明院房间门厅体积与锚点.md](P2-5-光明院房间门厅体积与锚点.md) | P2-4R | 0.5–0.75 天 | `DORM2F_WALK` 7/7（1F 南门→南带 0.82→梯脚→2F 平台→南带跨井→203 门→床南带）；`DORM2F_ROOM_WALK` 2/2、`DORM2F_WATER_WALK` 2/2、`DORM2FR_WALK` 6/6；203 西段 3.30×1.92（门洞 0.82×2.10，`BedWakeSpot` (28.15,3.05,−34.055) yaw0）、水房东端 x[45.800,51.135] 门洞 1.60×2.40、4F 404 门/线索/补给站/NPC/语义区全迁新址；定向 headless 144/144、xUnit 904/904、截图 `relayout-P2-5-dorm.png` | **PASS（定向；全量 P1a 待并行 UI 修复复跑；旧 dorm 审计 9 条挂 P5-1）**（2027-01-01） |
| P2-6 | 服务大楼（食堂，按图放大） | [P2-6-服务大楼食堂按图放大.md](P2-6-服务大楼食堂按图放大.md) | P2-5 | 0.75 天 | `cant_shell` 按图 14.75×12.03 L 形 ×8（2 层）(64.64,−15.91)；门/窗/桌椅可交互；`CanteenDoor` 断言 | **PASS**（2027-01-01 MainAgent 独立验收：Rebuild 0 error/31 warning、xUnit 905/905、定向 headless 188/188、CANTEEN_WALK 5/5、审计旧账 17 未新增、gates PASS；全量 P1a 仍挂并行 UI 修复） |
| P2-7 | 图书馆 | [P2-7-图书馆.md](P2-7-图书馆.md) | P2-6 | 0.5 天 | 图书馆落冻结中心 (−30.77,−9.41) L 形 20.77×6.79；进馆/书架/走点回归；截图 | **PASS（定向验收）**（2027-01-01 MainAgent 独立验收：Rebuild 0 error/31 warning、xUnit 906/906、定向 headless 105/105、LIBRARY_WALK 7/7、审计旧账 17 未新增、gates PASS；全量 P1a 仍挂并行 UI 修复；外壳重导 7 GLB 已确认接受） |

**P2 收口 → 7/7 子阶段 PASS（2027-01-01），用户已确认继续，进入 P3**

### P3 场地、景观与边界（8）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P3-1 | 主路网 + 标线 | [P3-1-主路网与标线.md](P3-1-主路网与标线.md) | P2-7 | 0.5 天 | 龙门路/蓝田路/教学南步道/环线视觉+碰撞对齐；东门斑马线；截图 | **PASS（定向验收）**（2027-01-01 MainAgent 独立验收：Rebuild 0 error/31 warning、xUnit 907/907、定向 headless 116/116、SPIKE_PASS built=1800、审计 8 条旧主轴/S15 旧账全部转绿 failures 17→9、gates PASS；全量 P1a 仍挂并行 UI 修复） |
| P3-2 | 田径场按图放大 | [P3-2-田径场按图放大.md](P3-2-田径场按图放大.md) | P3-1 | 0.75 天 | 重导 `playground_track_s63` **76.87×25.23**；`TrackCenter`=(0,0,20)；早操达标 | 待开 |
| P3-3 | 删未名湖 → 两池塘 + 桃李园 | [P3-3-删未名湖建池塘桃李园.md](P3-3-删未名湖建池塘桃李园.md) | P3-2 | 0.5 天 | 旧湖件/灯/体积/点位清零；两池塘+桃李园落位；截图 | 待开 |
| P3-4 | 西南体育组团场地 | [P3-4-西南体育组团场地.md](P3-4-西南体育组团场地.md) | P3-3 | 0.5 天 | 五人制+篮球场×2 场地/标线/球架；可走可用；不压西门 | 待开 |
| P3-5 | 停车场 → 非机动车棚 | [P3-5-停车场改非机动车棚.md](P3-5-停车场改非机动车棚.md) | P3-4 | 0.5 天 | 删 `ParkingLot` 与 7 辆车旧位；车棚落 (59.11,21.46)、13.39×25.43 | 待开 |
| P3-6 | 围墙 / 东门 / 西门 / 翻墙点 | [P3-6-围墙东西门与翻墙点.md](P3-6-围墙东西门与翻墙点.md) | P3-5 | 0.5 天 | 东门开口 x[45.42,50.66] z=36.89、**西门 x[−78.03,−74.73] z=35.72**；山脚折线为北界；4 breach 重排 | 待开 |
| P3-7 | 植被 / 路灯 / 窗光 | [P3-7-植被路灯与窗光.md](P3-7-植被路灯与窗光.md) | P3-6 | 0.5 天 | 6 处植被参数、21 盏路灯 4/4/4/4/3/2、窗光随楼；FPS ≥ 基线−2% | 待开 |
| P3-8 | P3 收口取证 | [P3-8-P3收口取证.md](P3-8-P3收口取证.md) | P3-7 | 0.25 天 | 6 机位图 + P1a 全程走点 PASS + FPS 复测记录 | 待开 |

**P3 收口 → 停等用户确认**

### P4 背景楼补齐（6）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P4-1 | 背景楼定稿表 | [P4-1-背景楼定稿表.md](P4-1-背景楼定稿表.md) | P3-8 | 0.25 天 | 15 栋定稿表 + 面数/材质/kit 预算 + 台账草稿 | 待开 |
| P4-2 | 教学 / 行政楼组 | [P4-2-教学行政楼组.md](P4-2-教学行政楼组.md) | P4-1 | 0.75 天 | 厚德/尚德/思德/知行 4 栋 GLB/collider/落位 | 待开 |
| P4-3 | 实验 / 综合 / 体育组 | [P4-3-实验综合体育组.md](P4-3-实验综合体育组.md) | P4-2 | 0.75 天 | 敏行/智华/体育馆/报告厅 4 栋 GLB/collider/落位 | 待开 |
| P4-4 | 宿舍生活组 | [P4-4-宿舍生活组.md](P4-4-宿舍生活组.md) | P4-3 | 0.5 天 | 同 kit 6 栋（向阳/红专/人才×2）+ 前进院；落位/截图 | 待开 |
| P4-5 | 环境小品 | [P4-5-环境小品.md](P4-5-环境小品.md) | P4-4 | 0.5 天 | 孔子雕像 + 车棚外壳 + 飞凤山（≤2k 面）；3 图 | 待开 |
| P4-6 | 资产收口 | [P4-6-资产收口.md](P4-6-资产收口.md) | P4-5 | 0.25 天 | 台账 SHA256/来源/许可；几何门控不升；全景图；性能对比 | 待开 |

**P4 收口 → 停等用户确认**

### P5 语义 / 文案 / UI 地图重接（6）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|---|
| P5-1 | 锚点与区域体积 | [P5-1-锚点与区域体积.md](P5-1-锚点与区域体积.md) | P4-6 | 0.25 天 | 全部锚点/区域体积接 `CampusLayout`；审计 failures=0 | 待开 |
| P5-2 | NPC / 人群 / 路线 | [P5-2-NPC人群与路线.md](P5-2-NPC人群与路线.md) | P5-1 | 0.25 天 | 7 名 NPC/人群/夜巡早操路线/DutyStation 重摆；不悬空不卡墙 | 待开 |
| P5-3 | 交互点 / 跑腿点 / 活动点 / 设施 | [P5-3-交互点跑腿点活动点设施.md](P5-3-交互点跑腿点活动点设施.md) | P5-2 | 0.5 天 | 6 ErrandSource + 4 活动点 + 电话亭/长椅/广播室/医务室等；可触发 | 待开 |
| P5-4 | 线索 / 道具 / 文案 | [P5-4-线索道具与文案.md](P5-4-线索道具与文案.md) | P5-3 | 0.25 天 | 4 线索点 + 道具/场景内容；旧方位词改东门/池塘；NarrativeLintTests 绿 | 待开 |
| P5-5 | 地图 / 罗盘 / 测试 | [P5-5-地图罗盘与测试.md](P5-5-地图罗盘与测试.md) | P5-4 | 0.5 天 | 地图地标=真源；罗盘/导航测试全绿；`relayout-P5-5-map.png` 不压字 | 待开 |
| P5-6 | 旧档兼容 + 全量验证 | [P5-6-旧档兼容与全量验证.md](P5-6-旧档兼容与全量验证.md) | P5-5 | 0.25 天 | 旧档失效回退东门+单测；verify.ps1 ALL PASS；audit failures=0 | 待开 |

**P5 收口 → 停等用户确认**

### P6 收口（4）

| 编号 | 子阶段 | 提示词文件 | 前置 | 估时 | 验收门摘要 | 状态 |
|---|---|---|---|---|---|---:|
| P6-1 | 全量四链实跑 | [P6-1-全量四链实跑.md](P6-1-全量四链实跑.md) | P5-6 | 0.3 天 | 四链+门控+性能全跑；与 P0 基线对照；收口读数表 | 待开 |
| P6-2 | 对照截图 | [P6-2-对照截图.md](P6-2-对照截图.md) | P6-1 | 0.25 天 | 6 机位+地图 after×7 与 before×7 配对；不压字 | 待开 |
| P6-3 | 文档收口 | [P6-3-文档收口.md](P6-3-文档收口.md) | P6-2 | 0.2 天 | README / scene-wiring-audit / 收口报告 3 份更新 | 待开 |
| P6-4 | 验收与提交 | [P6-4-验收与提交.md](P6-4-验收与提交.md) | P6-3 | 0.25 天 | 用户 Play 路线 + §5 12 项全绿；**仅用户同意后** `git commit -s`，不 push | 待开 |

**P6 收口 → 停等用户确认（项目完成）**

## 大阶段收口清单（MainAgent 用）

| 大阶段 | 子阶段数 | 收口停等 | 收口时必须交给用户的东西 |
|---|---:|---|---|
| P0 | 3 | 是 | 基线报告（build/xUnit/verify/headless/audit/FPS）+ 7 张 before 图 |
| P1 | 4 | 是 | 坐标冻结表 + 叠图 + `CampusLayout` + 新测试/走点 PASS + 审计挂账清单 |
| P2 | 7 | 是 | 东门/三教学楼/光明院/服务大楼/图书馆 截图 + `CLASSROOM_WALK 4/4`、`DORM2F_WALK 4/4` |
| P3 | 8 | 是 | 6 机位 P3-8 图 + P1a 全程走点 + FPS 复测 + P3 遗留清单 |
| P4 | 6 | 是 | 背景楼定稿表 + 资产台账（SHA256）+ 全景图 + 性能对比 |
| P5 | 6 | 是 | 地图面板实拍 + 全量 verify ALL PASS + 旧档回退单测 + P5 遗留 |
| P6 | 4 | 是 | 收口读数表 + before/after 对照 + 收口报告 + 用户 Play 签字 + commit（经同意） |

## 更新记录（由 MainAgent 维护）

- 2026-12-30：创建 38 份提示词 + 本总表 + `ACCEPTANCE.md`；全部状态初始化为待开（P0-1 待复核）。
- 2026-12-30：开启 P0-1 复核的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P0-1 提示词全文；等待完成与验收。
- 2026-12-30 P0-1 PASS：初核 BLOCKED（D6 翻墙四点不一致、README/D8 版本号 v1.1、草案 bounds/步道数字冲突）；MainAgent 修订计划 / README / 相关提示词（D6 统一为北侧林带1+东门南侧1+西侧1=西门+东南1；版本统一 v1.2；核心区草案 x∈[−56,58]/z∈[−58,34]；南侧步道≥3m），同一对话复验 PASS；`reports/relayout-stages/P0-1.md` 已追加复验小节（初核原样保留）。未动生产代码/资产/测试，未 commit。P0-1 非阻断观察（P4-3 智华楼草案西缘 −58 越核心区 −56、敏行/智华与体育馆/报告厅示意 AABB 各 1m 贴叠）已转 P1-1 按图校核。
- 2026-12-30：开启 P0-2「基线实测」的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P0-2 提示词全文；等待完成与验收。
- 2026-12-30 P0-2 PASS：build 0 error / 30 addon warning（src/devtools 0）；xUnit 878/878；`tools/verify.ps1` ALL PASS（`SPIKE_PASS built=1819 … on_floor=True`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1384`、`SCENE_AUDIT_PASS checks=250 na=1 failures=0`）；代码几何 hits=1 不升；本地路径 PASS（files=3164）；桌面 `--p22-perf` Medium 24.06ms / High 29.38ms（`--p1perf` Medium 27.77ms / High 30.49ms）；RMX5010 N/A（未连接）。`P1A_PASS 1381→1384` 经核为 12-29 同机日志即 1384，旧记录滞后，无回归。只写 `reports/relayout-baseline-2026-12-30.md`、`reports/relayout-stages/P0-2.md` 与根下 baseline 日志（.gitignore 忽略），未动代码/资产，未 commit。
- 2026-12-30：开启 P0-3「现状对照取证」的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P0-3 提示词全文；等待 7 张 before 图与报告。
- 2026-12-30 P0-3 PASS：7 图齐全可读（`reports/relayout-before-01-gate.png` … `-07-map.png`，统一本机桌面钳制分辨率 1564×1021；与 P0-2 `_perf_probe.png` 同口径；P6-2 复拍沿用同分辨率）；其中 06 湖面改用 `lake-far` 既有远景机位（原 K2 机位被近景 NPC 遮挡），01 校门机位保留既有橙红面片现状并如实登记；新增只读辅助 `devtools/RelayoutBeforeShot.cs` + `devtools/DevToolsEntry.cs` +5 行分派（纯追加，不改既有逻辑）；`src/` 零改动；`python tools/check_local_paths.py` 与 `check_no_code_geom.py` 通过（hits=1 不升）。P0 大阶段 3/3 子阶段完成，**按 D10 停等用户确认后再开 P1-1**。
- 2026-12-30：用户确认「继续」，P0 收口通过；开启 P1-1「按北校区图量取」的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P1-1 提示词全文（追加 P0-1 §7.2 观察校核与 P0-3 devtools 改动保留说明）；等待冻结表 v1.0、叠图与报告。
- 2026-12-30 P1-1 PASS：冻结表 v1.1（`reports/relayout-coordinates-freeze-2026-12-30.md`，§9 记录用户裁决 U1–U7）+ 叠图 1986×1142 + 复现脚本 `reports/relayout_measure.py` + 报告。复跑脚本退出 0、§2.4 六条全 PASS、32/32 与草案有差异；比例尺 0.194112 m/px（汇文楼 123.64px=24m）；田径场 76.87×25.23 @(0,20)、服务大楼 14.75×12.03 L 形 @(64.64,−15.91)、全图 180.14×95.89m。**用户裁决：地面按图扩到 188m 宽；全部建筑含进深严格按图（可进入楼按冻结轮廓重导/压缩，不保留旧 12/14m 进深）**。MainAgent 已把计划升 v1.3、重写 P1-2 提示词、同步 P1-3/P1-4，并给 P2–P6 全部 31 份提示词加「P1-1 裁决补丁」；README/ARCHITECTURE/scene-wiring-audit 口径条待 P1 收口时同步 v1.3 数字。
- 2026-12-30：用户确认「按上犹中学北校区地图来」后，开启 P1-2「CampusLayout.cs 真源」的豆包「新工作任务」对话（标题「P1-2 CampusLayout.cs 真源开发」，URL `chrome://doubao-chat/chat/38462879539884034`，本地运行 + DormitoryNotes 项目已确认选中），已发送 P1-2 提示词全文；等待 `CampusLayout.cs` 真源、接线与报告。
- 2026-12-30 P1-2 PASS：新增 `src/World/CampusLayout.cs`（938 行，55,407 B，无 `using Godot`；21 建筑/17 场地/4 点位/5 路/2 门/6 折线，与 `relayout_measure.py` 逐项比对 0 差）；`MapRules` 公开名不变、World* 改 x[−112,76]/z[−58,44]；`GameConstants` 出生点 (46.98,1.0,31.0) yaw0 + EastGate 6 常量；`CampusSpike.cs` Ground_Collider 扩为 188×179 @(−18,−45.5)（视觉地面仍旧 120×170，P3-1 铺装）。MainAgent 复跑：build 0 error / 30 warning；xUnit 失败 10 / 通过 868 / 878（旧坐标断言，交 P1-4）；check_no_code_geom hits=1 不升；check_local_paths PASS。冻结表 §3.2 表头 18→17 笔误已改。未 commit。
- 2026-12-30：开启 P1-3「骨架碰撞」的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P1-3 提示词全文；等待旧主轴停用、新碰撞盒与报告。
- 2026-12-30 P1-3 PASS：`CampusSpike.cs` +208/−13：旧 `MainRoad_Collider` 原位换龙门路（x[45.425,48.535] z[4.28,36.89]）；新增 `RelayoutSkeleton`（`LanTianRoad_Collider`+`LanTianRoad_North_Collider` 扣孔子底座角、`TeachingSouthWalk_Collider` 2.72m、东/西门 4 侧柱、`RelayoutBld_*` 21 栋 23 盒、`RingRoad_Placeholder` 仅参考点）；停用旧主轴路面视觉调用、停用旧东西墙 6 体+旧传达室/家书/包裹 4 体（CollisionLayer=0+shape.Disabled）。新增临时探针 `devtools/RelayoutP13Probe.cs`+`DevToolsEntry.cs` 6 行。MainAgent 复跑：build 0 error/30 warning；探针 64.6s `P13_RESULT PASS`（spawn on_floor drift=0，5 段走点全达，33/33 check）；xUnit 仍 10 红；旧走点 `P1A_FAIL checks=1384 failures=3`、审计 8 红（旧主轴视觉）逐条登记交 P1-4/P3-1；gates PASS。未 commit。已给 P1-4 提示词追加「P1-3 交接」块并增白名单。
- 2026-12-30：开启 P1-4「测试重钉」的豆包「新工作任务」对话（工作区 DormitoryNotes，本地运行），已发送 P1-4 提示词全文；等待测试重钉、走点恢复与报告。
- 2026-12-31 P1-4 PASS（接受挂账）：新增 `tests/CampusLayoutTests.cs`（22 Fact 全绿，覆盖 counts/bounds/不重叠/通道宽/教学不压田径场/关键尺寸/主线连通/MapRules 等同/§2.4 六关系/新增要素/早操 16.76s≤30s）；`MapGeometryTests` 12 条重钉、`NavigationBearingTests` 2 条重钉、`P1aSelfTest` +17 条骨架对账、`CampusSpike.Waypoints` 11 点新主线、删除临时探针与 6 行分发、`SpikeSelfTest.Pass()` 加 on_floor 收紧。MainAgent 复跑：build 0 error/30 warning；xUnit 失败 1（`NavigationFloorTests.IndoorGate...`，`defer:P2-3`）/通过 899/900；headless 87.4s：`SPIKE_PASS built=1817 waypoints=11 walked=119.6m time=18.4s on_floor=True`、`DORM2F_WALK 4/4`、`CLASSROOM_WALK 4/4`、`RELAYOUT_SKELETON ... route_ok=True`、`P1A_PASS checks=1401`；审计 8 红 `defer:P3-1` 未新增；gates PASS。README/ARCHITECTURE/scene-wiring-audit 口径条同步 v1.3/冻结表 v1.1。**P1 大阶段 4/4 完成，停等用户确认。**
- 2026-12-31：用户回复「继续」，确认进入 P2。MainAgent 重写 P2-1 提示词（按冻结表东门开口 x[45.42,50.66]、门线 z=36.89、中心 (48.04,36.89)，纳入 P1-3 交接：恢复 GuardRoom/Counter 碰撞并同步 P1a、视觉地面 z>35 缺口需局部地坪补、不重启旧 BuildRoadMarkings、EastGate_Jamb 占位替换需同步断言、白名单含 CampusLayout 非冻结锚点/MapRules.GuardRoom*/P1aSelfTest/audit/tests）。开启 P2-1「东门 + 传达室 + 门前地坪」的豆包「新工作任务」对话（URL `chrome://doubao-chat/chat/38462286063771650`，本地运行 + DormitoryNotes 项目 Value true，已处理 1 秒），已发送 P2-1 提示词全文（8070 字符）；等待截图与报告。
- 2026-12-31 P2-1 PASS：东门组（P22 门楼+SouthGate_* 门柱/横梁/铁栅/名碑/灯/地坪/冷天光）迁冻结位中心 (48.04,36.89)、开口 x[45.42,50.66]、宽 5.24；传达室 4×3×2.6 + 柜台 + 家书/包裹迁 Gatehouse (53.10,34.00) 并恢复 active 碰撞（old-layout 停用由 10→6，只剩旧东西墙）；新增 `EastGateGroundPatch` 局部地坪 x[34.04,62.04] z[35,36.89]；`MapRules.GuardRoom*`→51.10/32.50/4/3；`MapGeometryTests` 重钉 1 条、`CampusLayoutTests` +1 Fact；`P22GateShot --p22-eastgate` 两联截图（左门外/右门内，3140×1021，首拍碎片查明为 PlayerAvatar 重显遮挡，修复后重拍）。MainAgent 复跑：build 0 error/30 warning；xUnit 失败 1（defer:P2-3）/通过 900/901；headless 85.3s：`SPIKE_PASS`、`RELAYOUT_SKELETON active=355 route_ok=True`、`P1A_PASS checks=1406`；审计仍 8 旧红无新增；gates PASS。挂账：传达室与非机动车棚重叠 2.69×1.67m→P3-5；旧围墙/南墙洞/旧西东墙→P3-6；旧南门护身符→P5-4；标线/全地面→P3-1。未 commit。
- 2026-12-31：MainAgent 重写 P2-2 提示词以落实用户「进深也严格照图压成 4–5m」裁决：三栋冻结 AABB（汇文 21.68,2.51 24.00×4.23；鸿文 −4.37,2.51 24.43×4.31；腾文 −30.30,2.51 23.99×4.23），优先 Blender 源压缩+`export_kit.py --no-tex` 重导覆盖既有 teach shell GLB（白名单允许 `art\src\teach`、`assets\art\models\teach`），保持单位阵、节点/资产名不变；窗/空调/雨棚/装饰随壳重排、碰撞随冻结 AABB；室内件留 P2-3；截图须隐藏 PlayerAvatar。开启 P2-2「三栋教学楼：外壳与立面」的豆包「新工作任务」对话（URL `chrome://doubao-chat/chat/38463049524286722`，本地运行 + DormitoryNotes Value true，已处理 5 秒），已发送 P2-2 提示词全文（8965 字符）；等待外壳重导/截图与报告。
- 2026-12-31 P2-2 PASS：三栋教学楼落冻结位腾→鸿→汇 (z=2.51)、面朝田径场，主楼 6 件薄壳视觉 AABB z[0.43,4.62]（4.19m）、鸿文 z[0.40,4.24]/腾文 z[0.43,4.20]，均在冻结 AABB 内；11 个 teach GLB 以 `export_kit.py --no-tex` 覆盖重导（全部 `textures=0 images=0`，SHA256 与报告逐项一致）；窗/空调/钟/壁柱/腰线/两翼玻璃与楼名牌随壳重排；碰撞 24×4.23 / 24.43×4.31 / 23.99×4.23，`_teachingScaleRoot` 单位阵；`Path_Teaching` z 4.36–7.36、窄缝 1.72/1.84、南步道 2.72。MainAgent 复跑：build 0 error/30 warning；xUnit 失败 1（`NavigationFloorTests.IndoorGate...`，defer:P2-3）/通过 901/902；headless 86.7s `SPIKE_PASS`、`RELAYOUT_SKELETON ... active=355 route_ok=True`、`P2-2_TEACH ... root_identity=True paths=True/True/True`、`P1A_FAIL checks=1412 failures=1`（旧教室样板间室内断言 defer:P2-3）；审计仍 8 旧红无新增（defer:P3-1）；gates PASS；两联截图 3140×1021（SHA256 97bfd388…）目检三栋同框可辨、薄壳无旧体量残留。挂账：`Path_Teaching` 旧 z=−54 `Multimesh.CustomAabb` 兼容段→P3-1（随 AUD-452 删）；旧 V1 树列遮挡→P3-7。未 commit。
- 2026-12-31：P2-2 PASS 后，MainAgent 重写 P2-3 提示词（12,488 字符）：按 P2-2 新薄壳（4.23–4.31m 冻结深 / 视觉主体 3.53m 深）重排三栋室内；列明 `BuildingWithDoor` 默认 3.2m 门厅隔墙在薄壳里堵死、旧 `teach_partition` 22.8×11.4 / `teach_hall_ceiling` 14.8×11.7 / `teach_stairs` 6.18×4.5×1.5、`ClassroomPilot` 旧 7.8×11.2m 与 24 桌 24 椅、`Teach1F_Floor` 旧 23.4×11.4、6 走廊体积 + 6 门卫旧位、`ClassroomEntrance`/`ClassroomDoorKey` 旧锚点等现状；允许重导室内专用资产（不改 P2-2 已验收 11 个外观 GLB），要求 xUnit `NavigationFloorTests.IndoorGate...` 与 P1a 教室样板间/地板旧挂项闭环、`P1A_PASS failures=0`，并加新南门/新教室截图 `reports\relayout-P2-3-classroom.png`；白名单增加 `src\Core\NavigationRules.cs`、`tests\NavigationFloorTests.cs`、室内 art 源/GLB 路径。开启 P2-3「三栋教学楼：室内与锚点」豆包「新工作任务」新对话（URL `chrome://doubao-chat/chat/38463023525926658`，标题「三栋教学楼室内与锚点提示词」，本地运行 + DormitoryNotes Value true，已处理 6 秒并开始读资料）已发送提示词全文；等待室内重排、旧红闭环、截图与报告。
- 2026-12-31 P2-3 PASS：三栋教学楼 1F 室内迁入冻结薄壳：汇文整层教室净 23.14×2.93×2.85（锚点 (21.68,0,2.315)；南门→0.9m 小门厅→1.0×2.1 内门；24 桌 24 椅=12 列×2 排、两跨真窗 x 11.08/13.68、`Teach1F_Floor` 新薄板 23.14×0.1×2.93、`ClassroomDoorKey` (21.68,0,2.66)/`ClassroomEntrance` (21.68,0,5.15)）；6 走廊体积+6 门卫按新薄壳落位（1F y 0–2.85/2F 3.10–5.95），三栋旧 20m 占位盒停用（building_boxes 20/23）；5 件室内 GLB 以 `export_kit.py --no-tex` 重导（全部 `textures=0 images=0`，SHA256 与报告一致），P2-2 11 个外观 GLB 哈希 11/11 未变，`teach_stairs` 不再实例化（nodes 1817→1816）。MainAgent 复跑：build 0 error/30 warning；xUnit **903/903 全过**（旧 `NavigationFloorTest.IndoorGate...` 转绿）；headless 81.8s exit0：`SPIKE_PASS built=1816`、`CLASSROOM_WALK 4/4` 新址 `(21.68,0.90,5.30)→(20.34,0.85,1.65)`、`RELAYOUT_SKELETON ... active=361 building_boxes=20/23 route_ok=True`、`P2-2_TEACH ... root_identity=True`、**`P1A_PASS checks=1418`**；审计仍 `checks=242 failures=8` 原 8 条旧红无新增（defer:P3-1）；gates PASS；两联截图 3140×1021 目检合格。挂账：旧 `TreeKitV2` 4 棵树落入 1F 净空（截图只读隐藏）→P3-7；1F 其余 6 窗暗背板 + `PorchLintel_Teach` 横穿 4 窗→立面/窗光收口阶段（P3-7 及后续）；2F 无楼板/楼梯碰撞暂不可达（`teach_stairs` 留盘不实例化）；基座草带/铺装→P3-1。未 commit。
- 2026-12-31 P2-4 派单：P2-3 PASS 后重写 P2-4 提示词（11,941 字符 / 18,548 B）：按冻结光明院 (39.11,−34.45) 24.65×12×2.52（4 层 12m 沿用）重排宿舍外壳/楼板/楼梯/走廊，明确旧 `DormitoryBuilding` 20×12×12 @(16,0,−85)、`dorm_shell_real_s57`/`dorm_upper_floors`/`dorm_floor_stairs_real_s57`/`dorm_4f_corridor_details` 世界烘焙、`BuildingWithDoor` 旧 `hallDoorCenterX=8.0`/`hallUpperOpenX=(20.3,25.8)`/默认 3.2m 隔墙、Dorm1F_Floor 19.4×11.4、2F 4 块板+楼梯/护栏、3F/4F 10 mesh 与两跑楼梯、4F 细节旧 z≈−83、外立面 20 窗/10 空调/窗光等；P2-5 房间/门厅/语义区/门锚点/补给站明确留后不动；要求停用 `RelayoutBld_GuangMing_Collider` 占位（预计 building_boxes 20/23→19/23），xUnit 全绿、旧宿舍审计红逐条挂 `defer:P5-1`、旧 2F 走点/203/水房断言红挂 `defer:P2-5`，产出两联截图 `reports\relayout-P2-4-dorm.png`，白名单含 `art\src\dorm`/`assets\art\models\dorm`。开启 P2-4「光明院：外壳、楼板、楼梯、走廊」豆包「新工作任务」新对话（URL `chrome://doubao-chat/chat/38462954049701634`，标题「光明院建筑相关提示词」，本地运行 + DormitoryNotes Value true，已处理 7 秒）已发送提示词全文；等待光明院薄壳重排、截图与报告。
- 2026-12-31 P2-4 PASS：光明院迁冻结址 (39.11,−34.45) **24.65×12×2.52** 薄壳；碰撞 AABB x[26.79,51.44] z[−35.71,−33.19]、净空 24.05×1.92；外壳/屋面板/20 窗/外立面 14 组件/1F 地板 24.05×1.92/2F–4F 楼板/三段楼梯（11 级、顶 2.75、41.59°、梯井 3.08×1.4）/梯口护栏/4F 细节/廊灯全部落新址；停用 `RelayoutBld_GuangMing_Collider`（building_boxes 19/23、active=360）；10 件 dorm GLB 以 `export_kit.py --no-tex` 重导（SHA256 全匹配、textures=0 images=0）；P2-2/P2-3 资产与 `CLASSROOM_WALK 4/4` 不回归。MainAgent 复跑：build 0 error/30 warning；xUnit **904/904**；headless 84.4s：`SPIKE_PASS built=1816`、`RELAYOUT_SKELETON route_ok=True`、`P2-4_DORM ... OK`、`P1A_FAIL checks=1434 failures=4`（全为旧 2F/203 走点断言 defer:P2-5）；审计 `checks=240 failures=10`＝原 8 条 P3-1 旧红 + `AUD-286`/`AUD-809`（defer:P5-1）；gates PASS；两联截图 3140×1021 目检合格。挂账：P2-5 室内/门厅/语义区/门锚点/补给站仍在旧位、1F hallDepth=0 待 P2-5 重建；旧审计 2 条→P5-1。未 commit。
- 2026-12-31 P2-5 派单：P2-4 PASS 后重写 P2-5 提示词（12,579 字符 / 19,300 B）：基于 P2-4 薄壳净空 24.05×1.92（x[27.085,51.135] z[−35.41,−33.49]）、楼面 0.01/3.0/6.0/9.0、梯井 x[30.385,33.465] z[−35.15,−33.75]、东段走廊 x[34.185,51.135]；明确旧 5.3×3.4 房/3.4m 水房放不进 1.92m 净深，要求 1F 门厅/楼梯前室（删旧 Vestibule、门厅/楼梯语义区、`DormitoryDoor`/`DormitoryZone`）、2F 203/水房/走廊沿长轴重排（保留 203 房根/床/家具/水房 3 柜/瓷砖带/语义区）、4F 404 门/线索、`DormSuppliesStation`/`NPC_Logistics` 新址，全部 `Area_Dorm*` 与存档回归；要求 `DORM2F_WALK 4/4` 新路线、headless exit0 `P1A_PASS failures=0`、xUnit 全绿；旧 2F/203 4 条 P1a 红由本阶段解挂，旧宿舍审计红继续挂 P5-1；产出 `reports\relayout-P2-5-dorm-interior.png`；白名单含室内 dorm 资产与 `P25DormInteriorShot`，不动 P2-4 已验收结构 GLB（仅重导 `dorm_hall_trim` 去掉旧 Vestibule 等室内件）。开启 P2-5「光明院：房间、门厅、体积与锚点」豆包「新工作任务」新对话（URL `chrome://doubao-chat/chat/38463069770856194`，标题「光明院相关内容」，本地运行 + DormitoryNotes Value true，已处理 8 秒）已发送提示词全文；等待室内重排、走点/存档闭环、截图与报告。
- 2026-12-31 P2-5 提示词已按 P2-4R 实际几何（梯宽 1.10、井 3.08×1.10 z[−35.41,−34.31]、南带 0.82 中心 −33.90、203 西段 3.30×1.92 门在东墙南带段 0.82m、水房东端 x[45.800,51.135] 5.335×1.92、`BedWakeSpot≤0.90`）重写；P2-5 状态改为「待重派」。豆包桌面 CU 多次 `DEADLINE_EXCEEDED`，暂未能开新对话；提示词与工作区已就绪，CU 恢复后按本文件全文派发。
- 2026-12-31 P2-4R DONE（MainAgent 直接实施；豆包桌面 CU 持续超时未能新开对话）：方案 A 落地并因 1.20 梯宽实测卡栏板端角（`DORM2FR_WALK` 2/7、3/7 两次失败）按应急条款收窄为 **梯宽 1.10**：井 3.08×1.10 x[30.385,33.465] z[−35.41,−34.31]、梯 z 心 −34.86、南带 z[−34.31,−33.49] 净宽 0.82 中心 −33.90；2F 四板（S 24.05×0.82@−33.90、W 3.30×1.10@−34.86、N 16.95×1.10@−34.86、E 0.72×1.10@−34.86）、3F/4F 五板（W 3.30×1.92@−34.45、S 3.08×0.82@−33.90、E 16.95×1.10@−34.86、N 16.95×0.82@−33.90、StairPlatform 0.72×1.92@−34.45）、井栏 −35.37/−34.35、栏板 −35.38/−34.34、公告板 (33.825,3.95,−33.51)yaw180、灯 z−34.45；重导 4 件 GLB（floor_stairs 490592B `72928c04…`、upper_floors 301668B `c3880d98…`、stair_flight 150940B `0ac2403e…`、dressing 573580B `e94437e6…`，全 images=0；其余 6 件哈希不变）；`Car_4/5/6` 隐藏+关碰撞（节点留树）。验证：xUnit 904/904；定向 headless `P1A_PASS checks=66`、`DORM2FR_WALK start=(39.11,0.90,-33.90) end=(46.74,3.85,-33.90) max_y=3.85 waypoints=7/7 fell=False`、`SPIKE_PASS built=1816`；build 0 error/31 warning（+1 为并行 `src\UI\MenuItem.cs` CS0108）；audit `checks=238 failures=12`（+AUD-283/284 旧宿舍判据挂 P5-1，AUD-286/809 同挂；旧 8 主轴挂 P3-1）；gates PASS；截图 `reports\relayout-P2-4R-dorm.png` 3140×1021。**全量 P1a 在 TestP1eHud 因并行 UI 改动 `MainMenuPanel/Box/Title` 缺失崩溃，未完成；旧 4 条 P2-5 断言未改待 UI 修复后复跑确认**。报告 `reports\relayout-stages\P2-4R.md`。P2-5 提示词待按 1.10/0.82 新几何重写后再派。
- 2026-12-31 P2-5 BLOCKED → 用户拍板 1A/2A/3A：① 清车只移挡路的 `Car_4/5/6`（其余 4 辆+旧停车场留 P3-5）；② P2-4 按**方案 A** 修订：梯井/楼梯贴北内墙（z 心 −34.81，梯宽 1.20 → z[−35.41,−34.21]；井口 3.08×1.20），2F/3F/4F 楼板重切「南带通长 z[−34.21,−33.49] 0.72m + 西段全进深 3.30×1.92 + 东翼全进深 16.95×1.92 + 平台 x[33.465,34.185]」；③ P2-5 的 203 床允许 `BedWakeSpot` 1.28→≤0.90（床沿 x 靠北墙，不嵌墙）。新增修订提示词 `reports\relayout-prompts\P2-4R-光明院楼梯贴北墙与南侧走道修订.md`（17,174 字符 / 26,393 B），授权修改 `CampusLayout` P2-4 派生常量（`DormStairWellDepth 1.40→1.20`、`DormStairCenterZ −34.45→−34.81`、`DormStairWellMinZ −35.15→−35.41`、`DormStairWellMaxZ −33.75→−34.21`，追加南带派生锚点）、`CampusSpike` P2-4 结构、`build_dorm_compact_p24.py` 与 3 件 GLB（`dorm_floor_stairs_real_s57`/`dorm_upper_floors`/`dorm_stair_flight`）重导、P1a P2-4 断言+新增 `DORM2FR_WALK` 走点；应急允许梯宽缩 1.10（南带 0.82m）须报告实测；不得改冻结外壳/其他 GLB/P2-5 室内项/并行 UI·boot 改动。等 P2-4R PASS 后重写 P2-5 提示词并重派。
- 2026-12-31 P2-5 BLOCKED：对话未实施（生产代码/资产/测试净改动 0，仅报告 `reports\relayout-stages\P2-5.md`），复跑基线同 P2-4（build 0/30、xUnit 904/904、P1A_FAIL 1434/4、audit 240/10、gates PASS）。三处结构冲突：① 旧停车场 `Car_4/5/6`（南排 z−32.5 车身长 4.3）侵入光明院 1F 净空，探针自南门 (39.11,0.90,−34.05) 向西 1.8m 被 `Car_5/Body_Body` 挡死在 x=37.28（清停车场属 P3-5）；② P2-4 楼梯 1.20m 宽居中，两侧净 0.33m＜0.70m 胶囊，梯脚 x≈30.1 在西、南门 x39.11 在东，探针在梯东 x33.9 被 `StairStepBody_11` 挡死，1F 被切成两段；③ 2F 净深 1.92m、西段 3.30×1.92 被井隔断不可达，侧位房净深≤1.12m，水房需 1.25m、203 床+站位需 2.105m（沿 x）/1.95m（沿 z），东翼只有最东端 1 个全进深房位，两房放不下。待用户拍板：清车授权；P2-4 修订方案 A（梯/井贴北墙 + 南侧 0.72m 通长走道，203 西段 3.30×1.92、水房东端 5.335×1.92，推荐）或 B（楼梯反向 + 2F 井北缘 0.80m 过桥板）；203 床 `BedWakeSpot` 1.28→≤0.90 或床沿 z 嵌墙 1.5cm 的口径。
- 2027-01-01 P2-5 PASS（定向；MainAgent 直接实施；豆包桌面 CU 仍 `DEADLINE_EXCEEDED`/`CONTEXT_CLOSED` 未新开对话，用户「你继续」连续授权）：203 迁西段 x[27.085,30.385] z[−35.41,−33.49] 3.30×1.92，东墙北段实墙 1.10、南带门洞 z[−34.31,−33.49] 0.82×2.10；东墙门套 4 件（`dorm_room203_trim.glb`，AUD-521 转绿）；床 root (28.15,3.41,−34.935) yaw−90、wake 局部 0.88→世界 (28.15,3.05,−34.055) yaw0；床头柜 (29.62,3.00,−35.10)、海报 (28.60,4.45,−35.404)；旧书桌/衣柜/书架/值日角/门扇因 3.30×1.92 未迁（报告 §2.1）。水房迁东段 x[45.800,51.135]（室内 x[45.900,51.135] 5.235×1.92），西墙 x=45.800..45.900 门洞 z[−35.25,−33.65] 1.60×2.40（墙垛各 0.16）；5 段瓷砖（含西墙 F/L/R 垛 2 段）+门套 4 件重导；水槽 center (48.5175,3.0,−35.135)、3 台 Basin x 47.2175/48.5175/49.8175、洗衣盆 (50.45,3.0,−34.05)、门牌 (45.70,4.44,−34.45) yaw−90；晾衣绳未迁（报告 §2.2）。1F 旧 `Dorm1F_Vestibule_N/E` 视觉隐藏+旧碰撞删除，`dorm_hall_trim.glb` 不重导；404 门用父偏移 (+25.455,0,+48.55) 到 (51.075,9.0…,−34.45)，牌/灯/线索 (50.975,11.45,−34.45)/(49.875,11.6,−34.45)/(50.45,9.0,−34.45)；补给站组偏移 (+22.2,0,+45.2)（桌 43.2/44.8,−30.4），NPC_Logistics (45.65,0.85,−29.65)；DormitoryDoor (39.11,0,−32.70)、DormitoryZone (39.11,3,−29.5) 28×6×10；Hall (38.95,1.5,−33.90) 3.90×3×0.82、Stairwell (33.45,1.475,−34.45) 7.10×2.95×1.92、Room (28.735,4.5,−34.45) 3.30×3×1.92、Water (48.5175,4.5,−34.45) 5.235×3×1.92、Corridor (38.1425,4.5,−34.45) 15.515×3×1.92。新导 5 GLB：room203_shell 103844 `674f443b…` / skirt 40076 `99f107b8…` / water_shell 80380 `e03e4a7b…` / water_finish 140748 `9ef3a9fe…` / room203_trim 51560 `e1af069c…`；源脚本 `art\src\dorm\build_dorm_interior_p25.py` 与 `dorm_interior_p25.blend`。验证：build 0 error/31 warning、xUnit 904/904、定向 headless（临时 `P25_ONLY=1` 已删）`P25_ONLY_DONE checks=144 failures=0`、`DORM2F_WALK 7/7`、`DORM2F_ROOM_WALK 2/2`、`DORM2F_WATER_WALK 2/2`、`DORM2FR_WALK 6/6`、`SPIKE_PASS built=1792`；audit `checks=233 failures=17`＝旧主轴 8 + 旧 dorm 9（AUD-281×2/283/284/286/291/301×2/809，挂 P5-1；AUD-521 已绿）；gates PASS；截图 `reports\relayout-P2-5-dorm.png` 3140×1021 `4099cb3f…`。全量 P1a 仍被并行 UI `TestP1eHud` 崩溃阻塞，未回滚并行文件。报告 `reports\relayout-stages\P2-5.md`。下一步 P2-6 待确认。
- 2027-01-01 P2-6 派单：重启豆包后主桌面接管恢复；在 DormitoryNotes 项目内新建对话 chrome://doubao-chat/chat/38463218248568322（标题「P2-6 服务大楼（食堂）重排」，DormitoryNotes 工作区 + 本地运行），已发送 P2-6 提示词全文（9,755 B，已修正冻结中心 (64.64,−15.91)/L 形 14.75×12.03 并加入 P2-5/并行 UI/全量 P1a 挂账与工具链交接）。对话已开始执行（已处理 12 秒，工具步骤「列出美术相关内容」）；等待 P2-6 报告。
- 2027-01-01 P2-6 对话自报 DONE（共用时约 45 分钟）：新对话输出摘要称 cant_shell 14.75×12.03×8.00 L 形 2 层、中心 (64.64,−15.91)，6 个 cant GLB --no-tex（images=0），1F 4 桌 8 凳/3 灯/打饭窗/门/早餐窗/便当柜/高三办公室迁新址，窗阵 22 樘；自报 Rebuild 0 error、xUnit 905/905、定向 headless 181/181、CANTEEN_WALK 5/5、审计旧账 17 未新增、gates 绿；三张截图与 
eports/relayout-stages/P2-6.md 已落盘（报告 22,898 B，主图 3,951,970 B）。全量 P1a 仍挂并行 UI TestP1eHud。**待 MainAgent 独立验收**。
- 2027-01-01 P2-6 PASS（MainAgent 独立验收）：重跑 Rebuild 0 error / 31 warning（并行 UI 基线）；xUnit 905/905；临时定向门控（已恢复 P1a 原文件，最终树 0 个门控）P26_ACCEPT_DONE checks=188 failures=0，CANTEEN_WALK 5/5、DORM2FR_WALK 6/6、DORM2F_ROOM_WALK 2/2、SPIKE_PASS built=1792、RELAYOUT_SKELETON colliders=387 active=366 building_boxes=17/23 service_placeholders_disabled=2 route_ok=True；审计 SCENE_AUDIT_PASS checks=233 failures=17 全为 P2-5 旧账（主轴 8 + 旧宿舍 9），无 P2-6 新增红；gates CHECK_NO_CODE_GEOM_PASS hits=1、CHECK_LOCAL_PATHS_PASS files=3164；6 个 cant GLB 实测字节/SHA256 与报告一致且 images=0 textures=0；三张截图实测字节/SHA256 与报告一致并目检（2 层 L 形外壳/室内桌凳可见；南侧树遮挡字牌与打饭窗已知挂 P3-7）。全量 P1a 仍被并行 UI TestP1eHud 阻塞挂账。可进入 P2-7（待用户确认）。
- 2027-01-01 P2-7 派单：在 DormitoryNotes 项目新建对话 chrome://doubao-chat/chat/38462633671545090（标题「P2-7 图书馆重排」，DormitoryNotes 工作区 + 本地运行），已发送 P2-7 提示词全文（5,442 B；按冻结表修正为图书馆中心 (−30.77,−9.41)、东西向 L 形 20.77×6.79、AABB x[−41.15,−20.38] z[−12.80,−6.01]；加入 P2-6 PASS / 并行 UI 禁改 / 全量 P1a 挂账 / 审计 17 旧账基线 / 工具链交接）。对话已开始执行（已处理 12 秒，「继续处理任务中」）；等待 P2-7 报告。
- 2027-01-01 P2-7 DONE 与 PASS（MainAgent 独立验收）：对话 53 分 29 秒自报 DONE，已按冻结 L 形重导外壳 7 GLB（--no-tex，images=0）并落位中心 (−30.77,−9.41)；重跑 Rebuild 0 error / 31 warning、xUnit 906/906、临时定向门控（已恢复 P1a 原文件，最终树 0 门控）P27_ACCEPT_DONE checks=105 failures=0、LIBRARY_WALK 7/7、DORM2FR_WALK 6/6、DORM2F_ROOM_WALK 2/2、CANTEEN_WALK 5/5、CLASSROOM_WALK 4/4、SPIKE_PASS built=1799、RELAYOUT_SKELETON colliders=399 active=376 building_boxes=15/23 library_placeholders_disabled=2 route_ok=True；审计 checks=233 failures=17 全为旧账无新增；gates PASS；7 GLB/源文件/三张截图哈希与报告一致并目检；超字面白名单的 lib 外壳重导依 P1-1 补丁②/P2 先例接受。P2-1..P2-7 收口完成，停在 P2 收口门待用户确认后再派 P3-1。
- 2027-01-01 P3-1 派单（用户确认继续 P3）：在 DormitoryNotes 项目新建对话 chrome://doubao-chat/chat/38462433837184770（标题「P3-1 主路网+标线任务说明」，DormitoryNotes 工作区 + 本地运行），已发送更新后的 P3-1 提示词全文（12,802 B：加入 2027-01-01 执行交接与冻结道路参数——龙门路 x=46.98 宽3.11 z4.28→36.89、蓝田路 z=−4.46 宽3.11 x−41.15→45.42、教学南步道 z=6.02 宽2.72 x−42.32→33.78、继春路/风通路示意、环线折点；指出 P2-7 PASS/P2 收口、P1-3 碰撞已建视觉未接、新馆南侧蓝田路草地待铺；目标把 8 条旧主轴/S15 审计旧账 AUD-402/715/724/725/717/451/552/732 转绿使审计 17→9，白名单补 audit/DevToolsEntry/P31RoadShot，定向验证口径与工具链交接）。对话已开始执行（已处理 8 秒，「继续处理任务中/正在思考」）；等待 P3-1 报告。
- 2027-01-01 P3-1 DONE 与 PASS（MainAgent 独立验收）：对话 1 小时 8 分 7 秒自报 DONE；新路网（龙门路5件/蓝田路14件/继春路6件/风通路3件/教学楼南步道30件+6 apron/校友广场20件/环线21件/Ground 2115件）视觉与 P1-3 碰撞对齐，东门 6 道斑马线+停止线迁位；独立复跑 Rebuild 0 error/31 warning、xUnit 907/907、临时定向门控（已恢复 P1a 原文件，最终树 0 门控）P31_ACCEPT_DONE checks=116 failures=0、SPIKE_PASS built=1800 waypoints=11、DORM2FR 6/6、CANTEEN 5/5、LIBRARY 7/7、DORM2F_ROOM 2/2、CLASSROOM 4/4、RELAYOUT_SKELETON colliders=399 active=376 route_ok=True；审计 SCENE_AUDIT_PASS checks=241 failures=9，8 条旧主轴/S15 旧账 AUD-402/715/724/725/717/451/552/732 全部转绿，余 9 条均旧宿舍挂 P5-1；gates PASS；4 张截图字节/SHA256 与报告一致并目检；无 site 资产改动。遗留见报告 §6。可进入 P3-2（待用户确认）。
- 2027-01-02 文档审查整改（全 docs-only，未触代码/资产；工作树基线 HEAD `ee8a563`）：新增 `docs/story-canon.md` 剧情现行口径速览并登记 docs/index §1/§3；给 5 篇过时剧情/目标文档加「已被取代」横幅（p7-3e-mainstory-outline、p8-5-decision、p8-7-3e-dialogue-review、full-playthrough-npc-2026-12-08、GOAL-reference-parity）；P5-4 提示词补旧词 grep（湖心/环湖/驳岸/栈桥）并扩白名单 `ClueSystem.cs`/`EndingContent.cs`（线索名与 E5 结局文案的旧湖口径改池塘）；open-decisions P8 行补状态链；README 建模政策节 B0–B6 流水账精简；docs/index「P2 7/7」改「P2 8/8」；ARCHITECTURE docs 计数 14→15。
- 2027-01-02 校名统一（用户拍板，第二项整改）：`GameConstants.SchoolName` 由虚构「临江县第一中学」改为「上犹中学」（与北校区蓝本/封面一致）；`ChapterRules` 章首过场简称、`tests/NarrativeLintTests` 真源断言与禁用词表（新增「临江县」）同步；全量 xUnit **907/907** 复跑全绿；门资产校训刻字（gate.py「求实」）未重导。docs/story-canon §1、docs/index §2 已回写。
- 2027-01-02 CI audit 门销账制（用户拍板，第三项整改）：本地推送 `f4d0279` 后确认 CI「Scene wiring audit」因旧宿舍 9 条挂账（failures=9→退出码 1）必红（`ee8a563` 同因，非新回归）；按 P7-3 销账制将 ci.yml 审计步改为「已知挂账白名单断言」（PASS 行在 + na=1 + failures 与 FAIL 行数一致 + 无 AUD-281/283/284/286/291/301/809 之外新失败），P5-1 清账后收回退出码门控。docs/index §2 已登记。
- 2027-01-02 全量 P1a 挂账解除（第四项整改）：修复 `devtools/P1aSelfTest.cs` 两处夹具漂移——①`TestP1eHud` 主菜单标题节点 `Box/Title→Box/TitleBlock/Title|Subtitle`（ee8a563 主菜单重制）；②P2g 手动存档传送位 `(16,1,-77)→(39.11,1,-31.2)`（P2-5 光明院新门锚 16m 半径）。全量 headless **`P1A_PASS checks=1471`**、`verify.ps1 ALL PASS`；`tools/verify.ps1` 同步两处跟更（DORM2F_WALK 4/4→N/N 全过正则；审计门与 ci.yml 同步销账制白名单）。**后续阶段验收直接跑全量 P1a，临时定向门控口径作废。**
- **待派单（画风返工开放项，art-style §5）**：既有主角/NPC/旧景观（角色资产、旧树列、旧灯柱、旧植被等）若与启动画面写实基准冲突，是否纳入画风返工专项以用户派单为准——派 P3-2 或后续批次时需用户明确；未派单前任何子阶段不得顺手改角色/植被资产。
- （后续每验收完一个子阶段，在这里追加一行变更摘要，并更新对应行状态。）
