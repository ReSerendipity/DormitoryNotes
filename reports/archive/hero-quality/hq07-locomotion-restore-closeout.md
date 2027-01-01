# HQ-07 动画恢复收口（2026-12-07）

> 范围：只修 `ai_hero_v4_hq.glb` 的动作导出与 Godot 导入，不改几何、不重做姿态类 clip、不消耗 Cowork 积分。  
> 结论：**7 条 clip 已从 REST 静止姿态恢复，逐帧与原始 v4 骨骼动画一致；蹲行滑步比已降到 0.04，但 walk / run 仍为 0.45 / 0.66，未达到 0.12 / 0.18，HQ-07 未收口。**  
> 后续（2026-12-07）：正常走/跳已在 `hq07b-locomotion-walk-jump-closeout.md` 修正；走速下调到 2.0/3.2 后 walk/run/crouch 为 0.01/0.12/0.04，本报告的 4.0/6.5 数值是下调前基线。

## 1. 现象

`--p22-shot --p22-stride` 首轮基线：

| 项 | walk 4.0 m/s | run 6.5 m/s | crouch 1.5 m/s |
|---|---:|---:|---:|
| ratio | 0.88 | 0.92 | 0.81 |
| strideL / strideR | 0.20 / 0.20 | 0.20 / 0.20 | 0.20 / 0.20 |

脚踝行程都卡在探针下限，角色在走但脚几乎不迈步。截图 `reports/p22-hq07b2-gait-walk-1.png` 能看出身体前移、腿部没有交替相。

## 2. 根因

`art/tools/build_hero_v4_hq_frontfix.py` 为了在前片修复时按 rest pose 取几何，设置了：

```python
arm.data.pose_position = "REST"
```

导出前没有切回 `"POSE"`。Blender 的 `export_animation_mode='ACTIONS'` 会按当前 pose position 烘 action，于是 7 条 clip 全部被烘成静止帧：

- HQ `walk`：`Left_Foot` / `Right_Foot` 行程 0
- HQ `run`：同上，0
- 原始 v4 `walk`：0.3682 / 0.3989 m（X 轴）
- 原始 v4 `run`：0.4967 / 0.5062 m（X 轴）

不是 Godot 导入丢动画，也不是 `PlayerAvatar` 没切 clip；`.scn` 里确实有 7 条动画，只是数据是静止的。

## 3. 修复

在导出前复位，并强制刷新依赖图：

```python
arm.data.pose_position = "POSE"
bpy.context.view_layer.update()
```

重导后：

| 项 | 结果 |
|---|---|
| `ai_hero_v4_hq.glb` | 5,261,028 B |
| SHA-256 | `A09E273BA74AD6CCB0E5DADF4367DD7E88653E1434BABBEBF7B795C3D11E2751` |
| Godot `.scn` | 3,003,278 B，2026-12-07 10:09:28 |
| `.scn` SHA-256 | `6FA6FDD124B2286EBFE37F10AA4558C7902393BCCFD1694E12BCA2900AA7F325` |
| 备份 | `ai_hero_v4_hq_frontfix.glb` 已同步为同哈希修复版；旧 4,917,608 B 的 REST 版不再保留为回退基线 |

Godot 必须强制重导入，否则运行时会继续用旧 `.scn`：

```powershell
& "<godot_console>" --headless --path . --import
```

## 4. 验证

### 4.1 Blender 侧：7 条 clip 与原始 v4 逐帧一致

`art/tools/compare_hq_animations.py` 对 HQ 与 `ai_hero_v4_all.glb` 的 67 骨 × 7 clip 逐帧对比：

| clip | 帧数 | 最大平移差 | 最大旋转差 | 最大差骨骼 |
|---|---:|---:|---:|---|
| crouch_idle | 30 | 0.00008057 m | 0.00207160 rad | Right_ThumbProximal |
| idle | 36 | 0.00000114 m | 0.00169146 rad | Left_Eye |
| look_back | 38 | 0.00000182 m | 0.00138107 rad | Head |
| run | 13 | 0.00033121 m | 0.00276214 rad | Left_PinkyDistalEnd |
| sit | 38 | 0.00000158 m | 0.00138107 rad | Right_ThumbDistalEnd |
| sit_bench | 38 | 0.00002132 m | 0.00154408 rad | Left_LowerArm |
| walk | 24 | 0.00004567 m | 0.00218366 rad | Left_PinkyDistalEnd |

总计最大平移差 **0.00033 m**、最大旋转差 **0.00276 rad**（约 0.16°），属于浮点/导入误差。7 条动作没有被前片修复改坏。

脚踝行程也与 v4 完全一致：walk 0.3682 / 0.3989，run 0.4967 / 0.5062。

### 4.2 Godot 侧：动画确实在跑，walk/run 仍超标

`--p22-shot --p22-stride --p22-tag=hq07crouch2`（蹲行修正后的最终一轮）：

| 项 | walk | run | crouch |
|---|---:|---:|---:|
| bodySpeed | 3.99 | 6.49 | 1.50 |
| strideL / strideR | 0.87 / 0.88 | 0.89 / 0.88 | 0.38 / 0.52 |
| ground | 2.18 | 2.21 | 1.43 |
| slip | 1.81 | 4.28 | 0.07 |
| **ratio** | **0.45** | **0.66** | **0.04** |
| scale | 2.50 | 2.50 | 3.20 |

对比修复前 0.88 / 0.92 / 0.81，步态已从“几乎静止”回到正常动画。蹲行已过 0.12；walk / run 仍未达到 0.12 / 0.18。

截图 `reports/p22-hq07pose2-gait-walk-1.png`、`-walk-2.png`、`reports/p22-hq07crouch2-gait-crouch.png` 已确认角色在迈步/蹲行，不是 T-pose/停帧。

### 4.3 性能回归（Medium，60 帧预热 + 8 段交替）

同一次 `--p22-perf` 采样：

| 指标 | 结果 |
|---|---:|
| frame_ms | 18.66 ms（约 53.6 fps） |
| draw calls | 1,303 |
| primitives | 1,883,018 |
| VRAM（整场景） | 1,730 MB |
| 光溢出残差 | +0.46 ms（on − off，噪声级） |

Medium 53.6 fps ≥ 35 fps 可玩线；这是单轮 Medium，不是 Low/Medium/High 两轮轮换的最终性能结论。

顺带修复：`P22GateShot.IsRequested()` 原来只认 `--p22-shot`，单独跑 `--p22-perf` 时节点不挂载，进程会停在 `SPIKE_BUILT` 后空转。现已把 `--p22-perf` / `--p22-crowdperf` 纳入门控。

### 4.4 蹲行倍率修正

原代码的蹲行分支写在 `speed < LocomotionRunSpeed` 里面，但 `LocomotionRunSpeed=1.2`，蹲行速度 1.5 永远进不去；实际一直用 **run clip 1.41×**，所以蹲行 ratio 0.43。

修正：

```csharp
if (_owner.IsCrouching || speed < LocomotionRunSpeed)
{
    clip = _clipWalk;
    target = _owner.IsCrouching
        ? Mathf.Clamp(speed / WalkClipGroundSpeedV3, 1f, GaitMaxScale)
        : Mathf.Clamp(speed / WalkClipGroundSpeedV3, WalkPlayMin, WalkPlayMax);
}
```

蹲行固定走 walk clip，按 `1.5 / 0.427` 反解后封顶 `GaitMaxScale=3.2`；实测 ratio **0.04**，已低于 0.12。截图 `reports/p22-hq07crouch2-gait-crouch.png` 确认仍是蹲姿，不是站起快走。

## 5. 为什么 walk/run 仍不达标

现有 v4 walk/run 的步幅太短：

- walk clip 地速约 0.427 m/s；4.0 m/s 需要约 9.4×，`WalkPlayMax=2.5`、`GaitMaxScale=3.2` 都封顶，硬追会变成“快放走路”。
- run clip 地速约 1.062 m/s；6.5 m/s 需要约 6.1×，同样超出上限。
- `--p22-stride` 的 stride 在 4.0/6.5 m/s 下已顶到 0.9 m 采样上限，ratio 主要由“地速覆盖不足”决定，不是 Godot 丢帧。

仓库里的 `ai_hero_v4_sprint.fbx` / `ai_hero_v4_sprint_hymotion.fbx` 已在 2026-11-30 证伪：前者是 UniMate 产物，髋部 root motion 0.517 m、步幅不足且网格前襟翻起；后者重定向后步幅仅 0.228 m、脚底离地 0.15 m、手臂摆动丢失。**不能拿它们补 sprint。**

## 6. 下一步（仍为零积分）

按工单 HQ-07 原口径执行，不再靠倍率硬追：

1. 取 Mixamo 或 Blender 制作的 walk（步幅 0.75–1.0 m）、run（1.2–1.6 m）、sprint（带腾空相）各一条。
2. 重定向到 67 骨 v4 骨架；保留 `idle / crouch_idle / look_back / sit / sit_bench` 不动。
3. 重新量 clip 地速，更新 `PlayerAvatar.cs` 的 `WalkClipGroundSpeedV3` / `RunClipGroundSpeedV3`，不要沿用 0.427 / 1.062。
4. 开脚部 IK/grounding，跑 `--p22-shot --p22-stride` A/B，直到 4.0 m/s ≤0.12、6.5 m/s ≤0.18；蹲行 0.04 已过线，回退时保留。
5. `sprint` 单独接 `_clipSprint`，不要继续用 run 兼作冲刺。

## 7. 门禁

| 项 | 结果 |
|---|---|
| `dotnet build` | 0 错误、38 既有警告 |
| `dotnet test` | 613/613 通过 |
| headless 30000 帧 | `SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True`；`P1A_PASS checks=1130`（`hq07-crouch-headless-30000.log`） |
| `--p22-perf` Medium | 18.66 ms / 1,303 dc / 1.88M prim / 1,730 MB；53.6 fps |
| 蹲行 `--p22-stride` | ratio 0.04，scale 3.20，已过 0.12 |
| 近景/走姿截图 | 已输出，角色在迈步 |
| HQ-12 付费闸门 | 未触发；Cowork 积分仍为 0 |

## 8. 证据

- `reports/archive/hero-quality/hq07-blender-gait.log`：修复前 HQ 脚踝行程 0
- `reports/archive/hero-quality/hq07-blender-gait-posefix.log`：修复后与 v4 一致
- `reports/archive/hero-quality/hq07-blender-allclips-posefix.log`：7 条 clip 全量脚踝行程
- `reports/archive/hero-quality/hq07-anim-compare.log`：67 骨 × 7 clip 逐帧对比
- `reports/archive/hero-quality/hq07-posefix-build.log`：重导日志（`POSE_POSITION POSE`、5,261,028 B）
- `reports/archive/hero-quality/hq07-reimport.log`：Godot 强制重导入
- `reports/archive/hero-quality/hq07-stride-posefix2.log`：恢复动画后的第一轮步态 0.45 / 0.67 / 0.43
- `reports/archive/hero-quality/hq07-stride-crouchscale2.log`：蹲行修正后的最终步态 0.45 / 0.66 / 0.04
- `reports/p22-hq07crouch2-gait-crouch.png`：蹲行 3.2× 实拍
- `reports/archive/hero-quality/hq07-posefix-perf-medium.log`：Medium 性能采样
- `reports/archive/hero-quality/hq07-perf-alone.log`：`--p22-perf` 单参数门控验证
- `reports/p22-hq07pose2-gait-walk-1.png`、`-walk-2.png`、`-crouch.png`：走/蹲实拍
- `reports/archive/hero-quality/hq07-posefix-build-verify.log`、`hq07-posefix-test.log`、`hq07-posefix-headless-30000.log`：第一轮回归
- `reports/archive/hero-quality/hq07-crouch-headless-30000.log`：蹲行修正后的 P1A/SPIKE 回归
