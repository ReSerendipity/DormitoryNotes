# P9-B3 收口：金属磨损 + 路面标线（2026-11-19）

> 性质：P9-B 第三批。零新增外部资产；只动材质与纯视觉标线，不改玩法/碰撞/路宽。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §7.3；
> 上一批 [P9-B2 草地/主路](p9-b2-ground-road-closeout-2026-11-19.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 金属磨损 shader | 世界空间噪声驱动底部锈渍 + 竖向雨痕；可选采样 IronPaint 或纯色底 | `src/Shaders/MetalWear.gdshader` |
| 路灯 | 21 根灯杆 + 21 条灯臂改共享 `LampMetal`（IronPaint 走 shader 采样） | `src/CampusSpike.cs`、`src/GeometryKit.cs` |
| 长椅 | 6 张 × 4 件铁架（腿/扶手）改共享 `BenchMetalWear`（深铁灰底 + 锈迹） | 同上 |
| 路面标线 | 南门内斑马线 6 道（0.45×0.7m，净距 0.5m）+ 停止线 1 条（5.2×0.18m） | `src/CampusSpike.cs` |
| 判据 | AUD-716（金属 shader 挂载/共享/贴图绑定）、AUD-717（标线数量/贴地/零碰撞） | `src/Audit/SceneWiringAudit.cs` |

- IronPaint 的 AUD-401 挂载沿用 B2 的 ShaderMaterial 路线：uniform 真指向贴图、
  `repeat_enable`、`detail_scale>0`、材质被网格使用；不需要再次重定判据。
- 标线只贴在主路顶面 y=0.067，零碰撞、不计入 BuiltCount；白色漆面走共享
  `Glossy("Vis_RoadPaint")`（AUD-541 口径）。

## 2. 判据增量

- **AUD-716**：`Lamp_00_Post`/`Lamp_00_Arm` 与 `Bench_0/LegL` 必须挂共享
  `ShaderMaterial`；路灯材质 `albedo_tex` 指向 IronPaint、`wear_noise` 指向运行时
  噪声图；逐件核对灯杆 21/21、灯臂 21/21、长椅铁架 24/24 用的是同一实例。
- **AUD-717**：斑马线 6 道 + 停止线 1 条；首道尺寸 0.45×0.70m、停止线 5.2m 宽、
  y>0.064、z=-6/-4.55；共享白漆材质、子树碰撞体 0。
- 审计 checks 201 → 203；既有断言未改。

## 3. 基线读数（2026-11-19 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     570/570 通过
godot --path . -- --p9-shot                            6 张
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073（磁盘有自动档分支；无自动档时 1072）
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=203 na=1 failures=0 groups=48/48
```

## 4. 性能

同一 `--print-fps --quit-after 600 -- --fps-probe` 起点：

| 批次 | 平均 FPS | 区间 |
|---|---|---|
| B2 收口 | 40.7 | 38–43 |
| B3 收口 | 39.9 | 37–42 |

- 差异在测量抖动内；金属材质替换不增加 draw call，标线新增 7 个薄盒。
- 出生点高档仍低于 45，P9-7 自动降中档的既有问题不变（详见 B2 报告 §4.1）。

## 5. 实拍对照

- `p9-v1-south-gate-0540.png`：南门内斑马线 6 道 + 停止线清楚可见，05:40 低照度下
  白漆不发光、不闪烁；与既有井盖/修补块不重叠。
- `p9-v2-main-road-0710.png`：近景灯杆底部出现褐锈渐变与竖向雨痕，杆顶仍是深灰漆面；
  灯臂与灯头不串色。
- `p9-v6-road-edge-1300.png`：长椅铁架腿/扶手与路缘同框，锈迹在 0.4m 高度内收敛，
  没有把整张椅子染黄。

## 6. 设计口径

1. **材质共享**：两个金属材质都进 `ShaderCache`，AUD-541 的静态几何共享口径不变；
   IronPaint 只有路灯使用，改 shader 后仍满足 AUD-401 的实际使用要求。
2. **不新增资产**：锈迹用 B2 的 128² 运行时噪声图；标线是纯色盒，无贴图、无碰撞。
3. **不改玩法**：灯杆碰撞、灯头/灯光、长椅坐面碰撞、路宽/走向全部未动；
   BuiltCount 仍为 1864。
4. **标线是网格不是 Decal**：Godot 侧未启 Decal 系统，7 个 0.008m 薄盒在 1080p 下
   成本可忽略；后续若引入 Decal 可整体替换，判据按 AUD-717 的语义保留。
5. **建筑名牌/门牌沿用既有 Label3D**：本批不重做字号/描边，避免动 P1a 的文案与
   朝向断言；路牌/横幅留后续批次。

## 7. 已知项

1. 金属磨损只有 albedo/roughness/metallic，没有法线或边缘倒角；近看仍是“颜色锈”，
   不是几何剥落。
2. 锈迹高度按世界 y 计算，长椅放在坡地时底部锈带会随地面高度变化；当前校园全平，
   未做地形适配。
3. 斑马线只做南门一处；宿舍/食堂路口没有标线，避免在无路口语义的位置造假。
4. 标线白漆在正午强光下可能偏亮；V3 未包含标线，如需微调只改
   `Vis_RoadPaint` 一处颜色。
