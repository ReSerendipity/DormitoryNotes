using System.Globalization;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-4（2026-12-31 校园重排）光明院（可进入宿舍）新薄壳取证：`--p24-shot`（dev-only 窗口模式）。
    /// 默认两联（3140×1021：左 1564×1021 / 12px 竖条 / 右 1564×1021）：
    ///   左联 = 站新南立面外校园地面 (39.11,1.62,-22.0) 朝北（yaw 180）看 24.65×2.52 四层薄壳南立面：
    ///          20 樘窗（南 4 跨×2 排 + 1F 门洞让位）、石门套/雨棚/门牌/落水管/勒脚/女儿墙；
    ///   右联 = 东南高位斜视 (63,16,-12) 朝西北看整条 24.65×2.52 长条薄壳的 4 层体量与屋面板/屋顶机组/水箱/女儿墙。
    /// 只移动玩家/相机、推进时钟、隐藏玩家可视子树、冻结；不改场景/玩法状态（同 P23ClassroomShot 口径）。
    /// 带 `--p24-tag=xxx` 时按 `--p24-camx/camy/camz/yaw/pitch/fov/minute` 只出单幅诊断图（用完从 reports 清理）。
    /// </summary>
    public partial class P24DormShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p24-shot")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p24-tag=";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length)
                    return arg.Substring(prefix.Length);
            }
            return "shot";
        }

        private static int ParseIntArg(string prefix, int fallback)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && int.TryParse(arg.Substring(prefix.Length), out int value))
                    return value;
            }
            return fallback;
        }

        private static float ParseFloatArg(string prefix, float fallback)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length
                    && float.TryParse(arg.Substring(prefix.Length), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float value))
                    return value;
            }
            return fallback;
        }

        private static void FreezeSubtree(Node node)
        {
            node.SetProcess(false);
            node.SetProcessInput(false);
            node.SetPhysicsProcess(false);
            foreach (Node child in node.GetChildren())
                FreezeSubtree(child);
        }

        public override void _Ready()
        {
            GD.Print($"P24_DORM_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P24ShotGameManager" };
            var clock = new TimeManager { Name = "P24ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P24ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P24ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 站新南立面外 11.3m 的校园地面 (39.11, -22)，朝向正北（yaw 0，相机默认朝 -Z）。
            player.ProbeTeleport(new Vector3(CampusLayout.GuangMing.CenterX, 0f,
                CampusLayout.DormFootprintRect.MaxZ + 11.2f), 0f);
            if (player.ThirdPerson)
                player.SetThirdPerson(false);
            foreach (Node c in player.GetChildren())
            {
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            }
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            player.SetPhysicsProcess(false);
            player.SetProcess(false);
            player.SetProcessInput(false);
            FreezeSubtree(player);
            // 0.8s 沉降期间第一人称控制器会把 PlayerAvatar 重新显出来，冻结后再隐藏一次（同 P22/P23 踩坑修复）。
            foreach (Node c in player.GetChildren())
            {
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            }
            camera.TopLevel = true;
            camera.KeepAspect = Camera3D.KeepAspectEnum.Height;

            async Task<Image> Capture(float cx, float cy, float cz, float yaw, float pitch, float fov, int minute)
            {
                int step = minute - clock.CurrentTime;
                if (step > 0)
                    clock.AdvanceMinutes(step);
                camera.Fov = fov;
                camera.GlobalPosition = new Vector3(cx, cy, cz);
                camera.RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                RenderingServer.ForceDraw();
                return GetViewport().GetTexture().GetImage();
            }

            string outName = ParseTag();
            if (outName != "shot")
            {
                float cx = ParseFloatArg("--p24-camx=", 39.11f);
                float cy = ParseFloatArg("--p24-camy=", 1.62f);
                float cz = ParseFloatArg("--p24-camz=", -22.0f);
                float yaw = ParseFloatArg("--p24-yaw=", 0f);
                float pitch = ParseFloatArg("--p24-pitch=", 0.338f);
                float fov = ParseFloatArg("--p24-fov=", 72f);
                int minute = ParseIntArg("--p24-minute=", 600);
                Image image = await Capture(cx, cy, cz, yaw, pitch, fov, minute);
                string path = ReportPaths.ShotFile($"relayout-P2-4-dorm-{outName}.png");
                Error err = image.SavePng(path);
                GD.Print(err == Error.Ok
                    ? $"P24_DORM_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} " +
                      $"cam=({cx:0.00},{cy:0.00},{cz:0.00}) yaw={yaw:0.0} pitch={pitch:0.00} fov={fov:0.0} minute={clock.CurrentTime}"
                    : $"P24_DORM_SHOT_FAILED {path} {err}");
                GetTree().Quit(0);
                return;
            }

            // 两联默认机位：左=南立面地面机位朝北；右=东南高位斜视看 4 层长条薄壳体量。
            float lx = 39.11f, ly = 1.62f, lz = -22.0f, lYaw = 0f, lPitch = 0.338f, lFov = 72f;
            float rx = 63f, ry = 16f, rz = -12f, rFov = 70f;
            // 右联注视点 = 薄壳体量中心 (39.11, 5.2, -34.45)：按方向反算 yaw/pitch。
            Vector3 rDir = new Vector3(39.11f - rx, 5.2f - ry, -34.45f - rz);
            float rYaw = Mathf.RadToDeg(Mathf.Atan2(-rDir.X, -rDir.Z));
            float rPitch = Mathf.Atan2(rDir.Y, Mathf.Sqrt(rDir.X * rDir.X + rDir.Z * rDir.Z));
            Image left = await Capture(lx, ly, lz, lYaw, lPitch, lFov, 600);
            Image right = await Capture(rx, ry, rz, rYaw, rPitch, rFov, 600);
            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-4-dorm.png");
            Error saveErr = combined.SavePng(finalPath);
            GD.Print(saveErr == Error.Ok
                ? $"P24_DORM_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=({lx:0.00},{ly:0.00},{lz:0.00}) yaw={lYaw:0.0} pitch={lPitch:0.000} fov={lFov:0.0} " +
                  $"right=({rx:0.00},{ry:0.00},{rz:0.00}) yaw={rYaw:0.0} pitch={Mathf.RadToDeg(rPitch):0.0} fov={rFov:0.0} minute={clock.CurrentTime}"
                : $"P24_DORM_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
