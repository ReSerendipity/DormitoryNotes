# S39 — 不可达死代码清理（`BuildFacadeTrim` 屋顶天线分支）

> 批次：P1-2 第 39 号（编号在前、落刀在 S40 之后；与 S40 无文件重叠）
> 日期：2026-12-04
> 基线：`7db45ef`（S40 后，codegeom 72）
> 提交：`fd2692f`
> 性质：**删代码**，不新增资产（用户 2026-12-04 拍板「只删不可达死代码」）

## 一、判定依据

`CampusSpike.BuildFacadeTrim` 里这段的守卫条件恒为假：

```csharp
if (roofAntenna && !visualFromAsset)   // ← 三个调用点没有一个能让它为真
```

逐调用点核查（`src/CampusSpike.cs` `BuildFacadeDetails`）：

| 调用 | `roofAntenna` | `visualFromAsset` | 结果 |
|---|---|---|---|
| Teach | `true` | `true`（S11 起走 teach_* 资产） | 条件假 |
| Canteen | `false` | 默认 `false` | 条件假 |
| Dorm | `false` | 默认 `false` | 条件假 |

分支体产出 `RoofAntenna_<tag>_Mast`（Cylinder）+ `Bar`/`Bar2`/`Bar3`
（3 处 `GeometryKit.Box`，护栏计这 3 处）。

审计侧同向：AUD-426 要求 `CountByPrefix(_spike, "RoofAntenna_") == 0`
且 `Teach1F_RoofEquip` 资产在位（`SceneWiringAudit.cs:1465-1469`）——
教学楼天线早已整件收进 `teach_roof_equip.glb`（实测该 GLB 只有
**单 mesh `teach_roof_equip`**，树里根本不存在 `RoofAntenna_*` 子节点）。
也就是说：这段代码既不会执行，执行了反而会打红 AUD-426。

## 二、改动

1. 删除整段 `if (roofAntenna && !visualFromAsset) { ... }`（4 个几何调用 + 1 个
   不可能生效的 `BuiltCount += 4`），留注释说明为何没有代码天线。
2. 删除 `BuildFacadeTrim` 的 `roofAntenna` 形参，并同步三处调用的实参位次
   （`doorHalf, hasPlinth, roofTank, plaqueText, plaqueY`）。
3. 修正两处过期注释：
   - `BuildFacadeDetails` 的 doc 注释原写「天线 4 件/座」「勒脚 14… 天线 4」，
     现改为「屋面天线只有教学楼有，整件由 `teach_roof_equip.glb` 承担」；
   - 教学楼外壳处原写「子节点名 `RoofAntenna_Teach_*` 保持」与实际资产不符
     （单 mesh），改为「整件合成单 mesh，树里不再有 `RoofAntenna_*`」。

## 三、计数

- 源码调用：**72 → 69**（−3）；运行时：**0 个盒变化**（分支从未执行）。
- 分文件：`CampusSpike.cs` 71 → **68**、`ClassroomPilot.cs` 0、`PlayerAvatar.cs` 1。

## 四、验证

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| xUnit | **605/605** |
| `--headless` | `SPIKE_PASS built=1713 walked=101.3m final_pos=(15.327993, 0.85084164, -77.06992) on_floor=True` |
| 行走 | `DORM2F_WALK 4/4`、`ROOM 2/2`、`WATER 2/2` |
| `P1A` | `P1A_PASS checks=1102`（与 S40 后完全一致） |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom` | `hits=69 baseline=69` PASS |

**`built=1713`、`final_pos`、`walked=101.3m` 三个数字逐字不变**，
是本刀「只删不执行的代码、场景产物零变化」的直接证据；
`RoofAntenna` 聚簇从 `--list` 输出中消失。

## 五、风险与后续

1. 无功能风险：删除的分支不可达；若将来真要给食堂/宿舍加天线，
   按 P1-2 既定范式建 teach/site kit，而不是把这段代码盒加回来。
2. 剩余 69 处（`CampusSpike` 68 + `PlayerAvatar` 1）经 S22/S30/S31/S34/S36 与
   本轮复核，**没有再「零判据改动就能降」的靶子**：其余要么是
   AUD-282/283/301/421–430/521/616/706 与 P1a 按名 + `BoxMesh` 尺寸钉死的建筑壳，
   要么是操场/外环/停车场地面薄板与发光窗片（GLB 化不省 dc、颜色反易失准），
   要么是 `BuildSchoolGate` 的资产缺失兜底。
3. 要继续降只有两条路，均需另行拍板：① 重做上述判据（风险是把护栏改成装饰）；
   ② 只做真机侧收益（重出包 + P1-1 复测），不再追存量数字。
