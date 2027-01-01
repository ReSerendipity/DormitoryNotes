# S03 · 教室·门/窗/吊灯（先读 `PIPELINE.md`）

## 目标

教室 kit 第三批：教室门（扇+套+把手）、教室窗（框/扇/玻璃）、两盏吊灯。**只出资产，不集成**。

## 前置

S00 完成；在 S01/S02 的 `art/src/cls/cls.blend` 里继续加 collection。

## 尺寸口径

读 `src/World/ClassroomPilot.cs` 常量：门 `ClassroomDoorWidth=1.0`、`ClassroomDoorHeight=2.1`、墙厚 0.2；窗世界 2.375×2.0、局部 1.9×1.6、窗台 y=2.0。**按世界尺寸建**，局部缩放已在代码侧。

## 资产清单

| 文件 | 说明 | 上限 |
|---|---|---|
| `cls_door_leaf.glb` | 门扇：0.98×2.08×0.045，木纹+双嵌板+执手孔；pivot 在**铰链边**（-X 边中点，底面），供 90° 开合 | 1.2k |
| `cls_door_frame.glb` | 门套三面+门槛压条 | 0.6k |
| `cls_window.glb` | 单樘：外框+中竖挺+内扇+窗台板；玻璃单独 mesh `glass` | 1.5k |
| `cls_lamp_pendant.glb` | 吊灯：吊杆+灯罩+匀光板（发光面单材质） | 2.0k |

- 玻璃：单独材质 `cls_glass`，导出为独立 surface；Godot 侧由 `GeometryKit.Solid("ClassroomClearGlass", (0.86,0.93,0.95,0.12))` 共享实例替换（AUD-541 要求共享，不许逐实例克隆），Transparency=Alpha、Roughness=0.03、CullMode=Disabled——**这条写进 S03 报告，S04 照做**。
- 门把手、合页用独立倒角件，不做贴图假细节。
- 吊灯灯罩内壁双面（`CullMode=Disabled` 的材质变体）。
- 灯罩/匀光板区域在 atlas 里单独分区，便于后续换色。

## 交付

- 4 个 glb + colliders（门扇单盒、窗按框整体盒、灯单盒）。
- 预览图（含门 0°/90° 两个姿态）→ `reports/archive/blender-migration/previews/S03/`。
- `S03-report.md`：含玻璃材质参数与"Godot 侧替换方案"。

## 验收

`check_glb.py` 全 PASS；门扇 pivot 断言（checker 加一条：pivot 在 -X 边）；窗玻璃 surface 名 `glass` 存在。

## 禁止

- 改场景、改 C#。
- 把玻璃做成不透材质。
- 在资产里放 Light 节点（灯光仍由代码建）。
