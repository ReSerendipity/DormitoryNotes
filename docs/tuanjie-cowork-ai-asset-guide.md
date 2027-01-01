# 团结 Cowork 使用与 AI 资产生成指南（Agent 版）

> 本文档面向需要在「团结 Cowork」程序中生成游戏 AI 资产的 Agent，内容来自
> DormitoryNotes 项目 2026-11-23 ~ 2026-12-16 的实测（含踩坑），仓库现状读数按
> 2026-12-19 工作区复核。凡标注「实测」的结论均有产物与读数支撑；标注「面板价」
> 的价格来自程序界面明码标价。注意：本程序「团结 Cowork」是 AI 资产生成工具，
> 与「团结引擎」（Tuanjie Engine，Unity 中国版）无关，本项目引擎是 Godot 4.7.2。
> 执行任何消耗积分的操作前，先读第 6 节「积分与额度」和第 8 节「决策规则」。
>
> **历史哈希提示**：2026-12-19 本地执行过 DCO 补签与 Git LFS 历史重写，2026-12-19
> 前的旧短哈希多数已不可解析。本文以文件路径、脚本名和报告名定位证据；查旧提交请用
> `git log --grep=<工单号或标题>`。`.gitattributes` 已把图片/GLB/FBX/BLEND/音频/字体
> 纳入 LFS；截图或导出后注意 `git status`，不要误提交非本轮产物。

---

## 1. 程序概览

| 项目 | 值 |
|---|---|
| 程序名 | 团结 Cowork（Tuanjie Cowork） |
| 包标识 | `dev.codelycowork.desktop`；实测横跨 appVersion 2.2.4（11 月）→ 2.3.1（12 月） |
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
   注意：`另存为` 对话框出现比预期慢（实测 8~12s），且可能被其它窗口挡住；主窗口在
   保存后可能被最小化，需要先恢复窗口再继续。
5. 生成任务是异步的：提交后要轮询任务列表/预览区变化来判断完成，不要按固定等待时间赌。
6. **App 2.3.1 的 UIA 树更完整（2026-12-02 实测）**：`资产生成` 面板里的能力开关、
   提示词框、`开始生成` 可按 `element_id` 直接点，但每次操作前仍需重新观测，不沿用旧 id。
7. **选资产库模型当输入模型会重置操作类型**：点「我的资产」条目会填 `输入模型`，同时
   把 `编辑操作` 重置为「骨骼绑定」（面板显示 225 积分）。要做动作必须再点 `生成动作`
   → `UniMate`，确认面板出现「消耗 60 积分」和「模型已就绪」后才提交。
8. **下载前确认版本**：结果卡片和视口版本是两套状态；先点「本次生成」对应卡片 + 视口
   `V2` 页签，确认下的是绑骨版/最终版再下载。下载时 App 会先写
   `.cowork-download-*.part` 再改名，且可能重复弹「另存为」；以目标文件实际存在且大小
   合理为准。曾出现 HYMotion 任务完成、弹了另存为但文件未落盘（§3.5）。
9. **前台与坐标点击**：坐标点击前先把 Cowork 主窗拿到前台，否则 webview 可能收不到
   点击（标题栏按钮是原生控件，会误判「点击可用」）。
10. **卡片 hover 工具栏顺序（2026-11-26 实测）**：从左到右是 `[不明小图标]`、
    `再次生成/回到快速生成`、`恢复`、绿色 `下载 FBX`；「恢复」是第三个，第二个环形箭头
    是「再次生成」，别点错。误点废弃后在顶部「已废弃」筛选视图用第三个图标恢复。

## 3. 能力清单与价格（面板价 + 实测）

### 3.1 图片生成
- 模型：Seedream 5.5；规格 1K·1:1；**35 积分/张**（面板价）。
- 带参考图：**49 积分/张**（2026-12-15 实测，3:4 880×1168 参考图加价；用于生成头颈正面参考）。

### 3.2 3D 建模
| 模型 | 价格 | 实测备注 |
|---|---|---|
| Rodin 2.5 | 基础 **150** | 面数可选 不限/2万/6万/15万/50万；精度 极速/快速/均衡/高精度/极致。本项目用「2万面 + 极速」出 19,142 tris 单体角色（v2 路线） |
| Rodin Lowpoly | **165** | 四边面/FBX/GLB/PBR，可设目标三角面 200–20,000 |
| Tripo H3.1 | 图生 3D 实测 **200**（v4 全身 / v4·v5·v6 头颈半身像）；15 万面档 + 极致 8K 实测 **334**（v3 出 144,018 tris / 8K 源贴图） | 正视图为主图，可再加背面图做双视图；产物面数很高（全身 1,480,990 tris；头颈半身像 1,433,092–1,496,282 tris），必须 Blender 减面/合并。PBR 贴图常内嵌 FBX，且 Godot 不能直接导入其 JPEG/ORM（§5） |
| 混元 3D 3.1（含极速版） / Hy 3.1 | 面板价 | 未实测 |
| Tripo P1 | **250** | 未实测 |
| Tripo P2 | 需订阅 | 未实测 |

**关键实测结论（v2 路线）**：Rodin 2.5 直接「下载模型」拿到的是无贴图灰模——无 albedo、
无顶点色、单一灰材质（0.7354），视口里看到的颜色不会进 FBX。要贴图必须走 3.4「重贴图」。

**Tripo H3.1 关键实测结论（v3/v4/v6 路线）**：
- 图生 3D 的写实度明显高于 v2 灰模，适合「整身首轮」或「只重做头/单件」；但会生成重复
  部件（v4 身体胸前额外长出一个完整背包）与大量 UV 拼贴色块，需要 Blender/零积分修模。
- 重生成同一部位**会换脸/换造型**；能用零积分改模（抬头、收领口、收发量）时优先改模，
  必须重生成时先和用户确认（v5/v6 每轮 249 积分，见 §4.3）。

### 3.3 绑骨
- 可选服务：Rodin **225**（人形 + Mixamo 实测 **52 骨**）/ Tripo **225**（双足人形实测
  **67 骨**，Unity 规范）/ MIA / UniRig。
- 骨骼类型：人形/四足/鸟类/龙形/巨兽/自动识别/自定义。
- 骨骼规范：Mixamo/UE5/Unity/ActorCore。
- 权重：精确（人形）/通用。
- 动作选项：只绑定骨架 / Rodin 动作库 / 自带 FBX 动作。
- 实测产物：`ai_avatar_v2_rigged` 为 52 骨 Mixamo；`ai_hero_v3/v4_rigged` 为 67 骨 Unity
  （与 v4 后续动作/换头共用）。v3 时曾因重复点击「骨骼绑定」扣了两次 225，界面提交前确认
  已选任务、不要连点。

### 3.4 重贴图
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
| HYMotion（混元角色动作） | **30** | 实测 v4 冲刺产物为 SMPL-H 52 骨、5s/150 帧，帧 125–145 确有冲刺循环；重定向到 v4 67 骨后步幅仅 0.228m、clip 地速 0.683 m/s、脚底离地 0.15m、手臂摆动丢失，**不可用** |
| UniMate | **60** | 需**英文**动作描述；适用于已绑骨人形或 Rodin 四足 FBX，可重定向。v2 走路实测输出 2.000s / 40+ 轨（`Reconstructed_Action`），loop=0 需自行处理；v4 冲刺实测 67 骨 / 1.97s / 60 帧，相对髋步幅 0.298m、clip 地速 0.303 m/s（比现有 run 派生还小），不可用 |

**动作服务结论（2026-12-02 实测）**：
- **长步幅位移动作（walk/run/sprint）不要指望 AI 动作生成**：UniMate 60 与 HYMotion 30
  两条路线都试过，产出的步幅远低于 4–6.5 m/s 需求，重定向后还会丢手臂摆动/离地；不要再花
  积分重试。位移动作走 Mixamo / Blender 重定向。
- **姿态类也易失手**：WO-09 五次 UniMate 姿态生成（300 积分）仅 `crouch_idle` 直接可用
  （且首末帧循环接缝很差），`sit` 半合格，`look_back` 两次都没做对、2 条报废。随后
  `sit` / `look_back` / `sit_bench` 全部改为零积分 Blender 程序化派生
  （`art/tools/derive_hero_poses.py` / `append_hero_v4_poses.py`）反而合格。
- 若确实要买动作：先明确是「位移类」还是「单条静态姿态」；姿态类最多试 1–2 次，不行立即转
  Blender 派生。

### 3.6 「准备完整文件包 / 格式转换」——**35 积分，实测无效，勿再走**
- 对 Rodin 2.5 极速输出的灰模做「格式转换」，产物字节数与原文件一致、仍无贴图。
- 想要贴图请直接用 3.4 重贴图（60 积分），不要指望这 35。

### 3.7 音频
- 生音效 SFX：**9 积分/1s**；生 BGM：**30/5s、48/8s、90/15s**。
- 格式：WAV/MP3/AAC/FLAC。
- 可选模型：生BGM音乐 / 11音乐 / 火山纯音乐 / MiniMax Music 3.0 / Mureka Music v9 / 11音效 / 语音合成 / MiniMax 声音克隆。
- 本项目未实测（BGM/音效倾向代码生成，见第 8 节）。

## 4. 已验证的完整角色链路（按代际）

### 4.1 v2 路线（2026-11-23~27，已降为兜底）：Rodin → Tripo 重贴图 → Rodin 绑骨 → UniMate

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

### 4.2 v3/v4 主线（2026-11-30~12-04）：Tripo H3.1 图生 3D → Tripo 绑骨 → Blender/HQ 精修

```
参考图（正面，可加背面，0 积分）→ Tripo H3.1 图生 3D（200；高规格档 334）
→ Tripo 绑骨（225，双足人形，67 骨 Unity）→ Blender 减面/重定向/前片修复
→ HQ 精修（v4 头颈、v5/v6 换头）→ Godot 导入
```

| 阶段 | 做法与实测 |
|---|---|
| v3 首轮（11-30） | Tripo H3.1 15 万面档 + 极致 8K（**334**）出 144,018 tris / 8K 源贴图；Tripo 绑骨 225×2（重复点击多买了一份，取 V2）+ UniMate 走路 60，本轮共 **844**。产物 `ai_hero_v3_tripo.fbx`、`ai_hero_v3_rigged.fbx` |
| v4 全身（12-01） | 先用零积分 2D 生成正面/背面参考图 `reports/ref-c1-hero-fullbody-front.jpg` / `-back.jpg`；Tripo H3.1 用「正面·主图 + 背面」双视图（**200**）出 1,480,990 tris、2048² basecolor+metallic+normal+roughness（内嵌）；Tripo 绑骨 225 → **67 骨**（Unity）。raw：`ai_hero_v4_tripo.fbx` 51.6MB、`ai_hero_v4_rigged.fbx` 63.7MB |
| v4 Blender | `art/tools/retarget_hero_v3_locomotion.py` 将 v2 已验证走路重定向到 v4 骨架并减面到 **119,500 tris**（body 107,700 + head 11,800）；`ai_hero_v4_basecolor.jpg` 2048²；产物 `assets/art/models/avatar/ai_hero_v4_all.glb` 5,344,216 B / 67 骨 / 7 clip |
| v4 前片修复（HQ-06，0 积分） | v4 身体胸前额外生成一个完整背包：删其 8,825 顶点 / 约 15,250 tris；补 170 顶点 / 288 tris 弧形前片 + 26 tris 窄拉链；背侧旧包缩比 0.85/0.80。脚本 `art/tools/build_hero_v4_hq_frontfix.py` → `ai_hero_v4_hq.glb` |
| v5/v6 换头（12-15/12-16） | Seedream 5.5 参考图 **49** → Tripo H3.1 头颈 bust **200**（v5 1,496,282 tris / v6 1,483,174 tris，raw 约 51.6–53.8MB）→ `art/tools/head_swap_v5.py` 把新头接到既有 67 骨/7 clip 上；v6 定稿 `HEAD_TRIS=16000`（实出 15,646 tris）并删脸颊浮片 154 面，GLB **5,556,280 B** |

**预算口径参考**：v4 全身首轮 425（200+225）；每次「只重出头」249（49+200）；不要轻易
重跑整身 425+，因为重生成全身会同时改变身体/背包/UV，后续前片修复与图集重绘都要重做。

### 4.3 当前 HQ 主角规格与头颈换头实测（2026-12-16 定稿）

`assets/art/models/avatar/ai_hero_v4_hq.glb`（2026-12-19 复核）：

| 项 | 值 |
|---|---|
| 文件大小 | 5,556,280 B |
| 面数 | **108,096 tris**＝`hero_body` 92,450 + `hero_head` 15,646 |
| 骨骼 | 67 骨（Unity 规范；含 `Left_Eye`/`Right_Eye` 空节点，权重为 0） |
| 动作 | 7 clip：`idle` / `walk` / `run` / `crouch_idle` / `look_back` / `sit` / `sit_bench`（每条 201 通道） |
| 材质 | 2 个：`hero_body` / `hero_head`；GLB 内嵌图片 0 张 |
| 身高 | 1.709m（v6 头顶点对齐 1.709） |
| 贴图 | 运行时加载 `ai_hero_v4_basecolor.jpg`（2048²，743,807 B，2026-12-19 图集重绘版）与 `ai_hero_v4_head_basecolor.png`（2048²，2,981,943 B） |

**v5/v6 换头流程（`art/tools/head_swap_v5.py`）**：
1. Seedream 5.5 生 3:4 880×1168 正面头颈参考图（`reports/hero-head-ref-v5.png` / `-v6.png`，提示词写明「头端正平视、脖子自然舒展、不缩脖子、齐耳短发发尾收在脸颊两侧、下巴和脖子露出」），**49 积分**。
2. Tripo H3.1 用该图作「正面·主图」出 bust（**200 积分**）→ `assets/art/raw/ai_hero_v4_head_bust_v5.fbx` / `_v6.fbx`（1,483,174–1,496,282 tris）。
3. 换头：bust 绕 Z 转 180°（Tripo bust 脸朝 +X）→ 按头宽比缩放 0.4534（头宽 0.5139→0.233）→ 颈段中心对颈轴 `(-0.016, -0.013)` → 头顶对齐 1.709 → 切掉 `z<1.368` → 减面到 `HEAD_TRIS`（v6=16000，实出 15,646）→ 按高度绑 `Head`/`Neck`/`UpperChest`（分带 1.496 / 1.411 / 1.360）→ 写回 `hero_head` 材质并保留 7 条动作。
4. v6 额外 `V6_SCRAP_CLEAN`：删左脸颊（y −0.14~−0.092、z 1.49~1.56）外悬灰白浮片 154 面；v6 发壳直接包到颈侧，v5 遗留的「发壳-颈柱/脸颊楔形细边」消失。
5. 补修 `art/tools/fix_neck_clip_v5.py`：领口以下颈柱径向收细（`z<1.388` 满收→`1.430` 不动；`r<0.075` 全收→`r>0.105` 不动；k=0.35），避免颈柱（半径 0.083–0.105m）被身体领口内缘（0.065m）切穿。

**换头踩坑（必须记住）**：
- **蒙皮网格必须烘进骨架空间**：GLB 骨架节点自带 1.7001 缩放；直接把 bust parent 到骨架会让缩放乘两遍，头飞到 y 2.28~2.91。用 `bust.data.transform(arm.matrix_world.inverted())` + 单位 basis。
- **切面 1.340 太低**：bust 自带肩膀会从夹克胸口穿出白色尖刺；抬到 **1.368**（藏在领口 1.392 以内）才干净。
- **不要删 bust 水手领残片**：v6d/v6e 试过删残片，会露出身体网格平切领口断面，锯齿更难看；保留 bust 自带领子。
- **发壳自动加厚/补内盖全部失败**：`solidify`（9mm）两次都导致碎块/内外翻转；手工 scalp cap 思路 6 次程序化尝试全部失败（网格不规则、会穿出脸颊）；`cull_disabled` 无变化，确认是几何缺口。最终靠 **v6 重新生成「头发包到颈侧」的头**解决，别继续在旧发壳上写自动修法。
- **重生成必然换脸**：v5/v6 与旧脸不是同一张；近距下 v6 右嘴角有一小块减面造成的皮肤小尖，常见距离不可见。

## 5. 导出格式与引擎接入事实（Godot 4.7.2 实测）

1. **FBX 进 Godot**：Rodin/Tripo 系 FBX 是极小尺度 + Z-up；历史低模需 **×100 缩放 + 绕 X 轴 -90°**。v4 HQ GLB 已在 Blender 预处理到 1.70m / 脚底原点，加载 `scale=1`，旋转 270°（Tripo rig 正面 +X）。
2. **GLB 更省事**：Blender 转出的 GLB 自带贴图与动画（v2），尺度正常，Godot 直接可用。v4 HQ 则刻意**不内嵌贴图**（内嵌 0 张），贴图独立加载并在运行时按表面覆写材质。
3. **动画版 GLB 缺 roughness**：glTF 默认 metallic=1 会把裤面渲染成亮塑胶；v2 时代在引擎侧强制 `Metallic=0 / Roughness≈0.86`；v4 身体用 `AlbedoTexture + roughness 0.62 / metallic 0`，头部用 `HeroHeadShaderCode`（发丝 roughness 0.66 / tint 0.10 / specular 0.15 / rim 0.07；皮肤 roughness 0.70 / specular 0.14）。
4. **蒙皮网格的包围盒陷阱**：Godot 里蒙皮网格由 Skeleton3D 驱动，**MeshInstance3D 自身变换不参与渲染**。用 `global_transform * mesh.get_aabb()` 判断朝向会误判（实测把直立模型误判成 Z-up 躺姿）；应使用 `mi.get_aabb()`（本地值）或 `mi.skin != null` 跳过翻转逻辑。
5. **动画 loop 标记为 0**：UniMate 输出的循环需要引擎/Blender 侧自行设为循环。GLB 的「默认动画」也不可信，消费端必须显式按 clip 名选（`ResolveAiClips` 两轮扫描：先认领 `crouch*/look*/sit*` 姿态 clip，再认 `idle/walk/run`）。
6. **导入卡顿坑**：`godot --headless --import` 会重扫 `reports/` 下几千张截图导致长时间挂起。解法：临时给 `reports/` 加 `.gdignore`，轮询 `.godot/imported/<name>.glb-*.scn` 的 mtime 判断导入完成，完成后删 `.gdignore`、`git checkout -- project.godot`、清理未跟踪的 `reports/*.import`。这只解决 **Godot 编辑器导入**；gdUnit4Net 打包不认 `.gdignore`，见第 9 条。
7. **GLB 内嵌贴图会被 Godot 抽成同名旁挂文件**（v2 实测）：导入 `xxx.glb` 后，`assets/art/` 下会多出 `xxx_tripo_model_basecolor.jpg / normal.jpg / roughness.png`，导入场景直接引用这些外部文件，删掉就 `Resource file not found` → 场景加载失败。**这些旁挂文件必须和 .glb 一起入库**。v4 HQ 不内嵌图片，无此问题，但 `ai_avatar_v2_uni.glb` 仍有 6 张旁挂贴图。
8. **动作时长会被场景帧率改写**：UniMate 的走路循环是 60 帧，按 **30fps** 才是 2.0s；Blender 默认 24fps 会导成 2.5s。转 GLB / 重新导出时**在两次 FBX 导入之后、导出之前**设 `scene.render.fps = 30`；`bpy.ops.wm.read_factory_settings()` 会把 fps 重置为 24，必须在导入前设，否则整批 AI clip 被压成 0.8× 速。导出前还要确认 `arm.data.pose_position = "POSE"` 并 `bpy.context.view_layer.update()`；若停在 `"REST"`，导出的 7 条 clip 会全部变成静止帧（HQ-07 实测）。
9. **builds/ 下的 .blend 会掐断整批 reimport，gdUnit4Net 需要嵌套 project.godot**：
   - `builds/` 里残留 20 个 `.blend` 会让 Godot Blender 导入器报错、`--headless --import` 整批中断 → 给 `builds/` 加 `.gdignore`（已 gitignore）。
   - **gdUnit4Net 的 `GodotProjectPacker` 不认 `.gdignore`、也不认 Windows Hidden**，只跳过 `.godot`/`bin`/`obj`/含 `project.godot` 的嵌套工程。`tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` 已在 Build/VSTest 前自动为 `builds/` 与 `reports/` 生成 `config_version=5` 的 `project.godot` 跳过标记（两者已 `.gitignore`）；`tests/Integration/TestResults/` 也不入库。不要用 `--no-build` 绕过，也不要把 `.gdignore` 当万能跳过。
10. **改完 GLB 必须手动重导入**：Godot 运行时不会自动刷新改动过的 GLB；先跑 `godot --path . --headless --import`，确认 `.godot/imported/*.scn` 时间戳刷新后再截图，否则拍到的仍是旧资产。
11. **Tripo JPEG/ORM 解码坑**：Godot 4.7 导入 Tripo 的 4K JPEG / 2048² ORM PNG 报 `ERR_FILE_CORRUPT`，或 `.import` 卡在 `valid=false` 只剩 `.md5`、运行时 `GD.Load` 返回 null（`hero head basecolor missing`）。处理：
    - GLB 只保留几何与纯色材质，贴图独立加载；
    - 头部贴图直接写 **PNG**（v4/v5/v6 均如此）；
    - 身体 JPEG 用 PIL 重存为 baseline JPEG（Blender `image.save()` 写出的 JPEG 可能 `valid=false`）；
    - 多表面资产必须用 `SetSurfaceOverrideMaterial` **按表面**覆写（材质名 `hero_head` 走头贴图，其余走身体图集）；节点级 `MaterialOverride` 会把两张贴图压成一张。
12. **仓库资产治理（2026-12-19 起）**：
    - `.gitattributes` 将 `png/jpg/jpeg/glb/fbx/blend/wav/ogg/mp3/ttf/otf` 纳入 Git LFS；生成/试导产物若不入库不要留在受控目录，避免误提交 LFS 指针。
    - 文档、脚本、报告不得写本机用户目录路径（`tools/check_local_paths.py` 门控；用 `<user>` 占位符或仓内相对路径）。
    - 导出预设已统一排除 `devtools/*,tools/*,art/*,docs/*,local/*,reports/*,builds/*,tests/*` 等非运行期目录；`assets/art/raw` 靠 `.gdignore` 不进入导入/导出，但实体仍在 LFS 中占体积。

## 6. 积分与额度机制（务必先读）

- 该程序**每天 300 免费积分**（用户口径，已记入项目记忆）。
- 历史账目（均只作量级参考，**不要拿来推算当前余额**）：
  - 2026-11-23 首轮试跑 450；11-24 v2 主角链路 530（150+35+60+225+60）；11-25 v2 全链路 495（150+225+60+60）。
  - 2026-11-30 v3 首轮约 844（Tripo H3.1 334 + Tripo 绑骨 225×2 + UniMate 60）。
  - 2026-12-01/02 v4 全身 425（Tripo H3.1 200 + Tripo 绑骨 225）；12-02 冲刺尝试 90（UniMate 60 + HYMotion 30，均弃用）；12-02 头颈 bust 200；WO-09 五次姿态 300（仅 crouch_idle 可用）。
  - 2026-12-15 v5 换头 249（Seedream 参考图 49 + Tripo H3.1 200）；2026-12-16 v6 换头 249（49+200）。
- **余额核对**：2026-11-26 实测 App 内没有常驻余额，左下角个人信息 →「积分」/「升级套餐」会跳浏览器 `https://codely.tuanjie.cn/dashboard/usage`（用量管理页，显示「赠送积分 + 订阅积分 + 增值包积分 = 总积分」与每日签到进度）；2026-12-02 复测时面板「积分」子菜单也曾直接显示 1,430（App 内唯一读数）。入口/展示会随版本变化，**提交前当场核对最新余额与批次到期日**。
- 历史读数：2026-11-26 界面总积分 **1,525**（全部来自赠送积分，订阅/增值包 0）；两批各 300 分别到期 11-28（已用 275/300）与 11-30（0/300）。12-02 面板读数 1,430，WO-09 后推算约 1,130；12-15 报告记累计约 2,400 → 2,151（各日发放/到期批次导致差额，不能简单相加）。2026-12-16 v6 消耗后余额未记录，以 dashboard 为准。
- **积分有到期日**：攒着不用会作废——当天该花就花，别攒到月末；但也不要在没确认需求时提前花。
- 计费发生在**提交生成任务**时，不在下载时。失败/不满意的任务不退积分——所以：
  1. 执行前把参数（面数/精度/骨骼规范/参考图/英文动作描述）确认清楚；
  2. 不确定的先问用户或先做零成本验证（Blender/引擎侧能做的都不要花积分）；
  3. 单角色 v2 全链路 495、v4 全身 425、重出头每轮 249（另加 49 参考图）；规划时按「日额度 300」切分步骤，超过 300 要提前说明跨天。

## 7. 零积分后处理（改配色/改材质/改头型）经验

生成资产配色或局部几何不贴参考时，**优先零积分方案**，实测可行路径：

1. **按面拆材质槽**（失败教训）：Tripo 网格是大量碎片岛（v2 728 个），按面/按骨骼权重切「袖子」会切进躯干，产生锯齿与白斑。材质槽按完整岛/独立覆盖件拆（背包、头发），不要按局部面猜。
2. **顶点色平滑过渡**（成功方案，v2）：Blender 里按几何位置烘 `COLOR_0`：
   - 过渡函数用 smoothstep，本项目 `|x|` 从 0.115→0.145 上藏青，手部按 Hand/Thumb 权重回退原色；
   - **颜色值要补偿一次 linear→sRGB**（Blender 导出顶点色会做一次转换），目标 (0.15,0.18,0.27) 实际存 (0.022,0.032,0.065)；
   - 导出参数坑：`export_vertex_color='ACTIVE'` 必须配 `export_all_vertex_colors=False`，并设 `active_color_index=0 / render_color_index=0`，否则 COLOR_0 可能是全白（数据跑到 COLOR_1）；
   - 引擎侧启用 `VertexColorUseAsAlbedo=true`；只压暗不能提亮（裤侧白条、白鞋无法靠顶点色变亮）。
3. **整岛拆材质**：背包这类独立部件可按岛拆出单独材质槽；引擎侧加极弱 emission 提亮纯黑贴图。
4. **贴图迁移（2026-11-25，v2 重贴图产物唯一可用路径）**：
   Tripo 重贴图 FBX 的骨架别直接用（glTF 往返后蒙皮错位），而是把它的 UV + 4 张贴图迁到 Rodin 绑骨/UniMate 动作那套已验证的 walk 骨架上：
   - 两边三角面数应相同、polygon 顺序与 loop 数一致（实测 `uv_index_copied=19,846 / mismatch=0`；后来同源导入面数会变成 19,142，仍以 `mismatch=0` 为判据，不要只看面数）；
   - 拷完换材质（basecolor + normal + roughness，metallic 强制 0），再从 walk 骨架导出 GLB；
   - 脚本：`tools/blender/transfer_uv_from_textured.py`（walk.fbx + textured.fbx → glb）。
5. **v4 前片拓扑修补（2026-12-06，0 积分）**：胸前重复背包删掉后会露出背侧包内壳；正确做法是按坐标/连通块删前包（`max X < -0.10`、`min X <= -0.18`、`z 0.74..1.36`、`|y| <= 0.20`）→ 补 10×16 弧面白前片（UV 取身体图集白布料区）→ 加 26 tris 藏青拉链 → 背侧包缩比。脚本 `art/tools/build_hero_v4_hq_frontfix.py`；先备份 clean 版 GLB。
6. **局部顶点修模三件套（2026-12-15，0 积分）**：
   - `art/tools/tilt_hero_head_v4.py`：绕骨架 +Z 倾 −8.5° 抬头（枢轴颈段质心）、LIFT +8mm、BACK +6mm，smoothstep 只动颈部以上，避免撕裂领口；
   - `art/tools/drop_hero_collar_v4.py`：高度 1.350→1.396、半径 0.150→0.215 双 smoothstep 下压领口 8mm，让颈段露出；不要硬截断半径（会剪出折痕）；
   - `art/tools/slim_hero_hair_v4.py`：按 `|z|` 收两侧发量 7%（k=0.07），脸中线 `|z|<0.070` 完全不动；窄过渡带会在大阳穴出现内外层穿插折痕，过渡带至少 0.070→0.126。改动前留 `.bak-*` 备份。
7. **头颈换头/收细颈柱（2026-12-15/16）**：`head_swap_v5.py` 把新 Tripo bust 接到既有 67 骨/7 clip（见 §4.3）；`fix_neck_clip_v5.py` 只收领口以下颈柱；`merge_hero_head_v4.py` 是 v4 初代头颈合并脚本（按颈段中心对齐，不要按头宽中心对齐，否则整颗头前移）。
8. **图集级局部重绘（2026-12-19）**：`art/tools/rework_hero_blouse_atlas.py` 修复 Tripo 身体图集的白/藏青拼贴色块（第三人称背部读作锯齿补丁）：
   - 纯高斯柔化无效，因为边界是 UV 岛界硬边；做法是把 UV 跨 0/1 unwrap 后 3D 光栅化回图集，按高度/位置分类（上衣区 `0.77≤y≤1.43`、裤/鞋 `y<0.77`、拉链中线保护、背包连通块保护 48 个分量），再把深/中色像素提亮到白参考色并保留褶皱明暗；
   - 同一像素被不同分类三角形覆盖（7.5% conflict）不重绘；分类边界 8px 内不重绘防串色；输出 JPEG quality=95/subsampling=0，结果与仓库图集逐字节一致；
   - 具名 NPC 共用同一图集，制服也一起变干净。
9. **眼睛/表情事实**：v4/v6 的 `Left_Eye`/`Right_Eye` 只是骨架空节点，所有顶点权重为 0，没有 Jaw/Eyelid/Brow；贴图眼不能做真实注视/眨眼。别把骨骼名当成可动能力；要做必须另做独立眼球/眼睑或形态键。
10. **发壳自动修复失败清单**：`solidify` 两次失败、程序化 scalp cap 六次失败、`cull_disabled` 无效；Tripo 单层发壳法线不连续、拓扑零碎，不要继续写「自动补发片」脚本，宁可重生成一版头发闭合的头（v6 已证明）。

## 8. 决策规则：什么该用 Cowork，什么不该

**适合 AI 生成**（本项目结论）：
- 主角/NPC 等人的**整身首轮**或**单件高要求部位**（如头颈半身像）：写实比例、绑骨、初始 PBR 贴图是代码/手搭最难追平的维度；
- 需要 PBR 贴图的单体道具，以及 2D 参考图/海报/板报（Seedream 5.5，1K 35 / 带参考 49）；
- 音频（若不用代码生成）。

**不适合，维持程序化/Blender**：
- 建筑、校门、精确场景语义（文字、布局、尺寸都要可控）；
- 已有成熟 Blender 管线且门禁锁死数值的内容；
- **长步幅位移动作**（UniMate / HYMotion 都已实测没给够步幅）——改用 Mixamo / Blender 重定向；
- **局部/全身姿态类**（`look_back`、`sit`、`sit_bench` 反复失败）——改 Blender 程序化派生（`derive_hero_poses.py`）；
- **直接复用 Tripo 身体/头部 normal/roughness/AO**：身体低模 UV 与高模不一致（余弦 0.0039）；头部虽有 UV 但运行期 normal/roughness 产生黑斑/银灰斑块，已判弃；当前只用 basecolor + 运行期着色器；
- **自动脚本修 Tripo 碎拓扑/发壳/胸前矛盾几何**：多次失败，优先重生成对应部件或人工修。

**替换前必查的兼容项（2026-12-19 主角口径）**：
- LOD0 面数 ≤ 120,000：v4 HQ 当前 **108,096**（body 92,450 + head 15,646）过；v2 旧 20,000 口径仅适用于旧链路。
- 材质数：v4 HQ 2 个（`hero_body` / `hero_head`）过；不要按面拆更多槽。
- 身高/骨架：1.709m；67 骨 Unity；7 条 clip 显式存在且逐条对比通过。
- 贴图：2048² 两张（body JPEG 744KB + head PNG 2.98MB）；确认导入为 VRAM 压缩 + mipmap；移动端内存按 2048²×2–4 张评估。
- 视觉近景：用 `--hero-closeup-shot` 拍 6 张（1m 正/3/4/侧/背、3.1m 全身、背包近景），并复拍 `--ctl02-frames` 48 帧确认无穿插/破面；主观美术与「像不像参考」仍需人工终验。
- 资产替换后跑 `dotnet build`、xUnit、headless（SPIKE/P1A）、`--audit`、`--ctl02-frames`；2026-12-19 基线：xUnit 772/772、SPIKE built=1818、P1A checks=1331、SCENE_AUDIT checks=221 na=1 failures=0 groups=48/48、gdUnit4Net 4/4。

## 9. 本项目当前状态速查（2026-12-19 复核）

### 9.1 当前主角资产与加载顺序

`src/PlayerAvatar.cs` 的 `TryLoadAiModel()` 顺序如下（全部缺失才退回 `avatar_mvp.glb` 或基元替身）：

| 优先级 | 资产（`assets/art/models/avatar/` 下） | 大小 | 读数 |
|---|---|---|---|
| 1 | `ai_hero_v4_hq.glb` | 5,556,280 B | **现役主角**；body 92,450 + head 15,646 = 108,096 tris；67 骨；7 clip；2 材质；内嵌图片 0 |
| 2 | `ai_hero_v4_all.glb` | 5,344,216 B | v4 原始减面版 119,500 tris；67 骨；7 clip；与 `ai_hero_v4_basecolor.jpg` 配套（无头贴图表面细节） |
| 3 | `ai_hero_v3_all.glb` | 5,715,528 B | v3 兜底；119,500 tris；67 骨；3 clip（idle/run/walk） |
| 4 | `ai_hero_v3_anim.glb` | 6,227,988 B | v3 首轮动画版；144,018 tris；67 骨；1 条 `Reconstructed_Action` |
| 5 | `assets/art/ai_avatar_v2_uni.glb` | 7,205,396 B | v2 校服配色+硬壳双肩包（52 骨/159 通道动态；6 张旁挂贴图） |
| 6 | `assets/art/ai_avatar_v2_texwalk.glb` | 3,983,956 B | v2 三贴图 walk（3,983,964 B 历史读数，现盘 3,983,956 B） |
| 7 | `assets/art/ai_avatar_v2_walk.glb` | 1,164,616 B | v2 顶点色近似、无 PBR |
| 8 | `assets/art/avatar_ai.glb` | 1,898,964 B | v1 改色版 |
| 兜底 | `assets/art/avatar_mvp.glb` | 2,667,144 B | 旧 Blender 卡通主角 |

- 朝向：`ai_hero_v4_hq.glb` / `v4_all.glb` / `v3_all.glb` 用旋转 **270°**；`v3_anim.glb` 用 90°；v2 系用 180°。
- 当前主角 **没有内嵌图片**；`ai_hero_v4_hq.glb` 运行时按表面覆写材质，表面名 `hero_head` 走 `assets/art/models/avatar/ai_hero_v4_head_basecolor.png`，其余走 `assets/art/models/avatar/ai_hero_v4_basecolor.jpg`。
- `assets/art/models/avatar/hero_v4_hq/` 里的 `body_basecolor_2048.png / body_normal_2048.png / body_ao_2k.png / head_normal.png / head_orm.png / head_roughness*.png` 是 HQ-02/03 试验与审计素材，**当前运行时不接入**，不要误接回。

### 9.2 取证/验证入口（改资产后按需重跑）

- 近景 6 张：`--hero-closeup-shot`（`src/HeroQualityShot.cs` 门控，输出 `reports/hero-closeup-*.png`、`hero-full-body.png`、`hero-backpack-closeup.png`）。
- 步态：`--ctl02-frames`（输出 4 条接触表，`CTL02_FRAMES_PASS strips=4 frames=48`）；`--p22-shot --p22-stride` 查滑步。
- 流程/UI：`--p3-evidence`、`--ui-panels-shot`。
- 全量：`dotnet build` → `dotnet test tests/DormitoryNotesGodot.Tests.csproj` → `--headless`（SPIKE/P1A）→ `-- --audit` → gdUnit 集成轨 `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj`。
- 其它涉及主角/人群的脚本：`art/tools/build_crowd_v5.py`（从 `ai_hero_v4_hq.glb` 重烘人群，KD 投影顶点色）、`art/tools/rework_hero_blouse_atlas.py`（身体图集重绘）、`art/tools/audit_hero_v4_glb.py` / `audit_hero_v4_blender.py`（审计）。

### 9.3 已知遗留 / 尚未解决（2026-12-28 复核）

- v4/v6 当前头两处近距小瑕疵（2026-12-28 复核，**未改资产**，原因见下）：
  - **画面右嘴角减面小尖**：最优几何候选在 glTF 坐标约 `x≈-0.122 / y≈1.481 / z≈+0.011`，是一枚减面残留的细长三角形（glTF 三角索引 f7593，顶点 4194/4233/4140：长 12.0mm、厚 0.41mm，法向与邻面差约 100°），同簇还有 f7723/f7454/f7485。该簇同时构成上唇边界与口角凹陷，删除/折叠/局部平滑都会改嘴型与身份特征，且没有低风险的拓扑替换；按 §8「Tripo 碎拓扑优先重生成或人工修」保持原样。仅近距可见。
  - **领口正中白色碎片**：像素级取证（对 GLB 做前视 z-buffer 光栅化并按 mesh 归属）显示该区域可见亮白像素**全部属于 `hero_head`**，不是 `hero_body` 面片、也不是身体图集 texel 泄漏；实质是 bust 自带的白色衣领/白衣残片从领口缺口透出（亮白三角集中在 `x≈0.0~0.10 / y≈1.35~1.41 / z≈-0.13~-0.08` 的颈侧带）。§4.3/§8 已明确不要删 bust 水手领残片（会更难看），故不处理。
  - 领口白边锯齿黑纹是 2048² 图集采样，不是破面；正常游玩距离两处均不可见。
- 眼睛是贴图眼，`Left_Eye`/`Right_Eye` 权重 0，不能真实注视/眨眼；无 Jaw/Eyelid/Brow。
- 身体图集仍有少量 texel 跨部件复用残留：背包接缝零星白点、包右下小块藏青残片、肩带整体偏白（已接受）。
- 头发为 Tripo 单层发壳（v6 已包到颈侧），没有独立 scalp cap/发卡；不要再做自动 solidify 或程序化内盖。
- 位移动作的 v4 clip 步幅来自 v2 重定向/派生；生产速度/步幅常量已按实测校准（2026-12-18 桌面 `--p22-stride` walk/run slip 均 0.00），但 AI 动作服务本身给不出长步幅这一结论不变。
- raw 目录 32 个文件约 **844 MB**（`ai_hero_v4_*.fbx`、`ai_hero_v3_*.fbx`、v2 三件及 `.gdignore`），其中 v4 的 sprint/sit/crouch/look_back 等姿态 FBX 与 HYMotion 证据均保留作历史取证；LFS 对象已于 2026-12-27 随 `origin/main` 推送（1395 对象 / 2.2 GB），清理前仍先确认无审计/报告引用。
- 内嵌制作机路径已清（2026-12-27）：`assets/art/raw/ai_hero_v4_headed_rigged.fbx` 里贴图 `FileName`/`Filename`/`Url` 的绝对路径已就地改为相对 `.fbm` 路径（长度前缀不变、字节数不变），`art/src/{cant,cls,dorm,gate,lib}/*.blend` 内嵌的绝对贴图路径与文件浏览器目录串同批改为仓内相对路径；解压后逐字节扫描 `HONOR` / `/Users/` / `C:\Users\<user>` 类关键字均 0 命中，Blender 导入与 GLB 导出读数与清理前一致。

### 9.4 v2 路线历史记录（2026-11-25~28，已降为兜底）

- 11-27 已把 `tuanjie_avatar_v2_*` 中性改名为 `ai_avatar_v2_*`，下文历史记录中的旧名按此对应。
- `ai_avatar_v2_uni.glb`（7,205,396 B）：M7BG 规格 3 材质槽 `tripo_tex_material` / `pack_shell` / `head_skin`；**旁挂 6 张贴图**（`*_tripo_model_basecolor.jpg / normal.jpg / roughness.png` + `*_head_basecolor.jpg / normal.jpg / roughness.png`）必须与 GLB 一起入库。
- v2 历次更新（详细读数见 `reports/archive/legacy/M7AU-avatar-compare-and-repo-tidy-2026-11-25.md` 与 git log `M7A*/M7B*`）：
  - M7AV/M7AW：顶点色近似版 `ai_avatar_v2_walk.glb` 与 Tripo 贴图迁移版 `ai_avatar_v2_texwalk.glb`；按 §5 第 7 条在两次 FBX 导入后设 30fps 重导，引擎读数回到 `len=2.0 / 52 骨 / 19,846 tris`。
  - M7AX：校服配色 + 硬壳双肩包（`paint_uniform_v2.py`），`pack_shell` 第二材质槽；`VertexColorUseAsAlbedo` 只在运行时覆写材质后生效，`tools/inspect_uni.gd` 复刻同一套覆写才看得到配色；顶点色与贴图线性相乘，只能压暗不能提亮（白鞋、裤侧白条做不到）。
  - M7AZ：背包拆 8 件（主壳 0.185×0.105×0.265 + 左右侧袋 + 顶提手 + 上盖分缝 + 前袋贴片）+ 手改肤色；新规格 19,142 tris body + 480 tris pack / 52 骨 / 3,871,552 B。
  - M7BA/M7BB：人群换同款；发壳加 13 片锥形发梢去头盔感（`hair_shell`）。整圈双层发片判废。`pack_shell` 深色写在 `albedo_color`（无贴图），覆写要乘不能赋值。
  - M7BE/M7BF：发尾加密到 19 片 + 背包壳压镜面；几何眉毛/上睫毛 + `face_skin` 哑光。
  - M7BG：头部整体换成 Tripo H3.1 写实头颈肩半身像（原始 1,477,996 面，DECIMATE 到 44,999 后并入，`merge_v26.py`），新增 `head_skin` 材质槽（运行时 roughness 0.78 / specular 0.16），收颈 + 领口内衬封 V 区；`hair_shell / face_line / face_skin` 三个旧槽面数归零，旧 3 槽变为 `tripo_tex_material / pack_shell / head_skin`。
- v2 历史证据：`reports/p22-m7au-over-shoulder-dusk.png`、`reports/M7AZ-contact-sheet-2026-11-26.png`、`reports/M7BB-contact-sheet-2026-11-26.png` 等；v2 完整合成过程见 git 历史 `M7AS` 起各提交与 `reports/archive/legacy/M7AU-avatar-compare-and-repo-tidy-2026-11-25.md`。
- v2 已知限制（当前已被 v4/v6 取代）：裤侧白条/鞋色无法靠顶点色提亮；背包越肩偏宽；白毛/花衣问题在 2026-12-19 由 `build_crowd_v5.py` 从 `ai_hero_v4_hq.glb` 重烘人群修复（提交 `6da4881`）。

## 10. 快速操作清单（给下一个 Agent 的 TL;DR）

1. 打开团结 Cowork → 侧栏「AI资产生成」；操作前先读第 6 节额度核对与第 8 节决策规则。
2. **整身新主角首选**：2D 正面+背面参考图（`GenerateImage`，0 或 35/49）→ Tripo H3.1 图生 3D（200）→ Tripo 绑骨（225，双足人形，67 骨）。老 Rodin 2.5 495 链路是 v2 兜底，不再是主线。
3. **只重做头/单件**：Seedream 5.5 带参考图（49，3:4 正面头颈）→ Tripo H3.1（200）→ `head_swap_v5.py` 接入既有 67 骨（保持 7 clip）→ `fix_neck_clip_v5.py` 收颈柱。每轮 249；重生成会换脸，先确认。
4. 建模/绑骨/生成动作参数提交前确认面板；**不要连点**（v3 曾重复扣 225×2）；从「我的资产」选输入模型后记住 `编辑操作` 被重置为「骨骼绑定」。
5. 不要花 35 走「格式转换」；要贴图走 §3.4 重贴图；下载后确认 `.part` 已改名为目标文件且大小合理。
6. 交付格式：Blender 转 GLB（`export_apply=False` + `export_animations=True`）；导出前切回 `pose_position="POSE"`、在两次导入之后设 `scene.render.fps=30`、刷新依赖图。
7. 贴图：Tripo 的 4K JPEG/ORM PNG Godot 解码失败 → GLB 只留几何/纯色，头贴写 PNG，身体 JPEG 用 PIL baseline 重存；多表面资产按表面 `SetSurfaceOverrideMaterial` 覆写，不要节点级 MaterialOverride。
8. 减面/合并后按 §4.3 对头颈：骨架节点自带 1.7001 缩放，bust 必须烘进骨架空间；bust 转 180°、按头宽 0.4534、切面 1.368、绑 Head/Neck/UpperChest；别删 bust 水手领。
9. **别为位移动作花积分**：UniMate/HYMotion 长步幅都失败，改用 Mixamo/Blender；姿态类最多试 1 次，不行立刻 `derive_hero_poses.py` 派生。
10. 配色/前片/发量/图集问题先零积分修（`tilt_hero_head_v4.py`、`drop_hero_collar_v4.py`、`slim_hero_hair_v4.py`、`build_hero_v4_hq_frontfix.py`、`rework_hero_blouse_atlas.py`）；发壳自动 solidify/scalp cap 已多次失败，别硬修，重生成闭合头发版（v6 路线）。
11. 改完 GLB 必须跑 `godot --headless --path . --import` 刷新 `.scn` 再截图；只改代码不重导可能拍到旧资产。
12. 资产门禁：`--hero-closeup-shot` 6 张近景 + `--ctl02-frames` 48 帧 + `dotnet build/test` + headless（SPIKE/P1A）+ `--audit`；当前基线 2026-12-19（xUnit 772/772、SPIKE 1818、P1A 1331、audit 221/0/48）。
13. 不要碰 `.gdignore` 当 gdUnit 跳过方案：`builds/`、`reports/` 的嵌套 `project.godot` 由集成测试工程自动生成，保留 `.gitignore` 即可；raw 目录有 `.gdignore` 但仍占 LFS 体积。
14. 记录页/提交页注意：2026-12-19 起 GLB/FBX/贴图走 Git LFS，文档/脚本不得写本机用户目录路径（`tools/check_local_paths.py` 门控）。