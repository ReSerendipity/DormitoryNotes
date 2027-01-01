# S23：cls kit 跨件共享材质（25 件 GLB 去内嵌图集）

日期：2026-12-03　范围：`assets/art/models/cls/`（25 件）+ `src/World/ClassroomPilot.cs`　
上游：S20 遗留（教室陈设落库后 PC vram +289 MB，`S20-report.md` §六）

## 一、目标与判定

S20 的 `cls` kit 本来就共用一张 2048² 八区图集（`art/tools/cls_atlas.py` 的 `ZONE` 八区，
`assets/art/textures/cls/cls_{trim,orm,normal}.png` 在盘），但 25 件 GLB 每件都内嵌了一份该图集的
副本，Godot 导入后抽成 `<型号>_cls_trim.png` 各一份，25 件 = 25 套贴图。S21/S22 已在 `prop` kit
上跑通「`export_kit --no-tex` + 运行期共享图集材质」的范式，本轮把它原样套到 cls 侧：

- UV 不需要重做——所有件的 UV 本来就落在同一张图集上，导出只是不再写图；
- 运行期用一份 `GeometryKit.AtlasAsset` 材质覆盖，AUD-541（共享材质）口径不变。

## 二、资产侧：25 件重导（`--no-tex`）

```
blender -b art/src/cls/cls.blend -P art/tools/export_cls.py -- --no-tex
→ DONE exported=25
```

| 指标 | 改前 | 改后 |
| --- | --- | --- |
| 25 件 GLB 合计 | 22.81 MB | **1.06 MB**（−95.4%） |
| 单件体积 | 807 KB ~ 1.18 MB | 11.6 KB ~ 79.6 KB |
| GLB 内嵌 images | 每件 3 张（trim/orm/normal） | **0 张** |

材质名与语义全部保留（`cls_kit` ×24、`cls_lamp_shade` ×1、`cls_lamp_glow` ×1、`cls_glass` ×1），
`cls_glass` 仍是 `alphaMode=BLEND` + `baseColorFactor` alpha 0.12，`cls_lamp_glow` 仍带
`emissiveFactor=(1, 0.86, 0.72)`——这三类不靠 baseColor 贴图，去掉贴图不影响语义。

重导后按既定坑位删掉 25 个 `*.glb.import` 再 `--headless --import`，否则 `GD.Load<PackedScene>`
拿到 null、日志刷「教室资产缺失」。

## 三、代码侧：`ClassroomPilot` 共享材质分流

`SharedCloneOf` 原来把导入材质整份克隆（贴图/颜色照抄）。`--no-tex` 后贴图为空，直接克隆会得到
一张白模，因此在最前面加分流：

| 导入材质 | 判据 | 运行期材质 |
| --- | --- | --- |
| `cls_kit`（24 件） | 无 AlbedoTexture + 不透明 + 非自发光 | `ClsAtlasMaterial()` → `GeometryKit.AtlasAsset("ClassroomClsAtlas", cls_trim/orm/normal)` |
| `cls_lamp_shade`（1 件） | 同上 | 同一张图集材质（Blender 侧本来就是 atlas 副本） |
| `cls_lamp_glow`（1 件） | 自发光 | `ClsLampGlowMaterial()`：暖白 `(1, 0.86, 0.72)` + Emission 1.0 + Roughness 0.62 |
| `cls_glass`（1 件） | `Transparency=Alpha`（BLEND） | 走原克隆口径，保住 alpha 0.12 / Roughness 0.03 |

新增常量 `ClassroomTextureDir = "res://assets/art/textures/cls/"`，与 `ClassroomAssetDir` 并列。
图集材质进 `GeometryKit.SolidCache`，25 件 cls（含 MultiMesh 的桌/椅）共用同一实例，AUD-541 仍绿。

贴图导入参数补了一处：`cls_{trim,orm,normal}.png.import` 的 `mipmaps/generate` 由 `false` 改
`true`。这三张此前只做 Blender 导出源、从未在运行期加载，参数是历史遗留；运行期 2K 图集铺到
远景桌椅上必须开 mipmap（`FINAL.md` §七 对 `assets/art/models/**` 的口径也是「mipmap 保持开」）。
代价 +4 MB 显存，换来缩略采样正确。

## 四、显存与帧时

`--p1perf`（21:30 夜主楼前机位，预热 60 + 采样 240 帧）：

| 指标 | S22 末 | S23 | 变化 |
| --- | --- | --- | --- |
| vram_mb | 2284 | **1933** | **−351 MB** |
| tex_mb | 2106 | 1755 | −351 MB |
| distinct_textures | 109 | **92** | −17 |
| cpu_bytes_mb | 311 | 234 | −77 MB |
| dc | 1222 | 1224 | 噪声内（同一时段 A/B 旧包 1225） |
| prim | 1,797,350 | 1,797,374 | 持平 |
| frame_ms | 33.03（S22 单跑） | 35.29（3 次中位：35.75 / 34.92 / 35.29） | 见下 |

**帧时不是回归**：为排除「共享图集拖慢采样」，本轮做了一次同机同时段 A/B——把 25 件旧 GLB
（内嵌贴图）用 `git stash` 临时还原、重导后立刻再跑 `--p1perf`，得 **36.45 ms / vram 2284**；
换回新包后三次 **35.75 / 34.92 / 35.29 ms**（vram 1933）。旧包反而比新包慢，说明 33.03 → 35.3
的差是整机时段漂移（同日多次 build/导入/截图后的机器状态），与 cls 材质无关；该机位在主楼前，
教室内部件也不在视锥主区。回归门禁 `tools/perf_regression.ps1 -Runs 3` 判 **PASS（+4.8%，阈值 8%）**。

## 五、门禁

| 门禁 | 结果 |
| --- | --- |
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 38 warning |
| `dotnet test` | 605/605 |
| headless 主场景 | `SPIKE_PASS built=1893 waypoints=5 walked=101.3m on_floor=True` |
| 宿舍 2F 走查 | `DORM2F_WALK 4/4 fell=False` |
| P1a 自检 | `P1A_PASS checks=1096` |
| 场景接线审计 | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| 代码几何护栏 | `CHECK_NO_CODE_GEOM_PASS files=3 hits=194 baseline=194` |
| `--p1perf` | `frame_ms=36.55 dc=1224 prim=1797374 vram=1933 (tex 1755 / buf 54)` |
| `tools/perf_regression.ps1 -Runs 3` | `PERF_GATE_PASS median=35.29ms base=33.68ms +4.8% dc=1224 prim=1797374 vram=1933MB` |

## 六、验收图（`--p1g-shot` 五机位，附四张）

`--p1g-shot` 会覆盖 S20 已入库的 `reports/p1g-g*.png`，本轮把新图另存为 `s23-cls-g*.png` 后
用 `git checkout --` 还原了 S20 原图，避免旧里程碑证据被悄悄换掉。

- `reports/s23-cls-g1-door-0910.png`：日景东门口向西——课桌木纹/铁架、黑板、公告板、挂钟、吊灯全部有图。
- `reports/s23-cls-g2-podium-0912.png`：讲台回看——黑板/投影幕/书柜/清洁柜、桌面木纹与墙裙分色正常。
- `reports/s23-cls-g4-window-1200.png`：南立窗外看内——清玻仍透明（BLEND 口径未被图集覆盖），
  窗内桌椅可见。
- `reports/s23-cls-g5-night-2100.png`：21:00 夜景——吊灯匀光板暖白自发光、黑板板书可读。

## 七、问题与风险

1. **`--no-tex` 后 `baseColorFactor` 变 0.8 灰**：glTF 导出器在没有贴图时写回默认灰。cls 侧全部由
   图集/自发光材质覆盖，不受影响；但后续若有人直接在编辑器里看 GLB，会看到灰模，属预期。
2. **`cls_lamp_shade` 双面性**：Blender 材质是 `use_backface_culling=False`（GLB `doubleSided=true`），
   而运行期克隆口径本来就是单面（`Solid` 默认 Back）——本轮沿用旧口径，未改变观感；若以后灯罩
   内壁穿帮，需单独给它 `AtlasAsset(doubleSided: true)`。
3. **`.import` 文件是生成物**：`git stash` A/B 期间 Godot 重写了 25 个 `*.glb.import`，导致
   `stash pop` 被挡；处置是 `git checkout --` 丢弃这批生成改动后再 pop。后续做同类 A/B 要先
   把 `.import` 视为可弃生成物。
4. **共享图集是单点**：cls 的 25 件从此都依赖 `assets/art/textures/cls/cls_{trim,orm,normal}.png`
   与 `ClassroomTextureDir` 常量；改图集路径/删图会让整间教室变白模（不会崩，`AtlasAsset` 返回
   空贴图材质）。改动这三张图等于改全部 cls 资产，需整批重导验收。
