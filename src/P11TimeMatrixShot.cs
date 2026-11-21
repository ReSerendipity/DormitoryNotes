using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P11-9 主时段矩阵取证：三个固定机位 × 四个时段（黎明 05:50 / 正午 12:00 / 黄昏 17:40 / 夜 21:30）。
    /// 触发：`godot --path . -- --p11-time --p11-time-tag=matrix`
    /// 用途：判据 1「黎明/黄昏/夜至少两段有可读的三层明暗」需要同一机位跨时段对比，
    /// 单张不同机位的图没法比；正午那张是对照组（白昼已降级为叙事过渡）。
    /// </summary>
    public partial class P11TimeMatrixShot : Node
    {
        private string _tag = "matrix";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p11-time")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p11-time-tag=";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length)
                    return arg.Substring(prefix.Length);
            }
            return "matrix";
        }

        public override void _Ready()
        {
            _tag = ParseTag();
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P11TimeGameManager" };
            var clock = new TimeManager { Name = "P11TimeClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P11TimeLighting" };
            var environment = new World.EnvironmentManager { Name = "P11TimeEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 机位：gate 南门首屏 / road 主干道中段向北 / teach 教学楼前向西（朝太阳，逆光）
            int[] minutes = { 350, 720, 1060, 1290 };
            string[] slots = { "t0550", "t1200", "t1740", "t2130" };

            for (int i = 0; i < minutes.Length; i++)
            {
                await Shoot(clock, player, camera, minutes[i], new Vector3(0f, 0.85f, 0f), 0f, 0.10f, $"gate-{slots[i]}");
                await Shoot(clock, player, camera, minutes[i], new Vector3(0f, 0.85f, -40f), 0f, 0.10f, $"road-{slots[i]}");
                await Shoot(clock, player, camera, minutes[i], new Vector3(-8f, 0.85f, -50f), 90f, 0.05f, $"teach-{slots[i]}");
            }

            GetTree().Quit(0);
        }

        private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
            int minute, Vector3 position, float yaw, float pitch, string label)
        {
            int step = minute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
            player.ApplySave(position, yaw);
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await Settle();
            SaveShot(label);
        }

        private async Task Settle()
        {
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        private void SaveShot(string label)
        {
            string fileName = $"p11time-{_tag}-{label}.png";
            string path = ReportPaths.ShotFile(fileName);
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P11_TIME_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P11_TIME_FAILED {err}");
        }
    }
}
