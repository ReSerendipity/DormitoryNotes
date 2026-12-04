# S42：删除校门 10 处程序化盒体 fallback

日期：2026-12-04
基线：HEAD `b615509`（S41 与包状态文档后，工作树干净）
提交：本批提交（哈希见提交后回填）

## 1. 目标与边界

用户明确同意删除 `BuildSchoolGate` 的 10 处程序化校门 fallback。P22 的
`assets/art/gate_campus.glb` 已是校门唯一视觉（花岗岩柱/梁/柱帽/柱础/牌匾/刻字/折叠门），
这 10 个 `GeometryKit.Box` 只作为 `gate_campus.glb` 缺失时的兜底，正常运行时全部被隐藏。

| 原代码 | 源码调用 | 运行时盒 | 处理 |
|---|---:|---:|---|
| `GatePillarLeft/Right` | 2 | 2 | 删除 |
| `GatePillarLeft_Collider` / `GateBeam_Collider` | 2 | 2 | 删除（原本也只是 MeshInstance，不产生碰撞） |
| `GateBeam` | 1 | 1 | 删除 |
| `GatePillarCap_L/R` | 2 | 2 | 删除 |
| `GatePillarBase_L/R` | 2 | 2 | 删除 |
| `GatePlaque` | 1 | 1 | 删除 |

边界：

- `SchoolSign` 不再作为可见校名，只保留为 `AUD-620d` 的不可见 `Label3D` 文本标记；
  GLB 内已有实体刻字。这样不改审计判据。
- `BuildGateModel` 的隐藏列表随节点删除一并移除；不再有“GLB 加载后隐藏 9 个节点”的步骤。
- 不改 `gate_campus.glb`、不碰校门门灯/门外地坪。
- 本批是**用户明确同意的 fallback 删除**，不是把审计钉死件资产化。

## 2. 代码变化

`BuildSchoolGate` 从“10 个盒 + 1 个 Label”缩成“1 个不可见 Label + 三个资产调用”：

```csharp
var sign = new Label3D
{
    Name = "SchoolSign",
    Text = "实验中学",
    ...
    Visible = false, // 审计标记；可见校名由 gate_campus.glb 的刻字承担
};
parent.AddChild(sign);
BuiltCount += 1;

BuildGateModel(parent);
BuildGateApron(parent);
BuildGateLamps(parent);
```

`BuiltCount` 原为源仓阶段计件 15，本批按实际保留节点计 1；`SPIKE_PASS`
从 `built=1713` 变为 **`built=1699`**。少 14 不是 14 个节点被删：原 15 是
源仓阶段计件，和 10 个盒 + 1 个 Label 并非逐节点对应；本批以实际保留的
`SchoolSign` 计 1。

## 3. 等价证据

新截图：`reports/s42-gate-front-0900.png`（`--p1site-shot` 的 G1 机位，
1920×1080，`dc=74`）。门柱、横梁、柱帽、柱础、牌匾、刻字、折叠门均在位；
未见缺件或悬浮的 `SchoolSign`。

**无逐像素 A/B**：旧对照 `reports/s13-gate-front-0900.png` 是 12-01 的旧包，
云层/日照与本次不同，像素差不代表几何差异；本批只删正常路径下 `Visible=false`
的节点，等价性以代码路径和截图判读为准。

## 4. 门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | **0 error** |
| xUnit | **605/605** |
| `SPIKE_PASS` | `built=1699 waypoints=5 walked=101.3m on_floor=True` |
| `DORM2F_WALK` | **4/4** |
| `P1A_PASS` | **checks=1102** |
| `SCENE_AUDIT_PASS` | **checks=219 na=1 failures=0 groups=48/48** |
| `CHECK_NO_CODE_GEOM` | **hits=57 baseline=57，2 个文件** |

## 5. 计数与基线

- `CampusSpike.cs`：**66 → 56** 处源码调用；校门 10 处归零。
- 全局：**67 → 57**（`CampusSpike 56 + PlayerAvatar 1`）。
- `art/tools/code_geom_baseline.json` 同步改为 `56/1 = 57`。
- `SPIKE_PASS built` 1713 → 1699；其余走点、位置、P1A/audit 计数不变。

## 6. 风险

- `gate_campus.glb` 缺失时不再有程序化校门兜底，校门视觉会整体消失；这是用户明确
  同意的取舍。`GateModelP22` 的 `GD.Load` 失败仍会打 warning。
- `SchoolSign` 现在始终不可见；若未来要恢复可见校名，需要把它改成由 GLB 刻字以外的
  独立标识，或重新引入可见 fallback。
- 校门 10 个旧节点名（`GatePillar*`、`GateBeam*`、`GatePlaque`）不再存在；当前审计/
   P1a 没有按这些名字取件。
- 本批未重出 Android 包、未做真机复测；等设备重新连接后按 S41 包流程安装复测。
