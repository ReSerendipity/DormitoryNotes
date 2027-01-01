# 交付前验收报告（2026-11-07）

- **对象**：DormitoryNotes-Godot（Godot 4.7.2 mono + C#，P0 spike）
- **验收 HEAD**：`33fdce9`（`feat(props): 补齐源仓 21 盏路灯中缺失的 11 盏可见灯柱/灯头`；代码最后一条，其后仅文档提交 `e9e25da`＋本报告）
- **终版补验后 HEAD**：`d9cd664`（7 条补验修复见 §九，代码最后一条）
- **定点复验后 HEAD**：`8c90ca7`（5 条定点复验见 §十，代码最后一条）
- **AUD-551 转真后 HEAD**：`b0fbd63`（见 §十六；审计 `checks=156 na=2 failures=0 groups=43/43`）
- **P5 坏灯补齐后**（见 §十七）：审计 `checks=157 na=2 failures=0 groups=43/43`、P1a `983`
- **二轮复核后 HEAD**：`e120c99`（见 §十八；审计 `checks=159 na=2 failures=0 groups=43/43`、P1a `1042`、单测 `538`）
- **构建口径**：`DOTNET_ROOT=%USERPROFILE%\.dotnet`，`dotnet build DormitoryNotesGodot.csproj -t:Rebuild`（D11）
- **试玩证据**：
  - 首轮：`C:\Users\<user>\TODO\reports\playtest-2026-11-07\report.md` + `shots/`
  - 复测：`C:\Users\<user>\TODO\reports\playtest-2026-11-07\report-retest.md` + `shots-retest/`
- **P5 视觉批证据**：`C:\Users\<user>\TODO\reports\scene-props-batch\p5-*-2026-11-07.png`（不入库）

## 一、迁移完成度

| 阶段 | 内容 | 收口读数（当时提交原文） | 状态 |
| --- | --- | --- | --- |
| P1a 核心骨架 | 数据/规则直迁、存档系统、事件总线、主循环、运行栈骨架、headless 自检 | xUnit 86、headless 57 | 已实施 |
| P1b 玩家层 | `PlayerController` / `LocomotionRules` / `StaminaCalculator` / 手电筒 / 交互射线 / 边界碰撞 | 129/129 · 264 · `waypoints=5` | 已实施并经追溯确认 |
| P1c 世界层 | 区域体积、宿舍/教学楼/湖/门、昼夜时间接线、8 个可交互件、存档接线 | 211/211 · 323 · `waypoints=5` | 已实施并经追溯确认 |
| P1d NPC 层 | `StudentNPC` 六态、巡逻、保安、人口导演、禁足、对话系统、怪物 AI | 239/239 · 356 · `waypoints=5` | 已实施并经追溯确认 |
| P1e UI 层 | HUD 六件 + HUDManager、对话/设置/存档/背包/结局/主菜单/暂停面板 | 322/322 · 467 · `waypoints=5` | 已实施并经追溯确认 |
| P1f 呈现/生产摆放 | 昼夜四路渲染写回、灯件生产摆放、门锚点/区域体积/存档半径、雾粒子重做、音频三件 | 354/354 · 506 · `built=41` | 已实施并经追溯确认 |
| P2 内容管线 + 场景接线 | 27 项内容资产物化、幂等 upsert、六名命名 NPC、物品目录/背包、跑腿/社交、六处取物点、20 条情报 | 477/477 · 718 · `built 41→47→53` | 已实施并经追溯确认 |
| P4 测试移植/阻塞补齐 | 552 个 Unity 扩展用例对账；`SleepRules` + `DormBed` 直迁清零 19 条阻塞测试 | 477→520 · 718→738 · `built=53` | 已实施并经追溯确认 |
| P3 审计链 | Godot headless 等价审计链 42/42 组 | `checks=54 / na=20 / failures=0` · `groups=42/42` | 已实施并经追溯确认 |

宿舍 2F 室内批（五阶段，全部单条提交）：

| 阶段 | 内容 | 状态 |
| --- | --- | --- |
| 阶段 1 | 楼体与通行（1F 门厅→楼梯→2F 走廊） | 已落地 |
| 阶段 2 | 203 房、玩家床、外部床覆层（零碰撞）、AUD-281/291 转真 | 已落地 |
| 阶段 3 | 水房、三台盥洗柜、门套/墙裙，AUD-301 转真 | 已落地 |
| 阶段 4 | `Area_Dorm2F_Corridor` 语义区 + 2 盏常亮走廊灯，AUD-441/495/521 | 已落地 |
| 阶段 5 | AUD-501 NA 文案按源仓语义修正（非转真） | 已落地 |

P5 视觉批（本次收口）：

| 项 | 提交 | 结论 |
| --- | --- | --- |
| 雾与 Unity 口径对齐 | `b6f11a2` | 体积雾关闭，改回非体积指数雾；density/color 1:1 直写 |
| 路灯灯位与数量 | `ae18760` | 主干道 4→10 盏交错（x=±4.333、11m 间距按比例映射）；range 9、色温 (1,0.88,0.68)、无阴影 |
| 路灯可见件补齐（11 盏） | `33fdce9` | 环湖 4 + 操场/停车场 4 + 宿舍/教学楼前 3 复用同一 `Lamp()` 几何；零碰撞，AUD-432 精确计数 10→21 |
| 水面 | `fa69898` | UV 漂移接线到共享 `MaterialOverride`；补源仓 tint `(0.95,0.98,1)` |
| 建筑内部置景 | `b6dc54b` | 水房补晾衣绳 4 件 + 「水房」门牌；公共区其余对照后不补 |
| 南端边界外侧过渡（D14） | `6f17101` | 隐形墙外补 0.75m 中性土坎 + 土台（零碰撞），撞墙不再是无理由空气墙 |

## 二、四条基线（HEAD `33fdce9`，2026-11-07 实测原文）

### 1. 全量重建

```text
DormitoryNotesGodot -> C:\Users\<user>\TODO\DormitoryNotes-Godot\.godot\mono\temp\bin\Debug\DormitoryNotesGodot.dll

已成功生成。
    0 个警告
    0 个错误
```

### 2. 单元测试（显式 tests 项目）

```text
已通过! - 失败:     0，通过:   526，已跳过:     0，总计:   526，持续时间: 261 ms - DormitoryNotesGodot.Tests.dll (net8.0)
```

### 3. headless 自检

```text
SPIKE_PASS built=929 waypoints=5 walked=101.3m time=15.6s final_pos=(15.3280945, 0.850943, -77.07007) on_floor=True
P1A_PASS checks=949
```

### 4. 场景接线审计

```text
SCENE_AUDIT_PASS checks=150 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a 断言 `922 → 949`（+27：复测修复断言、P5 视觉批断言与 11 盏路灯补件断言），
审计 `checks` 保持 150、`na` 保持 6、`failures` 保持 0；`SPIKE_PASS` 走点 5/5、101.3m、`on_floor=True` 零退化。

## 三、审计 `checks/na/failures/groups` 与 6 条 NA 归属

- `checks=150`（PASS 计数，不含 NA）
- `na=6`
- `failures=0`
- `groups=43/43`
- `unimplemented=0`

| NA | 归属组 | 原因（审计原文） |
| --- | --- | --- |
| AUD-402 | SurfaceTextures | CC0 外链贴图集（需下载 6 张 CC0 贴图：ambientCG Tiles038/Asphalt009/Concrete030/Bark004/PaintedMetal003、Poly Haven brown_mud_03，待网络条件允许；本轮不引资源） |
| AUD-501 | IndoorGuardClearance | 室内门卫巡逻净空（6 名室内门卫 waypoint 须落在教学楼走廊体积 XZ 内（源仓 L1515-1549）；spike 未摆入门卫，保持 NA） |
| AUD-512 | Audio | 音频素材槽（素材槽空（不引音频资源纪律），静音/增益逻辑照常） |
| AUD-551 | AssetImport | 资源导入规格（Godot 无 .meta 导入规格；纹理/模型资产尚未引入（不引资源纪律）） |
| AUD-571 | BakedChineseFont | 烘焙中文字体（Godot 用默认字体渲染；无 TMP 烘焙字体资产（引擎差异）） |
| AUD-582 | PostFx | 三档后处理 Profile（Godot 无 Unity PostFx Volume/Profile/PostProcessLayer；实现为 EnvironmentManager 对单一 Environment 按压抑值连续插值雾密度/雾色/环境光，无 Earth/Glow 参数、无三档权重；源仓语义＝3 Profile（PP_Daily/Suppressed/Horror）+ 3 个全局 Volume + 起点权重全零 + PostFxMoodDriver 三引用；三档后处理是否移植归入 D6 渲染档，未决） |

## 四、已修缺陷清单（2026-11-07 首轮试玩 8 条 + 复测 6 条，按严重度）

> 2026-11-04 r4 轮已在 P1a 收口前处理，见 [p1a-closeout-2026-11-02.md](p1a-closeout-2026-11-02.md) §3。

### 高（影响主流程）

| # | 缺陷 | 结论 | 提交 |
| --- | --- | --- | --- |
| 1 | 读档不还原玩家坐标（两槽复现） | 已修：运行时角色接存档/读档复位 + 2 条回归断言；旧档缺坐标保持当前位置 | `ef2e598`、`202580a` |
| 2 | 首次切全屏不缩放（1280×720 画在左上） | 已修：切模式后强制窗口尺寸同步 + 3 条断言 | `155a154` |
| 3 | 校园南侧无边界，可走进纯黑虚空 | 已修：南带外沿不可见 `StaticBody3D` + P1g 断言；本轮再补土坎可见收边 | `5e85f9c`、`6f17101` |

### 中

| # | 缺陷 | 结论 | 提交 |
| --- | --- | --- | --- |
| 4 | 设置/存读档面板透出暂停文字 | 已修：两面板底板改不透明 | `c41ba09` |
| 5 | 调试键 B（床位传送）失效 | 已修：同帧只取一次键沿 | `08fc767` |
| 6 | 清晨直射光过曝、Bloom 偏强 | 已修：05:00–07:00 太阳强度改 `t²` 缓升，D6 Bloom 原样 | `76cc55b` |
| 7 | 2F 水房语义区未生效（HUD 仍显示 DormitoryHall） | 已修：1F 门厅体积按源仓 `FloorHeight` 压到 3.0m，不再越层压顶 2F | `8f2101e` |
| 8 | 多处灰白块状体 | 已修：定位为地面雾粒子纯白 billboard，改径向软边 sprite | `109b268` |

### 低 / 观察

| # | 缺陷 | 结论 | 提交 |
| --- | --- | --- | --- |
| 9 | DEBUG 覆盖层与任务弹窗叠字 | 已修：覆盖层 y=110→230 | `2e16100` |
| 10 | HUD 分辨率读数不跟随窗口 | 已修：逐帧读取根窗口真实尺寸 | `11e1fb9` |
| 11 | 自动存档 toast 时间标签错误 | 已修：显示时取当前游戏时间并就地刷新 | `f461906` |
| 12 | 南端外侧景观简陋 | 已修（P5/D14）：中性土坎 + 土台收边 | `5333783`、`6f17101` |
| 13 | 旧档槽 3 一次极远坐标/纯黑 | **未改代码**：连续读 20 次未复现，登记 D15 待观察 | `ce952b0` |
| 14 | 贴墙整屏纯色 | **不修（复核）**：源仓 capsule radius / 近裁剪 / FOV 语义一致，属正常观感 | 见 D13，无代码改动 |

## 五、P5 视觉批改前/改后肉眼差别与证据

| 项 | 改前 | 改后 | 截图（`reports/scene-props-batch/`） |
| --- | --- | --- | --- |
| 雾 | Godot 体积雾（density 0.013、随压抑值拉深渊色），带灯光散射 | 非体积指数雾，昼 0.005 / 夜 0.013、压抑 +0.13；白天远景略更干净，夜间无灯柱散射 | `p5-fog-before/after-day/night-2026-11-07.png` |
| 路灯 | 4 盏（x=±4，z=-15/-25/-35/-45），range=14，光池大而暖 | 10 盏（x=±4.333，5×2 交错，11m 间距按 89/62 比例映射），range=9、峰值 1.2、无阴影；夜间灯杆更密、单灯光池更小更克制 | `p5-lamps-before/after-day/night-2026-11-07.png` |
| 路灯补件 | 11 处（环湖 4/操场停车 4/宿舍教学前 3）此前**既无灯杆也无点光**（复核代码：当时只有主干道 10 盏 + 走廊/门厅灯，并非“只有光斑”），广场与南门视角空旷 | 复用同一 `Lamp()` 补齐灯柱/灯头并沿用 range 9、色温 (1,0.88,0.68)、无阴影；广场昼/夜可见 6 根（环湖 4 + 宿舍门前 2），南门向北可见操场/停车场 4 根 | `p5-extra-lamps-before/day/night-2026-11-07.png`、`p5-extra-lamps-south-day/night-2026-11-07.png` |
| 水面 | 漂移从未生效（材质挂在 `MaterialOverride`，旧代码只查 surface material） | 漂移接线到共享实例（dy>0.0005、dx/dy≈0.35 由断言证明）；补 tint `(0.95,0.98,1)`；静帧肉眼几乎无差 | `p5-water-before/after-day/night-2026-11-07.png` |
| 室内 | 水房洗衣盆后无晾衣绳、门洞上方无门牌 | 晾衣绳 4 件 + 布 + 「水房」门牌（FontSize 48/PixelSize 0.004 ≈0.19m）；走廊侧可正读 | `p5-interior-washroom-before/day/night-2026-11-07.png`、`p5-interior-washroom-sign-day-2026-11-07.png` |
| 南端 | 撞无形墙，墙外只有裸地面/夜色 | 隐形墙外 0.75m 土坎 + 土台（零碰撞），白天可见连续地表收边，夜间只留暗色轮廓 | `p5-south-edge-before/day/night-2026-11-07.png` |

## 六、已知偏离与待拍板项

- **D11（受阻）**：per-user SDK 10.0.403 可构建；系统只有 8.0.28 运行时、无 SDK 8；按用户决定不下载 SDK 8。
  `.tres` 落盘继续挂 D11 之后（D8）。
- **D14（已实施）**：雾/路灯/水面/室内四项与 11 盏路灯补件均已落地。源仓全表 21 盏全部可见：
  主干道 10（`ae18760`）+ 环湖 4/操场停车 4/宿舍教学前 3（`33fdce9`）。落位映射：
  环湖按宿舍前广场 (16,-70) r9 / 源仓环湖广场 r21 同比例（源仓 +z=北 → spike -z=北，z 取反）；
  操场/停车场沿用主干道线性映射（x 6/9、z 以校门 -55→0 拉伸 89/62）；
  宿舍/教学楼前按门位相对偏移直落。源仓 2 盏坏灯（主干道西段 i=3、停车场侧）已于
  2026-11-08 补齐坏灯态（§十七）：只灭灯子物体、灯头无自发光，杆/灯头/碰撞不变。
  水面源仓本身无法线/透明/反射，Godot 侧同样只做 tint + UV 漂移；
  水房洗衣盆与第三台盥洗柜 0.36m 叠压为源仓同口径，已知偏离但一致。
- **D15（待观察）**：旧档槽 3 一次极远坐标/纯黑，连续读档 20 次未复现；再出现时保留 `save_3.json`、DEBUG 整屏与前后位置/物理日志。
- **场景摆件三条（已决定：无源仓依据则不摆，非待办）**：
  1. 教学楼内部家具/走廊内景：spike 教学楼为实心 Box，只有 1F 3.2m 门厅，无走廊/2F 体积可落；
  2. 宿舍公共区座椅/室内公告：源仓 `InteriorKit` 公共区只有走廊灯与门槛石，无座椅/公告件；
  3. 水房外其他细节件：源仓水房可直译件（晾衣绳/门牌）已补，无其他件可搬。
  以上明确不摆，不作为遗漏或待办反复提出。
- **D6（已实施）**：2026-11-06 只补 Bloom；2026-11-07 P5 补齐雾/灯位/水面/室内，未改 Bloom 参数。
- **D10（保持现状）**：课代表右向 13.8m 残差属 spike 压缩布局缺二号楼/步道的已知残差，不硬补。
- **D13（不修）**：贴墙整屏纯色复核为源仓语义一致，不改相机/碰撞。

## 七、启动方式（本机口径）

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"

# 构建（唯一验证口径；slx 为空，必须用 csproj）
& "$env:USERPROFILE\.dotnet\dotnet.exe" build DormitoryNotesGodot.csproj -t:Rebuild

# 单元测试（必须显式 tests 项目，裸跑 dotnet test 会走空 slnx 假绿）
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests\DormitoryNotesGodot.Tests.csproj

# headless 自检（必须看到 SPIKE_PASS 5/5 且出现 P1A_PASS；退出码 0 不足以判定）
godot --headless --path . --quit-after 30000

# 场景接线审计
godot --headless --path . --quit-after 30000 -- --audit

# GUI Play
godot --path .
```

Godot 可执行文件：`C:\Users\<user>\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`。

## 八、当前已知限制

1. **构建**：`DormitoryNotesGodot.slnx` 是空 `<Solution>`，`dotnet build/test` 必须显式指向 csproj/tests 项目；否则会出现「找不到可还原的项目」并假绿。
2. **SDK**：本机无 SDK 8；`godot --build-solutions` 需设 `DOTNET_ROOT`，且 headless 编辑器会驻留，需追加 `--quit`。
3. **资源纪律**：零外部美术/音频资源；历史 6 条 NA 中 4 条（AUD-402/512/551/571）曾受此约束，均已转真。
4. **水面**：无法线/透明/反射（源仓亦无），只有 tint + UV 漂移；静帧不可辨，动画由断言证明。
5. **路灯**：源仓 21 盏已全部可见（10 主干道 + 11 补件）；但环湖/操场/停车场的落位是语义锚替位（广场 r9、线性映射、门位偏移），非源仓坐标逐点原样；源仓 2 盏坏灯已复刻坏灯态（§十七，AUD-616）。
6. **室内**：教学楼无室内几何，只有 1F 门厅；宿舍 2F 仅 203 房、水房与走廊。
7. **雾**：Godot 与 Unity 同为指数雾 `exp(-density·d)`、density 同为 1/m，0.005/0.013 可 1:1；源仓无高度雾、无体积雾。
8. **D15**：旧档槽 3 偶发极远坐标为未复现观察项。
9. **试玩覆盖缺口**：早餐时段实际取餐、1F 门厅→楼梯→2F 走廊完整步行、告辞按钮运行时回归未覆盖（注入转向稳定性所限，非代码判定）。
10. **D13**：贴墙时整屏纯色属源仓语义一致的正常观感，未改。

## 九、终版补验修复（2026-11-07 第二轮，7 条）

> 起始 HEAD `7907bce`；一条一提交、一条一推送，每条跑满四条基线。全部完成 HEAD `d9cd664`。

| # | 现象 | 根因 | 改法 | 断言 | 提交 |
| --- | --- | --- | --- | --- | --- |
| 1 | 早餐窗口按 E 无提示，任务停在 0/1，07:33 自动转上课 | 早餐 `Frame` 交互体 x 11.05..11.35 完全落在食堂实心 `Building()` 碰撞箱 x≥11 内，交互射线先命中墙 | 按源仓 (35.3,0,22)「墙外表面留 5cm 缝」口径，组落 x=10.8，Frame 占 10.65..10.95，整体在碰撞箱外 | 窗口前真实射线首个命中 `Frame` 且父节点=取物点；`InteractionSystem` 锁定目标；E 沿沿能推进任务；打饭窗 (9.25,-49.65) 净空断言保持 | `8425db9` |
| 2 | `LightsOut` 后 1.5–2h 理智 100→0/Breaking，无提示/惩罚/晕倒 | 查源仓：`DarknessDrain` 0.45/s×darkness、5s tick、仅未 shelter 掉；`SanityManager` clamp 0 只有分档/事件；`CurfewSystem` 无理智后果 | **不改代码**：源仓本身即「掉光但无后果」，与 spike 一致，非缺陷；D5「理智归零不中途结束」保持 | 无（源仓对照结论） | 无 |
| 3 | 告辞首次点击无效，第二次才关闭 | 对话打开未释放鼠标捕获，首击落在捕获态中心而未命中按钮 | `OnStarted` 释放光标捕获、`OnEnded` 回捕，与 `PausePanel` 同口径（headless 以 `CursorReleased` 语义位断言） | 打开即释放、收尾回捕；既有「二次告辞」断言保留，单次点击关闭 | `66f37d7` |
| 4 | 05:32/08:19/12:47 路灯灯头常亮 | 灯头共享 `LampGlow` 材质全天 `EmissionEnabled`；`DayNightLighting` 只写 `Light` 强度，不控发光盒 | 收集 `LampGlow` 共享材质，`ApplyStreetlights` 同步切换 `EmissionEnabled` | 白昼 Emission 关且灯头几何仍可见；深夜 Emission 开 | `6a106fe` |
| 5 | 夜拍近地面悬空白色模糊圆斑 | 地面雾粒子 billboard + 竖直 1m 发射盒，片元浮在地面之上 | 改 `PlaneMesh` +Y 水平面片、竖直 `EmissionBoxExtents` 0.05、落点 y=0.06 | `BillboardMode=Disabled`、`Orientation=Y`、extents (2.5,0.05,2.5)；近景夜拍 before/after 留档 | `aa2d116` |
| 6 | 灯杆可穿过、无碰撞 | 源仓 `BuildStreetlight` 的 `Post` Cylinder **hasCollider:true**（∅0.18×4m） | 补 21 根 `CylinderShape3D`（r0.125×h4.2，与杆几何同径，不挡走道） | AUD-615 计数 21；走点仍 5/5、101.3m、`on_floor=True` | `7c3a36a` |
| 7 | 1F 楼梯前室位置标签显示 `Outside` | 前室（x 6.35..13.2、z −84..−82.5）此前不在任何语义卷内 | 按源仓 `InteriorKit.BuildStairwell`（stairwellKind+fromFloorIndex）补 `DormitoryStairwell/floor=0`，竖直压到 y∈[0,3] 不与 2F 重叠 | 站立判定入栈、`IsInDormitorySaveZone`、可手动存档；AUD-441 已知区含前室且恰好 1 个、未识别=0 | `d9cd664` |

### 九-1、四条基线（HEAD `d9cd664` 实测原文）

```text
DormitoryNotesGodot -> ...\.godot\mono\temp\bin\Debug\DormitoryNotesGodot.dll

已成功生成。
    0 个警告
    0 个错误
```

```text
已通过! - 失败:     0，通过:   526，已跳过:     0，总计:   526，持续时间: 188 ms - DormitoryNotesGodot.Tests.dll (net8.0)
```

```text
SPIKE_PASS built=929 waypoints=5 walked=101.3m time=15.6s final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
S4_SAVEZONE 1F stair kind=DormitoryStairwell floor=0 zone=True canSave=True
P1A_PASS checks=957
```

```text
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a 断言 `949 → 951 → 953 → 955 → 957`（逐条新增），审计 `checks 150 → 151`（新增 AUD-615 灯杆碰撞），`na` 保持 6、`failures` 保持 0、`groups` 保持 43/43；走点零退化。

### 九-2、跳过项

- **#2 夜间室外理智耗尽**：与源仓一致（掉光但无晕倒/强制回房/提示/中途结束），非缺陷，不新增代码，不新增待拍板项。

### 九-3、剩余风险

1. **#1** 早餐窗口断言用固定探针位（9.3,1.7,-41，朝 +X），若后续再移动窗口/楼体，需同步更新探针与净空断言。
2. **#4** 共享发光材质按节点名含 `Lamp` 收集；未来新增非 `Lamp` 命名的发光件不受昼夜控制，需扩收集规则。
3. **#5** 贴地面片从极低贴地视角仍可能出现薄片侧视边，属观感残余，未引入透明遮罩。
4. **#6** 灯杆碰撞半径与几何同径（0.125），贴杆走位余量小；实测走点未受阻。
5. **#7** 前室语义区按压高 y∈[0,3]；若未来 2F 在该 XZ 增加落地区，需复核体积重叠。
## 十、定点复验修复（2026-11-07 第三轮，5 条）

> 起始 HEAD `605db57`；一条一提交、一条一推送，每条跑满四条基线。完成 HEAD `8c90ca7`。

| # | 现象 | 根因 | 改法 | 断言 | 提交 |
| --- | --- | --- | --- | --- | --- |
| 1 | 按 E 取到早餐、背包可见，但「前往食堂吃早餐」始终 0/1，07:37 按未完成切上午课 | 源仓 QuestManager 只对食堂入口 `_canteenDoor` 做 2.5m 半径判定（到点即完成，非取餐/食用）；早餐窗口距入口 4.0m（spike 10.8/−41 ↔ 10.5/−45，与 Unity 35.3/22 ↔ 35.45/26 同构） | 不加玩法改动；补真实 QuestManager 端到端断言，把「窗口取餐不结算、抵食堂入口完成」钉死 | 07:00 下发任务且目标=食堂入口；窗口取餐位（4.0m>2.5m）不结算；入口（≤2.5m）完成 1/1；07:30 切课后不回退重发 | `8280a1b` |
| 2 | 07:02/07:31 草地上白色模糊圆斑仍在 | 不是灯头 Emission（已关），是 `BuildFogParticles` 的 `ExtFog_Ground_Campus` 贴地雾粒子；源仓 ground fog 常开、无昼夜控制，spike 把它摆在路灯旁 | `DayNightLighting` 收集名字含 `ExtFog` 的 `GpuParticles3D`，与灯头共用昼夜开关显隐（观感修正，非源仓直译） | 白昼 `Visible=false`、深夜 `Visible=true`（成对） | `e728061` |
| 3 | 灯头白昼底色偏米黄 | 灯头合并用暖色 `LampGlow` 材质，Albedo 本身是米黄；源仓灯头底材 `PaintedMetal`（基色 0.92/0.93/0.95），暖光由独立 Glow 盒承载 | 新增 `GeometryKit.GlowWithBase`：中性底 + 暖 Emission，共享缓存；不引贴图资源 | 白昼 Emission 关且 Albedo=0.92/0.93/0.95；深夜 Emission 开 | `09cce79` |
| 4 | `DormitoryStairwell` 体积已加，读数仍 `DormitoryHall` | `AreaStack` 原「最后进入」语义：在相邻体积边界，胶囊同时压住门厅与前室，门厅可能仍在栈顶 | `IArea` 增 `Priority`（`AreaVolume` 按 AABB 体积反比推算），`Top` 取 Priority 最大、同优先级仍取最后进入；门厅体积未删/未缩 | 边界 (8,1,-82.3) 判 `DormitoryStairwell/floor=0`；站门厅仍 `DormitoryHall/floor=0`；2F 走廊仍 `DormitoryCorridor/floor=1`；3 条 AreaStack 单测 | `8c90ca7` |
| 5 | 上楼梯在台阶处被挡、9.4m 不再变化 | 手工站位/朝向导致；headless 真实物理走点复走通过 | 不改代码 | `DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.16) max_y=3.85 waypoints=4/4 fell=False` | 无 |

### 十-1、四条基线（HEAD `8c90ca7` 实测原文）

```text
已成功生成。
    0 个警告
    0 个错误
```

```text
已通过! - 失败:     0，通过:   529，已跳过:     0，总计:   529 - DormitoryNotesGodot.Tests.dll (net8.0)
```

```text
SPIKE_PASS built=929 waypoints=5 walked=101.3m time=15.6s final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.16) max_y=3.85 waypoints=4/4 fell=False
S4_SAVEZONE 1F stair-boundary kind=DormitoryStairwell floor=0
P1A_PASS checks=964
```

```text
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a `957 → 964`（+7），单测 `526 → 529`（+3 条 AreaStack 用例），审计保持 151/na=6/failures=0/groups 43/43；走点 `SPIKE 5/5`、`DORM2F_WALK 4/4` 零退化。

### 十-2、跳过项

- **#1 早餐任务计数**：源仓语义为「抵达食堂入口即完成」，取餐/食用不推进；spike 与源仓同构，非缺陷（仅补断言）。
- **#5 上楼梯被挡**：headless `DORM2F_WALK 4/4` 通过，判定为手工站位/朝向卡顿，非缺陷。

### 十-3、剩余风险

1. **#1** 入口半径 2.5m、窗口距入口 4.0m 均照源仓；若产品上希望「取餐即完成」，属改判据，应进待拍板清单后再动。
2. **#2** 雾显隐按节点名含 `ExtFog` 收集；未来新增其他命名的地面雾不受控。
3. **#3** 合并灯头为近似实现：夜间是整个灯头发光，而非源仓独立小 Glow 盒；受限于不引贴图资源。
4. **#4** `Priority = 体积反比` 是 spike 扩展（源仓为最后进入）；极端同体积或三层嵌套时仍需复核排序。

## 十一、定点复验修复（2026-11-07 第四轮，1 条）

> 起始 HEAD `ef79fc7`；一条一提交、一条一推送，跑满四条基线。完成 HEAD `dc169e9`。

| # | 现象 | 根因 | 改法 | 断言 | 提交 |
| --- | --- | --- | --- | --- | --- |
| 6 | 站在 `DormitoryHall` 内低头，地面显示室外草地/地形，没有室内地板面（仅视觉，不影响区域与存档） | `BuildingWithDoor` 只建壳（侧墙/顶/门洞），1F 站立面由 `Ground`（草地顶 y=0）承担；源仓 `InteriorKit.BuildFloor` 每层另铺一块满铺楼板（0.1m 厚、面层 `T_Terrazzo`、tint 0.92/0.90/0.86、源仓 `hasCollider:true`） | 新增 `BuildGroundFloorInterior`：补 `Dorm1F_Floor`（x∈[6.3,25.7]、z∈[-90.7,-79.3]，与 2F 楼板同 footprint）与 `Teach1F_Floor`（教学楼门厅同类漏底）；材质 `GeometryKit.Textured` 共享缓存 `T_Terrazzo`；**只补可见面、零碰撞**（站立面已由 Ground 承担，避免门洞/楼梯引坡多出 0.10m 台阶）；板顶 0.01（草地顶 +1cm）防共面 z-fighting | 1F 地板节点在位且板顶 y=0.01；覆盖门厅 (16,-80.7)、前室 (9.75,-83.2)、教学楼门厅 (-14,-55.6)；零碰撞体；材质入 `Dorm1FFloor` 共享缓存且 = `T_Terrazzo`；2F 走廊/203/水房楼板面 y=3.0 均在位 | `dc169e9` |

### 十一-1、四条基线（HEAD `dc169e9` 实测原文）

```text
已成功生成。
    0 个警告
    0 个错误
```

```text
已通过! - 失败:     0，通过:   529，已跳过:     0，总计:   529 - DormitoryNotesGodot.Tests.dll (net8.0)
```

```text
SPIKE_PASS built=931 waypoints=5 walked=101.3m time=15.6s final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=976
```

```text
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a `964 → 976`（+12，1F 地板/覆盖/零碰撞/共享材质 + 2F 三处楼板复验），单测保持 529/529，审计保持 151/na=6/failures=0/groups 43/43；走点 `SPIKE 5/5`、`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、`WATER_WALK 2/2` 零退化。

### 十一-2、实拍证据

`godot --path . -- --p2g-shot`（窗口真实渲染 1920×1080，本机产物不入库）：

- 门厅低头（主证据）：`C:\Users\<user>\TODO\reports\scene-geometry-batch\dorm1f-hall-floor.png`
- 楼梯前室：`...\dorm1f-vestibule-floor.png`
- 2F 走廊 / 203 / 水房：`...\dorm2f-corridor-floor.png`、`...\dorm2f-room203-floor.png`、`...\dorm2f-waterroom-floor.png`
- 教学楼门厅：`...\teach1f-hall-floor.png`

### 十一-3、跳过项与口径说明

- **碰撞取舍**：源仓楼板 `hasCollider:true`，但 spike 的 1F 走位碰撞已由 `Ground` 承担；按用户口径「走位碰撞若已由地形承担，不要新增会与既有走点冲突的碰撞体」，本次不加碰撞，并用断言钉死「零碰撞体」。属有意偏差，走点四项零退化。
- **教学楼**：不在用户点名清单，但与宿舍同属 `BuildingWithDoor` 只建壳的漏底位置，按「同类位置有就一并补」一并补。
- **2F 材质**：2F 四块楼板沿用 spike 既有 `Solid("DormFloor", 9a948c)`；本轮只补 1F 漏底，未改 2F 材质，故 1F 水磨石与 2F 灰板存在色差，属既有口径。

### 十一-4、剩余风险

1. 1F 板顶 0.01 与站立面 0 有 1cm 高差；第一人称无碰撞时可接受，若未来给 1F 地板加碰撞需复核门洞/楼梯引坡台阶。
2. 教学楼 1F 地板按整个内墙 footprint 满铺，后续若在室内加深色地面材质/踢脚，需要再对齐一次。
3. `P2GeometryScreenshot` 新增 6 个低头机位，仅 `--p2g-shot` 门控；默认 GUI/headless 路径零影响。

## 十二、一致性收尾（2026-11-07 第五轮，2 条）

> 起始 HEAD `9fa26ac`；两条各一提交、各一推送，每条跑满四条基线。完成 HEAD `1136d4e`。

| # | 现象 | 根因 | 改法 | 断言 | 提交 |
| --- | --- | --- | --- | --- | --- |
| 7 | 早餐任务文案「前往食堂吃早餐 (0/1)」承诺了“吃”，但源仓判据是抵达「食堂入口」2.5m，取餐与食用都不结算，文案与判据脱节 | 源仓 `QuestManager` 完成条件只对 `_canteenDoor` 做半径判定；原描述沿用了带进食语义的说法 | 仅改字符串为「前往食堂 (0/1)」，不改判据、不改交互距离、不改 `QuestManager` 逻辑。全链检查：HUD toast 走 `QuestPanel.Show(Title, Description)` 已随之更新；目标提示 `DistanceIndicator` 只显示 TargetName「食堂入口」，无需改；完成提示为 `{Title} 已完成`（任务目标），无同句 | 07:00 下发断言同检 `Description == "前往食堂 (0/1)"`、`TargetName == "食堂入口"`、且描述不含“吃”；07:30 切课程后仍只下发 1 次且完成不回退 | `011e13b` |
| 8 | 1F 新补地板是 `T_Terrazzo` + tint 0.92/0.90/0.86，2F 走廊/203/水房仍是既有灰板 `Solid(DormFloor, 9a948c)`，上下楼色差明显 | 上轮只补 1F 漏底，2F 四块楼板沿用旧 `floorMat` | 四块 2F 楼板面改用 `GeometryKit.Textured` 共享缓存（每块按自身 XZ 尺寸给 2m/砖 UV），def=`T_Terrazzo`、tint 同 1F；只换材质，板厚 0.2、板面 y=3.0、`StaticBox` 碰撞与楼层高度均未动；1F 前室墙体仍用既有 `Solid(DormFloor)` | 走廊/203/水房/西段四块板：覆盖与板面 y=3.0 不变，且 `IsSharedMaterial`、缓存 def=`T_Terrazzo`、Albedo=0.92/0.90/0.86；AUD-541 应合批 0 非共享 | `1136d4e` |

### 十二-1、四条基线（任务 7，HEAD `011e13b`）

```text
已成功生成。 0 个警告 0 个错误
已通过! - 失败: 0，通过: 529，已跳过: 0，总计: 529
SPIKE_PASS built=931 waypoints=5 walked=101.3m final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.16) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK 2/2  DORM2F_WATER_WALK 2/2
P1A_PASS checks=976
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43
```

### 十二-2、四条基线（任务 8，HEAD `1136d4e`）

```text
已成功生成。 0 个警告 0 个错误
已通过! - 失败: 0，通过: 529，已跳过: 0，总计: 529
SPIKE_PASS built=931 waypoints=5 walked=101.3m final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=977
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a `976 → 977`（2F 四块板材质断言由 3 扩到 4，文案断言改为同检描述/目标名/不含“吃”）；单测 529/529、审计 151/na=6/failures=0/groups 43/43 不变；走点 `SPIKE 5/5`、`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、`WATER_WALK 2/2` 零退化。

### 十二-3、实拍并置证据

`godot --path . -- --p2g-shot`（窗口真实渲染 1920×1080，本机产物不入库）：

- 并置图（左 1F 门厅 / 右 2F 走廊，同视高 1.65m、同俯角）：`C:\Users\<user>\TODO\reports\scene-geometry-batch\floor-1f-vs-2f.png`
- 单张：`...\dorm1f-hall-floor.png`、`...\dorm2f-corridor-floor.png`

### 十二-4、跳过项与剩余风险

- **午餐文案**：本轮未动；已在下一轮「§十三」按早餐同口径对齐（`7d8cc04`）。
- **2F 灯光色温差异**：材质已统一，1F 门厅暖光与 2F 走廊冷光会让同一水磨石呈轻微色温差；这是光照口径而非材质脱节。
- **UV 按板独立**：四块 2F 板各自 2m/砖 UV（材质实例按板名分开缓存），视觉密度一致；后续若要求严格单实例合批，可再合并 UV。

## 十三、用餐任务文案全表对齐（2026-11-07 第六轮，1 条）

> 起始 HEAD `fa4ecb5`；一条一提交一推送。完成 HEAD `7d8cc04`。

| # | 现象 | 根因 | 改法 | 断言 | 提交 |
| --- | --- | --- | --- | --- | --- |
| 9 | 午餐文案「前往食堂吃午餐 (0/1)」与早餐同构地承诺了“吃”，但判据只判食堂入口 2.5m 到达 | `QuestManager` 的 Lunch 完成条件与 Breakfast 完全相同（`_canteenDoor` + `_reachRadius`），文案沿用了带进食语义的旧表述 | 仅改字符串为「前往食堂 (0/1)」；判据、交互距离、任务逻辑均未动。用餐任务全表复核：FreeTime（17:30-18:30）不派晚餐任务，晚餐由 `CanteenWindow` 真实扣钱/记餐次并提示「在食堂吃了晚饭」（已有场景件断言），无文案可脱节；早餐/午餐跑腿文案承诺的取物/交付由 `ErrandManager` 实际判定，无需改 | 12:00 午餐下发同检「前往食堂 (0/1)」+「食堂入口」+ 不含“吃”；距入口 15.6m 不结算；抵达 ≤2.5m 完成 1/1；17:30 自由时段不派晚餐任务且无活动任务 | `7d8cc04` |

### 十三-1、四条基线（HEAD `7d8cc04` 实测原文）

```text
已成功生成。 0 个警告 0 个错误
已通过! - 失败: 0，通过: 529，已跳过: 0，总计: 529
SPIKE_PASS built=931 waypoints=5 walked=101.3m final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=981
SCENE_AUDIT_PASS checks=151 na=6 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：P1a `977 → 981`（新增午餐下发/未到不结算/到达完成/自由时段无晚餐任务 4 条）；单测 529/529、审计 151/na=6/failures=0/groups 43/43 不变；走点 `SPIKE 5/5`、`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、`WATER_WALK 2/2` 零退化。

### 十三-2、用餐任务全表复核结论

| 时段 | 任务文案 | 判据 | 结论 |
| --- | --- | --- | --- |
| Breakfast 07:00 | 前往食堂 (0/1) → 食堂入口 | 到达食堂入口 ≤2.5m | 已对齐（`011e13b`） |
| Lunch 12:00 | 前往食堂 (0/1) → 食堂入口 | 到达食堂入口 ≤2.5m | 本轮对齐（`7d8cc04`） |
| FreeTime 17:30（晚餐） | 无时段任务 | 无任务判据；`CanteenWindow` 真实食用结算 | 无文案可脱节，不改 |
| 早餐跑腿 / 午餐便当跑腿 | 取一份早餐 / 取便当再交给 NPC | `ErrandManager` 实际持有/交付判定 | 文案与判据一致，不改 |

### 十三-3、跳过项与剩余风险

- **非用餐类任务未动**：本轮范围是“按时段切换的用餐任务文案”；`Dawn`（起床洗漱）、`DormitoryDuty`（洗澡/洗衣）、`DormStudy`（自习/上床）等文案中的叙事动作不在本条范围，判据仍为各自到达点，后续若要求“叙事动作也必须判定”需另开玩法决策。
- **晚餐不是任务**：`CanteenWindow` 在 FreeTime 映射 Dinner 并实际扣费/记餐次，提示「在食堂吃了晚饭」与结算一致；若未来给晚餐加时段任务，需按同一“到达/食用”口径先定判据再写文案。
- 午餐与早餐共用同一描述，任务面板同时段只显示一个，无歧义；周末周测文案独立。

## 十四、剩余 6 条 NA 与观感项收口（2026-11-07 第七轮）

> 起始 HEAD `823a5eb`；两条转真各一提交、各一推送，NA 文案与文档单独提交。
> 转真完成 HEAD `7aaf754`；本轮不新增、不删除任何外部资源。

### 十四-1、逐条判定

| NA | 判定 | 依据与落点 |
| --- | --- | --- |
| AUD-402 CC0 外链贴图 | **转真（D16 放行，本轮）** | 6 张 CC0 原图从自家 Unity 源仓复制进 `assets/art/surfaces/`，逐文件字节+SHA256 核对；Godot `--import` 后 6 张全部挂共享材质并被真实 Mesh 使用；AUD-402 逐张判在盘/哈希/尺寸/材质指向/实际使用。 |
| AUD-501 室内门卫巡逻净空 | **保留 NA（D17 已决定不做）** | 源仓要求 6 名室内门卫（3 栋教学楼×2 层），每名 waypoint 落在 `TeachingBuildingCorridor` 体积 XZ 内。spike 仅 1 栋教学楼、无走廊/2F 语义体积、0 名室内门卫；D17 已决定不为一条 NA 扩建两栋楼，永久 NA。 |
| AUD-512 音频素材槽 | **转真（`3159cb8`）** | 源仓 8 槽（AmbDay/AmbNight/Confirm/Notify/Quest/Pickup/Heartbeat/Whisper）由 `ProceduralSounds` 固定种子算法生成。Godot 改为运行期内存合成 `AudioStreamWav`（16bit/44.1kHz/单声道，8s 环境声 Forward 循环，1ms 淡入淡出+循环交叉淡化），不落盘、不引音频资源。 |
| AUD-551 资源导入规格 | **保留 NA** | 源仓判据依赖 `.meta` ImportSpec（mipmap/压缩/sRGB）与导入材质异常；Godot 无 `.meta`，且本仓当前 0 个导入纹理/模型（表面全程序化、图标纯代码），无判定对象。待引入导入资产后再按 `.import` 参数落判据。 |
| AUD-571 烘焙中文字体 | **转真（`7aaf754`）** | 源仓 TMP 烘焙字体在 Godot 无对应物；按已拍板#3 走 `SystemFont` 系统黑体（零资源，补 Noto/Source Han/WenQuanYi 回退名）。判据改为**渲染覆盖**：UI（Label/RichTextLabel/Button）+ 内容库（物品/跑腿/社交事件/对话/NPC）全部非 ASCII 字符必须被该字体渲染，缺一个字即 FAIL。 |
| AUD-582 三档后处理 Profile | **保留 NA（D18 已决定不做）** | 源仓＝3 个 PostFx Profile + 3 个全局 Volume + PostFxMoodDriver 三引用；Godot 无 PostFx Volume/Profile/PostProcessLayer，实为 `EnvironmentManager` 对单一 Environment 连续插值雾/环境光。移植会推翻 D6 已验收渲染口径，D18 已决定不移植，永久 NA。 |

### 十四-2、转真判据（可判错）

- **AUD-512**（`src/World/ProceduralAudio.cs` + `AudioManager.GetClip` + `SceneWiringAudit.AuditAudio`）：
  逐槽核对 ①槽非空；②类型 `AudioStreamWav`；③16bit / 44100Hz / 单声道；④`Data.Length == ceil(Seconds*44100)*2`；
  ⑤环境声 `Forward + LoopBegin=0 + LoopEnd=整段`；⑥峰值 ≥0.02（全零静音必须失败）；⑦8 个槽对象互异（防止一处生成后全槽复用）。
  任一槽名写错、算法返回静音、长度/循环不符、全部引用同一流，都会 FAIL。
- **AUD-571**（`SceneWiringAudit.AuditBakedChineseFont`）：`HudTheme.CreateUiFont()` 的字体必须 `HasChar`
  UI 与内容库的全部非 ASCII 字符；字体名全错、系统无 CJK 字体、回退链断掉、某处文案引入未覆盖字符，都会 FAIL。
  覆盖字符集当前由运行期 UI 节点与 `ContentLibrary` 实际内容汇总，不是固定白名单。

### 十四-3、四条基线（HEAD `7aaf754` 实测原文）

```text
已成功生成。 0 个警告 0 个错误
已通过! - 失败: 0，通过: 529，已跳过: 0，总计: 529
SPIKE_PASS built=931 waypoints=5 walked=101.3m final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=981
SCENE_AUDIT_PASS checks=153 na=4 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：审计 `151/na=6 → 153/na=4`（AUD-512、AUD-571 各 +1 checks，NA 各 −1）；单测保持 529/529；
P1a 保持 981；走点 `SPIKE 5/5`、`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、`WATER_WALK 2/2` 零退化；AUD-541 应合批零违规未动。

### 十四-4、观感项（只做源仓有直译依据的）

| 项 | 源仓核对 | 结论 |
| --- | --- | --- |
| 教学楼内部置景 | `InteriorKit.BuildClassroom` 注释明确「C 期只做实室内骨架……教室内家具与上课交互留待后续打磨」；走廊/门厅只有墙、门、门牌、门槛，无固定摆件 | **源仓亦无**；spike 不自行设计 |
| 宿舍公共区家具 | 公共区可直译件为水房 3 组洗手台（柜体/台面/龙头）+ 洗衣盆/晾衣绳/门牌，已迁移；`BuildDormHall` 只有区域体积 + 门槛石，无座椅/公告件 | **源仓无更多家具**；不再补 |
| 南端外侧景观 | 源仓 `BuildOutsideRing` 仅有四边土带 + 踩踏路/散水/杂草/碎石，已由 AUD-601~606 钉住；源仓无「世界外沿」建筑/围墙对应物 | **无剩余依据**；保持现状（早前 `6f17101` 土坎/土台已落地） |

### 十四-5、待拍板与剩余风险

- D16 已放行并落地（见 §十五）；D17（AUD-501 不扩建）、D18（AUD-582 不移植）已决定不做，
  从待办清单移出（见 [待拍板清单](open-decisions-2026-11-04.md)）。
- AUD-571 依赖运行机安装 CJK 字体：Windows 基线（SimHei/雅黑）通过；若部署机无任何 CJK 字体，AUD-571 会 FAIL——
  这是真实的“中文渲染不可用”失败，不是误报。字体名单已补 Noto/Source Han/WenQuanYi 以覆盖常见 Linux 发行版。
- AUD-512 为运行期合成：8 个流常驻约 1.4MB、首次 `_Ready` 合成耗时在毫秒级；不写文件、不读文件。

## 十五、D16 落地与 D17/D18 归档（2026-11-07 第八轮）

> 起始 HEAD `36625c3`。D16 放行：从只读源仓 `C:\Users\<user>\TODO\Unity` **只复制** 6 张 CC0 贴图，
> 不下载、不改源仓；复制后逐文件核对字节数与 SHA256。D17/D18 按拍板决定不做并归档。

### 十五-1、6 张贴图落地清单

| 文件（`assets/art/surfaces/`） | 字节 | SHA256（前 16 位） | 材质名 | UV 口径 |
| --- | --- | --- | --- | --- |
| `AC_Asphalt009_Diffuse.jpg` | 3107052 | `BC0CAB5FD263059D` | `MainRoad` | 3m×3m（源仓同口径） |
| `AC_Concrete030_Diffuse.jpg` | 3535485 | `DBD2447513AED53B` | `GateConcrete` | 4m×4m（源仓步道/支路口径，挂南门件为推导） |
| `AC_Tiles038_Diffuse.jpg` | 905703 | `E7FB75BE6B72586B` | `WashTile` | 2m×1m（源仓同口径） |
| `AC_Bark004_Diffuse.jpg` | 5686988 | `0F58EE777450FD5A` | `TreeBark` | 1.5m×1.5m（源仓同口径） |
| `AC_brown_mud_03_Diffuse.jpg` | 2133326 | `57A87DAE26769677` | `ShoreWet` | 2m×0.35m（源仓同口径） |
| `AC_PaintedMetal003_Diffuse.jpg` | 5385729 | `3348B8B6DBEAF53E` | `LampGlow` | 2m×2m（源仓同口径） |

- 完整清单、来源（ambientCG / Poly Haven）、CC0 许可与“有意破例边界”见
  [docs/cc0-surfaces.md](../../../docs/cc0-surfaces.md)；两份许可原文随资产落在
  `assets/art/surfaces/LICENSE-ambientcg.txt`、`LICENSE-polyhaven.txt`。
- 导入：`godot --headless --path . --import` 生成 6 份 `.import`（已纳入提交），引擎可正常加载。
- 材质全部经 `GeometryKit.TexturedAsset/TexturedGlow` 进 `SolidCache` 共享缓存，无逐实例克隆。

### 十五-2、AUD-402 转真判据（逐张、可判错）

对 6 个 `Cc0SurfaceTextures.Def` 逐个核对，**全部满足**才 PASS：

1. 文件在盘且字节数等于锁定值；
2. SHA256 等于锁定值（从源仓复制时的实测哈希）；
3. `Texture2D` 可加载且 `Width/Height` 等于锁定尺寸；
4. 共享材质存在且 `AlbedoTexture == 该纹理`；
5. 该材质至少被一个 `MeshInstance3D` 使用。

缺一张、任一哈希/尺寸不符、材质没指向该纹理、或没有任何 Mesh 使用，都会 FAIL——不是“文件存在”单一条件。

### 十五-3、D17/D18 归档

- **D17 不扩建**：源仓 AUD-501 要求 3 栋教学楼×2 层的 6 名室内门卫；spike 仅 1 栋、无 2F 走廊语义。
  为一条 NA 新建两栋楼×2 层不值当，已决定不做，AUD-501 永久 NA。
- **D18 不移植**：源仓 3 档 PostFx Profile 若移植会推翻刚验收的 D6 渲染口径，已决定不移植，AUD-582 永久 NA。
- 两条均已从待办清单移出，AUD-501/AUD-582 的 NA 文案改为“已决定不扩建/不移植”，归档见
  [open-decisions-2026-11-04.md](open-decisions-2026-11-04.md)。

### 十五-4、四条基线（D16 后实测原文）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   529，已跳过:     0，总计:   529

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=981
SCENE_AUDIT_PASS checks=154 na=3 failures=0 groups=43/43 unimplemented=0
```

- NA `4 → 3`（AUD-402 转真；剩 AUD-501/551/582）；checks `153 → 154`（只增）；
  `AUD-401` 保持 11/11（程序化 `T_Asphalt` 保留在新增 `ParkingPad` 的真实 Mesh 上）、`AUD-541` 应合批零违规。
- 走点 `5/5 ≈101.4m`、2F 三段走位 `4/4`、`2/2`、`2/2` 零退化；P1a 保持 981；单测 529/529。
- `built=931 → 933`：新增停车坪与旧版树（`Tree_Legacy_Bark004`）相关节点。

### 十五-5、GUI 证据

- [cc0-road-gate.png](file:///C:/Users/<user>/TODO/reports/scene-geometry-batch/cc0-road-gate.png)：南门 + 主干道，可见 Asphalt009 与 Concrete030 实贴。
- [cc0-washroom-tile.png](file:///C:/Users/<user>/TODO/reports/scene-geometry-batch/cc0-washroom-tile.png)：2F 水房墙裙 Tiles038。
- 生成方式：`godot --path . -- --p2g-shot`（真实 GUI 渲染，非 headless）。

## 十六、AUD-551 转真与导入规格冻结（2026-11-07 第九轮）

> 起始 HEAD `8fc0742`（工作树干净）；一条一提交、一条一推送，跑满四条基线。

### 十六-1、为什么现在能转真

§十五 D16 落地后，本仓已有 6 个真实导入对象（`assets/art/surfaces/AC_*.jpg` +
入库的 `.import`），原 NA 的前提「Godot 无 .meta、0 个导入纹理/模型、无判定对象」
不再成立。源仓判据对应 `AssetHealthAudit.ExternalSurfaceSpecOk`（`.meta`：
Default/sRGB/Repeat/2048，另加 `enableMipMap=1`）与 `CountMaterialAnomalies == 0`。
本轮只动 `.import` 参数与审计，不下载任何资源、不改源仓、不改源图。

### 十六-2、改前核对到的三处规格缺口

| 项 | 源仓 `.meta` | 改前 `.import` | 改法 |
| --- | --- | --- | --- |
| mipmap | `enableMipMap: 1` | `mipmaps/generate=false`（远景/掠射无 mip 链，易闪烁） | 6 张改 `true`，`--import` 重建 `.ctex` |
| 尺寸上限 | `maxTextureSize: 2048` | `process/size_limit=0`（无上限，换图不会自动收敛） | 6 张改 `2048`（现有 2048/1024 图实际尺寸不变） |
| 规格稳定性 | 固定 ImportSpec | `detect_3d/compress_to=1`（GUI 编辑器可按 3D 用法自动改成 VRAM 压缩） | 6 张改 `0` 冻结；`compress/mode` 保持 `0`（无损） |

### 十六-3、转真判据（可判错，逐张 6/6）

- **AUD-551**（`SceneWiringAudit.ImportSpecOk`，真源 `Cc0SurfaceTextures.ImportSizeLimit`）：
  逐张核对 ①`.import` 在盘且可解析；②`importer="texture"` / `type="CompressedTexture2D"`；
  ③`[remap] path` 指向的 `.ctex` 在盘（真的走导入产物，不是裸 JPG）；
  ④`compress/normal_map=0` 且 `compress/channel_pack=0`（颜色贴图语义）；
  ⑤`mipmaps/generate=true`；⑥`process/size_limit=2048` 且导入尺寸 ≤2048；
  ⑦`compress/mode=0` 且 `detect_3d/compress_to=0`（规格冻结）。
  缺 `.import`、导入器被换、mip 被关、上限被改、编辑器把规格改成 VRAM 压缩，都会 FAIL。
- **AUD-552**（`SceneWiringAudit.ImportMaterialOk`，对应源仓 `CountMaterialAnomalies`）：
  逐张核对 ①共享材质存在；②`AlbedoTexture == 该导入纹理`；③`TextureRepeat=true`
  （源仓 wrapU/V=Repeat）；④`NormalTexture`/`OrmTexture` 为空（颜色贴图不得进线性槽，
  否则等价源仓 `sRGBTexture=0`）；⑤材质是 `SolidCache` 共享实例（非逐实例克隆）。
  材质挂错纹理、wrap 被改 Clamp、颜色图被当法线图用、材质被克隆，都会 FAIL。

### 十六-4、负向验证（证明判据不是恒真）

| 注入的漂移 | 审计输出 | 退出码 |
| --- | --- | --- |
| 临时把 `AC_Tiles038_Diffuse.jpg.import` 的 `mipmaps/generate` 改回 `false` | `SCENE_AUDIT_FAIL AUD-551 … 合规 5/6，首违：AC_Tiles038_Diffuse.jpg：mipmap 未生成（源仓 enableMipMap=1）` | 1 |
| 临时把 `GeometryKit.TexturedAsset` 材质 `TextureRepeat=false` | `SCENE_AUDIT_FAIL AUD-552 … 合规 1/6，首违：MainRoad：wrap 不是 Repeat` | 1 |

两处注入均已回滚（最终 diff 不含这两行），回滚后复跑 156/na=2/failures=0。

### 十六-5、四条基线（代码 HEAD `b0fbd63`，实测原文）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   529，已跳过:     0，总计:   529

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=981

SCENE_AUDIT_PASS checks=156 na=2 failures=0 groups=43/43 unimplemented=0
```

补记：取证机位修正提交 `5e6226f`（见 §十六-6.5）后复跑四条基线，读数与上表逐字一致
（`checks=156 na=2 failures=0`、`SPIKE 5/5 101.4m on_floor=True`、`P1A 981`、`529/529`、Rebuild 0/0）。

判据只增不减：审计 `154/na=3 → 156/na=2`（AUD-551 NA 转真 +1 checks，新增 AUD-552 材质账 +1 checks，
NA 只剩 AUD-501/AUD-582 两条已定案不做）；单测 529/529、P1a 981、`SPIKE 5/5 ≈101.4m on_floor=True`、
2F 三段走位 `4/4`、`2/2`、`2/2` 全部零退化（`built=933` 不变）。

### 十六-6、有意偏差与剩余风险

1. **压缩口径**：源仓为平台自动 DXT，Godot 侧冻结无损 `compress/mode=0` + `detect_3d/compress_to=0`。
   理由：规格账与 AUD-402 的哈希/尺寸账要可复现，且 spike 无平台压缩档位需求。这是唯一偏差，已写入
   [docs/cc0-surfaces.md](../../../docs/cc0-surfaces.md)。
2. **mipmap 开启后**：6 张 `.ctex` 体积约 +1/3（落在 `.godot/`，不入库）；远景与掠射角的纹理
   闪烁应改善，属源仓口径回归而非新观感设计。
3. **判定对象范围**：程序化 11 张贴图（运行期 `ImageTexture`）与物品图标（纯代码）在 Godot 不落盘，
   没有 `.import` 可判；AUD-551/552 只对真实导入对象（当前 6 张）生效，不另立 NA 稀释。
4. **`.import` 属源文件**：若换机/换引擎小版本触发 `.import` 重写，AUD-551 会先红，需按本节口径复核再提交。
5. **取证机位修正**（独立提交 `5e6226f`）：`--p2g-shot` 的 `cc0-washroom-tile.png` 原机位
   y=2.35 落在 2F 楼面（y=3.0）之下，实际拍的是 1F 门厅水磨石地面，D16 那张「水房墙裙证据」
   名不副实。改为房内看西侧墙裙（无家具遮挡）后重拍，砖缝清晰，也顺带证明开 mipmap 后贴图
   显示正常。该改动只影响取证截图，不参与试玩、走点、审计。

## 十七、P5 坏灯态补齐（2026-11-08）

### 十七-1、依据与口径

- 源仓 `Assets/Scripts/Editor/PropBuilder.cs:37-66`（`BuildStreetlights`）在 21 盏路灯中手挑
  **2 盏坏灯**（`broken` 于 `:46`/`:60`）：主干道西段 `i=3`（源仓 `(-6.5,-13)`）与停车场侧
  `(52,-14)`；单盏实现在 `:77-130`。
- 源仓 broken 做法：发光片换死灰 `(0.32,0.30,0.26)` 且无自发光；灯子物体改名为
  `LightOff`——`DayNightLighting` 用 `transform.Find("Light")` **精确名**查找，因此坏灯
  永不被收集、夜里真不亮；灯杆/灯头/横臂几何与灯杆碰撞完全照旧。
- spike 对应关系：`Lamp_06`＝主干道西段 `i=3`，`Lamp_17`＝停车场侧；其余 19 盏保持亮灯态。

### 十七-2、实现（不改玩法、不引资源、不放宽判据）

1. `CampusSpike.Lamp(..., broken)`：坏灯灯头改用共享材质 `LampHeadDead`（同一张
   `PaintedMetal003` CC0 贴图、无 Emission）；点光子物体改名 `LightOff`。
2. `DayNightLighting.CollectChildLights` 收集口径由「名字含 `Light`」改为**精确名 `Light`**，
   与源仓 `transform.Find("Light")` 对齐；此前 `Contains` 会误收 `LightOff`。
3. 已知合并偏差（既有）：spike 把「灯头金属件 + 发光片」合并为一个 Box，故坏灯以
   「有底材无自发光」表达；源仓是「金属灯头 + 独立死灰发光片」。几何、碰撞、亮灭结果一致，
   不新增资源、不改走点与玩法。

### 十七-3、判据（可判错，只增不减）

- `AUD-616`：递归收集 21 个 `Lamp_*_Head`，要求 **19 盏**只有 `Light`、**2 盏**只有
  `LightOff` 且灯头材质无自发光并命中共享缓存；坏灯名必须精确为
  `Lamp_06_Head,Lamp_17_Head`。漏一盏、坏灯漏 `LightOff`、坏灯灯头带自发光都会 FAIL。
- P1a 新增 2 条（`981 → 983`）：白天结构（19 盏有点光 / 2 盏只挂 `LightOff` + 共享无发光
  材质）与深夜行为（坏灯灯头 Emission 仍关闭，与正常灯开启成对）。

### 十七-4、四条基线（实测原文）

```text
Rebuild：已成功生成，0 个警告，0 个错误
dotnet test：529/529 通过
SPIKE_PASS built=933 waypoints=5/5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK 4/4、DORM2F_ROOM_WALK 2/2、DORM2F_WATER_WALK 2/2，均 fell=False
P1A_PASS checks=983
SCENE_AUDIT_PASS checks=157 na=2 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：审计 `156 → 157`（+AUD-616），P1a `981 → 983`，NA 仍为 AUD-501/582 两条
已定案不做；走点距离 `≈101.4m`、`on_floor=True` 与上一轮逐字一致。

## 十八、交付前二轮复核（2026-11-08，9 条提交）

> 起始 HEAD `ba43b78`（§十七 AUD-616），9 条均已单条提交并入 `main`，代码最后一条为 `e120c99`。
> 本轮只做复核与文档对齐（README/本报告读数），**未改代码、未改任何判据**。

### 十八-1、提交清单

| # | 提交 | 内容 | 判据 |
| --- | --- | --- | --- |
| 1 | `92c55ef` | 读档后补刷星期行（订阅 `GameLoadedEvent`；不改日历模型/存档字段） | 真实 HUD 存 Day1→跨午夜 Day2→读档回「第1周 星期一」；摘订阅负向验证仅该条 FAIL |
| 2 | `c8a22ec` | 任务面板改整块淡出（`QuestPanel` 即面板根，与源仓同构） | 底框+标题+描述整块不可见；还原旧结构负向验证仅该条 FAIL |
| 3 | `09557e3` | 新开局进 Playing 补发任务槽（运行期搭建时序偏离修正） | 先建 QuestManager 再建 HUD → StartNewGame 后 0.5s 面板 alpha>0.95 且为 Dawn 任务 |
| 4 | `1cbd157` | 任务面板底板不透明度 62%→92%，世界明暗分界线不再透成斜块压描述行 | P1a 面板可读性断言 |
| 5 | `5e94bce` | 玩家补挂 `Flashlight`（源仓 `SceneSetupTool:691`），F 开关/电量/光锥恢复 | 审计新增 `AUD-253`（手电挂树）、`AUD-254`（光锥挂相机 `FlashlightLight`） |
| 6 | `ca6f7e5` | 读档后按当前时段重播任务槽，清残留「已完成」文案（任务不入档，不新增存档字段） | P1a 读档重播/清除断言 |
| 7 | `b902635` | 三餐窗口加 20 游戏分钟营业尾巴（07:00–07:50 / 12:00–12:50 / 17:30–18:50），作息表与任务判定不动 | P1a 段：07:49 尾巴内、07:51 关窗、12:49、18:49 四组边界 |
| 8 | `a3e1aa2` | 早餐跑腿截止与取物窗同源（`GameConstants.MealTailMinutes`）：07:30–07:49 可结算、07:50 作废 | P1a + 单测：与其他跑腿仍严格按时段判 |
| 9 | `e120c99` | 学期压缩到 8 个游戏日，day8 17:30 期末出分并自动打开结局；旧档 day>8 提示并钳到 day8 | P1a 学期段 + 单测（考试/结算/封顶/旧档钳制） |

### 十八-2、四条基线（HEAD `e120c99` 实测原文）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1042

SCENE_AUDIT_PASS checks=159 na=2 failures=0 groups=43/43 unimplemented=0
```

判据只增不减：审计 `157 → 159`（+AUD-253/254）；P1a `983 → 1042`（+59）；单测 `529 → 538`（+9）；
NA 保持 2（AUD-501/AUD-582 已定案）；走点 `SPIKE 5/5 ≈101.4m on_floor=True`、2F 三段 `4/4`、`2/2`、`2/2` 逐字零退化。

### 十八-3、可推进方向复核（结论：本轮无可转真项）

- **方向 1（6 条 NA）**：AUD-402/512/551/571 已于 §十四~§十六转真；剩余 AUD-501（D17 不扩建）、
  AUD-582（D18 不移植）为已定案永久 NA。AUD-501 的转真前提是 3 栋教学楼×2 层走廊语义体积 + 6 名室内门卫
  （`NpcBuilder.BuildTeachingBuildingGuards`），而 spike 只有 1 栋、无 2F 走廊，属「扩建两栋楼」，
  与 D17 冲突且会改变校园布局与走点环境，本轮不擅自实施，维持 NA。
- **方向 2（三项观感）**：逐项回到源仓复核——`InteriorKit.BuildClassroom` 注释明示「教室内家具与上课交互
  留待后续打磨」；`BuildDormHall` 仅区域体积 + 门槛石；`BuildOutsideRing` 仅四边土带/踩踏步/散水/杂草/碎石，
  已由 AUD-601~607 钉住，无世界外沿建筑。三项均无源仓直译件，不自行设计。
- **方向 3（待拍板）**：无新增「改玩法取舍/改判据口径/与源仓语义冲突」的条目；`open-decisions` 仅 D11
  （SDK 8 构建口径）未决，且按用户决定不下载 SDK 8。

### 十八-4、口径说明与剩余风险

1. 11-08 的口径变更（三餐营业尾巴 +20 分钟、早餐跑腿截止同步、学期压缩到 8 天）是已验收的节奏/内容口径，
   不是源仓数值；对应断言落在 P1a 与单测，审计链保持「场景接线等价」定位，不把节奏口径混入 AUD 组。
2. 学期压缩涉及旧档：`day>8` 明确提示并钳到 day8，`P1a` 有旧档钳制与读档同步日历缓存的断言。
3. 文档对齐只改读数与清单，不参与试玩、走点、审计。


## 十九、P6 打包出货收口（2026-11-16）

> P6 验收口径（迁移计划 §4）：导出预设/图标/版本号/冒烟——出货包双击可玩，主菜单居中，冒烟清单过。
> 本轮补齐机器侧缺口并复跑四条基线；Play 对照（30 分钟动线）按收口纪律留用户。

### 十九-1、版本号直迁（本轮唯一配置改动）

- 源仓 `DormitoryNotes/ProjectSettings/ProjectSettings.asset:191` `bundleVersion: 0.1.0` →
  Godot `project.godot` `[application]` `config/version="0.1.0"`（注释注明出处）。
- `config/name="Dormitory Notes · Godot Spike"` 维持 P0 spike 自述语义不改；源仓
  `productName=DormitoryNotes`、窗口标题是否跟随属品牌口径，登记 D22 候拍板（open-decisions）。
- 同步修正 `project.godot` 文件头注释仓名（DormitoryNotes-Godot → DormitoryNotes，随本日仓改名）。

### 十九-2、图标（源仓核对：无自定义图标，不发明）

- 源仓 `ProjectSettings.asset` `m_BuildTargetIcons: []`、`m_BuildTargetPlatformIcons: []`（:341-342）——
  Unity 出货包用引擎默认图标；`Assets/Art/Icons/` 全部是 12 件目录物品图标（非应用图标）。
- Godot 侧同样不设 `config/icon`（仓库无 icon.svg，导出走引擎默认图标）——与源仓「引擎默认」语义等价。
- 按「只搬语义不改设计」登记为已决定项 D21（open-decisions），不作为待办、不自行绘制。

### 十九-3、P6 冒烟清单与逐项证据

| # | 冒烟项 | 口径 | 证据 |
| --- | --- | --- | --- |
| 1 | 导出预设 | Windows Desktop / x86_64 / .NET / `embed_pck=true` | `export_presets.cfg`（D19 入库，2026-11-08） |
| 2 | 双击可玩 | exe+data 拷空目录启动、窗口标题无 `(DEBUG)` | D19 实测（README「导出 Windows 可执行版本」节） |
| 3 | 主菜单五项可点 | 新开局/继续/读档/设置/退出 | D19 实测 + `shot-01-main-menu.png` |
| 4 | 主菜单居中 | 源仓 `CreateMainMenuPanel` 中心锚直译 | `HudCanvasBuilder.cs:511-520` 五钮中心锚 y=80/12/-56/-124/-192 与源仓 `SceneSetupTool.cs:1232-1238` 偏移逐值一致；标题/副标题顶缘居中、提示底缘居中 |
| 5 | 新开局→走动→时间推进 | 05:31→06:08 出现「早操」「操场跑道 35m」 | D19 实测；D20 路径复测 05:33→06:25 |
| 6 | 四条基线（本轮复跑） | 全绿 | 十九-4 |

### 十九-4、四条基线（2026-11-16 复跑原文，HEAD 含 version 改动）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538，持续时间: 227 ms

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1042

SCENE_AUDIT_PASS checks=159 na=2 failures=0 groups=43/43 unimplemented=0
```

判据守恒：审计 159、P1a 1042、单测 538 与 §十八 读数逐字一致（`config/version` 不入任何判据口径）。

### 十九-5、结论与剩余

- P6 机器侧收口：导出预设/版本号/冒烟齐；图标按源仓语义定为引擎默认（D21，已决不发明）。
- 剩余候用户：①出货包 30 分钟动线 Play 对照（收口纪律 Play 侧）；②D22 窗口标题/工程名是否改
  源仓 `productName`；③D9 结局四轨文案措辞审改。
- D11（SDK 8）维持未决（用户已决定不下载），不影响出货口径：D19/D20 两条分发路径均实测通过。

## 二十、D9 文案定稿 + D22 改名 + 出货包实机 Play（2026-11-16，用户拍板「同意，逐个执行」）

### 二十-1、D9 四轨文案定稿（用户授权审改）

- 改动四处时间口径（代码 `src/Core/EndingContent.cs` 与草案文档逐字同步）：
  E1「学期最后几周」→「学期收尾的那几天」、E2「最后一个星期」→「期末那一周」（与 `EndingRules`
  期末周=第 6~8 天术语对齐）、E3「最后一周的名字」→「最后一格的名字」、E4「这半年」→「这一学期」。
- 四段字数 141/124/137/140，均在 80~150 断言区间（`tests/EndingFlowTests.cs`）；标题与判定依据未动。
- 基线复跑：Rebuild 0 警 0 错、`dotnet test` 538/538、headless 全绿、audit 159/43 组全绿（见二十-4）。

### 二十-2、D22 定案与落地

- 拍板：改源仓 productName。`project.godot` `config/name` → `DormitoryNotes`；`assembly_name`
  （`DormitoryNotesGodot`）不动；README 首行英文描述不改。
- **实测修正**：重导出后 data 目录名仍为 `data_DormitoryNotesGodot_windows_x86_64`——导出 data 目录
  取的是 `[dotnet] project/assembly_name`（程序集名），**不随 `config/name` 变化**；README 原说明
  「目录名取 project.godot 工程名」已随之修正为「取程序集名」。

### 二十-3、出货包重导出与实机 Play 取证（机器辅助）

- 重导出（D19 路径）：`DormitoryNotes.exe` 141,952,080 字节 ≈ 135.4MB + data 目录 ≈ 77.8MB，
  合计约 213MB；拷至空目录 `builds/windows/playtest-final/` 实测。
- Play 链路逐项（截图 `builds/windows/shot-final-01-main-menu.png` / `shot-final-02-ingame-hud.png` /
  `shot-final-03-pause.png`，不入库）：
  1. 主菜单：标题/副标题/五钮/底提示居中；**窗口标题 `DormitoryNotes`，无 `(DEBUG)`**（D22 生效）；
  2. 新开局：覆盖自动存档确认框正常弹出；
  3. 对局起步：HUD `05:42`、第1周 星期一、时段「清晨洗漱」、任务目标「起床洗漱，赶去早操 (0/1)」
     ——任务面板首帧不空白（§十八-1 第 3 条修复在出货包生效）；
  4. W 走动 + Esc：暂停五项面板正常；
  5. 保存：存读档面板自动档/手动槽渲染正常，**宿舍外保存限制警告正确显示**
     （「仅宿舍可手动存档（当前不在宿舍范围，保存会失败并提示）」）；
  6. 继续对局：时间 `05:42→06:09`、时段「清晨洗漱→早操」、任务槽自动切换
     「早操任务：跟随班方跑步」、右侧距离指示「操场跑道 35m」；
  7. 回主菜单：「继续」键可用性随存档状态刷新；
  8. 退出：确认框「确定退出游戏吗？未保存的进度会丢失。」→ 确定 → 进程正常退出（tasklist 复核）。
- 口径说明：本节为**机器辅助 Play 取证**（computer-use 合成键鼠输入，画面逐帧复核），沿用 P0 收口
  §7.1 的授权放宽先例以机器证据先行收口；30 分钟全程动线的亲手复核仍候用户，不阻塞出货判断。

### 二十-4、四条基线（2026-11-16 复跑原文，HEAD 含 D9+D22 改动）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538，持续时间: 263 ms

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1042

SCENE_AUDIT_PASS checks=159 na=2 failures=0 groups=43/43 unimplemented=0
```

判据守恒：审计 159、P1a 1042、单测 538 与 §十八/§十九 读数逐字一致（文案与工程名改动不入判据口径）。

### 二十-5、结论

- D9（文案）、D22（工程名）均已实施并验证；open-decisions 相应条目归档。
- 出货包（HEAD 含两项改动重导出）实机链路 8/8 通过；项目维持「可出货」状态，
  剩余仅用户亲手 30 分钟动线复核（候办，不阻塞）。

## 二十一、P7 批 1：Kenney Blocky 学生真模型落地（2026-11-17，P7-1 放行后即日执行）

> 提案见 [p7-restoration-proposal-2026-11-16.md](p7-restoration-proposal-2026-11-16.md)；
> 拍板登记见 open-decisions（P7-1~P7-5 按建议通过）。本节记录批 1 全量执行与验证。

### 二十一-1、资产批（P7-1 放行，D16 口径）

- Unity 仓 `Assets/Kenney/BlockyCharacters/` 只读复制 12 款 FBX（模型池 a/b/e/g/j/k/m/o/q/r/d/f，
  与源仓 `NpcBuilder.BuildStudent:147` 逐款一致）+ `LICENSE-kenney-blocky.txt` 到
  `assets/art/models/students/`；逐文件 SHA256 与源仓一致。包内其余 6 款（c/h/i/l/n/p）源仓未用，
  未复制；FurnitureKit 候 P7-5 再议。
- 留痕文档：[docs/cc0-surfaces.md](../../../docs/cc0-surfaces.md) 新增模型节（来源/边界/实测注记）。

### 二十一-2、实测探针（临时测量件，验后删除）

- ufbx 导入语义实测（character-a/b/m 三款）：原点=脚底（vmin_y=0）、身高 2.7、宽 1.6（T-pose）、
  每款 6 网格（leg×2/torso/arm×2/head）、**0 碰撞件**、材质纯白无顶点色（Kenney 白模，源仓同构）、
  每款自带 AnimationPlayer 27 clips（含 `walk` 0.67s，loop 未标记）。
- 两项拍板约束的落实：**本批不接骨骼动画**（拍板文本明确，AnimationPlayer 闲置，解扣候后续批）、
  **不臆造颜色**（白模=源仓 FBX 同款，换装属新设计候拍板）。

### 二十一-3、实现（全分支直译，proto.114 同构）

- `CampusSpike.BuildNamedStudent` 改造为全分支：
  - **主分支**：按名稳定哈希轮转（FNV-1a 32；Unity `string.GetHashCode` 运行时相关不可跨引擎
    复现，轮转语义「同名固定款、名间差异化」以固定算法承载，判据钉确定性不变量）→ 实例化
    → 自适应缩放（`1.45/rawHeight`，源仓同款门限 0.01）→ 脚底贴地（`Position.y=-BodyY`，
    ufbx 原点=脚底实测下的根系换算，源仓 `localPosition=0` 依赖其导入器原点约定，语义目标
    「学生站立贴地」一致，差异注记）。
  - **降级分支**：原胶囊三件套逐值保留（加载失败 `PushError` + 学生不消失）。
  - **碰撞统一**：沿用降级分支口径（r0.18/h1.7 中心在根）——源仓模型分支（r0.24/h1.45
    center(0,0.7,0)）与其降级分支本就异构，Godot 两侧统一，交互命中/挡玩家语义不因资产在场变化。
  - **两态接口**：`Setup` 两分支同传 headNormal/headFaceless；模型分支无 "Head" 节点
    （FBX 内部网格名小写 head），面容换装静默跳过 = 源仓模型分支同构，黑影态整模黑化候对接批。
- `StudentNPC` 类头注释同步（P1d「不引入资源」注记 → P7 批 1 已接入）。

### 二十一-4、判据（新增组，前置判据零改动）

- 审计新增第 44 组（AUD-255~258）：
  - `AUD-255` 12 款在盘 + SHA256 逐文件（D16/AUD-402 先例，哈希硬编码清单）；
  - `AUD-256a` 轮转确定性（同名两算同款）；`AUD-256` 六名 NPC 款名逐字（k/m/o/e/k/f，5 款差异化，
    FNV-1a 2026-11-17 实测）；
  - `AUD-257` 真模型挂接（StudentModel 在树、网格 ≥6/名）；
  - `AUD-258` 脚底贴地（世界 AABB 底部 |y|≤5cm）。
- P1a 新增 1 条（P2 场景段）：六名 NPC「真模型挂接+贴地+碰撞在树」合并断言。

### 二十一-5、四条基线（2026-11-17 复跑原文，HEAD 含批 1 全部改动）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538，持续时间: 158 ms

SPIKE_PASS built=933 waypoints=5 walked=101.4m time=15.7s final_pos=(15.352144, 0.850937, -77.10222) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1043

SCENE_AUDIT_PASS checks=164 na=2 failures=0 groups=44/44 unimplemented=0
```

判据只增：审计 159→164（+AUD-255/256a/256/257/258）、组 43→44、P1a 1042→1043；
走点五点与 2F 三段逐字零退化；na 仍 2（AUD-501/582）。

### 二十一-6、GUI 取证（出货包重导出实机）

- 重导出后新开局走动：远景教学楼/食堂前的命名 NPC（课代表/班主任/科任）呈现 Kenney Blocky
  真模型轮廓（头/躯干/四肢分明），脚底贴地；昼夜两图
  `builds/windows/shot-p7-01-npc-models.png`（夜）、`shot-p7-02-npc-models-day.png`（昼，不入库）。
- 门厅内三室友在玩家身后站位，本批截图未正面取到（机器侧 AUD-257/258 已逐名钉挂接与贴地，
  用户 Play 时顺带复核观感）。
- 时段/任务/作息链路随走动正常推进（05:37 清晨洗漱 → 06:25 早操 → 06:53 早自习，任务目标同步换装）。

### 二十一-7、结论

- 批 1 收口：资产 12 款入库（哈希判据）、主分支/降级分支全直译、判据 +5 条全绿、
  GUI 模型渲染与贴地取证通过。
- 候用户：①Play 亲手看命名 NPC 观感（白模=源仓同款；换装/上色属新设计候拍板）；
  ②FBX 动画解扣（walk/idle 循环驱动）候拍板后单独小批；③批 2 布局全量按提案推进
  （下一队列，一段一提交）。

## 二十二、P7 批 2：校园布局全量还原（2026-11-17，七段一段一提交）

> 提案 §3 范围逐段落地；拍板记录见 open-decisions P7 节。判据销账制（P7-3 授权）
> 本批销账清单：AUD-591（雾改名随操场）、AUD-441（语义区白名单扩容）、AUD-432（重钉文案）、
> AUD-501（NA→转真，D17 撤销）。前置判据其余零改动；走点五点+2F 三段逐字零退化。

### 二十二-1、七段提交清单

| 段 | 提交 | 内容 | 判据变化 |
| --- | --- | --- | --- |
| 动画解扣 | `087291e` | FBX 自带动画库驱动（walk/idle 循环、行为态切换、缺席停播；迁移计划 §3 预留项，用户放行） | +AUD-259（165） |
| 段 1/2 | `9cc34a2` | 操场（跑道 4 直段+12 弧+草场 26.4×22.4+白线）+ 停车场（32×26 沥青+车位线 14+挡车器 12+道闸 4）；雾粒子随源仓语义挪操场组心改名；TrackCenter 改指真操场 (-36,-28) | +AUD-617/618 组 46（173） |
| 段 3 | `514884b` | 图书馆（三层主体+石基座+门廊双柱+双开门扇+楼名匾+「图书馆」招牌+女儿墙/压顶/落水管 LibParapet/LibCap/LibPipe 独立前缀），落位教学楼西南 (-40,-60) | +AUD-619 组 47（177） |
| 段 4a | `d72b81f` | 围墙（四边墙段 9+压顶分缝+柱 66+校门楼含校名「实验中学」；西/东/北贴外环内缘 x±60/z=-135、南沿 SouthBoundary 线 z=51） | +AUD-620 组 48（181） |
| 段 4b | `e10b561` | 翻墙交互接线（4 缺口×双侧 WallBreachPoint：传送/禁足封锁/出校记账——E2 逃离结局实机路径打通） | +AUD-620e/f（183） |
| 段 5 | `95d8d5a` | 教学楼扩建：二号楼(高三)/三号楼(高二)壳体+走廊语义体积 ×6+室内门卫 6 名 | AUD-501 转真（na 2→1）+AUD-441 扩容（186） |
| 段 6 | `54d0e43` | 玩家房间家具补齐（床侧梁/床头板/床尾板/被褶/床下行李箱/书桌全套/暖瓶/值日角+DutyStation） | 无新增（既有组口径） |
| 段 7 | `0c6637d` | 路灯语义真位重钉（D14 替位撤销）+ 二/三号楼门口步道 ×2 | AUD-432 文案重钉（186） |

### 二十二-2、落位残差注记（全部如实随档）

1. **操场/停车场组心**：源仓原坐标 (-36,-28)/(36,-28) 直接落位（spike 世界外环 x±60 内）；
   停车场组心北移 4m（(36,-24)）避食堂西北角 5×1m 重叠。
2. **图书馆**：源仓 (-55,31)（教学楼区北端湖岸）→ spike 教学楼西南 (-40,-60)（spike 单栋教学楼
   + 操场占西侧，语义「主路西侧教学区旁独立楼」一致）；组 yaw90 以尺寸对调表达（门朝 +x）。
3. **围墙**：西/东/北墙贴外环带内缘（x±60/z=-135）；南墙沿既有 SouthBoundary 隐形墙线 z=+51
   （D14 土坎在墙外 1.2m 保留；内区南缘 z=35 与南墙间 16m 土带翻到墙内侧）。spike 南门楼 z=0
   与围墙校门 z=51 并存（双门楼为 spike 压缩布局残差，校名招牌落围墙门）。
4. **二三号楼**：源仓 (-38,32)/(-24,47)（朝东/朝南）→ spike (-14,-74)/(-40,-74)（均朝南——
   BuildingWithDoor 门恒在南脸，朝向残差注记）；与主教学楼/湖驳岸/图书馆间隙 2.5/6.9/0.6m。
5. **走廊体积**：TeachingBuildingCorridor ×6 放在各楼门厅隔墙后（实心壳内）——1F 门卫在门厅
   可达区可见、2F 门卫在实心壳内不可见（AUD-501 判据为语义体积 XZ 数学判定=源仓原口径；
   真室内 C 期内容候后续批）。
6. **环湖灯**：源仓距湖心 16.1~17.1 → spike 距湖心 16.3~17.9（镜像偏移），均在驳岸 r15.6 外。
7. **窗格**：图书馆 22 窗网格 + curtainSalt 窗帘随机不搬（spike 无窗格生成器；窗光片口径
   LibWin_* 独立命名不入 WGlow 灭灯分组——源仓该调用 WindowLightGroup.None 语义一致）。

### 二十二-3、四条基线（2026-11-17 复跑原文，HEAD `0c6637d` 含批 2 全部改动）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538

SPIKE_PASS built=1488 waypoints=5 walked=101.3m time=15.6s final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1043

SCENE_AUDIT_PASS checks=186 na=1 failures=0 groups=48/48 unimplemented=0
```

- 判据账目：审计 159→186（+27：AUD-259/617×5/618×3/619×4/620×6/501×3/441 扩容/591·432 销账改写）、
  组 43→48、na 2→1（AUD-501 转真，仅剩 AUD-582 永久 NA）、P1a 1043、单测 538；
- built=1488（933→1488，+555 件：操场 23+停车场 31+图书馆 39+围墙/柱/门 364+走廊体积 12+
  门卫 36+二三号楼 16+步道 2+玩家房家具 31）；
- 走点五点 101.3m（-0.1m 物理微差）与 2F 三段逐字零退化。

### 二十二-4、GUI 取证（出货包重导出实机）

`builds/windows/shot-p7b-01-campus.png`（主干道全景：二三号楼群+围墙轮廓+成排路灯+操场跑道边缘）、
`shot-p7b-02-library.png`（教学楼/图书馆一带+操场跑道 48m 距离指示=TrackCenter 真位生效；
右侧多名 Kenney 真模型 NPC）——不入库。时段/任务链路随走动正常推进。

### 二十二-5、性能复测（AUD-541 口径）

headless 自检 1488 件构建 + 45s deadline 内 SPIKE/P1A 全绿（实测 SPIKE 15.6s，与批 1 前持平）；
合批口径审计 AUD-541 无违规（共享材质零违规判据继续成立）。帧率级复测（实机 fps 采样）
候用户 Play 对照顺带观察。

### 二十二-6、结论

- 批 2 七段收口：校园从 933 件 spike 压缩布局 → 1488 件还原级布局（操场/停车场/图书馆/
  三栋教学楼/围墙+校门+翻墙/二三号楼/步道网/路灯真位）；
- AUD-501 转真（D17 撤销落实）、D14 替位口径撤销销账；
- E2 逃离结局实机路径打通（翻墙交互×4 缺口）；
- 候用户：①Play 亲手走一圈（重点：新校区观感、翻墙交互、二三号楼牌匾文案）；②帧率观察。
- 批 3（剧情内容量产）按 P7-4 拍板候下一阶段另立。

## 二十三、P7 批 3：剧情内容量产·机制三批落地（2026-11-18，P8-1/2/3/6 立项执行）

> 立项计划书见 [p7-batch3-narrative-proposal-2026-11-17.md](p7-batch3-narrative-proposal-2026-11-17.md)；
> 拍板记录见 open-decisions P8 节（用户 2026-11-17「同意」按建议全部通过）。
> 3d 学期口径定夺：**A 保持 8 天压缩+内容加密**（GDD 18 周扩展不再追）；3e 主线+E5 按 P8-5
> 候 3c 收口后单独拍板（本批不含）。台词初稿全部候用户分片审改（P8-7 流程）。

### 二十三-1、四批提交清单

| 批 | 提交 | 内容 | 判据变化 |
| --- | --- | --- | --- |
| 3a | `1fd549a` | 关系系统（RelationshipSystem：亲密度/可疑度内存账+四档位推导；Trust 既有存档账本不动，零存档变更）+对话选择器（钩子一次性→深交 Trust≥51→默认）+12 段台词初稿入库（6 NPC×钩子+深交，GDD §6.5 人设） | P1a 1058（+15）+内容计数 39/18 对账 |
| 3b | `1d30cc4` | 种群调度落地（P8-2）：方阵 12（跑道环 r13）+日常人流 10（四路线）建群+Director.Setup 接线；疏离三表现收敛版（Ignore/Pause/Detour 观感层，走近 2.5m 即恢复；旧诡异行为表停用） | P1a 1061（+3） |
| 3c | `c1e8248` | 线索系统（P8-3）：ClueSystem 五通道账本（8 条=真 4+假 4）+环境观察点 4 处交互收集+深交段联动收真线索+结局面板佐证行（只加展示不改判定线） | P1a 1065（+4） |
| 3f | `cbc1c3d` | 场景内容件（P8-6）：车辆 ×7+宣传栏+单杠+电池 ×4（含墙外西窄道奖励翻墙）；篮球架/足球门候批 3 续 | AUD-541 共享材质口径自证（车身材质改按名缓存） |

### 二十三-2、机制语义（对齐 GDD）

- **关系档位**（§6.2/§6.5）：陌生 0-20/熟络 21-50/信任 51-75/深交 76-100；深交段对话
  信任 ≥51 解锁；钩子/深交段完成一次性发放 Trust/Confidence/Suspicion（HookRewards 表驱动）。
- **疏离三表现**（§6.1b 收敛版）：Ignore=视而不见（走照走+头体调暗）、Pause=突然顿一下
  （Walk 中注入停顿 2.5s）、Detour=回头走（路径反转）；走近 2.5m 全部恢复如常——
  确定性抽签沿用 StableRoll（索引+时段+阶段+日），每天重抽。
- **线索**（§7.2/§7.3）：五通道统一 Collect（幂等）；真假标记（假线索=可现实解释的臆想，
  观察点交互收集）；佐证行进结局面板判定依据区（真线索 N/4 展示，不改判定线）。

### 二十三-3、四条基线（2026-11-18 复跑原文，HEAD `cbc1c3d` 含批 3 全部改动）

```text
已成功生成。
    0 个警告
    0 个错误

已通过! - 失败:     0，通过:   538，已跳过:     0，总计:   538

SPIKE_PASS built=1864 waypoints=5 walked=101.3m time=15.6s final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True
DORM2F_WALK end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
DORM2F_ROOM_WALK end=(23.20,3.85,-86.13) waypoints=2/2 fell=False
DORM2F_WATER_WALK end=(23.05,3.85,-81.23) waypoints=2/2 fell=False
P1A_PASS checks=1065

SCENE_AUDIT_PASS checks=186 na=1 failures=0 groups=48/48 unimplemented=0
```

判据账目：P1a 1043→1065（+22：关系档位/深交阈值/12 段入库/种群 22 人/收敛基准线/疏离 probe/
线索 4 条——路灯 8 条文案随真位销账）；审计 186 守恒（AUD-541 共享材质口径经车辆批自证）；
built 1488→1864（+376：人群 132+场景件 236+线索件 8）；走点零退化；na 仍 1。

### 二十三-4、候用户（非 agent 侧待办）

1. **台词分片审改**（P8-7）：12 段钩子/深交初稿见 ContentDrafts（每段标注功能与数值）——
   逐段替换后同步草案与代码（D9 流程）。
2. Play 对照：走动观察人群出勤/疏离观感；与 6 名命名 NPC 各交互两轮（钩子段→默认对话；
   信任 51+ 看 6 名的深交段）；环境观察点×4 与墙外电池拾取。
3. 批 3 续件：篮球架/足球门（体育器材剩余）；深交对话的线索佐证扩展（真线索 4→GDD §7 全量）。
4. 3e 主线+E5：候单独拍板（P8-5）。
