using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-5（2027-01-01 光明院房间/门厅体积与锚点）取证：`--p25-shot`（dev-only 窗口模式）。
    /// 两联 3140×1021（左/右各 1564×1021）：
    ///   左 = 2F 203 新址（3.30×1.92）门口向东看：床沿 X 靠北墙、新踢脚/海报/门套；
    ///   右 = 2F 水房新址（5.235×1.92）西侧向内看：1.60×2.40 西门、北墙水槽三台、瓷砖墙裙 5 段、东南角洗衣盆。
    /// 只移动相机/加临时照明/隐藏玩家可视子树、冻结，不改场景/玩法状态（同 P24RDormShot 口径）。
    /// </summary>
    public partial class P25DormShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
                if (arg == "--p25-shot")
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
            GD.Print($"P25_DORM_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P25ShotGameManager" };
            var clock = new TimeManager { Name = "P25ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P25ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P25ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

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

            var fill = new OmniLight3D
            {
                Name = "P25ShotFill",
                LightColor = new Color(1f, 0.95f, 0.86f),
                LightEnergy = 2.6f,
                OmniRange = 7f,
                ShadowEnabled = false,
                Position = new Vector3(0f, 0.15f, 0.2f),
            };
            camera.AddChild(fill);

            async Task<Image> Capture(float cx, float cy, float cz, float tx, float ty, float tz, float fov, int minute)
            {
                int step = minute - clock.CurrentTime;
                if (step > 0)
                    clock.AdvanceMinutes(step);
                camera.Fov = fov;
                camera.GlobalPosition = new Vector3(cx, cy, cz);
                camera.LookAt(new Vector3(tx, ty, tz), Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                RenderingServer.ForceDraw();
                return GetViewport().GetTexture().GetImage();
            }

            // 左：2F 203 门内东北角向西南看（yaw 60.4 / pitch -27.9）；右：水房内西段向东南看（yaw -88.2 / pitch -18.2）。
            Image left = await Capture(30.05f, 4.60f, -33.66f, 28.15f, 3.55f, -34.80f, 78f, 600);
            Image right = await Capture(46.20f, 4.65f, -34.35f, 49.20f, 3.55f, -34.95f, 78f, 600);
            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-5-dorm.png");
            Error saveErr = combined.SavePng(finalPath);
            GD.Print(saveErr == Error.Ok
                ? $"P25_DORM_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=(30.05,4.60,-33.66)->(28.15,3.55,-34.80) fov=78; right=(46.20,4.65,-34.35)->(49.20,3.55,-34.95) fov=78 minute={clock.CurrentTime}"
                : $"P25_DORM_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
