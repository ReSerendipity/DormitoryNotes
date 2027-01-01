using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P3-1（2027-01-01 主路网 + 标线）取证：`--p31-road-shot`（dev-only 窗口模式）。
    /// 输出：
    ///   reports/relayout-P3-1-road.png          两联 3140×1021（左：东门内侧向北看龙门路，
    ///                                           近景斑马线；右：东门标线近景斑马线 6 道+停止线）
    ///   reports/relayout-P3-1-road-lantian.png  蓝田路东端向西近景（路面/路缘石/图书馆南门廊）
    ///   reports/relayout-P3-1-road-walk.png     三栋教学楼南侧步道近景（透水砖/基座收口/三栋立面）
    ///   reports/relayout-P3-1-road-gate.png     龙门路中段向南看东门（路面全段/修补块/井盖/东门围墙）
    /// 只移动相机/加临时补光/隐藏玩家可视子树并冻结，不改场景/玩法状态（沿用 P1LibShot 模板）。
    /// </summary>
    public partial class P31RoadShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p31-road-shot")
                    return true;
            }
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
            GD.Print($"P31ROAD_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P31RoadShotGameManager" };
            var clock = new TimeManager { Name = "P31RoadShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new DayNightLighting { Name = "P31RoadShotLighting" };
            var environment = new EnvironmentManager { Name = "P31RoadShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            player.ProbeTeleport(new Vector3(CampusLayout.SpawnX, 0f, CampusLayout.SpawnZ), 0f);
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
                Name = "P31RoadShotFill",
                LightColor = new Color(1f, 0.95f, 0.86f),
                LightEnergy = 0.25f,
                OmniRange = 14f,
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

            // 左：东门内侧向北看龙门路（近景斑马线，两侧路缘石/篦子，尽头校友广场与三栋教学楼）。
            float ax = 47.00f, ay = 1.80f, az = 35.90f, atx = 46.40f, aty = 0.00f, atz = 26.00f;
            // 右：东门标线近景（斑马线 6 道 + 停止线 + 路缘石 + 东门门楼/传达室）。
            float bx = 45.80f, by = 2.40f, bz = 31.00f, btx = 47.60f, bty = 0.00f, btz = 36.30f;
            // 蓝田路东端向西看（路面/路缘石/图书馆南门廊）。
            float cx2 = 43.80f, cy2 = 2.00f, cz2 = -4.55f, ctx = -24.00f, cty = 0.60f, ctz = -4.46f;
            // 三栋教学楼南侧步道（自东向西看三栋立面 + 透水砖步道 + 基座收口）。
            float dx = 32.20f, dy = 2.60f, dz = 5.60f, dtx = -30.00f, dty = 0.60f, dtz = 5.90f;
            // 龙门路中段向南看东门（路面全段/修补块/井盖/东门与围墙）。
            float gx = 47.00f, gy = 3.20f, gz = 20.00f, gtx = 47.00f, gty = 0.10f, gtz = 36.89f;

            Image left = await Capture(ax, ay, az, atx, aty, atz, 90f, 780, 0.25f);
            Image right = await Capture(bx, by, bz, btx, bty, btz, 70f, 780, 0.25f);

            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P3-1-road.png");
            Error saveErr = combined.SavePng(finalPath);

            Image lanTian = await Capture(cx2, cy2, cz2, ctx, cty, ctz, 62f, 780, 0.25f);
            string lanTianPath = ReportPaths.ShotFile("relayout-P3-1-road-lantian.png");
            Error saveLt = lanTian.SavePng(lanTianPath);

            Image walk = await Capture(dx, dy, dz, dtx, dty, dtz, 66f, 780, 0.25f);
            string walkPath = ReportPaths.ShotFile("relayout-P3-1-road-walk.png");
            Error saveWalk = walk.SavePng(walkPath);

            Image gate = await Capture(gx, gy, gz, gtx, gty, gtz, 65f, 780, 0.25f);
            string gatePath = ReportPaths.ShotFile("relayout-P3-1-road-gate.png");
            Error saveGate = gate.SavePng(gatePath);

            GD.Print(saveErr == Error.Ok
                ? $"P31ROAD_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=({ax},{ay},{az})->({atx},{aty},{atz}) fov=90; " +
                  $"right=({bx},{by},{bz})->({btx},{bty},{btz}) fov=70 minute={clock.CurrentTime} " +
                  $"lantian={saveLt} {lanTianPath} walk={saveWalk} {walkPath} gate={saveGate} {gatePath}"
                : $"P31ROAD_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
