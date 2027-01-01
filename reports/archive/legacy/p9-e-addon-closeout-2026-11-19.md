# P9-E 追加收口：树皮法线 / Pine / 岩石 / 花草（2026-11-19）

> 性质：P9-E 的可选追加批。仍只从自家 Unity 源仓只读复制已入库的 CC0 文件；
> 不改玩法数值、排期、走点或事件触发；判据只增不减。
> 前置：[P9-E 收口](p9-e-cc0-nature-closeout-2026-11-19.md)；
> 清单与哈希：[docs/cc0-nature.md](../../../docs/cc0-nature.md)。

## 1. 落地范围

| 类别 | 内容 | 实例 | 位置 / 分布 | 碰撞 |
|---|---|---:|---|---|
| Pine | `Pine_1.fbx` | 3 | (-38,-100)、(36,-112)、(42,-64) | 树干圆柱 ×3 |
| 岩石 | `PathRocks_Diffuse.png` + 程序化低模球 | 24 | 8 组 ×3，主路两侧与湖西南岸 | 无 |
| 花草 | `Flowers.png` 图集（3 变体） | 36 | 主路草带 18、湖岸南弧 12、图书馆南草坪 6 | 无 |
| 草丛 | `Grass.png` 色带 + 程序化 7 叶草簇 | 110 | 主路两侧 84、湖岸 26 | 无 |

- 全部落在 `Cc0_NatureDetail` 组，子组 `Cc0_Pines` / `Cc0_Rocks` / `Cc0_Flowers` / `Cc0_Grass`，
  继续用 `Cc0_` 前缀与既有 `Vis_`/`Lamp_`/`Tree_` 审计前缀隔离。
- 岩石/花草/草丛在源包里**没有可直接复制的网格**，只有贴图；本批用程序化低模/卡片承载
  同一批 CC0 贴图，不下载、不改造源文件。Pine 是源包已有 FBX，按原样复制。
- 主路 `|x|≤3`、路灯基座 `x≈±4.33`、树干与 5 段走点连线均避开；新增件零玩法碰撞。
- `BuiltCount` 仍为 1864：自然追加件全部按装饰件计，不并入语义建筑单元。

## 2. 新增资产（8 个文件）

| 文件 | 字节 | SHA256 | 用途 |
| --- | ---: | --- | --- |
| `Pine_1.fbx` | 225,404 | `F1E352910CB4F7BE686212A5F1D6441861202D237575F7DF4852B24CF1CAE7EB` | 松树（3 实例） |
| `Bark_NormalTree_Normal.png` | 4,384,496 | `852F6155404B8C39E100E41E26970E02A6A5C81B482D3726618DAB28E3AD03A2` | 阔叶/Pine 树皮法线 |
| `Bark_TwistedTree_Normal.png` | 5,728,199 | `692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3` | 曲干树皮法线 |
| `Bark_DeadTree_Normal.png` | 5,728,199 | `692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3` | 枯树皮法线（与曲干同字节） |
| `Leaf_Pine_C.png` | 70,055 | `86F7FF7A214F5424DE48D269568F36A15485E61C80677E426C7BE9F45181EEF9` | Pine 针叶（带 α） |
| `PathRocks_Diffuse.png` | 811,732 | `85A04ABB2C136FEE53B376DAF3B7D7F96FDF3966DE0258DFF6FE2B24DA792B23` | 路缘/湖岸碎石 |
| `Flowers.png` | 444,609 | `5C531F2329C241C625AAFD6CB769DE29F33B480EF2A16491C2489F3C68E62A6A` | 5 朵花卉图集 |
| `Grass.png` | 33,605 | `5D69048193B246A73C996B892607FB36C75D0C60AFCB2DAB8AA12DE3C0B2D9BD` | 草叶色带 |

复制后逐份「字节数 + SHA256」与源仓一致；Godot `--import` 只生成 `.import`，不回写源文件。
新增 8 个文件后，AUD-718 硬边界从 10 个文件扩到 **18 个文件**（5 FBX + 12 PNG + 许可）。

## 3. D16 六项核对

| 项 | 结果 |
|---|---|
| 许可 | `LICENSE-quaternius.txt` 原文 CC0 1.0，作者 Quaternius；本批未新增许可文件 |
| SHA256 | 18 个文件逐份固定；AUD-718 对 17 个资产复核 `.import`，任一字节漂移即判红 |
| 尺寸 | Pine 原始 AABB 高 7.32m / 3947 三角面；法线 2048²；花卉 1008×981；草 512²；碎石 1024² |
| 导入 | Pine 走 `importer="scene"`；PNG 走 `importer="texture"` + `mipmaps/generate=true`；3 张法线额外要求 `compress/normal_map=1` |
| 材质 | Pine 树干/针叶、岩石走 `GeometryKit.Cc0Nature` 的 `SolidCache` 共享材质；花草/草丛走 `ShaderCache` 的 `FoliageKey` 共享 `ShaderMaterial` |
| 实际使用 | Pine 3 实例 + 碎石 24 + 花 36 + 草 110，由 AUD-721/722 逐组核对，不是只建材质不用 |

- 树皮法线使用 VRAM 压缩（`compress/mode=2`，normal map 标志打开），避免 3 张 2048²
  法线把显存再抬 ~63 MB；albedo 仍沿用上一批的 lossless 设置。
- 花卉贴图透明底为橙色 `RGB(255,96,37)`；`FoliageKey` 在 α 裁切之外再加颜色键，
  防止 mipmap 把背景色混成半透明色块；草叶直接取左侧 4 条色带，白底不被采样。

## 4. 判据

### AUD-718（扩容，磁盘硬边界）

`expected` 从 10 项扩到 18 项；`importOk` 从 9 扩到 17；新增法线 `.import` 的
`compress/normal_map=1` 检查。既有 10 项哈希与许可原文断言未改。

### AUD-719（不动）

`Cc0_Nature` 主体仍恰好 7 个根实例（树 5 / 灌木 2）、共享材质、AlphaScissor、
贴地 ±5cm、树干碰撞 5。追加件放在独立组，不污染这条既有断言。

### AUD-721（新增，Pine）

`Cc0_Pines` 下 3 棵：每棵 2 个 surface、材质均为共享 `StandardMaterial3D`、
树干面有 `NormalTexture`、针叶面 `AlphaScissor`、世界 AABB 底部贴地 ±5cm、
树干碰撞 3。

### AUD-722（新增，地面细节）

`Cc0_Rocks` 24 个实例且贴图为 `PathRocks_Diffuse.png`；`Cc0_Grass` 110 个实例、
材质为共享 `ShaderMaterial` 且 `albedo_tex` 指向 `Grass.png`；`Cc0_Flowers` 3 批
共 36 个实例、每批 `albedo_tex` 指向 `Flowers.png`。

### 不需要重钉的判据

- **AUD-541**：Pine 仍把 surface 材质直接 `SurfaceSetMaterial` 成共享实例；
  花草/草丛是 MultiMesh，不进入 `MeshInstance3D` 材质集合，判据未放宽。
- **AUD-401/402/551/552**：本批不新增 `SurfaceTextures` 11 张程序化贴图，
  也不改 6 张 CC0 表面贴图，哈希与材质账不动。
- **AUD-720**：FSR1 0.9 + `scaling_3d/mode=1` 保持原样，未重钉。
- 审计 checks **206 → 208**；P1a 仍是 1073 条，既有断言未改。

## 5. 基线读数（2026-11-19 本机，本提交树干净复跑）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 错误 / 30 警告
dotnet test tests/DormitoryNotesGodot.Tests.csproj     574/574 通过
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=208 na=1 failures=0 groups=48/48
godot --path . -- --p9-shot
  V1–V6 共 6 张 1920×1080
```

- `BuiltCount` 1864、5 段走点、DORM2F 4/4、P1A 1073 全部与 P9-PERF 收口一致。
- 30 条警告全部来自并行对话桥提交的 `addons/dialogue_manager`（ExampleBalloon
  可空字段等），P9 源文件新增 0 警告；本批不修改他人 addon。
- xUnit 从 570 增到 574，是父提交 `91b9cb5` 的对话桥测试，不是本批新增；
  P9 本批只加审计判据，不加 xUnit。
- 本批只提交 P9 文件；验证在独立干净 worktree 的提交树上跑，未把工作区里
  并行未提交的结局改动混进提交。

## 6. 性能与观感复核

### 6.1 测量口径

`--fps-probe` 是静态高档、100% 字号、标准对比度；正常启动跑
`VisualQualityAutoTuner`（2.5s 预热 + 3s 平均）。**窗口必须在前台**：
未聚焦时 Windows 会把本机 Godot 压到 35–42 fps，和 P9-PERF 的 55 fps 不可比。
下表所有数字都用 `AppActivate('Godot')` 把窗口切到前台后测量。

### 6.2 本批 45 fps 余量

| 配置 | probe 三次（末 8 采样均值） | 正常启动 auto（3 次） | 结论 |
|---|---|---|---|
| FSR1 0.9（当前，提交树复跑） | 55.0 / 49.4 / 53.1 | 49.4 / 51.3 / 48.4，3/3 High | **保留** |
| FSR1 0.95（P9 补丁树） | 48.5 / 46.8 / 51.2 | 48.7 / 51.6 / 51.0，3/3 High | 未采用 |
| FSR1 0.9 + TAA（P9 补丁树） | 45.5 / 43.0 / 44.2 | —（probe 已低于 45） | 否决 |
| FSR2 0.9（P9 补丁树） | 32.1 / 40.1 / 44.8 | —（probe 明显低于 45） | 否决 |

- 提交树复跑包含并行对话桥父提交，probe 49.4–55.0、auto 48.4–51.3；
  与 P9-PERF 收口 probe 55.4 基本同档，新增 Pine/碎石/花草/草丛的成本在测量
  抖动内，auto 仍全部保持 High。0.95/TAA/FSR2 的对照跑在 P9 补丁树，
  不受对话桥影响。
- **0.95 观感复核**：静态对比里窗框、路灯和树冠边缘略锐，但没有决定性提升；
  probe 最低 46.8，并出现 44 的单帧。为保住 45 fps 余量，维持 0.9，
  `AUD-720` 不重钉。
- **TAA / FSR2 否决**：本机 Intel Arc 核显上 TAA 三次 probe 两次低于 45；
  FSR2 三次全部明显低于 45。两者都会吃掉 P9-PERF 刚挣回来的余量。
- 观感证据：`reports/p9-e2-fsr-compare-090-095.png`（上 0.9 / 下 0.95）、
  `reports/p9-e2-taa-v2.png`、`reports/p9-e2-fsr2-v2.png`。

## 7. 实拍

- `p9-e2-v2-main-road-0710.png`：主路两侧草丛与花丛、左侧路缘碎石、
  右侧 `Cc0_CommonTree_01` 的树皮法线；07:10 冷光下没有荧光/过曝。
- `p9-e2-v6-road-edge-1300.png`：B2 路缘近景叠加花草；花卡在 13:00 暖光下
  不再出现橙色 mipmap 方块，草簇保留 Grass.png 的纵向明暗渐变。
- `p9-e2-v4-lake-1740.png`：湖西南岸碎石与湖岸花丛；碎石在 17:40 暖光/背光下
  仍读作石头，不抢水面。Pine 落位在湖岸外圈/东侧，不在 V1–V6 固定机位内，
  由 AUD-721 运行期核对 3 棵（网格/法线/贴地/碰撞）。
- `p9-e2-v1-south-gate-0540.png` / `p9-e2-v5-dorm-2300.png`：凌晨与夜间
  新植被不自发光，夜景不抢窗光。
- `p9-e2-flower-crop.png`：花卉卡 4× 放大，确认颜色键 + α 裁切后只剩花形。

## 8. 已知项

1. **源包没有岩石/花草网格**：本批用程序化低模球和十字卡片承载 CC0 贴图；
   岩石是 8×4 低模球（平滑法线），近看不如雕刻网格；花草没有风摆/LOD。
2. **花纹在远处会淡出**：花卉 `alpha_cutoff=0.80` 防止 mipmap 色块，
   代价是远距离小卡片可能整朵消失；近景与中景正常。
3. **Pine 无 LOD/无风摆**：与上一批 4 个模型同口径，单级网格挂 3 个实例。
4. **碎石/花草零碰撞**：只做视觉，不改变走点、翻墙、湖岸阻挡或任何玩法判定。
5. **法线是 VRAM 压缩**：若近景出现法线块状，可改回 lossless 并重测显存/帧率，
   但会同时改动 `.import` 与 AUD-718 的导入断言。
6. **0.95/TAA/FSR2 未落地**：本轮只做观感复核与测量，未改 `project.godot`；
   `AUD-720` 仍是 FSR1 0.9。若后续换显卡或降低其它开销，可再评估 0.95。
