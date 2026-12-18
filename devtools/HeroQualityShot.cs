using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// HQ-11 主角近景取证：固定 1.0m / 50mm 等效机位，拍正脸、三分之四侧、侧脸、
    /// 背面、全身与背包近景。只读运行态，不改存档/资产。
    ///
    /// 触发：`godot --path . -- --hero-closeup-shot`（窗口模式；headless 无渲染表面）。
    /// 为了证据稳定，运行时搭一个灰底棚：隐藏校园、冻结玩家控制与主角相机跟随，
    /// 只保留角色、三点灯、地面与背景板；不依赖出生点天气/建筑遮挡。
    /// </summary>
    public partial class HeroQualityShot : Node
    {
        private PlayerAvatar _avatar = null!;
        private Camera3D _camera = null!;
        private Vector3 _head;
        private Vector3 _feet;
        private Vector3 _forward;
        private Vector3 _right;

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--hero-closeup-shot")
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
            // 等 PlayerAvatar Build 完成、HQ GLB 实例化与首帧动画就位。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var player = GetNode<FirstPersonController>("../Player");
            _avatar = player.GetNode<PlayerAvatar>("PlayerAvatar");
            _camera = player.GetNode<Camera3D>("Camera3D");

            // 固定高画质口径：截图不跟玩家设置走，避免自动降档把阴影/SSAO 关掉。
            World.VisualQualitySettings.Current = World.VisualQuality.High;
            if (GetNodeOrNull<DirectionalLight3D>("../SunLight") is { } sun)
                World.VisualQualitySettings.ApplySun(sun);
            if (GetNodeOrNull<WorldEnvironment>("../WorldEnvironment") is { } worldEnv)
            {
                World.VisualQualitySettings.ApplyEnvironment(worldEnv.Environment);
                // 取证棚不跟天空/雾：纯色背景，避免侧后机位拍到校园天际线。
                var env = worldEnv.Environment;
                env.BackgroundMode = Environment.BGMode.Color;
                env.BackgroundColor = new Color(0.050f, 0.058f, 0.070f);
                env.AmbientLightSource = Environment.AmbientSource.Color;
                env.AmbientLightColor = new Color(0.52f, 0.58f, 0.70f);
                env.AmbientLightEnergy = 0.38f;
            }

            if (_avatar.GetNodeOrNull<OmniLight3D>("CharacterRim") is { } characterRim)
                characterRim.Visible = false;

            if (GetNodeOrNull<Node3D>("../Campus") is { } campus)
                campus.Visible = false;
            if (player.GetNodeOrNull<Node3D>("Flashlight") is { } flashlight)
                flashlight.Visible = false;

            _avatar.EnableThirdPerson(true);
            player.SetProcess(false);
            player.SetPhysicsProcess(false);
            _avatar.SetProcess(false);
            _avatar.SetPhysicsProcess(false);

            if (!_avatar.TryGetHeadWorld(out _head))
            {
                GD.PushError("HERO_CLOSEUP_FAILED head bone missing");
                GetTree().Quit(1);
                return;
            }

            _feet = _avatar.GlobalPosition;
            _forward = -_avatar.GlobalTransform.Basis.Z.Normalized();
            _right = _avatar.GlobalTransform.Basis.X.Normalized();

            BuildStudio();
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);

            // 正脸：1.0m、50mm 等效（垂直 FOV 约 39.6°），头部占画面高度 > 50%。
            await Shoot("hero-closeup-front", _head + _forward * 0.92f + _right * 0.10f,
                _head + _forward * 0.06f + Vector3.Up * 0.045f, 39.6f);
            // 三分之四侧：看鼻梁/眼窝的立体关系。
            await Shoot("hero-closeup-three-quarter",
                _head + _forward * 0.82f + _right * 0.42f + Vector3.Up * 0.02f,
                _head + _forward * 0.04f + Vector3.Up * 0.04f, 39.6f);
            // 侧脸：查颈缝、发际、耳侧和鼻型。
            await Shoot("hero-closeup-side", _head + _right * 0.95f + _forward * 0.05f,
                _head + _forward * 0.02f, 39.6f);
            // 背面：查发尾、背包包覆与肩带。
            await Shoot("hero-closeup-back", _head - _forward * 0.92f + _right * 0.08f,
                _head - _forward * 0.04f + Vector3.Up * 0.02f, 39.6f);

            // 全身：脚底到头顶完整入画，查比例、鞋、裤脚。
            await Shoot("hero-full-body", _feet + _forward * 3.1f + Vector3.Up * 1.02f,
                _feet + Vector3.Up * 0.88f, 38f);
            // 背包近景：从右后上方看包体、肩带和腰线关系。
            await Shoot("hero-backpack-closeup",
                _feet + _forward * -0.78f + _right * 0.48f + Vector3.Up * 1.42f,
                _feet + Vector3.Up * 1.08f, 42f);

            GetTree().Quit(0);
        }

        private void BuildStudio()
        {
            var studio = new Node3D { Name = "HeroStudio" };
            AddChild(studio);

            // 地面：脚底高度，暖灰哑光，接住脚底阴影。
            var floor = new MeshInstance3D
            {
                Name = "HeroFloor",
                Mesh = new PlaneMesh { Size = new Vector2(8f, 8f) },
                Position = _feet + Vector3.Up * -0.002f,
            };
            floor.MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.16f, 0.17f, 0.19f),
                Roughness = 0.92f,
                Metallic = 0f,
            };
            studio.AddChild(floor);

            // 封闭球幕：所有机位背后都是同一种深灰，不会拍到天空/校园边缘。
            var dome = new MeshInstance3D
            {
                Name = "HeroDome",
                Mesh = new SphereMesh { Radius = 7f, Height = 14f, RadialSegments = 48, Rings = 24 },
                Position = _head,
            };
            dome.MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(0.055f, 0.064f, 0.077f),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            studio.AddChild(dome);

            // 主光：左前上方，暖中性；只负责五官体积。
            studio.AddChild(new DirectionalLight3D
            {
                Name = "HeroKey",
                RotationDegrees = new Vector3(-32f, -38f, 0f),
                LightColor = new Color(1f, 0.955f, 0.91f),
                LightEnergy = 1.25f,
                ShadowEnabled = true,
                DirectionalShadowMaxDistance = 8f,
            });
            // 补光：右前方冷灰，提暗部，不压掉鼻影。
            var fill = new OmniLight3D
            {
                Name = "HeroFill",
                Position = _head + _forward * 1.1f + _right * 1.15f + Vector3.Up * 0.05f,
                LightColor = new Color(0.62f, 0.72f, 0.90f),
                LightEnergy = 1.15f,
                OmniRange = 3.2f,
                ShadowEnabled = false,
            };
            studio.AddChild(fill);
            // 轮廓光：后上方，勾发丝和肩线。
            var rim = new OmniLight3D
            {
                Name = "HeroRim",
                Position = _head - _forward * 0.85f + _right * 0.7f + Vector3.Up * 0.55f,
                LightColor = new Color(0.80f, 0.86f, 1.0f),
                LightEnergy = 1.6f,
                OmniRange = 2.8f,
                ShadowEnabled = false,
            };
            studio.AddChild(rim);
        }

        private async Task Shoot(string name, Vector3 cameraPosition, Vector3 lookAt, float fov)
        {
            _camera.GlobalPosition = cameraPosition;
            _camera.LookAt(lookAt, Vector3.Up);
            _camera.Fov = fov;
            _camera.Current = true;
            _camera.MakeCurrent();

            // 等两帧，确保相机变换与动画姿态都进了这一帧的 viewport。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RenderingServer.ForceDraw();
            var image = GetViewport().GetTexture().GetImage();
            string path = ReportPaths.ShotFile($"{name}.png");
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"HERO_CLOSEUP_SHOT {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"HERO_CLOSEUP_FAILED {name} {err}");
        }
    }
}
