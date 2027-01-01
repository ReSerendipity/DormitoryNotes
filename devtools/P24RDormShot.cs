using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-4R（2026-12-31 光明院方案 A 修订）取证：`--p24r-shot`（dev-only 窗口模式）。
    /// 两联 3140×1021（左/右各 1564×1021）：
    ///   左 = 1F 南门内沿南带向西看：0.82m 南带 → 西段折北 → 梯脚/楼梯（贴北内墙）；
    ///   右 = 2F 梯顶平台沿南带向西看：南带跨井 → 2F 西段（203 房前）。
    /// 只移动相机/加临时照明/隐藏玩家可视子树、冻结，不改场景/玩法状态（同 P24DormShot 口径）。
    /// </summary>
    public partial class P24RDormShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
                if (arg == "--p24r-shot")
                    return true;
            return false;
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
            GD.Print($"P24R_DORM_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P24RShotGameManager" };
            var clock = new TimeManager { Name = "P24RShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P24RShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P24RShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 站楼外南侧让运行栈稳定（同 P24DormShot），最终相机由 Capture 直接摆位。
            player.ProbeTeleport(new Vector3(CampusLayout.GuangMing.CenterX, 0f,
                CampusLayout.DormFootprintRect.MaxZ + 11.2f), 0f);
            if (player.ThirdPerson)
                player.SetThirdPerson(false);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            player.SetPhysicsProcess(false);
            player.SetProcess(false);
            player.SetProcessInput(false);
            FreezeSubtree(player);
            foreach (Node c in player.GetChildren())
            {
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            }
            camera.TopLevel = true;
            camera.KeepAspect = Camera3D.KeepAspectEnum.Height;

            // 临时室内照明（相机随身，仅取证用；名字不含 Lamp/教学楼，避免昼夜收集覆盖）。
            var fill = new OmniLight3D
            {
                Name = "P24RShotFill",
                LightColor = new Color(1f, 0.94f, 0.84f),
                LightEnergy = 2.4f,
                OmniRange = 9f,
                ShadowEnabled = false,
                Position = new Vector3(0f, 0.15f, 0.2f),
            };
            camera.AddChild(fill);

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

            // 左：1F 南门内向西看南带/楼梯（yaw 84 略偏北对准楼梯）；右：2F 平台向西看南带跨井。
            Image left = await Capture(38.20f, 1.55f, -33.90f, 84f, 0.0f, 80f, 600);
            Image right = await Capture(34.05f, 4.80f, -33.90f, 90f, 0.0f, 80f, 600);
            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-4R-dorm.png");
            Error saveErr = combined.SavePng(finalPath);
            GD.Print(saveErr == Error.Ok
                ? $"P24R_DORM_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=(38.20,1.55,-33.90) yaw=84 fov=80; right=(34.05,4.80,-33.90) yaw=90 fov=80 minute={clock.CurrentTime}"
                : $"P24R_DORM_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
