using System.Globalization;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-3（2026-12-31 校园重排）汇文楼 1F 教室样板间取证：`--p23-shot`（dev-only 窗口模式）。
    /// 默认两联（3140×1021：左 1564×1021 / 12px 竖条 / 右 1564×1021）：
    ///   左联 = 站汇文楼新南门外步道 (21.68,1.62,6.8) 朝北看 1.2×2.4 南大门 → 门厅内景；
    ///   右联 = 站教室东端 (32.45,1.60,2.315) 朝西（yaw 90）看整间长条教室：黑板/讲台/24 桌/南窗/门厅隔墙。
    /// 只移动玩家/相机、推进时钟、隐藏玩家可视子树、冻结；不改场景/玩法状态（同 P22GateShot.RunTeachP2Shot 口径）。
    /// 带 `--p23-tag=xxx` 时按 `--p23-camx/camy/camz/yaw/pitch/fov/minute` 只出单幅诊断图（用完从 reports 清理）。
    /// </summary>
    public partial class P23ClassroomShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p23-shot")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p23-tag=";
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
            GD.Print($"P23_CLASSROOM_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P23ShotGameManager" };
            var clock = new TimeManager { Name = "P23ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P23ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P23ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 站新南门外 0.52m（ClassroomEntrance 锚点）落到地面，再冻结玩家改相机。
            player.ProbeTeleport(new Vector3(CampusLayout.TeachClassroomEntrance.X, 0f,
                CampusLayout.TeachClassroomEntrance.Z), 0f);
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
            // 0.8s 沉降期间第一人称控制器会把 PlayerAvatar 重新显出来，冻结后再隐藏一次（同 P22 踩坑修复）。
            foreach (Node c in player.GetChildren())
            {
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            }
            camera.TopLevel = true;
            camera.KeepAspect = Camera3D.KeepAspectEnum.Height;

            // 取证专用：旧场景遗留树组 TreeKitV2（其中 TreeV2_Plane_01 旧摆位 (17,0,2) 重排后正落在汇文楼 1F
            // 教室西段两列课桌之间，连树干碰撞 TreeV2_Col_TreeV2_Plane_01 一起；属 P3-7 植被阶段统一清理、
            // 本阶段不动场景数据）只在本次拍照时临时隐藏，避免树干/树冠遮挡室内。
            if (GetTree().Root.FindChild("TreeKitV2", true, false) is Node3D legacyTrees)
            {
                legacyTrees.Visible = false;
                GD.Print("P23_CLASSROOM_SHOT hidden_legacy_trees=TreeKitV2 (TreeV2_Plane_01 旧位 (17,0,2) 落汇文楼 1F 室内，留 P3-7 清理)");
            }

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
                float cx = ParseFloatArg("--p23-camx=", 21.68f);
                float cy = ParseFloatArg("--p23-camy=", 1.62f);
                float cz = ParseFloatArg("--p23-camz=", 6.8f);
                float yaw = ParseFloatArg("--p23-yaw=", 0f);
                float pitch = ParseFloatArg("--p23-pitch=", 0.02f);
                float fov = ParseFloatArg("--p23-fov=", 78f);
                int minute = ParseIntArg("--p23-minute=", 600);
                Image image = await Capture(cx, cy, cz, yaw, pitch, fov, minute);
                string path = ReportPaths.ShotFile($"relayout-P2-3-classroom-{outName}.png");
                Error err = image.SavePng(path);
                GD.Print(err == Error.Ok
                    ? $"P23_CLASSROOM_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} " +
                      $"cam=({cx:0.00},{cy:0.00},{cz:0.00}) yaw={yaw:0.0} pitch={pitch:0.00} fov={fov:0.0} minute={clock.CurrentTime}"
                    : $"P23_CLASSROOM_SHOT_FAILED {path} {err}");
                GetTree().Quit(0);
                return;
            }

            // 两联默认机位（可调）：左=南门外→门厅；右=教室东端朝西看整间。
            const float leftX = 21.68f, leftY = 1.62f, leftZ = 6.80f, leftPitch = 0.02f, leftFov = 75f;
            const float rightX = 32.45f, rightY = 1.60f, rightZ = 2.315f, rightYaw = 90f, rightPitch = -0.01f, rightFov = 78f;
            Image left = await Capture(leftX, leftY, leftZ, 0f, leftPitch, leftFov, 600);
            Image right = await Capture(rightX, rightY, rightZ, rightYaw, rightPitch, rightFov, 600);
            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-3-classroom.png");
            Error saveErr = combined.SavePng(finalPath);
            GD.Print(saveErr == Error.Ok
                ? $"P23_CLASSROOM_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=({leftX:0.00},{leftY:0.00},{leftZ:0.00}) yaw=0 fov={leftFov:0.0} " +
                  $"right=({rightX:0.00},{rightY:0.00},{rightZ:0.000}) yaw={rightYaw:0.0} fov={rightFov:0.0} minute={clock.CurrentTime}"
                : $"P23_CLASSROOM_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
