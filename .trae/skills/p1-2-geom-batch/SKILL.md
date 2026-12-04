---
name: p1-2-geom-batch
description: Run one P1-2 code-geometry to Blender GLB batch in DormitoryNotes. Use when continuing P1-2, reducing codegeom hits, or assetizing CampusSpike boxes. Not for gameplay or Android work.
---

# P1-2 代码几何批次（一次一批）

目标：每批让 `check_no_code_geom.py` 的 hits **严格下降**，场景审计/P1a/行走全绿，
有报告、有提交。不要为了凑数动审计钉死件或地面薄板。

## 0. 开工（必须先做）

1. `git status --short`、`git log --oneline -5`，确认 HEAD 与并行线未提交文件。
   **不提交、不回滚、不 stash 并行线文件**（常见：`src/P1SiteShot.cs`、
   `src/World/VisualQualitySettings.cs`、`art/src/prop/**`、未跟踪 GLB）。
2. `python art\tools\check_no_code_geom.py --list` 拿当前真实计数与聚簇。
3. 读 `reports/blender-migration/NEXT-SESSION-PROMPT.md` §8 P1-2 最新进度，
   以及 `FINAL.md` §九·3 的剩余分布。以代码现状为准，不信旧数字。
4. 环境（每个 PowerShell 进程重设）：

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD="LatestMajor"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")
$blender=Join-Path $env:PROGRAMFILES 'Blender Foundation\Blender 5.3\blender.exe'
```

## 1. 选件（最关键）

候选必须同时满足：固定尺寸/可参数化、纯视觉或碰撞可保留、无直接路径依赖。

先 grep 节点名前缀在 `src/Audit/`、`src/P1aSelfTest*.cs`、其他系统中的用法：

- **可以改 GLB（保留同名 mesh）**：审计只 `CountByPrefix` / 递归
  `CountByType<MeshInstance3D>` / 只查根存在，且不读 `BoxMesh` 尺寸与直接路径。
- **不要碰**：
  - 读 `mesh.Mesh is BoxMesh`、`BoxMesh.Size`、`GlobalPosition` 反算净宽/净高的；
  - P1a 用 `GetNodeOrNull<T>($"{roomPath}/<name>")` **直接子级路径**取的；
  - 行走/碰撞依赖的 `*_Body`、`Step_*`、楼板、坡道；
  - 操场/外环/停车场等**地面薄板**（GLB 化只增 dc、颜色易失准，已有结论留代码）；
  - `BuildSchoolGate` 的 10 处 fallback（资产缺失兜底，除非用户明确要求删）。
- 注意 `CountByPrefix` 是**递归**的，GLB 内同名节点也会被数到；根节点命名要避开前缀，
  除非故意要计数。
- 护栏数的是**源码调用点**，不是运行时盒数：循环里 3 个盒子只算 1 处。
  报告里两个数都写清楚（例：删 8 处调用 = 运行时 20 个盒）。

## 2. 资产

1. 在 `art/tools/build_<batch>.py` 用 Godot→Blender 坐标映射
   `(x, -z, y)` 建模；1 unit=1 m。参考 `build_dorm_trim_s30.py`、
   `build_dorm_finish_s31.py`、`build_s29_porch_gate.py`。
2. **是否烘焙位置**：
   - 审计/P1a 不读节点位移：可 `transform_apply(location=True,...)`，根在原点。
   - 读 `GlobalPosition` 反算尺寸（如水房门套）：**只应用 scale**，
     保留 location 为 glTF 节点 translation。
3. 导出：
   - site 件：`export_kit.py --out <abs assets/art/models/site> --only <coll> --no-tex`
   - dorm 件：`export_dorm.py ... --only <coll>`（无 `--no-tex`，材质仍在运行期覆盖）
   - 新 kit 一律不引新贴图，运行期换回 `GeometryKit.Solid(...)` / 既有共享材质。
4. 跑完 `godot --headless --path . --import`。

## 3. 接线与直接路径

- 用既有 `InstantiateSiteAsset` / `InstantiateDormAsset`；按 mesh 名
  `OverrideSiteAssetMaterial(root, "<node>", mat)` 恢复原材质。
- 若 P1a/audit 要 `<room>/<NodeName>` 直接路径：实例化后把 mesh 从 GLB 根
  **移到目标父节点的直接子级**，移动前后保存/恢复 `GlobalTransform`，再释放空根。
- 保留原根节点名与变换（如 `ExtBed_Kenney` 的 position/yaw/scale）；
  碰撞盒 `*_Body` 一律不动。

## 4. 验证（顺序）

```powershell
dotnet build DormitoryNotesGodot.csproj -v q --nologo   # 0 error
python art\tools\check_no_code_geom.py --update        # 只在 hits 下降后
python art\tools\check_no_code_geom.py
& $godot --path . --headless                            # SPIKE_PASS/P1A_PASS/行走
& $godot --path . --headless -- --audit                 # failures=0
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo  # 605
```

- 若 P1A 出现 `净宽/净高=0` 或「节点不在树」：先查是不是 GLB 多包了一层根
  （见 §3），不要改测试。
- 若审计计数与代码直觉不符：临时打印 `CountByPrefix` + 实际节点名，跑完**立即还原**；
  不要凭旧审计注释判断（S32 就发现注释把 Teach/Dorm 写成了 Canteen）。
- 需要视觉证据时优先用既有 `--p1sNN-shot` 模式；没有合适机位就用临时 GDScript
  探针并在提交前删除。室内机位被墙挡住时，**不要反复盲调**：改用节点
  `GlobalTransform * AABB.Center` + `AABB.Size` 与旧代码逐值核对，并在报告中
  明确写「无像素 A/B」。

## 5. 文档与提交

1. 新建 `reports/blender-migration/Sxx-report.md`：目标/边界、资产表、接线、
   计数（源码调用 vs 运行时盒）、等价证据、门禁表、风险。
2. 更新 `NEXT-SESSION-PROMPT.md` §顶部剩余数、§8 P1-2 背景与进度；
   更新 `FINAL.md` §九·3 与 §十一提交表（哈希可提交后回填）。
3. **只提交本批文件**，禁止 `git add -A`。若 `P1SiteShot.cs` 等文件同时含
   并行线改动，用 `git show HEAD:<path>` + 本批 patch 生成临时版本，
   `git hash-object -w` + `git update-index --cacheinfo` 只把本批内容写进索引
   （工作区文件保持不动）。
4. 提交必须 `git commit -s`（DCO），作者为 noreply 身份；提交后核对
   `git log -1 --format='%h %(trailers:key=Signed-off-by,valueonly)'`。
5. 清掉本批临时日志/探针/废截图；不要删别人的 `_dn_*.json`、`_msg_*.md`。

## 6. 收尾汇报

报告：批次号与提交哈希、hits 变化、门禁实际数字、未做/风险、
并行线文件保持未提交。不要声称做过未执行的像素 A/B 或真机测试。
