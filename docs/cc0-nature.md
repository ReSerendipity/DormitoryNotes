# CC0 自然模型来源与使用边界（P9-E / D16 口径）

> 2026-12-27 注：外部素材口径已放宽，见 [external-assets.md](external-assets.md)；下文「项目纪律是『不引外部美术/音频资源』」为当时（P9-E / D16）历史口径，本文件的来源、哈希与 AUD 边界对下列资产仍有效。

本目录 `assets/art/models/nature/` 的 5 个 FBX 与 12 张 PNG **不是外部下载**，而是从
自家 Unity 源仓 `Assets/Quaternius/Nature/` 只读复制。复制时逐文件核对
「字节数 + SHA256」一致；Godot 侧由 `--import` 生成 `.import` 配置，运行期
`GD.Load<PackedScene>` / `GD.Load<Texture2D>` 只读导入结果，不落盘、不改源仓。

## 为什么这是一次有边界的破例

项目纪律是「不引外部美术/音频资源」。P9-E 放行的是**自家源仓里已经合法入库的
CC0 资产**（Quaternius Stylized Nature MegaKit，FREE 版 68/116 模型）：

- 允许：从自家 Unity 源仓复制已存在的 CC0 文件，保留许可留痕。
- 不允许：下载新模型/贴图、从第三方站点引入未入库文件、修改源仓原文件。
- 新资产仍需单独拍板；本文件覆盖下表 18 个文件，AUD-718 的哈希清单是硬边界。
- 源包只有树/灌木模型，没有岩石/花草网格；岩石与花草用同一批 CC0 贴图
  驱动程序化低模/卡片，不引入任何新贴图。

## 清单

| 文件 | 字节 | SHA256 | 用途 |
| --- | ---: | --- | --- |
| `CommonTree_1.fbx` | 374,492 | `270B8BE7DBDE95980A308212319D99580A433821CA8DAA7D115F3D289EDE9608` | 阔叶树（2 实例） |
| `TwistedTree_1.fbx` | 539,292 | `A6E0BD30A752DDF99A08002DADA8A1E3E02451B005FDEC41CE246CBDD10F8428` | 曲干树（2 实例） |
| `DeadTree_1.fbx` | 324,540 | `239EA458A4274B5FF8803E20F2BFC52819A32B578D64EEAE9FF614ACA9FD7124` | 枯树（1 实例） |
| `Bush_Common.fbx` | 84,060 | `F4C057DC7118AB76B946CFA9D01908AA151CC2585BC8799E5A97833BCCFEC022` | 灌木（2 实例） |
| `Pine_1.fbx` | 225,404 | `F1E352910CB4F7BE686212A5F1D6441861202D237575F7DF4852B24CF1CAE7EB` | 松树（3 实例） |
| `Bark_NormalTree.png` | 3,894,788 | `F36E94FDD73255347325B998E02A0B2575FDF714B0315BFE5E8FF34BC8E13603` | 阔叶树皮 2048² |
| `Bark_TwistedTree.png` | 4,630,805 | `01608A96C42954EB725B32824530B51E67A2F3D85432D21A8D8ADFF958D2084A` | 曲干树皮 2048² |
| `Bark_DeadTree.png` | 4,228,870 | `8F055724C35F8E8C5685A505775B3B9EBFC6B4745308EF35CE1CFE6FD976153F` | 枯树皮 2048² |
| `Leaves_NormalTree_C.png` | 158,796 | `998612BDF0B76A22F5F54D65CD7A457815D2842D89653FA4348A4EBB42933AD3` | 阔叶树冠 1024²（带 α） |
| `Leaves_TwistedTree_C.png` | 70,353 | `0E459B56B14C0E81B1B7CF3D1E8C6F0BB71790EB6C46BB02A76A922D8DF646EA` | 曲干/灌木树冠 1024²（带 α） |
| `Bark_NormalTree_Normal.png` | 4,384,496 | `852F6155404B8C39E100E41E26970E02A6A5C81B482D3726618DAB28E3AD03A2` | 阔叶/Pine 树皮法线 2048² |
| `Bark_TwistedTree_Normal.png` | 5,728,199 | `692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3` | 曲干树皮法线 2048² |
| `Bark_DeadTree_Normal.png` | 5,728,199 | `692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3` | 枯树皮法线（与曲干同字节） |
| `Leaf_Pine_C.png` | 70,055 | `86F7FF7A214F5424DE48D269568F36A15485E61C80677E426C7BE9F45181EEF9` | Pine 针叶 2048²（带 α） |
| `PathRocks_Diffuse.png` | 811,732 | `85A04ABB2C136FEE53B376DAF3B7D7F96FDF3966DE0258DFF6FE2B24DA792B23` | 碎石漫反射 1024² |
| `Flowers.png` | 444,609 | `5C531F2329C241C625AAFD6CB769DE29F33B480EF2A16491C2489F3C68E62A6A` | 花卉图集 1008×981（带 α） |
| `Grass.png` | 33,605 | `5D69048193B246A73C996B892607FB36C75D0C60AFCB2DAB8AA12DE3C0B2D9BD` | 草叶色带 512² |
| `LICENSE-quaternius.txt` | 852 | `120710E542C3EBAF83856C4EB55B4A1E680593B39302EBA7FDC5D942DFE78C58` | CC0 1.0 许可原文 |

## D16 六项核对

1. **许可**：`LICENSE-quaternius.txt` 原文写明
   `CC0 1.0 Universal (CC0 1.0) Public Domain Dedication`，作者 Quaternius。
2. **哈希**：18 个文件逐份 SHA256 固定在 AUD-718；任一字节漂移即判红。
3. **尺寸**：FBX 原始规模（CommonTree 7.26m / TwistedTree 16.73m / DeadTree 9.50m /
   Bush 1.58m / Pine 7.32m 高）；三角面 6265 / 9564 / 6169 / 900 / 3947；
   树皮与法线 2048²、树叶 2048²/1024²、碎石 1024²、花卉 1008×981、草 512²。
   运行期按目标高度等比缩放，不直接使用源尺寸。
4. **导入**：`.import` 随源文件提交；模型走 `importer="scene"`，贴图
   `importer="texture"` + `mipmaps/generate=true`；3 张法线额外
   `compress/normal_map=1` + `compress/mode=2`（VRAM 压缩），AUD-718 逐份复核。
5. **材质**：导入网格的每个 surface 在运行期替换为 `GeometryKit.Cc0Nature`
   的 `SolidCache` 共享 `StandardMaterial3D`（树皮不透明、树叶 `AlphaScissor`
   + 双面）；岩石也用 `SolidCache`。花草/草丛用 `GeometryKit.Cc0KeyedFoliage`
   的 `ShaderCache` 共享 `ShaderMaterial`（`FoliageKey`，α 裁切 + 颜色键），
   不保留导入器自动生成的非共享材质；AUD-541 静态合批口径不变。
6. **实际使用**：7 个主体实例在 `Cc0_Nature`，3 棵 Pine 在 `Cc0_Pines`，
   24 块碎石、36 丛花、110 簇草在 `Cc0_NatureDetail` 下；由 AUD-719/721/722
   逐组核对网格/共享材质/贴地/碰撞/贴图 uniform，不是只建材质不用。

## 未复制的文件（有意跳过）

| 文件 | 原因 |
| --- | --- |
| `Mushrooms.png` | 本批范围外，且没有对应蘑菇网格；新批需重新拍板与哈希 |
| `Rocks_Diffuse.png` / `Rocks_Desert_Diffuse.png` | 与 `PathRocks_Diffuse.png` 同族；本批只取一张路缘碎石图，避免重复占显存 |
| `Leaves_NormalTree.png` / `Leaves_TwistedTree.png` | FBX 实际引用的是 `_C` 裁切版；非 C 版本复制后无人使用 |
| `CommonTree_3.fbx` | 已有两棵 `CommonTree_1`，本批不扩同族树量 |

## 审计锚点

- **AUD-718**：18 个文件在盘 + SHA256 + 许可原文 + 17 个 `.import` 参数；
  法线额外要求 `compress/normal_map=1`。
- **AUD-719**：7 个主体实例、网格/共享材质/叶片 AlphaScissor/底部贴地 ±5cm、
  树干碰撞 5 / 灌木 0。
- **AUD-721**：Pine 3 实例、每棵 2 surface、树皮法线、针叶 AlphaScissor、
  共享材质、贴地 ±5cm、树干碰撞 3。
- **AUD-722**：碎石 24 / 草丛 110 / 花丛 3 批 × 36，逐组核对共享材质与
  `albedo_tex` uniform。
- 报告：[P9-E 收口](../reports/archive/legacy/p9-e-cc0-nature-closeout-2026-11-19.md)、
  [P9-E 追加收口](../reports/archive/legacy/p9-e-addon-closeout-2026-11-19.md)。
