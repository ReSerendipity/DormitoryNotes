using System.Collections.Generic;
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
        private bool _poseLocked;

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

            if (TryLoadMvpModel())
            {
                Visible = false;
                return;
            }

            _procedural = true;
            var skin = GeometryKit.Solid("AvatarSkin", new Color(0.88f, 0.76f, 0.66f));
            var jacket = GeometryKit.Solid("AvatarJacket", new Color(0.80f, 0.80f, 0.78f));
            var jacketDark = GeometryKit.Solid("AvatarJacketDark", new Color(0.11f, 0.13f, 0.20f));
            var pants = GeometryKit.Solid("AvatarPants", new Color(0.10f, 0.12f, 0.18f));
            var shoe = GeometryKit.Solid("AvatarShoe", new Color(0.90f, 0.90f, 0.88f));
            var hair = GeometryKit.Solid("AvatarHair", new Color(0.055f, 0.048f, 0.045f));
            var hairWarm = GeometryKit.Solid("AvatarHairWarm", new Color(0.16f, 0.11f, 0.08f));
            var bag = GeometryKit.Solid("AvatarBag", new Color(0.075f, 0.085f, 0.11f));
            var strap = GeometryKit.Solid("AvatarStrap", new Color(0.05f, 0.055f, 0.07f));
            var piping = GeometryKit.Solid("AvatarPiping", new Color(0.86f, 0.85f, 0.82f));

            // 腿（髋 0.80 → 脚踝 0.08，走路绕髋摆动；不能悬空，否则近景一眼假）
            _legL = Limb("LegL", new Vector3(-0.105f, 0.80f, 0f), 0.72f, 0.10f, pants, -0.36f);
            _legR = Limb("LegR", new Vector3(0.105f, 0.80f, 0f), 0.72f, 0.10f, pants, -0.36f);
            AddChild(_legL);
            AddChild(_legR);
            AddChild(Box("ShoeL", new Vector3(0.13f, 0.07f, 0.25f), new Vector3(-0.105f, 0.035f, -0.04f), shoe));
            AddChild(Box("ShoeR", new Vector3(0.13f, 0.07f, 0.25f), new Vector3(0.105f, 0.035f, -0.04f), shoe));

            // 躯干（校服外套：浅灰主体 + 深色肩部/侧片 + 白滚边）
            _torso = new Node3D { Name = "Torso" };
            AddChild(_torso);
            _torso.AddChild(Box("Chest", new Vector3(0.42f, 0.50f, 0.25f), new Vector3(0f, 1.00f, 0f), jacket));
            _torso.AddChild(Box("Shoulder", new Vector3(0.47f, 0.10f, 0.26f), new Vector3(0f, 1.21f, 0f), jacketDark));
            _torso.AddChild(Box("SideL", new Vector3(0.06f, 0.48f, 0.23f), new Vector3(-0.205f, 0.99f, 0f), jacketDark));
            _torso.AddChild(Box("SideR", new Vector3(0.06f, 0.48f, 0.23f), new Vector3(0.205f, 0.99f, 0f), jacketDark));
            _torso.AddChild(Box("Collar", new Vector3(0.24f, 0.05f, 0.20f), new Vector3(0f, 1.26f, 0f), jacketDark));
            _torso.AddChild(Box("Hem", new Vector3(0.43f, 0.09f, 0.26f), new Vector3(0f, 0.74f, 0f), jacketDark));
            _torso.AddChild(Box("HemPiping", new Vector3(0.44f, 0.02f, 0.265f), new Vector3(0f, 0.785f, 0f), piping));

            // 双肩包（参考图最抢眼的道具）：包体 + 顶盖 + 前袋 + 两侧袋 + 双肩带
            _torso.AddChild(Box("Bag", new Vector3(0.40f, 0.50f, 0.22f), new Vector3(0f, 0.98f, 0.19f), bag));
            _torso.AddChild(Box("BagLid", new Vector3(0.42f, 0.09f, 0.24f), new Vector3(0f, 1.21f, 0.19f), bag));
            _torso.AddChild(Box("BagPocket", new Vector3(0.29f, 0.24f, 0.06f), new Vector3(0f, 0.88f, 0.31f), bag));
            _torso.AddChild(Box("BagPocketLip", new Vector3(0.31f, 0.04f, 0.07f), new Vector3(0f, 1.00f, 0.31f), strap));
            _torso.AddChild(Box("BagSideL", new Vector3(0.07f, 0.22f, 0.13f), new Vector3(-0.225f, 0.86f, 0.18f), bag));
            _torso.AddChild(Box("BagSideR", new Vector3(0.07f, 0.22f, 0.13f), new Vector3(0.225f, 0.86f, 0.18f), bag));
            _torso.AddChild(Box("BagStrapL", new Vector3(0.06f, 0.40f, 0.03f), new Vector3(-0.14f, 1.05f, -0.135f), strap));
            _torso.AddChild(Box("BagStrapR", new Vector3(0.06f, 0.40f, 0.03f), new Vector3(0.14f, 1.05f, -0.135f), strap));
            _torso.AddChild(Box("BagStrapTopL", new Vector3(0.06f, 0.16f, 0.20f), new Vector3(-0.14f, 1.25f, 0.04f), strap));
            _torso.AddChild(Box("BagStrapTopR", new Vector3(0.06f, 0.16f, 0.20f), new Vector3(0.14f, 1.25f, 0.04f), strap));

            // 手臂（深色袖子 + 白袖口，参考图的校服是深袖浅身）
            _armL = Limb("ArmL", new Vector3(-0.255f, 1.22f, 0f), 0.50f, 0.075f, jacketDark, -0.25f);
            _armR = Limb("ArmR", new Vector3(0.255f, 1.22f, 0f), 0.50f, 0.075f, jacketDark, -0.25f);
            AddChild(_armL);
            AddChild(_armR);
            _armL.AddChild(GeometryKit.Cylinder("CuffL", 0.07f, 0.165f, new Vector3(0f, -0.46f, 0f), piping));
            _armR.AddChild(GeometryKit.Cylinder("CuffR", 0.07f, 0.165f, new Vector3(0f, -0.46f, 0f), piping));

            // 头 + 短发（bob：后脑到下颌，脖子露出，发梢带暖色挑染）
            AddChild(Sphere("Head", new Vector3(0.235f, 0.27f, 0.225f), new Vector3(0f, 1.46f, 0f), skin));
            AddChild(Sphere("HairTop", new Vector3(0.265f, 0.19f, 0.255f), new Vector3(0f, 1.545f, 0.005f), hair));
            AddChild(Box("HairBack", new Vector3(0.245f, 0.19f, 0.11f), new Vector3(0f, 1.44f, 0.095f), hair));
            AddChild(Box("HairSideL", new Vector3(0.045f, 0.17f, 0.095f), new Vector3(-0.118f, 1.435f, 0.025f), hair));
            AddChild(Box("HairSideR", new Vector3(0.045f, 0.17f, 0.095f), new Vector3(0.118f, 1.435f, 0.025f), hair));
            AddChild(Box("HairTipL", new Vector3(0.08f, 0.09f, 0.07f), new Vector3(-0.075f, 1.345f, 0.065f), hairWarm));
            AddChild(Box("HairTipR", new Vector3(0.08f, 0.09f, 0.07f), new Vector3(0.075f, 1.345f, 0.065f), hairWarm));
            AddChild(Box("Neck", new Vector3(0.085f, 0.10f, 0.085f), new Vector3(0f, 1.305f, 0.015f), skin));

            Visible = false;
        }

        private bool _procedural;

        /// <summary>M3-MVP：优先加载 Blender 资产 avatar_mvp.glb（找不到才退回基元替身）。</summary>
        private bool TryLoadMvpModel()
        {
            const string path = "res://assets/art/avatar_mvp.glb";
            if (!ResourceLoader.Exists(path))
            {
                return false;
            }
            var packed = ResourceLoader.Load<PackedScene>(path);
            if (packed == null)
            {
                return false;
            }
            var model = packed.Instantiate() as Node3D;
            if (model == null)
            {
                return false;
            }
            model.Name = "MvpModel";
            model.RotationDegrees = new Vector3(0f, 180f, 0f); // Blender -Y 朝前 → Godot -Z 朝前
            AddChild(model);
            _legL = model.FindChild("LegL", true, false) as Node3D;
            _legR = model.FindChild("LegR", true, false) as Node3D;
            _armL = model.FindChild("ArmL", true, false) as Node3D;
            _armR = model.FindChild("ArmR", true, false) as Node3D;
            if (_legL == null || _legR == null || _armL == null || _armR == null)
            {
                model.QueueFree();
                return false;
            }
            _torso = model;
            // M7U：M7Q 把整顶发帽放大 14% 后把 59 束 HairLock 全吞进帽壳，背面变成
            // 一整块光滑“头盔”。改为只横向 4%、纵向 3%，让发束重新露出轮廓；
            // 耳朵已在下面按名字隐藏，不再需要靠发帽遮耳。
            if (model.FindChild("HairCap", true, false) is Node3D hairCap)
                hairCap.Scale = new Vector3(1.04f, 1.00f, 1.03f);
            // 参考图的短发把耳朵完全盖住；GLB 的耳片在低模头上是一块肉色圆片，
            // 直接从渲染里关掉，后脑由 HairCap/HairLock 兜底，不会露洞。
            foreach (var ear in model.FindChildren("*", "MeshInstance3D", true, false)
                         .OfType<MeshInstance3D>())
            {
                if (ear.Name.ToString().StartsWith("Ear"))
                    ear.Visible = false;
            }

            // 角色自阴影在低角度夕阳下会产生密集噪点（颈部/裤腿/手背）。
            // 角色本体不投自阴影，地面补一张椭圆软阴影贴片。
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                mesh.Layers = 4; // 第 3 层给太阳/角色轮廓光；世界暖填光排除此层
            }
            AddBlobShadow();
            AddRimLight();
            ApplyHairRim(model);
            ApplyUniformPalette(model);
            return true;
        }

        private Node3D Limb(string name, Vector3 pos, float height, float radius, Material mat, float centerOffset = 0f)
        {
            var pivot = new Node3D { Name = name, Position = pos };
            pivot.AddChild(GeometryKit.Cylinder(name + "_Mesh", height, radius * 2f, new Vector3(0f, centerOffset, 0f), mat));
            return pivot;
        }

        private static MeshInstance3D Box(string name, Vector3 size, Vector3 pos, Material mat)
            => GeometryKit.Box(name, size, pos, mat);

        private static MeshInstance3D Sphere(string name, Vector3 size, Vector3 pos, Material mat)
            => GeometryKit.Sphere(name, size, pos, mat);

        /// <summary>头发材质加边缘光，避免黄昏下变成一整块黑头盔。</summary>
        private static void ApplyHairRim(Node3D model)
        {
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                if (!mesh.Name.ToString().StartsWith("Hair"))
                {
                    continue;
                }
                int surfaces = mesh.Mesh.GetSurfaceCount();
                for (int i = 0; i < surfaces; i++)
                {
                    if (mesh.GetActiveMaterial(i) is not StandardMaterial3D mat)
                    {
                        continue;
                    }
                    var copy = (StandardMaterial3D)mat.Duplicate();
                    copy.RimEnabled = true;
                    copy.Rim = 0.10f;
                    copy.RimTint = 0.14f;
                    // 参考图的短发有细窄高光带；给发壳/发束加各向异性反射，
                    // 低模也能读成“发丝”而不是一整块哑光橡皮。M7X：再压低高光，
                    // 避免黄昏暖光在发侧烧成一条金色月牙。
                    copy.Roughness = 0.82f;
                    copy.Metallic = 0.0f;
                    copy.AnisotropyEnabled = true;
                    copy.Anisotropy = 0.04f;
                    mesh.SetSurfaceOverrideMaterial(i, copy);
                }
            }
        }

        /// <summary>
        /// 参考图校服：外套躯干是中灰、袖子是浅灰白、领口/背带保持藏青。
        /// GLB 的 baseColorFactor 在导入链上不能稳定压暗躯干，这里按材质名复制并覆写。
        /// </summary>
        private static void ApplyUniformPalette(Node3D model)
        {
            var own = new Dictionary<string, StandardMaterial3D>();
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                if (mesh.Mesh == null)
                    continue;
                int surfaces = mesh.Mesh.GetSurfaceCount();
                for (int i = 0; i < surfaces; i++)
                {
                    if (mesh.GetActiveMaterial(i) is not StandardMaterial3D mat)
                        continue;
                    string key = mat.ResourceName;
                    string meshName = mesh.Name.ToString();
                    // 鞋和背带跟外套共用材质，但参考图里鞋是深灰、背带是近黑，
                    // 按网格名分流出独立材质键，避免把整件外套一起压黑。
                    if (meshName is "LegL_Shoe" or "LegR_Shoe")
                        key = "MvpShoe";
                    else if (meshName.StartsWith("BagStrap") || meshName == "ChestStrap")
                        key = "MvpBagStrap";
                    else if (meshName is "ArmL_Mesh" or "ArmR_Mesh")
                        key = "MvpNavy";
                    if (!own.TryGetValue(key, out var copy))
                    {
                        copy = (StandardMaterial3D)mat.Duplicate();
                        switch (key)
                        {
                            case "MvpJacket":
                                copy.AlbedoColor = new Color(0.34f, 0.37f, 0.42f);
                                copy.Roughness = 0.94f;
                                break;
                            case "MvpNavy":
                                copy.AlbedoColor = new Color(0.085f, 0.10f, 0.15f);
                                break;
                            case "MvpHair":
                                copy.AlbedoColor = new Color(0.030f, 0.028f, 0.030f);
                                break;
                            case "MvpHairCards":
                                copy.AlbedoColor = new Color(0.115f, 0.092f, 0.075f);
                                break;
                            case "MvpBag":
                                copy.AlbedoColor = new Color(0.015f, 0.018f, 0.024f);
                                copy.Roughness = 0.95f;
                                copy.Metallic = 0.0f;
                                copy.MetallicSpecular = 0.20f;
                                break;
                            case "MvpBagStrap":
                                copy.AlbedoColor = new Color(0.020f, 0.024f, 0.032f);
                                copy.Roughness = 0.92f;
                                copy.MetallicSpecular = 0.25f;
                                break;
                            case "MvpShoe":
                                copy.AlbedoColor = new Color(0.10f, 0.105f, 0.115f);
                                copy.Roughness = 0.78f;
                                break;
                            case "MvpPants":
                                copy.AlbedoColor = new Color(0.075f, 0.09f, 0.13f);
                                break;
                            case "MvpNavy2":
                                copy.AlbedoColor = new Color(0.07f, 0.085f, 0.13f);
                                break;
                            case "MvpWhite":
                                copy.AlbedoColor = new Color(0.84f, 0.86f, 0.88f);
                                break;
                            case "MvpStitch":
                                copy.AlbedoColor = new Color(0.33f, 0.29f, 0.25f);
                                break;
                            default:
                                continue;
                        }
                        own[key] = copy;
                    }
                    mesh.SetSurfaceOverrideMaterial(i, copy);
                }
            }
        }

        /// <summary>只照角色的暖色轮廓光：参考图里夕阳从背后勾头发和背包边缘。</summary>
        private void AddRimLight()
        {
            var rim = new OmniLight3D
            {
                Name = "AvatarRim",
                Position = new Vector3(0.32f, 1.30f, 0.52f),
                LightColor = new Color(1f, 0.64f, 0.42f),
                LightEnergy = 0.16f,
                OmniRange = 1.00f,
                ShadowEnabled = false,
                LightCullMask = 4,
            };
            AddChild(rim);
        }

        /// <summary>角色自阴影关闭后，用一张椭圆软阴影补回脚下的接地感。</summary>
        private void AddBlobShadow()
        {
            var image = Image.Create(64, 64, false, Image.Format.Rgba8);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float r = Mathf.Min(1f, Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - r, 2.2f) * 0.46f;
                    image.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
            var texture = ImageTexture.CreateFromImage(image);
            var material = new StandardMaterial3D
            {
                AlbedoTexture = texture,
                AlbedoColor = Colors.White,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
            };
            var blob = new MeshInstance3D
            {
                Name = "BlobShadow",
                Mesh = new PlaneMesh { Size = new Vector2(0.90f, 0.64f) },
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(0f, 0.012f, 0f),
            };
            AddChild(blob);
        }

        public void EnableThirdPerson(bool on)
        {
            _third = on;
            Visible = on;
            if (on)
            {
                _camera.Position = new Vector3(CamSide, CamHeight, CamDist);
                _camera.Rotation = new Vector3(0f, 0f, 0f);
                _camera.Fov = CamFov;
            }
            else
            {
                _camera.Position = new Vector3(0f, 1.62f, 0f);
                _camera.Rotation = Vector3.Zero;
                _camera.Fov = 70f;
            }
        }

        private const float CamSide = 0.55f;
        private const float CamHeight = -0.35f;
        private const float CamDist = 1.65f;
        private const float CamFov = 38f;

        public bool ThirdPerson => _third;

        /// <summary>
        /// P22 取证用：锁一个中步行进姿势（腿一前一后、手臂反摆），
        /// 避免静止时角色像一根木桩；不影响真实玩法的速度驱动动画。
        /// </summary>
        public void ApplyEvidenceWalkPose(float phase = 1.15f, float amp = 0.36f)
        {
            if (_legL == null || _legR == null || _armL == null || _armR == null)
            {
                return;
            }
            _poseLocked = true;
            float swing = Mathf.Sin(phase) * amp;
            _legL.Rotation = new Vector3(swing, 0f, 0f);
            _legR.Rotation = new Vector3(-swing, 0f, 0f);
            _armL.Rotation = new Vector3(-swing * 0.8f, 0f, 0f);
            _armR.Rotation = new Vector3(swing * 0.8f, 0f, 0f);
            if (_procedural)
            {
                _torso.Position = new Vector3(0f, Mathf.Abs(Mathf.Cos(phase)) * 0.012f, 0f);
            }
        }

        public void ClearEvidenceWalkPose()
        {
            _poseLocked = false;
            if (_legL != null)
            {
                _legL.Rotation = Vector3.Zero;
                _legR!.Rotation = Vector3.Zero;
                _armL!.Rotation = Vector3.Zero;
                _armR!.Rotation = Vector3.Zero;
            }
            if (_procedural)
            {
                _torso.Position = Vector3.Zero;
            }
        }

        /// <summary>越肩相机防穿墙：从角色头部朝相机位打一条射线，被挡就缩短距离。</summary>
        private void UpdateCameraCollision()
        {
            var space = _owner.GetWorld3D().DirectSpaceState;
            Vector3 from = _owner.GlobalPosition + new Vector3(CamSide, CamHeight, 0f);
            Vector3 want = _owner.GlobalPosition + _owner.GlobalTransform.Basis * new Vector3(CamSide, CamHeight, CamDist);
            var query = PhysicsRayQueryParameters3D.Create(from, want, uint.MaxValue,
                new Godot.Collections.Array<Rid> { _owner.GetRid() });
            var hit = space.IntersectRay(query);
            float z = CamDist;
            if (hit.Count > 0)
            {
                var point = (Vector3)hit["position"];
                z = Mathf.Max(0.5f, CamDist - (want - point).Length() - 0.18f);
            }
            _camera.Position = new Vector3(CamSide, CamHeight, z);
        }

        public override void _Process(double delta)
        {
            if (!_third)
            {
                return;
            }

            UpdateCameraCollision();
            if (_poseLocked)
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
            if (_procedural)
            {
                _torso.Position = new Vector3(0f, Mathf.Abs(Mathf.Cos(_time)) * 0.02f * amp * 10f, 0f);
            }
        }
    }
}

