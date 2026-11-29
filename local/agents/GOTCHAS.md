# GOTCHAS（跨会话坑清单）

<!-- governance:local-agents-gotchas v1 -->

本文件按 `.gitignore` 白名单入库（§13.1 / ADR-0019 四段式之「agent 上下文」）。
只收录**会再次咬人**的坑；每条附来源，过期即删。新会话开工前与
`docs/agent-contract.md` 一起读。

## 1. 治理 / Git

- **提交必须带 DCO**：`git commit -s`，身份用 noreply（agent-contract 硬约束）。
  2026-11-29 文档审查发现存在无 sign-off 的历史提交，发现后应 amend 补齐（未推送时）。
- **禁止 `git add -A`**：工作区长期存在并行会话（如 M7CG 建模迁移）的未提交改动，
  提交必须逐路径 `git add`；「交付前 `git status` 只含本次改动」按本次路径判读。
- **`tuanjie_*` 前缀 ≠ 团结引擎**：`团结 Cowork` 是 AI 资产生成桌面工具，
  `团结引擎` 是 Unity 中国版（本项目引擎是 Godot 4.7.2）。2026-11-27 提交 `c40d07d`
  清理引擎资料时把 Cowork 指南连带误删（`c033a18` 已恢复）。资产名已中性化为
  `ai_avatar_v2_*`（`58c9c42`），旧名只允许出现在历史叙述里。
- **取证产物口径（M7AU 定型）**：`reports/**` 下 png/jpg/log/import/txt/py 与
  `reports/char/` 默认 ignore；要留档的最终证据逐条 `git add -f`。
  不要提议再按前缀扩 ignore 规则——已整体覆盖。

## 2. Godot / 导入

- **`--headless --import` 会重扫 reports 数千张截图导致挂起**：临时放
  `reports/.gdignore`，轮询 `.godot/imported/<name>.glb-*.scn` mtime 判完成，
  完事删 `.gdignore` 并 `git checkout -- project.godot`、清理未跟踪 `reports/*.import`。
  （2026-11-24 实测）
- **`builds/` 下残留 `.blend` 会掐断整批 reimport**：Blender 导入器 query 报错、
  后续资产全部不导。解法 `builds/.gdignore`（M7BG 实测，提交 `076441d`）。
- **GLB 内嵌贴图被 Godot 抽成同名旁挂文件**（如 `ai_avatar_v2_uni_tripo_model_*.jpg`
  与 `*_head_*.jpg/png` 共 6 张），场景直接引用，**必须与 GLB 一起入库**，删了会
  `Resource file not found` 并静默回退旧模型。
- **蒙皮网格包围盒陷阱**：Godot 蒙皮网格由 Skeleton3D 驱动，MeshInstance3D 自身变换
  不参与渲染；用 `global_transform * mesh.get_aabb()` 判朝向会误判（直立模型被当成
  Z-up 躺姿）。用 `mi.get_aabb()` 本地值，或 `mi.skin != null` 时跳过翻转。

## 3. Blender（5.3）

- 渲染引擎枚举是 `BLENDER_EEVEE`，**没有** `BLENDER_EEVEE_NEXT`；`scene.world` 可能为
  None 需 `bpy.data.worlds.new`。
- **顶点色导出**：`export_vertex_color='ACTIVE'` 必须配 `export_all_vertex_colors=False`
  并设 `active_color_index=0 / render_color_index=0`，否则 COLOR_0 是全白（数据在 COLOR_1）。
- **顶点色是线性乘 albedo：只能压暗不能提亮**；白色配饰类需求走贴图或整岛材质。
- **顶点色颜色值要预补偿一次 linear→sRGB**（导出会再转一次）。
- **UniMate 动作 60 帧 = 2.0s 只在 30fps**：Blender 默认 24fps 会导成 2.5s；
  `scene.render.fps = 30` 必须在**两次 FBX 导入之后、导出之前**设（第二次导入会改回 fps）。

## 4. 团结 Cowork（AI 资产工具）

- 完整口径与价格见 [docs/tuanjie-cowork-ai-asset-guide.md](../../docs/tuanjie-cowork-ai-asset-guide.md)。
  最高频三条：**35 积分格式转换无效勿走**；**余额只在 codely dashboard 网页可查**（App 内无显示）；
  **赠送积分有到期日，攒着会作废**。
- 内嵌 webview 的 element_id 每次重绘即失效：同一执行单元内取全树→正则取 id→立即点击；
  失败改截图坐标点击。

## 5. PowerShell 5 环境

- 不支持 `&&` / `||`；链式用 `;` + `$LASTEXITCODE` 判断。
- 含空格路径的 exe 用 `& "path"` 调用。
- 文件内容搜索用工具 Grep（ripgrep），不要在 shell 里跑 rg/grep。
