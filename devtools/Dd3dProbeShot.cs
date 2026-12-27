using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// EXT-01（2026-12-27）Debug Draw 3D 接入取证：`--dd3d-shot`（dev-only，窗口模式）。
    /// 自建最小 3D 场景（相机 / 平行光 / 地面 / 盒-球-胶囊三件实体），通过
    /// addons/debug_draw_3d 的 C# API（native_api/cs/dd3d_cs_api.generated.cs，由 devtools 工程
    /// 单独编译，主/Release 程序集排除）画线框盒 / 球 / 胶囊 / 箭头 / 折线 / 3D 文字；存图并打印
    /// DD3D_SHOT_SAVED。只进 Debug devtools 程序集：Release / 导出不带。
    /// </summary>
    public partial class Dd3dProbeShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--dd3d-shot")
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            if (!IsRequested())
            {
                QueueFree();
                return;
            }
            _ = Run();
        }

        private async Task Run()
        {
            var world = new Node3D { Name = "Dd3dProbeWorld" };
            AddChild(world);

            world.AddChild(new WorldEnvironment
            {
                Environment = new Environment
                {
                    BackgroundMode = Environment.BGMode.Color,
                    BackgroundColor = new Color(0.055f, 0.07f, 0.095f),
                    AmbientLightSource = Environment.AmbientSource.Color,
                    AmbientLightColor = new Color(0.55f, 0.6f, 0.68f),
                    AmbientLightEnergy = 0.55f,
                },
            });
            world.AddChild(new DirectionalLight3D
            {
                RotationDegrees = new Vector3(-46f, 32f, 0f),
                LightEnergy = 1.15f,
                ShadowEnabled = true,
            });

            var cam = new Camera3D { Position = new Vector3(3.3f, 2.3f, 4.4f), Fov = 52f, Current = true };
            world.AddChild(cam);
            cam.LookAt(new Vector3(0f, 0.75f, 0f));

            Material solid = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.52f, 0.57f, 0.64f),
                Roughness = 0.85f,
            };
            var boxPos = new Vector3(-1.45f, 0.6f, 0f);
            var spherePos = new Vector3(0f, 0.55f, 0f);
            var capsulePos = new Vector3(1.45f, 0.78f, 0f);
            world.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(1.2f, 1.2f, 1.2f) },
                MaterialOverride = solid,
                Position = boxPos,
            });
            world.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.55f, Height = 1.1f },
                MaterialOverride = solid,
                Position = spherePos,
            });
            world.AddChild(new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.36f, Height = 1.55f },
                MaterialOverride = solid,
                Position = capsulePos,
            });
            world.AddChild(new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(9f, 6f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.14f, 0.165f, 0.2f),
                    Roughness = 0.95f,
                },
            });

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            DebugDraw3D.ClearAll();
            const float hold = 10f; // 覆盖拍图前等待；到时随进程退出
            Color yellow = new(1f, 0.86f, 0.28f);
            Color cyan = new(0.35f, 0.88f, 1f);
            Color magenta = new(1f, 0.42f, 0.72f);
            Color green = new(0.45f, 0.95f, 0.55f);

            // 1) 盒线框（居中，略放大 8cm 包住实体）
            DebugDraw3D.DrawBox(boxPos, Quaternion.Identity, new Vector3(1.28f, 1.28f, 1.28f), yellow, true, hold);
            // 2) 球线框 + 球心十字轴
            DebugDraw3D.DrawSphere(spherePos, 0.61f, cyan, hold);
            DebugDraw3D.DrawPosition(new Transform3D(Basis.Identity, spherePos), cyan, hold);
            // 3) 胶囊线框（竖直）
            DebugDraw3D.DrawCapsule(capsulePos, Quaternion.Identity, 0.40f, 1.55f, magenta, hold);
            // 4) 箭头 + 折线路径 + 两枚 3D 文字
            DebugDraw3D.DrawArrow(new Vector3(-2.6f, 0.05f, 1.5f), new Vector3(-0.9f, 0.05f, 1.5f), green, 0.18f, true, hold);
            DebugDraw3D.DrawLine(new Vector3(-0.6f, 0.05f, 1.5f), new Vector3(1.2f, 0.05f, 1.5f), yellow, hold);
            DebugDraw3D.DrawLine(new Vector3(1.2f, 0.05f, 1.5f), new Vector3(1.2f, 0.05f, -0.4f), yellow, hold);
            DebugDraw3D.DrawLine(new Vector3(1.2f, 0.05f, -0.4f), new Vector3(2.6f, 0.05f, -0.4f), yellow, hold);
            DebugDraw3D.DrawText(new Vector3(-1.45f, 1.45f, 0f), "BOX", 40, yellow, hold);
            DebugDraw3D.DrawText(new Vector3(1.45f, 1.85f, 0f), "CAPSULE", 40, magenta, hold);

            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);

            string fileName = "dd3d-probe.png";
            string path = ReportPaths.ShotFile(fileName);
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--shot-dir="))
                {
                    string dir = arg.Substring("--shot-dir=".Length);
                    System.IO.Directory.CreateDirectory(dir);
                    path = System.IO.Path.Combine(dir, fileName);
                }
            }

            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print($"DD3D_CALL_ENABLED {InternalDD3DApiLoaderUtils_.IsCallEnabled}");
            GD.Print(err == Error.Ok ? $"DD3D_SHOT_SAVED {path}" : $"DD3D_SHOT_FAILED {err}");
            GetTree().Quit(err == Error.Ok ? 0 : 1);
        }
    }
}