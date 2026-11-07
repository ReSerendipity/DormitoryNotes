using System.Threading.Tasks;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// 场景几何复刻批实拍验收：窗口模式真实渲染，一拍一件新构件
    /// （立面细件 / 墙外环带+电线杆 / 广场分层 / 门卫室内外 / 教学楼前步道）。
    /// 触发：`godot --path <repo> -- --p2g-shot`（--p2w-shot/--p1f-shot 同款门控先例）。
    /// 纪律：只读取景，不改几何、不改昼夜曲线。
    /// </summary>
    public partial class P2GeometryScreenshot : Node
    {
        private const string ShotDir = "C:\\Users\\user\\TODO\\reports\\scene-geometry-batch";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p2g-shot")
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

            var camera = new Camera3D { Name = "P2gShotCamera", Current = true };
            AddChild(camera);

            // 1) 教学楼立面细件：门头压梁 + 楼名匾 + 勒脚 + 女儿墙
            camera.Position = new Vector3(-14, 2.2f, -44.5f);
            camera.LookAt(new Vector3(-14, 4.6f, -54));
            await Wait(0.4f);
            SaveShot("facade-teaching.png");

            // 2) 宿舍立面细件：门头雨棚 + 楼名匾 + 女儿墙/压顶
            camera.Position = new Vector3(16, 2.4f, -64);
            camera.LookAt(new Vector3(16, 5.6f, -79));
            await Wait(0.4f);
            SaveShot("facade-dorm.png");

            // 2b) 屋顶轮廓近观：从楼顶外侧俯看女儿墙与压顶整圈
            camera.Position = new Vector3(-4, 11.4f, -42);
            camera.LookAt(new Vector3(-14, 9.7f, -57));
            await Wait(0.4f);
            SaveShot("roof-parapet.png");

            // 3) 墙外环带 + 电线杆（西带）：土带/踩踏路/杂草/碎石与六杆天际线
            camera.Position = new Vector3(-53, 4.5f, -20);
            camera.LookAt(new Vector3(-68, 2.6f, -45));
            await Wait(0.4f);
            SaveShot("outside-ring-poles.png");

            // 4) 广场三层环盘：散水 / 压边环 / 内盘（俯视读出层序）
            camera.Position = new Vector3(16, 7.5f, -53);
            camera.LookAt(new Vector3(16, 0.1f, -70));
            await Wait(0.4f);
            SaveShot("plaza-terrazzo.png");

            // 5) 教学楼前步道：贴门前横铺
            camera.Position = new Vector3(-14, 2.6f, -42);
            camera.LookAt(new Vector3(-14, 0.2f, -53));
            await Wait(0.4f);
            SaveShot("path-teaching.png");

            // 6) 门卫室外景：北面门洞（敞开门扇在外侧）
            camera.Position = new Vector3(12, 2.3f, -10.5f);
            camera.LookAt(new Vector3(12.4f, 1.3f, -4.4f));
            await Wait(0.4f);
            SaveShot("guardroom-outside.png");

            // 7) 门卫室内景：从室内看门洞（可进入空间的内侧读感）
            camera.Position = new Vector3(11.4f, 1.65f, -2.0f);
            camera.LookAt(new Vector3(13.0f, 1.1f, -4.55f));
            await Wait(0.4f);
            SaveShot("guardroom-inside.png");

            // 8) 湖南岸远看：主路尽头收在岸前、湖面与南岸台阶
            camera.Position = new Vector3(0, 2.4f, -76);
            camera.LookAt(new Vector3(-6, 0.5f, -100));
            await Wait(0.4f);
            SaveShot("lake-far.png");

            // 9) 近水驳岸与汀步：湿痕带 / 石圈 / 三级入水台阶
            camera.Position = new Vector3(-1.0f, 1.25f, -83.5f);
            camera.LookAt(new Vector3(-6, 0.32f, -88.6f));
            await Wait(0.4f);
            SaveShot("lake-shore-steps.png");

            // 10) 湖心阻挡边界：站在岸前读可达边界（实体盒 + LakeZone 入区半径）
            camera.Position = new Vector3(-6, 1.4f, -85.5f);
            camera.LookAt(new Vector3(-6, 0.7f, -92));
            await Wait(0.4f);
            SaveShot("lake-block-boundary.png");
            var lake = GetTree().Root.FindChild("Lake", true, false) as Node3D;
            var blocker = GetTree().Root.FindChild("LakeWaterZone", true, false) as Node3D;
            var zone = GetTree().Root.FindChild("LakeZoneArea", true, false) as Node3D;
            if (lake != null && blocker != null && zone != null)
            {
                GD.Print($"LAKE_BOUNDARY_READOUT center={lake.GlobalPosition} " +
                         $"blocker_south_z={blocker.GlobalPosition.Z + 11f:F1} " +
                         $"zone_edge_z={zone.GlobalPosition.Z + 11f:F1} " +
                         $"nearest_stand_z≈{zone.GlobalPosition.Z + 11.35f:F1}" +
                         "（区域边=实体盒面：两读数应重合，差≤0.3m；入区即被 LakeZone 冲回岸）");
            }

            // 11) 宿舍 1F 门厅低头视角（终版复验 #6）：地面应是水磨石室内地板面，不是草地
            camera.Position = new Vector3(16, 1.65f, -80.6f);
            camera.LookAt(new Vector3(16, 0.01f, -82.3f));
            await Wait(0.4f);
            SaveShot("dorm1f-hall-floor.png");

            // 12) 宿舍 1F 楼梯前室低头：同一块 1F 地板面延伸到前室
            camera.Position = new Vector3(9.75f, 1.65f, -83.0f);
            camera.LookAt(new Vector3(10.4f, 0.01f, -83.35f));
            await Wait(0.3f);
            SaveShot("dorm1f-vestibule-floor.png");

            // 13) 2F 走廊低头：与 1F 门厅同俯角（视高 1.65、前视 1.7m），便于并置比对水磨石口径
            camera.Position = new Vector3(16, 4.65f, -82.5f);
            camera.LookAt(new Vector3(16, 3.01f, -84.2f));
            await Wait(0.3f);
            SaveShot("dorm2f-corridor-floor.png");

            // 14) 203 房低头：既有楼板面
            camera.Position = new Vector3(23.2f, 4.65f, -85.6f);
            camera.LookAt(new Vector3(23.2f, 3.01f, -87.3f));
            await Wait(0.3f);
            SaveShot("dorm2f-room203-floor.png");

            // 15) 水房低头：既有楼板面
            camera.Position = new Vector3(23, 4.65f, -80.0f);
            camera.LookAt(new Vector3(23, 3.01f, -81.3f));
            await Wait(0.3f);
            SaveShot("dorm2f-waterroom-floor.png");

            // 16) 教学楼 1F 门厅低头：同类漏底一并补（同一 1F 水磨石面）
            camera.Position = new Vector3(-14, 1.65f, -54.8f);
            camera.LookAt(new Vector3(-14, 0.01f, -56.4f));
            await Wait(0.3f);
            SaveShot("teach1f-hall-floor.png");

            // 17) D16 贴图落地证据：南门+主干道（CC0 Asphalt009 面层 / Concrete030 门柱）
            camera.Position = new Vector3(7.5f, 2.4f, 7.5f);
            camera.LookAt(new Vector3(0, 0.8f, -8));
            await Wait(0.4f);
            SaveShot("cc0-road-gate.png");

            // 18) D16 贴图落地证据：2F 水房墙裙（CC0 Tiles038）
            // 机位须在 2F 楼面（y=3.0）之上；原机位 y=2.35 落在 1F 门厅，拍到的是 1F 水磨石地面，
            // 与文件名/验收报告所称「2F 水房墙裙」不符。改为房内看西侧墙裙（无家具遮挡）。
            camera.Position = new Vector3(22.3f, 4.3f, -81.0f);
            camera.LookAt(new Vector3(20.45f, 3.6f, -81.0f));
            await Wait(0.35f);
            SaveShot("cc0-washroom-tile.png");

            camera.QueueFree();
            GetTree().Quit(0);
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
                ? $"P2G_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P2G_SHOT_FAILED {err}");
        }
    }
}
