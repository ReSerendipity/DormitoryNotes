# P9-D1 首收口：HUD 主题与准星（2026-11-18）

> 性质：P9-D 第一批落地记录。零新增外部资产；不改任何玩法数值/交互路径；
> 只做 HUD 可读性与视觉统一，既有 P1e 坐标/字号断言全绿。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §0.0。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 主题 token | 暗玻璃底 `#0b1116`、冷灰边、暖橙强调 `#e8a34a` | `src/UI/HudTheme.cs` |
| 文字投影 | 全部 `MakeLabel` 加 1px 黑色投影（亮天空/暗墙面都可读） | 同上 |
| 时间块 | 左上 282×100 圆角玻璃底衬；时间 26→30、日期/时段 16→17 | `src/UI/HudCanvasBuilder.cs` |
| 状态块 | 右上 238×96 圆角玻璃底衬；三行 16→17 | 同上 |
| 任务面板 | 左侧 4×62 暖橙强调条；标题 16→18、描述 14→15；底板仍 ≥0.9 | 同上 |
| 交互提示 | 344×38 胶囊底衬（随提示整体淡入淡出）；文字 15→16 | 同上 |
| 准星 | 屏幕中心 14×14 十字（白线 + 黑描边），纯视觉无命中逻辑 | 同上 |
| 体力条 | 224×12 圆角外框（透明底只画边；`StaminaBar/Fill` 仍是可断言 ColorRect） | 同上 |
| 判据 | AUD-709：TimeBack/StatusBack/PromptBack/Crosshair 在树 | `src/Audit/SceneWiringAudit.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1065
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=195 na=1 failures=0 groups=48/48
```

## 3. 实拍

`--p1e-shot` 输出（本机 `reports/`，不入库）：

- `p1e-hud-screenshot.png`：05:31 首屏。左上时间块/右上状态块有暗玻璃底衬，
  任务面板带暖橙左条，交互提示为胶囊，屏幕中心有细十字准星。
- `p1e-settings-screenshot.png` / `p1e-inventory-screenshot.png` /
  `p1e-mainmenu-screenshot.png`：全局 1px 文字投影生效，面板文字在亮背景上更稳。

## 4. 设计口径

1. **只加底衬，不动布局**：所有既有 Label 的锚点/尺寸保持原值；新增 Panel 全部
   `MouseFilter=Ignore`，不改变点击命中。
2. **底板不透明度不回退**：任务面板底板仍 0.92（P1e 试玩缺陷 4 的 ≥0.9 断言）。
3. **准星不参与交互**：屏幕中心十字只是视觉参考，交互仍走既有射线/事件。
4. **字体仍走 `HudTheme.CreateUiFont()`**：SystemFont 链不变，后续换打包字体只需
   改一处。
5. **判据只增不减**：新增 AUD-709；P1e 既有 1065 条断言未改。

## 5. 已知项

1. 背包/设置/主菜单/对话等大面板仍是直角黑底（`PanelFactory` 的 ColorRect），
   与本批 HUD 圆角语言不一致；P9-D2 统一成 StyleBoxFlat 面板。
2. 底部字幕条仍是直角 ColorRect；P9-D2 一起圆角化。
3. 字号 100%/125%/150% 与高对比模式尚未做（P9-D3）。
4. 准星只在截图中心可见；实际游戏里较小，若用户觉得挡视线可在设置里关（P9-D3）。
