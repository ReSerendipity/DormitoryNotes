# M7CA/M7CB：22 人 v2 人群的真机稳态（RMX5010 / Adreno 830 / 2780×1264@120Hz 面板）

M7BY 留了一条「真机稳态未量」的欠账（`reports/archive/legacy/GOAL-reference-parity-2026-11-22.md` M7BY 节与结论第 14 条）。
2026-11-27 深夜设备接上后先量了一轮（M7CA），M7CB 加了设备端探针后又量了一轮，
并且**发现并修掉了量尺本身的 2× 错误**——所以本文件是修正后的口径，旧数字（120.3/117.7/118.6）作废。

## 结论先说

设备实际跑的是 **60fps 锁帧**（面板 120Hz、系统也切到 120Hz 模式，但应用拿到的仍是 60Hz 刷新）：

| 机位 | 人群距离 | fps | 中位 | p95 | max | >20ms | >33ms |
|---|---|---|---|---|---|---|---|
| 操场跑道，正对队列环 | 6–18m（近档 detail） | **60.2** | 16.61ms | 16.76ms | 25.88ms | 0.2% | 0.0% |
| 同点转身，把人群摊满画面 | 4–20m | **59.1** | 16.69ms | 18.66ms | 49.97ms | 2.0% | 0.4% |
| 主干道校门口 | >26m（远档 simple） | **59.0** | 16.65ms | 18.53ms | 65.46ms | 2.5% | 0.8% |
| 探针机位（全 v2，跑探针时） | 8–20m | **59.1** | 16.66ms | 18.63ms | 48.25ms | 3.1% | 0.5% |

- 三条机位都是**贴着 16.6ms 的 60Hz 节拍**，人群近/远只差 **1.2fps（噪声级）**：
  近档甚至略高于远档（60.2 vs 59.0），说明 22 套蒙皮不是这台机器的瓶颈。
- 真正的成本在场景本体：设备端探针量到 **GPU 12.7–13.5ms/帧**（2375×1080 渲染分辨率），
  已经占掉 16.6ms 预算的 78%。**想要 120fps 需要 GPU ≤8.3ms，当前差 4–5ms，做不到。**
- 偶发卡顿（>33ms）占比 0–0.8%，出现在场地中段与校门口，量级等同一次掉 2–4 帧，不是人群引起的。

## 量尺修正（M7CB，重要）

`tools/atrace_fps.py` 原来按「`VkThread` + `queueBuffer`，2ms 内聚类算一帧」统计。
本机实测：一次真正提交有 **两条** `queueBuffer` 标记，间隔 5–11ms（不是 <2ms），
聚类合不上，于是一帧被数成两帧——**60fps 被读成 118–120fps**。

判据：同一段 trace 里 `QueuePresentKHR` 1180 条 / 20s = **59.1 次提交每秒**，
而 `queueBuffer` 2400 条 / 20s = 120 条每秒。1 帧 1 条的是 `QueuePresentKHR`。

- 已把量尺改成**优先数 `QueuePresentKHR`**，没有这个标记的旧 trace 才退回 queueBuffer 聚类并打 `[fallback]`。
- 历史结论连带作废：M7BN 的「夜景全灭 119.9fps / 25 块全亮 119.5fps」也是同一口径读出来的，
  按 2 折算实际约 60fps（同样贴着 60Hz 节拍）。

## 设备与渲染路径

- RMX5010 / RE6018L1，Android 16，Adreno 830，面板 1264×2780@120Hz；游戏横屏 framebuffer 2780×1264，
  3D viewport 实际 **2375×1080**（内容缩放 0.854）。
- `godot` logcat：`Vulkan 1.3.284 - Forward Mobile`，`[P9] quality=High`，`[P9] sky=shader background=Sky tonemap=Agx`。
- 引擎自报 `[P9] average=60.0fps` 与 atrace 的 `QueuePresentKHR` 一致。
- 装了 120Hz 模式（`settings put system min/peak_refresh_rate 120` + `dumpsys display` 确认 modeId 2、
  renderFrameRate 120）之后，应用侧仍是 60fps：SurfaceFlinger 里该层 `requestedFrameRate` 为 0（无偏好），
  Godot 报 `vsync=Enabled`，`WindowSetVsyncMode(Disabled)` 在 Android 上不生效。
  **根因未定位**（Godot 的 swapchain 帧率 vs 厂商游戏限帧，二选一），已记进欠账。

## 怎么把相机弄到操场

包 **not debuggable** 时下面四条路会死，逐条记下免得重试：

1. `run-as` → `package not debuggable`；
2. `/sdcard/Android/data/<pkg>/files/` 是空的（Godot 的 `user://` 落在内部 `/data/data/<pkg>/files`），shell 也无写权限；
3. `am start -n <pkg>/com.godot.game.GodotAppLauncher` → 非导出 Activity，SecurityException；
4. `monkey --es args ' --p22-...'` → 参数**到不了 Godot**：用 `--fixed-fps 10` 反证，帧率仍是 60.0。

走通的路（**不改一行代码**，M7CA 用的就是这条）：

1. 用同一张 `CN=Godot` 证书导 debug 包 → `adb install --no-incremental -r` **覆盖安装且保数据**；
2. debug 包下 `run-as` 可用，拉真存档备份（`reports/m7ca-device-save_auto.json`），
   复制两份只改 `PlayerPosition`/`PlayerRotationY`，推成 `save_1.json`（操场 −36, 0.9, −16）/`save_2.json`（主干道 0, 0.9, 4）；
3. 再 `adb install -r` 装回 **release 包**（同样保数据），主菜单 → 读档 → 手动 1/2，玩家就站在目标点；
4. `adb shell atrace -t 20 -b 20000 gfx` 取 20s，`python tools/atrace_fps.py <trace>` 出数。

M7CB 之后有了更省事的办法：`Android Probe` 导出预设（`custom_features="p22probe,p22soak"`）自带机位与量测，
见 `reports/archive/legacy/m7cb-device-probe.md`。

## 证据

- `reports/m7ca-crowd-pan.jpg`、`reports/m7ca-crowdview.jpg`、`reports/m7ca-farview.jpg`：三个机位的实拍
- `reports/m7ca-launch.png`：真机主菜单
- 原始 trace（各 30–70MB，不入库）：`m7ca-atrace-near.txt`、`m7ca-atrace-near2.txt`、`m7ca-atrace-far.txt`、`m7cb-atrace-probe.txt`
- 解析输出（`python tools/atrace_fps.py <trace> <label>` 可复跑）：
  - `m7ca-atrace-near: frames=1203 span=19.98s fps=60.2 median=16.61ms p95=16.76ms max=25.88ms >20ms=0.2% >33ms=0.0%`
  - `m7ca-atrace-near2: frames=1181 span=19.99s fps=59.1 median=16.69ms p95=18.66ms max=49.97ms >20ms=2.0% >33ms=0.4%`
  - `m7ca-atrace-far: frames=1179 span=19.99s fps=59.0 median=16.65ms p95=18.53ms max=65.46ms >20ms=2.5% >33ms=0.8%`
  - `m7cb-atrace-probe: frames=1180 span=19.98s fps=59.1 median=16.66ms p95=18.63ms max=48.25ms >20ms=3.1% >33ms=0.5%`

## 没做 / 下一步

- **120fps 没打通**：面板和系统都切到 120Hz 了，应用仍被按 60Hz 供帧。要 120fps 得先解决
  「谁把应用钉在 60」（Godot swapchain 的 present mode / 厂商游戏限帧），再谈把 GPU 从 13ms 压到 8.3ms。
- 低端机 / 60Hz 屏两档没有硬件可测（本机是 8 Elite 级 + 120Hz 面板）。
- 热稳态与人群成本见 `reports/archive/legacy/m7cb-device-probe.md`。
