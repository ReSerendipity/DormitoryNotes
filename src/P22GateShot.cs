using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P22 校门样板取证：门外四个时段/机位，验证 Blender 石材校门在引擎内的观感。
    /// 触发：`godot --path . -- --p22-shot --p22-tag=demo`；图落 reports/p22-tag-*.png。
    /// </summary>
    public partial class P22GateShot : Node
    {
        private string _tag = "shot";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p22-shot")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p22-tag=";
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
            var game = new GameManager { Name = "P22ShotGameManager" };
            var clock = new TimeManager { Name = "P22ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P22ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P22ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // M2b 取证：从校门内向北看主教学楼主楼（参考图同轴）
            await Shoot(clock, player, camera, 720, new Vector3(0f, 1.65f, 42f), 0f, 0.05f, "campus-approach");

            await Shoot(clock, player, camera, 720, new Vector3(-14f, 1.7f, -30f), 0f, 0.09f, "mainblock-view");

            // M3 取证：越肩第三人称（校门口朝校内，参考图同向）
            var avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.EnableThirdPerson(true);
                await Shoot(clock, player, camera, 720, new Vector3(0f, 0.85f, 45f), 0f, -0.10f, "over-shoulder");
                avatar.EnableThirdPerson(false);
            }

            // M2 取证：教学楼南立面（站位在楼前步道，朝北看；放在最前，保证正午光）
            await Shoot(clock, player, camera, 720, new Vector3(-14f, 1.7f, -38f), 0f, 0.06f, "teach-facade");

            await Shoot(clock, player, camera, 720, new Vector3(0f, 0.85f, 42f), 180f, 0.03f, "in-noon");
            await Shoot(clock, player, camera, 1055, new Vector3(0f, 0.85f, 40f), 180f, 0.03f, "in-dusk");
            // M3 参考同构：黄昏越肩，人物左、校门右、教学楼在中
            var avatarDusk = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatarDusk != null)
            {
                avatarDusk.EnableThirdPerson(true);
                await Shoot(clock, player, camera, 1055, new Vector3(0f, 0.85f, 45f), 0f, -0.10f, "over-shoulder-dusk");
                avatarDusk.EnableThirdPerson(false);
            }
            // 参考图同构：站在校内主轴上朝北看教学楼（黄昏），校门在身后
            await Shoot(clock, player, camera, 1055, new Vector3(0f, 1.70f, 44f), 0f, 0.05f, "dusk-campus");
            await Shoot(clock, player, camera, 1290, new Vector3(0f, 0.85f, 38f), 180f, 0.04f, "in-night");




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
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

            string path = ReportPaths.ShotFile($"p22-{_tag}-{label}.png");
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P22_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P22_SHOT_FAILED {err}");
        }
    }
}




