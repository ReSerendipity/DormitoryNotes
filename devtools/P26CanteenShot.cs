using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-6（2027-01-01 服务大楼/食堂按图放大）取证：`--p26-shot`（dev-only 窗口模式）。
    /// 两联 3140×1021（左/右各 1564×1021）→ reports/relayout-P2-6-canteen.png：
    ///   左 = 西南侧看服务大楼新体量（L 形 14.75×12.03×8.0 2 层：南墙正门/打饭窗口+凹刻「食堂打饭」/
    ///        打饭台/窗阵/女儿墙压顶/屋面设备/落水管/高三办公室在北）；
    ///   右 = 1F 室内（北横条西端向东南看就餐区：4 桌 8 凳、南墙打饭窗口洞与室内抹灰衬面/吊顶）。
    /// 另存单张室内图 reports/relayout-P2-6-canteen-interior.png。
    /// 只移动相机/加临时照明/隐藏玩家可视子树、冻结，不改场景/玩法状态（同 P25DormShot 口径）。
    /// </summary>
    public partial class P26CanteenShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
                if (arg == "--p26-shot")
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
            GD.Print($"P26_CANTEEN_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P26ShotGameManager" };
            var clock = new TimeManager { Name = "P26ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P26ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P26ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 先把玩家传到服务大楼南侧广场，等场景/区域稳定后冻结并隐藏玩家可视子树。
            player.ProbeTeleport(new Vector3(CampusLayout.ServiceDoorAnchorX, 0f,
                CampusLayout.ServiceDoorAnchorZ + 4.5f), 0f);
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
                Name = "P26ShotFill",
                LightColor = new Color(1f, 0.95f, 0.86f),
                LightEnergy = 3.4f,
                OmniRange = 11f,
                ShadowEnabled = false,
                Position = new Vector3(0f, 0.15f, 0.2f),
            };
            camera.AddChild(fill);

            async Task<Image> Capture(float cx, float cy, float cz, float tx, float ty, float tz,
                float fov, int minute, float fillEnergy)
            {
                int step = minute - clock.CurrentTime;
                if (step > 0)
                    clock.AdvanceMinutes(step);
                fill.LightEnergy = fillEnergy;
                camera.Fov = fov;
                camera.GlobalPosition = new Vector3(cx, cy, cz);
                camera.LookAt(new Vector3(tx, ty, tz), Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                RenderingServer.ForceDraw();
                return GetViewport().GetTexture().GetImage();
            }

            // 左：西南侧看服务大楼新体量（南墙正门+打饭窗+字牌+台面，L 形凹口与屋面设备）。
            float lcx = 48.8f, lcy = 10.4f, lcz = 5.6f;
            float ltx = 63.6f, lty = 4.2f, ltz = -14.8f;
            // 右：1F 室内西竖腿东侧向西北看（纵览 T1/T0/T2 桌凳 + 北横条窗阵 + 西墙窗；避开凹口侧既有树冠）。
            float rcx = 63.35f, rcy = 1.85f, rcz = -11.35f;
            float rtx = 59.50f, rty = 1.15f, rtz = -18.20f;
            Image left = await Capture(lcx, lcy, lcz, ltx, lty, ltz, 55f, 600, 0.6f);
            Image right = await Capture(rcx, rcy, rcz, rtx, rty, rtz, 70f, 600, 3.8f);
            // 另存南立面近景（正门 1.6×2.4 + 打饭窗口/售卖台 + 凹刻「食堂打饭」）。
            float fcx = 55.9f, fcy = 4.2f, fcz = -2.9f;
            float ftx = 61.1f, fty = 2.45f, ftz = -10.0f;
            Image facade = await Capture(fcx, fcy, fcz, ftx, fty, ftz, 62f, 600, 0.8f);
            string facadePath = ReportPaths.ShotFile("relayout-P2-6-canteen-facade.png");
            Error saveFacade = facade.SavePng(facadePath);

            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-6-canteen.png");
            Error saveErr = combined.SavePng(finalPath);
            string interiorPath = ReportPaths.ShotFile("relayout-P2-6-canteen-interior.png");
            Error saveInterior = right.SavePng(interiorPath);
            GD.Print(saveErr == Error.Ok
                ? $"P26_CANTEEN_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=({lcx},{lcy},{lcz})->({ltx},{lty},{ltz}) fov=55; " +
                  $"right=({rcx},{rcy},{rcz})->({rtx},{rty},{rtz}) fov=70 minute={clock.CurrentTime} " +
                  $"interior={saveInterior} {interiorPath} facade={saveFacade} {facadePath}"
                : $"P26_CANTEEN_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
