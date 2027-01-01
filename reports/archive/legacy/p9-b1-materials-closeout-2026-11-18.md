# P9-B1 首收口：程序化外墙 + 路面天气化（2026-11-18）

> 性质：P9-B 第一批（M4 切片）落地记录。零新增外部资产；共享材质/判据只增不减。
> 上游拍板：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §0.0；A 批见
> [P9-A1/A2 首收口](p9-a1a2-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 外墙程序化材质 | 世界空间 fbm：细颗粒、底部潮渍、竖向雨痕；三栋楼只差基色/潮渍高度 | `src/Shaders/BuildingWall.gdshader` |
| 共享材质通道 | `GeometryKit.ShaderCache` + `BuildingWall()`；`IsSharedMaterial` 同步认 ShaderCache（AUD-541 口径不变） | `src/GeometryKit.cs` |
| 楼体接线 | 教学/食堂/宿舍三壳从 `Solid` 换共享 `ShaderMaterial`；双面走 shader 的 `cull_disabled` | `src/CampusSpike.cs` |
| 路面天气化 | 主路 3 块沥青修补 + 2 个井盖（`Vis_` 前缀，无碰撞，不改路宽/贴图） | `src/CampusSpike.cs` |
| 判据 | AUD-706：三栋楼壳必须挂共享 ShaderMaterial | `src/Audit/SceneWiringAudit.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1065
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=192 na=1 failures=0 groups=48/48
```

## 3. 实拍对照

固定机位同 A 批（`--p9-shot`）：

- `p9-v2-main-road-0710.png`：教学楼/食堂外墙可见竖向雨痕与底部压暗，不再是纯色平涂；
  灯头白瓷 + 深色灯帽 + 灯臂，近景不再出现蓝白大理石。
- `p9-v3-teaching-1200.png`：近距离外墙的潮渍/雨痕最明显，门口内侧同材质连续；
  路面修补块可见但不抢眼。

## 4. 试过但撤回的写法

| 尝试 | 结果 | 处理 |
|---|---|---|
| 低粗糙"镜面"积水圆盘（roughness 0.05） | 无 SSR 时整块反射天空，读作一块亮蓝圆斑 | 撤回 |
| 深色湿斑（roughness 0.42） | 在正午读作黑洞 | 撤回 |
| 大面积积水（半径 1.45m×2.0） | 横跨路面，像贴纸 | 撤回 |

结论：Godot 这批没有屏幕空间反射/平面反射，单靠 StandardMaterial3D 的镜面做不出可信水洼；
水洼要么等 P9-C 加反射探针/平面反射，要么改成带噪声 alpha 的贴花。本批不做。

## 5. 已知项

1. 草地仍是单张大贴图（`Ground` 48×68 平铺），近看重复；P9-B 后续可加世界空间草色扰动。
2. 主路仍是 Asphalt009 平铺 + 修补块，缺少路缘磨损/轮胎痕；需要贴花或 shader 才能再进一步。
3. 窗框/门洞/雨棚仍是纯色几何，P9-C 处理。
4. 三栋楼的 ShaderMaterial 不参与 `SolidCache` 的 `StandardMaterial3D` 查询，
   AUD-552（CC0 材质账）不涉及；AUD-541 已扩到 ShaderCache，未放宽合批口径。
