# Blender 资产管线规范 v1（2026-11-28）

> 所有建模会话开工前必读。与 [../modeling-audit-2026-11-28.md](../legacy/modeling-audit-2026-11-28.md) 配套：
> 审查给"迁什么"，本文给"怎么迁"。冲突时以本文为准，本文没写的问用户，不要自创口径。

## 0. 适用

DormitoryNotes（`C:\Users\<user>\repo\DormitoryNotes`）所有**视觉几何**。C# 从此只负责：碰撞体、语义区、锚点、合批、灯光、交互逻辑。

## 1. 环境

| 项 | 值 |
|---|---|
| Blender | `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`（无头：`-b <blend> -P <py> -- <args>`） |
| Godot | `%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe` |
| .NET | 每个 PowerShell 新进程先设 `$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"`，`$env:PATH="$env:DOTNET_ROOT;$env:PATH"`；漏设会导致 Godot 挂死/APK 缺 dll |

## 2. 目录与命名

```
art/src/<kit>/<kit>.blend                  # 源文件，必须入库
art/tools/export_<kit>.py                  # 导出脚本，必须入库
art/tools/check_glb.py                     # 通用校验（S00 建）
assets/art/models/<kit>/<prefix>_<item>_<variant>.glb
assets/art/models/<kit>/<prefix>_<item>_<variant>.colliders.json
assets/art/textures/<kit>/<prefix>_<kit>_trim.png   # 2K atlas
assets/art/textures/<kit>/<prefix>_<kit>_orm.png
```

前缀：`cls_`(教室) `dorm_`(宿舍) `hall_`(门厅走廊) `lib_`(图书馆) `cant_`(食堂) `gate_`(门卫/校门) `teach_`(教学楼) `veg_`(植被) `site_`(场地/市政) `prop_`(通用小件)。

## 3. 变换与尺度

- 1 Blender unit = 1 m，场景单位 Metric、Scale 1.0。
- 导出 **+Y Up**；资产**正面朝 -Z**（Godot 约定），pivot 在**底面中心**。
- 建模前 `Ctrl+A → All Transforms`；**禁止非均匀缩放**（现教学楼靠 `_teachingScaleRoot` 拉 1.25×，资产化时在 Blender 内建实际尺寸，缩放根撤掉）。
- 落位点 = 原点；摆放由 C# 给 Transform3D。

## 4. 几何规格

- 倒角：`Bevel` 宽 0.008–0.015 m、2 段、角度限制 40°，勾 Harden Normals。
- 平滑：`Smooth by Angle` 30–40°；圆弧段数 12–16，禁 subdivision。
- 面数上限（超了先砍再报）：

| 件 | tris |
|---|---|
| 椅 / 桌 | 1.2k / 1.5k |
| 柜 / 黑板 / 讲台 | 1.0k / 0.8k / 1.0k |
| 门 / 窗（单樘） | 1.2k / 1.5k |
| 吊灯 / 路灯 | 2.0k / 1.5k |
| 室内整间套件 | 12k |
| 建筑单体 | 40k |

- 单件独立 collection，命名 `<prefix>_<item>_<variant>`，导出后 root mesh 名 = 文件名。

## 5. 材质与贴图

- 单件 1 个材质，最多 2 个；一个 kit 共用 1 张 2K trim atlas + 1 张 ORM。
- Principled BSDF；粗糙度/金属度走贴图；法线贴图必须（倒角/木纹/布纹）。
- AO：bake 进 albedo（Multiply）或经 `glTF Settings` 节点写入 ORM 的 R 通道，二选一，全 kit 统一。
- 贴图：albedo sRGB PNG；normal / ORM Non-Color；**最大边 ≤1.5 m 的件用 1024²，>1.5 m 用 2048²**（导出器 `export_kit.py --tex-max` 控制，2026-11-28 起执行）。
- Godot 侧必须共享材质实例（AUD-541 会判逐实例克隆）。

## 6. 导出

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\cls\cls.blend `
  -P art\tools\export_cls.py -- --out assets\art\models\classroom --only desk_a,chair_a
```

- 只导选中的 collection；Apply Modifiers；+Y Up；不含相机/灯；Tangents 开。
- 每件一个 glb（单 root），导完立刻跑 `check_glb.py`：面数、材质数、包围盒（对设计尺寸 ±5 mm）、pivot（底面中心）、朝向。
- `.import` 文件随 glb 一起提交。

## 7. 碰撞（不由 Blender 建）

导出同名 `.colliders.json`：

```json
{"units":"m","boxes":[{"name":"body","center":[0,0.38,0],"size":[0.75,0.76,0.5],"rotY":0}]}
```

C# 侧 `src/World/PropColliders.cs`（S00 建）读表生成 `StaticBody3D`，节点名沿用现有命名（如 `ClassroomDeskCol_00`），保证 AUD / P1a 计数不变。

## 8. Godot 集成

- `GD.Load<PackedScene>("res://assets/art/models/...")` 实例化，节点名保持 `<区域>_<件>_<NN>`（审计按名找）。
- **只换视觉**：碰撞、语义区（`AreaVolume`）、锚点（`SpawnAnchors`）、灯光节点、交互脚本一律不动。
- 重复件走 MultiMesh：资产必须单 mesh 单材质，否则不合批并说明原因。
- `BuiltCount` 按实际实例数改，并在 README 记新值。

## 9. 门禁（每个含集成的会话必须全跑）

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj            # 0 error（36 警告基线）
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 596 基线
& $godot --headless --path . --quit-after 30000     # 期望末尾 P1A_PASS checks=…  SPIKE_PASS built=…
& $godot --headless --path . -- --audit            # 期望 SCENE_AUDIT_PASS … failures=0
```

当前基线：`built=1979`、`P1A_PASS checks=1091`、`audit checks=210 na=1 failures=0 groups=48/48`、xUnit 596。
**资产化必然改计数**：按实测改判据并在文案写实测值，禁止 skip / 放宽 / 注释掉断言。

## 10. 禁止

- 新增任何 `GeometryKit.Box` / `BoxMesh` 视觉几何（碰撞盒除外，且必须走 `PropColliders`）。
- 提交非 `.blend` 的私有工程格式；只交 glb 不交 blend 视为未完成。
- 改 `docs/agent-contract.md`（模板生成，必须逐字节一致）。
- 没跑完门禁就报完成；计数对不上就"调低断言"。
- 改用户未提交的改动、`git add -A`。
