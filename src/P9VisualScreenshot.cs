using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P9 视觉验收固定机位（M3）：V1 南门首屏 / V2 主干道 / V3 教学楼 / V4 湖岸 / V5 宿舍。
    /// 触发：`godot --path . -- --p9-shot`（与 --p1f-shot 同款 dev 门控；默认路径零变化）。
    /// 只移动玩家与相机、推进时钟，不改玩法状态；截图落 reports/（不入库）。
    /// </summary>
    public partial class P9VisualScreenshot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p9-shot")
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
            var game = new GameManager { Name = "P9ShotGameManager" };
            var clock = new TimeManager { Name = "P9ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P9ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P9ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // V1：05:40 南门内首屏（玩家初始位，不传送）
            AdvanceTo(clock, 340);
            await Settle();
            SaveShot("p9-v1-south-gate-0540.png");

            // V2：07:10 主干道中段，向北看（-Z），微抬视角看天
            await Shoot(clock, player, camera, 430, new Vector3(0f, 0.85f, -40f), 0f, 0.10f,
                "p9-v2-main-road-0710.png");

            // V3：12:00 教学楼前，向西看（yaw 90）
            await Shoot(clock, player, camera, 720, new Vector3(-8f, 0.85f, -50f), 90f, 0.05f,
                "p9-v3-teaching-1200.png");

            // V6：P9-B2 路缘取证——13:00 主路东缘，向东北看（yaw -35），
            // 近景同时收进沥青路缘磨白与草地踩踏带。
            await Shoot(clock, player, camera, 780, new Vector3(1.6f, 0.85f, -24f), -35f, -0.16f,
                "p9-v6-road-edge-1300.png");

            // V4：17:40 湖岸/操场，向北看（-Z），抬视角看黄昏天空
            await Shoot(clock, player, camera, 1060, new Vector3(0f, 0.85f, -84f), 0f, 0.18f,
                "p9-v4-lake-1740.png");

            // V5：23:00 宿舍楼前，向北看（-Z）；退到广场边看整面窗墙
            await Shoot(clock, player, camera, 1380, new Vector3(16f, 0.85f, -68f), 0f, 0.10f,
                "p9-v5-dorm-2300.png");

            GetTree().Quit(0);
        }

        private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
            int minute, Vector3 position, float yaw, float pitch, string fileName)
        {
            AdvanceTo(clock, minute);
            player.ApplySave(position, yaw);
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await Settle();
            SaveShot(fileName);
        }

        private static void AdvanceTo(TimeManager clock, int targetMinute)
        {
            int step = targetMinute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
        }

        private async Task Settle()
        {
            // 雾/环境光按 delta*2 收敛；两次物理帧保证传送后的相机变换已提交。
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        private void SaveShot(string fileName)
        {
            string path = ReportPaths.ShotFile(fileName);
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P9_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P9_SHOT_FAILED {err}");
        }
    }
}
