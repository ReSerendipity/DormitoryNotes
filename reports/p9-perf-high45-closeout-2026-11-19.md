# P9-PERF 收口：高档 ≥45 fps（2026-11-19）

> 性质：P9 性能批，单独立项、单独提交。目标是让**正常 GUI 启动的默认高档**
> 重新回到 ≥45 fps（P9-7 自动降档阈值），不是靠放宽判据。
> 上游：[P9 进度总账](p9-progress-2026-11-18.md) §3/§6；[P9-E 收口](p9-e-cc0-nature-closeout-2026-11-19.md)。

## 1. 结论

| 配置 | 高档 probe 均值 | 正常启动 auto 读数 | 结果 |
|---|---:|---|---|
| 改动前：SSAO+SSIL、体积雾 40、原生 1.0 | 40.4 / 40.9 | 39.3 / 40.2（历史） | 降中档 |
| 仅关 SSIL，其余不变 | 46.0 / 46.1 | 46.6 / **44.1 / 44.4** | 不稳定，2/3 降档 |
| 仅关体积雾，SSIL 保留 | 42.2 / 43.8 | — | 不够 |
| SSIL 关 + 体积雾 30 + 原生 1.0 | 46.4 / 47.6 | — | 仍无余量 |
| 高档阴影 62m（试） | 45.8 / 46.5 | — | 无增益，已回退 70m |
| SSIL 开 + 体积雾 40 + FSR1 0.9 | 49.1 | 43.0 / 43.4 / 45.0 | 仍不稳定 |
| **最终：SSIL 关 + 体积雾 40 + FSR1 0.9** | **55.4** | **49.7 / 49.0 / 51.1；复跑 55.0 / 48.1** | **5/5 保持高档** |

采用两项改动：

1. **高档关闭 SSIL**（SSAO 保留）——单项 +5.4 fps，是最大头。
2. **3D 内部缩放 0.9 + FSR1**（MSAA 2× 保留）——再 +9 fps 左右，同时给中/低档留余量。

体积雾 40m、4 splits/70m、MSAA 2×、高度雾/空气透视全部保留；阴影距离试过
62m 无收益，已回退，不做无意义削减。

## 2. 改动清单

| 项 | 文件 | 说明 |
|---|---|---|
| SSIL 高档关闭 | `src/World/VisualQualitySettings.cs` | `SsilEnabled => false`；SSIL 参数保留，换硬件可复查 |
| 3D 缩放 0.9 + FSR1 | `project.godot` | `rendering/scaling_3d/scale=0.9`、`mode=1` |
| 自动降档文案 | `src/World/VisualQualityAutoTuner.cs` | 中档不再声称“关 SSIL”（高档本来就关），改为“体积雾关闭、阴影 55m” |
| 判据 AUD-704 | `src/Audit/SceneWiringAudit.cs` | 销账：由“必须开 SSIL”改为“SSAO 开、SSIL 关” |
| 判据 AUD-720 | 同上 | 新增：3D 缩放必须 0.9 + FSR1 |

## 3. 判据销账

### AUD-704（重定）

- **before**：`postEnv.SsaoEnabled && postEnv.SsilEnabled`，即默认高档必须开 SSIL。
- **after**：`postEnv.SsaoEnabled && !postEnv.SsilEnabled`，即默认高档 SSAO 开、
  SSIL 关；同时 AUD-705 继续要求体积雾/高度雾/空气透视开启。
- **原因**：SSIL 在本机 1920×1080 核显上实测占约 5.4 fps（40.4→46.0），
  是高档低于 45 的主因。保留 SSAO 的接触阴影语义，去掉 SSIL 的间接光补能。

### AUD-720（新增）

`rendering/scaling_3d/scale == 0.9` 且 `rendering/scaling_3d/mode == 1`（FSR1）。
负向注入：把 scale 改回 1.0 后实测 `AUD-720` 判红（205 通过 + 1 失败，
退出码 1），恢复 0.9 后 206/206 全绿。

审计 checks 205 → 206；AUD-701~719 其余条目未改。

## 4. 基线读数（2026-11-19 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     570/570 通过
godot --path . --quit-after 500（正常 GUI，无用户参数，跑 auto tuner）
  [P9] quality=High average=55.0fps (>=45)
  [P9] quality=High average=48.1fps (>=45)
godot --path . -- --p9-shot                            6 张
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073（磁盘有自动档分支；无自动档时 1072）
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=206 na=1 failures=0 groups=48/48
```

## 5. 档位复测（1920×1080，Intel Arc 核显）

| 档位 | 改动前 | 改动后 |
|---|---:|---:|
| 高（默认） | 40.4–40.9（auto 39.3/40.2） | **55.4 probe / 48.1–55.0 auto** |
| 中 | 54.4（旧读数） | **120（vsync 上限，≥60）** |
| 低 | 63.6（旧读数） | **120（vsync 上限，≥45）** |

- 中/低档固定跑满 120Hz 显示器上限，未继续压测实际上限。
- 高档 auto 的最低观测值 48.1，距 45 阈值有 3.1 fps 余量；仍保留 P9-7 降档兜底。

## 6. 实拍与观感

- `p9-v1-south-gate-0540.png`：05:40 的体积雾/灯头光晕保留；FSR1 0.9 下
  门洞边缘、路面颗粒没有明显锯齿或糊化。
- `p9-v2-main-road-0710.png`：教学楼窗框、灯杆、CC0 树皮纹理仍可辨；
  与 P9-E 的原生 1.0 截图相比只有轻微软化，未出现 FSR 典型振铃。
- `p9-v4-lake-1740.png`：湖岸曲线与远景楼体边缘干净，黄昏暖色未被 SSIL
  关闭影响（SSIL 主要贡献间接光补能，白天户外差异很小）。
- HUD 是 Canvas 层，不受 3D 缩放影响；`--p1e-shot` 的 UI 清晰度不变。

## 7. 设计口径

1. **先关最贵的、再动分辨率**：SSIL 单项 +5.4 fps 且户外差异小；FSR1 0.9
   再补足余量。没有先砍 MSAA/阴影这类一眼可见的项。
2. **不静默放宽**：AUD-704 是显式重定，写清 before/after；AUD-720 把
   分辨率档钉住，后续改回 1.0 会直接判红。
3. **不砍玩法/几何**：没有删树、删设备、缩短可视距离；`built=1864` 不变。
4. **保留降档兜底**：auto tuner 仍按 45 fps/3s 窗口工作；本批只是让默认档
   在目标硬件上不再触发降档。

## 8. 已知项

1. **SSIL 全局关闭**（含未来更高档位）；参数仍在，换 GPU 后可单独立项复查。
2. **0.9 是全局 3D 缩放**：中/低档同样享受；UI 不受影响。若后续要“高档原生
   1.0 + 其他项省回来”，需重新测量并更新 AUD-720。
3. **FSR1 不是 FSR2**：项目未启 TAA/运动矢量，FSR2 依赖不成立；FSR1 在静态
   截图上只有轻微软化。
4. **测量硬件单一**：以上是本机 Intel Arc 核显 + 1920×1080；其他 GPU 的
   auto 读数可能不同，P9-7 兜底仍会按实际帧率降档。
5. **中/低档 120 是 vsync 上限**，不代表真实上限；若要更高帧率需关 vsync 另测。
