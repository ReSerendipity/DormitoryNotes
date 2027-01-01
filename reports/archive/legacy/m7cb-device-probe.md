# M7CB：设备端人群探针（`p22probe` 导出特性）+ 10 分钟热稳态

M7CA 用「debug 包灌存档 + atrace」量了观感帧率，但那是**开了 vsync 的手感口径**，
看不到「22 套蒙皮到底吃掉几毫秒」。M7CB 在工程里加了一个**设备端探针**：
同一个机位、同一进程里交替「全 v2 / 全胶囊」，用 `RenderingServer.ViewportGetMeasuredRenderTimeGpu`
取 GPU 毫秒（与 vsync 无关），再用 `Time.GetTicksUsec` 记墙上帧时。顺带跑 10 分钟热稳态。

## 怎么触发（手机没有命令行参数）

`am start` 被非导出 Activity 拒、`monkey --es args` 引擎读不到（`--fixed-fps 10` 反证仍是 60.0fps），
所以探针改成**导出特性门**：

- `export_presets.cfg` 新增 `[preset.2] "Android Probe"`，`custom_features="p22probe,p22soak"`，
  导出路径 `builds/android/DormitoryNotes-probe.apk`；
- `P22GateShot.IsRequested()` 认这两个特性；`_Ready()` 里优先走 `RunDeviceCrowdProbe()`；
- 带 `p22soak` 时探针量完 A/B 不退出，继续跑 10 分钟，每 30s 打一条 `P22_DEVICE_SOAK`；
- 存档根目录重定向到 `user://p22_probe_saves`（`SaveSystem.DebugSetRootDir`），**不碰玩家真存档**；
- 机位与桌面 `--p22-crowdperf` 相同（(−23, 1.7, −20)、正午、冻结行走、停掉 CrowdLod 轮询），
  预热按 **10 秒**（手机 GPU 爬频比集显慢，桌面 180 帧不够）。

导出注意：`--export-release` 在本机**没有发布密钥库**，会在签名这一步失败并留下一个未签名 APK
（`WARNING: 代码签名: 找不到发布密钥库，无法导出。`）。处理办法：用 Godot 自己的 debug  keystore 补签，
证书与已装的包一致（`CN=Godot, OU=Godot Engine, O=Stichting Godot, C=NL`），`adb install -r` 可覆盖保数据：

```
apksigner sign --ks %APPDATA%\Godot\keystores\debug.keystore --ks-key-alias androiddebugkey \
  --ks-pass pass:android --key-pass pass:android --out signed.apk unsigned.apk
```

## 结果一：应用被钉在 60fps

`P22_DEVICE_PROBE soc= os=36.V.2a20db9-4ff7c3-520e61 refresh=60hz vsync=Enabled viewport=2375x1080 adapter=Adreno (TM) 830`

- 3D viewport 实际 **2375×1080**（内容缩放 0.854），不是 2780×1264。
- 探针里 `DisplayServer.WindowSetVsyncMode(Disabled)` + `Engine.MaxFps = 0` 之后，`vsync` 仍报 `Enabled`
  ——**Android 后端不支持关 vsync**，所以墙上帧时一律是 16.6ms（60Hz 节拍），只有 GPU 毫秒有信息量。
- 把面板和系统都切到 120Hz（`settings put system min/peak_refresh_rate 120`，
  `dumpsys display` 确认 `modeId 2 / renderFrameRate 120`）后重跑，应用侧**仍是 60fps**：
  SurfaceFlinger 里该层 `requestedFrameRate=0`（无偏好），`classes.dex` 里也**没有** `setFrameRate` 调用
  → 不是 Godot 主动限帧，而是「应用不申请高刷 + 厂商/系统自适应」共同作用（**推断，未做原生插件验证**）。
- 结论：**想上 120fps，先得让应用向系统申请 120Hz（原生插件或改导出模板），再谈 GPU 预算。**

## 结果二：人群成本（GPU 毫秒，全 v2 与全胶囊交替）

| 轮次 | 环境 | v2 GPU | 胶囊 GPU | 配对差 |
|---|---|---|---|---|
| 第 1 轮（23:01） | 60Hz 节拍，GPU 约 10.5ms | 10.57 / 11.16 / 10.98 | 10.42 / 10.21 / 11.22 | **+0.15 / +0.95 / −0.25**（均值 +0.28） |
| 第 2 轮（23:03） | 系统切 120Hz 模式（应用仍 60fps），GPU 约 13ms | 12.69 / 13.25 / 13.55 | 12.74 / 13.27 / 13.16 | **−0.05 / −0.02 / +0.39**（均值 +0.11） |

- 两轮共 6 组配对，差值在 **−0.25 … +0.95ms**、均值 **+0.1…+0.3ms**，符号不稳定
  → 在 Adreno 830 上，**22 套蒙皮（近档同时 6–8 套上屏）的成本落在噪声里**。
- 桌面同机位 A/B 是 +2.8ms/帧（1080p / Arc 集显 / 基线 33ms）。手机这边基线本身更高（10–13ms），
  但多出来的是场景本体（阴影/天空/建筑），不是人群。
- 换算：GPU 13ms → 76fps 上限；扣掉 60Hz vsync 的 16.6ms 预算，**当前稳定 60fps、没有余量给 120fps**。

## 结果三：10 分钟热稳态

（同一机位、全 v2、`p22soak` 每 30s 采样；电池温度取 `dumpsys battery`）

| t(s) | GPU ms | 墙上 ms | fps |
|---|---|---|---|
| 31 | 13.12 | 16.81 | 59.5 |
| 63 | 13.09 | 16.82 | 59.5 |
| 95 | 12.87 | 16.65 | 60.0 |
| 126 | 13.15 | 16.81 | 59.5 |
| 158 | 13.17 | 16.71 | 59.8 |
| 190 | 13.33 | 16.64 | 60.1 |
| 221 | 12.91 | 17.18 | 58.2 |
| 253 | 13.03 | 16.82 | 59.5 |
| 285 | 13.16 | 16.64 | 60.1 |
| 317 | 13.35 | 16.64 | 60.1 |
| 348 | 12.85 | 16.81 | 59.5 |
| 380 | 13.15 | 16.63 | 60.1 |
| 412 | 13.02 | 16.81 | 59.5 |
| 443 | 12.70 | 16.82 | 59.5 |
| 475 | 12.76 | 16.65 | 60.1 |
| 507 | 13.35 | 16.62 | 60.2 |
| 538 | 13.28 | 16.64 | 60.1 |
| 570 | 13.10 | 16.81 | 59.5 |
| 602 | 13.35 | 16.63 | 60.1 |

- 19 个采样点（每 30s 一条）**GPU 毫秒 12.70–13.35（均值 13.05，峰谷 ±0.33）**，帧率 **58.2–60.2**：
  10 分钟里**没有出现降频台阶**，也没有越跑越慢的趋势。
- 电池温度 27.5 → 32.4℃（`dumpsys battery`），GPU junction 52–63℃ 区间没动过热阈值（105℃）。
- 完整曲线（含全部 19 条原始行）见 `reports/m7cb-soak.log`。
- 口径：这一轮是**应用被钉在 60fps** 的负载（GPU 13/16.6ms，约 78% 占用），不是满负载烤机；
  换成 120fps 负载（GPU 需 8.3ms）热量只会更低。

## 结果四（M7CC）：60Hz 档与低端机代理

**60Hz 档**：不用做——设备本来就跑在这档上。

- `P22_DEVICE_PROBE refresh=60hz vsync=Enabled`：应用在 120Hz 面板上仍按 60fps 出帧，
  系统层 `requestedFrameRate=0`、`WindowSetVsyncMode(Disabled)` 不生效，`classes.dex` 里也没有 `setFrameRate`。
  也就是说**「60Hz 档」就是本机现状**，帧率 58.2–60.2、GPU 13/16.6ms，余量 3.6ms（约 21%）。

**低端机**：没有硬件，改用「加像素」做代理，结论是**这条路对低端机没用**——

| content_scale_factor | 3D 视口 | 兆像素 | GPU ms |
|---|---|---|---|
| 1.10 | 2159×982 | 2.12 | 13.33 |
| 0.854（基线） | 2375×1080 | 2.57 | 12.93 |
| 0.75 | 3167×1440 | 4.56 | 13.22 |
| 0.60 | 3958×1800 | 7.12 | 13.55 |

像素量拉到 **3.4 倍**（2.12 → 7.12 MP），GPU 毫秒只从 13.33 涨到 13.55（+0.22，1.6%）。
说明这一帧**不是填充率瓶颈**，是提交/几何侧的固定成本（draw call、蒙皮、阴影 pass 的固定开销）。

两条推论：

1. **给低端机降分辨率没有收益**（0.60 那一档已经是 4K 级像素，仍然 13.5ms 不动）。
   要压成本只能减 draw call / 减人群 / 拉近 LOD 距离。
2. 反过来说，**v2 与胶囊的 0 差值**也不是「蒙皮免费」，而是两者都被同一批固定开销盖住了；
   再往下算人群成本得先拆 draw call（本批没做）。

## 结果五（M7CD）：draw call 归因——人群只占 0.5%，钱花在校园本体

同一机位、同一帧，`Performance.Monitor.RenderTotalDrawCallsInFrame` 等三档对拍：

| 档 | draw call | 物件 | 图元 |
|---|---|---|---|
| 场景（人群隐藏） | **2895** | 2896 | 1,739,624 |
| 全 v2（22 套蒙皮） | 2910 | 2911 | 2,507,661 |
| 全胶囊 | 2979 | 2980 | 2,078,816 |

- **22 套 v2 只加 15 个 draw call（+0.5%）、+76.8 万图元**；胶囊反而更贵（+84 个 dc，每颗胶囊一套独立材质）。
  GPU 差 0 就这么来的：人群不在提交侧的关键路径上。
- 2895 个 dc 里最大的单块（按 `Campus` 下一层分桶，前 12 名）：

| 桶 | 网格 | surface |
|---|---|---|
| `TeachingScaleRoot/Vis_TeachFacade` | 574 | 574 |
| `Dorm2F_Interior/宿舍楼_F2_RoomL0` | 54 | 54 |
| `Dorm2F_Interior/宿舍楼_F2_WaterRoom` | 30 | 30 |
| `TeachingScaleRoot/FacadeDetailsTeach` | 21 | 21 |
| `SceneContent/Car_0..6`（7 辆，每辆 15） | 105 | 105 |
| `Dorm2F_Interior/Dorm2F_Stair` | 13 | 13 |

- 结论：**教学楼立面一块就 574 个 dc（占全帧 20%）**，是「一窗一节点」建出来的必然结果；
  车 7 辆 ×15 也是同构复制。要压成本，先合立面、再把车改 MultiMesh，这两条各能吃掉几百个 dc。
- 反过来说，**给低端机减人群、拉近 LOD 都是零收益**（人群 0.5%），这也解释了 M7CC 里
  3.4 倍像素和 0.5% 人群都动不了 13ms。

## 120Hz：不做，两个否定理由都硬

1. **没有 API**：GodotSharp 的 `DisplayServer` 只有 `ScreenGetRefreshRate`（只读），
   没有任何申请刷新率的入口；`WindowSetVsyncMode(Disabled)` 在 Android 直接回退成 Enabled。
   要申请只能走原生插件（`Window.setFrameRate` / `Surface.setFrameRate`），
   而插件要求开 gradle 构建（`android_source.zip` 在模板目录里，本机 JDK 21 + gradle 8.14 齐备，能干）。
2. **GPU 预算不够**：120Hz 要 ≤8.3ms，现在是 12.9ms，且瓶颈是 2895 个 dc 的提交侧。
   就算申请到 120Hz，帧也只会变成「每 16.6ms 出一帧但节拍抖」，不是真 120。
   → **先合并 draw call 到把 GPU 压进 8.3ms，再谈申请高刷**；在那之前做插件是白工。

## 结果六（M7CE）：立面合批——dc 掉 36%，GPU 不动

做法：新增 `src/VisualMeshBatcher.cs`，在 `BuildTeachingFacadeProps` 末尾把这一组里
「同材质 + 同层 + 同投影设置」的纯色基元（BoxMesh/CylinderMesh）烘成一张 ArrayMesh。
跳过：有子节点的（挂 Spill 灯的亮窗 pane）、名字 `WGlow*`（P1f 要求是父节点直接子节点）、
多 surface / 非 PrimitiveMesh、没有 MaterialOverride 的。

| 指标 | 合批前 | 合批后 |
|---|---|---|
| 整帧 draw call（场景档） | 2895 | **1860（−36%）** |
| `Vis_TeachFacade` 分桶 | 574 mesh | **25 mesh** |
| 桌面同机位 draw call | 3425 | **1951（−43%）** |
| 设备 GPU 毫秒 | 12.93–13.05 | **12.27–12.84（同一噪声带内）** |
| 图元数 | 1,739,648 | 1,739,648（不变） |

- **视觉**：同机位 A/B 截图（`reports/p22-m7ce-facade-{nobatch,batch}.png`），
  像素差 mean 0.31 / >8 的像素 0.13%，与「同配置跑两遍」的噪声（mean 0.24–0.30 / 0.117–0.122%）
  同一量级——**读不出差别**。
- **收益在哪**：GPU 毫秒和图元数都没变，说明省下的是提交侧（CPU/驱动线程）的工作；
  真机被 vsync 钉在 60fps，这一项**量不出墙上收益**，只能在低端机/更多 NPC 时兑现。
  `TimeProcess` 监控只统计脚本 step（0.02ms），也不适合当这个的标尺。
- **没解决 120Hz**：瓶颈是 GPU 12.9ms（要 ≤8.3ms），合批不降 GPU；要动的是图元/着色，
  不是 draw call 数。这一条把「先合 dc 再谈高刷」的假设证伪了——顺序得改成「先降 GPU」。

## 证据与复跑

- 探针代码：`src/P22GateShot.cs`（`RunDeviceCrowdProbe` / `MeasureDeviceSegment` / 缩放扫段）、`export_presets.cfg`（`preset.2`）
- 日志：`reports/m7cb-soak.log`、`reports/m7cc-probe.log`、`reports/m7cd-probe.log`；四门禁 `reports/m7cb-{build,test,audit,selftest}.log`
- 复跑前必须先 `$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"`，否则编辑器编不出程序集
  （只报 `System.Runtime 9.0` 加载失败、导出的 APK 里一个 .dll 都没有，装上去开机 SIGSEGV）。
- 复跑：`godot --headless --path . --export-release "Android Probe" builds/android/DormitoryNotes-probe.apk`
  → 补签 → `adb install -r` → 启动即自动跑完 A/B + 缩放扫（带 `p22soak` 才是 10 分钟）
  → `adb logcat -s godot:V | grep P22_DEVICE`

## 没做

- 低端机真机（Adreno 6xx/7xx 级）没测；上面只是本机的像素代理，不能当低端机结论。
- 120Hz 申请没做（要原生插件改 `Surface.setFrameRate` 或导出模板），见上文根因推断。
- 探针只在「操场近档」一个机位；教学楼夜景、宿舍走廊这些人多的场景没进这一批。
- draw call 拆分没做（知道瓶颈在提交侧，但没数出人群占多少 draw call）。
