# P9-D2 收口：窗口面板圆角化（2026-11-18）

> 性质：P9-D 第二批。零新增外部资产；不改玩法/交互路径；判据只增不减（AUD-713）。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §9；
> 上一批 [P9-D1 HUD 主题](p9-d1-hud-theme-closeout-2026-11-18.md)。

## 1. 落地范围

| 面板/条 | 改动 | 文件 |
|---|---|---|
| 设置（760×620） | 直角黑底 → 圆角 16 窗口（Window Panel + 1px 冷灰边） | `src/UI/HudCanvasBuilder.cs` |
| 存读档（1200×760） | 同上，圆角 16 | 同上 |
| 背包（880×580） | 同上，圆角 14；不再叠第二层 0.92 底 | 同上 |
| 对话框（1120×270） | 黑 78% 直角 → 圆角 14 Panel | 同上 |
| 提示条（620×40） | 直角黑 62% → 胶囊（半径 20） | 同上 |
| 二次确认卡（720×260） | 黑 98% 直角 → 圆角 14 Panel | `src/UI/PanelFactory.cs` |
| 共享工厂 | `HudTheme.MakeRoundedPanel(name,size,radius,bg)`：自定义底色/不透明度的圆角 Panel | `src/UI/HudTheme.cs` |
| 判据 | AUD-713：上述 6 处 StyleBoxFlat 圆角半径 ≥12 | `src/Audit/SceneWiringAudit.cs` |

保留项：`SettingsPanel/Box/Background` 与 `SavePanel/Box/Background` 仍是 ColorRect
（P1e 的「底板 α==1，模态遮住下层暂停文字」断言原样保留），只是内缩 radius 放在
Window 面板里；四角由 Window 的圆角形状露出下层，不改变不透明度口径。

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --path . -- --p1e-shot                            9 张 HUD 截图
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1066
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=199 na=1 failures=0 groups=48/48
```

> 检查条数说明：P1a 的「新开局」分支在磁盘有 `save_auto.json` 时多一条覆盖确认断言
> （1066），无自动档时为 1065；两路均全绿，属既有测试的状态相关计数，不是 D2 引入。
> 本次复跑前 `--p1e-shot` 在 `user://` 留下了自动档，故显示 1066。

## 3. 实拍对照

- `p1e-settings-screenshot.png`：760×620 的窗口四角为圆角，1px 冷灰边可见；
  原来与暂停层之间的直角硬边消失。
- `p1e-savepanel-screenshot.png`：存读档窗口圆角；叠加的覆盖确认卡也是圆角，
  两层窗口的半径/底色层次清楚。
- `p1e-inventory-screenshot.png`：背包窗口圆角 14，底色仍是 0.92；底部提示条
  由直角黑条改为胶囊。
- `p1e-dialogue-screenshot.png`：对话框圆角 14，四行选项与「告辞」按钮均在圆角内；
  屏幕下方提示条为胶囊。

## 4. 设计口径

1. **只改底板载体，不改布局**：所有 Label/Button 的坐标、尺寸、锚点全部未动；
   Window Panel 的 MouseFilter=Ignore，命中仍由 Box 承担。
2. **双层底不叠色**：Settings/Save 的 ColorRect 与 Window 同为 α=1，叠放无视觉差；
   Inventory 只保留 Window 单层，避免 0.92 叠两次变深。
3. **圆角与文字语言统一**：与 D1 的 HUD 底衬（半径 10/19）同一套 `StyleBoxFlat`，
   全项目不再混用直角 ColorRect 大面板。
4. **判据只增不减**：新增 AUD-713；P1e 1065/1066 条断言未改。

## 5. 已知项

1. 主菜单/暂停/结局是全屏画布（1920×1080），本批未做圆角——它们是"遮罩"而不是
   窗口；若后续要变成居中窗口，需要改布局并重钉坐标断言。
2. 面板内按钮仍是方角（源仓白 14% 底）；圆角化会牵动四态 StyleBox 与 P1e 的
   `IsSelected` 断言，留 P9-D3 统一评估。
3. 底板没有模糊/毛玻璃；Godot 需 BackBufferCopy + 着色器，属于性能敏感项，
   当前 45 fps 档位下不做。
4. 窗口边框只有 1px 冷灰，亮天空背景下对比略低；若用户觉得弱，可提到 2px/α 0.4
   （一处 token 改动）。
