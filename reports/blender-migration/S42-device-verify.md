# S42 真机三机位复测

> 对象：S42 干净 debug 包（`67b2dac` 导出，仅含源码/资产改动，不含并行线未提交文件）
> 设备：`dc57ebe3` / RMX5010 / Android 16 / Adreno 830 / arm64-v8a
> 日期：2026-12-04 22:18–22:31（CST）

## 1. 包与安装

| 项 | 值 |
|---|---|
| APK | `builds/android/DormitoryNotes-debug.apk` |
| 大小 | 1,082,404,309 B |
| SHA-256 | `993A8BCE45A0D9FE8CE880189EAA0C7756B4E93811B1B4A731147357920C4FDD` |
| 签名 | v2 / v3 通过 |
| 安装 | 22:18:33 `adb install --no-incremental -r -d` 成功 |
| 包名 | `com.reserendipity.dormitorynotes` |

## 2. 量尺口径

`atrace` 必须加 `-b 65536`。默认 2 MB 环形缓冲在 60 fps + `gfx` 全量事件下会丢事件，
丢失后相邻两个 `QueuePresentKHR` 的间隔正好是 16.7 ms 的整数倍（33 / 50 / 66 / 81 ms），
看起来像掉帧，实际是 trace 缺口。S42 首轮默认缓冲测到 59.5 / 58.6 fps，改用 64 MB 后
同一机位回到 60.2 fps、`>33 ms = 0.0%`。

```powershell
adb shell atrace -b 65536 -t 15 gfx > reports\_dn_trace_s42_<position>.txt
python tools\atrace_fps.py reports\_dn_trace_s42_<position>.txt "<label>"
```

每轮同时记录 `dumpsys thermalservice` 的 `Thermal Status`。以下三组均为 15 s、
`QueuePresentKHR` 口径、DRS 稳定在 `0.90`。

## 3. 结果

| 机位 | 时间 | fps | frames | median | p95 | max | >20 ms | >33 ms | Thermal | 截图 |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|---|
| 主路 | 19:00 | **60.2** | 902 | 16.63 ms | 16.82 ms | 21.83 ms | 0.1% | **0.0%** | 1 | `s42-device-1900-road.png` |
| 正立面 | 21:00 | **60.0** | 899 | 16.65 ms | 18.25 ms | 30.30 ms | 0.3% | **0.0%** | 1 | `s42-device-2100-nightface.png` |
| 图书馆 | 21:00 | **60.1** | 901 | 16.64 ms | 16.84 ms | 27.49 ms | 0.2% | **0.0%** | 0 | `s42-device-2100-lib.png` |

与 P1-1 验收基线（60.3 / 60.0 / 60.2）逐项比较：主路 −0.1、正立面 ±0、图书馆 −0.1，
三机位均无 `>33 ms` 帧。S42 只删校门隐藏盒体，不改变渲染路径，结果在噪声范围内，
未观察到性能回退。

三张截图均为 2780×1264 原生横屏；机位构图与 P1-1 一致。图书馆机位仍被石桌/立柱遮挡，
与 P1-1 截图相同，不是 S42 引入的问题。S42 校门本体的等价性以桌面 `--p1site-shot` 的
`s42-gate-front-0900.png` 为准，本轮不重复设备校门机位。

## 4. 收尾

- 测试用存档已从 `reports\_dn_save_before_s42.json` 恢复；设备 `files/save_auto.json`
  SHA-256 回到 `7A0A9D2FDD346A4EF8A05E593BE532D18C7291752A0EE3F6A9692BD224405A80`，
  1,056 B，`CurrentTime=1410`。
- `stay_on_while_plugged_in` 已恢复 `0`；应用已停止；屏幕保持 Awake。
- 测试结束 `Thermal Status=1`（电池 35.9 °C，USB 供电），无 SEVERE；图书馆量尺时为 0。
