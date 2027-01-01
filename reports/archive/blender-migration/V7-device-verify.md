# V7 · 真机复验 + High 档复测

> 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ HEAD **`c42d10e`**（V6 已提交，工作区干净）
> 设备：`dc57ebe3` / realme RMX5010 / Android 16（SDK 36）/ arm64-v8a / Adreno 830
> 日期：2026-12-27（CST）
> **状态：DONE** —— 任务 A（High 档 perf ×3）给出新基线；任务 B 真机复验完成（安装曾遇锁屏凭据拦截，经用户授权后通过），三机位实测 59.7 / 59.9 / 59.5 fps，无实质回退。
> 修订：按用户纠正，删掉首轮因**未设 `DOTNET_ROOT`** 而挂死的坏日志，High ×3 已整组重跑（下述读数为重跑值）。
> 本批未改任何产品代码 / 资产 / 断言；未 commit / 未 push。本机路径一律写作 `C:/Users/<user>/repo/DormitoryNotes` 占位符。

---

## 0. 一句话结论

- **A（桌面 High 档）**：3 轮跑完，`frame_ms` = 30.07 / 29.59 / 27.42 ms，**中位 29.59 ms**；dc≈1489、prim≈1.64M、vram=1771 MB。均 **< 45 ms**（工单对 High 无红线），作为 **High 档基线**如实入档。
- **B（真机复验）**：用户授权后 `adb install` 成功（`Success`）；debug 包 1,144,141,212 B / SHA-256 `1354ADC8…D434BA`。三机位实测 **59.7 / 59.9 / 59.5 fps**，`>33 ms` = 0.0% / 0.0% / 0.1%，Thermal 均 0。
- 与 S42（60.2 / 60.0 / 60.1 fps）对比：差 -0.5 / -0.1 / -0.6 fps，**无实质回退**；但 p95/max 普遍高于 S42（偶发尖峰偏多），已如实标注。

---

## 1. 任务 A：High 档桌面 perf ×3（新基线）

命令（每轮前静置 25 s，GUI 前台）：

```
godot --path . --resolution 1564x1021 -- --p22-perf --quality=High
```

运行前必须设置环境变量（否则 Godot mono 挂死报 `System.Runtime 9.0.0.0` 找不到）：

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"
```

| 次 | frame_ms | dc | prim | vram_mb | 日志 |
|---|---:|---:|---:|---:|---|
| 1 | 30.07 | 1491 | 1,641,918 | 1771 | `v7/p22-perf-high-1.log` |
| 2 | 29.59 | 1489 | 1,641,526 | 1771 | `v7/p22-perf-high-2.log` |
| 3 | 27.42 | 1488 | 1,641,502 | 1771 | `v7/p22-perf-high-3.log` |

- **中位 29.59 ms**；dc 最大 1491；prim≈1.64M；vram=1771。
- 三轮均打印 `[HQ-10] quality=High source=cli`，确认档位生效。
- **过程修正（如实）**：本组为**整组重跑**。首轮首跑曾因命令前**未设 `DOTNET_ROOT`** 导致 Godot mono 挂死（`System.Runtime, Version=9.0.0.0` 加载失败 + `Cannot instantiate C# script ... CampusSpike.cs`），坏日志已删除。自本次起，所有 `& $godot` 前均先设 `DOTNET_ROOT`/`PATH`/`DOTNET_ROLL_FORWARD=LatestMajor`。

### 1.1 与 Medium（V6 后基线）对比

Medium 基线（`--quality=Medium`，V6 复测空闲组）：中位 **26.34 ms** / dc **691–692** / prim **916,088–917,491** / vram **1759**。

| 指标 | Medium | High（本轮） | Δ | 说明 |
|---|---:|---:|---:|---|
| frame_ms 中位 | 26.34 | **29.59** | **+3.25** | High 档新增阴影分级/通道，符合预期方向 |
| dc | ~691 | ~1489 | **~+798** | 阴影多 split 带来的额外 draw call |
| prim | ~0.917M | ~1.64M | **~+0.72M** | 阴影 pass 重复计入三角面 |
| vram_mb | 1759 | 1771 | +12 | 小幅上升 |

### 1.2 High 基线结论与标注

- **High 档无既有红线**（工单明确不套 Medium 的 27.5 ms）；本轮中位 29.59 ms **< 45 ms**，**未触发工单的「读数离谱」标注阈值**，故按工单「记一组并继续」处理，**未反复重跑**（本组为重跑一次后的正式值）。
- **环境标注（如实）**：开工时实测 `CurrentClockSpeed=1044 MHz`（标称 4500）、负载 12%、可用内存 5.1 GB——与前批首测同一降频环境（V6 §5.1 亦为 1,044 MHz）。因此 29.59 ms 是**降频环境下的 High 基线**，不是干净频率下的读数；如需可作干净频率对照，须由主 Agent 决定是否另开复测。
- 与 Medium 的差值（+3.25 ms / dc ~+798 / prim ~+0.72M）量级合理，未出现异常跳变（如 dc 破 2000、prim 破 3M）。

---

## 2. 任务 B：真机复验（RMX5010 / Android 16 / HEAD `c42d10e`）

### 2.1 设备信息

| 项 | 值 |
|---|---|
| 序列号 | `dc57ebe3`（`device`，全程未掉线 / 未 unauthorized） |
| 型号 | `product:RMX5010 model:RMX5010 device:RE6018L1` |
| 系统 | Android 16（`ro.build.version.release=16`，`sdk=36`） |
| ABI / GPU | `arm64-v8a` / `Qualcomm, Adreno (TM) 830`（`dumpsys SurfaceFlinger`） |
| SoC | `ro.soc.model=SM8750` |
| 屏幕 | 物理 1264×2780（竖）；游戏横屏 2780×1264（orientation=1） |
| 锁屏 | `locksettings get-disabled=false`（设备设有锁屏凭据） |

### 2.2 B1 · debug APK 导出（✅ 成功）

```
godot --headless --path . --export-debug "Android" builds/android/DormitoryNotes-debug.apk
```

| 项 | 值 |
|---|---|
| 导出耗时 | 335,172 ms（约 5 m 35 s） |
| 大小 | **1,144,141,212 B** |
| SHA-256 | **`1354ADC8CDBEC19637A656ABB84875F7E16D6EA0AB2C16367C24AEFF0FD434BA`** |
| 签名 | apksigner：**v2 ✅ / v3 ✅**（v1 false），`Verifies`，1 signer |
| 导出来源 | HEAD `c42d10e`（含 V5b–V6 视觉） |
| 产物 | `builds/android/DormitoryNotes-debug.apk`（`builds/` 已被 `.gitignore` 覆盖） |
| 证据 | `v7/export-debug.log`、`v7/apk-sha256.txt` |

> 导出尾段有**非致命**编辑器报错（`dialogue_manager/plugin.gd` 的 `get_version` Nil、`EditorSettings not instantiated`），发生在 APK 打包 + 签名完成**之后**；APK 本体已 `Signed` 且 apksigner 校验通过，不影响产物。

### 2.3 B2 · 安装（✅ 成功；此前曾被锁屏凭据拦截，经用户授权后通过）

执行：

```
adb -s dc57ebe3 install --no-incremental -r -d builds/android/DormitoryNotes-debug.apk
```

| 项 | 值 |
|---|---|
| 结果 | **`Performing Streamed Install` / `Success`**（`v7/install.log`） |
| 安装窗口 | 设备本地 09:44:55 点击「继续安装」→ 09:45:00 包出现（`v7/install-watch4.log`） |
| 已装包 | `pm path` → `/data/app/.../com.reserendipity.dormitorynotes-.../base.apk`；版本号 0.1.0 |
| APK | 同 §2.2（1,144,141,212 B / `1354ADC8…D434BA`） |

**安装阻塞与解除（如实留档）**：首次安装时 Android 16 / realme 对「电脑端未知来源」sideload 弹出
`com.oplus.appdetail/.model.guide.ui.InstallGuideActivity`（显示「联网检测失败」，设备当时无网络）；
自动点击「继续安装」（像素级定位按钮中心 `(350,2618)`）后弹出系统
`com.android.settings/.password.ConfirmLockPattern` 要求锁屏图案，agent 无法也不应绕过。
期间尝试过：精确坐标点击、设备端 `pm install`（APK 已推送 101.5 MB/s）、核查设备侧开关
（`verifier_verify_adb_installs=0` / `settings_install_authentication=0` / `install_non_market_apps=1`，
均已是「不需验证」姿态）——OEM 引导仍要求凭据（`v7/install-watch.log` / `install-watch2.log` / `install-watch3.log`）。
用户选择「已解锁 / 已关闭 USB 安装密码校验，重试」后，**同一命令安装成功**（`install-watch4.log`）。

### 2.4 B3 · 启动与日志（✅）

- 启动：`adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1`
  （Activity `com.godot.game.GodotAppLauncher`）。首启因刚安装未就绪报 `No activities found`，
  稍后原命令重试即成功，`pidof` 进程在。
- 启动日志：`v7/device-logcat-start.log`（`-s godot:V`），**无 error / crash**，DRS 正常打印 `[DRS] state`。

### 2.5 B4 · 三机位帧率取证（✅）

口径：`adb shell atrace -b 65536 -t 15 gfx` → `python tools/atrace_fps.py <trace> "<label>"`；
同次读 `dumpsys thermalservice`；截图 `adb exec-out screencap -p`（原生 2780×1264）。

- 夹具：主路用 `_dn_road_day_1900.json` 派生 `v7/fixtures/road-1900.json`（仅把 `CurrentTime` 1110→**1140=19:00**，
  其余字段不变，**原夹具未改动**）；正立面 / 图书馆用 `_dn_save_night.json` / `_dn_save_lib_night.json`（`CurrentTime=1260=21:00`）。
- 读档：标题「继续」物理坐标 `(1390,607)`；进游戏后对白以「告辞」键关闭，取干净场景后再 trace。
- **实际游戏内时刻**：主路 **19:00**；正立面 / 图书馆 **21:02**（21:00 夹具经约 2 min 游戏时间，如实记录）。
- 三机位截图均为 V5/V6 新视觉（亮窗、NPC、湿地面等），非白屏 / 异常。

| 机位 | 时间 | fps | frames | median | p95 | max | >20 ms | >33 ms | Thermal | DRS | 截图 |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 主路 | 19:00 | **59.7** | 895 | 16.64 ms | 18.50 ms | 32.48 ms | 1.5% | **0.0%** | 0 | 0.85 | `v7/device-road.png` |
| 正立面 | 21:02 | **59.9** | 898 | 16.64 ms | 18.48 ms | 31.26 ms | 1.2% | **0.0%** | 0 | 0.65 | `v7/device-night.png` |
| 图书馆 | 21:02 | **59.5** | 891 | 16.69 ms | 18.72 ms | 34.77 ms | 1.7% | **0.1%** | 0 | 0.85 | `v7/device-lib.png` |

原始 trace：`v7/atrace-road.txt` / `atrace-night.txt` / `atrace-lib.txt`（各约 58 MB）；
汇总 `v7/fps-summary.txt`；收尾热态采样 `v7/thermal-post.txt`。

### 2.6 B5 · 与 S42 对比

| 机位 | S42 fps / p95 / max / >33ms / Thermal / DRS | V7 fps / p95 / max / >33ms / Thermal / DRS | Δfps |
|---|---|---|---:|
| 主路 | 60.2 / 16.82 / 21.83 / 0.0% / 1 / 0.90 | 59.7 / 18.50 / 32.48 / 0.0% / 0 / 0.85 | **-0.5** |
| 正立面 | 60.0 / 18.25 / 30.30 / 0.0% / 1 / 0.90 | 59.9 / 18.48 / 31.26 / 0.0% / 0 / 0.65 | **-0.1** |
| 图书馆 | 60.1 / 16.84 / 27.49 / 0.0% / 0 / 0.90 | 59.5 / 18.72 / 34.77 / 0.1% / 0 / 0.85 | **-0.6** |

**结论：无实质回退。** 三机位 fps 差 ≤0.6（≈1% 以内），均稳定在 ~60 fps 档；
`>33 ms` 由 0.0% 变为 0.0% / 0.0% / 0.1%（图书馆仅 1 帧越线）。
**但 p95/max 普遍高于 S42**（如主路 max 32.48 vs 21.83、图书馆 max 34.77 vs 27.49），
提示偶发尖峰偏多；因 fps 与 `>33 ms` 未恶化，判为噪声级差异中偏保守的一方，如实标注。

### 2.7 B6 · 存档与设置收尾（✅）

- 存档：设备原本未安装该包（`run-as: unknown package`），**无原档**；本批注入过夹具，故按 S42 口径
  恢复为项目记录的原始档 `_dn_save_before_s42.json`（1056 B / `CurrentTime=1410`）。
  设备端核对 **SHA-256 `7a0a9d2fdd346a4ef8a05e593be532d18c7291752a0ee3f6a9692bd224405a80`**，与本地一致 ✅。
- 应用：`am force-stop` 已停；`stay_on_while_plugged_in` 原值 15（量测设 3）→ **已恢复 15** ✅。
- 临时文件 `/data/local/tmp/s.json` / `s_restore.json` / `dn.apk` 已清理 ✅；设备仍 `device` ✅。

---

## 3. 帧率总表（真机 + 桌面 High）

**真机（RMX5010 / Android 16 / HEAD `c42d10e`）**：

| 机位 | 时间 | fps | median | p95 | max | >33 ms | Thermal |
|---|---:|---:|---:|---:|---:|---:|---:|
| 主路 | 19:00 | 59.7 | 16.64 ms | 18.50 ms | 32.48 ms | 0.0% | 0 |
| 正立面 | 21:02 | 59.9 | 16.64 ms | 18.48 ms | 31.26 ms | 0.0% | 0 |
| 图书馆 | 21:02 | 59.5 | 16.69 ms | 18.72 ms | 34.77 ms | 0.1% | 0 |

**桌面 High 档 perf ×3（Intel Arc 核显 / 降频环境）**：

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 30.07 | 1491 | 1,641,918 | 1771 |
| 2 | 29.59 | 1489 | 1,641,526 | 1771 |
| 3 | 27.42 | 1488 | 1,641,502 | 1771 |

---

## 4. 未达 / 偏差 / 风险（如实）

1. **真机偶发尖峰偏高**：三机位 p95/max 均高于 S42（主路 max 32.48 vs 21.83；图书馆 max 34.77 vs 27.49，且图书馆 `>33 ms` 0.1%）。fps 与 `>33 ms` 未实质恶化，但尖峰变多值得后续观察（可能与 V6 视觉负载或 DRS 档位变化有关）。
2. **High 基线为降频环境读数**：CPU 1,044 MHz（标称 4,500），与 V6 首测同环境；已在 §1.2 标注，未冒充干净频率基线。
3. **High 档 dc/prim 大幅高于 Medium**：dc +~798、prim +~0.72M，属阴影多 split 的预期代价；High 无红线，但**无历史 High 基线可对照**（V6 §7.4 明确「未做 High 档」），故本项为**首个 High 基线**。
4. **安装授权依赖人工**：sideload 曾被 realme 安装引导 + `ConfirmLockPattern` 拦截，经用户授权后通过；若设备重启 / 权限重置，可能复现，需人工点「继续安装」或输入锁屏图案。
5. **导出尾段编辑器报错非致命**：APK 已签名验证通过，但日志非全绿，如实保留。
6. **设备无网络**：realme 安装引导曾提示「联网检测失败」；不影响本地 debug 包安装本身，但说明设备当前离线。
7. **机位时刻偏差**：正立面 / 图书馆实际为 21:02（夹具 21:00，读档后对白耗时约 2 min 游戏时间）；主路精确 19:00。已如实记录。
8. **图书馆取景遮挡**：与 S42 相同，图书馆机位仍被石桌 / 立柱遮挡（既有问题，非本批引入）。

---

## 5. 收尾确认

| 项 | 状态 |
|---|---|
| APK 导出 | ✅ 成功（1,144,141,212 B / `1354ADC8…D434BA` / v2+v3） |
| APK 安装 | ✅ 成功（`Success`；此前锁屏拦截经用户授权解除） |
| 应用启动 / logcat | ✅ 无 error / crash（PID 在，DRS 正常） |
| 三机位 atrace / Thermal / 截图 | ✅ 59.7 / 59.9 / 59.5 fps，Thermal 0/0/0 |
| 存档 | 已恢复 `_dn_save_before_s42.json` 并核 SHA ✅ |
| `stay_on_while_plugged_in` | 原值 **15**；量测时设 **3**；**已恢复 15** ✅ |
| 设备临时文件 | 已清理 `/data/local/tmp/{dn.apk,s.json,s_restore.json}` ✅ |
| 设备连接 | 收尾仍 `dc57ebe3 device` ✅ |
| 收尾 Thermal Status | 0 ✅（无 SEVERE） |
| 产品代码 / 资产 / 断言 | **未改动** ✅ |
| git commit / push | **未执行** ✅ |

---

## 6. git status 行数

收尾 `git status --porcelain=v1`：

```
?? reports/archive/blender-migration/v7/
?? reports/archive/blender-migration/V7-device-verify.md
```

- **合计 2 行**（均为本批新增未跟踪报告/证据；`.log` / `.png` / `.txt` 被 `.gitignore` 覆盖）。
- **`builds/` 未出现在 status**（被 `.gitignore` 覆盖）✅。
- 无任何已跟踪文件被修改。

---

## 7. 备注与后续建议

- **安装授权**：本批 sideload 需用户在 realme 安装引导点「继续安装」（首次还要求锁屏图案）。若换机 / 重启后复测，请预先在设备上授予 USB 安装授权，否则会停在同一处。
- **尖峰观察**：三机位 p95/max 较 S42 偏高（图书馆 1 帧 >33 ms），建议在后续批次用同一夹具复看；若持续，再排查 V6 新增视觉负载或 DRS 档位策略。
- **严格时刻**：若需精确 21:00，读档后应立即关闭对白并马上开 trace（本批正立面/图书馆因对白耗时落到 21:02）。

---

*本报表述以归档日志 / 探针实测为依据；凡偏差、尖峰、授权阻塞均如实记录，未修饰为全绿。未 commit / 未 push。*
