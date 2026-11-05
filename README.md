# Dormitory Notes · Godot 迁移仓

> 治理规范：[ReSerendipity/.github/governance](https://github.com/ReSerendipity/.github/tree/main/governance)

《住校手记》Godot 引擎迁移线。立项依据与长线计划见 Unity 仓 `docs/GodotMigration-Plan.md`（拍板结果 §8：P0 先行 / 全量后冻结 Unity 线 / 不要求旧档兼容 / 独立仓库）。
- docs 索引：[agent-contract.md](docs/agent-contract.md) · [scene-wiring-audit.md](docs/scene-wiring-audit.md)。

## 当前阶段：P0 spike（2026-11-01 拍板开工）

**P0 目标**：验证唯一结构性赌注——"校园 100% 程序化构建在 Godot 运行时成立"。验收口径：第一人称能从南门走到宿舍楼走一圈。

**P0 范围（spike 级，非还原级）**：

- `src/GeometryKit.cs` —— Unity 仓同名基元的 Godot 移植（Solid 纯色盒/柱，`GeometryKit.Solid(name,color)` 按名复用语义保留）
- `src/CampusSpike.cs` —— 简化校园布局（南门→主干道→教学楼→宿舍楼），坐标为 spike 自定，**不**对应 Unity 场景真实坐标
- `src/FirstPersonController.cs` —— CharacterBody3D 第一人称（WASD/鼠标/跳跃），手感候选 P1b 正式校准
- headless 自检 —— 程序化建校 + 脚本化走点 + 退出码判定，`godot --headless` 可跑

**依赖（本机 per-user，不入库）**：

- .NET SDK（dotnet-install 脚本装在 `~/.dotnet`）
- Godot .NET 版（mono zip 解压在 `TODO/tools/godot-<版本>/`，版本锁定后回写计划 §3）

## 运行

```
# 构建（Godot 驱动 MSBuild，保证 GodotSharp 路径解析正确）
godot --headless --path . --import
godot --headless --path . --build-solutions

# headless 自检（判定口径：必须看到 SPIKE_PASS 且 waypoints=5/5 才算通过；
# 退出码 0 不足以判定——配额被引擎掐断时退出码同样是 0）
# P1a 起自检还含 P1A_PASS（Core 纯逻辑断言：EventBus/TimeRules），同样必须出现
godot --headless --path . --quit-after 30000
# 配额依据：自检 DeadlineSec=45s，实测 headless 物理 ~235fps，30000 帧 ≈ 128s ≈ 2.8×deadline；
# 配额必须大于 deadline 对应帧数，保证退出由自检自决（PASS=0 / FAIL=1）而非引擎掐断

# Play（GUI）
godot --path .
```

## 纪律

- 只搬语义不改设计（计划 §2 非目标 3）；命名/注释沿用 Unity 仓 `docs/Conventions.md`
- 每收口 = headless 自检绿 + 用户 Play 对照；不做静默取舍，改动回写 Unity 仓计划 §10
