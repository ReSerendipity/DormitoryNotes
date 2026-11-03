using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Spike;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// 第三轮 GUI 证据链（`-- --p3-evidence` 用户参数门控；窗口模式真实渲染 + 真实输入分发）。
    /// 覆盖：
    /// A 暂停→存读档的真实点击链（Esc 事件 → 点「保存」→ 悬停/点击「存入」→ 点「关闭」）
    ///   并输出面板 z 序 / 各层矩形 / MouseFilter / 可见态的遮罩普查表；
    /// B1 蹲伏（真实 C 键事件 → 视点/胶囊变化）；
    /// B2 通知条 3.5s 停留后淡出（alpha 时间线）；
    /// B3 贴墙外 Outside / 门洞内 DormitoryHall；
    /// B5 悬停前后按钮矩形平均亮度（验证方向恒为变暗、文字不参与）。
    /// 只观察与截图，不改生产判定；截图落 reports/p3-gui-evidence/。
    /// </summary>
    public partial class P3GuiEvidence : Node
    {
        private const string ShotDir = @"C:\Users\user\TODO\reports\p3-gui-evidence";

        private int _failures;
        private string _saveRoot = "";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p3-evidence")
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            _ = Run();
        }

        private async Task Run()
        {
            Directory.CreateDirectory(ShotDir);

            Node root = GetParent();
            GameManager game = root.GetNode<GameManager>("GameManager");
            FirstPersonController player = root.GetNode<FirstPersonController>("Player");
            CanvasLayer panels = root.GetNode<CanvasLayer>("PanelsCanvas");
            SavePanel savePanel = SavePanel.Instance!;
            PausePanel pausePanel = panels.GetNode<PausePanel>("PausePanel/PausePanelNode");
            SaveSystem save = SaveSystem.Instance!;

            // 临时档案根目录：不污染 user:// 真档（DebugSetRootDir 是既有测试口）
            _saveRoot = Path.Combine(OS.GetUserDataDir(), "p3-gui-save");
            // 上一轮中断可能留下档位：清空后再跑，保证「存入」走首次落盘而非覆盖确认卡
            if (Directory.Exists(_saveRoot))
                Directory.Delete(_saveRoot, true);
            Directory.CreateDirectory(_saveRoot);
            save.DebugSetRootDir(_saveRoot);

            // —— B5a 主菜单「新开局」悬停：复测曾测到 +2.3% 变亮，这里必须为变暗 ——
            Button newGame = panels.GetNode<Button>("MainMenuPanel/Box/NewGameButton");
            Rect2 menuRect = newGame.GetGlobalRect();
            PushMouseMove(new Vector2(8, 8));
            await Wait(0.3f);
            float menuNormal = AverageLuminance(menuRect);
            Shot("00-menu-normal.png");
            PushMouseMove(menuRect.GetCenter());
            await Wait(0.3f);
            float menuHover = AverageLuminance(menuRect);
            Log($"P3_B5_MENU normal={menuNormal:F2} hover={menuHover:F2} " +
                $"delta={(menuHover - menuNormal) / menuNormal * 100f:F2}%");
            Check(menuHover < menuNormal,
                $"B5a 菜单悬停不再变亮（{menuNormal:F2} → {menuHover:F2}）");
            Shot("00-menu-hover.png");

            game.StartNewGame();
            await Wait(0.4f);

            // —— A 前置：玩家进宿舍门厅（手动存档可写；源仓几何贴墙内侧）——
            player.GlobalPosition = new Vector3(16, 1, -80.6f);
            await Wait(0.3f);

            DumpOverlayAudit(panels, "A-暂停前");
            Log($"P3_A_REGISTRY kind={AreaRegistry.Instance?.CurrentKind} pos={player.GlobalPosition}");

            // —— A：真实 Esc 事件 → 暂停（PausePanel._UnhandledInput 的 ui_cancel 路径）——
            await PushEscape();
            Check(game.CurrentState == GameState.Paused && pausePanel.IsOpen,
                "A1 真实 Esc 事件 → Paused 且暂停面板打开");

            Button pauseSave = root.GetNode<Button>("PanelsCanvas/PausePanel/Box/SaveButton");
            PushMouseMove(pauseSave.GetGlobalRect().GetCenter());
            await Wait(0.05f);
            Control? hoveredPause = GetViewport().GuiGetHoveredControl();
            Check(hoveredPause != null && hoveredPause.Name == "SaveButton",
                $"A2 暂停面板悬停命中：{hoveredPause?.Name}（应 SaveButton）");

            ClickControl(pauseSave);
            await Wait(0.15f);
            Check(savePanel.IsOpen, "A3 真实点击暂停「保存」→ 存读档面板打开");
            Shot("01-pause-savepanel-open.png");
            DumpOverlayAudit(panels, "A-存读档打开");

            // z 序 + 命中：SavePanel 必须在 PausePanel 之上，命中必须是按钮而非 Pause 背景
            Control pauseHost = panels.GetNode<Control>("PausePanel");
            Control saveHost = panels.GetNode<Control>("SavePanel");
            Check(saveHost.GetIndex() > pauseHost.GetIndex(),
                $"A4 面板 z 序：SavePanel({saveHost.GetIndex()}) > PausePanel({pauseHost.GetIndex()})");

            Button slot0 = panels.GetNode<Button>("SavePanel/Box/SaveButton_0");
            PushMouseMove(slot0.GetGlobalRect().GetCenter());
            await Wait(0.05f);
            Control? slotHovered = GetViewport().GuiGetHoveredControl();
            Check(slotHovered != null && slotHovered.Name == "SaveButton_0",
                $"A5 存读档悬停命中：{slotHovered?.Name}（应 SaveButton_0，非 Pause 的 Background）");

            Label slotLabel = panels.GetNode<Label>("SavePanel/Box/SlotText_0");
            string before = slotLabel.Text;
            ClickControl(slot0);
            await Wait(0.2f);
            Check(save.HasManualSave(1) && slotLabel.Text != before,
                $"A6 真实点击「存入」→ 槽位落盘（{before} → {slotLabel.Text}）");
            Shot("02-save-written.png");

            PushMouseMove(panels.GetNode<Button>("SavePanel/Box/LoadButton_0").GetGlobalRect().GetCenter());
            await Wait(0.05f);
            Control? loadHovered = GetViewport().GuiGetHoveredControl();
            Check(loadHovered != null && loadHovered.Name == "LoadButton_0",
                $"A7 「读取」也可命中：{loadHovered?.Name}");

            ClickControl(panels.GetNode<Button>("SavePanel/Box/CloseButton"));
            await Wait(0.1f);
            Check(!savePanel.IsOpen && game.CurrentState == GameState.Paused,
                "A8 真实点击「关闭」→ 存读档收起、仍暂停");

            // —— 回 Playing 供后续观察 ——
            await PushEscape();
            Check(game.CurrentState == GameState.Playing,
                "A9 存读档关闭后 Esc → 回 Playing");

            // —— B1 蹲伏：真实 C 键事件，观察视点/胶囊 ——
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");
            // 碰撞形状由 SpawnPlayer 程序化创建（未显式命名），按类型取子节点（同 FPC._Ready）
            CollisionShape3D? shape = null;
            foreach (Node child in player.GetChildren())
            {
                if (child is CollisionShape3D cs)
                {
                    shape = cs;
                    break;
                }
            }
            CapsuleShape3D capsule = (CapsuleShape3D)shape!.Shape;
            float standCameraY = camera.Position.Y;
            float standHeight = capsule.Height;

            await PushKey(Key.C);
            await Wait(0.4f);
            Log($"P3_B1 crouch={player.IsCrouching} eyeY={camera.Position.Y:F3} " +
                $"capsuleH={capsule.Height:F3} shapeY={shape.Position.Y:F3}");
            Check(player.IsCrouching
                  && Mathf.Abs(camera.Position.Y - (standCameraY - 0.8f)) < 0.02f
                  && Mathf.Abs(capsule.Height - 0.9f) < 0.01f,
                $"B1 蹲伏生效：视点 {standCameraY:F2}→{camera.Position.Y:F2}，胶囊 {standHeight:F2}→{capsule.Height:F2}");
            Shot("03-crouch.png");

            await PushKey(Key.C);
            await Wait(0.4f);
            Log($"P3_B1 stand={!player.IsCrouching} eyeY={camera.Position.Y:F3} capsuleH={capsule.Height:F3}");
            Check(!player.IsCrouching
                  && Mathf.Abs(camera.Position.Y - standCameraY) < 0.02f
                  && Mathf.Abs(capsule.Height - standHeight) < 0.01f,
                "B1 再按 C 起身：视点/胶囊还原");
            Shot("04-stand.png");

            // —— B2 通知条停留 3.5s 后淡出（alpha 时间线） ——
            NoticePanel notice = root.GetNode<NoticePanel>("PanelsCanvas/NoticePanel/NoticePanelNode");
            const string text = "已自动存档（第4天 12:30）";
            EventBus.Publish(new NoticeEvent(text));
            await WaitForNoticeText(root, text, 15f);
            await Wait(0.25f); // 淡入 0.2s 完成
            float a0 = notice.FadeAlpha;
            Log($"P3_B2 t=0.25s alpha={a0:F3}");
            Shot("05-notice-visible.png");
            await Wait(3.4f); // 累计 ≈3.65s（停留 3.5s 刚开始淡出）
            float a1 = notice.FadeAlpha;
            await Wait(0.75f); // 累计 ≈4.4s（淡出 0.25s 已完成）
            float a2 = notice.FadeAlpha;
            Log($"P3_B2 t=3.65s alpha={a1:F3}  t=4.4s alpha={a2:F3}");
            Check(a0 > 0.9f && a2 < 0.05f,
                $"B2 通知条 3.5s 停留后淡出（alpha {a0:F2} → {a2:F2}）");
            Shot("06-notice-gone.png");

            // —— B3 贴墙外 / 门洞内 ——
            player.GlobalPosition = new Vector3(16, 1, -78.6f); // 墙面 z=-79 外侧 0.05m
            await Wait(0.3f);
            AreaKind outsideKind = AreaRegistry.Instance?.CurrentKind ?? AreaKind.Outside;
            Log($"P3_B3 wall-outside kind={outsideKind} pos={player.GlobalPosition}");
            Check(outsideKind == AreaKind.Outside,
                $"B3 贴墙外判 Outside（实际 {outsideKind}）");
            Shot("07-wall-outside.png");

            player.GlobalPosition = new Vector3(16, 1, -80.6f); // 门洞内侧 3.2m 门厅
            await Wait(0.3f);
            AreaKind hallKind = AreaRegistry.Instance?.CurrentKind ?? AreaKind.Outside;
            Log($"P3_B3 hall-inside kind={hallKind} pos={player.GlobalPosition}");
            Check(hallKind == AreaKind.DormitoryHall,
                $"B3 门洞内侧判 DormitoryHall（实际 {hallKind}）");
            Shot("08-hall-inside.png");

            // —— B5 悬停方向/幅度：暂停面板「继续游戏」按钮，悬停前后矩形平均亮度 ——
            await PushEscape();
            Check(game.CurrentState == GameState.Paused, "B5 前置：Esc 进暂停");
            Button resume = root.GetNode<Button>("PanelsCanvas/PausePanel/Box/ResumeButton");
            Rect2 rect = resume.GetGlobalRect();

            PushMouseMove(new Vector2(8, 8));
            await Wait(0.3f);
            float normalLum = AverageLuminance(rect);
            Shot("09-hover-normal.png");

            PushMouseMove(rect.GetCenter());
            await Wait(0.3f); // > TintFadeDuration 0.1s
            float hoverLum = AverageLuminance(rect);
            Log($"P3_B5 normal={normalLum:F2} hover={hoverLum:F2} " +
                $"delta={(hoverLum - normalLum) / normalLum * 100f:F2}%");
            Check(hoverLum < normalLum,
                $"B5 悬停方向为变暗（{normalLum:F2} → {hoverLum:F2}）");
            Shot("10-hover-highlighted.png");

            // —— 收尾 ——
            ClickControl(resume);
            await Wait(0.1f);
            Check(game.CurrentState == GameState.Playing, "B5 收尾：继续游戏回 Playing");

            Log($"P3_GUI_SUMMARY failures={_failures}");
            try { Directory.Delete(_saveRoot, true); } catch { /* 证据轮临时目录，删失败不影响结论 */ }
            GetTree().Quit(_failures > 0 ? 1 : 0);
        }

        /// <summary>全屏 dim/遮罩/宿主普查：宿主与 Box/Background 的可见态、矩形、MouseFilter、z 序。</summary>
        private void DumpOverlayAudit(CanvasLayer panels, string phase)
        {
            Vector2 viewport = GetViewport().GetVisibleRect().Size;
            foreach (Node child in panels.GetChildren())
            {
                if (child is not Control host)
                    continue;

                Rect2 r = host.GetGlobalRect();
                bool full = r.Size.X >= viewport.X * 0.98f && r.Size.Y >= viewport.Y * 0.98f;
                Log($"P3_OVERLAY [{phase}] idx={host.GetIndex()} {host.Name} vis={host.Visible} " +
                    $"filter={host.MouseFilter} rect={r.Position}/{r.Size} fullscreen={full}");

                Control? box = host.GetNodeOrNull<Control>("Box");
                Control? bg = box?.GetNodeOrNull<Control>("Background");
                if (box != null)
                {
                    Log($"P3_OVERLAY [{phase}]   Box vis={box.Visible} filter={box.MouseFilter} " +
                        $"rect={box.GetGlobalRect().Position}/{box.GetGlobalRect().Size}");
                }
                if (bg != null)
                {
                    Log($"P3_OVERLAY [{phase}]   Background vis={bg.Visible} filter={bg.MouseFilter} " +
                        $"rect={bg.GetGlobalRect().Position}/{bg.GetGlobalRect().Size}");
                }
            }

            Control? noticeRoot = panels.GetNodeOrNull<Control>("NoticePanel");
            if (noticeRoot != null)
            {
                Log($"P3_OVERLAY [{phase}] idx={noticeRoot.GetIndex()} NoticePanel vis=true " +
                    $"filter={noticeRoot.MouseFilter} rect={noticeRoot.GetGlobalRect().Size}");
            }
        }

        private float AverageLuminance(Rect2 rect)
        {
            Image img = GetViewport().GetTexture().GetImage();
            int x0 = Mathf.Max(0, (int)rect.Position.X);
            int y0 = Mathf.Max(0, (int)rect.Position.Y);
            int x1 = Mathf.Min(img.GetWidth(), (int)rect.End.X);
            int y1 = Mathf.Min(img.GetHeight(), (int)rect.End.Y);
            if (x1 <= x0 || y1 <= y0)
                return 0f;

            double sum = 0d;
            int count = 0;
            for (int y = y0; y < y1; y += 2)
            {
                for (int x = x0; x < x1; x += 2)
                {
                    Color c = img.GetPixel(x, y);
                    sum += (c.R + c.G + c.B) / 3d;
                    count++;
                }
            }
            return count > 0 ? (float)(sum / count) : 0f;
        }

        private async Task WaitForNoticeText(Node root, string expected, float timeoutSeconds)
        {
            Label notice = root.GetNode<Label>("PanelsCanvas/NoticePanel/NoticeText");
            float waited = 0f;
            while (waited < timeoutSeconds)
            {
                if (notice.Text.Contains(expected))
                    return;
                await Wait(0.1f);
                waited += 0.1f;
            }
            Log($"P3_B2 WAIT_TIMEOUT 未等到「{expected}」");
        }

        private void Shot(string name)
        {
            Image image = GetViewport().GetTexture().GetImage();
            string path = Path.Combine(ShotDir, name);
            Error err = image.SavePng(path);
            Log(err == Error.Ok
                ? $"P3_SHOT_SAVED {path}"
                : $"P3_SHOT_FAILED {err} {path}");
        }

        private void Check(bool condition, string message)
        {
            if (!condition)
                _failures++;
            Log($"{(condition ? "P3_CHECK_PASS" : "P3_CHECK_FAIL")} {message}");
        }

        private static void Log(string message) => GD.Print(message);

        private async Task Wait(float seconds) =>
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        /// <summary>真实 Esc 事件（keycode + 扫描码各一次，同时覆盖事件路径与物理轮询）。</summary>
        private async Task PushEscape() => await PushKey(Key.Escape, Key.Escape);

        private async Task PushKey(Key physical, Key? keycode = null)
        {
            Input.ParseInputEvent(new InputEventKey
            {
                Keycode = keycode ?? physical, PhysicalKeycode = physical, Pressed = true,
            });
            await Wait(0.08f);
            Input.ParseInputEvent(new InputEventKey
            {
                Keycode = keycode ?? physical, PhysicalKeycode = physical, Pressed = false,
            });
            await Wait(0.08f);
        }

        private void PushMouseMove(Vector2 position)
        {
            var move = new InputEventMouseMotion { Position = position, GlobalPosition = position };
            GetViewport().PushInput(move, true);
        }

        private void ClickControl(Control control) => ClickViewport(control.GetGlobalRect().GetCenter());

        private void ClickViewport(Vector2 position)
        {
            GetViewport().PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = true,
                Position = position, GlobalPosition = position,
            }, true);
            GetViewport().PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = false,
                Position = position, GlobalPosition = position,
            }, true);
        }
    }
}
