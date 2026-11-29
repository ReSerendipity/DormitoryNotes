# 团结 Cowork 使用与 AI 资产生成指南（Agent 版）

> 本文档面向需要在「团结 Cowork」程序中生成游戏 AI 资产的 Agent，内容全部来自
> DormitoryNotes 项目 2026-11-23 ~ 11-28 的实测（含踩坑），仓库现状读数按
> 2026-11-29 工作区复核。凡标注「实测」的结论均有产物与读数支撑；标注「面板价」
> 的价格来自程序界面明码标价。注意：本程序「团结 Cowork」是 AI 资产生成工具，
> 与「团结引擎」（Tuanjie Engine，Unity 中国版）无关，本项目引擎是 Godot 4.7.2。
> 执行任何消耗积分的操作前，先读第 6 节「积分与额度」和第 8 节「决策规则」。

---

## 1. 程序概览

| 项目 | 值 |
|---|---|
| 程序名 | 团结 Cowork（Tuanjie Cowork） |
| 包标识 | `dev.codelycowork.desktop`，appVersion 2.2.4（实测时版本） |
| 主界面入口 | 侧栏四项：**AI资产生成** / **画布** / **市场** / **灵感中心** |
| AI 资产生成页 | 内嵌 webview：`https://ai-generator.tuanjie.cn/lab3d?embed=1&host=codely` |
| 画布页 | 节点式无限画布：`https://aicanvas.tuanjie.cn/home`（含铁穹纪元/塔防/像素古风/经营/生存等游戏模板） |

- 「AI资产生成」是核心工作台：图片、3D 建模、绑骨、动作、重贴图、音频六类能力都在这一个面板族里，每步独立计价。
- 「画布」是工作流编排/模板入口，与单步资产生成是两条线；本项目实测主要用 AI 资产生成面板，画布未深入。
- 生成结果通过界面「下载模型」等按钮落盘，文件对话框是原生 Windows 对话框。

## 2. 如何通过电脑控制操作本程序（重要，全是坑）

本程序是内嵌 webview 的桌面应用，UI 自动化有以下已验证规律：

1. **element_id 极不稳定**：内嵌页面每次重绘，元素 id 即失效，点击会报
   `INVALID_TARGET`。稳定做法：
   - 同一个执行单元内先 `get_app_state(disableDiff:true)` 拿全元素树 →
     用正则从最新树里取目标 id → 立即点击（取 id 与点击之间不要穿插其他操作）。
2. **坐标点击兜底**：id 路线失败时改用截图坐标点击（`coordinate_root_id` +
   0~1000 归一化坐标）。
3. **`TARGET_OCCLUDED`（被遮挡）**：其他窗口挡住目标时，优先用键盘触发默认按钮
   （如文件对话框直接 `press_key enter`），或重新观测/把目标窗口前置。
4. **文件对话框保存**：用 `set_value` 写「文件名」编辑框，再 `press_key enter`。
5. 生成任务是异步的：提交后要轮询任务列表/预览区变化来判断完成，不要按固定等待时间赌。

## 3. 能力清单与价格（面板价 + 实测）

### 3.1 图片生成
- 模型：Seedream 5.5；规格 1K·1:1；**35 积分/张**（面板价）。

### 3.2 3D 建模
| 模型 | 价格 | 实测备注 |
|---|---|---|
| Rodin 2.5 | 基础 **150** | 面数可选 不限/2万/6万/15万/50万；精度 极速/快速/均衡/高精度/极致。本项目用「2万面 + 极速」出 19,142 tris 单体角色 |
| Rodin Lowpoly | **165** | 四边面/FBX/GLB/PBR，可设目标三角面 200–20,000 |
| Tripo H3.1 / 混元 3D 3.1（含极速版） / Hy 3.1 | 面板价 | Tripo H3.1 已于 M7BG 实测（生成头颈肩半身像 1,477,996 面，DECIMATE 到 44,999 后并入身体，见提交 `076441d`）；其余未实测 |
| Tripo P1 | **250** | 未实测 |
| Tripo P2 | 需订阅 | 未实测 |

**关键实测结论：Rodin 2.5 直接「下载模型」拿到的是无贴图灰模**——无 albedo、无顶点色、
单一灰材质（0.7354），视口里看到的颜色不会进 FBX。要贴图必须走 3.4「重贴图」。

### 3.3 绑骨（实测：Rodin 绑骨 225）
- 可选服务：Rodin **225** / Tripo / MIA / UniRig。
- 骨骼类型：人形/四足/鸟类/龙形/巨兽/自动识别/自定义。
- 骨骼规范：**Mixamo**/UE5/Unity/ActorCore —— 选人形 + Mixamo 实测得到 **52 骨**标准骨架。
- 权重：精确（人形）/通用。
- 动作选项：只绑定骨架 / Rodin 动作库 / 自带 FBX 动作。
- 实测产物：`tuanjie_student_rigged.fbx`（262 KB，52 Mixamo 骨）。

### 3.4 重贴图（实测：Tripo 均衡 60）
- 服务：Tripo / Rodin；纹理质量档：快速/均衡/精细/极致 8K；**均衡档 60 积分**。
- 2026-11-24 实测产物：FBX 附 `*.fbm/` 目录，含 **4 张 2048² JPG**
  （basecolor / metallic / normal / roughness），材质接线正常。
- **2026-11-25 实测（对已绑骨的 52 骨模型再做重贴图）**：
  - 产物 `tuanjie_avatar_v2_textured.fbx` **3,269,484 B**（现名
    `assets/art/raw/ai_avatar_v2_textured.fbx`），贴图内嵌在 FBX 二进制里
    （本次没有生成 `.fbm/` 目录，4 张 2048² 贴图可用 Blender 解包落盘）。
  - **骨架与动作用 XML 查证是保留的**：52 骨 / `Reconstructed_Action` 帧 1–49、529 条 fcurve。
  - 但**这份 FBX 直接转 GLB 会蒙皮错位**：Tripo 这套 FBX 自身是 Y-up 且骨骼节点带 +90°X，
    Blender 往返导出后网格与骨骼两套坐标系对不上，引擎里角色会糊成一团（头/肩/裤腿拉成布片）。
    修法见 §7「贴图迁移」。
  - 另一条实测结论：重贴图不会破坏输入模型的骨架，**倒序（先绑骨再重贴图）是可行的**，
    只是产物必须做 UV/贴图迁移，不能指望它的骨架能直接用。

### 3.5 动作生成
| 服务 | 价格 | 实测备注 |
|---|---|---|
| HYMotion（混元角色动作） | **30** | 未实测 |
| UniMate | **60** | 需**英文**动作描述；适用于已绑骨人形或 Rodin 四足 FBX，可重定向。实测输入 52 骨 FBX → 输出 2.000s / 40+ 轨的走路循环（`Reconstructed_Action`），loop 标记为 0 需自行处理 |

### 3.6 「准备完整文件包 / 格式转换」——**35 积分，实测无效，勿再走**
- 对 Rodin 2.5 极速输出的灰模做「格式转换」，产物字节数与原文件一致、仍无贴图。
- 想要贴图请直接用 3.4 重贴图（60 积分），不要指望这 35。

### 3.7 音频
- 生音效 SFX：**9 积分/1s**；生 BGM：**30/5s、48/8s、90/15s**。
- 格式：WAV/MP3/AAC/FLAC。
- 可选模型：生BGM音乐 / 11音乐 / 火山纯音乐 / MiniMax Music 3.0 / Mureka Music v9 / 11音效 / 语音合成 / MiniMax 声音克隆。
- 本项目未实测（BGM/音效倾向代码生成，见第 8 节）。

## 4. 已验证的完整角色链路（一步一产物）

```
Rodin 2.5 建模(150) → Tripo 重贴图(60) → Rodin 绑骨(225) → UniMate 动作(60)
→ Blender 转 GLB(0) → Godot 导入(0)
```

单角色全链路合计 **495 积分**（若中途走了 35 积分的无效格式转换则是 530）。

实测产物读数（11-24 当时在 `builds/ai-probe/`；该目录现已清空，
**当前各阶段 raw FBX 已中性改名并入库 `assets/art/raw/`**：
`ai_avatar_v2_model.fbx` 688,476 B / `ai_avatar_v2_textured.fbx` 3,269,484 B /
`ai_avatar_v2_walk.fbx` 1,391,932 B，目录内有 `.gdignore` 防止 Godot 扫描）：

| 阶段产物 | 大小 | 关键读数 |
|---|---|---|
| Rodin 2.5 直出 FBX（无贴图灰模） | 633,148 B | 19,142 tris；1 材质；`vertex_color_as_albedo=true` 但无颜色通道 |
| 重贴图后 FBX | 2,379,628 B | + `.fbm/` 4×2048² JPG |
| 绑骨后 FBX | 2,642,140 B | 27 Texture 引用 / 107 Deformer / 52 骨 |
| UniMate 动作 FBX | 2,140,860 B | 17 Texture / 107 Deformer / 2 AnimationStack；**仅保留 albedo+normal，roughness 缺失** |
| Blender 转 GLB（最终推荐交付格式） | 1,772,600 B | Godot 验证：Skeleton3D 52 骨、蒙皮网格 19,142 tris、AnimationPlayer 2.000s/42 轨 |

Blender 转 GLB 关键参数（实测有效）：

```python
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB',
                          export_apply=False,      # 保留骨架/蒙皮，不能 apply
                          export_animations=True,
                          use_selection=True)
```

## 5. 导出格式与引擎接入事实（Godot 4.7.2 实测）

1. **FBX 进 Godot**：Rodin/Tripo 系 FBX 是极小尺度 + Z-up；历史低模需 **×100 缩放 + 绕 X 轴 -90°**。
2. **GLB 更省事**：Blender 转出的 GLB 自带贴图与动画，尺度正常（本项目角色 1.565m 原生高），Godot 直接可用。
3. **动画版 GLB 缺 roughness**：glTF 默认 metallic=1 会把裤面渲染成亮塑胶；在引擎侧强制
   `Metallic=0 / Roughness≈0.86` 即可修复（本项目在 `PlayerAvatar.cs` 材质 override 完成）。
4. **蒙皮网格的包围盒陷阱**：Godot 里蒙皮网格由 Skeleton3D 驱动，**MeshInstance3D 自身变换不参与渲染**。
   用 `global_transform * mesh.get_aabb()` 判断朝向会误判（实测把直立模型误判成 Z-up 躺姿）；
   应使用 `mi.get_aabb()`（本地值）或 `mi.skin != null` 跳过翻转逻辑。
5. **动画 loop 标记为 0**：UniMate 输出的循环需要引擎/Blender 侧自行设为循环。
6. **导入卡顿坑**：`godot --headless --import` 会重扫 `reports/` 下 3,000+ 张截图导致长时间挂起。
   解法：临时创建 `reports/.gdignore`，轮询 `.godot/imported/<name>.glb-*.scn` 的 mtime 判断导入完成，
   完成后删 `.gdignore`、`git checkout -- project.godot`、清理未跟踪的 `reports/*.import`。
7. **GLB 内嵌贴图会被 Godot 抽成同名旁挂文件**：导入 `xxx.glb` 后，`assets/art/` 下会多出
   `xxx_tripo_model_basecolor.jpg / normal.jpg / roughness.png`，**导入场景直接引用这些外部文件**，
   删掉就 `Resource file not found` → 场景加载失败。**这三个文件必须和 .glb 一起入库**，
   不要当临时产物清理。
8. **动作时长会被场景帧率改写**：UniMate 的走路循环是 60 帧，按 **30fps** 才是 2.0s；
   Blender 默认 24fps 会导成 2.5s（引擎里走路看起来变慢）。转 GLB 时**在两次 FBX 导入之后、导出之前**
   设 `scene.render.fps = 30`（导入第二个 FBX 会把 fps 改回去，提前设无效）。
9. **builds/ 下的 .blend 会掐断整批 reimport（2026-11-28 实测）**：`builds/` 里残留的 20 个
   `.blend` 让 Godot 的 Blender 导入器 query 报错，`--headless --import` 整批被中断。
   解法：给 `builds/` 加 `.gdignore`（该目录本就在 .gitignore）。

## 6. 积分与额度机制（务必先读）

- 该程序**每天 300 免费积分**（用户口径，已记入项目记忆）。
- 历史账目：2026-11-23 试跑 450；2026-11-24 主角链路 530（150+35+60+225+60），余额约 1,420；
  2026-11-25 主角 v2 全链路 495（建模 150 + 绑骨 225 + 动作 60 + 重贴图 60）。
- **余额唯一可查处（2026-11-26 实测）**：Cowork 是 TJ Codely 的客户端，App 内没有余额显示；
  左下角个人信息 →「积分」/「升级套餐」都会跳浏览器 `https://codely.tuanjie.cn/dashboard/usage`
  （用量管理页），那里才看得到「赠送积分 + 订阅积分 + 增值包积分 = 总积分」和每日签到进度。
- 2026-11-26 界面核对：总积分 **1,525**（全部来自赠送积分，订阅/增值包 0）。相对 11-25 推算的
  1,225 多 300，即每日 300 额度又进了一批（签到卡显示「本月已签到 21/30」），差额属额度发放而非记账错误。
- **积分有到期日**：截图里两批各 300，分别到期 2026-11-28（已用 275/300）与 2026-11-30（0/300），
  攒着不用会作废——当天该花就花，别攒到月末。
- **2026-11-29 复核提醒**：上述余额是 11-26 读数，两批赠送额度的到期日（11-28/11-30）已到或临近，
  实际可用积分必须重新打开 `https://codely.tuanjie.cn/dashboard/usage` 核对后再规划任务。
- 计费发生在**提交生成任务**时，不在下载时。失败/不满意的任务不退积分——所以：
  1. 执行前把参数（面数/精度/骨骼规范/英文动作描述）确认清楚；
  2. 不确定的先问用户或先做零成本验证（Blender/引擎侧能做的都不要花积分）；
  3. 单角色全链路 495，接近两个免费日；规划时按「日额度 300」切分步骤。

## 7. 零积分后处理（改配色/改材质）经验

生成资产配色不贴参考时，**优先零积分方案**，实测可行路径：

1. **按面拆材质槽**（失败教训）：Tripo 网格是 728 个碎片岛，按面/按骨骼权重切「袖子」
   会切进躯干，产生锯齿与白斑。
2. **顶点色平滑过渡**（成功方案）：Blender 里按几何位置烘 `COLOR_0`：
   - 过渡函数用 smoothstep，本项目 `|x|` 从 0.115→0.145 上藏青，手部按 Hand/Thumb 权重回退原色；
   - **颜色值要补偿一次 linear→sRGB**（Blender 导出顶点色会做一次转换），目标 (0.15,0.18,0.27)
     实际存 (0.022,0.032,0.065)；
   - 导出参数坑：`export_vertex_color='ACTIVE'` 必须配 `export_all_vertex_colors=False`，
     并设 `active_color_index=0 / render_color_index=0`，否则 COLOR_0 可能是全白（数据跑到 COLOR_1）；
   - 引擎侧启用 `VertexColorUseAsAlbedo=true`。
3. **整岛拆材质**：背包这类独立部件可按岛（如 `min_y > 0.13`）拆出单独材质槽，
   引擎侧加极弱 emission 提亮纯黑贴图。
4. **贴图迁移（2026-11-25 新增，重贴图产物唯一可用路径）**：
   Tripo 重贴图 FBX 的骨架别直接用（glTF 往返后蒙皮错位），而是
   **把它的 UV + 4 张贴图迁到 Rodin 绑骨/UniMate 动作那套已验证的 walk 骨架上**：
   - 两边三角面数完全相同（都是 19,846），且 **polygon 顺序一一对应、loop 数完全一致**
     （实测 `uv_index_copied=19,846 / mismatch=0`），所以可以按多边形序号逐 loop 拷 UV；
   - 拷完换材质（basecolor + normal + roughness，metallic 强制 0），再从 walk 骨架导出 GLB，
     骨架/动作/朝向全部沿用已验证的那套，实测引擎里贴图正常、走路正常；
   - 脚本：`tools/blender/transfer_uv_from_textured.py`（walk.fbx + textured.fbx → glb）。
5. 重贴图（60 积分）确实不会毁掉输入骨架（§3.4 实测），但**产物必须走上面的 UV/贴图迁移**，
   否则在引擎里会糊成一团。

## 8. 决策规则：什么该用 Cowork，什么不该

**适合 AI 生成**（本项目结论）：
- 主角/NPC 等人形角色（写实比例、绑骨、动作循环）——这是代码和手搭低模最难追平参考图的维度；
- 需要 PBR 贴图的单体道具；
- 动作（UniMate 英文描述）与音频（若不用代码生成）。

**不适合，维持程序化/Blender**：
- 建筑、校门、精确场景语义（文字、布局、尺寸都要可控）；
- 已有成熟 Blender 管线且门禁锁死数值的内容（本项目 13 材质、`pack_shoulder_ratio=0.6938775583`
  等审计项仍由 `tools/blender/char_mvp.py` 对旧模型生效）。

**替换前必查的兼容项**（本项目主角门禁）：
- 三角面 ≤ 20,000（AI 产物 19,142，过）；
- 材质数 ≤ 13（AI 产物 1–2，过）；
- 背包/肩宽比例等审计只针对 Blender 管线，AI 资产需在实机取证图中人工评估；
- 移动端内存：2048² 贴图 ×2–4 张的成本要确认。

## 9. 本项目当前状态速查（2026-11-29 复核）

**当前资产（11-27 提交 `58c9c42` 已把 `tuanjie_avatar_v2_*` 中性改名为 `ai_avatar_v2_*`；
下文历史更新记录中出现的旧名按此对应）**：

| 资产（assets/art/） | 大小 | 角色 |
|---|---|---|
| `ai_avatar_v2_uni.glb` | **7,205,396 B** | 第一优先。M7BG 规格：3 材质槽 `tripo_tex_material` 18,850 / `pack_shell` 480 / `head_skin` 42,471 tris；53 关节；1 动画 159 通道 |
| `ai_avatar_v2_texwalk.glb` | 3,983,956 B | 兜底二档（三贴图 walk） |
| `ai_avatar_v2_walk.glb` | 1,164,616 B | 兜底三档（顶点色近似，无 PBR） |
| `avatar_ai.glb` | 1,898,964 B | 兜底四档（11-25 v1 改色版） |
| `avatar_mvp.glb` | 2,667,144 B | 最终兜底（旧 Blender 卡通主角） |

- 加载入口 `src/PlayerAvatar.cs` 的 `TryLoadCharacterModel()` 链，顺序
  **uni → texwalk → walk → avatar_ai → avatar_mvp**（L175-192、L397）。
- `ai_avatar_v2_uni.glb` 的旁挂贴图共 **6 张**（`*_tripo_model_basecolor.jpg / normal.jpg /
  roughness.png` + `*_head_basecolor.jpg / normal.jpg / roughness.png`），场景直接引用，
  **必须与 GLB 一起入库**（§5 第 7 条）。
- 生成链路 raw 产物已入库 `assets/art/raw/`（`ai_avatar_v2_model/textured/walk.fbx`，
  目录带 `.gdignore` 防 Godot 扫描）。
- 2026-11-25 更新：`assets/art/tuanjie_avatar_v2_walk.glb`（1,164,616 B，19,846 tris /
  52 骨 Mixamo / 2.0s 动画 / COLOR_0 顶点色）——配色走 Blender 侧零积分顶点色
  （`tools/blender/recolor_avatar_v2.py`），**没有 PBR 贴图**，是「认得出哪套衣服」的近似。
- 2026-11-25 二次更新（重贴图落地）：`assets/art/tuanjie_avatar_v2_texwalk.glb`
  （3,983,964 B，19,846 tris / 52 骨 / **2.0s** 动作 / **basecolor+normal+roughness 三贴图**）。
  生成链路：Tripo 重贴图 60 → 解包 4 张 2048² 贴图 → 按多边形序号把 UV/贴图迁到 walk 骨架
  （`tools/blender/transfer_uv_from_textured.py`）。
- 2026-11-25 三次更新（循环时长修复 + 旁挂贴图入库）：按 §5 第 7 条在**两次 FBX 导入之后**设 30fps 重导，
  引擎读数回到 `len=2.0 / 52 骨 / 19,846 tris`，实机 `reports/p22-v2tex7-over-shoulder.png`，提交 `6d2043a`。
  **Godot 导入 GLB 会把内嵌贴图抽成 `.glb` 旁的 `*_tripo_model_basecolor.jpg / normal.jpg / roughness.png`
  并让场景直接引用它们**——这三张必须与 `.glb` 一起入库，删了会 `Resource file not found` 并静默回退。
- 2026-11-26 四次更新（**校服配色 + 硬壳双肩包**）：`assets/art/tuanjie_avatar_v2_uni.glb`
  （首版 4,118,468 B / body 19,846 tris + `pack_shell` 60 tris，
  52 骨 / 159 channels 动作；最新规格见五次更新）。现为 `TryLoadAiModel()` **第一优先**，日志 `M7AX`；
  顺序 `uni → texwalk → avatar_ai`。生成链路 `tools/blender/paint_uniform_v2.py`：
  沿用已验证的 walk.fbx + textured.fbx 逐多边形拷 UV（实测 `uv_index_copied=19142 / mismatch=0`），
  再按骨骼蒙皮权重把顶点分成 jacket / sleeve / leg / hand / keep 五类上色，最后程序化倒角盒体
  绑 `Spine2` 作第二材质槽 `pack_shell`。
  - **顶点色是和贴图线性相乘，只能压暗、不能提亮**——所以白色球鞋、裤侧白条这类「比原贴图更亮」
    的目标用这条管线做不到，要还原只能换贴图或整岛材质。
  - 该骨架是 FBX 导入的 **Y-up 空间**（armature 自带 +90°X，`up=(0,1,0)`）：算朝向要取
    「双脚 Foot→ToeBase 水平分量平均」（单脚偏约 20°），盒体矩阵先按骨架局部轴构造再乘
    `dest.matrix_world`，否则 join 时被重复旋转。
  - `VertexColorUseAsAlbedo` 只在**运行时覆写材质后**生效；`godot --headless --load-glb` 式的
    inspect 脚本要复刻同一套覆写（`tools/inspect_uni.gd`）才看得到配色，`tools/inspect_mat.gd`
    可打印每 surface 材质类名/albedo/rough/vcol。
- 2026-11-26 五次更新（背包分件 + 肤色手）：背包由 1 个盒体改成 8 件（主壳 0.185×0.105×0.265 +
  左右侧袋 + 顶提手 + 上盖分缝 + 外侧前袋贴片），每件单独倒角再合并；顶点色新增 `hand` 桶
  （骨骼名含 `Hand`，乘肤色 0.90,0.74,0.66 sRGB，把原贴图的纯白手压成手色，1,080 顶点）。
  新规格 **19,142 tris body + 480 tris pack / 52 骨 / 3,871,552 B**，九图 `M7AZ-contact-sheet-2026-11-26.png`。
  注意：**同一份 walk.fbx 在不同轮次导入出的面数可能不同**（19,846 → 19,142），
  UV 逐多边形拷贝仍应保持 `mismatch=0`，判据看 mismatch 而不是面数。
- 2026-11-26 六次更新（**取证人流换同款**）：`P22GateShot.SpawnCrowdBacks()` 从 `avatar_mvp.glb`
  切到 `tuanjie_avatar_v2_uni.glb`（缺失才回退），每人一套材质覆写（vertex color + 5 档乘色 + 缩放 ×1.07）
  与「同一动作 seek 不同相位后暂停」。坑：`pack_shell` 深色写在 `albedo_color`（无贴图），
  覆写要乘不能赋值，否则 NPC 背白色书包。
- 2026-11-26 七次更新（**发壳去头盔感**）：`paint_uniform_v2.py` §6c 在下缘加 13 片锥形发梢
  （根宽 2.0–2.8cm、厚 4.5mm、长 3–9cm、各自外翻/侧偏不同，长度统一 ×0.8 避免搭到领口），
  独立材质 `hair_shell`（albedo 0.048/0.028/0.022、rough 0.55、metallic 0），100% 绑 `Head`，作第三材质槽。
  新规格 **3,892,632 B**（+156 tris）。判废：整圈双层发片（半径 1.02→1.14 倍）
  侧视是一块深色硬壳旗子从鲍伯后面翘出去，已撤并写进脚本注释。
  限制：头发那一片镜面高光来自贴图 roughness，几何改不动；要真哑光只能重烘 roughness。
- 2026-11-27/28 八次更新（**头部写实化三连，提交 `5c47810` / `25405a2` / `076441d`**）：
  - M7BE：发尾加密到 19 片不等距 + 背包壳面压镜面；
  - M7BF：几何眉毛/上睫毛 + 头部 `face_skin` 哑光，去掉贴纸脸；
  - M7BG：**头部整体换成 Cowork Tripo H3.1 生成的写实头颈肩半身像**（原始 1,477,996 面，
    DECIMATE 到 44,999 面后与旧身体合并，`merge_v26.py`：SCALE 0.2666 / 下巴 1.362 /
    删 bust·藏青·底盖）；新增 `head_skin` 材质槽（运行时 roughness 0.78 / specular 0.16，
    `PlayerAvatar.cs` 与 `tools/inspect_uni.gd` 同口径）；收颈 + 领口内衬封 V 区。
    这验证了「**部件级单独生成高模再减面合并**」是 Cowork 的另一条可用路线。
    注意：M7BG 后 `hair_shell / face_line / face_skin` 三个旧槽面数已归零（被写实头取代），
    现行 3 槽只有 `tripo_tex_material / pack_shell / head_skin`。
- 实机证据：`reports/p22-m7au-over-shoulder-dusk.png`、`p22-m7au-over-shoulder.png`、
  `p22-m7au-char-closeup.png`、三联对比 `reports/m7at-recolor-compare.png`；
  校服版九图 `reports/M7AY-contact-sheet-2026-11-26.png`、`reports/M7AZ-contact-sheet-2026-11-26.png`、
  `reports/M7BB-contact-sheet-2026-11-26.png`、主角特写 `reports/p22-m7az-over-shoulder-dusk.png`、
  `reports/p22-m7bb-hair2-over-shoulder.png`、诊断四视角 `reports/inspect-uni-*.png`。
- 已知未修（11-26 口径，头部相关的两项已被 M7BG 解决）：裤侧白条与鞋色
  （顶点色只能压暗不能提亮，要还原得换贴图或整岛材质）；背包在越肩机位下偏宽、
  浅灰外套黄昏下偏棕（M7BE 已压背包壳面镜面，观感需以最新取证图为准）。
- 中间产物：`builds/ai-probe/` 已清空；raw FBX 见 `assets/art/raw/`；完整过程见 git 历史
  （`faf8df3` M7AS 起 → `076441d` M7BG）与
  `~/.trae-cn/memory/.../project_memory.md` 的 2026-11-23 ~ 11-26 各节。

## 10. 快速操作清单（给下一个 Agent 的 TL;DR）

1. 打开团结 Cowork → 侧栏「AI资产生成」。
2. 建模：Rodin 2.5，150，选面数/精度；**下载得到灰模属正常**，别花 35 走格式转换。
3. 要贴图：重贴图 Tripo 均衡 60；下载 FBX（贴图可能内嵌，不一定有 `.fbm/`）。
4. 要骨架：Rodin 绑骨 225，人形 + Mixamo + 精确权重。
5. 要动作：UniMate 60，**英文**描述；产物只有 albedo+normal。
6. 交付格式：Blender 转 GLB（`export_apply=False` + `export_animations=True`）。
7. **重贴图产物别直接转 GLB**（蒙皮会错位），用 `transfer_uv_from_textured.py`
   把 UV+贴图迁到绑骨/动作那套骨架上，再导出 GLB。
8. 引擎接入：强制 `Metallic=0`；蒙皮网格包围盒用本地值；loop 自行设。
9. 配色不满意：先顶点色/整岛材质零积分修；要真 PBR 再花 60 重贴图——它不会丢骨架，
   但产物要按 §7 第 4 条做 UV/贴图迁移。
10. 每一步提交前核对参数并确认当日额度预算（300/天），失败不退分。
11. **部件级写实化路线（2026-11-28 M7BG 实测）**：头部这类高要求部位可以单独用
    Tripo H3.1 生成半身像 → Blender DECIMATE 减面 → 合并进已验证身体骨架，
    比整角色重生成便宜且不动已验证的绑骨/动作。
12. **别在卡片 hover 工具栏上盲点图标**（2026-11-26 实测）：生成记录卡片悬停后从左到右是
    `[不明小图标]`、`再次生成，回到快速生成`、`恢复`、绿色 `下载 FBX`；「恢复」是**第三个**（箱子带向上箭头），
    第二个（环形箭头）是「再次生成」。曾把「下载」点成「废弃」，误删后可在顶部「已废弃」筛选视图里
    用第三个图标恢复（提示条「已恢复 1 条记录」）。
