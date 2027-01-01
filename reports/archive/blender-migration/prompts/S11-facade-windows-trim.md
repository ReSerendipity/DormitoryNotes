# S11 · 立面窗阵 + 装饰（先读 `PIPELINE.md`）

## 目标

把立面窗（现在 3 个 MultiMesh 批：玻璃 109 / 框 666 / 台 111）换成窗模块资产，并把压梁/腰线/壁柱/大钟/空调外机资产化；AUD-707 按新口径重写。

## 前置

S10 完成（外壳已资产化、缩放根已撤）。开工 `git pull --rebase` + 基线门禁。

## 一、造型

`art/src/teach/teach.blend` 增加：

| 文件 | 说明 | 上限 |
|---|---|---|
| `teach_window_module.glb` | 单樘窗：外框+中竖挺+内扇+窗台板+滴水线；**玻璃独立 surface** | 1.5k |
| `teach_window_module_open.glb` | 同上但内扇内倒 15°（抽样 8 樘） | 1.6k |
| `teach_trim_lintel.glb` | 门头压梁**按窗洞分段**（沿用 `ClassroomLintelSkipLocalX()` 的断点） | 2k |
| `teach_trim_belt.glb` | 腰线/檐口线脚（含滴水槽） | 3k |
| `teach_pilaster.glb` | 壁柱（柱头/柱身/柱础三段式） | 1.2k |
| `teach_clock.glb` | 立面大钟（钟面/指针/边框，指针可动单独 collection） | 1.8k |
| `teach_ac_unit.glb` | 空调外机+支架+冷凝水管 | 1.0k |

- 窗玻璃材质 `teach_glass` 单独 surface；Godot 侧替换为共享 `GeometryKit` 材质（AUD-541）。
- 线脚断面按 45° 切角 + 5 mm 倒角，不做成一根方条。

## 二、集成

1. `BuildFacadeWindows`：`Vis_WinGlassBatch/Vis_WinFrameBatch/Vis_WinSillBatch` 三个 MultiMesh 改成一个窗模块 MultiMesh（**单 mesh 单材质**才能合批；玻璃若必须透明，单独一个 MultiMesh，共 2 draw）。
2. `BuildFacadeTrim` 的教学楼分支：压梁/腰线改资产实例，保留"按洞切断"的落位逻辑（断点表不变）；其他楼的代码路径不动。
3. `BuildTeachingFacadeProps` 的壁柱/钟/设备改资产；钟的指针节点名保持，避免审计找不到。
4. **AUD-707 重写**：从"玻璃 109 / 框 666 / 台 111"改为新口径（例如"窗 111 樘（含 8 樘内倒），每樘 1 mesh 3 surface"），文案写实测值；`SceneWiringAudit.cs` 同步。
5. 出图：南立面正视、东南 45°、窗近景、夜景各一张 → `reports/`，旧图存 `reports/_before/`。
6. `reports/archive/blender-migration/S11-report.md`：口径变更前后对照、draw call、面数、门禁数字。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 保留旧的三批 MultiMesh 同时存在（会双份几何）。
- 玻璃做成不透。
- 用"跳过 AUD-707"代替改口径。
- 改教室那两跨窗的洞口尺寸与玻璃透明度（0.12）。
