# M7AM：结局面板 UI 重设计 + 第三人称相机收口（2026-11-24）

## 本轮范围

- 只改**结局面板（Ending / 完成页）**与**第三人称相机**；主菜单、暂停、设置、存档、背包页未动。
- 不改任何台词：`EndingContent.BasisText` 原文保留，`EndingPanel` 仍写入完整判定文本；新增的 `TagFor()` 只生成「结局 04 · 麻木收束」眉签，不改正文。
- 不靠遮挡、不拉宽角色刷画面占比；相机只调侧移、高度、距离、FOV 与俯仰。

## 相机

### 问题

M7AL 的 `CamSide=.62 / CamHeight=-.30 / CamDist=1.86 / CamFov=34` 下，主角在越肩黄昏图中约占屏高 74–76%，比参考小；上一轮曾用 `CamDist=1.58` 拉近，结果鞋底切出画底，校园上下关系被推高。

### 试验

| 候选 | 参数 | 结果 |
|---|---|---|
| A | `side .75 / height -.38 / dist 1.62 / fov 34` | 主角约 **84%** 屏高，头偏高、脚底贴近画底，过大 |
| B | `side .75 / height -.30 / dist 1.72 / fov 34 / pitch .20` | 主角约 **79%** 屏高、横向中心约 **31%**，脚未切 |

最终采用 **B**：

- `PlayerAvatar.CamSide=0.75f`
- `PlayerAvatar.CamHeight=-0.30f`
- `PlayerAvatar.CamDist=1.72f`
- `PlayerAvatar.CamFov=34f`
- `PlayerAvatar.CamPitch=0.20f`

`FirstPersonController` 新增 `_cameraPitchOffset` 与 `SetCameraPitchOffset()`；第三人称启用时叠加 `+0.20` 俯仰，关闭或移动端归零。读档 `ApplySave()` 在重置视角时也写入该偏移，避免读档后首帧回到平视、下一次鼠标移动才跳回俯仰。移动端 `MobileCam*` 常量保持 `.50 / .55 / 4.00 / 60` 不变。

### 实测

`reports/p22-m7am-final-over-shoulder-dusk.png`（1600×900）：

- 主角头顶约 18.3%，脚底约 97.3% → **屏高约 79%**；
- 横向中心约 31%；
- 参考 `reports/ref-target-1600.jpg`（1600×1067）约 76.5% 屏高、横向中心约 31%。

横向构图与参考对齐；人物比参考高约 2.5 个百分点，脚底留白略少。`reports/m7am-ref-vs-final.png` 为两图**按原始比例**的左右对照（参考 3:2，未拉伸成 16:9）；`reports/M7AM-contact-sheet-2026-11-24.png` 为九图拼版。

> 评分（经验判断）：桌面五维 **4.20 / 4.25 / 4.10 / 4.20 / 4.20，均值 4.19**，比 M7AL 的 4.18 提高 0.01。加分只来自构图/相机；建筑、天空光照、HUD 数值不变。此处不是像素级还原，观感相似度约 **76–80%**。

## 结局面板

### 版式

1920×1080 基准，全屏暗底 `0.015/0.020/0.025/0.965`，运行时渐变叠标题暖光与四周暗角：

- 顶部/底部短金线，两侧淡竖线；
- 页眉「学期结束」18pt；
- 标题 80pt 展示字体（`HudTheme.CreateDisplayFont()`）；
- 眉签「结局 04 · 麻木收束」17pt；
- 正文 24pt、宽 880、左对齐，左侧 3px 暖色竖线；
- 四张 210×160 暗玻璃数值卡：压抑峰值、理智谷值、期末排名、社交参与；
- 线索脚注 14pt；
- 主按钮 340×64，暖色描边，文案明确为**「返回主菜单」**；
- 页脚 `DORMITORY NOTES / END OF SEMESTER` 12pt。

`Basis` 节点保留完整 `EndingContent.BasisText`，但 `Visible=false`，以兼容 P1a 旧断言与读屏路径。四项卡片值、口径标签和线索脚注由 `ShowEnding()` 一次写入。

### 输入与焦点

- 结局面板 host 的 `MouseFilter` 从 `Ignore` 改为 `Stop`（模态收尾页；隐藏时连 host 一起 `Visible=false`，避免全屏 Stop 层在结局关闭后吞掉主菜单点击）。
- 打开时 `GrabFocus()` 主按钮；关闭时 `ReleaseFocus()`。
- `_UnhandledInput` 增加 `ui_accept` 兜底，防焦点丢失后 Enter/Space 完全无响应。
- P1e 新增真实 Viewport 点击探针：从 `ContinueButton` 中心注入左键按下+抬起，而不是直接调 `ContinueToMainMenu()`。

结果：`P1E_ENDING_CLICK_OK state=MainMenu`。P1e 的 1600×900 窗口内，按钮命中、`Pressed` 信号、回主菜单链路均通过。随后又在主菜单真实点击「设置」，输出 `P1E_MAINMENU_CLICK_OK`——证明结局 host 全屏层收起后没有继续吞主菜单点击。

> 桌面试玩时远程 CU 左键不触发的问题，本轮只证明 **Viewport 真实输入链路正常**；`MouseFilter=Stop` 后尚未用真实 OS 鼠标在窗口里复测，因此不能把“远程点击失败”直接定性为已修复。P1a 里也把直接调用改为 `ClickControl(continueButton)`，但全量 P1a 在到达 Ending 段前就被既有 P1f NRE 中断，这条断言尚未执行到。

### 可访问性

`reports/m7am-ending-page-a11y.png` 是 150% + 高对比实拍（由 P1e fixture 截图复制为入库文件名）：

- 标题、眉签、正文、四卡、按钮均未重叠或裁切；
- 数值卡底板改为固定深玻璃色，不再挂 `p9_bg_alpha` 元数据——旧实现在 150% 高对比档会把卡片抬成一整块浅灰，和暗色结束页脱节；现在两档都保持深底，文字对比度靠字号/前景色承担。

## 门禁

- `dotnet build DormitoryNotesGodot.csproj -v q`：**0 errors，36 warnings（均为既有）**。
- `dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q`：**573 / 573 通过（net9.0）**。
- `godot --headless --path . -- --audit`：`SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48 unimplemented=0`。
- `godot --headless --path .`：P1a 全量仍**未绿**，失败点与本轮 UI/相机无关：
  - 3 条任务面板断言（新开局首帧、缺陷 6 前置、读档后重播）；
  - P1e 任务弹窗 0.3s 淡入；
  - P1f `../Campus/教学楼_走廊灯_00/Light`、`../Campus/WGlowT_0` 节点缺失，最终 `NullReferenceException` 在 `src/P1aSelfTest.cs:3255`。
  - 这些发生在 Ending 段之前；Ending 的真实点击由 P1e 覆盖。
- P1e 截图：`P1E_SHOT_SAVED ... p1e-ending-screenshot.png`、`p1e-a11y-ending-150.png`；真实点击 `P1E_ENDING_CLICK_OK state=MainMenu`、主菜单设置 `P1E_MAINMENU_CLICK_OK`。
- **未做**：Android 导出、真机验证、完整自然时间 8 天通关。本轮是桌面相机与 UI，不把这些外推为移动端结论。

## 证据

- `reports/m7am-ending-page.png` — 新版结局面板 1600×900（由 P1e fixture 截图复制；fixture 值 40/55/3/61，真实试玩值为 51.5/84/24/7，版式相同）。
- `reports/m7am-ending-page-a11y.png` — 150% + 高对比（同上，由 P1e 截图复制）。
- `reports/m7am-mainmenu-after-ending.png` — 真实点击「返回主菜单」后的主菜单截图。
- `reports/m7am-ending-before-after.png` — M7AL 黑色旧版 vs M7AM 新版。
- `reports/p22-m7am-final-over-shoulder-dusk.png` — 相机主验收图。
- `reports/m7am-ref-vs-final.png` — 参考 vs 相机 B。
- `reports/M7AM-contact-sheet-2026-11-24.png` — 九图拼版。
- `reports/m7am-selftest-final.log` — P1a 全量失败/P1f NRE。
- `reports/m7am-unit-test.log`、`reports/m7am-audit.log`、`reports/m7am-p1e-shot.log`、`reports/m7am-build.log`。

## 提交状态

- M7AM 源码、P1e/P22 取证改动、门禁日志与选定证据图已本地提交为 **`5fe7527`**（`M7AM: 结局面板 UI 重设计与第三人称相机收口`）。
- 本报告、交接文档与 `GOAL`/试玩记录追加在后续文档提交中入库；全部只本地 commit，**未 push**。
- 提交前已回退两处纯临时输入补丁（`src/Core/DebugTool.cs`、`src/Player/InteractionSystem.cs`）以及 `FirstPersonController.cs` 里的 `IsHeld` 双读；`FirstPersonController.cs` 只保留 M7AM 相机改动。
- P1a 全量仍未绿；`p1e-*.png` 被 `.gitignore` 规则忽略，入库证据使用 `reports/m7am-ending-page*.png` 与 `m7am-mainmenu-after-ending.png` 副本。
