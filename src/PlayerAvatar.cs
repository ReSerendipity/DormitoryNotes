using System.Linq;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// M3：第三人称越肩机位的自建主角（纯基元拼装，零资产）。
    /// 默认隐藏（第一人称玩法不变）；只有显式 EnableThirdPerson(true) 或
    /// 启动参数 --third-person 时才显示并把相机拉到背后 3m。
    /// </summary>
    public partial class PlayerAvatar : Node3D
    {
        private FirstPersonController _owner = null!;
        private Camera3D _camera = null!;
        private Node3D _legL = null!, _legR = null!, _armL = null!, _armR = null!, _torso = null!;
        private float _time;
        private bool _third;

        public static PlayerAvatar? Attach(FirstPersonController owner)
        {
            var existing = owner.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (existing != null)
            {
                return existing;
            }

            var avatar = new PlayerAvatar { Name = "PlayerAvatar" };
            owner.AddChild(avatar);
            avatar.Build(owner);
            if (OS.GetCmdlineUserArgs().Contains("--third-person"))
            {
                avatar.EnableThirdPerson(true);
            }
            return avatar;
        }

        private void Build(FirstPersonController owner)
        {
            _owner = owner;
            _camera = owner.GetNode<Camera3D>("Camera3D");

            // 胶囊中心在 y=0.85，脚底在 -0.85：本节点原点放在脚底
            Position = new Vector3(0f, -0.85f, 0f);

            var skin = GeometryKit.Solid("AvatarSkin", new Color(0.86f, 0.74f, 0.65f));
            var jacket = GeometryKit.Solid("AvatarJacket", new Color(0.86f, 0.855f, 0.84f));
            var jacketDark = GeometryKit.Solid("AvatarJacketDark", new Color(0.16f, 0.18f, 0.24f));
            var pants = GeometryKit.Solid("AvatarPants", new Color(0.14f, 0.15f, 0.19f));
            var shoe = GeometryKit.Solid("AvatarShoe", new Color(0.92f, 0.92f, 0.90f));
            var hair = GeometryKit.Solid("AvatarHair", new Color(0.075f, 0.065f, 0.060f));
            var bag = GeometryKit.Solid("AvatarBag", new Color(0.10f, 0.11f, 0.14f));
            var strap = GeometryKit.Solid("AvatarStrap", new Color(0.05f, 0.055f, 0.065f));

            // 腿（大腿+小腿合并成一根胶囊，走路摆动）
            _legL = Limb("LegL", new Vector3(-0.105f, 0.46f, 0f), 0.44f, 0.105f, pants);
            _legR = Limb("LegR", new Vector3(0.105f, 0.46f, 0f), 0.44f, 0.105f, pants);
            AddChild(_legL);
            AddChild(_legR);
            AddChild(Box("ShoeL", new Vector3(0.14f, 0.07f, 0.26f), new Vector3(-0.105f, 0.035f, -0.03f), shoe));
            AddChild(Box("ShoeR", new Vector3(0.14f, 0.07f, 0.26f), new Vector3(0.105f, 0.035f, -0.03f), shoe));

            // 躯干（校服外套：浅色主体 + 深色侧片）
            _torso = new Node3D { Name = "Torso" };
            AddChild(_torso);
            _torso.AddChild(Box("Chest", new Vector3(0.44f, 0.52f, 0.26f), new Vector3(0f, 0.98f, 0f), jacket));
            _torso.AddChild(Box("SideL", new Vector3(0.07f, 0.50f, 0.24f), new Vector3(-0.215f, 0.97f, 0f), jacketDark));
            _torso.AddChild(Box("SideR", new Vector3(0.07f, 0.50f, 0.24f), new Vector3(0.215f, 0.97f, 0f), jacketDark));
            _torso.AddChild(Box("Collar", new Vector3(0.30f, 0.06f, 0.22f), new Vector3(0f, 1.24f, 0f), jacketDark));
            _torso.AddChild(Box("Hem", new Vector3(0.46f, 0.10f, 0.27f), new Vector3(0f, 0.72f, 0f), jacketDark));

            // 双肩包（参考图里最抢眼的道具）：包体 + 顶盖 + 两条肩带
            _torso.AddChild(Box("Bag", new Vector3(0.34f, 0.42f, 0.20f), new Vector3(0f, 0.97f, 0.19f), bag));
            _torso.AddChild(Box("BagLid", new Vector3(0.35f, 0.10f, 0.21f), new Vector3(0f, 1.16f, 0.19f), bag));
            _torso.AddChild(Box("BagStrapL", new Vector3(0.055f, 0.40f, 0.03f), new Vector3(-0.15f, 1.02f, -0.135f), strap));
            _torso.AddChild(Box("BagStrapR", new Vector3(0.055f, 0.40f, 0.03f), new Vector3(0.15f, 1.02f, -0.135f), strap));

            // 手臂（袖子浅色、袖口深色）
            _armL = Limb("ArmL", new Vector3(-0.265f, 0.96f, 0f), 0.50f, 0.082f, jacket);
            _armR = Limb("ArmR", new Vector3(0.265f, 0.96f, 0f), 0.50f, 0.082f, jacket);
            AddChild(_armL);
            AddChild(_armR);

            // 头 + 短发（bob：后脑厚、两侧垂到下颌）
            AddChild(Sphere("Head", new Vector3(0.25f, 0.28f, 0.24f), new Vector3(0f, 1.46f, 0f), skin));
            AddChild(Sphere("HairTop", new Vector3(0.28f, 0.22f, 0.27f), new Vector3(0f, 1.53f, 0.01f), hair));
            AddChild(Box("HairBack", new Vector3(0.26f, 0.26f, 0.14f), new Vector3(0f, 1.40f, 0.10f), hair));
            AddChild(Box("HairSideL", new Vector3(0.05f, 0.24f, 0.10f), new Vector3(-0.125f, 1.40f, 0.03f), hair));
            AddChild(Box("HairSideR", new Vector3(0.05f, 0.24f, 0.10f), new Vector3(0.125f, 1.40f, 0.03f), hair));
            AddChild(Box("Neck", new Vector3(0.09f, 0.08f, 0.09f), new Vector3(0f, 1.30f, 0f), skin));

            Visible = false;
        }

        private Node3D Limb(string name, Vector3 pos, float height, float radius, Material mat)
        {
            var pivot = new Node3D { Name = name, Position = pos };
            pivot.AddChild(GeometryKit.Cylinder(name + "_Mesh", height, radius * 2f, Vector3.Zero, mat));
            return pivot;
        }

        private static MeshInstance3D Box(string name, Vector3 size, Vector3 pos, Material mat)
            => GeometryKit.Box(name, size, pos, mat);

        private static MeshInstance3D Sphere(string name, Vector3 size, Vector3 pos, Material mat)
            => GeometryKit.Sphere(name, size, pos, mat);

        public void EnableThirdPerson(bool on)
        {
            _third = on;
            Visible = on;
            if (on)
            {
                _camera.Position = new Vector3(0f, 0.62f, 3.0f);
                _camera.Rotation = new Vector3(-0.06f, 0f, 0f);
                _camera.Fov = 55f;
            }
            else
            {
                _camera.Position = new Vector3(0f, 1.62f, 0f);
                _camera.Rotation = Vector3.Zero;
                _camera.Fov = 70f;
            }
        }

        public bool ThirdPerson => _third;

        public override void _Process(double delta)
        {
            if (!_third)
            {
                return;
            }

            float speed = new Vector2(_owner.Velocity.X, _owner.Velocity.Z).Length();
            _time += (float)delta * (4.6f + speed * 0.9f);
            float amp = Mathf.Min(0.55f, speed / 6f);
            float swing = Mathf.Sin(_time) * amp;

            _legL.Rotation = new Vector3(swing, 0f, 0f);
            _legR.Rotation = new Vector3(-swing, 0f, 0f);
            _armL.Rotation = new Vector3(-swing * 0.8f, 0f, 0f);
            _armR.Rotation = new Vector3(swing * 0.8f, 0f, 0f);
            _torso.Position = new Vector3(0f, Mathf.Abs(Mathf.Cos(_time)) * 0.02f * amp * 10f, 0f);
        }
    }
}
