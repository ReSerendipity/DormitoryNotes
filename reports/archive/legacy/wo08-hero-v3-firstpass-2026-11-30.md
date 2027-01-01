# WO-08 首轮收口：主角 v3（Tripo H3.1 + 绑骨 + 走路）（2026-11-30）

> **WO-08b 已收口**（2026-11-30 晚）：UniMate 的 walk 实测近似静止，改用 v2 真走路重定向；
> 现资产 `ai_hero_v3_all.glb`（119,500 tris / idle+walk+run）；外套提亮、人群 v3 同批落地。
> 三项阻塞的结论、参数与门禁见 **§9**；下文 §1–§8 保留首轮原始记录。

> 触发：[视觉对标任务书](visual-parity-taskbook-2026-11-30.md) §11。
> 预算口径：**不设上限、以质量为目标**；本轮实际消耗约 **844 Cowork 积分**（Tripo H3.1 334 + Tripo 绑骨 225×2 + UniMate 走路 60）。

## 1. 本轮结论

| 项 | 结果 |
|---|---|
| 主角模型 | Tripo H3.1 图生 3D，15 万面档 + 极致 8K，实际 **144,018 tris**；8K 源贴图 |
| 绑骨 | Tripo 绑骨，**67 骨**（Unity 规范）；生成了两份（重复点击），取 V2 |
| 动作 | UniMate 生成走路 `walk`，1–60 帧；已应用到角色 |
| 引擎接入 | `ai_hero_v3_anim.glb` + 独立 4K basecolor；旋转 90°、材质覆写、首条动画即走路 |
| 门禁 | build 0 错 / xUnit 605 / SPIKE 1936 / P1A 1094 / audit 211·48 组全绿 |

**一句话**：主角从 v2 的「顶点色低模」换成带写实发型/背包/白外套的 14.4 万面角色，
越肩背影视角已经接近参考图；但只有走路一条动作，且面数超 12 万口径，需要二轮减面/补动作。

## 2. 生成与下载

| 步骤 | 工具/参数 | 产物 |
|---|---|---|
| 图生 3D | Tripo H3.1；参考图正面 `reports/ref-c1-character.png`；提示词「写实中国高中女生，短波波头黑发，白色校服外套配藏青色袖子，黑色双肩背包…」；15 万面；极致 8K | `assets/art/raw/ai_hero_v3_tripo.fbx` 15.17MB |
| 绑骨 | Tripo 绑骨，双足人形，Unity 规范（67 骨） | `assets/art/raw/ai_hero_v3_rigged.fbx` 13.09MB |
| 动作 | UniMate：「A teenage girl walks forward naturally, arms swing gently, 2 second loop, in place」 | `assets/art/raw/ai_hero_v3_walk.fbx` 14.99MB |

> Cowork UI 的下载按钮会弹「另存为」；TOS 直链也可直接 `Invoke-WebRequest` 下载，后续批量动作优先用直链。

## 3. Blender 预处理

| 文件 | 处理 |
|---|---|
| [art/tools/prep_hero_v3.py](../../../art/tools/prep_hero_v3.py) | 静态版：1.70m、脚底原点、144k→120k、材质 metallic 0/roughness .55 |
| [art/tools/prep_hero_v3_anim.py](../../../art/tools/prep_hero_v3_anim.py) | 动作版：1.70m、保留 67 骨/蒙皮/1–60 帧走路；**不减面**（避免破坏权重） |
| `assets/art/models/avatar/ai_hero_v3_anim.glb` | **6,227,988 B / 144,018 tris / 67 骨 / 1 条 walk** |
| `assets/art/models/avatar/ai_hero_v3_basecolor.jpg` | 4096²，782KB；Godot 材质独立加载 |

**Godot 导入坑**：Tripo 导出的 4K JPEG / 2048² ORM PNG 在 Godot 4.7 报 `ERR_FILE_CORRUPT`。
处理：GLB 只保留几何与纯色材质，贴图独立加载；不要用 35 积分「格式转换」硬转。

## 4. 引擎接入

| 文件 | 改动 |
|---|---|
| [src/PlayerAvatar.cs](../../../src/PlayerAvatar.cs) | v3 优先：`ai_hero_v3_all.glb`（§9.1；旧 `_anim.glb` 兜底），scale=1，rotation Y=270°（all 版）/90°（anim 版）；`ApplyHeroV3Material()` 用 4K basecolor 覆写（§9.3） |
| 现有动画逻辑 | `SeekAiWalk` 播第一条动画；`StripRootMotion` 去根位移；走路步长常量沿用 0.73m/2s，后续按实际 clip 校准 |

## 5. 取证

| 图 | 说明 |
|---|---|
| [parity-gate-over-shoulder-dusk.png](../../parity-gate-over-shoulder-dusk.png) | 参考同构越肩：背对镜头、黑双肩包、短波波头、白外套；dc 2339 / prims 2,323,408 |
| [p22-hero-v3anim2-over-shoulder-dusk.png](../../p22-hero-v3anim2-over-shoulder-dusk.png) | 动作版单独取证 |
| [parity-contact-sheet-2026-11-30.png](../../parity-contact-sheet-2026-11-30.png) | 10 机位拼版同步刷新 |

## 6. 门禁

| 门 | 结果 |
|---|---|
| `dotnet build` | **0 error / 36 警告** |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1936** / DORM2F 4/4 / **P1A_PASS 1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48** |

## 6.1 WO-08b 动作集（阻塞 → 已离线解决，见 §9）

- idle 连续两次生成均返回「动作生成服务暂时不可用，请稍后重试」；未拿到 idle 产物。
- **复核发现**：拿到的 UniMate「walk」本身也几乎不动——60 帧踝关节前后行程只有 **1.1cm**，
  实质是站立微晃，不能当走路（`MOTION` 逐帧量测，见 §9.1）。
- 已确认动画直链可直接 `Invoke-WebRequest` 下载，恢复后不需要再走 UI 下载。

## 6.2 同批附带

| 项 | 结果 |
|---|---|
| T44 PC HUD | 桌面隐藏移动端跑/蹲圆钮，右下改为「Shift 冲刺 / C 蹲伏 / V 视角」；证据 `p22-t44-over-shoulder-dusk.png` |
| 探针修复 | 室内机位改用 `ProbeTeleport` 直改 body 位置，修复宿舍/教室误停在立面；10 机位现全部真实 |
| 对照拼版 | `parity-contact-sheet-2026-11-30.png` 已按最终 HUD/室内机位刷新 |


## 7. 仍差

1. ~~面数 144,018 > 12 万口径~~ → §9.2 已压到 **119,500 tris**。
2. ~~只有走路一条动作~~ → §9.1 已接入 **idle / walk / run**（离线重定向 + 派生）。
   crouch-idle / crouch-walk / look-back 仍缺（可继续程序化姿态覆盖或等 UniMate 恢复）。
3. ~~服装颜色偏深~~ → §9.3 basecolor 提亮 + 材质调校，背视已读成浅灰身 + 藏青袖。
4. **脸仍是半写实**：正脸近看偏风格化；越肩背视可接受。
5. **骨骼规范是 Unity 不是 Mixamo**：已与 v2 Mixamo 走路做过一次离线重定向（可复用 `art/tools/retarget_hero_v3_locomotion.py`）。
6. ~~人群仍是旧模型~~ → §9.4 已换 crowd_v3（16k tris / 顶点色 / 6 套色调）。
7. ~~主角资产只有腰以上~~ → §10 已用全身参考重跑图生 3D，**v4 是完整全身（有腿）**；
   仍差：4.0/6.5m/s 高速时脚底滑步（clip 地速远低于移动速度，靠播放倍率上限压住）。

## 8. 下一步

1. **补 crouch / look-back**：蹲姿仍靠程序化叠加；look-back 可用骨骼覆盖。
2. **LOD1**：LOD0=119.5k 已达标，LOD1（3 万）留待人群/远景机位需要时再做。
3. **全身主角**：若要露腿机位，需要全身参考图重跑图生 3D（当前资产是半身）。
4. **WO-05 二轮 + WO-07 二轮**：钟塔分层、窗台暗缝、树 LOD。

## 9. WO-08b 收口：动作集 / 减面 / 外套提亮 / 人群 v3（2026-11-30）

### 9.1 动作：UniMate 产物不可用 → 重定向 v2 真走路

| 项 | 结果 |
|---|---|
| UniMate walk 实测 | 60 帧内踝关节前后行程 **1.1cm**、髋位移 **1.5cm**：是站立微晃，不是走路 |
| 方案 | `art/tools/retarget_hero_v3_locomotion.py`：v2 Mixamo 2s 走路逐骨重定向到 v3 67 骨，再派生 idle/run |
| 重定向口径 | 骨架空间旋转增量 D，先用两套骨骼静止朝向做最短弧对齐 O（`O·D·O⁻¹`），再按父子链反解 basis；髋位移按髋高比例缩放 + 每帧落地吸附 |
| idle | 全周期平均姿态 + 脊柱呼吸（3.0s / 5 键） |
| run | 摆幅 ×1.55、周期 ×0.70（1.4s）、脊柱前倾 9°、髋起伏 ×1.25 |
| 产物 | `assets/art/models/avatar/ai_hero_v3_all.glb`（5,715,528 B / 119,500 tris / 67 骨 / 3 clip） |

引擎侧（[src/PlayerAvatar.cs](../../../src/PlayerAvatar.cs)）：`ResolveAiClips()` 按名字解析 idle/walk/run，
`UpdateLocomotion()` 按速度选档——停步 idle（1×）、<2.2m/s walk（地速反解 0.9–1.6×，蹲行固定 1×）、
其余 run（2.6m/s 名义地速，0.95–2.0×）；4.0m/s 默认移动落在 run 1.54×，6.5m/s 冲刺顶 2.0×。
v2 只有单 clip 时仍走旧的倍率映射（`_hasLocomotion=false` 分支）。骨骼名同时兼容 v3 命名
（`Left_UpperLeg`/`Left_Foot`/`Chest`），蹲姿叠加对两套骨架都可用。

### 9.2 减面

`ai_hero_v3_all.glb` 由 Blender Decimate(collapse) 从 144,018 → **119,500 tris**（ratio 0.830），
减面排在 Armature 之前 apply，顶点组/蒙皮权重保留；导出后骨架仍是 67 骨、3 条 clip 正常。
LOD1 暂未做（越肩机位不需要）。

### 9.3 外套提亮

| 步骤 | 产物/参数 |
|---|---|
| 贴图 | `art/tools/tint_hero_v3_basecolor.py`：亮度 ×1.20、对比 ×1.03 → `ai_hero_v3_basecolor_v2.jpg`（4096²，1.23MB；均值 53/48/58 → 63/57/68） |
| 材质 | `ApplyHeroV3Material`：AlbedoColor (1.06,1.06,1.07)、Metallic 0、Specular 0.28、Roughness 0.62（原 0.55 在黄昏侧光下把外套压成深灰） |
| 取证 | `reports/parity-gate-over-shoulder-dusk.png`：背视读成浅灰身 + 藏青袖 + 黑背包 |

### 9.4 人群 v3（WO-10 首轮）

主角原始资产只有腰以上，直接当人群会变成「无腿半身飘着走」。做法：

| 项 | 结果 |
|---|---|
| 脚本 | `art/tools/build_crowd_v3.py`：半身缩到 0.85m（腰线 0.85 / 头顶 1.70）+ 程序化锥形裤腿与球鞋 |
| 贴图 | basecolor_v2 采样到 COLOR_0（FLOAT_COLOR/CORNER，线性），不嵌 4K JPEG（避开 Godot 解码坑） |
| 面数 | 144,146 → **16,000 tris**（ratio 0.111），7,908 verts，650KB |
| 材质 | 单材质 + 顶点色 albedo；6 套色调经 `GeometryKit.SharedClone` 进共享缓存（AUD-541 口径） |
| 接入 | [src/CampusSpike.cs](../../../src/CampusSpike.cs)：`TryBuildCrowdV3Visual()` 优先，缺失退回 v2；朝向 270°+3°×序号、身高 0.94–1.03 抖动 |
| 取证 | `reports/parity-playground-1730.png`：操场环 12 人全身剪影完整（浅色外套 + 深色裤腿 + 球鞋） |

### 9.5 门禁（WO-08b 收口）

| 门 | 结果 |
|---|---|
| `dotnet build` | **0 error / 36 警告** |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1951** / DORM2F 4/4 / **P1A_PASS 1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48** |
| 基线图 | 10 机位 + `parity-contact-sheet-2026-11-30.png` 已刷新 |

## 10. WO-08c：主角 v4 全身（2026-12-01）

### 10.1 生成（Cowork UI 直控，不走对话 Agent）

| 步骤 | 参数 | 花费 |
|---|---|---|
| 参考图 | `GenerateImage` 出全身正面/背面两张：`reports/ref-c1-hero-fullbody-front.jpg`、`...-back.jpg`（同发型/白外套藏青袖/黑背包/深蓝裤/白球鞋） | 0 |
| 图生 3D | Tripo H3.1，正面·主图 + 背面双视图，提示词同步约束全身 | **200** |
| 产物 | 1,480,990 tris / 2048² basecolor+metallic+normal+roughness（内嵌 FBX） | — |
| 绑骨 | Tripo 绑骨，双足人形 → **67 骨**（Unity 规范，与 v3 同名） | **225** |
| 下载 | `assets/art/raw/ai_hero_v4_tripo.fbx`（51.6MB）、`ai_hero_v4_rigged.fbx`（63.7MB） | 0 |

UI 直控要点（与指南 §2 互补）：
- 先 `SetForegroundWindow` 把 Cowork 主窗拿到前台，否则 webview 收不到坐标点击（标题栏按钮是原生控件，所以会误判「点击可用」）。
- 下载时 App 先写 `.cowork-download-*.part` 再改名，且会重复弹「另存为」；**文件名框 set_value + Enter** 是唯一稳定路径，若目录里没有成品，直接把 `.part` 复制成目标名。
- 生成结果卡片和视口版本是两套状态：下载前先点「本次生成」里对应卡片 + 视口 `V2` 页签，确认下的是绑骨版。

### 10.2 Blender 处理

| 项 | 结果 |
|---|---|
| 重定向 | `retarget_hero_v3_locomotion.py -- <v4_rigged.fbx> <out.glb> 120000`（参数化后可复用） |
| 减面 | 1,480,990 → **119,500 tris**（ratio 0.0807），67 骨/权重保留 |
| 产物 | `assets/art/models/avatar/ai_hero_v4_all.glb` 5,584,468 B / idle+walk+run |
| 动作实测 | 左踝前后行程 **0.389m**、抬脚 **0.084m**；大腿 26.3°、膝 22.1°（v2 源 28.2°/30.7°，传递正常） |
| 贴图 | `extract_fbx_basecolor.py` → `ai_hero_v4_basecolor.jpg`（2048²） |

### 10.3 引擎接入

- [src/PlayerAvatar.cs](../../../src/PlayerAvatar.cs)：加载顺序 v4 → v3_all → v3_anim；v4 用 270°（Tripo rig 正面 +X）。
- 材质仍走 `ApplyHeroV3Material`（金属 0、Roughness 0.62），贴图优先 `ai_hero_v4_basecolor.jpg`。
- **Godot 贴图坑**：Blender `image.save()` 写出的 JPEG 导入后 `valid=false` 只留 `.md5`；用 PIL 重存为 baseline JPEG 后正常出 `.ctex`（1.5MB）。
- 人群 v4：`art/tools/build_crowd_v4.py` → `crowd_v4.glb`（1,480,990 → **16,000 tris**，7,994 verts，557KB，顶点色烘焙）；
  [src/CampusSpike.cs](../../../src/CampusSpike.cs) `TryBuildCrowdVisual()` 顺序 v4 → v3 → v2，日志会打印实际用的资产。

### 10.4 一轮自审（对比参考图）

| 检查 | 结论 |
|---|---|
| 全身/腿 | ✅ 越肩机位可见深蓝长裤 + 白球鞋，站立姿态自然（v3 的「无腿半身」问题解除） |
| 朝向 | ✅ 270° 后背视正确（背包朝向镜头，与参考一致） |
| 配色 | ✅ 白外套 + 藏青袖 + 黑背包 + 黑短发，黄昏光下不再读成深灰 |
| 人群一致性 | ✅ 操场 12 人与主角同源（v4 减面 + 顶点色），比例/配色统一 |
| 待改进 | ⚠️ 4.0/6.5m/s 时脚底仍有滑步（移动速度 >> clip 地速）；正脸近看未做特写审查 |

### 10.5 门禁（WO-08c）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error / 36 警告 |
| `dotnet test` | **605 通过** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1967** / **P1A_PASS 1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=211 failures=0 groups=48/48** |
| 基线图 | 10 机位 + `parity-contact-sheet-2026-12-01.png` |

## 11. WO-08c 收口（2026-12-02）

### 11.1 重定向两个管线 bug（已修）

| 现象 | 根因 | 修法 | 证据 |
|---|---|---|---|
| 腿沿角色侧向摆（劈叉）、步幅塌到 0.042m | v4 骨架静止朝向与 v2 源差 105°，原映射只对骨骼空间做旋转差，缺世界偏航补偿 | `yaw = Quaternion(Z, atan2(cross.z, dot))`；`X = wt⁻¹ @ yaw @ ws`；髋位移同过 yaw；偏移量交叉校验 | `LOCO_YAW deg=105.1`、`LOCO_SCALE k=0.994`、`LOCO_FORWARD ... off=6.7deg OK` |
| idle/walk/run 实际 3.79/2.54/1.04s，比设计长 27% | FBX/GLB 导入器把 `scene.render.fps` 改回 24 | 两次导入之后、导出之前重设 `scene.render.fps=30` | 产物实测 walk 2.00s / run 1.10s / idle 3.00s |

### 11.2 实测 clip 地速与引擎常量校准

从 `ai_hero_v4_all.glb` 直接量（`LOCO_METRIC` + Blender 踝相对髋行程）：

| clip | 周期 | 单步幅 | clip 地速 |
|---|---|---|---|
| walk | 2.00s | 0.427m | **0.427 m/s** |
| run（保守派生） | 1.10s | 0.584m | **1.062 m/s** |
| idle | 3.00s | — | 0 |

[src/PlayerAvatar.cs](../../../src/PlayerAvatar.cs) 常量由陈旧值 `0.70 / 2.60`（run 高估 2.4×，是 4.0m/s 只播 1.54×、脚底拖行的根因）改为实测 `0.427 / 1.062`，clip 切换阈值 2.2→**1.2m/s**，walk/run 倍率上限 1.6/2.0→**2.50/2.50**（步频约 4.5 步/秒）。加载日志改为打印实际资产名（v4/v3_all/v3_anim），不再一律写「v3」。

### 11.3 滑步实测（`--p22-shot --p22-stride --p22-tag=m7bo8c`）

| 档位 | 机身速度 | 倍率 | 脚底地速 | 滑步 | 滑步比 |
|---|---|---|---|---|---|
| 走 4.0m/s | 4.01 | 2.50（顶上限） | 2.25 | 1.76 | **0.44** |
| 冲 6.5m/s | 6.52 | 2.50（顶上限） | 2.25 | 4.27 | **0.66** |
| 蹲 1.5m/s | 1.50 | 1.41 | 0.89 | 0.61 | **0.41** |

改前按旧常量计算：4.0m/s 倍率 1.54 → 脚底 1.63，滑步比 **0.59**；6.5m/s 倍率 2.0 → 脚底 2.12，滑步比 **0.67**。即本轮把 4.0m/s 的滑步比从 0.59 压到 0.44，6.5m/s 基本无改善（两版都顶上限）。v4 走 `_hasLocomotion` 三档逻辑，探针里的 legacy 列对它不生效（两列数字相同），不能当 A/B 用。

### 11.4 冲刺 clip 尝试（Cowork 直控，90 积分）

| 服务 | 花费 | 结果 | 判定 |
|---|---|---|---|
| UniMate | **60** | 67 骨 / 1.97s / 60 帧；相对髋步幅 0.298m、髋前进 0.517m、clip 地速 **0.303 m/s** | 不可用作冲刺；比现有 run 派生（0.584m / 1.062m/s）还小 |
| HYMotion | **30** | 任务完成、记录在生成记录（2026/12/02 01:05），下载弹「另存为」但未落盘 | 未取得文件，未接入 |

积分：本轮 90，按 2100−425−90 估算余 **约 1,585**（赠送额度有到期批次，实际以 dashboard 为准）。

HYMotion 的文件后来落盘为 `assets/art/raw/ai_hero_v4_sprint_hymotion.fbx`（SMPL-H，52 骨，5s/150 帧，确实含冲刺段：帧 125–145 为一完整循环）。用新增的 `art/tools/retarget_sprint_hymotion.py` 把该段重定向到 v4 后：步幅被压缩到 0.228m、clip 地速 0.683 m/s，且脚底整体离地 0.15m、手臂摆动丢失——不可用，已弃用（中间产物已删，脚本保留作后续调试入口）。
UniMate 产物 `assets/art/raw/ai_hero_v4_sprint.fbx` 保留作取证（73.7MB）；结论是「AI 动作服务给不出 4–6.5m/s 所需的长步幅」，残余滑步按 §11.3 如实记录，不再靠加大倍率硬追（会变成 6.8 步/秒的“快放”）。

### 11.5 正脸缺陷（已修，见 §11.7）

- v4 的 GLB 只有 **1 个 mesh / 1 个材质**（740,489 顶点），basecolor 图集里**没有脸部皮肤区域**；从角色正面（世界 −X）贴图渲染，整个头部是黑色波波发罩，没有五官。
- v3 的头（`ai_hero_v3_all.glb` + `ai_hero_v3_basecolor_v2.jpg`）有清晰的眉眼鼻唇，渲染证据 `%TEMP%\v4views\v3_front.png`——说明这是 v4 这一代资产的回归，不是机位问题。
- 影响面：第三人称越肩机位一直看背影，正常游玩看不到正脸；但任何正面镜头/对话特写都会暴露。

### 11.6 冲刺 clip 结论补记

UniMate（60 积分）与 HYMotion（30 积分）两条路线都已实测到产物本身：

- UniMate：1.97s / 0.298m 步幅 → clip 地速 0.303 m/s，比现有 run 派生（0.584m / 1.062 m/s）还小。
- HYMotion：5s 里确有冲刺段（帧 125–145），但重定向到 v4 骨架后步幅被压到 0.228m、脚底离地约 0.09m、手臂摆动丢失。新增 [art/tools/retarget_sprint_hymotion.py](../../../art/tools/retarget_sprint_hymotion.py) 保留作调试入口，产物未接入。

共同结论：**文本驱动动作服务给不出 4–6.5 m/s 所需的长步幅**；残余滑步按 §11.3 如实记录，不再靠加大倍率硬追（会变成 6.8 步/秒的“快放”）。

### 11.7 头颈移植（WO-08d，方案②，200 积分）

| 步骤 | 做法 | 实测 |
|---|---|---|
| 生成 | Cowork 直控 Tripo H3.1，正面主图 = 从 `ref-c1-hero-fullbody-front.jpg` 裁出的头颈区 `ref_head_bust.jpg`，提示词「写实中国高中女生的头部与颈部半身像…」 | 1,433,092 tris / 2048² basecolor+normal+roughness+metallic，正脸五官清晰 |
| 下载 | 「下载模型」→ 另存为 → `assets/art/raw/ai_hero_v4_head_bust.fbx` | 51.6 MB |
| 合并 | 新增 [art/tools/merge_hero_head_v4.py](../../../art/tools/merge_hero_head_v4.py)：v4 身体 z>0.820 删除并用 `holes_fill` 封口；半身像绕 Z 转 180°（bust 脸朝 +X，v4 朝 −X）、按头宽比缩放 s=0.3033、按**颈轴**平移、头顶对齐 z=1.000，保留 z≥0.787，减面 788,433→11,800，按高度绑 Head/Neck/UpperChest | `MERGE_ALIGN scale=0.3033 tz=0.8483 rot_z=180deg`、`cap_faces=1` |
| 重建动作 | 用 headed rigged FBX 重跑 retarget：身体减面预算改成 `TARGET_TRIS − 头部面数`，头部不再被全局比例 0.08 压扁 | `LOCO_TRIS after=119500`（身体 107,700 + 头 11,800），walk 2.00s/0.427、run 1.10s/0.584、idle 3.00s 全部不变 |
| 引擎 | `ApplyHeroV3Material` 从节点级 `MaterialOverride` 改成**逐表面** `SetSurfaceOverrideMaterial`：材质名 `hero_head` 用头部贴图（粗糙 0.78 / 镜面 0.16，同 M7BG 皮肤口径），其余仍用身体图集 | 运行日志 `[WO-08d] hero head surface(s) textured: 1` |

踩到的两个坑：

1. **对齐基准选错**：首测按「头宽带的中心」平移，整颗头前移、下巴探到颈桩外。改成按**颈段**中心（v4 0.78–0.82 / bust −0.167–−0.083）对齐，头宽只用来定缩放。
2. **Godot 导入不了这张 2048 JPEG**：`ai_hero_v4_head_basecolor.jpg` 导入后只有 `.md5` 没有 `.ctex`，`.import` 停在 `valid=false`，运行时 `GD.Load` 返回 null（日志 `hero head basecolor missing`）——与引擎里既有注释「Godot 对 Tripo 的 JPEG 解码失败」一致。改用 **PNG** 后正常（`.ctex` 1.59 MB），merge 脚本也直接写 PNG。

视觉确认：`%TEMP\merged4\front.png`（正脸五官 + 白外套/藏青袖/书包带完整保留）、`seam.png`（颈缝被衣领盖住、无洞）、`reports/parity-gate-over-shoulder-dusk.png`（引擎内越肩，波波头轮廓正常无破面）。

积分：本轮 200，累计 425+90+200 = **715**，按 2100 计余约 **1,385**（赠送额度有到期批次，实际以 dashboard 为准）。

### 11.8 门禁（2026-12-02 复跑，含头颈移植后）

| 门 | 结果 |
|---|---|
| `dotnet build` | 0 error / 36 警告 |
| `dotnet test` | **605 通过 / 0 失败** |
| `--headless --quit-after 120000` | **SPIKE_PASS built=1891** / **P1A_PASS checks=1094** |
| `-- --audit` | **SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48** |
| `-- --p22-shot --p22-stride` | 三档滑步全部产出，数值与 §11.3 一致（头颈移植不影响腿部） |
| `-- --parity-shot` | 10 机位基线图已刷新（含 `parity-gate-over-shoulder-dusk.png`） |
| 主角面数 | **119,500 tris**（身体 107,700 + 头 11,800），仍在 12 万口径内 |

SPIKE built 比 12-01 的 1967 少 76：本轮场景站点资产有并行改动（`assets/art/models/site/*` 时间戳 12-02 00:27），不是 v4 资产导致；门禁判据是 PASS 与断言数，不是 built 数。运行时环境补装了 **.NET 9.0.23** 用户级 runtime（此前只有 .NET 8/10，Godot mono 起不来）；跑 Godot 时还需把 `%USERPROFILE%\.dotnet` 放进 PATH，否则 `--import` 阶段找不到 SDK。

### 11.9 结论

- 全身 v4 骨架/朝向/帧率/步态常量已修到可玩；4.0m/s 滑步比 0.44，6.5m/s 0.66，属已知残余。
- 冲刺 clip 用 AI 动作服务这条路本轮验证为「幅度不够」，继续加钱重试的期望收益低。
- **正脸已修好**：v4 现在是「身体图集 + 写实头颈」双表面资产，正脸有完整五官，可作最终交付；代价是主角资产从 1 个网格变 2 个，引擎材质必须走逐表面覆写（节点级 MaterialOverride 会把两张贴图压成一张）。
