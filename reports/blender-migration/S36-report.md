# S36 — 宿舍勒脚 + 门头压梁资产化

> 批次：P1-2 第 36 批（S35 后续）
> 日期：2026-12-04
> 基线：`ba61053`（S35 后，codegeom 84）

## 一、目标与边界

把 `src/CampusSpike.cs` 中 `BuildFacadeTrim` 宿舍分支的 **6 处**源码盒体调用
（勒脚 5 + 门头压梁循环 1，运行时同为 6 个盒）收进
`dorm_plinth_lintel.glb` 的 **6 个 mesh**。

审计耦合核查（`src/Audit/SceneWiringAudit.cs`）：

| 门禁 | 判据 | 是否阻碍 |
|---|---|---|
| AUD-423 | `CountByPrefix("PlinthBand_") == 5` + `Teach1F_ShellCanopy` 在位 | 否，只要保留节点名 |
| AUD-427 | `DoorCanopy_ == 3` && `PorchLintel_ == 2`（教学资产 1 + 宿舍 1） | 否，同上 |
| AUD-429 | 立面细件前缀下零碰撞 | 否，本件 0 collider |
| AUD-541 | 应合批集合全部共享材质 | 否，运行期按名覆盖回 `PlinthBand` / `Parapet` |

不读 `BoxMesh.Size`、不做直接路径取值、无碰撞与行走依赖（勒脚在地面、
压梁贴墙 2.54 m 高）。教学楼（`visualFromAsset`）与食堂（`hasPlinth=false`）
本就不进这条分支，行为不变。

## 二、资产

| 项 | 值 |
|---|---|
| 源文件 | `art/src/site/site_s36_dorm_plinth_lintel.blend` |
| 构建脚本 | `art/tools/build_dorm_plinth_lintel_s36.py` |
| 成品 | `assets/art/models/site/dorm_plinth_lintel.glb`（6 mesh / 72 tris / images=0） |
| 碰撞 | `dorm_plinth_lintel.colliders.json`（0 盒） |
| 导出 | `export_kit.py --only dorm_plinth_lintel --no-tex` |

**只应用 scale，保留 location** 为 glTF 节点 translation（与 S34 同口径）。
GLB 实测节点位移与尺寸逐项对上旧代码：

| 节点 | 尺寸（GLB 实测） | 位移（GLB 实测） | 旧代码值 |
|---|---|---|---|
| `PlinthBand_Dorm_F1` | 9.400×0.600×0.120 | (21.3, 0.3, −78.97) | `segLen=9.4` @ `cx+5.3`, `frontZ=−78.97` |
| `PlinthBand_Dorm_F2` | 9.400×0.600×0.120 | (10.7, 0.3, −78.97) | `cx−5.3` |
| `PlinthBand_Dorm_B` | 20.000×0.600×0.120 | (16, 0.3, −91.03) | `z0−0.03=−91.03` |
| `PlinthBand_Dorm_L` | 0.120×0.600×12.000 | (5.97, 0.3, −85) | `cx−10.03=5.97` |
| `PlinthBand_Dorm_R` | 0.120×0.600×12.000 | (26.03, 0.3, −85) | `cx+10.03=26.03` |
| `PorchLintel_Dorm` | 12.400×0.280×0.450 | (16, 2.54, −78.96) | `lx1−lx0=20×0.62=12.4`, `z1+0.04` |

## 三、接线

`BuildFacadeTrim` 内宿舍分支改为一次实例化 + 按名换材质：

```csharp
if (hasPlinth && !visualFromAsset && tag == "Dorm")
{
    var dormTrim = InstantiateSiteAsset(SiteAssetDir, "dorm_plinth_lintel", parent,
        "Vis_DormPlinthLintel", Vector3.Zero);
    if (dormTrim != null)
    {
        // 5 段勒脚 → PlinthBand；压梁 → Parapet
        OverrideSiteAssetMaterial(dormTrim, "PlinthBand_Dorm_F1", plinthMat);
        ...
        OverrideSiteAssetMaterial(dormTrim, "PorchLintel_Dorm", parapetMat);
    }
}
```

- 根名 `Vis_DormPlinthLintel` 刻意**避开** `PlinthBand_` / `PorchLintel_` 前缀，
  否则递归的 `CountByPrefix` 会多数一个空根。
- 门头压梁的分段循环改为只保留 `BuiltCount` 口径：断点表在宿舍侧
  （`lintelSkipX=null`）恒为 1 段，且 `PorchLintel_` 节点由资产提供。
- 删除随之失效的 `PlinthH` / `PlinthT` 常量。

## 四、计数

- 源码调用：**84 → 78**（−6）；运行时盒：6 → 6 mesh（MeshInstance 数不变）。
- 分文件：`CampusSpike.cs` 77 → **71**、`ClassroomPilot.cs` 6、`PlayerAvatar.cs` 1。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error / 38 warning |
| xUnit | **605/605** |
| `--headless` | `SPIKE_PASS built=1713 walked=101.3m on_floor=True`；`DORM2F_WALK 4/4`、`ROOM_WALK 2/2`、`WATER_WALK 2/2` |
| `P1A` | `P1A_PASS checks=1098` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom` | `hits=78 baseline=78` PASS |

`--headless` 首轮曾停在场景构建后（那次运行与 `dotnet build` 的 DLL 写入竞争，
日志里是 `Cannot instantiate C# script ... CampusSpike.cs`），重跑后正常通过，
非代码问题。

## 六、风险

1. **无像素 A/B**：勒脚位于楼体根部、压梁贴墙，本批没有合适的既有 dev 机位
   （`--p1s27-shot` 只取景水箱/雨棚），未反复盲调机位；等价性以 GLB 节点位移 +
   尺寸逐值核对（§二表）与 AUD-423/427/429/541 为准。
2. 资产缺失时宿舍勒脚与压梁不生成（无代码 fallback），与 S25–S35 同口径。
3. `check_glb` 的 `PIVOT 底面中心` 对本件判 FAIL 属预期：宿舍立面细件按
   **世界坐标烘焙**（与 S29 门廊、S35 教室壳同一口径），根不在原点。
4. 剩余 71 处 CampusSpike 主要是 203/水房墙体与门洞过梁（P1a 直接路径 +
   `BoxMesh` 尺寸）、楼梯/楼板、校门 fallback、发光窗片、地面薄板与屋顶天线，
   按 skill 判定继续留代码或需单独评估。
