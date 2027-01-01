# S22 · 宿舍 2F 生活件批（洗衣盆 / 晾衣绳 / 值日角）

> 归属：P1-2「代码几何 → Blender 件」第 ④ 批（宿舍 2F）的**第一小批**——先动道具类，
> 建筑壳（楼板/墙/踏步/墙裙）单独判过，见 §七。
> 一句话：**9 处代码几何换成 3 件 GLB**（进 S21 的 prop kit，共用同一张 2048² 图集），
> `CampusSpike.cs` 186 → 182，全局 **198 → 194**；顺手修掉三处旧摆位错误（盆埋进前墙 0.16 m、
> 盆与长条水槽相交 0.18 m、晾衣布悬在绳下 0.10 m）。

## 一、范围与落位（代码优先，尺寸照旧代码）

| 资产 | 替掉的代码几何 | 落位 | 关键约束 |
|---|---|---|---|
| `prop_laundry_tub` | `Cylinder("TubBody", h0.42 ⌀0.92)` ×1（实心圆柱，盆口是实心圆面） | `Dorm2F_Water_LaundryTub` (25.15, 3.00, -80.65) | `LaundryTub` 类型恰 1（AUD-301）；`TubBody_Body` 仍是 `CylinderShape3D r0.46 h0.42`，只是本地 y 挪到 0.21（pivot 由中心改底心） |
| `prop_clothesline` | 2×`Cylinder`（立柱 ⌀0.06×1.6）+ `Box` 绳 + `Box` 布 = 4 | `Dorm2F_Water_LineRig` (20.95, 3.00, -81.00) | 立柱间距 1.1、绳 y=+1.55、布 0.5×0.6（全按旧代码数值） |
| `prop_duty_set` | 2×`Cylinder`（柄 ×2 重影）+ `Box` 刷头 + `Box` 簸箕 = 4 | `DutyCorner` (25.40, 3.00, -87.65) | `Dustpan_Body` 仍是 `StaticBox 0.34×0.12×0.30` 原位（交互命中体）；`DutyStation_203` 不动 |

9 处 = 4 个 `GeometryKit.Box`（刷头/簸箕/绳/布）+ 5 个 `GeometryKit.Cylinder`（两根柄、盆、两根立柱）。
护栏只统计 `GeometryKit.Box(`，所以 codegeom 上是 **186 → 182**、全局 **198 → 194**。

## 二、资产侧

- `build_prop.py` 新增 `add_lathe()`：闭合截面 `[(r,z),…]` 绕 Z 旋成封闭壳，
  侧壁按柱面 UV、近水平面按包围盒投影（按面法线主轴投影会在 ±X/±Y 交界翻 UV，盆壁会看出接缝）。
  洗衣盆用它做出「外壁 → 口沿外翻 → 内壁 → 盆底 0.06 厚」的盆壳，替代旧的实心圆柱。
- 三个 builder（同 S21 的 `add_box/add_cyl/join_parts`）：
  - tub 1 mesh `TubBody`：盆壳 + 两只提耳（steel，挪到口沿**外侧** x ±0.4875）+ 盆塞；414 verts / ~812 tris。
  - clothesline 2 mesh：`Dorm2F_Water_LineRig`（两立柱 + 顶横杆 + 绳 ⌀0.016）+ `Dorm2F_Water_LineCloth`
    （前后两片 + 顶折边，顶面 1.56 压住绳 1.55）；392 verts / ~752 tris。
  - duty_set 2 mesh：`BroomHandle_Body`（柄 ⌀0.04×1.2 + 握把套 + 刷头 + 6 条刷毛）、`Dustpan`
    （底板 + 后壁 + 两侧壁 + 前唇，开口朝 -Y）；752 verts / ~1,448 tris。
- 导出沿用 `export_kit.py --no-tex`（S21 立的范式），运行期由 `PropAssetKit.ApplyPropMaterials`
  统一挂 `PropAtlas`——**没有新增图集**，vram 一分不涨。GLB 体积 40 / 48 / 85 KB。

## 三、代码侧

- `BuildDormRoom203`：值日角 4 件代码几何 → `InstantiatePropAsset("prop_duty_set", dutyCorner, "DutyProps", 0, 0)`；
  `Dustpan_Body` 碰撞原位保留。
- `BuildDormWaterRoom`：`TubBody` 圆柱 → `prop_laundry_tub`；晾衣绳 4 件 → `prop_clothesline`；
  同时删掉随之失效的 `ceramicMat` / `steelMat` / `tubMat` 三个局部材质（build 仍 0 error / 38 warning）。
- 新增 `src/S22DormShot.cs`（`--s22-shot`，4 机位，独立取证相机 + look-at）：
  值日角那一张额外挂一盏**只属于截图节点**的 `OmniLight3D`（墙角不在任何走廊灯照距内，
  拍出来是黑块；场景本身零改动，先例见 `P1iUniformShot` 的补光）。

## 四、验收中发现并修掉的问题

1. **洗衣盆埋进前墙 0.16 m**：旧盆心 z=farZ=-79.6，而水房前墙内表面 z=-79.3，r0.46 的盆有 16 cm 在墙里。
   首拍（`s22-tub` 第一版）能直接看到盆壁被墙切开。
2. **洗衣盆与长条水槽相交 0.18 m**：S07 的水槽 3.4 宽（x 21.35..24.75），盆心 x=25.05、r0.46 → 盆左缘 24.59。
   水房净宽 5.3，槽两侧各只剩 0.95，而盆外径 0.92 + 提耳 0.96——**在槽的同一排根本放不下**。
   最终落位 (25.15, -80.65)：离东墙 7 cm、离槽背 0.30 m，盆与槽不再相交，玩家动线不受影响。
3. **晾衣布悬空 0.10 m**：旧代码布高 0.6、中心 y=1.15 → 布顶 1.45，而绳在 1.55，布整个挂在绳下。
   资产里把布顶折边做到 1.56，压住绳。
4. **我自己踩的簸箕偏移**：旧盒 `center y=0.06 / 高 0.12` 是**底面贴地**，我首版按「底 0.06」又抬了 6 cm，
   GLB 探针读到 `Dustpan min y=0.06` 才发现；改回 0 后 `0..0.11`，落在 `Dustpan_Body` 盒内。
5. **盆口是实心圆面**（旧 `Cylinder`）：首版只把圆柱换成「带口沿的桶」，盆里仍是平面；
   改回转壳后盆口内凹 0.39 m，盆塞可见。
6. **提耳首拍像夹在盆里的夹子**：首版把耳放在 x ±0.455（跨在盆壁上），挪到口沿外侧 ±0.4875 后读作提手。
7. **dc 不升反降**：9 个 mesh → 5 个（盆 1 / 晾衣绳 2 / 值日角 2），dc **1226 → 1222**，
   prim 1,799,732 → 1,797,350（−2,382，等于把旧圆柱/盒的面数换成了盆壳）。

## 五、门禁（2026-12-03 本机）

| 项 | 结果 |
|---|---|
| `dotnet build` | **0 error / 38 warning**（与基线同） |
| `dotnet test`（单元） | **605/605** |
| headless `SPIKE_PASS` | `built=1893 waypoints=5 walked=101.3m on_floor=True` |
| `DORM2F_WALK` | `4/4 fell=False`（盆挪位后水房动线未变） |
| `P1A_PASS` | `checks=1096` |
| `SCENE_AUDIT` | **`PASS checks=219 na=1 failures=0 groups=48/48`** |
| codegeom 护栏 | `CampusSpike 186 → 182`、全局 `198 → 194`，`CHECK_NO_CODE_GEOM_PASS hits=194 baseline=194` |
| `--p1perf`（夜主楼机位，240 帧） | `frame_ms=33.03 dc=1222 prim=1,797,350 vram=2284 MB (tex 2106 / buf 54)` |

> frame_ms 两次 32.83 / 33.03，S21 是 31.19，都在 Arc 集显的日内漂移里（S21 报告记的区间 31–35）；
> 这批的确定性收益是 **dc −4、prim −2,382、vram 持平（2284，没新增图集）**。

## 六、验收机位（`reports/s22-*.png`，`--s22-shot`）

| 图 | 内容 |
|---|---|
| `s22-tub-1300.png` | 洗衣盆近景：盆口内凹、口沿外翻、提耳、盆塞；与长条水槽的净距可见 |
| `s22-clothesline-1302.png` | 晾衣绳：两立柱 + 顶横杆 + 绳 + 搭布（布顶压绳，不再悬空） |
| `s22-duty-1304.png` | 203 值日角：扫帚（柄/握把/6 条刷毛）+ 簸箕（钢制开口盘） |
| `s22-waterroom-1306.png` | 水房全景：洗衣盆 vs 长条水槽的净距 + 三龙头/管路 |

机位踩坑：值日角被书桌（桌面顶 3.725）和衣柜（高 2.0）夹在东北角，玩家平视完全看不到，
只能从桌面上方俯拍，且必须补光（补光只挂截图节点）；水房全景第一版把盆裁在画面外，
改用门内向东的 72° 视角才把「盆—槽净距」拍全。

## 七、宿舍 2F 剩下的建筑壳：为什么这批不做

- 楼板 `Dorm2F_Slab_*`、楼梯 `Step_1..11`、门套 `DoorTrim_*`、墙裙 `TileBand_*`、房壳 7 面墙，
  全被审计/P1a **按名钉着几何类型与尺寸**：
  - AUD-283 要求 `Step_1..11` 是 `BoxMesh` 且 `Size.X==0.28 / Size.Z==1.2`、第 11 级顶 2.75；
  - AUD-282 逐块比对楼板视觉盒与碰撞盒尺寸、板面 y=3.0；
  - AUD-521 按名数 `DoorTrim_` 4 件、`TileBand_` 5 条且高 1.5；
  - P1a 直接 `GetNodeOrNull<MeshInstance3D>("…/宿舍楼_F2_RoomL0/Dorm2F_RoomL0_WA")` 取 6 面墙。
  GLB 化要么改名/改类型打红审计，要么用「GLB 网格直接挂成同名子节点」硬凑——而这些都是平面盒，
  换资产只多一圈倒角，dc 一个不省。**结论：留代码**，除非以后愿意先改 AUD 判据。
- 真正还剩的「可资产化」候选只有 203 的 `ExtBed_Kenney` 三层覆层（AUD 要求 ≥2 个可视件，
  可拆 2 mesh 保留）与 1F 前室两面墙（纯平面，收益近零）。

## 八、风险与后续

- 值日角被书桌/衣柜夹住是**源仓摆位**，不是本批引入；要改得动 `DutyCorner` 与家具布局，属玩法/关卡口径。
- 洗衣盆换了落位（−80.65），`LaundryTub` 交互距离按节点原点算，玩家站槽前仍够得着；
  若以后调水房布局，`TubBody_Body` 已跟着节点走，不要再单独挪碰撞。
- 盆/槽净距 0.30 m、盆离东墙 0.07 m：够走人，但拖把桶这类再加大件就没地方了——水房只剩这块空地。
- 图集仍是 S21 那张 2048²（八区），本批三件都落在既有语义区（white/steel/wood/wood_dark），
  后续再往 prop kit 加宿舍小件不需要扩图。
