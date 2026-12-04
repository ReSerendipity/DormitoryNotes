# 下一轮开工提示词 · DormitoryNotes Godot 迁移收口（2026-12-03 快照）

> **这份文件怎么用**：新会话开始时，把整份文件交给 AI（或让它 `Read reports/blender-migration/NEXT-SESSION-PROMPT.md`），
> 然后按 §13 的开工清单走。它是「状态快照 + 待办 + 验收」，不是规范正文；
> 规范以 `README.md`（建模政策）、`docs/agent-contract.md`（治理）和 `reports/blender-migration/FINAL.md`（口径总账）为准。

---

## 0. 一句话现状

《住校手记》的 Godot 迁移（S00–S18）已经收口：126 件 Blender GLB 入库、显存 5535 → 1922 MB、
§九·5 六条视觉遗留全部修完、安卓真机首轮与夜景对照已完成、移动端动态分辨率（DRS）已上线并实测
（夜景正立面 33.7–36.3 → **52.5–53.8 fps**）、性能回归门禁已落地。
**代码几何已从 238 降到 57 处（P1-2 到 S42；校门 10 处 fallback 已经用户同意删除，余下为钉死件/地面薄板/亮窗玻璃）、P1-1 三机位验收已过（移动端 2 splits / 55 m，最终复测 60 fps 量级）、P3-4 已确认无需 rebase（线性领先 142 个提交）；剩下的是「重出干净包 + 真机复测」与「是否 push」两件事。**

---

## 1. 你的角色与工作方式

- 你是本仓的工程 agent，负责把 §8 的待办逐条推进到「有数据、有提交、有文档」。
- **默认自己动手**：本机 PowerShell + Blender + Godot + adb 直做；不派子 agent、不写「方案请示」等拍板。
- **分刀提交**：一刀只装一件事（资产 / 代码 / 文档分开），每条提交正文里带实测数字。
- **不中途停**：一条任务做到「门禁绿 + 文档更新 + 提交」再开下一条；卡住时先换验证手段，别空转。
- **只做被要求的事**：没明确要求的重构、改玩法、改数值、加新范围一律不做。

---

## 2. 项目速览

| 项 | 值 |
|---|---|
| 引擎 | Godot **4.7.2 stable mono**（.NET 9） |
| 仓根 | `<repo>`（= 本文件所在的仓库；下文所有相对路径都相对它） |
| 主场景 | `res://src/Main.tscn` |
| 玩法代码 | `src/`（C#，`DormitoryNotes.*` 命名空间） |
| 场景构建 | `src/CampusSpike.cs` 运行期搭整个校园（约 1891–1893 个节点，`SPIKE_BUILT nodes=…`） |
| 视觉资产 | `assets/art/models/<category>/*.glb`（cls / dorm / hall / npc / teach / lib / cant / gate / veg / site / _sample） |
| 资产源码 | `art/src/<category>/*.blend`（11 个，必须入库） |
| 资产工具 | `art/tools/build_*.py`、`export_kit.py`、`set_tex_import.py`、`check_no_code_geom.py` |
| 架构 | `ARCHITECTURE.md`（组件与依赖方向、变更影响面） |
| 收口总账 | `reports/blender-migration/FINAL.md`（§三 性能、§四 AUD、§九 风险、§十 命令、§十一 提交表） |
| 迁移派工 | `reports/blender-migration/README.md` + `PIPELINE.md` + `S00–S17-report.md`（S18 收口见 FINAL.md） |

**视觉几何硬约束（2026-11-28 起）**：一律 Blender 建模导 GLB；C# 只保留碰撞体、语义区、锚点、合批与灯光。

---

## 3. 不可违反的约束（违反即回退）

1. **代码几何只许降不许升**：`python art\tools\check_no_code_geom.py` 必须 `PASS ... hits=57 baseline=57`
   （分文件：`CampusSpike.cs` 56 / `World/ClassroomPilot.cs` 0 / `PlayerAvatar.cs` 1，
   基线冻结在 `art/tools/code_geom_baseline.json`。白名单：`P1aSelfTest.cs`、`P22GateShot.cs`、`World/PropColliders.cs`。
2. **贴图口径**：最大边 ≤1.5 m 用 1024²、>1.5 m 用 2048²（`export_kit.py --tex-max`）；
   `assets/art/models/**` 全部 VRAM 压缩（`compress/mode=2`，法线走 BC5）；
   `assets/art/surfaces/AC_*` 六张按 **AUD-551 必须无损**（压缩会在整片路面出带状）。
3. **夜景亮窗口径**：每片亮玻璃挂一盏 Spill 点光 `energy 0.55 / range 2.4 / ShadowEnabled=false`，
   亮玻璃材质 **Unshaded**、`Roughness 0.45`（不是 0.03，否则白天出点状高光）；
   宿舍窗 pane `z=-78.9905` 必须排在竖挺 `-78.9825` 之后，否则十字挺被盖。
4. **只出 debug 包**：发布前不生成 release keystore / 正式包（本条是用户明确定的规矩）。
5. **git**：不 `git add -A`；不 stash / 删除 / 回滚用户未提交的改动；提交用 `git commit -s`（DCO）+
   noreply 身份（当前配置 `Doro <259081123+ReSerendipity@users.noreply.github.com>`）；
   **入库文件不得出现本机绝对路径与用户名**（用 `%USERPROFILE%`、`<repo>` 代替）；不动 `local/`。
6. **不新建禁入目录**：`docs/plans`、`docs/project`、`docs/agents`、`docs/execution`（治理规定）。

---

## 4. 环境准备（每个 PowerShell 进程重设一次）

```powershell
Set-Location <repo>
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")
$blender="$env:PROGRAMFILES\Blender Foundation\Blender 5.3\blender.exe"
```

- **Bash 不可用**（Windows 主机），一律 PowerShell 7；多行文本用 `@'…'@`，没有 heredoc。
- **导出/跑取景前必须设 `DOTNET_ROOT`**，否则 .NET9 程序集加载失败、APK 里没 dll、开机崩。
- 单次命令上限 5 min：APK 导出（4–6 min）要用 `run_in_background` 或 `Start-Process` 起后台。
- 已知可忽略的导出噪声：`ERROR: EditorSettings not instantiated yet ...`，只要 `export_exit=0` 即成功。

---

## 5. 门禁（六条，全绿才算过）

```powershell
# 1) 编译
dotnet build DormitoryNotesGodot.csproj -v q --nologo            # 0 error（38 警告是基线）
# 2) 单测（上次 605/605，2026-12-02；WO 批改过 P1aSelfTest，之后必须重跑确认）
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo
# 3) 场景自检 + 行走（headless）
& $godot --path . --headless                                      # 期望 SPIKE_PASS built=… walked=… on_floor=True + P1A_PASS checks=…
# 4) 审计
& $godot --path . --headless -- --audit                           # SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48
# 5) 代码几何护栏
python art\tools\check_no_code_geom.py                            # CHECK_NO_CODE_GEOM_PASS files=2 hits=57 baseline=57
# 6) 性能回归（GUI，3 次中位数，+8% 判红；0=PASS 1=回归 2=跑挂）
pwsh -NoProfile -File tools\perf_regression.ps1
```

> 当前 HEAD 口径（2026-12-04 S42 后实测）：build 0 error、
> headless `SPIKE_PASS built=1699 walked=101.3m on_floor=True` +
> `DORM2F_WALK 4/4`/`ROOM 2/2`/`WATER 2/2` + `P1A_PASS checks=1102`、
> audit `checks=219 na=1 failures=0 groups=48/48`、`dotnet test` 605/605、
> code geom `hits=57 baseline=57`。
> perf 未在 S36–S42 复测（S40 内衬/S41 空调外机/S42 删 fallback 均不在主性能机位
> 视野内；S36–S42 只减源码盒体）；最近一次实测见 FINAL §九·4 与 §6
> （`--p1perf` dc≈1224 / prim≈1.78M / vram 1726 MB）。
> `P1A` 的 checks 数会随内容变，以实际输出为准，不要背数字。

---

## 6. 当前状态（2026-12-03 10:30）

### 6.1 已完成

- **迁移 S00–S18**：126 件 GLB / 190.4 MB / 11 个 `.blend` / 33 张图集；显存 5535 → 1922 MB（tex 1768 / buf 54）。
- **§九·5 六条视觉遗留全部收口**：窗玻璃点状高光（Roughness 0.03→0.45）、屋顶天线细斜线（确认为有意剪影）、
  湖岸黑竖块（外坡改 bankstone、删草簇柱）、半沉混凝土管（泡水电池挪到 `(14,0.45,-66)`）、
  悬空黑牌（改 `site_clue_stake` 立地木牌）、散石低模（`site_boulder_a/b/c`，subdiv 4）。
- **§九·7 安卓真机首轮**：19:00 校门 59.6 / 59.5 fps，无 >33 ms 帧。
- **夜景实机对照**：定位到「视锥里亮窗/灯越多越慢」，正立面 21:00 是这台机的 fill 下限（改前 33.7–36.3 fps）。
- **§九·8 移动端动态分辨率（DRS）**：`src/Core/DynamicResolution.cs`，只调 `Viewport.Scaling3DScale`（0.90 ↔ 0.60），
  HUD/UI 不受影响，桌面与 headless inert；信号优先 GPU 帧时（Vulkan timestamp），取不到退回帧距。
  实测：夜景 0.75 档 **52.5–53.8 fps**；日景 0.85 档 **58.0 fps**、0.90 档 54.8 fps。
- **§九·1 安卓内存已测**：PSS **1.08–1.10 GB** / RSS 1.25 GB（Native 738–743 MB、Graphics 195–196 MB、EGL 49 MB），
  重启+再读档一轮无净增长。
- **§九·4 性能门禁**：`tools/perf_regression.ps1` + `tools/perf_baseline.json`（33.68 ms，+8% 判红）。

### 6.2 最近提交（HEAD 往下）

```
aaea272 test(perf): 性能回归门禁 + 基线，FINAL §九·1/§九·4 补实测
b78c2d1 docs(perf): 补 DRs 两张实拍 + 修正 23:06 那组的热状态标注
2a62fcb docs(perf): FINAL §九·8 动态分辨率——53.8 fps、热状态口径与锁屏的坑
2ea927b perf(mobile): DRS 升档提速到 4 s / 0.10（帧距兜底仍 10 s / 0.05）
3d224d9 perf(mobile): 动态 3D 分辨率（DRS）兜底夜景正立面 fill
f8a5b9f feat(hero+world): WO-09c 长凳坐下/起身入玩法（sit_bench + 交互链路）
a6af0a9 docs(android): 夜景实机对照 —— 21:00 亮窗/Spill 成立，正立面 34 fps 是本机下限
7270daf feat(hero+asset): WO-08d 带头主角入库、WO-10c 人群换 v5、WO-09 姿态动画 6 clip
57dec6b docs(android): 真机验证记录 —— RMX5010 / Vulkan Forward Mobile 59.5 fps
```

### 6.3 工作区是脏的（**重要，先看清楚再动手**）

截至本文件生成时，工作树里有一批**别人（并行 WO 线）未提交的改动**：

```
 M art/tools/derive_hero_poses.py      M src/CampusSpike.cs           M src/PlayerAvatar.cs
 M assets/.../ai_hero_v4_all.glb       M src/Core/GameEvents.cs       M src/Pressure/DelusionSystem.cs
 M src/FirstPersonController.cs        M src/P1aSelfTest.cs           D src/World/BenchInteractable.cs(+uid)
 M src/P22GateShot.cs                   ?? src/World/SitInteractable.cs
 ?? assets/art/models/site/site_{clue_stake,boulder_*}.{glb.import,colliders.json,png…}
 ?? reports/_dn_*.json 等取证文件
```

**处理原则**：不提交、不 stash、不回滚、不格式化这些文件；要跑门禁/出包就用当前工作树跑，
但在提交说明里写清「本刀只动 X，其它改动属 WO 线」。等 WO 线收口（工作树干净）后再做 §8 的 P1-1。

---

## 7. 真机调试手册（RMX5010）

| 项 | 值 |
|---|---|
| 设备 | realme RMX5010 / Android 16 / Adreno 830 / arm64-v8a / 2780×1264 横屏（adb 序列号 `dc57ebe3`） |
| 包名 / Activity | `com.reserendipity.dormitorynotes` / `com.godot.game.GodotApp`（**未导出**，`am start` 会报 not exported） |
| 启动 | `adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1` |
| 日志 | `adb logcat -d -s godot:V`（DRS 每 5 s 一行 `[DRS] state …`） |
| 包 | `builds\android\DormitoryNotes-debug.apk`（当前一份 **1,060,055,873 B，2026-12-03 20:39:02**，从 `8275b76` 工作树导出；WO 未跟踪资源仍在树里，未提交） |
| 安装 | `adb install -r -d builds\android\DormitoryNotes-debug.apk`（同 debug keystore，数据保留） |

### 7.1 改游戏内时间（暂停菜单没有时间项）

```powershell
adb push reports\_dn_road_night.json /data/local/tmp/save_rn.json
adb shell chmod 644 /data/local/tmp/save_rn.json
adb shell run-as com.reserendipity.dormitorynotes cp /data/local/tmp/save_rn.json files/save_auto.json
adb shell am force-stop com.reserendipity.dormitorynotes
adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1
# 等 ~24 s 到标题页，点「继续」：物理坐标 (1390, 617)
```

- `CurrentTime` 是**分钟制**：`1140=19:00 / 1260=21:00 / 1410=23:30`。
- **游戏内 1 分钟/秒**（`TimeManager` 只在 `GameState.Playing` 走表）：一条 15 s 的 trace 只覆盖 15 分钟游戏时间，
  报帧数必须标「游戏内时段」；「日景」窗口只有读档后约 40 s。
- HUD 时钟 **8 s 无输入自动淡出**（`HudAutoFade.Attach(hud, 8f, …)`），要读时间就进场景立刻截图。
- 存档备份：`reports/_dn_save.json` 是**用户原始档**（`CurrentTime=1410`，位置 `(-4.232, 0.851, -23.720)`）；
  测完务必恢复它，别拿测试档覆盖玩家的进度。

### 7.2 UI 物理坐标（2780×1264）

| 控件 | 坐标 |
|---|---|
| 暂停键 | (2691, 224) |
| 暂停菜单·继续游戏 / 保存 / 读档 | (1390, 476) / (1390, 556) / (1390, 639) |
| 存读档面板·关闭 | **(1390, 982)**（盒 x 1274–1507 / y 956–1009；按缩略图比例估会差 60 px） |
| 标题页·继续 | (1390, 617) |

### 7.3 量帧与截图

```powershell
adb shell atrace -t 15 gfx *> reports\_dn_trace_xxx.txt
python tools\atrace_fps.py reports\_dn_trace_xxx.txt "label"       # 数 QueuePresentKHR，读 fps/median/p95/>33ms
adb shell dumpsys thermalservice | Select-String "Thermal Status"  # **报帧数必须带它**
adb shell screencap -p /sdcard/x.png; adb pull /sdcard/x.png reports\x.png   # 不要用 exec-out（PowerShell 会写坏 PNG）
```

**两条硬规矩**：
1. **热状态**：连跑约两小时会到 `Thermal Status=3`（SEVERE，CPU0 85–92 °C），那时 0.65 档也只有 34.5 fps，
   任何分辨率都换不回 60；只有 `status=0/1`（CPU ≈39 °C）的数才可信。停应用+息屏 9–15 分钟可回 0。
2. **锁屏**：`keyevent 26` 息屏会让设备重新上锁，之后 `monkey` 只把游戏拉后台、点屏幕只亮锁屏，
   `wm dismiss-keyguard` / 上滑 / `keyevent 82` 都解不开——**复测前先人工解锁并保持亮屏**。
   另外 `adb shell input keyevent` 到不了 Godot（F6/Insert/B/P 无效），只有触摸有效。

---

## 8. 待办清单（按优先级；每条含 步骤 + 验收 + 坑）

### P1-1 重出包 + 真机复测（已收口：移动端 2-split 阴影）

- **2026-12-04 12:23 已收口**（HEAD `9b869bc` + 代码 `c364bae`）：Android 阴影从 4 splits / 70 m 收到
  **2 splits / 55 m**（PC 高档仍 4 / 70）；debug 包 **1,082,373,627 B / 12:23:29**，`adb install -r -d`
  覆盖装。三机位各一条 15 s atrace，全程 `Thermal Status=0`：
  19:00 主路 **58.9 fps @0.90 / p95 18.28 / >33 ms 0.9%**（≥57 过）；
  21:00 正立面 **57.3 / 20.19 / 3.4%**（≥50、p95≤35、≤10% 全过）；
  21:00 图书馆 **57.7 / 18.62 / 2.2%**（三项过）。三机位 DRS 都稳定在 0.90。
  PC `--p1perf`：`dc=1214 / prim=1,795,994`，资产批次只比 1225 少 11 dc，提升主因是阴影级联减半。
  归因未单独出 Android 4-split 对照包，按 PC dc A/B 与 `--perf-noshadow` 差给出。实拍见
  `reports/s19-p11shadow-head-1900-road.png` / `-2100-nightface.png` / `-2100-lib.png`。
- **视觉取舍待确认**：55 m 外无远景阴影、近景只剩 2 级联；近景树/灯杆/角色投影仍在，但该档位是否接受
  需按实拍确认。若退回 4 splits / 70 m，日景会回到 52.4 fps 量级。
- **2026-12-04 19:40 S34–S38 后最终验收**：工作树 HEAD `dea6ae2` + 并行 S39（只删 `roofAntenna`
  死分支，运行期等价、未提交）重出 **1,082,395,808 B / 19:29:07**，覆盖装后三机位各 15 s，
  `Thermal Status=0`：19:00 主路 **60.3 / p95 16.78 / >33 0.0%**；21:00 正立面 **60.0 / 18.32 / 0.0%**；
  21:00 图书馆 **60.2 / 16.78 / 0.0%**，三机位 DRS 0.90。比 12:23 包 +1.4 / +2.7 / +2.5 fps。
  实拍 `reports/s19-p11shadow-final-{1900-road,2100-nightface,2100-lib}.png`，报告
  `reports/s19-p11-shadow-final-acceptance.md`。视觉上近景投影都在、55 m 外无可见断裂；
  用户已确认 2 splits / 55 m 档位。
  S33 `NamePlaque_Teach already has a parent` 与 S34 `Parapet_Canteen_B/F` 同类报错
  已在 S41 修复（对 GLB 内部真实父级 `RemoveChild`），直接路径已建立。
- **历史基线（2026-12-03 20:39，HEAD `8275b76`）**（提交 `fd4615f`，回填 `fa3ee65`，诊断 `fcd7638`）：
  debug 包 1,060,055,873 B；六门禁全绿；三机位均为 `Thermal Status=0`：
  19:00 主路 **52.4 fps @0.75 / p95 33.37 / >33 ms 9.3%**（57 未过）；
  21:00 正立面 51.4 + 50.8 @0.75 / p95 33.6 / >33 ms 10.1–10.3%（fps、p95 过，>33 ms 差 0.1–0.3 点）；
  21:00 图书馆 55.0 @0.90 / >33 ms 5.8%（三项过）；PSS 1.04 GB。
- **DRS 调参已做 A/B 并全部回退**：`GpuUpMs 13.5` 只到 54.5 @0.90；`MaxScale 0.85` 冷机 51.2/51.9；
  15 帧中位无收益，45 帧中位 + 1 s 降档确认能让 0.85 稳住但仍 51.2–51.9。**不要再重复这三组调参**，
  57 的缺口在长帧/CPU，不在 0.75/0.85/0.90 的缩放档。
- **已定位（2026-12-03 23:2x，simpleperf 10 s，前后 `Thermal Status=1`）**：`VkThread` **86.62%**
  CPU 采样，主线程 1.20%；VkThread 内 libgodot 37.14% / Adreno 30.64% / libc 17.38%，调用栈
  `onVkDrawFrame → GodotLib.step`。结论：**渲染提交线程 CPU 饱和**，不是主线程 GC、不是 GPU fill；
  DRS 三组 A/B 全否。下一步压 draw call / 材质切换，先按组数出 1227 dc 的大头；在 dc 降下来前
  不再调 DRS。原始报告见 `reports/s19-p11-simpleperf-day.txt`。

- **当前包/代码状态**：`builds\android\DormitoryNotes-debug.apk` 已重出为 12-04 **22:06:37**
  从 HEAD `67b2dac`（S42 后）导出的 **1,082,404,309 B** 包，SHA-256
  `993A8BCE45A0D9FE8CE880189EAA0C7756B4E93811B1B4A731147357920C4FDD`，
  v2/v3 签名验证通过；**22:18:33 已安装到 `dc57ebe3` 并完成三机位复测**：
  19:00 主路 **60.2 fps / p95 16.82 / >33 ms 0.0%**（Thermal 1）、21:00 正立面
  **60.0 / 18.25 / 0.0%**（Thermal 1）、21:00 图书馆 **60.1 / 16.84 / 0.0%**（Thermal 0），
  DRS 均 0.90；相对 P1-1 基线 60.3 / 60.0 / 60.2 无回退。
  P1-1 三机位 60 fps 量级已过；P1-2 已到 **57 处**（S39 `fd2692f` 删死分支 +
  S40 `284742a` 内衬合并 + S41 `d94f199` 空调外机 + S42 `67b2dac` 校门 fallback，
  HEAD 口径一致）；当前 APK 已含 S40/S41/S42。
  真机量尺必须 `atrace -b 65536`，默认 2 MB 缓冲丢事件会假报 59 fps。
  测试后已恢复用户存档与 `stay_on_while_plugged_in=0`，应用已停止。
- **历史步骤（已完成）**
  1. 确认 `git status` 只剩本刀改动、`src/Core/DynamicResolution.cs` 未被动过；
  2. 跑 §5 六门禁（含 `dotnet test`，确认 P1a 检查数变化是 WO 线预期内的）；
  3. `& $godot --path . --export-debug "Android" builds\android\DormitoryNotes-debug.apk`（后台跑，`export_exit=0`）；
  4. `adb install -r -d`；`adb shell dumpsys thermalservice` 确认 `status=0/1`；
  5. 三个机位各一条 15 s trace + 一张截图：19:00 校门（`_dn_road_day` 改 1140）、21:00 正立面（1260）、
     21:00 图书馆贴墙（`_dn_save_lib_night`）；每次记 `[DRS]` 档位与热状态；trace 必须 `atrace -b 65536`；
  6. `dumpsys meminfo` 记 PSS/Graphics；
  7. 性能基线本轮**未**重取：5 次采样里有一次 `6.87 ms / dc 1219` 的未建完场景读数，保留 33.68 ms
     基线，理由见 FINAL §九·4；
  8. 更新 FINAL §九·7/§九·8 的「当前包」口径与 §十一 提交表。
- **验收**
  - 夜景正立面 ≥ **50 fps**，p95 ≤ 35 ms，>33 ms ≤ 10%；
  - 日景同机位 ≥ **57 fps**；
  - 门禁六条全绿；性能回归 `PERF_GATE_PASS`（基线仍 33.68 ms，本轮未更新，理由见 FINAL §九·4）；
  - PSS ≤ 1.2 GB；真机无闪退、无 >500 ms 卡顿。
- **坑**：导出要 `DOTNET_ROOT`；改时间要「force-stop → monkey → 点继续」，游戏内读档面板点不动自动槽；
  测完恢复 `reports/_dn_save.json`。

### P1-2 §九·3：238 处代码几何 → Blender 件（最大一块，按批推进）

- **背景**：`check_no_code_geom.py` 冻结 `CampusSpike.cs` 56 / `World/ClassroomPilot.cs` 0 / `PlayerAvatar.cs` 1（2026-12-04 S42 后，共 **57**）。
  这些是教学楼内部剩余盒体、看台/跑道弧段、停车道闸、宿舍 2F 等。
- **方法（每批都走同一套）**
  1. 在 `art/src/<category>/*.blend` 里建模（1 unit = 1 m、pivot 底面中心、正面 -Z、禁止非均匀缩放、单件 ≤2 材质槽）；
  2. `python art\tools\build_*.py` 导 GLB 到 `assets/art/models/<category>/`，贴图按 §3.2 口径；
  3. 生成 `.colliders.json`（碰撞由 `World/PropColliders.cs` 读，不用 trimesh）；
  4. 代码侧改用 `InstantiateSiteMesh(...)` / `LoadSiteMesh(...)`，删掉对应 `GeometryKit.Box(...)`；
  5. `python art\tools\check_no_code_geom.py --update` 下调基线（只许降）；
  6. 出 4–5 张机位图（白天 + 21:00 夜景各一组），更新该批 `Sxx-report.md` 与 FINAL。
- **建议批次顺序**：① 教学楼内部剩余盒体 → ② 看台/跑道弧段（代码里不存在，实际改打操场上道具）→ ③ 停车道闸 → ④ 宿舍 2F。
- **进度（2026-12-03）**：① **教室陈设已收口**（S20，提交 `597e58a`，报告 `S20-report.md`）——
  10 件 cls 资产替掉 21 处盒体 + 2 根指针，`ClassroomPilot.cs` 32 → 11，全局 **238 → 217**；
  顺带修了五处 1.25× 缩放残留（作业本/书包/教案本/水杯/扫帚一直埋在实体里）。
  ② **操场/校园道具已收口**（S21，报告 `S21-report.md`）——长椅 6 / 垃圾桶 5 / 旗杆基座 + 旗面 1 /
  道闸 4 = **19 处盒体 → 5 件 GLB**（`art/src/prop/prop.blend`，合成后 14 个 mesh），
  `CampusSpike.cs` 205 → 186、全局 **217 → 198**；dc 1329 → **1226**、vram 只 +49 MB（一张共享 2K 图集）。
  ③ **宿舍 2F 生活件已收口**（S22，报告 `S22-report.md`）——洗衣盆 1 + 晾衣绳 4 + 值日角 4 = **9 处 → 3 件 GLB**
  （进同一张 prop 图集，`--no-tex` 不涨 vram），`CampusSpike.cs` 186 → 182、全局 **198 → 194**；
  dc 1226 → **1222**、vram 持平 2284 MB。顺手修三处旧摆位：盆埋进前墙 0.16 m、盆与水槽相交 0.18 m、
  晾衣布悬在绳下 0.10 m。
  宿舍 2F 剩下的 `BuildDormInterior` 楼板/踏步/踢脚/前室墙 + 203 七面墙壳 + 水房 5 条墙裙 / 4 门套
  **判定留代码**：AUD-282 逐块比对楼板视觉盒与碰撞盒、AUD-283 钉踏步必须是 `BoxMesh 0.28×1.2`、
  AUD-521 按名数门套/墙裙、P1a 按路径直取 6 面墙——GLB 化会打红审计，且平面盒不省 dc（`S22-report.md` §七）。
  ④ **cls kit 跨件共享材质已收口**（S23，报告 `S23-report.md`）——不是减少代码几何的一批，而是把
  S20 的显存欠账还掉：25 件 cls GLB 用 `export_cls.py -- --no-tex` 重导（22.81 MB → 1.06 MB），
  运行期一份 `GeometryKit.AtlasAsset("ClassroomClsAtlas", …)` 覆盖，匀光板补自发光、清玻保 BLEND；
  **vram 2284 → 1933 MB（−351 MB）**、distinct_textures 109 → 92，dc/prim 持平；cls 三张图
  mipmap 打开。帧时同机同时段 A/B 旧包 36.45 vs 新包 36.55 ms，证明 33 → 36.5 是机器漂移。
  ⑤ **teach kit 去内嵌图集 + 立面附加件已收口**（S24，报告 `S24-report.md`）——19 件 teach GLB
  用 `export_teach.py -- --no-tex` 重导（36.1 MB → 1.67 MB，images 3 → 0），运行期一份
  `GeometryKit.AtlasAsset("TeachAtlas", …)` 覆盖墙/混凝土/基座/金属，玻璃/背板/窗套保留克隆；
  **vram 1933 → 1753 MB（−180 MB）**、distinct 92 → 80、cpu 234 → 202。同一刀把
  `BuildTeachingFacadeProps` 16 处立面盒体合成 `teach_facade_extra.glb`（6 mesh / 26 KB），
  `CampusSpike.cs` 182 → 170、全局 **194 → 182**；dc/prim 持平（`VisualMeshBatcher` 已合批，
  该段收益是资产成为唯一几何来源）。S24 时两翼窗阵仍留代码（夜景亮窗 +
  `Vis_WinGlassBatch`/`Vis_*Batch` 审计耦合）；S26 已把两翼静态件收进 GLB，玻璃/亮窗仍留。
  `BuildPlayground` / `BuildOutsideRing` 地面薄板也留。
  `BuildPlayground` 6 处、`BuildOutsideRing` 9 处是地面薄板（BLB 化只多 dc、颜色反而失准），建议留。
  ⑥ **校园前区三件道具已收口**（S25，报告 `S25-report.md`）——停车场轿车×7（105 盒/轮 →
  `site_car.glb` 每台 4 mesh，7 色车身逐台覆盖）+ 公告栏（8 盒 → 4 mesh）+ 单杠（3 盒 → 1 mesh），
  源码 **19 处 → 3 件 GLB**、运行时 116 → 33 个 MeshInstance；停车场机位同机 A/B
  **dc 1463 → 1167（−296）**，主性能机位因看不见停车场 dc/vram 持平；`CampusSpike.cs`
  170 → 151、全局 **182 → 163**。新增 dev-only `--p1s25-shot`（公告栏/单杠取景）。
  ⑦ **教学楼两翼静态立面已收口**（S26，报告 `S26-report.md`）——463 个静态盒体中 394 个
  进 `teach_wing_facade.glb`（8 mesh / 491 KB / images=0），56+12+1 块玻璃因 `WindowGlass`
  shader 依赖 BoxMesh 面 UV 留代码并由 `VisualMeshBatcher` 合批；`BuildTeachingFacadeProps`
  25 → 0 行、`CampusSpike.cs` 151 → 130、全局 **163 → 142**；09:00 两机位像素差
  0.33% / 0.37%，主性能机位 dc/prim/vram 持平（1227 / 1,797,610 / 1752 MB）；
  新增 dev-only `--p1s26-shot`。两翼完成后 P1-2 的「可资产化静态立面」已基本收口，
  剩余大头见 §七·6（均为审计钉死/地面薄板/参数化通用件）。
  ⑧ **宿舍屋顶水箱/门头雨棚已收口**（S27，报告 `S27-report.md`）——`BuildFacadeTrim`
  9 处固定件 → `site_dorm_roof_tank.glb`（9 mesh / 21 KB）+ `site_dorm_door_canopy.glb`
  （3 mesh / 6.5 KB），节点名 `RoofTank*` / `DoorCanopy_*` 保住 AUD-425/427/429；
  `BuildFacadeTrim` 31 → 22、`CampusSpike.cs` 130 → 121、全局 **142 → 133**；
  09:00 立面裁切像素差 0.091% / 0.015%，dc 持平（829/1682）。新增 dev-only `--p1s27-shot`。
  ⑨ **南门铁栅已收口**（S28，报告 `S28-report.md`）——`BuildCampus` 的 11 根立杆 +
  2 条横挡共 13 个盒体 → `site_south_gate_iron.glb`（1 mesh / 156 tris / 17 KB），
  根名 `SouthGate_IronPanel` 与 `SouthGateIron` 共享材质不变；`BuildCampus` 11 → 8、
  `CampusSpike.cs` 121 → 118、全局 **133 → 130**；09:00 铁栅近景 0.382% / 0.655%，
  dc 持平（1113）。新增 dev-only `--p1s28-shot`。
  ⑩ **南门石作 + 二/三号门廊已收口**（S29，报告 `S29-report.md`）——
  南门左柱帽/柱础 + 名碑压顶/碑座 4 件 → `site_south_gate_stone.glb`；
  二/三号楼各 3 柱础 + 3 柱帽 + 屋顶 + 匾背板共 16 mesh →
  `teach_porch_trim.glb`（两栋合一，campus 世界坐标，仅在 `index==2`
  实例化一次）；`CampusSpike.cs` 118 → 110（删 8 处源码调用 / 运行时 20 盒）、
  全局 **130 → 122**。
  09:00 像素差：南门 0.437%（NPC/树影）、门廊 <0.07%，dc/prim/vram
  持平（1226 / 1,796,138 / 1752）。新增 dev-only `--p1s29-shot`
  （拍门廊时临时隐藏一号楼，默认路径不变）。
  > 剩余 115 的大头是 AUD 钉死的宿舍 2F 墙/楼板/踏步/门套/墙裙、
  > 操场/外环地面薄板与校门 fallback；逐簇判断见 FINAL §九·3。
  ⑪ **宿舍门厅/走廊踢脚/203 床覆层已收口**（S30，报告 `S30-report.md`）——
  `Dorm1F_Vestibule_N/E` + `CorridorSkirt_N/S` → `dorm_hall_trim.glb`（4 mesh）；
  `KenneyBase/Mattress/Pillow` → `dorm_ext_bed_kenney.glb`（3 mesh）；
  `CampusSpike.cs` 110 → 103、全局 **122 → 115**。7 节点世界坐标/尺寸
  逐值核对一致；`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、audit 219/0。
  本批无入库机位图（室内机位被墙挡住），用节点坐标 + 行走/审计替代像素 A/B。
  ⑫ **203 踢脚 + 水房墙裙/门套已收口**（S31，报告 `S31-report.md`）——
  203 踢脚 3 段 → `dorm_room203_skirt.glb`；水房瓷砖墙裙 5 + 门套/把手 4
  → `dorm_water_finish.glb`；`CampusSpike.cs` 103 → 91、全局 **115 → 103**。
  **坑**：P1a 按 `<waterRoom>/Dorm2F_Water_DoorTrim_*` 直接路径取值，
  GLB 多一层 root 会让净宽/净高判据全变 0；必须把 mesh 移到 room 直接子级
  （保持 GlobalTransform）。AUD-301/521、P1A 1096、行走全绿。
  ⑬ **教学楼重复勒脚已删**（S32，报告 `S32-report.md`）——`visualFromAsset`
  时旧 `else if (hasPlinth)` 仍会建 4 段 `PlinthBand_Teach_*`（正面还横跨门洞），
  与 `teach_canopy` 的 5 段重复；整分支删除。AUD-423 改判为「宿舍 5 +
  `Teach1F_ShellCanopy` 在位」，全局 **103 → 99**。
  ⑭ **四块楼名匾背板已收口**（S33，报告 `S33-report.md`）——Teach/Canteen/Dorm
  → `facade_name_plaques.glb`，Lib → `lib_name_plaque.glb`；Label3D 全保留，
  AUD-428 通过；`CampusSpike.cs` 87 → 85、全局 **99 → 97**。
  ⑮ **食堂/宿舍女儿墙 + 压顶已收口**（S34，报告 `S34-report.md`）——
  两栋各 4 段女儿墙 + 4 段压顶共 16 mesh → `facade_parapets.glb`；
  节点 translation 保留（AUD-430 读 `Position.Y`），本栋 8 件提升为
  `parent` 直接子级，另一栋 8 件立即 `Free()`；AUD-421/422/430/541 通过，
  `CampusSpike.cs` 85 → 77、全局 **97 → 89**。
  ⑯ **教室吊顶/横梁/墙裙已收口**（S35，提交 `12f51fb`，报告 `S35-report.md`）——
  5 处源码盒体（运行时 6 盒）→ `classroom_shell_trim.glb` 的 2 mesh；
  `ClassroomPilot.cs` 11 → 6、全局 **89 → 84**；P1A 1098、audit 219/0、行走全过。
  室内机位被课桌/讲台遮挡，无像素 A/B，以 GLB AABB 与代码值逐项一致为等价证据。
  ⑰ **宿舍勒脚 + 门头压梁已收口**（S36，提交 `acb8abd`，报告 `S36-report.md`）——
  `PlinthBand_Dorm_F1/F2/B/L/R` + `PorchLintel_Dorm` 共 6 处源码调用
  → `dorm_plinth_lintel.glb`（6 mesh / images=0 / 0 collider），节点名与
  translation 全保留（AUD-423/427 按前缀计数、AUD-429 零碰撞）；
  根名取 `Vis_DormPlinthLintel` 避开计数前缀；`CampusSpike.cs` 77 → 71、
  全局 **84 → 78**；P1A 1098、audit 219/0、行走全过；无像素 A/B
  （GLB 位移/尺寸六项逐值对上旧代码，见报告 §二表）。
  > S36 后 `--list` 实测的 78 处构成：`CampusSpike.cs` 71 = 203/水房墙与 Dorm 楼板等
  > `Dorm*` 11 + 校门 fallback `Gate*` 10 + helper 传名（`Slab`/`Pillar`/`Building*`/
  > `AddRoomWall`）11 + 地面薄板 `Tread_*`4/`Apron_*`4/`Track_*`4/`Path_TB*`2 +
  > 玻璃与亮窗 `Vis_Wing*`3/`Vis_TeachLinkGlass`1/`WGlowD_*`2/`DuskPane`1 +
  > `BulbGlobe`3 + `RoofAntenna_*`3 + `Step_*`1 + `StairRampVis`1 + 其余零散；
  > `ClassroomPilot.cs` 6；`PlayerAvatar.cs` 1。
  ⑱ **教室教案本 + 粉笔灰带已收口**（S37，提交 `cd127cf`，报告 `S37-report.md`）——
  `ClassroomLessonPlan` + `ClassroomChalkDust` 2 处 → `classroom_props.glb`
  （2 mesh / 0 collider，位置烘焙进顶点，与 S35 同口径）；`ClassroomPilot.cs`
  6 → 4、全局 **78 → 76**；P1A **1100**（新增 2 条：资产在位 + 材质覆盖，
  资产缺失不再静默）、audit 219/0、605/605、行走全过；GLB AABB 逐值一致，
  无像素 A/B。
  > 剩余 76 = `CampusSpike.cs` 71 + `ClassroomPilot.cs` 4 + `PlayerAvatar.cs` 1。
  > `CampusSpike` 的 71 处几乎全是钉死件（203/水房墙与过梁、楼梯踏步、楼板）、
  > 校门 fallback、地面薄板、发光窗片与当前不可达的 `RoofAntenna_*` 死分支。
  > 下一批候选：① 壁灯 `Body`/`Glow`——先把 `DayNightLighting` 收集逻辑读完，
  > 确认它是否遍历灯根子级改发光（若是，mesh 必须仍挂在同一灯根下）；
  > ② `RoofAntenna_*` 3 处属**可删的死 fallback**（AUD-426 要求运行时计数为 0），
  > 但删代码超出「资产化」范围，需用户点头才做。
  ⑲ **教室壁灯灯体 + 发光片已收口**（S38，提交 `9bf71c9`，报告 `S38-report.md`）——
  `AddClassroomWallLamp` 的 `Body`/`Glow` 2 处 → `classroom_wall_trim.glb`
  （2 mesh / 0 collider，按**灯根局部坐标**烘焙）；`OmniLight3D` 名 `Light`
  仍由代码挂在灯根下（`DayNightLighting` 唯一取光路径），实例名与 mesh 名避开
  `Lamp`/`_Glass`/`WGlow` 判据；`InstantiateSiteAsset` 改 `static` 以便静态helper调用。
  `ClassroomPilot.cs` 4 → 2、全局 **76 → 74**；P1A **1102**（新增 2 条：资产在位 +
  材质覆盖且 `Light` 在位）、audit 219/0、605/605、行走全过；无像素 A/B。
  ⑳ **教室南墙内衬 + `AddRoomWall` 死分支已收口**（S40，报告 `S40-report.md`）——
  `Liner` 4 个运行时盒并入 `classroom_shell_trim.glb` 第 3 个 mesh `ClassroomSouthLiner`
  （GLB 15,584 B / 3 mesh / 0 collider），另删 6 个调用全传 `visual:false` 的视觉分支
  （0 运行时盒）；`ClassroomPilot.cs` **2 → 0**、全局 **74 → 72**（工作树含并行 S39 时 69）；
  P1A 两条断言扩成 3 mesh / 3 材质（仍 1102）、audit 219/0、605/605、行走全过；无像素 A/B。
  > ㉑ **不可达死代码已清理**（S39，提交 `fd2692f`，报告 `S39-report.md`）——
  > `BuildFacadeTrim` 的 `roofAntenna && !visualFromAsset` 分支（`RoofAntenna_*`
  > 3 处 `Box` + 1 `Cylinder`）三处调用没有一个能让守卫为真，连同 `roofAntenna`
  > 形参一起删；`CampusSpike.cs` **71 → 68**、全局 **72 → 69**，
  > `built=1713` / `walked=101.3m` / `final_pos` 逐字不变即零产物变化证据。
  > ㉒ **空调外机 + facade 子节点重挂已收口**（S41，报告 `S41-report.md`）——
  > `Ac()` 的 `Body`/`Bracket` 2 处源码盒 + `Fan` 圆柱收进 `ac_unit.glb`
  > （3 mesh / 10,940 B / 0 collider）；6 台 `Vis_AC_*` 位置/yaw 逐值不动，
  > `AUD-711` 仍 6 台零碰撞；顺修 S33/S34 的 `RemoveChild` 未命中，
  > `FacadeDetailsTeach/NamePlaque_Teach`、`FacadeDetails/Parapet_Canteen_B/F`
  > 直接路径建立，headless `already has a parent` 归零；`CampusSpike.cs`
  > **68 → 66**、全局 **69 → 67**。
  > ㉓ **校门 10 处 fallback 已删除**（S42，用户明确同意，报告 `S42-report.md`）——
  > `BuildSchoolGate` 的 10 个程序化盒（双柱/横梁/柱帽/柱础/牌匾/两个 `_Collider`）
  > 全部删除，`gate_campus.glb` 成为唯一视觉；`SchoolSign` 改为不可见 `Label3D`
  > 以保留 `AUD-620d` 判据；`BuildGateModel` 的隐藏列表删除；
  > `CampusSpike.cs` **66 → 56**、全局 **67 → 57**，`SPIKE_PASS built`
  > **1713 → 1699**；`s42-gate-front-0900.png` 实拍门体/刻字/折叠门在位。
  > 剩余 **57** = `CampusSpike.cs` 56 + `PlayerAvatar.cs` 1。
  > 除地面薄板、亮窗玻璃、`BulbGlobe` 发光片外，大头是 203/水房墙体与过梁、
  > 楼板、踏步、门套、宿舍 2F 楼板/墙裙。
  > **P1-2 当前口径**：`ClassroomPilot` 已由 S35/S37/S38/S40 清零，可资产化立面件
  > 已基本清完；再降只剩两条路，都要另行拍板：① 重做 `SceneWiringAudit`/
  > `P1aSelfTest` 判据（风险是把护栏改成装饰）；② 不再追存量数字，转真机侧收益
  > （重出包 + 复测）。
  项目级 skill：`.trae/skills/p1-2-geom-batch/SKILL.md`（选件/直接路径/提交纪律）。
  > 加件前先想一遍显存：`--no-tex` + 运行期共享图集已是 prop / cls 两个 kit 的既定范式
  > （`export_kit.py --no-tex`，材质走 `GeometryKit.AtlasAsset`），新 kit 一律照此办理。
- **验收（每批）**：hits 严格下降且 `SCENE_AUDIT_PASS failures=0`；新件在夜景下无点状高光；
  合批后 dc 不上升（多了要合并到既有 MultiMesh）；机位图与报告入库。
- **坑**：`--p1civic-shot` 会覆盖 S17 五张取证图（先备份）；`--only-lakebank` 会改取景，不能做像素 A/B；
  草簇/薄片件在逆光下容易读成「黑竖块」，岸线类统一 `bankstone`。

### P1-3 §九·2：PC 侧 ~3.4 ms 未定位（**2026-12-03 已结项**）

- **结果**：不装 RenderDoc/GPA——Godot 自带 `--gpu-profile`（Vulkan timestamp）就能出 pass 表。
  基线 `33ea017` vs 当前、同机位 21:30、vsync 关，各 3 次交替前台单跑。约 +10.5 ms 落在三处：
  - **Opaque +5.04**：当前 dc 1362 / prim 1.800M **低于**基线 2079 / 1.854M，帧反而更慢 → per-pixel/内容；
  - **DoF +2.65**：`4a75f2a` 新增、仅 PC 高档挂（`CampusSpike.SpawnPlayer` 的 `CameraAttributesPractical`），
    `--perf-nodof` 可整体摘掉；
  - **透明 pass +2.16**：玻璃/亮窗片 overdraw，`--perf-noglass` 摘 28 个批次后 2.23 → 1.44；藏植被无效。
- **旧账更正**：§3.2 曾把「局部灯 4.3 ms」当增量从总差里减——基线也有 61 盏（37 亮），
  4.3 ms 是当前绝对值，不能减；灯的增量在 Opaque 里。
- **没消掉任何东西**：DoF 属美术口径（WO-03）、玻璃是 S11/S20 立面资产，都不是 bug。
  新增 `--perf-nodof` / `--perf-noglass` 两个归因开关。完整表见 FINAL §3.4。

### P2-1 DRS 0.60 下限是否够（**2026-12-03 已结项：够，不改**）

- **背景**：目前没遇到把 DRS 逼到 0.60 的视角，最低档观感未验证。
- **做法**：冷机（`Thermal Status=0`）21:00 存档，两个最重机位各 15 s：
  ① 贴脸整面亮窗，② 转身扫过两排路灯。
- **结果**：
  - 贴脸正立面 **51.8 fps / median 16.83 ms / p95 33.56 / >33 ms 8.9%**，DRS 停在 **0.75**，GPU **11.2–12.8 ms**；
  - 转身扫路灯 **54.6 fps / median 16.70 / p95 33.18 / >33 ms 6.0%**，DRS 反升 **0.90**
    （`[DRS] up scale=0.90 signal=11.1ms`），GPU **11.1–13.3 ms**。
  - 两次 GPU 都远离 `GpuDownMs=17.5` → **0.60 压不出来**，下限够；贴脸 <55 是长帧抖动
    （>20 ms 13.5%），不是 DRS 不足。**`MinScale=0.60` 保持不动**。
- **交付偏差**：验收要的「0.60 档实拍」**无法提供**——本机没有能逼到下限的视角；
  最近证据是 0.75/0.90 两张（`reports/_p21_close2.png` / `_p21_turn.png`，临时件未入库）。
  详见 FINAL §九·8。

### P2-2 DRS 阈值进 AUD 断言（**2026-12-03 已结项**，`55e24ed`）

- **结果**：常量全部提成 `public const`，**AUD-592** 逐项钉值、**AUD-593** 钉「升档阈值 < 降档」与
  「非移动端 inert（真挂节点看 `IsProcessing()`）」；`MinScale 0.60→0.55` 实测报红后还原。
  `--audit` checks 217→219、`failures=0`、组数仍 48/48。详见 FINAL §九·8。

### P2-3 `--p22-perf` 探针修复（**2026-12-03 已结项**）

- **原现象**：跑到 `SPIKE_BUILT nodes=…` 后停在 `RunSpillPerfProbe` 不再前进；
  stderr 只有 `owner … inconsistent` 警告，不是崩溃。
- **结果**：同一工作树直接复跑两次都 `exit=0` + 完整输出（`P22_PERF ready / gpu_ms / frame_ms`），
  原卡死不复现。为防再犯保留了一条就绪日志 `P22_PERF ready state=… clock=… spills=…`。
  读数（21:30 night-mainblock，25 盏 Spill）：`delta=+1.84 / +1.28 ms`（灯关更快）、
  `frame_ms 34.09 / 27.61`、`vram 2586 MB`；**不能当结论**——块序斜率在 −0.94~+0.55 间跳。
  详见 FINAL §九·4。`--p22-crowdperf` 未验（同族路径）。

### P2-4 设置面板「画质/分辨率」开关（**2026-12-03 用户拍板：暂不做**）

- DRS 保持全自动、无 UI。用户 2026-12-03 明确「暂不做」，别再开工；等玩家反馈或低端机数据再议。

### P3-1 FINAL §八 过期表述（**2026-12-04 已结项**）

- ~~「没在真机上复测」「已分四刀提交」「`git pull --rebase` 仍未做」等已不符合现状，顺手改准。~~
  已改：§八 现写明 S20–S40 的资产化范围（代码几何 238 → 69）、P1-1 三机位
  60.3 / 60.0 / 60.2 fps 已通过、当前 debug 包是 12-04 19:29 从 `dea6ae2` + 并行 S39 导出
  （含 S34–S39，不含 S40），以及领先 `origin/main` 141 个提交、rebase 用户已点头待做。

### P3-2 avatar 贴图压缩（**2026-12-03 已结项**）

- `assets/art/models/avatar/` 下 5 张独立贴图（两张 4K 身体 basecolor fallback、
  v4 身体 2K、v4 头部 2K、v3 法线 2K）全部 `compress/mode=0` 且未开 mipmap。
- 已全部改 **VRAM 压缩（mode=2）+ mipmap**，法线走 `normal_map=1`（BC5）；
  源 jpg/png 未动。`set_tex_import.py` 的法线识别修正为「去扩展名后匹配」。
- 实测 `--p1perf` vram **1752 → 1726 MB**（tex 1575 → 1549）：当前主角只加载
  v4 身体/头部两张，两张 4K fallback 不常驻；4K 图的主要收益在包体与最坏情况显存。
- 近景实拍 `reports/p32-avatar-face.png`：脸/衣服无可见块状瑕疵。

### P3-3 8 GB 中端机实测 / 显存再降（**2026-12-03 用户拍板：暂不做**）

- 本机是 16 GB 机型（PSS 1.1 GB 富余）；没有 8 GB 真机就不做实测，也不做 2048→1024。
  用户 2026-12-03 明确「暂不做」；等借到 8 GB 设备再按本文件 §7 的三机位流程跑。

### P3-4 `git pull --rebase`（**2026-12-04 已结项：无需 rebase**）

- 工作树已干净（tracked 0 处改动），`git fetch origin` 后实测
  `HEAD..origin/main = 0`、`origin/main..HEAD = 142`，
  `git merge-base --is-ancestor origin/main HEAD` 为真——**本地是远端的严格超集，
  线性历史，没有要重放的东西**。
- `git pull --rebase` 实跑输出 `Current branch main is up to date.`（exit 0），
  HEAD 仍是 `056ffab`，没有产生合并提交、没有冲突。
- 剩下的只是**推送**这 142 个提交：属显式动作，未自行 `git push`，等用户点头。
  推之前建议先按 §7 重出 debug 包（当前包不含 S40）。

---

## 9. 已知死路（别重试，会浪费时间）

- ~~`--p22-perf` / `--p22-crowdperf`：卡在场景构建后（见 P2-3）。~~
  **2026-12-03 解除**：`--p22-perf` 两次复跑都跑完（见 P2-3 与 FINAL §九·4）；`--p22-crowdperf` 仍未验。
- `--p1diag-shot`：子树隐藏 + 像素统计不可信。
- `RenderingServer.ForceDraw()`：消不掉黑块。
- Godot headless 不触发取景（截图类任务必须 GUI）。
- 临时 `.cs` 放 `reports/`：会被 csproj 通配编译进去。
- `git show | Set-Content`：会把整文件压成一行。
- `adb shell input keyevent` 控制游戏：到不了 Godot；`--fixed-fps` 也证明不了什么。
- `adb exec-out screencap -p > file`：PowerShell 下写坏 PNG。
- `--spill-cards`（贴墙光卡替代 Spill）：更慢、观感更差，已否决。
- 移动端直接关 Spill：破坏美术口径，用户明确拒绝。
- `--only-lakebank` 做像素 A/B：会改取景。
- `monkey --es args` 传参给引擎：到不了 Godot。
- 妙手 / catpaw 派工通道：已废弃，别再用。

---

## 10. 代码地图（要改哪里）

| 文件 | 说明 |
|---|---|
| `src/Core/DynamicResolution.cs` | DRS 全部逻辑；常量在类顶部（`MinScale/MaxScale/GpuDownMs/GpuUpMs/FrameDownMs/FrameUpMs`），`_Process` 在 57 行起 |
| `src/Core/GameManager.cs:76` | 移动端挂载 DRS 的两行（`OS.HasFeature("mobile")`） |
| `src/Core/TimeManager.cs:41-53` | 只在 `Playing` 走表，`_realSecondsPerGameMinute = 1f` |
| `src/CampusSpike.cs:5582` | `AttachWindowSpill(pane, energy=0.55)`：夜景窗下 Spill 的唯一入口 |
| `src/UI/HudCanvasBuilder.cs:371` | `HudAutoFade.Attach(hud, 8f, …)` |
| `src/UI/PausePanel.cs:197-207` | 保存 `allowSave:true` / 读档 `allowSave:false` |
| `src/UI/SavePanel.cs:148-179` | 面板 `Open` / `Close` |
| `src/UI/MobileControls.cs:157-159` | 暂停键 → `GameManager.TogglePause()` |
| `src/P22GateShot.cs:1378` | `RunSpillPerfProbe()`（P2-3 已结项，现能跑完；就绪日志在 `P22_PERF ready`） |
| `src/P1SiteShot.cs` | `--p1perf` 性能口径与归因开关（`--perf-noshadow/nopointlight/nospill/nolamp/nodof/noglass/…`）；`--gpu-profile` 出 pass 表（§3.4） |
| `src/Shaders/Sky.gdshader` | 云层 `cloud_amount=0` 时仍算 7 个 fbm，潜在 ALU 开销（未验证） |
| `tools/atrace_fps.py` | 解析 atrace，数 `QueuePresentKHR` |
| `tools/perf_regression.ps1` | 性能门禁（`-UpdateBaseline` 重取） |
| `art/tools/check_no_code_geom.py` | 代码几何护栏（`--update` 下调基线） |
| `art/tools/set_tex_import.py` | 贴图导入口径（`--apply` 后必须 `--import`） |
| `art/tools/export_kit.py` | GLB 导出（`--tex-max` 控边长） |

---

## 11. 文档与产物索引

| 路径 | 内容 |
|---|---|
| `reports/blender-migration/FINAL.md` | 口径总账：§三 性能、§四 AUD、§九 风险（1 显存 / 2 整帧 / 3 代码几何 / 4 性能门禁 / 5 视觉 / 6 AUD-616 / 7 真机 / 8 DRS）、§十 命令、§十一 提交表 |
| `reports/blender-migration/README.md` / `PIPELINE.md` | 19 个会话派工包与流水线 |
| `reports/blender-migration/S00–S17-report.md` | 每批的修法与可重跑命令（S18 收口见 FINAL.md） |
| `README.md` | 建模政策（硬约束）+ 当前阶段 |
| `docs/agent-contract.md` | 治理：DCO、禁入路径、交付前检查 |
| `reports/s18-android-*.png` | 真机实拍（19:00 校门/主路、21:00 图书馆、21:15 正立面、DRS 0.75/0.90） |
| `reports/_dn_save.json` | **用户原始存档**（1410=23:30），测完要恢复 |
| `reports/_dn_road_day.json` / `_dn_road_night.json` | 测试档：19:00 / 21:00，同一机位 |
| `reports/_p1perf_t.txt` / `_perf_gate_*.out.txt` | 性能原始输出 |
| `tools/perf_baseline.json` | 性能基线（内容大改后必须重取） |

---

## 12. 提交与交接规范

- 提交消息格式：`type(scope): 中文摘要`，正文写「改了什么 / 为什么 / 怎么验证 / 没做什么」，带关键数字。
- 必须 `git commit -s`（DCO），身份用 noreply；**只 `git add` 本刀文件**。
- 每次代码或口径改动，同步更新 `FINAL.md` 的对应小节与 §十一 提交表。
- 收工前：`git status` 只剩本刀改动；`git diff` 每行能解释；门禁输出贴进提交正文或 `reports/_*.txt`。

---

## 13. 开工检查清单（照着打勾）

1. [ ] `git status` 看清哪些是 WO 线的脏改动；确认本刀只碰自己的文件。
2. [ ] 读 `README.md` 建模政策 + `FINAL.md` §九 + 本文件 §8。
3. [ ] 设 `DOTNET_ROOT` / `PATH` / `DOTNET_ROLL_FORWARD`；确认 `$godot`、`$blender` 路径存在。
4. [ ] 跑 §5 六门禁，记下当前基线数字（build / SPIKE / P1A / audit 219 / codegeom 130 / perf 31–36 ms）。
5. [ ] 按 §8 选一条任务，先写「这条怎么验收」，再动手。
6. [ ] 做完：门禁绿 → 真机/取景验证 → 更新 FINAL → 分刀提交（`-s`）。
7. [ ] 真机测完：恢复 `reports/_dn_save.json`、停应用、记热状态。
8. [ ] 交接：把本文件 §6 状态、§8 勾掉的项、新的坑更新掉。

---

## 14. 一页速查（贴在手边）

```
门禁：build 0err / tests 605 / SPIKE+P1A / audit 219·na1·0fail·48组 / codegeom 130 / perf_regression PASS
真机：monkey -p com.reserendipity.dormitorynotes -c LAUNCHER 1 ；标题「继续」(1390,617)
改时间：推 reports\_dn_road_night.json → run-as cp → force-stop → monkey → 继续
量帧：atrace -t 15 gfx + tools\atrace_fps.py ；必须带 Thermal Status
截图：screencap -p /sdcard/x.png + pull（禁用 exec-out）
DRS：0.90↔0.60，GPU 17.5/13.0ms，帧距 20.5/17.2ms，降 0.05/0.35s，升 0.10/4s
夜景：正立面 52.5–53.8 fps @0.75（改前 33.7–36.3）；日景 58.0 @0.85
红线：Blender-only 几何 / codegeom 只降 / AC_* 无损 / 只出 debug 包 / 不 add -A / 提交 -s
```




