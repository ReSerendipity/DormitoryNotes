# P9-C1 首收口：立面开窗（2026-11-18）

> 性质：P9-C 第一批（M6 切片）落地记录。零新增外部资产；装饰件零碰撞；
> 判据只增不减（AUD-707/708）。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §0.0；B 批见
> [P9-B1 首收口](p9-b1-materials-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 教学楼开窗 | 南面 4 开间 × 2 层 + 东西山墙各 3 × 2 = 20 樘 | `src/CampusSpike.cs` |
| 食堂开窗 | 南面 3 开间 × 1 层 + 东西山墙各 2 = 7 樘 | 同上 |
| 宿舍楼开窗 | 南面 4 开间 × 2 层 + 东西山墙各 3 × 2 = 20 樘 | 同上 |
| 单樘构造 | 深色玻璃 + 四边金属框 + 中梃 + 挑出窗台（7 件，共享材质） | 同上 |
| 批处理 | 47 樘 × 7 件按材质合成 3 个 MultiMesh（glass 47 / frame 235 / sill 47），3 个 draw call | 同上 |
| 窗光对齐 | 4 片 `WGlowT/D` 缩到 1.45×1.30/1.25，贴到对应窗洞内，不再盖两樘 | 同上 |
| 判据 | AUD-707：MultiMesh 实例数 47/235/47；AUD-708：`Vis_Win` 零碰撞 | `src/Audit/SceneWiringAudit.cs` |
| 机位 | V5 退到广场边（z=-68），能看整面窗墙 | `src/P9VisualScreenshot.cs` |
| 性能兜底 | `VisualQualityAutoTuner`：正常 GUI 启动测 3s 平均，<45 fps 自动降中档 | `src/World/VisualQualityAutoTuner.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --headless --path . --quit-after 30000
  SPIKE_BUILT nodes=1864
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1065
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=194 na=1 failures=0 groups=48/48
```

性能（1920×1080，`--print-fps`）：

- 高档起测窗口 2.5–5.5s 平均 **47.2 fps（≥45，保持高档）**；长时间采样受窗口
  焦点/加载抖动影响，均值在 44–48 之间波动。
- 中档实测平均 54.4（SSIL/体积雾关闭、阴影距离 55m）。
- 因此保留「默认高档 + 低于 45 自动降中档」的 P9-7 口径；本机这次起测没有触发降档。
- 阴影距离从默认 100m 收到 70（高）/55（中）/35（低），体积雾长度 64→40。

## 3. 实拍对照

- `p9-v2-main-road-0710.png`：教学楼南立面 8 窗 + 东山墙 3 窗、食堂南面 3 窗；
  白天玻璃为深蓝灰，窗台挑出 0.16m，立面不再是整片奶油色。
- `p9-v5-dorm-2300.png`：宿舍楼 2F 两扇亮窗与窗框对齐（此前是 2.4×1.4 的大光板），
  1F 窗户保持熄灭；门厅暖光、路灯灯池与星空同框。
- `p9-v3-teaching-1200.png`：近景可见窗框/中梃/窗台的层次，外墙雨痕与窗台阴影连续。

## 4. 设计口径

1. **纯视觉、零碰撞**：47 樘窗全部挂在楼壳外侧，不参与碰撞；玩家不会撞到窗台。
2. **命名隔离**：全部 `Vis_Win*` 前缀，不进入 `Parapet_`/`WGlow`/`Lamp` 等既有审计前缀。
3. **共享材质 + 批处理**：玻璃 `Vis_WindowGlass`、框 `Vis_WindowFrame`、台
   `Vis_WindowSill` 各一份；47 樘窗只产生 3 个 MultiMeshInstance3D。
   首版 19 樘 × 7 个 MeshInstance 实测把帧率从 ~51 拉到 ~37.5，改批处理后回到 ~44–48。
4. **语义不变**：窗只是立面表现，不新增室内、不改门洞/通行/任务点；`built` 仍按
   语义建筑单元计 1864（装饰件不计入）。
5. **窗光对齐**：夜间亮窗仍由既有 4 片 `WGlow` 承担（P1f 断言的可见性/开关不变），
   只改尺寸与高度，不改昼夜切换逻辑。
6. **自动降档**：只在正常 GUI 启动（无 `--` 用户参数）运行；审计/自检/截图始终按
   静态高档跑，保证判据可复现。

## 5. 已知项

1. 窗框/窗台未做碰撞与清洗度差异；P9-C2 可加雨水痕/锈迹材质变体。
2. 玻璃是纯色低粗糙面，无室内视差/窗帘；近看仍偏"贴片"。
3. 食堂只有 1 层窗，二层以上是屋面；若后续加层再补。
4. 自动降档后要重启才回到高档（设置持久化与画质选项归 P9-D）。
