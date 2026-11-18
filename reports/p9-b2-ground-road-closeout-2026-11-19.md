# P9-B2 收口：草地/主路世界空间材质（2026-11-19）

> 性质：P9-B 第二批。零新增外部资产（B2 只写 shader + 运行时噪声图）；
> 不改玩法数值/碰撞/路宽/排期；判据按销账制重定，逐条留 before/after。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §6；
> 上一批 [P9-B1 外墙/路面天气化](p9-b1-materials-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 草地材质 | 程序化 T_Grass 改为世界空间 shader：大尺度干草斑块（45m 周期噪声） | `src/Shaders/GroundGrass.gdshader` |
| 路缘踩踏带 | 主路两侧 3~7.5m 内渐变的泥土磨损，边界用噪声打碎 | 同上 |
| 主路材质 | CC0 Asphalt009 改为世界空间 shader：28m 深浅补丁、1m 路缘磨白、最外 16cm 磨穿骨料带、±1.05m 轮迹抛光带 | `src/Shaders/GroundAsphalt.gdshader` |
| 大尺度噪声 | 128² 运行时 ImageTexture（R 低频/G 中频/B 细纹，周期可平铺），零外部资产 | `src/GroundNoiseTexture.cs` |
| 程序化贴图 | 11 张 512² 表面贴图补 mipmap（改善远距平铺、供噪声采样），尺寸/像素不变 | `src/SurfaceTextures.cs` |
| 材质构建 | `GeometryKit.GroundGrass/GroundAsphalt` 共享缓存 + 贴图绑定表 | `src/GeometryKit.cs` |
| 场景接线 | `Ground` / `MainRoad` 换 shader；Slab/Pillar 参数放宽为 `Material`（碰撞与 BuiltCount 不变） | `src/CampusSpike.cs` |
| 判据 | AUD-401/402/552 销账重定；新增 AUD-715（地面 shader + 噪声图绑定） | `src/Audit/SceneWiringAudit.cs` |
| 取证 | `--p9-shot` 新增 V6 路缘近景（13:00，主路东缘） | `src/P9VisualScreenshot.cs` |

## 2. 判据销账（before / after）

### AUD-401（程序化 11 张贴图）

- **before**：11/11 必须在 `SolidCache` 的 `StandardMaterial3D` 上满足
  `AlbedoTexture == 对应贴图`、`Uv1Scale > 0`，且该材质被 Campus 网格使用。
- **after**：原 `StandardMaterial3D` 路线逐字保留；另承认 `ShaderMaterial` 路线，
  条件是①绑定表中 `Texture` 与调色板贴图为同一实例；②`GetShaderParameter("albedo_tex")`
  运行期真值指向该贴图；③shader 源码声明 `repeat_enable`；④`detail_scale > 0`；
  ⑤该 ShaderMaterial 被 Campus 网格使用。
- **销账原因**：草地改世界空间 shader 后 `StandardMaterial3D` 不再被使用；新路线对
  「挂的是哪张图、是否真采样、是否真被用」的约束不少于旧路线。

### AUD-402（6 张 CC0 贴图）

- **before**：磁盘在盘/哈希/尺寸 + `def.MaterialName` 的 `StandardMaterial3D`
  指向该贴图 + 该材质被网格使用。
- **after**：在盘/哈希/尺寸不变；材质指向与使用检查改为「标准材质 **或** shader
  绑定」二选一，shader 路线同样要求 uniform 真值 + `repeat_enable` + `detail_scale>0`
  + 被网格使用。
- **销账原因**：主路改 shader 后 `MainRoad` 标准材质不再被使用；`Asphalt009` 仍必须
  真的被主路采样，不能只留一份空材质。

### AUD-552（CC0 材质账）

- **before**：`StandardMaterial3D` 必须指向导入贴图、`TextureRepeat == true`、
  normal/ORM 槽为空、是共享缓存实例。
- **after**：原四项逐字保留；另承认 ShaderMaterial 路线——绑定图与 uniform 一致、
  shader 声明 `repeat_enable`、`detail_scale > 0`、是共享缓存实例（着色器只声明
  albedo，无 normal/ORM 槽可挂）。
- **销账原因**：主路换 shader 后若仍只判标准材质，会退化成「建了不用也算过」；
  新路线把同一组约束钉在 shader 材质上。

### AUD-715（新增）

草地 `Ground` 与主路 `MainRoad` 必须是 `ShaderCache` 共享 `ShaderMaterial`，
`albedo_tex` 指向对应贴图，`macro_noise` 指向 `GroundNoiseTexture.Get()`。
只增不减：审计 checks 200 → 201。

## 3. 基线读数（2026-11-19 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     570/570 通过
godot --path . -- --p9-shot                            6 张（新增 V6）
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073（磁盘有自动档分支；无自动档时 1072）
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=201 na=1 failures=0 groups=48/48
```

## 4. 性能

同一场景、同一起点、同一画质（`--print-fps --quit-after 600 -- --fps-probe`，
跳过自动降档），Intel Arc 核显 1920×1080：

| 方案 | 平均 FPS | 区间 |
|---|---|---|
| B2 前（StandardMaterial3D 平铺） | 40.0 | 38–41 |
| ALU 噪声 shader（2 层 value noise） | **28.1** | 26–32 |
| 最终：运行时噪声图 + 贴图采样（2 次/材质） | **40.7** | 38–43 |

- ALU 版本实测掉 12 fps，已放弃，不留在代码里；最终版相对 B2 前在噪声范围内
  （+0.7 fps，属测量抖动），没有用性能换观感。
- 只多做 1~2 次纹理采样；没有新增光源、没有新增 draw call（地面/路面仍是单 Mesh）。

### 4.1 全局高档读数（诚实记录）

- 出生点正常 GUI 启动（无 `--` 参数）连续两次：
  `[P9] auto quality=Medium average=39.3fps (<45)`、`average=40.2fps (<45)`。
- 即：C2/C3 加入树/设备后，默认高档已低于 45，P9-7 按设计自动降中档。
- B2 本身性能中性（同场景 40.0 → 40.7），**不是本批引入的回归**；47.2 fps 是 C2/C3
  前的旧读数，已在本批文档中标注过期。要把默认高档拉回 45+，需另开性能批
  （SSIL/体积雾参数或树/设备合批），不得静默放宽判据。

## 5. 实拍对照

- `p9-v3-teaching-1200.png`：草坪出现跨 10~40m 的深浅/冷暖斑块，不再是整片单色；
  近景仍保留 2.5m 细节纹理。
- `p9-v2-main-road-0710.png`：沥青出现大尺度补丁与细颗粒起伏；轮迹带仅在路中
  两条微暗，不形成车道线。
- `p9-v6-road-edge-1300.png`（新增固定机位）：主路东缘 1m 渐变磨白 + 最外 16cm
  磨穿骨料亮带清楚可见；路外草地有踩踏造成的暗色带。
- `p9-v1-south-gate-0540.png`：05:40 低照度下色差收敛，不出现夜间荧光斑。

## 6. 设计口径

1. **世界空间、非 UV**：草地/路面都按世界 XZ 采样，贴图周期分别约 2.9m / 3m；
   大尺度变化由独立 128² 噪声图驱动，避免在 1080p 逐像素跑 ALU 噪声。
2. **零新增资产**：噪声图运行期生成；CC0 仍只读复用 `Asphalt009`；程序化
   T_Grass 仍是原 512² 生成器，只补 mipmap。
3. **不改玩法**：Slab/Pillar 仍各建 1 Mesh + 1 碰撞；路宽、走向、碰撞体尺寸、
   BuiltCount=1864 全部不变。
4. **共享材质**：两个 shader 材质进 `ShaderCache`，AUD-541 的静态几何共享口径不变。
5. **判据只增不减**：AUD-401/402/552 三条重定均保留原路线全部条件；新增 AUD-715。
6. **可复现取证**：V6 只加机位，不改 V1–V5；截图仍走 `--p9-shot`，不读玩家设置。

## 7. 已知项

1. 路面没有 normal/ORM 贴图，轮迹/裂缝只靠 albedo 与粗糙度，近看仍偏平；
   若后续引入 CC0 法线（D16 新资产批）再单独立项。
2. 路缘磨白是 shader 颜色带，不是几何路缘石；贴地视角能看到「亮边」，但没有厚度。
3. 草地踩踏带只在主路 z∈[-87, 2] 两侧生效；操场/停车坪周边仍是均匀草地，
   如需按区域扩展，把 `road_z_min/max` 改成区域表即可（本批不做）。
4. 草地/路面分别只采样 2 张纹理，极近距离（<0.5m）仍能看到 2.9m 周期的重复；
   常规第一人称视距下不可见。
