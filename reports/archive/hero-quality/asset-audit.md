# HQ-01 资产审计：v4 GLB / 原始 FBX / 贴图 / 眼球权重

> 日期：2026-12-06
> 范围：`ai_hero_v4_all.glb`、`ai_hero_v4_headed_rigged.fbx`、`ai_hero_v4_head_bust.fbx`、`ai_hero_v4_headed_rigged.fbm/`
> 结论先行：**身体 UV 与低模不一致，必须高模重烘；头部 UV 与低模完全一致，头部 normal/roughness 可直接复用；眼球骨存在但没有权重，不能直接做注视。**

## 1. 方法

- GLB 解析：`art/tools/audit_hero_v4_glb.py`，读取 JSON/BIN chunk、accessor、skin weights、材质与贴图引用。
- Blender 审计：`art/tools/audit_hero_v4_blender.py`，分别导入 GLB 与 `ai_hero_v4_headed_rigged.fbx`，比较物体/材质/UV 直方图/顶点组。
- 贴图对比：PIL 对 2048² 图做同尺寸 RMS/mean diff；接触表见 `body-basecolor-contact-sheet.png`。
- 未修改任何资产、未消耗 Cowork 积分。

## 2. GLB 结构

| 项 | 值 |
|---|---|
| 文件 | `assets/art/models/avatar/ai_hero_v4_all.glb` |
| 大小 / SHA256 | 5,344,216 B / `glb-audit.json` 内 |
| 网格 | 2 个：`tripo_node_3cdb30ba`（`hero_body`，107,700 tris）、`tripo_mesh_18c92962`（`hero_head`，11,800 tris） |
| 骨骼 | 67 骨，`Armature`；含左右手五指、`Left_Eye`/`Right_Eye`；无 `Jaw`/`Eyelid`/`Brow` |
| 动画 | 7 条：`crouch_idle`、`idle`、`look_back`、`run`、`sit`、`sit_bench`、`walk` |
| 材质 | `hero_body`、`hero_head`；均无 baseColor/normal/metallicRoughness 贴图引用 |
| 内嵌图片 | **0 张** |
| 顶点色 | `COLOR_0` 不存在 |
| 额外物体 | Blender 导入多出 `Icosphere`（80 tris，`visible_get()=False`，无材质），判断为骨骼自定义形状，不是角色部件；运行时需确认未渲染 |

## 3. 贴图现状

| 贴图 | 尺寸 | 大小 | 用途 |
|---|---|---|---|
| `ai_hero_v4_basecolor.jpg` | 2048² | 433,237 B | 运行时身体 basecolor |
| `ai_hero_v4_head_basecolor.png` | 2048² | 2,068,928 B | 运行时头部 basecolor |
| `ai_hero_v4_headed_rigged.fbm/tripo_model_basecolor.jpg` | 2048² | 432,228 B | FBX 头部 basecolor 源 |
| `.../tripo_model_normal.jpg` | 2048² | 147,710 B | FBX **头部** normal |
| `.../tripo_model_roughness.jpg` | 2048² | 395,722 B | FBX **头部** roughness |
| `.../tripo_model_metallic.jpg` | 2048² | 360,544 B | FBX 头部 metallic（应压 0） |
| FBX 身体 basecolor/normal | 2048² | 内嵌 packed `.jpeg` | 高模身体材质；UV 与低模不一致 |

## 4. 关键对比

### 4.1 身体 UV：不一致

| 项 | GLB 低模 | FBX 高模 |
|---|---|---|
| 物体 | `hero_body` | `hero_body` |
| 三角面 | 107,700 | 1,345,622 |
| UV 直方图 cosine | — | **0.00392** |
| UV 直方图 L1 | — | **1.11343** |
| UV bbox | 约 0–1 | 0–1 |

结论：**身体 `.fbm` normal/roughness 不能直接套到低模**。低模身体 basecolor 是另一套已重绘的 atlas（与 raw fbm basecolor 的 RMS 约 117/255，明显不是同一张），必须保留；身体 normal 只能用高模 `ai_hero_v4_headed_rigged.fbx`（或 `ai_hero_v4_tripo.fbx`）对低模烘 4K。

### 4.2 头部 UV：完全一致

| 项 | GLB 低模 | FBX 头部 |
|---|---|---|
| 物体 | `hero_head` | `hero_head` |
| 三角面 | 11,800 | 11,800 |
| UV 直方图 cosine | — | **1.0** |
| UV 直方图 L1 | — | **0.0** |

结论：**头部 normal/roughness 可以直接复用** `tripo_model_normal.jpg` / `tripo_model_roughness.jpg`；不需要重新展 UV，也不需要先烘。头部 basecolor 仍是 2048²，近景可做 4K 超分/手修。

### 4.3 眼球权重：为零

- GLB 的 `Left_Eye` / `Right_Eye` 关节存在，但 `hero_head` 的所有顶点对这两个关节权重都是 **0**；`hero_body` 也是 0。
- FBX 的 `hero_head` 顶点组里也没有 eye/jaw/eyelid/brow/lip 权重。
- 结论：**眼球骨目前只是骨架里的空节点，不能做注视**。近景要另做独立眼球（或给现有眼区补权重）+ 眼睑片；下颌用 blend shape，不要先加 Jaw 骨。

## 5. 对 HQ-02/03/04 的直接影响

1. **HQ-03 先做，ROI 最高**：头部 UV 完全一致，直接把 2K normal/roughness 接回，先看 1 米近景能否立起来；再决定是否需要 4K 超分或重烘。
2. **HQ-02 改为高模重烘**：不要接 `.fbm` 身体 normal；用 1.345M 高模对 107.7k 低模烘 4K normal。身体 basecolor 保留现有运行时图集，避免校服配色回退。
3. **HQ-04 不能只转眼球骨**：先补独立眼球/眼睑，再做 `Blink`/`JawOpen`/`BrowDown`；否则 1 米近景仍是“死眼”。
4. **`Icosphere` 先不动**：80 tris、不可见、无材质，先确认它不在渲染层；如果运行时可见，再在导出时剔除。

## 6. 证据文件

- `reports/archive/hero-quality/glb-audit.json`：GLB 解析、骨骼权重、材质、贴图尺寸
- `reports/archive/hero-quality/blender-audit.json`：GLB vs FBX 的 UV 直方图、材质图片、顶点组
- `reports/archive/hero-quality/body-basecolor-contact-sheet.png`：运行时身体/raw fbm/头部贴图接触表
- `art/tools/audit_hero_v4_glb.py`
- `art/tools/audit_hero_v4_blender.py`

## 7. 下一步

- 标记 HQ-01 完成。
- 进入 HQ-03：提取头部 normal/roughness → 先在 Blender 里给低模头贴上看 1 米效果；同时检查 `head_bust.fbx` 是否还有更高频的 normal 源。
- 进入 HQ-02：搭高模→低模 normal bake 场景，先出一张 2K/4K 测试图，确认没有接缝再批量。
