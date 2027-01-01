# S21 · 操场/校园道具批（长椅 / 垃圾桶 / 旗杆基座 + 旗面 / 道闸）

> 归属：P1-2「代码几何 → Blender 件」第 ② 批（原计划「看台/跑道弧段」在代码里不存在，改打道具）。
> 一句话：**19 处代码盒体换成 5 件 GLB（prop kit）**，`CampusSpike.cs` 205 → 186，全局 **217 → 198**；
> 顺手把审计 AUD-716 的「null==null 假绿」堵掉，并把 S20 的「每件 GLB 各带一份图集」显存坑
> 在导出器层面根治（`export_kit.py --no-tex`）。

## 一、范围与落位（代码优先，尺寸照旧代码）

| 资产 | 替掉的代码盒体 | 落位 | 关键约束 |
|---|---|---|---|
| `prop_bench` | 每张椅 8 个 Box（Seat/4 板条/靠背/背下板/两腿/两臂）×6 | `Bench_0..5`（6 处） | `Bench_` == 6（AUD-522）、`Bench_0=(-6,0,-86) yaw180`（AUD-523）、铁件名 LegL/LegR/BenchArm_L/R（AUD-716）、`SeatBody` 碰撞 6 个（AUD-527） |
| `prop_trashcan` | 每桶 5 个 Box（Body/Lid/Slot/2 箍）×5 | `TrashCan_0..4` | `TrashCan_` == 5（AUD-524）、`TrashCan_0=(3.5,0,-2)`（AUD-525）、`TrashBody` 5 个 |
| `prop_flag_base` + `prop_flag` | 基座 1 + 旗面 7 段 | `Flagpole`（1 处） | `Flagpole=(-17.5,0,-30)`、`pole/Pole` 仍是 `CylinderMesh h=11 r=0.16`（AUD-526，**杆/球/绳留代码**） |
| `prop_park_gate` | 道闸 4 个 Box | `ParkingLot/ParkGate`（1 处，4 件套） | `ParkingLot` 子树 `ParkGate_` 前缀 == 4（AUD-618c） |

19 处 = 长椅 8 + 垃圾桶 5 + 旗杆基座/旗面 2 + 道闸 4。碰撞一个没动：坐面/桶身/旗杆碰撞仍是
`GeometryKit.StaticBox`，道闸本就无碰撞（车辆动线开放）。

## 二、资产侧

- `art/tools/prop_atlas.py`：2 行 × 4 列八区图集（wood / iron / paint / wood_dark / white /
  concrete / red / steel），色值直接取旧代码 `Solid(...)`：
  BenchWood 0.45/0.34/0.24、iron 0.235/0.245/0.255、paint 0.25/0.30/0.28、wood_dark 0.30/0.22/0.15、
  white 0.90/0.90/0.875、concrete 0.55/0.55/0.52、red 0.70/0.12/0.12、steel 0.66/0.67/0.69。
- `art/tools/gen_prop_textures.py` → `assets/art/textures/prop/prop_{trim,orm,normal}.png`（2048²，
  三图 PBR，走既有 VRAM 压缩口径；不属于 `AC_*` 六张无损名单）。
  踩坑：`steel_layer` 的 height 是 `(h,1)`，`np.gradient` 报 "Shape of array too small"，
  加 `+ 0.0 * u` 广播解决。
- `art/tools/build_prop.py` → `art/src/prop/prop.blend`。5 个 builder，**合成后 14 个 mesh**：
  - bench 5：`LegL`（含并入的 Iron_BackLeg/Rail/BackPost）、`LegR`、`BenchArm_L`、`BenchArm_R`、`BenchWood`（座板 4 + 靠背 3 + 扶手 2 + Seat 合成 1 件）；
  - trashcan 2：`CanBody`（桶身 + 盖）、`CanTrim`（投口 + 两道箍）；
  - flag_base 2：`FlagBase`（方台 + 压条）、`Collar`；
  - flag 1：`Flag`（2.04 × 1.30 波纹布，贴杆边 x=-1.02，顶 10.65 / 底 9.35，solidify 0.012）；
  - park_gate 4：`ParkGate_Base`、`ParkGate_Post`（立柱 + 机箱 + 配重）、`ParkGate_Arm`、`ParkGate_Strip`（红条 + 两道红箍）。
  三角面合计 ~4,888。
- `export_kit.py` **新增 `--no-tex`**：`export_image_format='NONE'`，GLB 不烘贴图。prop kit 在运行期
  用共享图集材质覆盖，所以每件 GLB 自带的贴图纯属浪费——S20 的显存坑就是它造成的。
  5 件 GLB 体积 1.65/1.53/1.54 MB → **131/18/63/56/31 KB**。

## 三、代码侧

- `GeometryKit.AtlasAsset(name, albedoPath, ormPath, normalPath, uvScale?, doubleSided?)`：新原语，
  进 `SolidCache`，AUD-541 认共享。
- 新文件 `src/World/PropAssetKit.cs`：`InstantiatePropAsset(stem, parent, name, pos, yaw, metal, metalPrefixes)`
  + `ApplyPropMaterials`（按节点名前缀分流：铁件 → 传入的 `MetalWear` 共享实例；`Flag*` → 双面图集；其余 → 图集）。
  **整个 kit 只加载一份 2048 图集**（`PropAtlas` / `PropAtlasCloth` 各一个实例）。
- 四处接线：`BuildBenches` / `BuildTrashCans` / `BuildFlagpole` / `BuildParkingLot`；道闸新增
  `ParkGateMetalWear`（MetalWear，sampleIronPaint:false，wear 0.30 / rough 0.48 / metal 0.40）。
- 新增验收机位 `src/S21PropShot.cs`（`--s21-shot`，6 机位，独立取证相机 + look-at，玩家不挪位）。

## 四、验收中发现并修掉的四个问题

1. **AUD-716 判红（长椅铁架 0/24）**：GLB 化后铁件挂在 `BenchBody` 子树里，而审计按
   `Bench_0.GetNodeOrNull("LegL")`（直接子节点）取材质 → 拿不到；更糟的是计数分支
   `MaterialOverride == benchMetal` 在两边都是 null 时会凑出 24/24 的**假绿**。
   修法：取材质/计数都改走 `FindNodeByName`（递归），并显式要求 `benchMetal != null` 才计数。
   **判据语义没放宽**（仍是「铁件必须拿共享 MetalWear + 噪声绑定」），只是跟上资产化的节点层级。
2. **垃圾桶整体悬空 0.43 m**：`add_tapered_box(...)` 的 `loc` 是**底面高度**，我按「中心」传了 0.43。
   GLB 里 Body 的 AABB 是 y 0.43–1.29，实拍就是浮在半空。修成 0 后 `minY=0`。
3. **道闸抬杆悬空**：立柱只做了 1.15 m，而抬杆口径是 y=1.45（旧代码同高）→ 杆和柱之间空 0.3 m。
   立柱改 1.55 m（中心 0.775），杆穿过柱顶。
4. **draw call 反向上涨 / 显存反弹**：
   - 初版 bench 20 个 mesh ×6 张 = 120 dc（原 8 Box ×6 = 48），dc 1329 → 1360；
     合成后每张椅 5 件（30 dc），垃圾桶 2 件（10），旗杆 2 + 1，道闸 4 → **dc 1226**（比基线还低 103）。
   - 初版 GLB 各自烘一份图集，PC vram 2235 → **2537 MB**（+302）；`--no-tex` + 运行期共享材质后
     → **2284 MB**（相对 S20 只多一份共享 2K 图集 ≈ +49 MB）。

## 五、门禁（2026-12-03 本机）

| 项 | 结果 |
|---|---|
| `dotnet build` | **0 error / 38 warning**（与基线同） |
| `dotnet test`（单元） | **605/605** |
| headless `SPIKE_PASS` | `built=1893 waypoints=5 walked=101.3m on_floor=True`（道闸计数口径仍 +5） |
| `DORM2F_WALK` | `4/4 fell=False` |
| `P1A_PASS` | `checks=1096` |
| `SCENE_AUDIT` | **`PASS checks=219 na=1 failures=0 groups=48/48`** |
| codegeom 护栏 | `CampusSpike 205 → 186`、全局 `217 → 198`，`BASELINE_WRITTEN hits=198` + `CHECK_NO_CODE_GEOM_PASS` |
| `--p1perf`（21:30 夜主楼机位，240 帧） | `frame_ms=31.19 dc=1226 prim=1,799,732 vram=2284 MB (tex 2106 / buf 54)` |

> frame_ms 只跑了一次，31.19 与改前的 31.87/34.59 都在 Arc 集显噪声里（S20 三跑 33.24–36.89）；
> 这一批的确定性收益是 **dc −103、prim 持平、vram 只 +49 MB**，帧时定性为「不劣化」。

## 六、验收机位（`reports/s21-*.png`，`--s21-shot`）

| 图 | 内容 |
|---|---|
| `s21-bench-row-1300.png` | 湖岸两张长椅同框（座板/靠背/铁架/扶手完整，落地无悬空） |
| `s21-bench-close-1302.png` | 单张长椅 3/4 近景 |
| `s21-bench-iron-1304.png` | 铸铁腿/横撑落地处特写（磨损 shader 生效） |
| `s21-trashcan-1306.png` | 垃圾桶（上口外扩、盖、两道箍，落地） |
| `s21-flag-1308.png` | 旗杆 + 基座 + 波纹旗面（仰视） |
| `s21-gate-1310.png` | 停车场道闸（底座/立柱/机箱/抬杆红条） |

机位踩坑：09:00 湖岸长椅全在宿舍楼影子里（首拍发黑），统一改 13:00；第三人称本体挡道具，
改用独立取证相机 + `LookAt`；机位别落在湖面/楼体里（首轮两次穿模）。

## 七、风险与后续

- **旗面**是双面图集材质（`PropAtlasCloth`，`doubleSided`），风暴天摆动仍是代码旋转整件，
  没有做布料；观感是「整幅硬布」，比旧 7 条盒子好但不如真布料。
- **道闸铁件**用自己的 `MetalWear` 实例（不与路灯/长椅共享），审计只钉长椅与路灯，
  这里属于观感件；若以后要统一，改 `ParkGateMetalWear` 的 key 即可。
- 图集是**一张 2048² 共用**，后续再往 prop kit 加件（如栏杆/指示牌）不用再涨图；
  但新增件必须落在八区语义内，否则要扩 atlas 并重跑 `gen_prop_textures.py`。
- P1-2 剩余：宿舍 2F（21 处）、`BuildPlayground` 6 处与 `BuildOutsideRing` 9 处地面薄板（判定低收益）、
  立面 `Vis_*` 37 处（多为调过的视觉补丁，风险高）。
