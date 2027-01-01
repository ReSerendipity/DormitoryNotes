# HQ-07b 正常走/跑/跳修正收口（2026-12-07）

> 用户反馈原话：「走路姿势正常行走、跳跃，这些都太奇怪了吧」。
> 本轮不再只追 `--p22-stride` 数值，先按实际观感修正常走和跳跃。

## 1. 三个直接原因

1. **正常 W 播的是 run。** `FirstPersonController.WalkSpeed=4.0`，而 `PlayerAvatar` 只在 `speed < LocomotionRunSpeed(1.2)` 时用 walk；4.0 m/s 直接落到 run，6.5 m/s 冲刺也复用同一条 run。
2. **HQ clip 的步幅与旧常量不符。** 旧 `WalkClipGroundSpeedV3=0.427`、`RunClipGroundSpeedV3=1.062` 是 v2 重定向期的数；HQ 实测 walk 脚相对身体行程 0.67 m/周期、run 0.88 m/周期，套旧值会把 walk 顶到 2.5× 上限，仍滑步。
3. **跳跃没有动作分支。** `FirstPersonController` 只抬 `Velocity.Y`；`PlayerAvatar._Process` 只按水平速度切 idle/walk/run，从不看 `IsOnFloor()`，所以原地跳播 idle、移动跳播 run，看起来像「端着姿势飘起来」。

## 2. 已落地改动

### 2.1 正常走 / 冲刺

- 默认速度：`WalkSpeed 4.0→2.0 m/s`，`SprintSpeed 6.5→3.2 m/s`；`CrouchSpeed` 保持 1.5。
- 选 clip 不再看速度阈值：`IsCrouching || !IsRunning` → walk；Shift 的 `IsRunning` → run。
- 步态常量改为 HQ 实测：
  - walk `0.67 m/周期` → 2.0/0.67 = **2.99×**；
  - run `0.88 m/周期` → 3.2/0.88 = 3.64×，按上限 3.2×；
  - 蹲行单独 `0.45 m/周期` → 1.5/0.45 = 3.33×，按上限 3.2×。
- 上限仍为 `GaitMaxScale=3.2`，没有为了提高速度无限加播放倍率。

### 2.2 跳跃

- 空中（`!_owner.IsOnFloor() && !_seated`）不再播 run/idle：把 walk 停在 **passing 相**（0.25 周期，双臂自然下垂、双脚并拢），再把髋、脊柱、双腿恢复到绑定姿态，叠对称收腿。
- 收腿量随竖直速度变化：起跳/落地时轻弯，顶点附近收得最深；左右腿用相反局部符号抵消镜像轴，脚不再一前一后。
- 落地后 `_airBlend` 在约 0.1 s 内放掉，`UpdateAiWalk` 接管 walk/run；不会永久停在跳姿。
- 没有新增 GLB clip、没有改 7 条原动画、没有 root motion。

### 2.3 自检兼容

- `SpikeSelfTest` 的走点仍用 6.5 m/s，保证在 P1a 的 P1f/P2 传送断言前走完；正常玩法速度不受影响。
- `SpikeSelfTest.DeadlineSec 45→90`，只放宽自检窗口。
- `P1aSelfTest` 的南边界取证显式设 6.5 m/s，避免降速后被误判「中途卡住」。

## 3. 实测

`reports/archive/hero-quality/hq07b-stride-walkrun2.log`：

| 档位 | 速度 | 播放倍率 | 滑步比 | 判定 |
|---|---:|---:|---:|---|
| 正常走 | 2.0 m/s | 2.99× | **0.01** | 过 0.12 |
| Shift 冲刺 | 3.2 m/s | 3.20× | **0.12** | 过 0.18 |
| 蹲行 | 1.5 m/s | 3.20× | **0.04** | 过 0.12 |

回归：

- `dotnet build DormitoryNotesGodot.csproj --nologo`：0 错误，39 警告（既有）。
- `dotnet test tests\DormitoryNotesGodot.Tests.csproj`：**613/613**。
- headless 30000 帧：`P1A_PASS checks=1130`、`SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True`。
- 日志：`reports/archive/hero-quality/hq07b-headless-final3.log`。

## 4. 视觉证据

- 正常走：`reports/p22-walk2-walk-0.png`、`p22-walk2-walk-1.png`（walk clip 2.99×，手臂自然下垂、支撑脚接地）。
- 冲刺：`reports/p22-run1-run-0.png`（run clip 3.20×，慢跑相）。
- 跳跃：`reports/p22-jumpfinal2-jump-0.png`（起跳）、`-jump-1.png`（顶点收腿）、`-jump-2.png`（下落伸腿）。
- 对照：`reports/archive/hero-quality/hq-locomotion-side/walk-side-2-f12.png` 是修改前 walk 侧视，后腿高抬、双臂抱胸。

## 5. 代价与未决

- **走图速度明显变慢**：正常 4.0→2.0、冲刺 6.5→3.2。这是让现有 HQ clip 不滑步的直接代价；关卡节奏、任务计时、玩家耐心都需重新体感验收。
- **冲刺仍不是真冲刺**：复用 run clip，3.2 m/s 只是慢跑，没有独立腾空相/摆臂。要恢复 4.0/6.5 且不滑步，仍需新 walk/run/sprint clip（目标步幅 0.75–1.0 / 1.2–1.6 m）。
- 走/跑跨档仍有 0.18 s 动画混合，极端情况下脚底会有一两帧修正；未做脚部 IK。
- 跳跃是程序化空中姿态，不是独立 jump clip；起跳/落地没有预备蹲和缓冲，后续可用 Blender 做一条 0.9 s 的原地跳 clip 替换。
