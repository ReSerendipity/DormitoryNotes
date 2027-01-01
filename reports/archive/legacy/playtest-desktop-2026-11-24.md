# 桌面试玩：能否通关（2026-11-24）

## 运行基线
- 源码：`C:\Users\<user>\repo\DormitoryNotes`，分支 `main`，HEAD `25adc79`（M7AL 已提交）。
- 引擎：Godot 4.7.2 Mono，`--windowed --resolution 1600x900`，debug 构建，进程 PID 26056。
- 不是 11-22 的 `builds/windows/DormitoryNotes.exe` 旧包，而是当前源码。
- 为让远程虚拟键进入同一套移动/交互逻辑，工作区临时改了 3 个未提交文件：
  `src/FirstPersonController.cs`（`IsHeld` 双读）、`src/Core/DebugTool.cs`（`KeyEdge` 双读）、
  `src/Player/InteractionSystem.cs`（E 双读）。M7AL 本身已提交，不受影响。

## 实际走到的流程
1. 主菜单 → 新开局（确认覆盖自动档）→ 第 1 天 05:48 校门口。
2. W/Shift 实走：从校门穿过主楼路口到教学楼墙边，Area 正常切换，被墙挡住。
3. 调试 B 传送到宿舍 203 床位，实际看到宿舍房内。
4. 调试 F6 跳到 23:32 LightsOut，看到“已自动保存（第1天 23:30）”。
5. 在床前抬头/低头找到床位，按 E 成功睡觉：时间从 Day2 01:12 推进到 05:30 起床。
   这一步验证了 `DormBed.Interact` + `SleepRules` + `TimeManager` 跨天。
6. 调试 Delete 推进到第 7 天，K 跳到第 8 天 05:34（期末日）。
7. G 连按推进时段：Dawn → MorningClass → Lunch → AfternoonClass → 17:30 FreeTime。
8. 第 8 天 17:30 期末考试自动结算并弹出结局面板，时钟锁在 17:30。

## 结局结果（实机面板 + 持久化文件）
- 标题：**《收场》**，结局轨 **E4 麻木收束**。
- 期末：57 分（及格），班级第 24 名 / 41 人（58.5%）。
- 判定依据：压抑峰值 51.5（崩溃线 90），理智谷值 84（崩溃线 10），社交参与 7 次，
  翻墙史 0/3，线索证据 0/4（真线索）、已探索 0/8。
- 结局面板正文完整显示；`user://ending_state.cfg` 写入：
  `Track=3`（E4）、`PressurePeak=51.5`、`SanityMin=84`、`Rank=24`、`SocialCount=7`。
- 面板停留在结局面板，时间不再推进。

## 结论
**能到结局，通关链路成立。** 从新开局、移动、床位交互、睡觉跨天、到第 8 天期末出分、
具体结局面板都已在桌面实机走通。纯正常时间流下 8 天约 3 小时 12 分钟；本次为了验收
用 Debug 键跳过了中间天数，不是完整的自然时间跑局。

## 待确认
- 结局面板左下「学期结束，感谢试玩」按钮：远程鼠标悬停会高亮，但远程左键点击
  没有收起面板回主菜单。已多次换坐标、双击、拖拽、键盘 Tab/Enter 尝试，均未触发。
  源码里 `_continueButton.Pressed += ContinueToMainMenu` 已接线，自检也直接调用通过；
  目前无法区分是远程点击注入限制，还是该面板的鼠标命中问题。**需要正常鼠标手动点一次确认。**
- 结局面板当前保持打开，游戏进程未关闭，便于人工复验。
- 临时输入补丁未提交、未跑回归；要回到 M7AL 干净基线需回退那 3 个文件。（M7AM 收尾时已回退，最终状态见下方「M7AM 后续」。）

## 证据
- `reports/playtest-ending-e4-clean.png`：去调试浮层后的结局面板截图。
- `reports/playtest-ending-e4.png`：带调试浮层的原始桌面截图。
- `reports/playtest-clickcheck-stdout.log` / `stderr.log`：第二个实例用于点击对照，已停止。

## M7AM 后续（同日）

- 结局面板已重排为「页眉—标题—结局签—正文—四格数值卡—线索脚注—返回主菜单」，新版见 `reports/m7am-ending-page.png`。
- 按钮真实命中改由 P1e Viewport 点击探针验证，输出 `P1E_ENDING_CLICK_OK state=MainMenu`；桌面试玩那次远程 CU 点击失败尚未用真实 OS 鼠标复测，因此仍**不能把“远程点击失败”判定为已修复**。
- 详细参数、九图、门禁与提交状态见 `reports/archive/legacy/M7AM-ending-camera-2026-11-24.md`；本轮已本地提交 `5fe7527`，未 push。

