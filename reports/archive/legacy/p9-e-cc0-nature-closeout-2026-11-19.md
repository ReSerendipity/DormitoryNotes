# P9-E 收口：CC0 自然资产（Quaternius，2026-11-19）

> 性质：P9 资产批。只从自家 Unity 源仓只读复制已入库的 CC0 模型；
> 不改玩法数值/碰撞布局/排期；判据只增不减。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §8 / §0.0；
> 清单与哈希：[docs/cc0-nature.md](../../../docs/cc0-nature.md)。
> 追加批：[P9-E 追加收口](p9-e-addon-closeout-2026-11-19.md)（树皮法线 / Pine /
> 岩石 / 花草，AUD-718 扩到 18 文件，新增 AUD-721/722）。

## 1. 落地范围

| 模型 | 实例 | 位置（x,z） | 目标高度 | 碰撞 |
|---|---|---:|---:|---|
| `CommonTree_1.fbx` | `Cc0_CommonTree_00` | (-26, -88) | 7.0m | 树干圆柱 |
| 同上 | `Cc0_CommonTree_01` | (11.5, -60) | 6.4m | 树干圆柱 |
| `TwistedTree_1.fbx` | `Cc0_TwistedTree_00` | (-30, -118) | 8.0m | 树干圆柱 |
| 同上 | `Cc0_TwistedTree_01` | (30, -100) | 7.2m | 树干圆柱 |
| `DeadTree_1.fbx` | `Cc0_DeadTree_00` | (-52, -84) | 5.6m | 树干圆柱 |
| `Bush_Common.fbx` | `Cc0_Bush_00` | (6.2, -27.5) | 1.5m | 无 |
| 同上 | `Cc0_Bush_01` | (-24, -84) | 1.35m | 无 |

- 全部落在 `Cc0_Nature` 组，`Cc0_` 前缀与 `Vis_`/`Lamp_`/`Tree_` 等既有审计前缀隔离。
- 树干碰撞半径 `0.035 × 目标高度`、高 `0.32 × 目标高度`；均避开主路与 5 段走点连线。
- 7 个实例的网格/贴图共享，材质进 `SolidCache`；不新增光源、不新增玩法对象。

## 2. D16 六项核对

| 项 | 结果 |
|---|---|
| 许可 | `LICENSE-quaternius.txt`：CC0 1.0 Universal，作者 Quaternius；随资产入库 |
| SHA256 | 10 个文件逐份固定；负向注入（许可尾部加 4 字节）实测 AUD-718 9/10 判红 |
| 尺寸 | FBX 原始高 7.26 / 16.73 / 9.50 / 1.58m；三角面 6265 / 9564 / 6169 / 900；贴图 2048²、1024² |
| 导入 | 4 FBX `importer="scene"` + 5 PNG `importer="texture"` / `mipmaps/generate=true`，AUD-718 逐份复核 |
| 材质 | 每个 surface 替换为共享 `StandardMaterial3D`；树叶 `AlphaScissor` + 双面，树皮不透明 |
| 实际使用 | 7 个实例由 AUD-719 逐棵核对，不存在“只建材质不用” |

## 3. 判据

### AUD-718（新增，磁盘硬边界）

10 个文件（4 FBX + 5 PNG + 许可）逐份「在盘 + SHA256 + 许可原文」，
9 个资产逐份核对 `.import` 参数未漂移。任一字节/参数变化即 FAIL。

### AUD-719（新增，运行期）

`Cc0_Nature` 下恰好 7 个根实例；每棵有非空网格；每个 surface 的材质是
`GeometryKit` 共享实例；`Leaves` 材质必须 `AlphaScissor`；世界 AABB 底部
与地面误差 ≤5cm；树干碰撞恰好 5 个、灌木 0 个。

### 不需要重定的判据

- **AUD-541**：导入网格保留 2 个 surface，但运行期把每个 surface 的材质
  直接 `SurfaceSetMaterial` 成共享实例（不是逐实例 override），
  `UsesSharedGeometryMaterial` 的原口径逐字成立，未放宽。
- **AUD-401/402/551/552**：本批没有改程序化 11 张与 CC0 6 张表面贴图，
  不动哈希清单与材质账。
- 审计 checks 203 → 205，既有断言未改。

## 4. 基线读数（2026-11-19 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     570/570 通过
godot --path . -- --p9-shot                            6 张
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073（磁盘有自动档分支；无自动档时 1072）
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=205 na=1 failures=0 groups=48/48
```

- `BuiltCount` 仍为 1864（自然资产按装饰件计，不进语义建筑单元）。
- 走点/碰撞 5/5 与 DORM2F 4/4 均未变；树干碰撞不在动线上。

## 5. 性能

同一 `--print-fps --quit-after 600 -- --fps-probe` 起点：

| 批次 | 平均 FPS | 区间 |
|---|---|---|
| B3 收口 | 39.9 | 37–42 |
| P9-E 收口 | 40.6 | 39–42 |

- 新增 7 个实例约 4.0 万三角面（6265×2 + 9564×2 + 6169 + 900×2），
  2 张共享材质；帧率在测量抖动内，没有可测回归。
- 出生点高档仍低于 45、正常启动按 P9-7 降中档的既有问题不变。

## 6. 实拍

- `p9-v2-main-road-0710.png`：右侧中景 `Cc0_CommonTree_01` 的树皮纹理、
  分层树冠与程序化树形成明显质量差；树脚落在草地上，未压路缘。
- `p9-v4-lake-1740.png`：湖对岸 `Cc0_TwistedTree_00` 的曲干与红褐树冠在
  17:40 暖光下可辨；与 `Vis_Tree_08` 的绿冠前后错开。
- `p9-v1-south-gate-0540.png` / `p9-v5-dorm-2300.png`：05:40 与 23:00 下
  新增树不产生自发光/荧光，夜景不抢窗光。

## 7. 设计口径

1. **只复制、不改造**：FBX/PNG 字节与源仓一致；Godot 侧只写材质与摆放，
   不回写源资产。
2. **材质统一走 SolidCache**：让导入模型服从项目既有的共享材质纪律；
   树叶双面只影响肉眼背面，不增加额外 Mesh。
3. **缩放按目标高度计算**：源模型高度差异大（1.58–16.73m），统一按
   AABB 等比缩放到 5.6–8.0m，保持校园尺度一致。
4. **贴地按 AABB 底**：`position.y = -aabb.min.y × scale`，避免源模型
   原点不在脚底导致的悬空/埋地。
5. **街道家具不替换**：Kenney `coaster-kit` 只有 path-exit 床件，
   `FurnitureKit` 是室内床头柜；现有长椅/路灯/垃圾桶已由 P9-B3/C3 覆盖，
   且被 AUD-522/716 钉死，替换会破坏既有判据，故本批只做自然资产。

## 8. 已知项

1. **法线贴图**：本批当时未复制 3 张 `Bark_*_Normal.png`；追加批已复制并接入
   阔叶/曲干/枯树/Pine，详见 [追加收口](p9-e-addon-closeout-2026-11-19.md)。
2. **曲干树是红褐树冠**：`Leaves_TwistedTree_C.png` 均值 RGB≈(167,23,23)，
   呈秋季红叶；当前作为湖岸点缀。若全园要求常绿，需换 `CommonTree_1`
   或单独立项调色。
3. **无 LOD/无风摆**：4 个模型都按单级网格挂 7 个实例；远处由雾/距离衰减，
   没有 LOD 与风吹动画。
4. **碰撞只到树干**：树冠可穿过；与既有 `Vis_Tree` 的“树干碰撞 + 树冠无碰撞”
   口径一致。
5. **贴图为 VRAM 压缩默认值**：`.import` 只显式钉了 mipmap；若后续出现
   树叶边缘发灰，可在 `.import` 调 `compress/mode` 并重跑 AUD-718。
