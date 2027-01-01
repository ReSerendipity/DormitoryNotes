# S08 · 学生校服（废 ribbon，改 Blender 建模）（先读 `PIPELINE.md`）

## 目标

用 Blender 建 3 套校服（夏/秋/体育），贴壳蒙皮到 Kenney 学生骨架，替掉 `src/NPC/UniformVariants.cs` 的运行期 ribbon 方案（裤侧白条那条路已判废）。门禁全绿 + 人群取证图。

## 前置

S00 完成。先读：
- `src/NPC/UniformVariants.cs`（现在怎么在 body 上重建 surf 4）；
- `assets/art/models/students/character-a.fbx` 的骨架层级与单位（用 Blender 打开看，导出前必须确认尺度）；
- `src/CampusSpike.cs` 的 `BuildCrowdStudent` / `BuildNamedStudent`（模型怎么挂、动画怎么播）。

## 造型要求

- 基准网格：`character-a`。校服做成**贴壳（shrinkwrap 0.5–1 cm 偏移）**，不要重拓扑身体。
- 骨骼名、bind pose、单位必须与 Kenney FBX **完全一致**；导出前 `Ctrl+A`，不做非均匀缩放。
- 3 套：
  - `uni_summer.glb`：短袖衬衫+裤（**白条做几何**：裤侧 1.2 cm 宽压条，微凸 2 mm）；
  - `uni_autumn.glb`：长袖+外套（拉链/扣子几何化）；
  - `uni_pe.glb`：运动服（肩部/裤侧双白条）。
- 每套 ≤3.5k tris，1 个材质（共用 `assets/art/textures/npc/npc_uni_atlas.png` 2K）。
- 导出：单 mesh + 同一 Armature，`+Y Up`，Tangents 开；glb 里**只含衣服**（不含身体、不含动画）。

## 集成

1. 新增 `src/NPC/UniformMeshes.cs`：按学生性别/款式加载 `uni_*.glb`，实例化后把 `MeshInstance3D.Skeleton` 指向学生现有 `Skeleton3D`（骨骼名一致即可复用动画），材质用共享实例。
2. 删除 `UniformVariants.cs` 的 ribbon 重建路径与其调用点；相关审计/自检条目按实测改口径（写实测值，不许 skip）。
3. 蒙皮网格仍**排除在合批之外**（AUD-541 口径：`Skeleton` 非空不参与合批）。
4. 人群取证：复用 `--p22-crowdperf` 机位与 `--p1g-shot` 不影响；补 2 张近景（3 名学生正面/侧面）到 `reports/archive/blender-migration/previews/S08/`。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿（删掉的 ribbon 测试同步删/改）
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0（AUD-541 不许因蒙皮新增红项）
```

+ 走/站/起立三种姿态下**无穿插**（截图或短视频为证，报告里写检查方法）。

## 禁止

- 改学生模型本体、骨骼、动画 clip。
- 用贴图假装白条（已判废）。
- 让衣服参与静态合批。
- 蒙皮权重直接 copy body 全身（必须只绑衣服覆盖的骨骼，其余留空）。
