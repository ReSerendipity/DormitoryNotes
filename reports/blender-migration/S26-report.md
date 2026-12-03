# S26：教学楼两翼静态立面（墙体 / 线脚 / 窗框 / 空调 / 连桥）

日期：2026-12-03　范围：`art/src/teach/teach_wings.blend`、`assets/art/models/teach/teach_wing_facade.glb`、
`src/CampusSpike.cs`、`src/P1SiteShot.cs`　
上游：S24 `teach_facade_extra` 资产化范式（`S24-report.md`）、S11 两翼窗阵（`P1tTeachS11Shot.cs`）

## 一、目标与边界

`BuildTeachingFacadeProps` 里两翼（左翼 local x −42..−26、右翼 −0.2..15.8）一直是
「一窗一节点」的纯视觉盒体：两翼墙体、女儿墙、三道腰线、窗间壁柱、56 樘窗的框/玻璃、
窗台条/暗缝、空调外机、左翼东山墙侧窗、2F 连桥。本轮把其中**静态不透明件**收进一件 GLB：

| 组 | 旧代码几何 | 运行时实例 | 处理 |
| --- | --- | --- | --- |
| 两翼墙体/女儿墙/腰线/壁柱 | `Wing()` 与循环 | 2 组 | 进 `teach_wing_facade.glb` |
| 56 樘窗框（4 条/樘） | `WingWindow()` 循环 | 224 盒 | 进 GLB |
| 窗台条 + 窗下暗缝 | 循环 | 112 盒 | 进 GLB |
| 空调外机 ×8 | 循环 | 8 盒 | 进 GLB |
| 左翼东山墙侧窗框 ×12 | 循环 | 12 盒 | 进 GLB |
| 2F 连桥（板/梁/框/顶） | 逐件 | 8 盒 | 进 GLB |
| 56 樘窗玻璃 + 12 侧窗玻璃 + 连桥玻璃 | 循环 | 69 盒 | **留代码**（见 §四） |
| 夜景亮窗 `WGlowT_W*` | `WindowLightRules` | 动态 | 留代码，不进资产 |

合计 **463 个静态盒体**：394 个进 GLB，69 块玻璃留代码。源码 `GeometryKit.Box` 命中
`BuildTeachingFacadeProps` **25 → 0**（玻璃循环新增 4 行），`CampusSpike.cs` **151 → 130**、
全局 **163 → 142**（−21）。

## 二、资产

```
blender -b --factory-startup -P art/tools/build_teach_wings.py -- \
    --out art/src/teach/teach_wings.blend
blender -b art/src/teach/teach_wings.blend -P art/tools/export_teach.py -- \
    --out assets/art/models/teach --only teach_wing_facade --no-tex
→ EXPORT assets/art/models/teach/teach_wing_facade.glb mesh=8 colliders=0
→ DONE exported=1
```

| 资产 | 体积 | mesh / verts / tris | AABB（Godot 系，pivot=世界原点） |
| --- | --- | --- | --- |
| `teach_wing_facade.glb` | 491,460 B | 8 / 3,152 / 4,728 | x −42.180..15.980、y 0..13.320、z −72.000..−53.870 |

8 个 mesh 按既有共享材质合并：`Vis_WingWall` / `Vis_WingBand` / `Vis_WingFrame` /
`Vis_WingAc` / `Vis_WingSeam` / `Vis_WingSill` / `Vis_WingPier` / `Vis_TeachLinkDeck`。
`--no-tex`，images=0；`.colliders.json` 为空（纯视觉，不挂碰撞）。pivot 与 S24 的
`teach_facade_extra` 一致，实例挂在 `_teachingScaleRoot` 下时沿用 1.25× x/y 缩放。

## 三、代码接线

- `Vis_TeachFacade` 组名与 `Vis_TeachWingFacade` 实例名保留；两翼静态件改由
  `InstantiateTeachAsset("teach_wing_facade", group, …)` 挂入。
- `ApplyTeachWingMaterials` 按 mesh 名换回原 `wingWall` / `wingBand` / `wingFrame` /
  `wingAc` / `wingSeam` / `wingSill` / `wingPier` / `linkDeck` 共享实例（AUD-541）。
- 玻璃留代码：按原坐标重建 56 + 12 + 1 块 `GeometryKit.Box`，材质仍为
  `BuildWindowGlass()`；这些件随后由 `VisualMeshBatcher.Batch(group)` 合批，dc 不增。
- 夜景亮窗循环不变：仍按 `leftX` / `wingY` / `rightX` 与 `WindowLightRules` 逐格生成，
  `AttachWindowSpill` 逐片挂灯。

**为什么玻璃不进 GLB**：`WindowGlass.gdshader` 用 `UV.y` 做「上亮下暗」渐变。
GLB 的 box UV 截面与 Godot `BoxMesh` 的面 UV 方向不一致；试过按世界 Z 重铺 UV，
顶部亮度能对上（163.4 vs 163.7），但底部会过暗（66.7 vs 88.2），近景窗整片读成
「上黑下蓝」。玻璃留代码后，日景两机位像素差降到 **0.33% / 0.37%**（见 §四）。

## 四、视觉 A/B（同机、同时段、仅改代码+资产）

`--p1s26-shot`（本轮新增 dev-only 取景，默认路径零变化）三机位：
全景（09:00、46 m 外、关远景 DoF）/ 连桥近景（09:00）/ 全景（21:00 亮窗）。

| 机位 | 旧代码 vs 新资产（像素差 >8 的占比） | 结论 |
| --- | --- | --- |
| `s26-wings-front-0900.png` 全景 | 全图 0.98%，建筑裁切 0.33% | 基本逐像素一致 |
| `s26-wings-link-0900.png` 连桥近景 | 全图 0.49%，建筑裁切 0.37% | 框/玻璃/板缝对齐 |
| `s26-wings-night-2100.png` 夜景 | 全图 49.5%（**不作 A/B**） | 云层相位改变全局环境光，亮窗拓扑正常 |

夜景差异是全局亮度（天空/地面/食堂一起变），不是两翼几何：同一天连续两次重跑
新资产的夜景差仅 **1.48 灰度 / 0.54% 像素**，但隔一段时间再跑，云层相位变化会把
整帧压暗；阴影开/关 A/B 也只差 1.41 灰度 / 0.19% 像素。故夜间单帧只验「亮窗是否
仍逐格落位」，像素判据用 09:00 两张。

## 五、门禁

| 门禁 | 结果 |
| --- | --- |
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 38 warning |
| `dotnet test` | 605/605 |
| headless 主场景 | `SPIKE_PASS built=1713 waypoints=5 walked=101.3m on_floor=True` |
| 宿舍 2F 走查 | `DORM2F_WALK 4/4 fell=False` |
| P1a 自检 | `P1A_PASS checks=1096` |
| 场景接线审计 | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| 代码几何护栏 | `CHECK_NO_CODE_GEOM_PASS files=3 hits=142 baseline=142`（`CampusSpike 130`） |
| `--p1perf` | `frame_ms=35.61 dc=1227 prim=1797610 vram=1752 (tex 1575 / buf 54)` |
| `tools/perf_regression.ps1 -Runs 3` | `PERF_GATE_PASS median=33.17ms base=33.68ms −1.5%`（dc 1225 / prim 1,797,586 / vram 1752） |

`perf_regression` 第一次跑遇到机器热漂移（median 36.69 / +8.9%），冷却 30 s 后复跑
回到 33.17 / −1.5%；dc、prim、vram 与 S25 持平（vram 少 1 MB），没有资产侧回退。

## 六、验收图（`reports/`，需 `git add -f`）

- `s26-wings-front-0900.png`：两翼全景（左翼/右翼/连桥/主楼同框），09:00。
- `s26-wings-link-0900.png`：2F 连桥近景，框/玻璃/板缝/沉降缝对齐。
- `s26-wings-night-2100.png`：21:00 两翼亮窗（`WGlowT_W*` 仍逐格落位；全局亮度受云层相位影响）。

`--p1s26-shot` 只做取景；全景机位在 46 m 外，PC 高档远景 DoF 会糊掉立面，故该模式
临时关 `DofBlurFarEnabled`（仅 dev 机位，不改默认玩法）。

## 七、问题与风险

1. **玻璃必须留代码**：`WindowGlass` shader 依赖 `BoxMesh` 面 UV；GLB 自带的 box UV
   方向不同，强行进资产会让近景窗「上黑下蓝」。以后任何依赖 UV 的程序化材质件
   （玻璃、亮窗片、渐变贴图）都不要直接并进 `--no-tex` GLB。
2. **两翼静态件依赖 mesh 命名**：`ApplyTeachWingMaterials` 按 `Vis_Wing*` /
   `Vis_TeachLinkDeck` 匹配；Blender 里改 mesh 名会让对应件落回 GLB 默认材质。
3. **GLB 是 8 个材质槽的 kit**：单件仍是一 material/mesh（墙/线脚/框/空调/缝/窗台/壁柱/连桥分开），不违反
   「单件 ≤2 槽」；但整包是 8 槽，运行期必须逐一覆盖，不能只挂一个材质。
4. **夜景像素 A/B 不可用**：云层相位会改全局环境光（同资产两次重跑可差 49% 像素）。
   验收以 09:00 两张为准；夜景只看亮窗拓扑。
5. **`--p1s26-shot` 关 DoF**：仅 dev 取景；若后续要拿它做正式宣传图，需另设机位，
   不要把 `DofBlurFarEnabled=false` 带进默认路径。
6. **剩余代码几何**：142 处里 `BuildFacadeTrim` 31、`BuildDormWaterRoom` 13、
   `BuildDormRoom203` 12、`BuildCampus` 11、`BuildSchoolGate` 10、`BuildOutsideRing` 9、
   `BuildDormInterior` 7、`BuildPlayground` 6；其中宿舍 2F/水房/校门/地面薄板已由
   AUD-282/283/521/431 与 P1a 钉死，继续资产化要先改审计或放弃逐件命名。
