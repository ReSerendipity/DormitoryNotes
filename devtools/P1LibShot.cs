using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2-7（2027-01-01 图书馆按冻结 L 形重排）取证：`--p1lib-shot`（dev-only 窗口模式）。
    /// 两联 3140×1021（左/右各 1564×1021）→ reports/relayout-P2-7-library.png：
    ///   左 = 东南侧看图书馆新体量（东西向 L 形 20.77×6.79：主条 20.77×4.46 三层 + 东段
    ///        南门廊台阶 6.40×2.33/雨篷双柱/开门态双开正门/楼名匾「图书馆」/南北长墙高窗/女儿墙压顶/落水管）；
    ///   右 = 馆内（东端门厅向西北看：北墙一线双面书架 + 靠墙书架 + 东墙借阅台 + 阅览桌椅台灯 + 吊灯）。
    /// 另存单张室内图 reports/relayout-P2-7-library-interior.png。
    /// 只移动相机/加临时照明/隐藏玩家可视子树、冻结，不改场景/玩法状态（沿用 P26CanteenShot 模板）。
    /// </summary>
    public partial class P1LibShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p1lib-shot")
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
            GD.Print($"P1LIB_SHOT ready args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            _ = Run();
        }

        private async Task Run()
        {
            var game = new GameManager { Name = "P1LibShotGameManager" };
            var clock = new TimeManager { Name = "P1LibShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P1LibShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P1LibShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 先把玩家传到图书馆南侧蓝田路，等场景/区域稳定后冻结并隐藏玩家可视子树。
            player.ProbeTeleport(new Vector3(CampusLayout.LibraryDoorCenterX, 0f,
                CampusLayout.LibrarySouthFaceZ + 4.0f), 0f);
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
                Name = "P1LibShotFill",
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

            float bx = CampusLayout.Library.CenterX;      // −30.77
            float bz = CampusLayout.Library.CenterZ;      // −9.41
            // 左：东南 3/4 看 L 形体量（南立面 6 樘高窗 + 东段门廊台阶/双柱/雨篷/开门态正门/楼名匾 + 东山墙 + 女儿墙压顶）。
            float lcx = bx + 20.5f, lcy = 8.2f, lcz = bz + 8.2f;
            float ltx = bx + 0.5f, lty = 3.4f, ltz = bz - 0.2f;
            // 右：馆内中段向西看（北墙一线 6 组双面书架 + 靠墙书架 + 4 阅览桌/8 椅/台灯 + 吊灯 + 南侧通道）。
            float rcx = bx + 4.6f, rcy = 1.75f, rcz = bz - 1.0f;
            float rtx = bx - 6.5f, rty = 1.3f, rtz = bz - 1.6f;
            Image right = await Capture(rcx, rcy, rcz, rtx, rty, rtz, 75f, 600, 1.4f);
            // 外观 13:00（太阳偏西南，南立面受光，鸿文楼投影移开）。
            Image left = await Capture(lcx, lcy, lcz, ltx, lty, ltz, 55f, 780, 0.3f);
            // 另存正门/门廊近景（台阶三级 + 双柱 + 开门态双扇 + 门内吊灯 + 楼名匾）。
            Image entrance = await Capture(CampusLayout.LibraryDoorCenterX, 2.4f, -0.8f,
                CampusLayout.LibraryDoorCenterX, 2.6f, bz + 3.395f, 70f, 780, 0.3f);
            string entrancePath = ReportPaths.ShotFile("relayout-P2-7-library-entrance.png");
            Error saveEntrance = entrance.SavePng(entrancePath);

            int gap = 12;
            int tw = left.GetWidth() + right.GetWidth() + gap;
            int th = Mathf.Max(left.GetHeight(), right.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(left, new Rect2I(0, 0, left.GetWidth(), left.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(right, new Rect2I(0, 0, right.GetWidth(), right.GetHeight()),
                new Vector2I(left.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-7-library.png");
            Error saveErr = combined.SavePng(finalPath);
            string interiorPath = ReportPaths.ShotFile("relayout-P2-7-library-interior.png");
            Error saveInterior = right.SavePng(interiorPath);
            GD.Print(saveErr == Error.Ok
                ? $"P1LIB_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"left=({lcx},{lcy},{lcz})->({ltx},{lty},{ltz}) fov=55; " +
                  $"right=({rcx},{rcy},{rcz})->({rtx},{rty},{rtz}) fov=75 minute={clock.CurrentTime} " +
                  $"interior={saveInterior} {interiorPath} entrance={saveEntrance} {entrancePath}"
                : $"P1LIB_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }
    }
}
