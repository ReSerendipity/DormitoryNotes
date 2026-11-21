using Godot;
using System.Threading.Tasks;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P11-2 按需显示取证：`--p11-shot` 触发。同一局内连拍三张——
    /// 唤醒态（有状态事件）→ 空闲 8s 后淡出 → 再来一次状态事件后淡回。
    /// 只用于出证据图，不参与审计/自检。
    /// </summary>
    public partial class P11HudFadeShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p11-shot")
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

        private async Task Run()
        {
            var game = new GameManager { Name = "P11ShotGameManager" };
            var clock = new TimeManager { Name = "P11ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);

            EventBus.Publish(new QuestStartedEvent("任务目标",
                "赶在早自习前到达教室 (0/1)", "教学楼入口", isFake: false));
            EventBus.Publish(new QuestProgressedEvent("教学楼入口", 13f, withinDisplayRange: true));
            EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
            EventBus.Publish(new StaminaChangedEvent(86f, 62f));
            EventBus.Publish(new BatteryChangedEvent(70f, 55f, true));

            await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
            Save("p11-hud-wake.png");

            // 空闲：不产生任何状态事件，等 8s 门槛过后再等一拍渐变
            await ToSignal(GetTree().CreateTimer(9.0), SceneTreeTimer.SignalName.Timeout);
            Save("p11-hud-idle.png");

            // 唤醒：一次体力变化
            EventBus.Publish(new StaminaChangedEvent(60f, 45f));
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            Save("p11-hud-wake2.png");

            GetTree().Quit(0);
        }

        private static void Save(string file)
        {
            string path = ReportPaths.ShotFile(file);
            var image = ((SceneTree)Engine.GetMainLoop()).Root.GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok ? $"P11_SHOT_SAVED {path}" : $"P11_SHOT_FAILED {err}");
        }
    }
}
