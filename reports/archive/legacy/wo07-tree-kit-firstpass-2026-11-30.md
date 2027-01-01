# WO-07 首轮收口：树 kit v2 + 基线探针时间修正（2026-11-30）

> 触发：[视觉对标任务书](visual-parity-taskbook-2026-11-30.md) §11。
> 范围：校门—主干道—教学楼前近景树 + 固定机位时间修正；**0 Cowork 积分**。

## 1. 本轮结论

| 项 | 结果 |
|---|---|
| 树 kit | Blender 新增 4 个近景树：悬铃木 / 松 / 灌木 / 枯树；14 实例（6+3+4+1） |
| 叶面 | 新 `TreeLeaf` shader：CC0 叶图集裁切 + 风摆 + 背面法线翻转 + 透光 |
| 碰撞 | 10 棵乔木加圆柱碰撞；灌木零碰撞 |
| 基线修正 | `--parity-shot` 改为时间升序 + 复用父级时钟 + 隐藏调试浮层；此前「09:00」实际停在黄昏 |
| 门禁 | build 0 错 / xUnit 605 / SPIKE 1936 / P1A 1094 / audit 211·48 组全绿 |

**一句话**：校门与主干道两侧从「几团黑块」变成有树干、叶簇层次和风摆的绿树；
同时修掉了基线探针的一个真 bug——时间只能前进，旧顺序导致后面的白天机位全停在黄昏。

## 2. 改动清单

| 文件 | 改动 |
|---|---|
| [art/tools/build_tree.py](../../../art/tools/build_tree.py) | 新增：4 种树参数化生成（锥形树干/主枝/叶卡椭球冠），导出 GLB |
| `assets/art/models/nature/tree_plane_v2.glb` | 38,412 B / 532 tris |
| `assets/art/models/nature/tree_pine_v2.glb` | 29,404 B / 392 tris |
| `assets/art/models/nature/bush_v2.glb` | 7,764 B / 90 tris |
| `assets/art/models/nature/tree_dead_v2.glb` | 9,672 B / 132 tris |
| [src/Shaders/TreeLeaf.gdshader](../../../src/Shaders/TreeLeaf.gdshader) | 新增：alpha 裁切 + 风摆 + 双面法线 + BACKLIGHT |
| [src/GeometryKit.cs](../../../src/GeometryKit.cs) | 新增 `TreeLeaf(name, texturePath, tint)` 共享 ShaderMaterial |
| [src/CampusSpike.cs](../../../src/CampusSpike.cs) | 新增 `BuildTreeKitV2`：按树种 MultiMesh 批次 + 乔木碰撞 |
| [devtools/ParityBaselineShot.cs](../../../devtools/ParityBaselineShot.cs) | 机位改为 09:00→09:14→12:00→17:30→17:50→21:00 升序；复用父级 GameManager/TimeManager；每张图前隐藏调试浮层 |

## 3. 取证（时间为真实时刻）

| 图 | 时刻 | dc | prims | 观察 |
|---|---|---|---|---|
| `parity-gate-front-0900.png` | 09:00 | 2188 | 20,615,530 | 白天；树是绿色叶簇，校门石材/刻字可读 |
| `parity-teach-facade-0900.png` | 09:00 | 1917 | 15,879,333 | 深窗 + 白框 + 窗套；外墙 3m 分板 |
| `parity-playground-1730.png` | 17:30 | 2368 | 23,337,980 | 操场看台/围网/树 |
| `parity-gate-over-shoulder-dusk.png` | 17:50 | 2340 | 20,252,730 | 参考同构；两侧树绿，烟柱/亮头可见 |
| `parity-main-road-dusk.png` | 17:50 | 2336 | 20,367,288 | 主干道两侧树列 |
| `parity-night-gate-2100.png` | 21:00 | 2500 | 22,056,600 | 夜景；dc 正好压在 2500 预算线 |

拼版：[parity-contact-sheet-2026-11-30.png](../../parity-contact-sheet-2026-11-30.png)

## 4. 门禁

| 门 | 结果 |
|---|---|
| `dotnet build` | **0 error**（36 警告基线不变） |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1936** / DORM2F 4/4 / **P1A_PASS 1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48** |

## 5. 观感评估

**改善**
- 校门/主干道两侧有绿色树冠、树干与风摆；黄昏不再是一排黑色圆球。
- 叶簇改为 200 张 0.45–0.85m 小卡后，树冠有间隙与层次，近景能读出叶片轮廓。
- 基线探针时间修正后，09:00/12:00/17:30/17:50/21:00 五个时刻真实可信。

**仍差**
1. **树冠仍是卡片拼贴**，近看没有真实枝叶穿插；下一轮可加 LOD billboard 与更细的枝干。
2. **树种/数量仍少**：前庭只有 6 棵悬铃木 + 3 松；参考图两侧树更密。
3. **夜间 dc 2500** 已到预算上限；再加树需要先做合批/遮挡剔除。
4. **远处仍是 CC0 低模树**，与前庭 v2 树的风格有落差。
5. **探针修正影响旧基线**：此前 WO-00/04/05 的「09:00」图实际是黄昏，以本轮图为准。

## 6. 下一步

1. **WO-08 主角 v3**：预算无上限，Cowork 全链路（模型/重贴图/绑骨/动画），先跑通主角 A/B。
2. **WO-10 人群 v3**：主角骨架/贴图确定后，6–8 变体 + LOD。
3. **WO-07 二轮**：加 LOD billboard、补 4–6 棵树、夜间 dc 压回 2400 以内。
