# V7b · 真机尖峰复看（2026-12-28）

> 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ HEAD **`70cb346`**（V8b perf 回写，工作区干净）
> 设备：`dc57ebe3` / realme RMX5010 / Android 16（SDK 36）/ arm64-v8a / Adreno 830（用户本轮解锁并保持亮屏）
> 日期：2026-12-28（CST）
> **状态：DONE** —— 承接 `V7-device-verify.md` §4-1 / §7 遗留「三机位 p95/max 较 S42 偏高，用同一夹具复看；若持续再排查」。
> 本批不改产品代码 / 资产 / 断言；仅新增报告与证据摘要。本机路径写作 `C:/Users/<user>/repo/DormitoryNotes` 占位符。

---

## 0. 一句话结论

- **尖峰未消失，但仍是偶发单帧**：9 段 15 s 采样（每机位 3 段）中，主路 3/3 全部 0 帧 `>33 ms`；正立面 1/3 出现 1 帧（36.68 ms，0.1%）；图书馆 2/3 各出现 2 帧（最大 53.72 ms，0.2%）。其余采样 0 帧。
- **无 fps / p95 退化**：fps 59.5–59.9、中位 16.64–16.69 ms、p95 18.43–18.72 ms，与 V7 同量级（V7 59.5–59.9 / 16.64–16.69 / 18.48–18.72）；P1-1 移动端红线（p95 ≤ 35 ms、`>33 ms` ≤ 10%、日景 ≥ 57 fps / 夜景 ≥ 50 fps）全部大幅通过。
- **DRS 不是唯一解释**：采样窗口内 DRS 档位稳定（主路/正立面 0.65、图书馆 0.85），无档位切换；尖峰在 0.65（正立面 #1）和 0.85（图书馆 #1/#2）都出现。最大尖峰 53.72 ms 的 gfx trace 切片显示渲染线程在 `waiting for GPU completion` 上等约 49.5 ms，更像单帧 GPU 完成侧卡顿/抖动，而非持续脚本或 DRS 切换；根因未坐实（仅抓 `gfx` 类别）。
- **闭环判断**：V7 遗留的「尖峰复看」已完成；维持现状，不盲目改代码。若后续要求 `>33 ms` 严格 0 帧，再另立 Perfetto / `sched` + `freq` 专项定位单帧根因。

---

## 1. 构建与安装

| 项 | 值 |
|---|---|
| 来源 | HEAD `70cb346`（含 V8/V8b 食堂字牌与背板回收、Noto 字体、源资产路径清理） |
| 导出 | `godot --headless --path . --export-debug "Android" builds/android/DormitoryNotes-debug.apk`（`--export-debug`，本地模板导出完成 `DONE` / `Signed`；无头进程在 DONE 后未自行退出，APK 已校验并安装验证） |
| 大小 | **1,176,943,886 B**（比 V7 `c42d10e` 包 +32,802,674 B，主要来自 Noto Sans/Serif SC 两套字体入库） |
| SHA-256 | **`B9BC45D2ED7F02FD9A37E64D24E809A6482A9209B1861F9F67FEB639C5EB43B7`** |
| 签名 | `apksigner verify --print-certs` 通过；`CN=Godot, OU=Godot Engine, O=Stichting Godot, C=NL`（与 V7 debug 同证书） |
| 安装 | `adb -s dc57ebe3 install --no-incremental -r -d builds/android/DormitoryNotes-debug.apk` → **`Performing Streamed Install` / `Success`**（本轮用户已解锁，未再弹 realme 安装引导；`lastUpdateTime=2026-12-28 09:59:15`，保留应用数据） |
| 运行环境 | RMX5010 / Android 16 / arm64-v8a / Adreno 830；横屏物理 2780×1264；`stay_on_while_plugged_in` 量测时设 3，收尾已恢复 15；电池 100% / USB 供电 |

---

## 2. 方法（与 V7 同口径）

- **夹具**（`v7b/fixtures/`，与 V7 完全相同）：
  - 主路：`road-1900.json`（由 `_dn_road_day_1900.json` 仅改 `CurrentTime` 1110→1140=19:00，其余不变）；
  - 正立面：`save-night.json` = `_dn_save_night.json`（`CurrentTime=1260`=21:00）；
  - 图书馆：`save-lib-night.json` = `_dn_save_lib_night.json`（`CurrentTime=1260`=21:00）。
- **读档案流程**：`am force-stop` → `adb push` 夹具到 `/data/local/tmp/s.json` → `run-as` 写入 `files/save_auto.json` → `monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1` 启动 → 点主菜单「继续」`(1390,607)` → 点对白「告辞」`(1970,765)` 关闭序章对白 → 截干净场景图 → 连续 3 段 `atrace`。
- **量测**：`adb exec-out atrace -b 65536 -t 15 gfx` → `python tools/atrace_fps.py <trace> <label>`；每段后读 `dumpsys thermalservice`（Thermal Status）与 `adb logcat -d -s godot:V`（末条 `[DRS] state scale=...`、ERROR/FATAL 计数）；干净场景截图存 `v7b/device-{road,night,lib}.png`。
- **实际游戏内时刻（HUD 实拍）**：主路 **19:03**、正立面 **21:03**、图书馆 **21:03**（V7 为 19:00 / 21:02 / 21:02；本批加载与读对白多约 3 分钟游戏时间，仍处于晚间时段，记录不修饰）。
- **采样密度**：V7 每机位 1 段 15 s；本批每机位同场景连续 3 段 15 s，用于看尖峰是偶发还是持续（每机位累计约 45 s / ~2,680 帧）。

---

## 3. 实测结果（HEAD `70cb346`，9 段）

### 3.1 主路（19:03，DRS 0.65，Thermal 全 0）

| 次 | frames | fps | median | p95 | max | >20 ms | >33 ms（帧数） | Thermal | DRS |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 891 | 59.5 | 16.69 ms | 18.57 ms | 30.76 ms | 2.2% | **0.0%（0）** | 0 | 0.65 |
| 2 | 895 | 59.7 | 16.65 ms | 18.48 ms | 31.64 ms | 1.8% | **0.0%（0）** | 0 | 0.65 |
| 3 | 895 | 59.7 | 16.65 ms | 18.52 ms | 32.82 ms | 1.5% | **0.0%（0）** | 0 | 0.65 |

### 3.2 正立面（21:03，DRS 0.65，Thermal 全 0）

| 次 | frames | fps | median | p95 | max | >20 ms | >33 ms（帧数） | Thermal | DRS |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 897 | 59.9 | 16.64 ms | 18.43 ms | **36.68 ms** | 0.9% | **0.1%（1）** | 0 | 0.65 |
| 2 | 894 | 59.7 | 16.66 ms | 18.56 ms | 31.44 ms | 1.6% | **0.0%（0）** | 0 | 0.65 |
| 3 | 895 | 59.7 | 16.66 ms | 18.54 ms | 29.99 ms | 1.9% | **0.0%（0）** | 0 | 0.65 |

### 3.3 图书馆（21:03，DRS 0.85，Thermal 全 0）

| 次 | frames | fps | median | p95 | max | >20 ms | >33 ms（帧数） | Thermal | DRS |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 892 | 59.5 | 16.67 ms | 18.72 ms | **53.72 ms** | 1.6% | **0.2%（2）** | 0 | 0.85 |
| 2 | 891 | 59.5 | 16.68 ms | 18.71 ms | **36.93 ms** | 1.7% | **0.2%（2）** | 0 | 0.85 |
| 3 | 898 | 59.9 | 16.65 ms | 18.65 ms | 30.87 ms | 0.8% | **0.0%（0）** | 0 | 0.85 |

- 全部 9 段 logcat `ERROR` / `FATAL` 计数 **0**；Thermal Status 全 **0**；收尾热态采样 `thermal-post.txt` 仍 **0**。
- 尖峰明细（`>33 ms` 的帧所在相对时刻）：图书馆 #1 = 4.16 s（33.49 ms）+ 4.83 s（53.72 ms）；图书馆 #2 = 10.67 s（33.36 ms）+ 10.99 s（36.93 ms）；正立面 #1 = 8.71 s（36.68 ms）。均为孤立 1–2 帧，前后帧回到 16.7 ms 附近。

---

## 4. 与 V7 / S42 对照

| 机位 | S42（V5 基准） | V7（`c42d10e`，1 段） | V7b 本批（`70cb346`，3 段汇总） | 判定 |
|---|---|---|---|---|
| 主路 | 60.2 fps / p95 16.82 / max 21.83 / >33 0.0% / DRS 0.90 / T1 | 59.7 / 18.50 / 32.48 / 0.0% / DRS 0.85 / T0 | fps 59.5–59.7；p95 18.48–18.57；max 最高 32.82；**3/3 段 >33 0.0%** / DRS 0.65 / T0 | 无回退；road 本批 DRS 更低（0.65 vs 0.85），如记录 |
| 正立面 | 60.0 / 18.25 / 30.30 / 0.0% / 0.90 / T1 | 59.9 / 18.48 / 31.26 / 0.0% / 0.65 / T0 | fps 59.7–59.9；p95 18.43–18.56；max 最高 36.68；**1/3 段 >33 0.1%（1 帧）** / 0.65 / T0 | 基本持平；偶发 1 帧尖峰 |
| 图书馆 | 60.1 / 16.84 / 27.49 / 0.0% / 0.90 / T0 | 59.5 / 18.72 / 34.77 / 0.1%（1 帧） / 0.85 / T0 | fps 59.5–59.9；p95 18.65–18.72；max 最高 53.72；**2/3 段 >33 0.2%（各 2 帧）** / 0.85 / T0 | 与 V7 同量级；偶发 2 帧仍是 0.2%，未恶化成持续 |

- **fps / 中位 / p95**：三机位均与 V7 同值级；p95 最大 18.72 ms（红线 ≤ 35 ms），`>33 ms` 最高 0.2%（红线 ≤ 10%），fps 最低 59.5（日景线 ≥ 57 / 夜景线 ≥ 50）。
- **周期性 25–31 ms 帧仍在**：三机位每 15 s 约 7–20 帧落在 20–33 ms（`>20 ms` 0.8–2.2%），与 V7 的 1.2–1.7% 同一量级；未推高 p95。
- **DRS 档位与切换**：
  - 本批 DRS 观测：主路 0.65（3/3）、正立面 0.65（3/3）、图书馆 0.85（3/3）；V7 分别为 0.85 / 0.65 / 0.85。主路本批自动降到 0.65（`logcat` 可见启动/读对白阶段 `0.90→0.85→0.80→0.75→0.70→0.65`），比较时需注意主路分辨率档位不同。
  - 9 段 trace 窗口内 DRS 均保持稳定档位（每 5 s `[DRS] state` 值不变），**没有**在尖峰时刻发生 DRS 升降档；尖峰在 0.65（正立面 #1 36.68 ms）与 0.85（图书馆 #1/#2）都出现，**不能归因为「DRS 切档」单因**。
- **最大尖峰切片（图书馆 #1，53.72 ms）**：`gfx` trace 中该间隔内渲染线程顺序为 `QueuePresentKHR` → `queueBuffer`（+0.06 ms）→ `Trace GPU completion fence 299`（+0.54 ms）→ `waiting for GPU completion 299`（+0.67 ms）→ 下一帧 `AcquireNextImageKHR`（+50.25 ms），即等待 GPU completion fence 约 **49.5 ms**；同一窗口内 logcat 无 ERROR/FATAL、DRS 维持 0.85、Thermal 0。说明该帧是 GPU 完成侧单帧长尾；因只抓了 `gfx` 类别，未含 `sched/freq`，不能进一步区分 GPU 降频 / OS 调度 / 驱动瞬时抖动，故不冒充根因定论。

---

## 5. 结论与建议

1. **V7 尖峰复看完成**：与 V7 同夹具复测确认——偶发单帧 `>33 ms` 在图书馆仍可复现（本批 2/3 段各 2 帧，最大 53.72 ms；V7 1/1 段 1 帧 34.77 ms），正立面偶发（1/3 段 1 帧），主路 3/3 段 0 帧；占比最高 0.2%，fps/p95 无退化，P1-1 红线全部通过。
2. **不盲目改代码**：尖峰为孤立 1–2 帧、前后帧正常、DRS 窗口内无切换、log 无错误；更像单帧 GPU 完成侧长尾。若后续要以「`>33 ms` 绝对 0 帧」为验收，另立专项工单，用 Perfetto 或 `atrace gfx sched freq`（更大 buffer）抓同机位复现帧，评估 GPU 频率/调度与渲染线程等待。
3. **本批改动**：零产品代码 / 资产 / 审计断言改动；仅新增本报告与 `v7b/` 证据摘要（夹具 / fps-summary / apk-sha256 / thermal-post）。原始 9 段 trace（约 57 MB/段）、logcat、thermal 明细与截图保留在本地 `v7b/`（不入库）。

---

## 6. 收尾确认

| 项 | 状态 |
|---|---|
| 设备连接 / 解锁 | `dc57ebe3 device`；测试全程 `isKeyguardShowing=false`；收尾仍解锁、桌面焦点 |
| 存档恢复 | 恢复测试前备份（1056 B，SHA-256 `7A0A9D2F…A80`，与 `_dn_save_before_s42.json` 一致），设备端核对一致 ✅ |
| 临时文件 | `/data/local/tmp/s.json`、`s_restore.json` 已删 ✅ |
| `stay_on_while_plugged_in` | 原值 15 → 量测 3 → 已恢复 **15** ✅ |
| 应用 | `am force-stop` 已停；最终 logcat `ERROR/FATAL` 0 ✅ |
| 收尾 Thermal | Status **0** ✅ |
| 门禁 | `python tools/check_local_paths.py` → PASS files=3112 ✅（文档/证据提交，无产品代码/资产改动，不重跑全量 verify） |
| 产品代码 / 资产 / 断言 | **未改动** ✅ |

## 7. 证据清单（`reports/archive/blender-migration/v7b/`）

- 入库：`fps-summary.txt`、`apk-sha256.txt`、`thermal-post.txt`、`fixtures/{road-1900,save-night,save-lib-night}.json`。
- 本地留档（不入库）：`atrace-{road,night,lib}*.txt`（9 段）、`logcat-*.txt`、`thermal-*.txt`、`device-{road,night,lib}.png`、`export-debug.log`、`install.log`、`device-logcat-last.log`。

---

*本报表述以设备实测 / atrace / 日志为依据；凡尖峰、DRS 档位差异、时刻偏差均如实记录，未修饰为全绿。未改产品代码；报告与摘要随文档提交入库。*