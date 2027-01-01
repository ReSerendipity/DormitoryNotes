# S34 — 食堂/宿舍女儿墙 + 压顶资产化

> 批次：P1-2 第 34 批（S33 后续）
> 日期：2026-12-04
> 基线：`f8ddfe7`（S33）

## 一、目标

`Parapet_<Canteen|Dorm>_<F|B|L|R>` 与 `ParapetCap_*` 共 16 个固定盒体。
审计依赖均为**节点名/直接路径/位移**，不读 `BoxMesh` 尺寸：

- AUD-421/422：按前缀数食堂/宿舍女儿墙段数（各 4）；
- AUD-430：按 `parent/ParapetCap_<tag>_F` **直接路径**取节点，读
  `Position.Y`（不是 `GlobalPosition`）与屋顶薄板顶面比较；
- AUD-541：检查立面小件材质是否来自共享材质族。

教学楼由 S11 `teach_slab_edges` 承担，本批不重复处理。

## 二、资产

| 资产 | mesh | 说明 |
|---|---:|---|
| `facade_parapets.glb` | 16 | 两栋各 4 段女儿墙 + 4 段压顶，0 collider |

- 源文件 `art/src/site/site_s34_parapets.blend`；脚本
  `art/tools/build_parapets_s34.py`；`export_kit.py --no-tex`，`images=0`。
- 尺寸/位置照抄旧代码：女儿墙高 0.7 / 厚 0.24，压顶高 0.06 / 外挑 0.07；
  屋顶板外扩 0.8，板顶 = 楼体顶 + 0.6。
- **只应用 scale，不应用 location**：glTF 节点保留原世界坐标 translation，
  保证 AUD-430 读到的 `Position.Y` 与旧 `GeometryKit.Box` 一致。
- 运行期逐件覆盖回共享 `Parapet` 材质，不引入新贴图；零碰撞。

## 三、接线

- `BuildFacadeTrim` 删除女儿墙/压顶 8 处 `GeometryKit.Box` 调用，改为
  每栋一次 `InstantiateSiteAsset("facade_parapets", ...)`，
  根名 `Vis_Parapets_<tag>`。
- 递归收集 GLB 内 mesh：
  - 非本栋 8 件立即 `RemoveChild + Free()`（不能 `QueueFree`，否则同帧审计
    仍能看到另一栋，AUD-421/422 会数到 16）；
  - 本栋 8 件保存/恢复 `GlobalTransform` 后提升为 `parent` 的直接子级，
    保持 `parent/ParapetCap_<tag>_F` 路径与原位移；
  - 空根 `QueueFree`。
- 删除随之失效的 `ParapetH/T`、`CapH/Over` 常量与 `roofW/roofD/rx*/rz*`
  局部变量；`BuiltCount` 仍按原口径 +12。

数字：`CampusSpike.cs` 85 → **77**；全局 **97 → 89**
（`CampusSpike 77 / ClassroomPilot 11 / PlayerAvatar 1`）。
删除 8 处源码调用 = 运行时 16 个盒；`SPIKE_PASS built=1713` 不变。

## 四、验证

- `dotnet build` 0 error；`dotnet test` 605/605；
  `SPIKE_PASS built=1713`、`P1A_PASS checks=1096`、
  `DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2`、`DORM2F_WATER_WALK 2/2`；
  `--audit` `checks=219 na=1 failures=0 groups=48/48`（含 AUD-421/422/430/541）；
  `check_no_code_geom` `hits=89 baseline=89`。
- 等价证据：16 个节点名/父级/translation 保留，AUD-430 的 `Position.Y`
  判据直接覆盖压顶高度；AUD-541 覆盖共享材质。
- 未做像素 A/B：女儿墙位于屋顶边缘且大部分被楼体/视角遮挡，
  本批以节点位移 + 审计 + 行走结果作为等价依据。

## 五、风险

1. 资产缺失时食堂/宿舍女儿墙与压顶不生成，其余立面不受影响；与 S25–S33 同口径。
2. GLB 内 16 件共用一个场景，先实例化的一栋会释放另一栋的 8 个 mesh；
   实现依赖 `Free()` 立即移出树，后续若改成延迟释放会打红审计计数。
3. 剩余 77 处 CampusSpike 主要是 203/水房墙体与门洞过梁、楼梯/楼板、
   校门 fallback、操场/外环地面薄板、发光窗片，继续按直接路径与
   `BoxMesh` 尺寸依赖筛选，不为凑数动审计钉死件。
