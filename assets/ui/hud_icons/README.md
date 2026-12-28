# HUD / 触屏自绘 SVG 图标（2026-12-28）

项目自有素材，无第三方来源、无外部许可。统一规格：`width="96" height="96"` 导入（`svg/scale=1.0`）、
`viewBox="0 0 24 24"`、白色描边/填充（`#FFFFFF`），运行期用 `Tint` / `DrawTextureRect` 染色，不内嵌位图。

| 文件 | 用途 | 挂载位置 |
|---|---|---|
| `backpack.svg` | 背包 | `HudGlyph`（TopRight Icon1，38px） |
| `quest.svg` | 任务 / 本子 | `HudGlyph`（TopRight Icon2，38px） |
| `map.svg` | 地图 | `HudGlyph`（TopRight Icon3，38px） |
| `settings.svg` | 设置 | `HudGlyph`（TopRight Icon4，38px） |
| `stamina.svg` | 体力 | `HudGlyph`（StaminaIcon，28px） |
| `run.svg` | 奔跑 / 冲刺 | `HudGlyph`（移动端 SprintOrb）+ `MobileControls` 冲刺键 |
| `crouch.svg` | 蹲伏 | `HudGlyph`（移动端 CrouchOrb）+ `MobileControls` 蹲伏键 |
| `jump.svg` | 跳跃 | `MobileControls` 跳跃键 |
| `view.svg` | 视角 | `MobileControls` 视角键 |
| `interact.svg` | 交互 | `MobileControls` 交互键 |
| `pause.svg` | 暂停 | `MobileControls` 暂停键 |
| `move.svg` | 移动摇杆标记 | `MobileControls` 摇杆下方 |

- 代码入口：`src/UI/HudIcons.cs`（清单 / 路径 / 加载）、`src/UI/HudGlyph.cs`（HUD 线性图标）、
  `src/UI/MobileControls.cs`（安卓触屏圆形按键，2026-12-28 由单字「跳/用/蹲/跑/视/Ⅱ」改为 SVG 图标）。
- 新增或替换 SVG 后运行 `godot --headless --path . --import` 生成并提交 `.import`；资源核对见
  `devtools/Audit/SceneWiringAudit.cs` AUD-829 与 `devtools/P1aSelfTest.cs` EXT-01，xUnit 见 `tests/HudIconsTests.cs`。