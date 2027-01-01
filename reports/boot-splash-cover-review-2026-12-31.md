# 启动动画 / 主菜单封面 现状评估报告（2026-12-31）

> 依据：2026-12-31 对本仓（`C:\Users\<user>\repo\DormitoryNotes`）的**只读静态核查**（读码 + 读图 + 像素/尺寸实测）。
> 范围：`project.godot`、`src/UI/BootSplash.cs`、`src/UI/MainMenuPanel.cs`、`src/UI/HudCanvasBuilder.cs`、
> `src/CampusSpike.cs`、`devtools/`（取证与自检口径）、`assets/boot/`、`reports/`（历史口径与北校区冻结表）。
> 状态：**仅评估，未改任何代码 / 资源 / 配置**；未启动引擎实跑，未做导出包观感核验（见 §6 未核查项）。
> 落盘：本文件为新增报告，未 commit、未 push。

---

## 1. 结论先行

三处「启动画面 / 封面」并存且互相遮挡，**主菜单那套「封面缓慢推近 + 逐项淡入」的启动动画在真实运行中 100% 看不见**——
它在 6.9s 的引擎内启动画面底下跑完了全程，玩家第一次看到主菜单时，封面推镜已经走到 98.6%、按钮淡入早在 1.3s 前结束。
再叠加一层引擎自带的程序化占位启动图，玩家实际看到的是「占位图 → 黑场 → AI 夜景 → 静止的主菜单」三段割裂体验。

美术侧同样不成立：两张主视觉画的是**带坡屋顶、烟囱、暖色窗光的西式砖砌楼**，而游戏内北校区是**平顶、米色、低多边形平涂**的体块，
2026-12-30 刚冻结的 21 栋坐标里没有任何一栋能对上封面上的建筑。

---

## 2. 现状清单：三处画面与其接线

| # | 画面 | 载体 | 资产 | 接线 | 触发时机 |
|---|---|---|---|---|---|
| A | 引擎启动画面 | Godot 内置 | `assets/boot/splash.png`（1920×1080，84KB，程序化绘制） | `project.godot:17-18` `boot_splash/bg_color` + `boot_splash/image` | 引擎加载主场景期间 |
| B | 引擎内启动画面 | `src/UI/BootSplash.cs` | `assets/boot/splash_hero.png`（2848×1600，**5.21MB**，AI 生成低多边形夜景） | `src/CampusSpike.cs:613-614`：`DisplayServer != headless && !_screenshotRun` 时 `UI.BootSplash.Attach(panels)`，`ZIndex=100` | 场景建好后即时 |
| C | 主菜单封面 + 推镜 | `src/UI/MainMenuPanel.cs` `PlayIntro()` | `assets/boot/menu_bg.png`（2047×1152，**2.95MB**，同风格 AI 夜景） | `src/UI/HudCanvasBuilder.cs:1295-1305` 建 `Cover` 节点；`MainMenuPanel.cs:191-257` 播放 | `Bind()` 尾 → `ShowPanel()` → `PlayIntro()` |

### 2.1 B 的时间轴（`BootSplash.cs:20-29`）

| 段 | 时间 | 内容 |
|---|---|---|
| 黑场淡入 | 0 → 1.1s | `_black` alpha 1 → 0（`FadeInSec`） |
| 标题淡入 + 微缩放 | 0.85 → 2.0s | 标题「住校手记」+ 强调条（`TitleStartSec/TitleEndSec`） |
| 副标题淡入 | 1.5 → 2.5s | 「一个学期，一点一点渗进来的日常」 |
| 跳过提示 | 1.2 → 1.8s 淡入，4.2 → 4.8s 淡出 | 「任意键跳过」 |
| 缓推镜 | 0 → 6.9s | 主视觉 scale 1.07 → 1.0（`ZoomSec`） |
| 停留 → 淡出 | 6.0s 起，0.9s | `HoldSec` → `FadeOutSec` |
| 任意键跳过 | 0.35s | `SkipFadeSec`，`SetInputAsHandled()` 不透传下层 |

### 2.2 C 的时间轴（`MainMenuPanel.cs:191-257`）

| 段 | 时间 | 内容 |
|---|---|---|
| 封面推镜 | 0 → 7.0s | `Cover.scale` 1.035 → 1.0，Sine/Out |
| 标题 | 0.05s 起，0.9s | 淡入 + scale 0.96 → 1.0 |
| 副标题 | 0.35s 起，0.8s | 淡入 |
| 五个按钮 | 0.55 / 0.61 / 0.67 / 0.73 / 0.79s 起，各 0.45s | 依次淡入 ⇒ **1.24s 全部完成** |
| 提示行 | 0.9s 起，0.5s | 淡入 |

---

## 3. 问题清单

### P0-1　主菜单「启动动画」被启动画面完全遮蔽，实际不可见

- 依据：`BootSplash` 挂在 `Panels` 画布、`ZIndex=100`，且其 `_hero`（不透明全屏 `TextureRect`）与 `_black` 覆盖整个视口；
  `MainMenuPanel` 的 `host` 是同一画布里**更早**加入的兄弟节点（`HudCanvasBuilder.cs:1274-1278` 先建，`CampusSpike.cs:608`），
  `BootSplash` 于 `CampusSpike.cs:614` 后建且 `ZIndex=100` ⇒ 绘制顺序恒在主菜单之上。
- 时间账：主菜单 `PlayIntro()` 在 `Bind()` 尾触发（`MainMenuPanel.cs:91-95`，与 `BootSplash.Attach` 同一帧前后），
  推镜 7.0s，而启动画面到 6.0s 才起淡出、6.9s 才完全退场。
- 结论：推镜进度在玩家可见的瞬间已是 6.9/7.0 = **98.6%**；标题与按钮的淡入在 **1.24s** 就已结束，
  全部发生在启动画面底下。玩家按任意键后 0.35s 淡出，露出的主菜单是**完全静止的终态**，没有任何过渡感。
- 附带：主菜单在启动画面底下**已被完全遮挡**，玩家想「点新开局」必须先按一次「任意键」——首屏存在 6.9s 的不可交互空窗。

### P0-2　主视觉画的不是北校区，与 2026-12-30 冻结坐标无一处可对应

- 依据（实拍/实图比对）：
  - `splash_hero.png`、`menu_bg.png`：三层西式砖砌楼，**坡屋顶 + 烟囱 + 竖棂暖光窗**，湿地面反射，体积雾夜空；
  - 游戏内北校区（`reports/relayout-P2-4-dorm.png`，2026-12-31 实拍）：**平顶、米色体块、方窗**，低多边形平涂，无屋顶坡度、无烟囱。
  - `reports/relayout-coordinates-freeze-2026-12-30.md` §3.1：21 栋全部是「条带示意」，进深 2.3–6.8m，
    **图上无任何高度/层数标注**；封面上的三层砖砌楼在冻结表里没有对应项。
- 风险：`ARCHITECTURE.md:13` 已立「⛔ 只做北校区」的硬规则。封面/启动图是玩家对北校区的**第一印象**，
  现在这张第一印象既非北校区，也非游戏实景。
- 诚实边界：两张图生成于 2026-12-07，早于 2026-12-30 的坐标冻结；**无法判定**其是否参照了南校区素材
  （无出图提示词留档），但**可以判定**它没有依据北校区平面图——这是一张通用 AI 夜景，不是这个学校。

### P0-3　美术语言与引擎内实景相反（不是「原样贴图」问题，是「贴错了美术语言」）

- 游戏内是**平涂、低饱和、日光冷灰-米色**（`relayout-P2-*.png`）；
- 封面/启动图是**写实细节、暖橙窗光、湿地反射、星空薄雾**的高完成度夜景插画。
- 两者不是同一种美术。当前 `CoverTint` 只做压暗（`HudCanvasBuilder.cs:1307-1315`，alpha 0.58），
  `MenuCard` 只做按钮托底，**没有任何色调统一/景深衔接处理** ⇒ 主菜单点进去像换了一个游戏。

### P1-1　引擎启动图（A）与引擎内启动画面（B）割裂，且 A 是占位感很强的程序化图

- `assets/boot/splash.png` 实际内容：一根路灯 + 两块带方窗的黑块 + 烧进像素的标题与「v0.1.0」，深蓝渐变底。
- 它仍是 `project.godot` 的 `boot_splash/image`，**在引擎加载场景时真实显示**；
  而 P18 之后真正的开机动画改由 B 承担（`reports/archive/legacy/p18-closeout-2026-11-22.md` 与 `BootSplash.cs` 头注释），
  `project.godot` 没跟着改 ⇒ 开机必然是 A → B 两段。
- 这张图同时是**唯一带版本号**的画面，而版本号会在后续发布变化（`config/version` 需手改图）。

### P1-2　启动画面版式写死绝对像素，换比例就压到建筑上

- `BootSplash.cs:100-124`：强调条 `(1186,430)`、标题 `(1184,452)`、副标题 `(1190,604)`、提示右下角，
  全部是 `PlaceTopLeft` 绝对坐标，**依据是「hero 图右侧 40% 是干净夜空」这一构图**。
- 但 `project.godot:32` 是 `window/stretch/aspect="expand"`：21:9 下视口变宽（如 2560×1080），
  标题 x=1184 落到屏幕 46% 处，正好压在宿舍楼上；竖屏（如 1080×1920）下 hero 被大幅裁切，
  同理压楼。`BootSplash` 自己跟了 `SizeChanged`（`ApplyViewportSize`），**但子控件不跟**。

### P1-3　时长注释与代码不符（13s / 2.4s vs 实际 6.9s / 0.9s）

- `devtools/Dd3dDebugOverlay.cs:65`：「跳过开机启动画面（BootSplash 约 13s）……即淡出（0.35s）」——注释里的 13s 是旧的，
  淡出 0.35s 指的是按键跳过那一档（`SkipFadeSec`），但写在同一句里极易误读；
- 实际总时长 = `HoldSec(6.0)` + `FadeOutSec(0.9)` = **6.9s**。
- 影响面：任何按「13s」排期的取证脚本/录制流程都会与实际差一倍。

### P1-4　零门禁覆盖

- `tests/` 全量检索**无** `BootSplash` / `PlayIntro` / `menu_bg` / `splash` 任何断言。
- `BootSplash` 在 headless 与截图模式下**明确不挂载**（`CampusSpike.cs:613`），⇒ `P1aSelfTest` / `--audit` / 五门禁读数**不覆盖**这块画面。
- 后果：改时间轴、改坐标、改资产引用，不会被任何现有门禁发现；取证侧只能靠 `P22GateShot.cs:1520-1523` 手工隐藏节点绕开。

### P1-5　资产体积与分辨率口径

- `splash_hero.png` 5.21MB（2848×1600）+ `menu_bg.png` 2.95MB（2047×1152）= **8.16MB PNG**，
  两份 `.import` 均为 `compress/mode=0`（无损，且未启用 VRAM 压缩）；Godot 侧设计分辨率是 1920×1080，
  hero 是 2848×1600（多余像素只在放大时有效，属浪费）。
- 对照：`README.md` 记录导出包约 213.4MB，8MB 的纯装饰资产占比虽小，但**开机第一帧就要整张解码进显存**。

### P2-1　`splash.png` 已是死资源（仅 `project.godot` 引用），却仍是唯一显示版本号的地方

- 全仓检索：除 `project.godot:18` 与 `.import` 外无任何代码引用。
- 与 P1-1 联动：它不是「没用所以删」，而是「引擎仍在用它」——处置必须两处同改。

### P2-2　README / ARCHITECTURE 均无启动画面与主菜单封面的口径文档

- `README.md` 全文检索「启动 / 主菜单 / 封面」：**无一条**描述启动画面或封面；
  `ARCHITECTURE.md` 只有 §6「README 展示图 → §8.1 真实性红线」的间接约束，§8.1 正文在 `README.md` 内亦检索不到。
- ⇒ 这块画面没有可追溯的口径（谁生成、依据什么、算不算「展示图」），后续任何人接手都可能重画一张。

### P2-3　「任意键跳过」提示提前消失

- 提示 4.2 → 4.8s 淡出，而画面到 6.9s 才结束 ⇒ 最后 2.1s 无任何可跳过提示（按键仍生效，但用户不知道）。

---

## 4. 处置建议（本轮不执行，仅供拍板）

### 4.1 口径层（先定，再动代码）

1. **启动画面只保留一处**：建议保留 B（引擎内），把 `project.godot` 的 `boot_splash/image` 指向同一张图（或去掉引擎启动图只留 `bg_color`），
   消除「占位图 → AI 夜景」两段感。
2. **主菜单封面与启动画面合流**：若两者都用同一张主视觉，需重排 C 的时间轴（推镜时长改为「启动画面淡出后才起算」），否则 P0-1 无解。
   另一条路是**放弃主菜单推镜**，接受「打开即静止」，把设计意图改成别的过渡（如按钮由下往上滑入）。
3. **美术基线**：以 2026-12-30 冻结的北校区坐标为准重做主视觉（或直接用引擎实景取景），
   并与 `relayout-P2-*.png` 的低多边形平涂色调对齐；同时解决 P0-2 / P0-3。
   ⚠️ 依据 `docs/north-campus-only.md` 与 `ARCHITECTURE.md:13`，出图提示词必须只使用北校区信息。

### 4.2 工程层

4. 启动画面版式从绝对像素改为**锚点/相对布局**（锚右缘、随视口重排），修 P1-2。
5. `Dd3dDebugOverlay.cs:65` 的「13s / 2.4s」注释按实测改为 6.9s / 0.9s，修 P1-3。
6. 资产：hero 按 1920×1080 设计分辨率重出或降采样；开 `compress/mode` 压缩；`splash.png` 与 `project.godot` 一并处置，修 P2-1。
7. 补一条门禁（例如「启动画面时间轴常量与文档一致」+「启动画面资产存在且可解码」），修 P1-4；
   注意：headless 不挂载 ⇒ 门禁须走**纯常量/静态断言**或单开一条 GUI 冒烟路径，不能指望五门禁读数。

### 4.3 文档层

8. 在 `README.md` 增补「启动画面与主菜单封面」小节，登记素材出处、构图留白约定、可跳过行为、动效关闭口径（P9-D3 无障碍）。
9. 若保留 `README.md` 展示图，注意 §8.1 真实性红线：图必须来自真实运行（`assets/boot/*.png` 是 AI 图，**不得**当作实拍展示图使用）。

---

## 5. 与既有门禁的关系

- 本次为只读评估，**未触发任何门禁**（未改代码 / 资源 / 配置，未运行 `tools/verify.ps1`）。
- 记忆中「报告里写 Markdown 图片语法示例会自举触发 `audit-image-alt`」——本报告**未使用任何 Markdown 图片语法**，
  所有图均以文字描述 + 文件路径指代，不含图片嵌入片段。
- `reports/` 下的 PNG（`relayout-P2-*.png` 等）为本仓既有取证产物，本报告未新增、未修改。

---

## 6. 未核查 / 不声称

- **未启动引擎实跑**：P0-1 的「主菜单动画不可见」是按绘制顺序与时间轴**推算**得出，未以实机录像复核；
  若要做实机取证，建议用 `--screenshot` 之外的 GUI 路径录一段开机（注意 `BootSplash` 在截图模式下不挂载）。
- 未核验导出包（`builds/`）内的实际观感与包内首帧表现。
- 未核查两张 AI 图的出图提示词与来源记录（仓内未见留档），故对 P0-2 只断言「未依据北校区」，**不**断言其参照了南校区。
- 未评估 `splash.png` 若被替换后对旧存档/既有录制流程的影响（仅 P18 报告提到过一次导出包实拍）。

---

## 附：本次核查的可复核命令

```text
# 三张启动/封面资产的实际尺寸与体积
python -c "from PIL import Image; import os; [print(p, Image.open(p).size, round(os.path.getsize(p)/1048576,2)) for p in ['assets/boot/splash_hero.png','assets/boot/menu_bg.png','assets/boot/splash.png']]"

# 关键接线点
project.godot:17-18           # boot_splash/bg_color + boot_splash/image
src/CampusSpike.cs:611-614    # BootSplash 挂载条件
src/UI/BootSplash.cs:20-29    # 时间轴常量
src/UI/BootSplash.cs:100-124  # 绝对像素版式
src/UI/MainMenuPanel.cs:191-257   # PlayIntro 时间轴
src/UI/HudCanvasBuilder.cs:1280-1336  # Cover / CoverTint / MenuCard
devtools/Dd3dDebugOverlay.cs:65     # 13s / 0.35s 注释
devtools/P22GateShot.cs:1517-1523   # 取证侧隐藏 BootSplash
```
