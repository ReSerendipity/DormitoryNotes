# S09 · 教学楼外壳 A（先读 `PIPELINE.md`）

## 目标

教学楼外壳**视觉**资产化：外墙、楼板边梁、屋面、雨篷、勒脚。**本会话只出资产 + 独立预览，不接场景**（集成在 S10）。

## 前置

S00 完成。先把尺寸抄准——读 `src/CampusSpike.cs`：
- `BuildingWithDoor`（约 5434 行）：教学楼调用参数、`hallPartitionFromX = -16.8`、`frontOpenings` 两洞；
- `AddFrontWallSpan`（约 6178 行）、`BuildFacadeWindows`（约 4596 行）的窗阵坐标；
- `_teachingScaleRoot` 的 1.25×（**资产按真实尺寸建，导出后缩放根要撤，这是 S10 的事**）。

## 尺寸口径

局部坐标：x ∈ [−26, −2]、z ∈ [−66, −54]、y ∈ [0, 16.2]，5 层（层高 3.24），墙厚 0.2。
南立面窗阵：`teachSouthX = {-24.6,-22,-19.4,-16.8,-14,-11.4,-8.6,-6,-3.4}` × 五层，窗洞按 `BuildFacadeWindows` 的实际洞口尺寸开（先量再建，别猜）。

## 资产清单

| 文件 | 说明 | 上限 |
|---|---|---|
| `teach_shell_south.glb` | 南立面墙（含 45 个窗洞 + 教室两跨大洞 + 门洞） | 18k |
| `teach_shell_east/west/north.glb` | 其余三面墙（含各自窗洞/空调洞） | 各 8k |
| `teach_slab_edges.glb` | 五层楼板边梁 + 女儿墙压顶 + 屋面 | 6k |
| `teach_canopy.glb` | 入口雨篷 + 台阶侧墙 + 勒脚 | 4k |

- 窗洞边缘做 15 mm 倒角 + 窗台泛水斜面（这次"简陋"的主要来源之一）。
- 墙面分格缝：≤1 cm 内凹，间距按 3 m 模数；不靠贴图。
- 材质：外墙涂料（roughness 0.85）、水泥檐口（0.9）、金属压顶（metallic 0.7/rough 0.35）；共用 `assets/art/textures/teach/teach_trim.png`（2K）。
- **禁止在资产里建窗框/玻璃/装饰线**（S11 负责）。

## 交付

- `art/src/teach/teach.blend` + `art/tools/export_teach.py`。
- 上述 glb + colliders（外壳不参与碰撞，colliders 只为 S10 对账，可空数组）。
- 预览：南立面正交、东南 45°、仰视各一张 → `reports/archive/blender-migration/previews/S09/`。
- `S09-report.md`：窗洞坐标表（资产 vs 代码，逐洞 ±5 mm）、面数、贴图分区。

## 验收

`check_glb.py` 全 PASS；窗洞坐标表零偏差；资产包围盒与 x/y/z 范围一致（±1 cm）。

## 禁止

- 改 `CampusSpike.cs`、改场景（S10 集成）。
- 资产里带 1.25× 缩放（按真实尺寸建）。
- 建窗、门扇、装饰线、钟（S11）。
