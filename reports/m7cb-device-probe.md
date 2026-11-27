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
| 95 | 12.87 | 16.65 | 60.0 |
| 158 | 13.17 | 16.71 | 59.8 |
| 221 | 12.91 | 17.18 | 58.2 |
| 285 | 13.16 | 16.64 | 60.1 |
| 348 | 12.85 | 16.81 | 59.5 |
| 412 | 13.02 | 16.81 | 59.5 |
| 475 | 12.76 | 16.65 | 60.1 |
| 538 | 13.28 | 16.64 | 60.1 |
| 602 | 13.35 | 16.63 | 60.1 |

- 19 个采样点（每 30s 一条）**GPU 毫秒 12.70–13.35（均值 13.05，峰谷 ±0.33）**，帧率 **58.2–60.2**：
  10 分钟里**没有出现降频台阶**，也没有越跑越慢的趋势。
- 电池温度 27.5 → 32.4℃（`dumpsys battery`），GPU junction 52–63℃ 区间没动过热阈值（105℃）。
- 完整曲线（含全部 19 条原始行）见 `reports/m7cb-soak.log`。
- 口径：这一轮是**应用被钉在 60fps** 的负载（GPU 13/16.6ms，约 78% 占用），不是满负载烤机；
  换成 120fps 负载（GPU 需 8.3ms）热量只会更低。

## 证据与复跑

- 探针代码：`src/P22GateShot.cs`（`RunDeviceCrowdProbe` / `MeasureDeviceSegment`）、`export_presets.cfg`（`preset.2`）
- 日志：`reports/m7cb-soak.log`；四门禁 `reports/m7cb-{build,test,audit,selftest}.log`
- 复跑：`godot --headless --path . --export-release "Android Probe" builds/android/DormitoryNotes-probe.apk`
  → 补签 → `adb install -r` → 启动即自动跑完 A/B（≥10 分钟含 soak）→ `adb logcat -s godot:V | grep P22_DEVICE`

## 没做

- 低端机、60Hz 屏两档没硬件可测（本机 8 Elite 级 + 120Hz 面板）。
- 120Hz 申请没做（要原生插件改 `Surface.setFrameRate` 或导出模板），见上文根因推断。
- 探针只在「操场近档」一个机位；教学楼夜景、宿舍走廊这些人多的场景没进这一批。
