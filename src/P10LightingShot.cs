using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P10 光影小样固定机位（组 1 色彩分级）：5 张，覆盖破晓/晨光/正午×2/黄昏逆光。
    /// 触发：`godot --path . -- --p10-shot --p10-tag=before`；tag 只用于文件名前缀，
    /// 便于同一构建前后各跑一次做 A/B，不改玩法状态，截图落 reports/（不入库）。
    /// </summary>
    public partial class P10LightingShot : Node
    {
        private string _tag = "shot";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p10-shot")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p10-tag=";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length)
                    return arg.Substring(prefix.Length);
            }
            return "shot";
        }

        public override void _Ready()
        {
            _tag = ParseTag();
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P10ShotGameManager" };
            var clock = new TimeManager { Name = "P10ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P10ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P10ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // S1 南门首屏：05:40 破晓（玩家初始位，不传送）
            AdvanceTo(clock, 340);
            await Settle();
            SaveShot("s1-0540");

            // S2 主干道中段：07:10 晨光，向北看
            await Shoot(clock, player, camera, 430, new Vector3(0f, 0.85f, -40f), 0f, 0.10f, "s2-0710");

            // S2 主干道中段：12:00 正午（白昼偏灰的主要取证点）
            await Shoot(clock, player, camera, 720, new Vector3(0f, 0.85f, -40f), 0f, 0.10f, "s2-1200");

            // S3 教学楼前：12:00 正午，向西看立面
            await Shoot(clock, player, camera, 720, new Vector3(-8f, 0.85f, -50f), 90f, 0.05f, "s3-1200");

            // S3 教学楼前：17:30 黄昏，向西看＝朝太阳，测逆光/轮廓
            await Shoot(clock, player, camera, 1050, new Vector3(-8f, 0.85f, -50f), 90f, 0.05f, "s3-1730");

            GetTree().Quit(0);
        }

        private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
            int minute, Vector3 position, float yaw, float pitch, string label)
        {
            AdvanceTo(clock, minute);
            player.ApplySave(position, yaw);
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await Settle();
            SaveShot(label);
        }

        private static void AdvanceTo(TimeManager clock, int targetMinute)
        {
            int step = targetMinute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
        }

        private async Task Settle()
        {
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        private void SaveShot(string label)
        {
            string fileName = $"p10-{_tag}-{label}.png";
            string path = ReportPaths.ShotFile(fileName);
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P10_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P10_SHOT_FAILED {err}");
        }
    }
}
