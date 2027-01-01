# B0–B6 收口后最终效果实拍（本地取证）

> 日期：2026-12-24 ｜ 运行：Godot 4.7.2 mono（Vulkan / Forward+ / Medium），真实 `Main.tscn` 运行栈
> 状态：`reports/archive/blender-migration/final-tour/` 为本地 gitignored 取证，未 commit / 未 push

- 入口：临时 `devtools/FinalTourShot.cs`（`--final-tour-shot`），跑完已删除并还原 `devtools/DevToolsEntry.cs`、已重编译。
- 输出：17 张 1564×1021 PNG（真实 viewport 截图）+ `contact-sheet.jpg` 总览 + `index.html` 浏览器画廊。
- 取景时隐藏玩家可视子树与 UI，相机为独立自由机位；15:00 两张鸟瞰仅拍照瞬间临时关雾，拍完还原。
- 时钟：09:00 → 13:00 → 15:00 → 18:00 → 21:30 单调推进；`--audit` / `check_no_code_geom` / `audit_code_geometry --check` / `check_local_paths` 在清理后复跑通过（1 / 8 / 2665），无残留 Godot 进程。

| 文件 | 场景 | 时刻 | 机位 |
|---|---|---|---|
| `01-gate-campus-0900.png` | 校内看南门与主楼 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 |
| `02-gate-pylon-0900.png` | 南门名碑近景（B4d） | 09:00 | `(4.8,1.65,7)` yaw −11.3° pitch 0.11 |
| `03-outer-gate-apron-0900.png` | 外侧校门/地坪（B4e/B5b） | 09:00 | `(0,1.65,41)` yaw 180° pitch 0.07 |
| `04-canteen-breakfast-0900.png` | 食堂西立面/早餐窗口（B2/B3b） | 09:00 | `(3,1.65,-33)` yaw −50° pitch 0.07 |
| `05-canteen-roof-0900.png` | 食堂屋面/压顶（B2/B6） | 09:00 | `(18,10,-30)` → `(18,4.2,-45)` |
| `06-teaching-facade-0900.png` | 一号教学楼南立面（B1/B2） | 09:00 | `(-14,2.3,-34)` yaw 0° pitch 0.12 |
| `07-playground-track-0900.png` | 操场跑道/草皮（B4a） | 09:00 | `(-18,1.65,-31.5)` yaw 122° pitch 0.02 |
| `08-classroom-cup-0900.png` | 教室样板间水杯/黑板（B5c） | 09:00 | `(-20.5,1.35,-63.2)` yaw 45° pitch −0.12 |
| `09-plaza-terrazzo-1300.png` | 宿舍前广场三层水磨石（B4b） | 13:00 | `(28,2.0,-63.5)` → `(16,2.2,-71)` |
| `10-lake-wide-1300.png` | 湖面全景（B4c） | 13:00 | `(-14,1.65,-84)` yaw −24° pitch 0.08 |
| `11-lake-bank-1300.png` | 湖岸/汀步石/芦苇（B4c） | 13:00 | `(-18.7,1.65,-89.3)` yaw −50° pitch −0.12 |
| `12-aerial-campus-1500.png` | 校园斜鸟瞰（关雾） | 15:00 | `(42,36,8)` yaw 47° pitch −0.60 |
| `13-aerial-ring-1500.png` | 全校南侧高空俯瞰（关雾，B5a） | 15:00 | `(0,50,72)` → `(0,0,-28)` |
| `14-dusk-handoff-1800.png` | 黄昏窗光换批（B6） | 18:00 | `(-2,1.7,9)` → `(-14,5.5,-54)` |
| `15-mainblock-night-2130.png` | 主楼南立面夜景（B6） | 21:30 | `(-8,2.2,-25)` → `(-14,7,-54)` |
| `16-dorm-night-2130.png` | 宿舍立面夜景（B6/B5d） | 21:30 | `(17,2,-68)` → `(17,6.4,-79)` |
| `17-gate-night-2130.png` | 南门夜景（B4d/B6） | 21:30 | `(0,1.65,13)` yaw 0° pitch 0.03 |

- 视觉观察：全部迁移件以 Blender 真模 GLB 正常显示，无缺件/跌回原点/悬浮；B4c 湖面平面圆 UV、B4d 名碑包络、B4e 铺地浅凹与 UV、B5a 杂草/碎石原型缩放、B6 亮窗/黄昏换批/屋面压顶在引擎内观感正常；夜间发光面与白天材质档位保持原样。
