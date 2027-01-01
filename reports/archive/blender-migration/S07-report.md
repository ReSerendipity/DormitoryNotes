# S07 · 水房 + 门厅走廊小件 + 集成报告（2026-11-29）

## 一、结论

- hall kit 7 件 glb 全部建模 → 导出 → `check_glb` PASS，已落位进场景：
  - **水房**：3 台盥洗柜代码盒 → `hall_sink_trough`（长条水槽，3 位合一）+ `hall_faucet` ×3 + `hall_pipe_set`（立管/横管/卡箍）；交互节点 `Dorm2F_Water_Cabinet_i`（3 个 `World.Washbasin`）原位/提示不变。
  - **2F 走廊**：西端公告板两盒（`CorridorBoard_Frame/_Paper`）→ `hall_notice_board` 一件（主名保留 `CorridorBoard_Frame`）；楼梯双侧栏板斜盒 → `hall_stair_rail` ×6（每侧 3 段拼接，坡度 bake 在资产里），碰撞盒 `Dorm2F_Rail_{i}_Body` 原样保留。
  - **1F 门厅**：隔墙（面 z=-82.2）新增 `hall_mailboxes`（3×4 信箱墙，落地）+ `hall_fire_hydrant`（消防栓箱，壁挂底 0.6）。
- 四门禁全绿（与开工前基线同口径）：
  | 门禁 | 基线（本会话开工前实测） | S07 后 |
  |---|---|---|
  | `dotnet build` | 0 错 / 36 警告 | **0 错 / 36 警告** |
  | `dotnet test` | 602 通过 | **602 通过** |
  | `--headless` 自检 | `SPIKE_PASS built=1925` / `P1A_PASS checks=1093` | **`SPIKE_PASS built=1935`** / `P1A_PASS checks=1093` |
  | `-- --audit` | `checks=210 na=1 failures=0 groups=48/48` | **`checks=210 na=1 failures=0 groups=48/48`** |
- 取证机位 `--p1h-hall` 四机位已出图（`reports/p1h-h1..h4-*.png`），另附一张既有缺陷诊断图（见 §五.6）。
- 未 commit / 未 push（工单红线：收尾停住等验收）。

## 二、新资产

源文件：`art/src/hall/hall.blend`（7 个 collection，pivot 底面中心、正面 -Z=Godot -Z）；
导出器：`art/tools/export_hall.py`（复用 `export_kit.py`）；贴图：`assets/art/textures/hall/hall_{trim,orm,normal}.png`（2K，`gen_hall_textures.py` 生成）。
atlas 分 5 区：`red` 红漆 / `chrome` 镀铬 / `wood` 木纹 / `paper` 纸面 / `steel` 灰钢（玻璃件走独立半透明材质，UV 复用 chrome 区）。

| 件 | 实测尺寸 X×Y×Z (m) | tris | 材质槽 | 碰撞盒 | tex-max | glb |
|---|---|---|---|---|---|---|
| `hall_sink_trough` | 3.400 × 0.850 × 0.550 | 780 | 1 | body 3.40×0.85×0.55 @[0,0.425,0] | 2048 | 1.75 MB |
| `hall_faucet` | 0.113 × 0.341 × 0.195 | 432 | 1 | 无（装在槽上） | 1024 | 1.02 MB |
| `hall_pipe_set` | 3.454 × 1.605 × 0.110 | 440 | 1（单 mesh） | 无（贴墙） | 2048 | 1.74 MB |
| `hall_notice_board` | 1.500 × 1.000 × 0.083 | 612 | 1×4 mesh（含玻璃） | 无（壁挂） | 1024 | 1.05 MB |
| `hall_mailboxes` | 1.300 × 1.500 × 0.196 | 540 | 1×3 mesh | body 1.30×1.50×0.20 | 1024 | 1.06 MB |
| `hall_fire_hydrant` | 0.700 × 0.900 × 0.240 | 452 | 1×5 mesh（含玻璃） | body 0.70×0.90×0.23 | 1024 | 1.03 MB |
| `hall_stair_rail` | 1.021 × 1.917 × 0.110 | 400 | 1（单 mesh） | 无（碰撞留代码盒） | 2048 | 1.74 MB |

`check_glb` 逐件 PASS（ROOT/CAMERA/LIGHT/TRIS/MATERIAL/PIVOT/SIZE/ORIENT 全绿）；日志 `_s07_*`。
倒角：大件 0.008（占最小边 ≤30%），薄片（信报箱门/投信口/标签、玻璃、栓箱框条）按 `min(size)*0.3` 自动收窄或取 0，属有意取舍（与 S05/S06 同口径）。
贴图边长按 PIPELINE §5：最大边 >1.5 m（水槽/管路/扶手）用 2048²，其余 1024²。

## 三、集成改动

### `src/CampusSpike.cs`

1. **`BuildDormWaterRoom`**：删 3 组 `CabinetBody/Counter/Bowl/Tap` + `CabinetBody_Body` 碰撞（15 节点），改为
   - `Dorm2F_Water_SinkTrough`（`(cx, floorY, farZ)` = (23.05, 3.0, -79.6)，yaw 0）+ `AttachHallColliders`（body 挡人）；
   - `Dorm2F_Water_Faucet_0..2`（x=21.75/23.05/24.35，`y=floorY+0.85` 坐槽后沿，z=farZ+0.24=-79.36，yaw 0，出水口朝北向人）；
   - `Dorm2F_Water_PipeSet`（`(cx, floorY, -79.37)`，立管在西端，横管沿后墙过三龙头上方）。
   - `BuiltCount += 17 → 19`：房壳1 + 墙裙3（源仓段数口径）+ 水槽1 + 龙头3 + 管路1 + 洗衣盆1 + 门套4 + 晾衣绳4 + 门牌1。
   -  docstring 补 S07 说明；`Dorm2F_Water_Cabinet_i` 的 `Position`/`PromptText` 一字未动（AUD-301、P1a 洗漱交互按名找）。
2. **`BuildDormInterior`**：
   - 公告板 → `InstantiateHallAsset("hall_notice_board", corridorTrim, "CorridorBoard_Frame", (6.35,3.95,-83.1), yaw -90)`；删除 `_Paper` 盒；删局部变量 `boardFrameMat/boardPaperMat`。
   - 楼梯栏板：视觉盒 `Dorm2F_Rail_{i}` 删除，改为每侧 3 段 `Dorm2F_RailSeg_{side*3+s:00}`，根点位 `railStart + railDelta*(s+0.5)/3`（z=-83.9/-82.7），坡度由资产自带（41.76°），不再旋转实例；`Dorm2F_Rail_{i}_Body` 碰撞盒与 `railCenter/railRot/railLen` 计算原样保留。
   - `BuiltCount += 3 → 7`（楼梯本体 1 + 扶手段 6）；删 `railMat` 局部变量。
3. **`BuildGroundFloorInterior`**：新增 `Hall_Mailboxes`（(12.0, 0, -82.10)，yaw 180 朝门厅）+ `Hall_FireHydrant`（(16.0, 0.6, -82.08)，yaw 180），各挂 `AttachHallColliders(useBoxNames:true)`；`BuiltCount += 2 → 6`。
4. **装配工具**：新增 `src/World/HallAssetKit.cs`（`InstantiateHallAsset` 剥 Godot glTF 外套层 → 单件 root 为 MeshInstance3D；`ApplySharedHallMaterial` 走 `GeometryKit.SharedClone("HallAsset_<asset>")` 满足 AUD-541；`LoadHallColliders/AttachHallColliders` 读 `.colliders.json`）。dorm 既有路径零改动。
5. **`src/Audit/SceneWiringAudit.cs`**：AUD-285 判据按资产化更新——「`Dorm2F_RailSeg_` 计 6 段且源网格来自 `models/hall/`」+ 碰撞盒 4.129×1.0×0.06 / rotZ 41.76° 判据原样；AUD-521 扶手项由「`Dorm2F_Rail_0/1` 存在」改为「`Dorm2F_RailSeg_` = 2 侧 ×3」。断言总数仍 210（一换一，未新增未放宽碰撞判据）。
6. **`README.md`**：新增 S07 条目；Blender 源文件计数 0 → 4（cls/dorm/hall/_sample）。
7. **`src/P1hHallShot.cs`**（新增）+ `CampusSpike` 注册 `--p1h-hall` 分支（dev-only 自装最小运行栈，与 `--p1g/--p1d` 同款）。

未动：相机机位（无）、S04 教室 15 件（无引用）、S08 及以后（无）、dorm/cls 资产与 `BuildDormRoom203`、`TB1Corridor_*`/`Guard_TB1_*`、语义区/锚点/灯光/交互脚本。

## 四、取证机位（`--p1h-hall`）

| 图 | 时刻 | 机位 | 内容 |
|---|---|---|---|
| `p1h-h1-waterroom-0920.png` | 09:20 | (23.05, 3.95, -81.40) yaw 180 | 水房内向南：长水槽 + 3 鹅颈龙头 + 后墙立管/横管/卡箍 |
| `p1h-h2-corridor-board-0922.png` | 09:22 | (12.00, 3.95, -83.00) yaw 90 | 2F 走廊向西：西端公告栏（木框+玻璃门+锁） |
| `p1h-h3-stair-rails-1500.png` | 15:00 | (14.80, 3.95, -83.30) yaw 90 pitch -0.12 | 楼梯段俯视：双侧 `hall_stair_rail` 各 3 段拼接 |
| `p1h-h4-hall-props-0928.png` | 09:28 | (14.20, 2.00, -79.50) yaw 0 pitch -0.18 | 1F 门厅向北：信箱墙（x=12）+ 消防栓箱（x=16）同框 |

预览图（每件 front/side/iso）：`reports/archive/blender-migration/previews/S07/<件名>/preview_*.png`（21 张）。

## 五、偏差与遗留

1. **水房布局口径变更**：旧代码为源仓直译的 **3 台独立盥洗柜**（AUD-301 注释亦如此），并无「长条水槽」盒体；按 S07 提示词以 **1 条长水槽（3 位合一）+ 3 龙头** 替换。3 个交互节点位置/提示保持不变，功能等价；如验收要求保留三柜并列形制，可回退本节替换（资产可复用）。
2. **管路为新增**：旧代码水房无任何水管盒体（审计清单里的「管」无对应实现），`hall_pipe_set` 走向按现场自定（贴后墙、立管在西端、横管过三龙头上方，标高 y≈4.55）。若后续拿到源仓管线路径需重对。
3. **信箱/消防栓箱为新增落位**：旧代码无对应盒体（不在任何 Build 函数内），按提示词置于 1F 门厅隔墙（z=-82.2）：信箱落地 x=12、栓箱壁挂 x=16（箱内栓口 ≈1.2 m，贴近源仓 1.1 m 口径）。两者均带碰撞（信箱按「必须可挡人」，栓箱一并给）。
4. **公告板由两盒并一件**：`CorridorBoard_Paper` 删除、玻璃/纸面并入 glb，主节点名 `CorridorBoard_Frame` 保留（无审计/交互按名引用，已全仓 grep 确认）。
5. **扶手由整块斜板改 6 段拼接**：AUD-285 / AUD-521 判据随之改口径（碰撞盒尺寸、角度、端部不侵门洞的判据全部原样保留）；视觉分段处可见约 1–2 cm 级接缝（证据图 h3），如需更整可改 2 段/侧。
6. **既有缺陷观测（非本批次引入，未修）**：2F 走廊近楼梯口地面有一条深色斜带（约沿 x∈[11,14]、z≈-82.4 一带），09:26 与 15:00 两个时刻位置不变。诊断：临时关闭 hall 扶手资产后仍在（`reports/p1h-diag-norails-topdown.png`，鸟瞰），逐 mesh dump 排除了 `StairRampVis`(vis=False)、Slab/Step 等候选；疑为既有楼板拼缝/孔洞露底，**不属于 S07 范围**，登记待后续批次核查。
7. **贴图与体积**：7 个 glb 各自内嵌同一套 hall 图集（单件约 1.0–1.75 MB，合计约 9.4 MB），共享材质实例化已在 `ApplySharedHallMaterial` 做（渲染合批），贴图去重留后续统一处理（与 S05/S06 同遗留）。
8. **Godot import**：`assets/art/models/hall/*` 首次加载前执行过 `--import`；`.import` 与导出的 `<件>_hall_*.png` 随资产入库。

S07_DONE
