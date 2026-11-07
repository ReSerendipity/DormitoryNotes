using System.Threading.Tasks;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// 场景件摆位批实拍验收：窗口模式真实渲染，一拍一件新摆件（每件至少一张；
    /// 逐件提交时按落地进度追加机位）。已拍：电话亭（AUD-203）/ 活动点×4（AUD-212）/
    /// 食堂打饭窗口（AUD-221）。
    /// 触发：`godot --path <repo> -- --p2p-shot`（--p2g-shot/--p2w-shot 同款门控先例）。
    /// 纪律：只读取景，不改几何、不改摆位。
    /// </summary>
    public partial class P2ScenePropsScreenshot : Node
    {
        private const string ShotDir = "C:\\Users\\user\\TODO\\reports\\scene-props-batch";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p2p-shot")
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
            System.IO.Directory.CreateDirectory(ShotDir);

            var camera = new Camera3D { Name = "P2pShotCamera", Current = true };
            AddChild(camera);

            // 1) 电话亭：宿舍门前广场东侧，同景可读它与包裹柱/三室友/宿舍门的相对关系
            //    机位抬高到 3.4m，保证 2.5m 高的招牌不被画幅上缘裁掉
            camera.Position = new Vector3(10.5f, 3.4f, -66.0f);
            camera.LookAt(new Vector3(17f, 1.5f, -73.1f));
            await Wait(0.4f);
            SaveShot("phone-booth-context.png");

            // 2) 电话亭近景：东南向侧拍，壳体 + 招牌「公共电话」不与宿舍楼招牌叠字
            camera.Position = new Vector3(19.0f, 2.0f, -70.5f);
            camera.LookAt(new Vector3(17.2f, 1.4f, -73.1f));
            await Wait(0.4f);
            SaveShot("phone-booth-closeup.png");

            // 3~6) 活动点 ×4：每处一张（招牌可读 + 立柱/坐标关系）
            await RenderAt(camera, "rec-basketball.png", new Vector3(23, 2.5f, -28.5f), new Vector3(23, 1.2f, -34));
            await RenderAt(camera, "rec-running.png", new Vector3(6, 2.5f, -12.5f), new Vector3(6, 1.2f, -18));
            await RenderAt(camera, "rec-reading.png", new Vector3(-22, 2.5f, -46), new Vector3(-22, 1.2f, -51.5f));
            await RenderAt(camera, "rec-store.png", new Vector3(9, 2.5f, -67.6f), new Vector3(9, 1.2f, -73.1f));

            // 7) 食堂打饭窗口近景（AUD-221）：招牌 + 台面三件 + 独立命中体贴窗面
            await RenderAt(camera, "canteen-window.png", new Vector3(8.6f, 2.2f, -46.5f), new Vector3(11.2f, 1.3f, -49));
            // 8) 两窗分工：同一西墙上的早餐取物点 (z=-41) 与打饭窗 (z=-49)，8m 分离
            await RenderAt(camera, "canteen-two-windows.png", new Vector3(5.0f, 3.6f, -45.0f), new Vector3(11.2f, 1.3f, -45.0f));

            // 9~11) 室外道具组：湖岸长椅 / 步道长椅（#3 西移 2m 后）/ 旗杆
            await RenderAt(camera, "props-bench-lakeside.png", new Vector3(-10f, 2.4f, -80f), new Vector3(-6f, 0.8f, -86f));
            await RenderAt(camera, "props-bench-path.png", new Vector3(-16.5f, 2.2f, -42f), new Vector3(-12f, 0.8f, -46f));
            await RenderAt(camera, "props-flagpole.png", new Vector3(-7f, 3.2f, -18f), new Vector3(-13f, 5.5f, -24f));
            // 宿舍 2F 室内批·阶段 1：1F 前室看楼梯 / 2F 走廊
            await RenderAt(camera, "dorm2f-stair.png", new Vector3(7.6f, 1.7f, -83.3f), new Vector3(12.4f, 2.1f, -83.3f));
            await RenderAt(camera, "dorm2f-corridor.png", new Vector3(24.2f, 4.4f, -83.0f), new Vector3(10.5f, 2.4f, -83.3f));
            // 阶段 2：203 房内看床/床头柜/外部床覆层（窗口真实渲染）
            await RenderAt(camera, "dorm2f-room203-bed.png", new Vector3(25.0f, 4.5f, -85.25f), new Vector3(21.4f, 3.45f, -87.1f));
            // 阶段 3：水房内看三台盥洗柜 + 洗衣盆 + 三段瓷砖墙裙
            await RenderAt(camera, "dorm2f-washroom.png", new Vector3(20.75f, 4.35f, -82.45f), new Vector3(23.4f, 3.45f, -79.8f));
            // 阶段 3：从走廊侧门洞直看水房（门洞 1.8×2.4 朝走廊）
            await RenderAt(camera, "dorm2f-washroom-door.png", new Vector3(23.05f, 4.15f, -83.4f), new Vector3(23.05f, 3.45f, -79.8f));
            // 阶段 3 修正：房内沿 +x 看——右侧三台盥洗柜 + 洗衣盆，左侧门洞侧墙裙与门套（跳开口）
            await RenderAt(camera, "dorm2f-washroom-trim-skirt.png", new Vector3(20.7f, 4.6f, -81.0f), new Vector3(25.2f, 3.65f, -81.0f));

            // 阶段 4：2F 走廊灯 ×2 —— 白天/夜间各一张，画面里两盏灯泡常亮，
            // 并打印两盏灯的 LightEnergy/OmniRange 证明未被 DayNightLighting 改写
            // （源仓宿舍室内灯白昼不熄）。
            // --p2p-shot 分支本身不装运行栈（无 GameManager/TimeManager/DayNight），
            // 故此段按 P1f 实拍先例现场挂最小昼夜栈，让 RestoreTime 真正驱动
            // DayNightLighting.Refresh（太阳/背景/雾/环境光随时刻写回）；
            // 挂栈发生在先前机位之后，已拍图片不受影响。
            var game = new Core.GameManager { Name = "P2pShotGameManager" };
            var clock = new Core.TimeManager { Name = "P2pShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();
            AddChild(new World.DayNightLighting { Name = "P2pShotLighting" });
            AddChild(new World.EnvironmentManager { Name = "P2pShotEnvironment" });
            await Wait(0.5f);

            Node3D? f2bulb0 = GetTree().Root.FindChild("宿舍楼_F2_Bulb_00", true, false) as Node3D;
            Node3D? f2bulb1 = GetTree().Root.FindChild("宿舍楼_F2_Bulb_01", true, false) as Node3D;
            OmniLight3D? f2light0 = f2bulb0?.GetNodeOrNull<OmniLight3D>("Light");
            OmniLight3D? f2light1 = f2bulb1?.GetNodeOrNull<OmniLight3D>("Light");

            clock.RestoreTime(720); // 12:00 白天
            await Wait(0.6f);
            await RenderAt(camera, "dorm2f-corridor-lights-day.png",
                new Vector3(24.6f, 4.0f, -83.0f), new Vector3(10.8f, 4.7f, -83.0f));
            // P5 水面批：湖面昼景（南岸向湖心看，见水面/驳岸石圈/芦苇）
            await RenderAt(camera, "p5-water-day-2026-11-07.png",
                new Vector3(-6f, 2.6f, -84f), new Vector3(-6f, 0.3f, -98f));
            // P5 室内置景批：2F 水房内部（三台盥洗柜 + 洗衣盆 + 源仓晾衣绳）
            await RenderAt(camera, "p5-interior-washroom-day-2026-11-07.png",
                new Vector3(24.9f, 4.7f, -82.3f), new Vector3(21.0f, 3.8f, -80.0f));
            // 水房门牌（源仓 InteriorKit L713-718）：走廊侧向门内看
            await RenderAt(camera, "p5-interior-washroom-sign-day-2026-11-07.png",
                new Vector3(23.05f, 4.35f, -84.2f), new Vector3(23.05f, 4.44f, -82.8f));
            // P5/D14：南端边界处昼景（隐形墙前的中性土坎收边）
            await RenderAt(camera, "p5-south-edge-day-2026-11-07.png",
                new Vector3(0f, 1.7f, 48f), new Vector3(0f, 0.6f, 54f));
            // P5 路灯补件：宿舍前广场（环湖 4 盏替位 + 宿舍门前 2 盏）昼景
            await RenderAt(camera, "p5-extra-lamps-day-2026-11-07.png",
                new Vector3(16f, 2.2f, -57f), new Vector3(16f, 1.2f, -75f));
            // P5 路灯补件：南门内向北看（操场/停车场 4 盏 + 主干道）昼景
            await RenderAt(camera, "p5-extra-lamps-south-day-2026-11-07.png",
                new Vector3(0f, 2.0f, 6f), new Vector3(0f, 1.2f, -50f));
            if (f2light0 != null && f2light1 != null)
                GD.Print($"SCENE_PROPS_READOUT 宿舍楼_F2_Bulb_00/01 day " +
                         $"energy={f2light0.LightEnergy}/{f2light1.LightEnergy} " +
                         $"range={f2light0.OmniRange}/{f2light1.OmniRange}");

            clock.RestoreTime(1350); // 22:30 夜间
            await Wait(0.6f);
            await RenderAt(camera, "dorm2f-corridor-lights-night.png",
                new Vector3(24.6f, 4.0f, -83.0f), new Vector3(10.8f, 4.7f, -83.0f));
            await RenderAt(camera, "p5-water-night-2026-11-07.png",
                new Vector3(-6f, 2.6f, -84f), new Vector3(-6f, 0.3f, -98f));
            await RenderAt(camera, "p5-interior-washroom-night-2026-11-07.png",
                new Vector3(24.9f, 4.7f, -82.3f), new Vector3(21.0f, 3.8f, -80.0f));
            await RenderAt(camera, "p5-south-edge-night-2026-11-07.png",
                new Vector3(0f, 1.7f, 48f), new Vector3(0f, 0.6f, 54f));
            await RenderAt(camera, "p5-extra-lamps-night-2026-11-07.png",
                new Vector3(16f, 2.2f, -57f), new Vector3(16f, 1.2f, -75f));
            await RenderAt(camera, "p5-extra-lamps-south-night-2026-11-07.png",
                new Vector3(0f, 2.0f, 6f), new Vector3(0f, 1.2f, -50f));
            if (f2light0 != null && f2light1 != null)
                GD.Print($"SCENE_PROPS_READOUT 宿舍楼_F2_Bulb_00/01 night " +
                         $"energy={f2light0.LightEnergy}/{f2light1.LightEnergy} " +
                         $"range={f2light0.OmniRange}/{f2light1.OmniRange}");

            Node3D? wash0 = GetTree().Root.FindChild("Dorm2F_Water_Cabinet_0", true, false) as Node3D;
            if (wash0 != null)
                GD.Print($"SCENE_PROPS_READOUT Dorm2F_Water_Cabinet_0 pos={wash0.GlobalPosition}");
            Node3D? tubNode = GetTree().Root.FindChild("Dorm2F_Water_LaundryTub", true, false) as Node3D;
            if (tubNode != null)
                GD.Print($"SCENE_PROPS_READOUT Dorm2F_Water_LaundryTub pos={tubNode.GlobalPosition}");

            Node3D? bedNode = GetTree().Root.FindChild("DormBed", true, false) as Node3D;
            if (bedNode != null)
                GD.Print($"SCENE_PROPS_READOUT DormBed pos={bedNode.GlobalPosition}");
            Node3D? extBed = GetTree().Root.FindChild("ExtBed_Kenney", true, false) as Node3D;
            if (extBed != null)
                GD.Print($"SCENE_PROPS_READOUT ExtBed_Kenney pos={extBed.GlobalPosition}");

            Node3D? booth = GetTree().Root.FindChild("PhoneBooth", true, false) as Node3D;
            if (booth != null)
                GD.Print($"SCENE_PROPS_READOUT PhoneBooth pos={booth.GlobalPosition}");
            Node3D? canteen = GetTree().Root.FindChild("CanteenWindow", true, false) as Node3D;
            if (canteen != null)
                GD.Print($"SCENE_PROPS_READOUT CanteenWindow pos={canteen.GlobalPosition}");
            Node3D? bench = GetTree().Root.FindChild("Bench_2", true, false) as Node3D;
            if (bench != null)
                GD.Print($"SCENE_PROPS_READOUT Bench_2 pos={bench.GlobalPosition}");

            camera.QueueFree();
            GetTree().Quit(0);
        }

        /// <summary>机位就位 → 等两帧真实渲染 → 存图（同景多张时复用同一相机）。</summary>
        private async Task RenderAt(Camera3D camera, string fileName, Vector3 from, Vector3 at)
        {
            camera.Position = from;
            camera.LookAt(at);
            await Wait(0.15f);
            SaveShot(fileName);
        }

        private async Task Wait(float seconds)
        {
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        }

        private void SaveShot(string fileName)
        {
            string path = System.IO.Path.Combine(ShotDir, fileName);
            var image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"SCENE_PROPS_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"SCENE_PROPS_SHOT_FAILED {err}");
        }
    }
}
