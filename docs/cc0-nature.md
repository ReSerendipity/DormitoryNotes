# CC0 自然模型来源与使用边界（P9-E / D16 口径）

本目录 `assets/art/models/nature/` 的 4 个 FBX 与 5 张 PNG **不是外部下载**，而是从
自家 Unity 源仓 `Assets/Quaternius/Nature/` 只读复制。复制时逐文件核对
「字节数 + SHA256」一致；Godot 侧由 `--import` 生成 `.import` 配置，运行期
`GD.Load<PackedScene>` / `GD.Load<Texture2D>` 只读导入结果，不落盘、不改源仓。

## 为什么这是一次有边界的破例

项目纪律是「不引外部美术/音频资源」。P9-E 放行的是**自家源仓里已经合法入库的
CC0 资产**（Quaternius Stylized Nature MegaKit，FREE 版 68/116 模型）：

- 允许：从自家 Unity 源仓复制已存在的 CC0 文件，保留许可留痕。
- 不允许：下载新模型/贴图、从第三方站点引入未入库文件、修改源仓原文件。
- 新资产仍需单独拍板；本文件只覆盖下表 10 个文件，AUD-718 的哈希清单是硬边界。

## 清单

| 文件 | 字节 | SHA256 | 用途 |
| --- | ---: | --- | --- |
| `CommonTree_1.fbx` | 374,492 | `270B8BE7DBDE95980A308212319D99580A433821CA8DAA7D115F3D289EDE9608` | 阔叶树（2 实例） |
| `TwistedTree_1.fbx` | 539,292 | `A6E0BD30A752DDF99A08002DADA8A1E3E02451B005FDEC41CE246CBDD10F8428` | 曲干树（2 实例） |
| `DeadTree_1.fbx` | 324,540 | `239EA458A4274B5FF8803E20F2BFC52819A32B578D64EEAE9FF614ACA9FD7124` | 枯树（1 实例） |
| `Bush_Common.fbx` | 84,060 | `F4C057DC7118AB76B946CFA9D01908AA151CC2585BC8799E5A97833BCCFEC022` | 灌木（2 实例） |
| `Bark_NormalTree.png` | 3,894,788 | `F36E94FDD73255347325B998E02A0B2575FDF714B0315BFE5E8FF34BC8E13603` | 阔叶树皮 2048² |
| `Bark_TwistedTree.png` | 4,630,805 | `01608A96C42954EB725B32824530B51E67A2F3D85432D21A8D8ADFF958D2084A` | 曲干树皮 2048² |
| `Bark_DeadTree.png` | 4,228,870 | `8F055724C35F8E8C5685A505775B3B9EBFC6B4745308EF35CE1CFE6FD976153F` | 枯树皮 2048² |
| `Leaves_NormalTree_C.png` | 158,796 | `998612BDF0B76A22F5F54D65CD7A457815D2842D89653FA4348A4EBB42933AD3` | 阔叶树冠 1024²（带 α） |
| `Leaves_TwistedTree_C.png` | 70,353 | `0E459B56B14C0E81B1B7CF3D1E8C6F0BB71790EB6C46BB02A76A922D8DF646EA` | 曲干/灌木树冠 1024²（带 α） |
| `LICENSE-quaternius.txt` | 852 | `120710E542C3EBAF83856C4EB55B4A1E680593B39302EBA7FDC5D942DFE78C58` | CC0 1.0 许可原文 |

## D16 六项核对

1. **许可**：`LICENSE-quaternius.txt` 原文写明
   `CC0 1.0 Universal (CC0 1.0) Public Domain Dedication`，作者 Quaternius。
2. **哈希**：10 个文件逐份 SHA256 固定在 AUD-718；任一字节漂移即判红。
3. **尺寸**：FBX 原始规模（CommonTree 7.26m / TwistedTree 16.73m / DeadTree 9.50m /
   Bush 1.58m 高）；三角面 6265 / 9564 / 6169 / 900；贴图 2048²（树皮）与
   1024²（树叶）。运行期按目标高度等比缩放，不直接使用源尺寸。
4. **导入**：`.import` 随源文件提交；模型走 `importer="scene"`，贴图
   `importer="texture"` + `mipmaps/generate=true`；AUD-718 逐份复核参数未漂移。
5. **材质**：导入网格的每个 surface 在运行期替换为 `GeometryKit.Cc0Nature`
   的 `SolidCache` 共享 `StandardMaterial3D`（树皮不透明、树叶 `AlphaScissor`
   + 双面），不保留导入器自动生成的非共享材质；AUD-541 静态合批口径不变。
6. **实际使用**：7 个实例落在 `Cc0_Nature` 组（5 树 + 2 灌木），由 AUD-719
   逐棵核对网格/共享材质/贴地/树干碰撞；不是只建材质不用。

## 未复制的文件（有意跳过）

| 文件 | 原因 |
| --- | --- |
| `Bark_*_Normal.png`（3 张，约 15.8 MB） | 本批只做 albedo；法线留待需要近景细节时单列 |
| `Leaves_NormalTree.png` / `Leaves_TwistedTree.png` | FBX 实际引用的是 `_C` 裁切版；非 C 版本复制后无人使用，已删除 |
| `Pine_1.fbx` / `Flowers.png` / `Grass.png` / `Mushrooms.png` / 岩石贴图 | 超出本批「阔叶/曲干/枯树/灌木」范围；新批需重新拍板与哈希 |

## 审计锚点

- **AUD-718**：10 个文件在盘 + SHA256 + 许可原文 + 9 个 `.import` 参数。
- **AUD-719**：7 个实例、网格/共享材质/叶片 AlphaScissor/底部贴地 ±5cm、
  树干碰撞 5 / 灌木 0。
- 报告：[P9-E 收口](../reports/p9-e-cc0-nature-closeout-2026-11-19.md)。
