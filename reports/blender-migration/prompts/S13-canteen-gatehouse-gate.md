# S13 · 食堂 + 门卫 + 校门剩余（先读 `PIPELINE.md`）

## 目标

三个小单体一起收：食堂（含售卖窗口）、门卫室、校门剩余件（门柱/坡道/门灯）。校门主模型已是 `gate_campus.glb`，只补它没覆盖的部分。

## 前置

S00 完成。先读 `BuildCanteenWindow`（1076）、`BuildGatehouse`（3480）、`BuildSchoolGate`（4124）、`BuildGateLamps`（4180）、`BuildGateApron`（4212）、`BuildGateModel`（4239，glb 挂载点）。

## 一、造型

新建 `art/src/cant/cant.blend`、`art/src/gate/gate.blend`：

| 文件 | 说明 | 上限 |
|---|---|---|
| `cant_shell.glb` | 食堂外壳（含售卖窗口洞、排烟口） | 12k |
| `cant_counter.glb` | 售卖台+保温台+玻璃挡板（挡板独立 surface） | 2k |
| `cant_table.glb` / `cant_bench.glb` | 餐桌 1.2×0.6 / 连体凳 | 1.2k / 1k |
| `gate_house.glb` | 门卫室（墙/窗/门/雨篷/岗台） | 10k |
| `gate_pillar.glb` | 校门门柱（柱头线脚+灯座，成对） | 2k |
| `gate_apron.glb` | 门前坡道+盲道+排水沟盖 | 3k |
| `gate_lamp.glb` | 门柱灯（灯罩+支架，发光面单材质） | 1k |

- 食堂玻璃挡板：透明材质，Godot 侧共享 `GeometryKit` 实例。
- 门柱线脚按 3 段式，柱头 45° 切角；坡道做 5 mm 起拱。
- 共用 `cant_trim.png`、`gate_trim.png` 各 2K + ORM。

## 二、集成

1. `BuildCanteenWindow` / `BuildGatehouse` / `BuildSchoolGate` / `BuildGateLamps` / `BuildGateApron`：视觉换 glb，**节点名保持**；`gate_campus.glb` 主模型不动。
2. 碰撞走 `PropColliders`；门卫室墙体、售卖台、门柱必须挡人。
3. `BuiltCount` 重算；`S13-report.md` 记面数/draw/门禁 + 三处旧新对比图（校门正面、门卫室内外、食堂窗口）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1（AUD-501 门卫 6 名不许变）
```

## 禁止

- 动 `gate_campus.glb` 的既有刻字/材质。
- 改门卫巡逻路径、校门锚点、语义区。
- 改食堂窗口的净宽净高（交互靠它）。
