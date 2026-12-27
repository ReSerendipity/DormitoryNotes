# CC0 磁盘贴图来源与使用边界（D16）

> 2026-12-27 注：外部素材口径已放宽，见 [external-assets.md](external-assets.md)；下文「项目纪律是『不引外部美术/音频资源』」为当时（D16）历史口径，本文件的来源、哈希与 AUD 边界对下列资产仍有效。

本目录 `assets/art/surfaces/` 的 6 张 JPG 不是外部下载，而是**从自家 Unity 源仓
（本地只读参考仓，不入库；目录结构 `TODO/Unity/DormitoryNotes/Assets/Art/Textures/Surfaces/`）原样复制**。
复制时逐文件核对「字节数 + SHA256」一致（见下表）；Godot 侧由 `--import` 生成
`.import` 配置，运行期 `GD.Load` 只读导入结果，不落盘、不改源仓。

## 为什么这是一次有边界的破例

项目纪律是「不引外部美术/音频资源」。D16 放行的是**自家源仓里已经合法入库的 CC0
资产**，不是允许以后随便从网上找图：

- 允许：从本地只读参考仓的 `TODO/Unity` 目录（不入库）复制已存在的 CC0 文件，保留许可留痕。
- 不允许：下载新图、从第三方站点/素材包引入未入库文件、修改源仓原图。
- 新资产仍需单独拍板；本文件只覆盖下列 6 张，AUD-402 的哈希清单是硬边界。

## 清单

| 文件 | 字节 | SHA256 | 资产页 | 许可 | 挂接材质 / 口径 |
| --- | ---: | --- | --- | --- | --- |
| `AC_Asphalt009_Diffuse.jpg` | 3,107,052 | `BC0CAB5FD263059DACB7A435D98B400CF3FF53250EE42EDE3A8837F68181EECC` | https://ambientcg.com/view?id=Asphalt009 | CC0 1.0 | `MainRoad` 主干道，3m×3m 一铺（源仓 AsphaltRoad 同口径）；程序化 `T_Asphalt` 保留在 `ParkingPad` 停车坪，保 AUD-401 11/11 |
| `AC_Concrete030_Diffuse.jpg` | 3,535,485 | `DBD2447513AED53BC2DD3335274312EE5B545066DD1C7320AE3526A86FC806A1` | https://ambientcg.com/view?id=Concrete030 | CC0 1.0 | `GateConcrete` 南门柱/横梁，4m×4m 一铺。源仓用于步道/支路 Box；spike 无独立步道 Box，就近挂同属水泥构件的门架（推导，见下） |
| `AC_Tiles038_Diffuse.jpg` | 905,703 | `E7FB75BE6B72586B31EFF330D80A7F4E0EB312A324606EC633A2E83BD3C44091` | https://ambientcg.com/view?id=Tiles038 | CC0 1.0 | `WashTile` 2F 水房墙裙，2m×1m 一铺（源仓同口径；5 个 Box 共用共享材质，Uv1Scale 按背墙代表尺寸） |
| `AC_Bark004_Diffuse.jpg` | 5,686,988 | `0F58EE777450FD5A709FA2CD1046E8A224C6EFD60E221507F2E61D0AA1E3C682` | https://ambientcg.com/view?id=Bark004 | CC0 1.0 | `TreeBark` 树干薄壳，1.5m×1.5m 一铺；落一棵源仓旧版 `BuildTree` 位置表第 5 项 (-35,0,3) 的直译树 |
| `AC_brown_mud_03_Diffuse.jpg` | 2,133,326 | `57A87DAE26769677578AB53B8829FE9B1E4DFEC1AE1726F2942CE99FC73F400B` | https://polyhaven.com/a/brown_mud_03 | CC0 | `ShoreWet` 湖岸湿痕带，2m×0.35m 一铺（源仓同口径） |
| `AC_PaintedMetal003_Diffuse.jpg` | 5,385,729 | `3348B8B6DBEAF53E386BCE4B7368DFA94DE9F528D62A6FBD4854A8C302C7973D` | https://ambientcg.com/view?id=PaintedMetal003 | CC0 1.0 | `LampGlow` 灯头 Box，2m×2m 一铺；暖光由独立 Emission 表达，白昼熄灯后露出金属底材 |

许可全文与来源包链接见同目录 `LICENSE-ambientcg.txt`、`LICENSE-polyhaven.txt`。
6 张图均只接 Diffuse/Color 通道；Normal/Roughness 等 PBR 通道未引入。

## 材质共享与审计

- 6 张图统一走 `GeometryKit.TexturedAsset` / `TexturedGlow`，进入同一 `SolidCache`；
  不逐实例克隆材质，AUD-541 应合批判据保持零违规。
- AUD-402 判据（非“文件存在”）：①文件在盘 ②字节数 ③SHA256 ④导入后像素尺寸
  ⑤共享材质 `AlbedoTexture` 指向该资源 ⑥该材质至少被一个 `MeshInstance3D` 使用。
  任一不满足即 FAIL；期望值硬编码在 `src/Cc0SurfaceTextures.cs`。
- AUD-401 保持 11 张程序化贴图全部生成且被真实 Mesh 使用；`T_Asphalt` 的保留挂载点
  是源仓既有停车场之一（`ParkingPad`），不是空挂材质。

## 导入规格（AUD-551/AUD-552）

源仓 `AssetHealthAudit.ExternalSurfaceSpecOk` 的口径是 `.meta`
`textureType=Default / sRGBTexture=1 / wrapMode=Repeat / maxTextureSize=2048`，
另加 `enableMipMap=1`；Godot 无 `.meta`，等价物落在 `.import` 参数与材质两侧：

| 源仓 .meta | Godot 落点 | AUD |
| --- | --- | --- |
| textureType=Default | `[remap] importer="texture"`、`type="CompressedTexture2D"`、`compress/normal_map=0`、`compress/channel_pack=0` | 551 |
| sRGBTexture=1 | 材质以 `AlbedoTexture` 引用（颜色槽），未挂 `NormalTexture`/`OrmTexture` | 552 |
| wrapMode=Repeat（wrapU/V=0） | 材质 `TextureRepeat=true` | 552 |
| maxTextureSize=2048 | `process/size_limit=2048` 且导入尺寸 ≤2048 | 551 |
| enableMipMap=1 | `mipmaps/generate=true` | 551 |
| 导入产物 | `[remap] path` 指向的 `.ctex` 必须在盘 | 551 |
| 材质资产异常=0 | 材质存在、指向导入资源、是 `SolidCache` 共享实例（非逐实例克隆） | 552 |

**唯一有意偏差：压缩**。源仓为平台自动 DXT；Godot 侧冻结 `compress/mode=0`（无损）
并置 `detect_3d/compress_to=0`，避免编辑器按 3D 用法自动改写规格，让规格账与哈希账都
可复现。这不是放宽判据——任一参数漂移都会让 AUD-551/552 变红（已做负向验证）。


---

# Kenney BlockyCharacters 学生模型（P7 批 1）

本目录 `assets/art/models/students/` 的 12 款 FBX 同样**不是外部下载**，而是从自家 Unity 源仓
`Assets/Kenney/BlockyCharacters/` 原样复制（P7-1 拍板放行，D16 口径：只读复制、不下载、不改源仓）。
复制时逐文件核对 SHA256 一致（清单硬编码在 `devtools/Audit/SceneWiringAudit.cs` AUD-255，缺一款/改一字节即 FAIL）。
许可全文见同目录 `LICENSE-kenney-blocky.txt`（CC0，Kenney）。

- 范围：模型池 12 款（a/b/e/g/j/k/m/o/q/r/d/f，源仓 `NpcBuilder.BuildStudent:147` 逐款一致）；
  包内其余 6 款（c/h/i/l/n/p）源仓未用，未复制。FurnitureKit 扩充候 P7-5 再议。
- 挂接：命名 NPC 主分支（`CampusSpike.BuildNamedStudent`）按 name 稳定哈希轮转实例化，
  自适应缩放 1.45m、脚底贴地；加载失败回退胶囊三件套（proto.114 降级兜底同构）。
- 实测注记（2026-11-17 探针）：ufbx 导入原点=脚底（vmin_y=0）、身高 2.7、每款 6 网格
  （leg×2/torso/arm×2/head）、0 碰撞件、材质纯白无顶点色（Kenney 白模，源仓同构，换装候批）、
  每款自带 AnimationPlayer 27 clips（含 walk 0.67s）——拍板文本明确本批不接骨骼动画，闲置。
