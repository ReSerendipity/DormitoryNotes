# S33 — 四块楼名匾背板资产化

> 批次：P1-2 第 33 批（S32 后续）
> 日期：2026-12-04
> 基线：`2e4df75`（S32）

## 一、目标

`NamePlaque_Teach/Canteen/Dorm/Lib` 四块背板是固定尺寸盒体；AUD-428 只要求
`NamePlaque_<楼>` 节点与对应 `PlaqueText_<楼>` Label3D 同时存在，
不读 `BoxMesh` 尺寸，也没有 P1a 直接路径/碰撞依赖。

本批只替换**背板**，所有文字标签（`PlaqueText_*` / `LibrarySign`）保留。

## 二、资产

| 资产 | mesh | tris | 坐标 |
|---|---:|---:|---|
| `facade_name_plaques.glb` | 3 | 18 | campus 世界坐标，原点 pivot |
| `lib_name_plaque.glb` | 1 | 6 | 图书馆 root 局部坐标 |

- 源文件 `art/src/site/site_s33_name_plaques.blend`；脚本
  `art/tools/build_name_plaques_s33.py`；`export_kit.py --no-tex`，`images=0`。
- 尺寸/位置照抄旧代码：
  - Teach `2.06×0.85×0.06` @ (−14, 3.6, −53.96)；
  - Canteen `1.54×0.85×0.06` @ (18, 1.6, −39.96)；
  - Dorm `2.06×0.85×0.06` @ (16, 5.1, −78.96)；
  - Lib `0.06×0.85×2.1` @ 局部 (5.53, 7.4, 0)。
- 运行期统一覆盖回共享 `BoardFrame`，不引入新贴图；零碰撞。

## 三、接线

- `BuildFacadeDetails` 末尾一次实例化 `facade_name_plaques`；
  `NamePlaque_Teach` 从 campus 根移到 `FacadeDetailsTeach`，
  移动前后保存/恢复 `GlobalTransform`，保持既有树路径。
- `BuildFacadeTrim` 删除 `plaqueW` 推导与背板 Box，只保留 Label3D。
- `BuildLibrary` 用 `lib_name_plaque.glb` 替换 `NamePlaque_Lib`。

数字：`CampusSpike.cs` 87 → **85**；全局 **99 → 97**
（`CampusSpike 85 / ClassroomPilot 11 / PlayerAvatar 1`）。
运行时 4 个 plaque 节点仍在，`SPIKE_PASS built=1713` 不变。

## 四、验证

- `dotnet build` 0 error；`dotnet test` 605/605；
  `SPIKE_PASS built=1713`、`P1A_PASS checks=1096`；
  `--audit` `checks=219 na=1 failures=0 groups=48/48`（含 AUD-428）；
  `check_no_code_geom` `hits=97 baseline=97`。
- 视觉等价以尺寸/位置逐值核对 + AUD-428 存在性为准；未新增机位截图
  （匾额位置高、文字 Label3D 未动，全景像素差主要来自云层/NPC）。

## 五、风险

1. 资产缺失时四块背板不生成，Label3D 仍在；与 S25–S31 同口径。
2. `NamePlaque_Teach` 的父级变为 `FacadeDetailsTeach`，与旧路径一致；
   其余两块在 `FacadeDetails` 下，Lib 在图书馆 root 下。
3. 剩余 85 处 CampusSpike 主要是墙体/楼板/踏步、校门 fallback、
   地面薄板与发光窗片，后续需继续按直接路径与 BoxMesh 依赖筛选。
