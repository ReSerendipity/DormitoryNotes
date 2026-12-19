# M7AU 主角对比与仓库整理（2026-11-25）

承接 M7AS（另一会话接入 AI 写实主角 `avatar_ai.glb`）。本轮两件事：① 判断 AI 主角与 MVP 主角谁更接近参考图 `reports/ref-target-1600.jpg`；② 收敛工作区 WIP，合并分支、提交并推送。

---

## 1. 结论（一句话）

**现在这一版：MVP 主角更像参考图；AI 主角底子（写实度）更好，但被"配色 + 0.6s 取证帧缩放/离地 + 背包造型"三件事拖住。**

| 维度 | MVP 主角 | AI 主角 | 更接近参考图 |
| --- | --- | --- | --- |
| 读感/配色（浅灰外套身、藏青袖、白侧条裤、白鞋） | 有（浅灰身 + 藏青袖 + 白侧条 + 白鞋） | 无（白衬衫 + 黑紧身裤 + 黑鞋） | **MVP** |
| 发型（黑色及肩 bob） | 黑色、轮廓对，但块状 | 深棕、发丝质感好，色调偏棕 | 平手（形 AI / 色 MVP） |
| 背包（带侧袋的黑色硬壳包） | 有侧袋、有体积 | 一整块近黑平板，无口袋体积 | **MVP** |
| 人体比例/写实度 | 块状低模（大头短腿） | 自然人体比例、关节过渡自然 | **AI** |
| 同机位屏占/落地 | 1.62m、脚底贴地 | t=0 时 1.68m 贴地；t=0.6 时 1.40m、离地 0.16m | 待修（见 §3） |

判断依据：在 1600×900 越肩机位下，参考图主角的可识别特征是"浅灰校服外套 + 藏青袖 + 黑色 bob + 黑色硬壳背包 + 白鞋"。MVP 把这些**颜色块和剪影关系**都对上了，只是几何粗糙；AI 主角把**人体真实度**做到了 MVP 到不了的水平，但衣服配色、背包造型、取证帧比例与参考图不符，远看更像"白衬衫黑裤的写实女生"，不像"第一中学的校服主角"。

## 2. 证据

- **同机位 A/B**：`reports/p22-cmpai-over-shoulder-dusk.png`（AI 主角已接管运行时）对 `reports/p22-m7am-final-over-shoulder-dusk.png`（MVP），机位代码未变（`CamSide 0.75 / CamHeight -0.30 / CamDist 1.72 / Fov 34`），差异只来自模型本身。
- **全身 lineup + 1.7m 标尺实测**（`tools/avatar_lineup.gd`，复现命令见 §6）：
  - `reports/m7as-avatar-lineup-t0.png`（t=0）：MVP 1.62m、AI 1.68m，两者脚底均贴地。
  - `reports/m7as-avatar-lineup.png`（t=0.6，P22 取证帧）：MVP 1.62m 不变；**AI 缩到 1.40m（0.83×）、脚底离地 0.16m**——这就是"AI 主角看起来又小又飘"的直接原因。
  - 量取口径：324 px/m（标尺 132→682），头顶点按背景色差扫描，脚底按腿列最低暗像素。
- **贴图**：`assets/art/..._tripo_model_basecolor.jpg` 图集里大面积纯黑 + 白块，背包区域近黑，远距读感只剩"黑块 + 白色腰线"，浅灰外套身与藏青袖的对比丢失。
- **模型规格**（`src/PlayerAvatar.cs` 注释与实测）：19,142 tris / 1 材质 / 52 骨 Mixamo / 2s 步行；原生高 1.565m，`AiModelScale=1.0863` 拉到 1.7m；`AiModelOffset=(-0.0009, 0.0086, 0.0326)`。

## 3. AI 主角要"更像"，按顺序补三件事

1. **修 0.6s 取证帧的缩放/离地**（收益最大、成本最低）。步行循环的 root 轨道带位移与缩放，seek 到 0.6s 时角色被压到 0.83×、抬离地面 0.16m。做法二选一：导入后剥掉 root 平移/缩放轨（只留原地循环）；或在 `SeekAiWalk()` 后按实测做补偿。修完 P22 九图的取景才会与 MVP 口径一致。
2. **把校服配色烘进 basecolor**：浅灰外套身 + 藏青袖 + 裤侧白条 + 白鞋。现在顶点色只做了"白肩→藏青袖"过渡，裤子和鞋仍是纯黑，参考图最关键的颜色块没落上。
3. **背包重做**：现资产是一块近黑平板，参考图是带侧袋、有厚度的硬壳包；建议单独拆一件 Mesh + 硬表面材质，顺带解决夜间只剩黑块的问题。

## 4. 仓库整理（本轮实际动作）

- **分支**：新建 `m7as-ai-avatar`（仅含 M7AS 代码与资产），`git merge --no-ff` 回 `main`。仓库此前只有 `main` 一条分支，这是唯一可合并的线；其余零散 WIP 直接落在 `main`。
- **提交**（`git log --oneline`）：
  - `3fdd4a0` chore(repo): 取证产物按类型忽略，WIP 收敛到 30 项以内
  - `faf8df3` feat(M7AS): 接入 AI 写实主角，缺失资产时回退 MVP（分支提交）
  - `1f5cd5e` Merge branch m7as-ai-avatar
  - `3bfa173` chore(assets): 补齐 Godot UID sidecar 与校门贴图 .import
  - `7431c17` chore(tools): 入库角色诊断脚本
  - 本报告 + 证据图（紧随其后一笔）
- **WIP 收敛**：整理前 `1 个已修改 + 3696 个未跟踪`（其中 `reports` 3658 个 / 3,294.1 MB），整理后仅剩 2 个 `reports/save_auto_*.json` 未跟踪。
- **推送**：`git push origin main` → `d24b3ce..4163b9e main -> main`；本地 `main` 与 `origin/main` 同为 `4163b9e`（本轮 6 个提交全部推送，含此前 M7AN 的 28 个积压提交）。特性分支 `m7as-ai-avatar` 仅保留在本地。
- **`.gitignore` 新规则**：`reports/**/*.png|jpg|jpeg|log|import`、`reports/char/`、`reports/*.txt|py`、`assets/art/gate_campus_*.png`（`assets/art/gate/` 下原件已入库，运行时走 `gate_campus.glb` 内嵌贴图）、`__pycache__/`、`*.pyc`、`.codely-cli/`。**约定变更**：以后每轮最终证据需 `git add -f reports/<文件>` 显式指定，否则被忽略。

## 5. 门禁（整理后工作区，含 M7AS 改动）

| 项 | 命令 | 结果 |
| --- | --- | --- |
| 构建 | `dotnet build DormitoryNotesGodot.csproj -v q` | 0 errors / 36 warnings |
| 单测 | `dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q` | 573/573，0 失败 |
| P1a 自检 | `godot --headless --path .` | `P1A_PASS checks=1080`，exit 0 |

日志：`reports/m7au-unit-test.log`、`reports/m7au-p1a-selftest.log`（已 force-add 入库）。

## 6. 复现与遗留

- 复现 lineup：`godot --windowed --resolution 1200x800 --path . --script res://tools/avatar_lineup.gd` → `reports/m7as-avatar-lineup*.png`（脚本内 `seek(0.6)` / `seek(0.0)` 切换取证帧与待机帧）。
- 复现 AI 同机位九图：`godot --windowed --resolution 1600x900 --path . -- --p22-shot --p22-tag=cmpai`（本次只入库 `over-shoulder-dusk` 一张，其余 8 张按新规则留在本地）。
- 遗留：
  - `reports/save_auto_before_m7ak.json`、`reports/save_auto_after_restore.json` 仍未跟踪（存档夹具，用途待确认，未擅自入库）。
  - `assets/art/gate_campus_*.png` 与 `assets/art/gate/*` 中 4 张 byte-identical（granite_albedo/dark、granite_normal、iron_albedo），仅 rough 两张不同；按导出中间副本忽略，**未删除**，若 M7X 的 Blender 重导流程依赖它们需重新评估。
  - AI 主角"三件事"未做，属 M7AT 范围。

---

## 7. 验证结论（追加）

### 7.1 `assets/art/gate_campus_*.png` 是否被 M7X 重导流程依赖 —— **否**

- **反解证据**：直接解析 `gate_campus.glb` 的 JSON/BIN 分块，把 6 张内嵌贴图逐字节导出算 MD5，与这 6 个 loose PNG **6/6 完全一致**（granite_albedo `5B94…`、granite_albedo_dark `B5B3…`、granite_normal `8459…`、granite_rough `21F5…`、iron_albedo `34FE…`、iron_rough `E102…`）。即它们是「从 GLB 反解出来的副本」，不是独立源料。
- **脚本证据**：`tools/blender/gate.py` 只往 `assets/art/gate/`（`TEX_DIR`）写 PNG，全文没有任何 `gate_campus_*.png` 读取；运行时唯一引用是 `src/CampusSpike.cs:4087` 加载 `gate_campus.glb`。
- **时间线**：`gate_campus.glb` 13:52 生成 → 14:06 出现 6 张 `gate_campus_*.png`（6 张同一时刻，典型批量反解）→ 14:48 `gate.py` 重写 `assets/art/gate/*.png` 与 GLB。
- **结论**：`.gitignore` 忽略它们是安全的；删除也不影响运行。当前**未删除**。

### 7.2 附带发现：`assets/art/gate/granite_rough.png` 与 `granite_normal.png` 字节相同

两张 MD5 都是 `8459…`（20,726 B），而 GLB 内嵌的 `granite_rough` 是另一份（`21F5…`，16,321 B）。运行时走内嵌贴图，**不影响渲染**；但若以后有人拿 loose PNG 重新打包 GLB，粗糙度会被法线图顶掉。

### 7.3 AI 主角 0.6s 帧"缩水 + 离地"的真正成因 —— **Hips 位置轨带 root motion**（原判断"root 轨道带缩放"需修正）

- 动画共 **42 条轨**：41 条旋转 + 1 条位置；唯一的 SCALE 轨是腿骨常量 `(1.000012, 1, 1.000127)`，**没有缩放动画**。
- `TRACK 0 = Armature/Skeleton3D:Hips POSITION`，56 keys：
  - t=0：`(0, 0, -0.875768)`
  - t≈0.4：`(0.000187, 0.444082, -0.836245)`
  - t=2.0：`(-0.119205, 2.323428, -0.84339)`
- 经 Armature `+90°X` 与模型 `180° yaw` 换算，等价于**向远离相机的方向前进**：0.6s ≈ 0.44m、2s ≈ 2.32m。
- 相机距 1.72m，被推远 0.44m 后视觉比例 `1.72/2.16 ≈ 0.80×`（标尺实测 0.83×）；同时是迈步中姿势，脚底离地 0.16m。**所以"变小"是透视位移，不是被缩放。**
- 更严重的是循环播放：每 2s 前移 2.32m 再回弹 → 实际行走会"滑步 + 每两秒跳回"，比取证帧更该修。
- **修法（未实施，待确认后改）**：载入后删掉 `TRACK 0`（或把 56 个 key 全部钉到 rest 值 `(0, 0, -0.875768)`），保留 41 条旋转轨即可得到真·原地循环。验证脚本：`tools/inspect_ai_anim.gd`。

---

## 8. 修复实施与复验（按确认执行）

### 8.1 root motion 已修

- `src/PlayerAvatar.cs` 新增 `StripRootMotion(AnimationPlayer)`，在 `TryLoadAiModel()` 里 `Play/Seek` 之前调用：倒序遍历轨道，删除类型为 `Position3D` 且路径以 `:Hips` 结尾的轨（本资产命中 1 条），其余 41 条旋转轨保留。
- 运行日志（P22 / P1a 均可见）：`M7AU: AI 主角动画剥离 1 条 Hips 位移轨（root motion），改回原地循环`。
- `tools/avatar_lineup.gd` 同步同一口径（删 `:Hips` 位移轨），保证以后 lineup 截图与运行时一致。

### 8.2 复验数据（1.7m 标尺，324 px/m）

| 帧 | 修前 | 修后 |
| --- | --- | --- |
| t=0 待机 | AI 1.68m / 离地 0.00m | AI 1.69m / 离地 0.00m |
| t=0.6 取证帧 | AI 1.40m（0.83×）/ 离地 0.16m | **AI 1.69m / 离地 0.00m** |

- 同帧 MVP 基线 1.62m、贴地，两次量取一致。
- P22 重出 `reports/p22-m7au-*.png`（tag `m7au`）：主角回到画面左侧、体型与 MVP 同级，不再"又小又飘"；只把 `over-shoulder-dusk` 一张按新规则 force-add 入库。
- 对比图：`reports/m7au-avatar-lineup-t0.png`、`reports/m7au-avatar-lineup-t06.png`。

### 8.3 门禁（修复后）

| 项 | 结果 |
| --- | --- |
| 构建 | 0 errors |
| 单测 | 573/573 |
| P1a | `P1A_PASS checks=1080`，exit 0 |

日志：`reports/m7au-p1a-afterfix.log`、`reports/m7au-unit-afterfix.log`。

### 8.4 其余收尾结论

- `reports/save_auto_before_m7ak.json`、`reports/save_auto_after_restore.json`：按确认**入库**。
- `C:\Users\<user>\repo\_m7an_verify2`（空目录）：第二次删除仍失败，报 `being used by another process`；目录为空、无 git 注册，暂留，等占用进程退出后再删。
- `assets/art/gate/granite_rough.png` 异常查证：
  - 与 `granite_normal.png` **字节完全相同**（MD5 `8459…`、20,726 B、8-bit RGBA）。
  - 用 Godot `Image.load_from_file` 解码后取样 (0,0)、(512,512)、(1023,1023) 三点均为 `(0,0,0,1)` 纯黑 —— 这对文件不具备可用的贴图内容（GDI+ 读出来也是全黑）。
  - `gate.py` 的 `save()` 逻辑本身正确（rough 走 `np.repeat(rough[...,None],3,-1)` + Non-Color，normal 单独保存），因此更像一次写坏/覆盖，而非脚本 bug（**推断**）。
  - `gate_campus.glb` 内嵌的 `granite_rough` 是另一份（16,321 B、8-bit RGB、MD5 `21F5…`），运行时用的就是它，P22 渲染里花岗岩质感正常 → **运行时不受影响**（确定）。
  - 建议：要彻底修，重跑 `blender -b -P tools/blender/gate.py` 重新生成 6 张贴图与 GLB；这会重写 6MB 生产资产，**未执行**，等批准。
