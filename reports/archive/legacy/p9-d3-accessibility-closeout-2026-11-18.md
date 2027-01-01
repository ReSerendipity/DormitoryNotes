# P9-D3 收口：可访问性（字号档 + 高对比 + 动效，2026-11-18）

> 性质：P9-D 第三批。零新增外部资产；只动显示层，不改玩法数值/存档结构。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §9.5；
> 上一批 [P9-D2 窗口面板](p9-d2-window-panels-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 字号档 | 100% / 125% / 150%；设置面板「字号」键循环，立即刷新已建树文本 | `src/UI/HudTheme.cs`、`src/UI/SettingsPanel.cs` |
| 高对比 | 玻璃底 α +0.30、边线 α +0.40（封顶 1.0）；「对比」键即时开关 | 同上 |
| 动效开关 | 「动效：开/关」；关闭后通知条/任务面板淡变与按钮补间直接落终值 | `src/UI/NoticePanel.cs`、`src/UI/QuestPanel.cs`、`src/UI/PanelFactory.cs` |
| 设置面板 | 新增 `FontScaleButton` / `ContrastButton` / `MotionButton`（200×42 三键并排）；音量/画质灰置行下移，提示文案更新 | `src/UI/HudCanvasBuilder.cs` |
| 持久化 | `user://ui_settings.cfg` 的 `[accessibility] font_scale` / `high_contrast` / `motion`；GUI 启动在 HUD 建造前读入 | `src/UI/UiSettings.cs` |
| 纯逻辑 | 档位归一/循环/文案/配置键名（xUnit 可测，不依赖引擎） | `src/Core/UiAccessibilityRules.cs` |
| 判据 | AUD-714：设置面板三键在树且文案前缀正确 | `src/Audit/SceneWiringAudit.cs` |
| 回归 | P1a 新增 7 条：基线源字号、150% 刷新、往返还原、高对比 α、关闭还原、动效短路、ConfigFile 往返 | `src/P1aSelfTest.cs` |
| 取证 | `--p1e-shot` 增 3 张：150%+高对比的 HUD/设置、主菜单 | `src/P1eHudScreenshot.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     570/570 通过（新增 32 个用例）
godot --path . -- --p1e-shot                            12 张 HUD 截图
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1073（磁盘有自动档分支；无自动档时 1072）
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=200 na=1 failures=0 groups=48/48
```

## 3. 实拍对照

- `p1e-settings-screenshot.png`（100%）：静音/全屏下方新增「字号：100%」「对比：标准」
  「动效：开」三键，音量/画质灰置行与提示顺次下移，不重叠。
- `p1e-a11y-hud-150.png`（150% + 高对比）：HUD 时间/理智/体力/任务文本明显放大，
  玻璃底衬与边线更实；设置窗口内标题、按钮、提示全部放大且仍在窗内。
- `p1e-a11y-settings-150.png`（150% + 高对比，主菜单背景）：三键文案为
  「字号：150%」「对比：高」「动效：开」，确认了运行时 Refresh 与状态回显。
- `p1e-a11y-mainmenu-150.png`：主菜单标题/副标题/五个按钮按 150% 渲染，无出屏。

## 4. 设计口径

1. **只缩放文本，不改布局**：`MakeLabel` / `MakeRichLabel` / `PanelFactory` 按钮记录源字号
   （meta `p9_base_font`），换档时按源字号乘比例重设，避免往返累计误差。
   面板尺寸、锚点、按钮命中区全部不动。
2. **高对比只动底板**：正文已是 0.92 白，不再逐标签改色，避免覆盖说话人红/提示灰等
   语义色；提高玻璃/窗口底 α 与边框亮度即可把「世界透进来」压下去。
3. **动效关 = 落终值而非换逻辑**：三处 Tween（通知条淡变、任务面板淡变、按钮四态补间）
   在同一分支里直接写终值，时序与可见时长（通知条停留 2.2s）不变，只省掉过渡帧。
4. **持久化不污染存档**：单独 `ui_settings.cfg`，与结局标记同为 ConfigFile；
   不改 `save_*.json` 结构。
5. **headless/截图不读设置**：审计/自检固定 100%/标准/动效开；`--p1e-shot` 与
   `--p9-shot` 同样跳过 `ui_settings.cfg`，避免玩家本地档污染对照图；
   只有正常 GUI 启动才读玩家配置。
6. **判据只增不减**：新增 AUD-714 与 7 条 P1a；既有 1066 条断言未改。
7. **取证不写配置**：`--p1e-shot` 的 150%/高对比只改进程内静态值，不调用 `UiSettings.Save`；
   运行后 `user://ui_settings.cfg` 不存在（已核对）。反向注入验证：预置
   `font_scale=1.5 / high_contrast=true / motion=false` 后跑 `--p1e-shot`，100% 对照图
   仍为「字号：100% / 对比：标准 / 动效：开」。

## 5. 已知项

1. **150% 下 HUD 时间块偏挤**：左上 282×100 底衬与 38px 行高是按 100% 设计的，
   45pt 时间字会贴近/略超出底衬，但 Godot Label 不裁切，仍可读。
   若后续要做真正的 UI 缩放，应连底衬/行高一起按比例布局。
2. 设置面板 760×620 在 150% 下仍容得下全部文字；再大的档位（>150%）未开放，
   避免固定像素布局溢出。
3. 高对比不改变 3D 世界亮度，只提 UI 底板；夜间场景对比度仍由 P9-A 光照决定。
4. 字号/对比/动效只在设置面板里切换，暂停菜单没有快捷入口；如需快捷入口再单列。
5. 快捷提示条与任务面板的暖橙强调条不受高对比影响（颜色语义保留）。
6. 动效关目前只覆盖 UI Tween；NPC 的 AnimationPlayer 走 `walk/idle` 循环，属世界动画，
   不在本开关范围（关闭会破坏人物姿态），如需一并停用应单列。
