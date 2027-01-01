# P1-1 移动端 2 splits / 55 m 阴影：最终视觉验收与 S38 后真机复测

日期：2026-12-04 19:40（CST）
设备：RMX5010 / Android 16 / Adreno 830
仓库：`C:\Users\<user>\repo\DormitoryNotes`，HEAD `dea6ae2`（S38 后，codegeom 74）

## 1. 结论

- 当前工作树重出的 debug 包三机位全部 **60 fps 量级**，p95 ≤ 18.32 ms，>33 ms 全部 **0.0%**；
  三条测量前后 `Thermal Status` 均为 **0**。
- 相对 12:23 的 `9b869bc + c364bae` 包（58.9 / 57.3 / 57.7），本轮提升到 **60.3 / 60.0 / 60.2**。
- 2 splits / 55 m 的近景阴影仍在（树、灯杆、角色、食堂外墙树影），远景 55 m 外阴影被裁；
  三张实拍未见阴影边界断裂或明显穿帮。**视觉档位是否最终接受，仍需用户按实拍确认。**
- 新发现一处 S33 遗留运行期报错（楼名匾父级移动失败），不影响本轮机位画面与帧率，
  但应在 P1-2 并行线收口时修掉，详见 §5。

## 2. 包与安装状态

| 项 | 值 |
|---|---|
| APK | `builds/android/DormitoryNotes-debug.apk` |
| 大小 | **1,082,395,808 B** |
| 导出时间 | 2026-12-04 19:29:07 |
| SHA-256 | `D57B5D3DEB0BA6BD3993891B2641994C9721E8E11F5EBA686C45E8918295BAC2` |
| 安装 | `adb install -r`，`lastUpdateTime=2026-12-04 19:29:59` |
| 包名/版本 | `com.reserendipity.dormitorynotes` / `0.1.0` |

构建口径：工作树 = **HEAD `dea6ae2`** + 并行线未提交的 `src/CampusSpike.cs`（S39，删
`BuildFacadeTrim` 里永不执行的 `roofAntenna` 分支，15 insertions / 22 deletions）+
`art/tools/code_geom_baseline.json` 的 71→68 回填。S39 只删不可达代码，运行期与本 HEAD 等价；
该文件未提交、未回滚，仍归并行线。

## 3. 三机位结果

每条 15 s atrace，`tools/atrace_fps.py` 数 `QueuePresentKHR`；截图与 trace 同机位同包。

| 机位（游戏内） | fps | median | p95 | max | >20 ms | >33 ms | DRS | Thermal |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 19:00 主路望教学楼（trace 18:55–19:10） | **60.3** | 16.62 | 16.78 | 22.78 | 0.1% | **0.0%** | 0.90 | 0 |
| 21:00 教学楼正立面 | **60.0** | 16.62 | 18.32 | 30.51 | 0.6% | **0.0%** | 0.90* | 0 |
| 21:00 图书馆贴墙 | **60.2** | 16.63 | 16.78 | 19.88 | 0.0% | **0.0%** | 0.90* | 0 |

\* 日景本次抓到了 `[DRS] state scale=0.90` 连续 8 条（GPU 13.2–14.3 ms）；夜景两条在
60 fps 下无降档日志，档位按同日景与上一包同机位 0.90 记录，未另抓逐条 DRS 日志。

### 与 12:23 包对比

| 机位 | 12:23 包 | 本轮 | Δ |
|---|---:|---:|---:|
| 19:00 主路 | 58.9 | **60.3** | +1.4 |
| 21:00 正立面 | 57.3 | **60.0** | +2.7 |
| 21:00 图书馆 | 57.7 | **60.2** | +2.5 |

12:23 包之后入库了 S34–S38（女儿墙/压顶/勒脚、教室吊顶墙裙、宿舍勒脚压梁、教案本/粉笔灰、
教室壁灯等），codegeom 97→74。提升与资产批次减少方向一致，但本轮**没有在设备上重取 dc**，
不能把 1.4–2.7 fps 全部归因给资产化；热状态、环境温度与上一包也不完全相同。

### DRS 启动过程（本轮实测）

日景冷启动时 DRS 会从 0.90 短暂降到 0.70（启动期 GPU 18–27 ms），约 14 s 内回到 0.90；
稳定后 8 条 `[DRS] state` 全部 0.90、GPU 13.2–14.3 ms、帧距 16.7 ms。测量均在稳定 0.90 后开始，
没有靠降分辨率换帧。

## 4. 视觉验收

实拍：

- `reports/s19-p11shadow-final-1900-road.png`（19:04）
- `reports/s19-p11shadow-final-2100-nightface.png`（21:08）
- `reports/s19-p11shadow-final-2100-lib.png`（21:08）

判读：

- **近景投影保留**：主路机位右侧大树投在食堂外墙上的树影、路中树的落地影、灯杆与角色投影都在；
  正立面机位的路灯、树、人物阴影正常；图书馆贴墙机位以近距建筑/石桌为主，无阴影缺失感。
- **55 m 裁切**：日景 19:04 低角度阳光下，55 m 外的远景建筑/树没有投影，但该距离本身处于
  黄昏低照度与雾化远景中，画面没有出现“阴影突然断掉”的直线边界；夜景更不可辨。
- **2 splits**：近景阴影边缘可见级联分辨率差异，但没有明显接缝、漏光或阴影抖动；
  与 12:23 包同机位对比，除时间/光照略有差异外，未见新增穿帮。
- S35–S38 的教室吊顶/墙裙/壁灯不在三个验收机位的直视范围内，本轮不作为像素 A/B 证据；
  其等价性仍以各 S 报告的 AABB/审计为准。

**结论**：从画面看可以接受 2 splits / 55 m；如果要求远景建筑也有完整投影，则需退回
4 splits / 70 m，日景会回到 52.4 fps 量级。最终取舍请用户确认。

## 5. 新发现：S33 楼名匾父级移动报错

启动 logcat 有一条：

```text
E godot: ERROR: Can't add child 'NamePlaque_Teach' to 'FacadeDetailsTeach',
         already has a parent 'facade_name_plaques'.
```

`src/CampusSpike.cs` 的 S33 代码在 `plaques`（`Vis_FacadeNamePlaques` 根）上
`RemoveChild(teachPlaque)`，但 `NamePlaque_Teach` 的实际父级是 GLB 内部的
`facade_name_plaques` 子节点，`RemoveChild` 没有命中；随后 `teachDetails.AddChild` 被引擎拒绝。
因为节点保留原父级且随后写了 `GlobalTransform`，**画面位置不变**，所以三机位看不出来；
但 `FacadeDetailsTeach/NamePlaque_Teach` 的路径没有建立，S33 报告里“父级变为 FacadeDetailsTeach”
的断言与运行期不一致。修法应是 `teachPlaque.GetParent()?.RemoveChild(teachPlaque)` 后再挂接。
该文件当前有并行线 S39 未提交改动，本轮**未改**，留给 P1-2 并行线收口时一并处理。

## 6. P1-2 当前口径

- HEAD `dea6ae2`：codegeom **74**（S38 后）。
- 工作树并行线 S39 已删 `roofAntenna` 死分支，`check_no_code_geom.py` 实测
  `CHECK_NO_CODE_GEOM_PASS files=3 hits=71 baseline=71`；尚未提交，本轮未碰。
- S39 入库后 P1-2 口径应为 **71**，FINAL/NEXT 的 74 需由并行线回填。

## 7. 复现

```powershell
$env:DOTNET_ROOT='C:\Users\<user>\.dotnet9'
$env:PATH='C:\Users\<user>\.dotnet9;'+$env:PATH
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet build DormitoryNotesGodot.csproj -v q --nologo
& $godot --headless --path . --export-debug Android builds/android/DormitoryNotes-debug.apk

adb install -r builds/android/DormitoryNotes-debug.apk
adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1
# 标题页「继续」物理坐标 (1400,620)（2780×1264 横屏）
adb shell input tap 1400 620

adb shell atrace -t 15 -b 32768 gfx > reports/_dn_trace_s38_day4.txt
python tools/atrace_fps.py reports/_dn_trace_s38_day4.txt "S38 day"
```

测试档：`reports/_dn_road_day.json`（1140）、`_dn_road_day_1900.json`（1110，预热后跨 19:00）、
`_dn_save_night.json`（1260）、`_dn_save_lib_night.json`（1260）；设备同名文件在
`/data/local/tmp/`。测量后已恢复用户存档 `CurrentTime=1410`，`stay_on_while_plugged_in=0`，
应用停止。

## 8. 原始数据

- `reports/_dn_trace_s38_day3.txt`（60.3 fps，Thermal 0，最终采用）
- `reports/_dn_trace_s38_day4.txt`（60.1 fps，Thermal 1，仅作参考，不采用）
- `reports/_dn_trace_s38_nightface.txt`（60.0 fps，Thermal 0）
- `reports/_dn_trace_s38_lib.txt`（60.2 fps，Thermal 0）
- 三份 trace 各约 57 MB，未提交，留在工作树。
