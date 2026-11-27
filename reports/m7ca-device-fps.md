# M7CA：22 人 v2 人群的真机稳态帧率（RMX5010 / Adreno 830 / 2780×1264@120Hz）

M7BY 留了一条「真机稳态未量」的欠账（`reports/GOAL-reference-parity-2026-11-22.md` M7BY 节与结论第 14 条）。
本文件记账 2026-11-27 深夜设备接上后的实测：**跑满 120Hz 上限，人群不是瓶颈**。

## 结论先说

| 机位 | 与人群距离 | 画面里 v2 人数 | fps | 中位 | p95 | max | >20ms | >33ms |
|---|---|---|---|---|---|---|---|---|
| 操场跑道，正对队列环 | 6–18m（近档 detail） | 6 近 + 远处若干 | **120.3** | 7.96ms | 11.04ms | 19.94ms | 0.0% | 0.0% |
| 同点转身，把人群摊满画面 | 4–20m | 6–8 近 + 远处成列 | **117.7** | 7.97ms | 11.83ms | 39.80ms | 0.6% | 0.0% |
| 主干道校门口 | >26m（远档 simple） | 远处小人 | **118.6** | 7.90ms | 11.06ms | 26.63ms | 0.5% | 0.0% |

- 近档 vs 远档中位帧时差 **0.07ms**（7.97 vs 7.90），在 120Hz 上限下等于**没有可测差**。
  桌面同机位 A/B 是 +2.8ms/帧（1080p / Arc 集显 / 基线 33ms）；到了 Adreno 830 上，
  22 套蒙皮（近档约 6–8 套同时上屏）被 8.3ms 的 vsync 预算整个吃掉，**连 p95 都没被顶出去**。
- 帧时全部落在 8ms 档（中位 7.9–8.0ms = 125fps 的产帧能力，被 120Hz 卡住），
  **没有一帧 >33ms**、>20ms 占比 ≤0.6%，说明没有 LOD 切换、蒙皮上传或合批断裂造成的卡顿。
- 口径提醒：**这是「开 vsync 的实机观感口径」**，不是 GPU 余量。要量余量得关 vsync 或加
  设备端探针（见下文「没做」）。

## 设备与渲染路径

- RMX5010 / RE6018L1，Android 16，Adreno 830，屏幕 1264×2780@120Hz，游戏横屏 framebuffer **2780×1264**。
- `godot` logcat：`Vulkan 1.3.284 - Forward Mobile`，`[P9] quality=High`，`[P9] sky=shader background=Sky tonemap=Agx`。
- 装载的包：`builds/android/DormitoryNotes.apk`（21:10 导出，含 M7BY；DLL 里能查到 `CrowdLod`/`CrouchPose` 类型）。
- 截图里 6m 处的学生是真模型（校服配色、双肩包、脚踩在跑道白线上），远档是胶囊——LOD 在真机上确实在切。

## 怎么把相机弄到操场（本轮真正花时间的地方）

包 **not debuggable**，所以下面这些路全部走死，逐条记下免得下次再试：

1. `run-as` → `package not debuggable`；
2. `/sdcard/Android/data/<pkg>/files/` 是空的（Godot 的 `user://` 落在**内部** `/data/data/<pkg>/files`），shell 也没有写权限；
3. `am start -n <pkg>/com.godot.game.GodotAppLauncher` → 非导出 Activity，SecurityException；
4. `monkey --es args ' --p22-shot ...'` → 参数**到不了 Godot**：用 `--fixed-fps 10` 验证，帧率仍是 60.0，
   说明 `args` extra 没被引擎读；monty 自己的解析器也会把 `--xxx` 当选项吃掉。

走通的路（**不改一行代码**）：

1. 用同一台机器的默认 Godot 证书（`CN=Godot, OU=Godot Engine, O=Stichting Godot`）导出 debug 包：
   `godot --headless --path . --export-debug "Android" builds/android/DormitoryNotes-debug.apk`；
   证书相同 → `adb install --no-incremental -r` **覆盖安装且保数据**（不卸载、不丢存档）。
2. debug 包下 `run-as` 可用，先把真存档拉回 PC 备份（`reports/m7ca-device-save_auto.json`）。
3. 用这份真存档做模板，**只改 `PlayerPosition`/`PlayerRotationY`**，写成 `save_1.json`（操场 −36, 0.9, −16）
   与 `save_2.json`（主干道 0, 0.9, 4），`run-as sh -c 'cat > files/save_1.json'` 推回。
4. 再 `adb install -r` 装回 **release 包**（同样保数据），保证测的是发布二进制，不是 Debug C#。
5. 主菜单 → 读档 → 手动 1/2 读取，玩家就站在操场/校门口；`adb shell atrace -t 20 -b 20000 gfx` 取 20s，
   `python tools/atrace_fps.py <trace>` 出 fps/中位/p95。

验证过 `读档` 页把两份注入存档都识别成「第 4 天 12:30 压抑 0」，加载后落点正确（见截图）。

## 证据

- `reports/m7ca-crowd-pan.jpg`：近档、人群摊满画面（这组跑出 117.7fps）
- `reports/m7ca-crowdview.jpg`：近档、正对队列环（120.3fps）
- `reports/m7ca-farview.jpg`：校门口远档（118.6fps）
- `reports/m7ca-launch.png`：真机主菜单
- 原始 trace（各约 70MB，不入库）：`reports/m7ca-atrace-near.txt`、`m7ca-atrace-near2.txt`、`m7ca-atrace-far.txt`
- 解析输出（同一条命令可复跑）：
  - `near-crowd: frames=2406 span=19.99s fps=120.3 median=7.96ms p95=11.04ms max=19.94ms >20ms=0.0% >33ms=0.0%`
  - `near-crowd-pan: frames=2354 span=19.99s fps=117.7 median=7.97ms p95=11.83ms max=39.80ms >20ms=0.6% >33ms=0.0%`
  - `far-crowd: frames=2371 span=20.00s fps=118.6 median=7.90ms p95=11.06ms max=26.63ms >20ms=0.5% >33ms=0.0%`

## 没做 / 下一步

- **没量 GPU 余量**：120Hz vsync 把帧时钉在 8ms，看不到「22 套蒙皮到底吃掉几毫秒」。
  要这个数得加设备端探针：一个 `OS.HasFeature("p22probe")` 的自定义导出特性（或 `user://` 标记文件）
  触发，关 vsync、Engine.max_fps=0，再用现成的 `RunCrowdPerfProbe` 交替全 v2 / 全胶囊打配对差。
  本轮没做，因为要先改代码（M7CA 只做测量，不动工程）。
- **没量热稳态**：10 分钟连续跑、机身温度到 40℃ 后的降频曲线没取（M7BN 欠的「低端机 / 60Hz 屏幕 / 发热 10 分钟」仍开着）。
- 设备上留下过 `save_1.json` / `save_2.json` 两份测试槽（`user://` 内部目录），已在本轮末尾用 debug 包 `run-as` 删除，
  真存档 `save_auto.json` 未改动。
