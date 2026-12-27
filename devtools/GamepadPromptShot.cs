using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// EXT-01 运行期手柄提示取证：`--gp-shot`（dev-only，窗口模式，先设 DOTNET_ROOT）。
    /// 自建 HUD + 对话面板并强制手柄持握（GamepadHands.SetPad(true)，_Process 每帧钉住防鼠标漂移翻回）：
    ///   1) `_gp-hud.png`：右下 KeyHintsPad（A 跳跃 / X 交互 / B 蹲伏 / Y 视角 + 手柄字形）+ 屏中交互提示（X 图标 + 交互）；
    ///   2) `_gp-dialogue.png`：对话面板底部手柄提示「点击 / A 继续」。
    /// 退出前 GamepadHands.Reset()，不影响同进程其他系统。
    /// </summary>
    public partial class GamepadPromptShot : Node
    {
        private bool _pinning;

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--gp-shot")
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            if (!IsRequested())
            {
                QueueFree();
                return;
            }
            _ = Run();
        }

        public override void _Process(double delta)
        {
            if (_pinning && !GamepadHands.PadActive)
                GamepadHands.SetPad(true);
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "GpShotGameManager" };
            AddChild(game);
            game.StartNewGame();

            HudCanvasBuilder.Build(this);

            _pinning = true;
            GamepadHands.SetPad(true);

            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
            await ToSignal(GetTree().CreateTimer(0.45), SceneTreeTimer.SignalName.Timeout);
            await Save("_gp-hud.png");

            EventBus.Publish(new InteractionPromptChangedEvent(false, string.Empty));
            EventBus.Publish(new DialogueStartedEvent("林晓"));
            EventBus.Publish(new DialogueLineEvent("林晓", "你也还没睡啊？", false));
            await ToSignal(GetTree().CreateTimer(0.45), SceneTreeTimer.SignalName.Timeout);
            await Save("_gp-dialogue.png");

            EventBus.Publish(new DialogueEndedEvent("ext01_gp_shot"));
            _pinning = false;
            GamepadHands.Reset();
            GetTree().Quit(0);
        }

        private async Task Save(string fileName)
        {
            Image image = GetViewport().GetTexture().GetImage();
            string path = ReportPaths.ShotFile(fileName);
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--shot-dir="))
                {
                    string dir = arg.Substring("--shot-dir=".Length);
                    System.IO.Directory.CreateDirectory(dir);
                    path = System.IO.Path.Combine(dir, fileName);
                }
            }
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"GP_SHOT_SAVED {fileName}"
                : $"GP_SHOT_FAILED {fileName} {err}");
            await Task.CompletedTask;
        }
    }
}