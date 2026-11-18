# P9-C2 首收口：校园树（2026-11-18）

> 性质：P9-C 第二批（M7 切片）落地记录。零新增外部资产；复用既有
> `BuildLegacyBarkTree` 的树形与 Bark004 贴图；AUD-710 只钉数量。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §0.0；
> 上一批 [P9-C1 开窗](p9-c1-facade-windows-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 树形复用 | 原 `BuildLegacyBarkTree` 抽成 `BuildTree(parent,name,pos,scale,leaf)`；旧树位置/尺寸不变 | `src/CampusSpike.cs` |
| 新增 10 棵 | 主路两侧 6 棵 + 湖岸 4 棵；位置避开主路/路灯/三栋楼体 | 同上 |
| 叶色两档 | `TreeLeafDark` / `TreeLeafMid` 交替，打破整片同色 | 同上 |
| 碰撞 | 每棵保留 0.3×2.2 树干 StaticBox（与旧树同口径） | 同上 |
| 命名 | `Vis_Tree_00`–`Vis_Tree_09`，不进入既有 `Tree_` 前缀统计 | 同上 |
| 判据 | AUD-710：`Vis_Tree_` 恰好 10 | `src/Audit/SceneWiringAudit.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1065
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=196 na=1 failures=0 groups=48/48
```

## 3. 实拍对照

- `p9-v2-main-road-0710.png`：食堂前广场与主路右侧各有一棵树，打破整片草地/
  水泥路的空；树冠阴影落在地面上。
- `p9-v5-dorm-2300.png`：宿舍楼前两棵树的夜间剪影在画面左右边缘，和路灯暖光
  形成冷暗对比；树干碰撞保留，玩家不会穿树。
- `p9-v3-teaching-1200.png`：教学楼前草地不再是一整块平绿，树冠提供竖向层次。

## 4. 设计口径

1. **复用已验收树形**：不新造低模树，不引外部模型；树干+四层压扁球冠与旧树一致。
2. **位置约束**：与主路（|x|≤3）、路灯（±6.5）、教学楼/食堂/宿舍楼体保持净距；
   新增树全部落在草地，不压步道/广场/停车坪。
3. **确定性**：位置/缩放/叶色全部写死，不用随机数，截图可复现。
4. **语义不变**：树只做视觉与树干碰撞，不挂交互、不影响 NPC 寻路（NPC 走主路）。
5. **计数口径**：`Vis_Tree_*` 独立前缀；旧 `Tree_Legacy_Bark004` 不计入 10 棵。

## 5. 已知项

1. 树冠是 4 个压扁球，近看偏"团块"，缺少枝叶层次；P9-C3 可加 1–2 层小枝或
   换用更细分的低模树，但需另走资产/几何预算。
2. 夜间树冠几乎全黑，和恐怖基调相符，但也可能挡住路灯/门窗视线；若用户觉得
   压抑过头，可把宿舍前两棵移远或缩小（改坐标即可）。
3. 无落叶/季节变化；秋季版本可换叶色材质。
4. 树干碰撞是方盒，贴树走会感到"方"；与旧树同口径，暂不改胶囊。
