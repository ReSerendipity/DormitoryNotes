using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P11-3 夜间主视觉取证（美术基线把“夜”列为主视觉时段，此前无任何夜间样本）。
    /// 触发：`godot --path . -- --p11-night --p11-tag=night`；只出图，不改任何美术参数。
    /// 机位：南门 / 主干道中段 / 教学楼前 / 宿舍走廊口，时间 21:30（夜间档中段）。
    /// </summary>
    public partial class P11NightShot : Node
    {
        private string _tag = "night";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p11-night")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p11-tag=";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length)
                    return arg.Substring(prefix.Length);
            }
            return "night";
        }

        public override void _Ready()
        {
            _tag = ParseTag();
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P11NightGameManager" };
            var clock = new TimeManager { Name = "P11NightClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P11NightLighting" };
            var environment = new World.EnvironmentManager { Name = "P11NightEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 21:30 = 1290 分（夜间档，路灯与贴地雾应当全开）
            await Shoot(clock, player, camera, 1290, new Vector3(0f, 0.85f, 0f), 0f, 0.10f, "s1-gate");
            await Shoot(clock, player, camera, 1290, new Vector3(0f, 0.85f, -40f), 0f, 0.10f, "s2-road");
            await Shoot(clock, player, camera, 1290, new Vector3(-8f, 0.85f, -50f), 90f, 0.05f, "s3-teach");
            // 宿舍走廊是 2F（DORM2F），走廊语义区 corridor=[7..25, -84..-82]，中线 z=-83、楼板面 y=3.0。
            // P11-8 修机位：原 (12, 4.0, -83) 正好站在楼梯洞口（9.6..12.68, -84..-82.6）上方，
            // 拍出来是洞口边框+两面墙；挪到 x=18（洞口东侧）沿 -X 看整条走廊。
            await Shoot(clock, player, camera, 1290, new Vector3(18f, 4.7f, -83f), 90f, 0.05f, "s4-dorm");
            // 反向：从教学楼前朝东看（远离路灯，检验“无灯区”是否死黑）
            await Shoot(clock, player, camera, 1290, new Vector3(-8f, 0.85f, -50f), -90f, 0.05f, "s5-teach-back");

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
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        private void SaveShot(string label)
        {
            string path = ReportPaths.ShotFile($"p11-{_tag}-{label}.png");
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P11_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P11_SHOT_FAILED {err}");
        }
    }
}
