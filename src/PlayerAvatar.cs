using System.Collections.Generic;
using System.Linq;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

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
        private float _camSide = CamSide;
        private float _camHeight = CamHeight;
        private float _camDist = CamDist;
        private float _currentCamDistance = CamDist;
        // T1：当前生效的侧偏（窄走廊/小房间被球扫掠收到墙前，见 UpdateCameraCollision）。
        private float _currentCamSide = CamSide;
        private SphereShape3D? _camProbeShape;
        private Node3D? _dialogueFocus;
        private bool _dialogueCamera;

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
            // A/B 用：`--p22-stride-legacy` 保留旧 SpeedScale 映射，量「改前」的滑步
            _gaitLegacy = OS.GetCmdlineUserArgs().Contains("--p22-stride-legacy");
            // DLG-03：真实 NPC 交互传入 FocusNode 时才接管对话机位；
            // P1A/P1e 直接 StartDialogue(NPCData) 的夹具没有 FocusNode，不会被改机位。
            EventBus.Subscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);

            // 胶囊中心在 y=0.85，脚底在 -0.85：本节点原点放在脚底
            Position = new Vector3(0f, -0.85f, 0f);

            if (TryLoadAiModel() || TryLoadMvpModel())
            {
                Visible = false;
                // WO-02：黄昏/夜景角色轮廓光。只照第 3 视觉层（角色），
                // 不参与场景照明；随第三人称显示，避免正面第一人称多一盏灯。
                AddChild(new OmniLight3D
                {
                    Name = "CharacterRim",
                    Position = new Vector3(0f, 1.55f, 0.55f),
                    LightColor = new Color(1.00f, 0.62f, 0.38f),
                    LightEnergy = 0.80f,
                    OmniRange = 3.5f,
                    ShadowEnabled = false,
                    LightSpecular = 0f,
                    LightCullMask = 1 << 2,
                });
                // WO-09d：幻听→回头张望。观感层只订阅这一个臆想事件——
                // 其余（人影/假门/面目模糊）各有自己的表现系统，不往主角身上挂。
                EventBus.Subscribe<DelusionWhisperEvent>(OnWhisper);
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
        private bool _aiModel;
        private Node3D? _aiModelNode;
        private AnimationPlayer? _aiAnim;
        private string _activeClip = "";
        private Skeleton3D? _skel;
        private int _hipsBone = -1;
        private int _footBoneL = -1;
        private int _footBoneR = -1;
        private int _upLegBoneL = -1;
        private int _upLegBoneR = -1;
        private int _shinBoneL = -1;
        private int _shinBoneR = -1;
        private int _spineBone = -1;
        private int _spine1Bone = -1;
        private int _upperArmBoneL = -1;
        private int _upperArmBoneR = -1;
        private int _foreArmBoneL = -1;
        private int _foreArmBoneR = -1;
        // 末端骨：标定屈伸轴时量「手/脚尖往哪走」，脚掌找平时也靠它兜底。
        private int _toeBoneL = -1;
        private int _toeBoneR = -1;
        private int _handBoneL = -1;
        private int _handBoneR = -1;
        private int _headBone = -1;
        // 上身骨：走路时要把 clip 烘进姿态的耸肩/含着脖子清掉，否则背影是「弓着腰」。
        private int _upperChestBone = -1;
        private int _neckBone = -1;
        private int _shoulderBoneL = -1;
        private int _shoulderBoneR = -1;
        // 屈伸轴标定结果：每根骨一条「骨架空间左右横轴」（正转＝前摆/屈），按 rest 几何算一次。
        private readonly Dictionary<int, Vector3> _bendAxis = new();
        // 这套资产的静止姿态自带 ~67° 肘弯（前臂往前内侧收，A-pose 的握姿）。
        // 摆臂前先按这个四元数把肘掰掉一大半（65%），再叠自己的肘角；
        // 全掰直会把袖口那一圈绑在前臂上的顶点拉成细刺（A/B 见报告）。
        private Quaternion _elbowFixL = Quaternion.Identity;
        private Quaternion _elbowFixR = Quaternion.Identity;
        private bool _bendReady;
        private float _ankleRestHeight = float.NaN;
        private float _crouchBlend;
        private float _crouchOffset;
        private bool _crouchPosed;
        private float _airBlend;
        private float _gaitScale;
        private bool _gaitIdle = true;
        private bool _idleHold = true;
        private bool _gaitLegacy;
        private readonly Dictionary<string, BaseMaterial3D> _aiMats = new();

        // WO-08b：v3 动作集（idle / walk / run）。v2 只有一条走路 clip，_hasLocomotion=false
        // 时仍走旧的单 clip 逻辑（按真实地速反解倍率）。
        private string _clipIdle = "";
        private string _clipWalk = "";
        private string _clipRun = "";
        // WO-09：姿态类 clip。crouch_idle 用于「蹲住不动」，此时程序化蹲姿要让位给 clip，
        // 否则 clip 的蹲 + 程序化再弯一遍会变成折叠。look_back / sit 先入库待交互接入。
        private string _clipCrouchIdle = "";
        private string _clipLookBack = "";
        private string _clipSit = "";
        private string _clipSitBench = "";
        private bool _crouchClipActive;
        // 坐在长凳上：locomotion 整体让位给 sit_bench，否则速度为 0 会被 idle 覆盖。
        private bool _seated;
        // 坐地版（WO-09d 草地/石阶）与长凳版用的不是同一条 clip，视高也不同。
        private bool _seatedOnGround;
        // 幻听张望的截止时刻（墙钟毫秒）。用墙钟而不是 _time 累计：
        // _Process 在第一人称下整段早退，用帧累计会让窗口在第一人称里"冻结"成永久。
        private double _glanceUntilMs;
        private bool _hasLocomotion;
        private string _aiAssetFile = "";

        // —— M7BO 步态：实测数据见 tools/probe_stride.gd ——
        // v2 资产只有一条 2.0s 步行循环，脚踝相对髋部的前后行程 0.712m(L)/0.754m(R)，
        // 取 0.73m 当步幅 → clip 自带地速 2×0.73/2.0 = 0.73 m/s。
        // 原来的 SpeedScale = 0.85 + speed×0.12 与位移无关（4.0m/s 时只播 1.33×），
        // 脚底相当于以 3m/s 往后滑；现在按「真实地速 ÷ clip 地速」反解，并给 3.2 的上限，
        // 4.0m/s 走 ≈ 3.2 步/秒，和慢跑步频同档。
        private const float WalkClipSeconds = 2.0f;
        private const float WalkClipStepMeters = 0.73f;
        private const float WalkClipGroundSpeed = 2f * WalkClipStepMeters / WalkClipSeconds;
        private const float GaitMinScale = 0.9f;
        private const float GaitMaxScale = 3.2f;
        private const float GaitAccel = 7f;

        // HQ-03/09：头部只有一个 basecolor 贴图可用。用亮度拆发丝/皮肤：
        // 黑发低粗糙 + 冷色偏移 + 轻微边缘光，皮肤保持 0.74 粗糙；
        // 不再给头部接已判弃的 normal/roughness 原图。
        private const string HeroHeadShaderCode = @"
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color;
uniform float hair_roughness = 0.66;
uniform float skin_roughness = 0.70;
uniform float hair_tint = 0.10;

void fragment() {
    vec3 c = texture(albedo_tex, UV).rgb;
    float lum = dot(c, vec3(0.2126, 0.7152, 0.0722));
    float hair = 1.0 - smoothstep(0.045, 0.20, lum);
    ALBEDO = mix(c, c * vec3(0.88, 0.94, 1.03), hair * hair_tint);
    ROUGHNESS = mix(skin_roughness, hair_roughness, hair);
    SPECULAR = mix(0.14, 0.15, hair);
    METALLIC = 0.0;
    RIM = 0.07 * hair;
    RIM_TINT = 0.42;
}
";
        // HQ 实测（reports/hero-quality/hq07b-stride-walkrun2.log）：
        // 正常 walk 的脚相对身体行程 0.67m/周期，run 0.88m；蹲姿把步幅压到 0.45m，
        // 所以蹲行必须单独用 CrouchClipGroundSpeed，不能跟站姿 walk 共用。
        // run 的「0.88m/周期」不再当地速用：clip 只有 0.533s，见 RunCycleMetersV3。
        private const float WalkClipGroundSpeedV3 = 0.67f;
        private const float CrouchClipGroundSpeedV3 = 0.45f;
        private const float WalkPlayMin = 0.90f;
        private const float RunPlayMin = 0.95f;

        // —— HQ-07c 程序化走姿 ——
        // HQ walk clip 的腿在摆动相横跨身体中线（正面看两腿交叉成麻花），步幅又只有
        // 0.67m/周期：要靠 2.99× 播放去凑 2.0m/s，步频 3.1 周期/秒，观感是「螺旋腿 + 碎步风暴」。
        // 正常站姿不再靠 clip 倍率：冻结在 passing 相（手臂下垂、躯干中立）→ 腿复位 →
        // 矢状面两骨 IK 驱动脚落在「前 0.29m → 后 0.29m」的地面轨迹上，支撑相脚贴地、
        // 摆动相抬 6cm。相位按「真实地速 ÷ 每周期步幅」推进，腿只在矢状面里动，不可能交叉。
        private const float WalkCycleMeters = 0.9f;   // 每周期（两步）行进
        private const float WalkDuty = 0.58f;         // 支撑相占比
        private const float WalkHipDrop = 0.008f;     // 髋比 rest 低多少（走路微屈膝；3.5cm 会跪成半蹲）
        private const float WalkFootLift = 0.06f;     // 摆动相抬脚
        private const float WalkArmDeg = 15f;
        private const float WalkElbowDeg = 10f;
        private const float WalkBounce = 0.010f;   // 走路重心起伏（每一步 1cm）
        private const float WalkSpineDeg = 2f;     // 走路只留一点点前倾，脊柱基本直立
        // —— 跑姿：同一条 IK，只抬占空比（<0.5 自然出腾空相）、加大步幅与摆臂 ——
        private const float RunDuty = 0.34f;
        private const float RunFootLift = 0.17f;
        private const float RunHipDrop = 0.075f;
        private const float RunHalfSwingMax = 0.33f;  // 半步幅上限（腿长 0.757m 的 44%）
        private const float RunArmDeg = 34f;
        private const float RunElbowDeg = 72f;
        private const float RunSpineDeg = 6f;
        private const float RunBounce = 0.045f;    // 跑步重心起伏（腾空段抬高 4.5cm）
        // run clip 实测 0.88m/周期，而这条 clip 只有 0.533s：1× 播放的隐含地速是
        // 0.88÷0.533 = 1.65 m/s，不是 0.88 m/s。直接拿步幅当地速会让跑步播快 1.9 倍。
        private const float RunCycleMetersV3 = 0.88f;
        private float _walkPhase;
        private float _walkBlend;
        private float _walkLegA = -1f;
        private float _walkLegB = -1f;
        private float _walkHipToAnkle = -1f;
        private float _walkSkelScale = 1f;

        /// <summary>
        /// M7AS / M7AV：AI 生成并绑骨的写实主角。
        /// 先试 v2（2026-11-25 重跑：19,846 tris / 52 骨 Mixamo / 2.0s 步行动画 /
        /// COLOR_0 顶点色配色），资源不存在再退回旧的 avatar_ai.glb（19,142 tris）。
        /// 两个资产原生身高 1.56~1.59m，各自按原生高度放大到 1.7m，
        /// 保持与旧主角一致的越肩取景。动画版 GLB 缺 metallic-roughness 贴图，
        /// glTF 默认 metallic=1 会把裤面读成亮塑胶，这里强制金属 0、粗糙度 .86。
        /// </summary>
        private bool TryLoadAiModel()
        {
            // WO-08：Tripo H3.1 高模 v3（144k→120k tris / 4K PBR / 8K 源贴图）。
            // 已在 Blender 预处理到 1.70m 身高、脚底原点，scale=1。
            // WO-08c：v4 全身（图生 3D 双视图 + Tripo 绑骨 67 骨）优先；v3 半身作兜底。
            // HQ：v4 原几何重导（60fps/切线/无内嵌贴图），先于 v4 原包加载；
            // 若 Godot 尚未导入或文件缺失，自动回退到 ai_hero_v4_all.glb。
            if (TryLoadCharacterModel("res://assets/art/models/avatar/ai_hero_v4_hq.glb", 1f,
                    new Vector3(0f, 270f, 0f))
                || TryLoadCharacterModel("res://assets/art/models/avatar/ai_hero_v4_all.glb", 1f,
                    new Vector3(0f, 270f, 0f))
                || TryLoadCharacterModel("res://assets/art/models/avatar/ai_hero_v3_all.glb", 1f,
                    new Vector3(0f, 270f, 0f))
                || TryLoadCharacterModel("res://assets/art/models/avatar/ai_hero_v3_anim.glb", 1f,
                    new Vector3(0f, 90f, 0f)))
            {
                ApplyHeroV3Material();
                GD.Print(_hasLocomotion
                    ? $"WO-08b: 主角使用 {_aiAssetFile} 动作集 idle={_clipIdle} walk={_clipWalk} run={_clipRun}"
                    : $"WO-08b: 主角使用 {_aiAssetFile}（单 clip 兜底）");
                return true;
            }
            // M7AX：在 texwalk 上补了校服顶点色（COLOR_0）+ 硬壳双肩包（pack_shell 第二材质槽），
            // 骨架/动作/贴图仍沿用同一套，故优先级最高；缺失再退回不带配色的 texwalk。
            if (TryLoadCharacterModel("res://assets/art/ai_avatar_v2_uni.glb", V2ModelScale, new Vector3(0f, 180f, 0f)))
            {
                GD.Print("M7AX: 主角使用 AI v2 校服配色 + 双肩包资产");
                return true;
            }
            // M7AW：Tripo 重贴图（60 积分）把 4 张 2048 贴图贴回同一套 52 骨骨架，
            // 骨架与 2s 动作都保留，故优先用带贴图版本；缺失再退回顶点色版。
            if (TryLoadCharacterModel("res://assets/art/ai_avatar_v2_texwalk.glb", V2ModelScale, new Vector3(0f, 180f, 0f)))
            {
                GD.Print("M7AW: 主角使用 AI v2 资产（Tripo 贴图 + Rodin 骨架）");
                return true;
            }
            if (TryLoadCharacterModel("res://assets/art/ai_avatar_v2_walk.glb", V2ModelScale))
            {
                GD.Print("M7AV: 主角使用 AI v2 资产（顶点色配色）");
                return true;
            }
            return TryLoadCharacterModel("res://assets/art/avatar_ai.glb", AiModelScale);
        }

        /// <summary>
        /// WO-08：v3 的贴图不塞 GLB（Godot 对 Tripo 的 4K JPEG/ORM PNG 解码失败），
        /// 这里用独立基础色贴图覆写导入材质；金属 0、粗糙 0.55，贴合写实布料。
        /// WO-08b：换提亮版 basecolor_v2（亮度 ×1.20）+ 轻微 albedo 提色，
        /// 粗糙度上调到 0.62——黄昏侧光下 0.55 的镜面会把外套压成深灰。
        /// WO-08d：资产变成「身体 + 写实头颈」两个表面后，节点级 MaterialOverride
        /// 会把两张贴图压成一张（头会跟着吃到身体图集，正脸又变回发罩）。改成按
        /// **表面**覆写：材质名恰为 hero_head 的表面用头部 basecolor（皮肤粗糙度），
        /// 其余仍用身体图集。v3 单网格资产没有 hero_head 表面，行为与改前一致。
        /// </summary>
        private void ApplyHeroV3Material()
        {
            if (_aiModelNode == null)
                return;
            Texture2D? albedo = GD.Load<Texture2D>(
                "res://assets/art/models/avatar/ai_hero_v4_basecolor.jpg");
            albedo ??= GD.Load<Texture2D>(
                "res://assets/art/models/avatar/ai_hero_v3_basecolor_v2.jpg");
            albedo ??= GD.Load<Texture2D>(
                "res://assets/art/models/avatar/ai_hero_v3_basecolor.jpg");
            if (albedo == null)
            {
                GD.PushWarning("[WO-08] hero v3 basecolor missing; keep imported material");
                return;
            }
            var mat = new StandardMaterial3D
            {
                ResourceName = "HeroV3Body",
                AlbedoTexture = albedo,
                AlbedoColor = new Color(1.06f, 1.06f, 1.07f),
                Metallic = 0f,
                MetallicSpecular = 0.28f,
                Roughness = 0.62f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            };
            Texture2D? headAlbedo = GD.Load<Texture2D>(
                "res://assets/art/models/avatar/ai_hero_v4_head_basecolor.png");
            Material? headMat = null;
            if (headAlbedo != null)
            {
                // HQ-03：头部 normal/roughness 原图已判弃（面部黑斑/银灰斑块），
                // 只保留 basecolor；用亮度区分发丝/皮肤，给发丝低粗糙与冷色偏移。
                var headShader = new Shader { Code = HeroHeadShaderCode };
                var headShaderMat = new ShaderMaterial
                {
                    ResourceName = "HeroV4Head",
                    Shader = headShader,
                };
                headShaderMat.SetShaderParameter("albedo_tex", headAlbedo);
                headMat = headShaderMat;
            }
            int headSurfaces = 0;
            foreach (var mesh in _aiModelNode
                         .FindChildren("*", "MeshInstance3D", true, false)
                         .OfType<MeshInstance3D>())
            {
                mesh.MaterialOverride = null;
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
                mesh.Layers = 4;
                if (mesh.Mesh == null)
                    continue;
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    Material? src = mesh.Mesh.SurfaceGetMaterial(i);
                    bool isHead = headMat != null && src != null && src.ResourceName == "hero_head";
                    mesh.SetSurfaceOverrideMaterial(i, isHead ? headMat! : mat);
                    if (isHead)
                        headSurfaces++;
                }
            }
            if (headAlbedo == null)
                GD.PushWarning("[WO-08d] hero head basecolor missing; head falls back to body atlas");
            else
                GD.Print($"[WO-08d] hero head surface(s) textured: {headSurfaces}");
        }

        private bool TryLoadCharacterModel(string path, float scale)
        {
            return TryLoadCharacterModel(path, scale, new Vector3(0f, 180f, 0f));
        }

        private bool TryLoadCharacterModel(string path, float scale, Vector3 rotationDegrees)
        {
            if (!ResourceLoader.Exists(path))
            {
                return false;
            }
            var packed = ResourceLoader.Load<PackedScene>(path);
            if (packed == null || packed.Instantiate() is not Node3D model)
            {
                return false;
            }
            model.Name = "AiModel";
            model.RotationDegrees = rotationDegrees; // 生成资产朝向各异，按资产给基变换（含直立矫正）
            model.Scale = Vector3.One * scale;
            model.Position = AiModelOffset;
            AddChild(model);
            _aiModelNode = model;
            _aiAssetFile = path.GetFile();

            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                mesh.Layers = 4; // 与旧主角一致：只吃太阳与角色轮廓光
                if (mesh.Mesh == null)
                {
                    continue;
                }
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    // glTF 带 metallic-roughness 贴图时导入器给的是 ORMMaterial3D（BaseMaterial3D 子类），
                    // 早期只认 StandardMaterial3D 会让材质覆写整段被跳过（顶点色/金属 0 都没生效）。
                    if (mesh.GetActiveMaterial(i) is not BaseMaterial3D mat)
                    {
                        continue;
                    }
                    if (!_aiMats.TryGetValue(mat.ResourceName, out var copy))
                    {
                        copy = (BaseMaterial3D)mat.Duplicate();
                        // ORMMaterial3D 没有 Metallic 标量（金属度来自 ORM 贴图通道），
                        // 只有 StandardMaterial3D 才需要显式压金属度。
                        if (copy is StandardMaterial3D stdMat)
                        {
                            stdMat.Metallic = 0f;
                            stdMat.MetallicSpecular = 0.32f;
                        }
                        copy.Roughness = 0.86f;
                        // M7AT：袖子藏青烘在 COLOR_0（白肩→藏青袖平滑过渡），必须启用顶点色。
                        copy.VertexColorUseAsAlbedo = true;
                        if (mat.ResourceName == "AiPack")
                        {
                            // 背包贴图本身接近纯黑；给极弱的灰色自发光把轮廓从夜里提起来。
                            copy.EmissionEnabled = true;
                            copy.Emission = new Color(0.045f, 0.05f, 0.06f);
                            copy.EmissionEnergyMultiplier = 1.0f;
                            copy.Roughness = 0.95f;
                        }
                        else if (mat.ResourceName == "face_skin")
                        {
                            // M7BF：头部面片单独一槽，只削高光——额头那片连续镜面反光是
                            // 「塑料脸」的主要来源。贴图与顶点色照用，所以只动粗糙度/镜面。
                            copy.Roughness = 0.95f;
                            if (copy is StandardMaterial3D faceStd)
                                faceStd.MetallicSpecular = 0.06f;
                        }
                        else if (mat.ResourceName == "face_line")
                        {
                            // M7BF：几何眉毛/上睫毛，别跟着身体那套 0.86 粗糙走。
                            copy.Roughness = 0.62f;
                        }
                        else if (mat.ResourceName == "pack_shell")
                        {
                            // M7BE：这块硬壳素材里没有 basecolor 贴图，背面平直面上那块「浅灰卡片」
                            // 是低粗糙 + 0.16 镜面在正对镜头的平面上打出的高光（像素实测该面均值
                            // 0.18，压镜面后 0.07）。清贴图、底色压黑、粗糙 0.92、镜面 0.05，
                            // 卡片消失，壳面读作哑光硬壳；再给极弱冷灰自发光避免夜间全黑。
                            copy.AlbedoTexture = null;
                            copy.AlbedoColor = new Color(0.012f, 0.013f, 0.016f);
                            copy.Roughness = 0.92f;
                            if (copy is StandardMaterial3D packStd)
                                packStd.MetallicSpecular = 0.05f;
                            copy.EmissionEnabled = true;
                            copy.Emission = new Color(0.014f, 0.016f, 0.020f);
                            copy.EmissionEnergyMultiplier = 1.0f;
                        }
                        else if (mat.ResourceName == "head_skin")
                        {
                            // M7BG：写实头（Tripo H3.1，2048 basecolor/normal + 1024 roughness）自带
                            // 皮肤微高光，按身体那套 0.86 粗糙 + 0.32 镜面会读出「磨砂塑料」。
                            // 只调粗糙度与镜面，贴图/顶点色照用，避免破坏皮肤细节。
                            copy.Roughness = 0.78f;
                            if (copy is StandardMaterial3D headStd)
                                headStd.MetallicSpecular = 0.16f;
                        }
                        _aiMats[mat.ResourceName] = copy;
                    }
                    mesh.SetSurfaceOverrideMaterial(i, copy);
                }
            }

            AddPantsStripe(model);
            _aiAnim = model.FindChildren("*", "AnimationPlayer", true, false)
                .OfType<AnimationPlayer>().FirstOrDefault();
            if (_aiAnim != null && _aiAnim.GetAnimationList().Length > 0)
            {
                ResolveAiClips();
                // M7BO：导入的 clip 是 loop=none，走路时每 2s 播完会「停一帧再从头开始」，
                // 表现为每两秒一次抽帧。这里显式设成线性循环。
                foreach (string name in _aiAnim.GetAnimationList())
                {
                    StripRootMotion(_aiAnim, name);
                    _aiAnim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
                }
                if (_hasLocomotion)
                {
                    PlayAiClip(_clipIdle, 0f);
                    _aiAnim.SpeedScale = 1f;
                }
                else
                {
                    SeekAiWalk(IdlePoseSeconds);
                }
                _idleHold = false;
            }
            else
            {
                _aiAnim = null;
            }

            _skel = model.FindChildren("*", "Skeleton3D", true, false)
                .OfType<Skeleton3D>().FirstOrDefault();
            if (_skel != null)
            {
                // v3 是 Unity 命名（Left_UpperLeg / Left_Foot / Chest），v2 是 Mixamo 命名，
                // 逐个按别名解析；蹲姿叠加对两套骨架都成立。
                _hipsBone = FindBoneAny("Hips");
                _footBoneL = FindBoneAny("LeftFoot", "Left_Foot");
                _footBoneR = FindBoneAny("RightFoot", "Right_Foot");
                _upLegBoneL = FindBoneAny("LeftUpLeg", "Left_UpperLeg");
                _upLegBoneR = FindBoneAny("RightUpLeg", "Right_UpperLeg");
                _shinBoneL = FindBoneAny("LeftLeg", "Left_LowerLeg");
                _shinBoneR = FindBoneAny("RightLeg", "Right_LowerLeg");
                _spineBone = FindBoneAny("Spine");
                _spine1Bone = FindBoneAny("Spine1", "Chest");
                _upperArmBoneL = FindBoneAny("LeftArm", "Left_UpperArm");
                _upperArmBoneR = FindBoneAny("RightArm", "Right_UpperArm");
                _foreArmBoneL = FindBoneAny("LeftForeArm", "Left_LowerArm");
                _foreArmBoneR = FindBoneAny("RightForeArm", "Right_LowerArm");
                _toeBoneL = FindBoneAny("LeftToeBase", "Left_Toes", "LeftToes");
                _toeBoneR = FindBoneAny("RightToeBase", "Right_Toes", "RightToes");
                _handBoneL = FindBoneAny("LeftHand", "Left_Hand");
                _handBoneR = FindBoneAny("RightHand", "Right_Hand");
                _headBone = FindBoneAny("Head");
                _upperChestBone = FindBoneAny("UpperChest", "Spine2");
                _neckBone = FindBoneAny("Neck", "Neck1");
                _shoulderBoneL = FindBoneAny("LeftShoulder", "Left_Shoulder");
                _shoulderBoneR = FindBoneAny("RightShoulder", "Right_Shoulder");
                // 站立踝高不在这里算：模型刚挂上、变换还没传播，量出来是错的（实测 -0.024），
                // 改到 ApplyCrouchPose 里用真实姿态量一次（见 _ankleRestHeight 的惰性初始化）。
                // M7BP：蹲姿要在 AnimationPlayer 写完之后再改骨骼，
                // 否则每帧都会被动画覆盖（实测见 tools/probe_ik_priority.gd）。
                ProcessPriority = 1000;
            }

            _aiModel = true;
            AddBlobShadow();
            AddRimLight();
            Visible = false;
            return true;
        }

        private int FindBoneAny(params string[] names)
        {
            foreach (string name in names)
            {
                int bone = _skel!.FindBone(name);
                if (bone >= 0)
                {
                    return bone;
                }
            }
            return -1;
        }

        /// <summary>
        /// M7AU：Tripo 的「原地步行」动作在 Hips 上带了一条位移轨，循环播放会"滑步 + 回弹"。
        /// M7BO 修正：不能整条删——v2 资产的这条轨只剩 6.8cm 竖直起伏 + 4cm 横向摆
        /// （老 avatar_ai 那版才是 2s 累计 2.32m 的真 root motion），整条删掉等于把走路的重心起伏
        /// 一起抹平，走姿才读成"平移滑行"。现在改为**去趋势**：按时间线性扣掉首尾差，
        /// 循环点对齐不跳，竖直起伏与横向摆全部保留。
        /// </summary>
        private static void StripRootMotion(AnimationPlayer player, string clip)
        {
            var anim = player.GetAnimation(clip);
            if (anim == null)
            {
                return;
            }
            int fixedTracks = 0;
            for (int i = anim.GetTrackCount() - 1; i >= 0; i--)
            {
                // 只处理 Hips 的位移轨；该资产没有 Hips 缩放轨，旋转轨不能动
                if (anim.TrackGetType(i) != Animation.TrackType.Position3D ||
                    !anim.TrackGetPath(i).ToString().EndsWith(":Hips"))
                {
                    continue;
                }
                int keys = anim.TrackGetKeyCount(i);
                if (keys < 2)
                {
                    continue;
                }
                Vector3 first = anim.TrackGetKeyValue(i, 0).AsVector3();
                Vector3 drift = anim.TrackGetKeyValue(i, keys - 1).AsVector3() - first;
                float length = Mathf.Max((float)anim.Length, 0.001f);
                for (int k = 0; k < keys; k++)
                {
                    float t = (float)anim.TrackGetKeyTime(i, k);
                    Vector3 v = anim.TrackGetKeyValue(i, k).AsVector3() - drift * (t / length);
                    anim.TrackSetKeyValue(i, k, v);
                }
                fixedTracks++;
            }
            if (fixedTracks > 0)
            {
                GD.Print($"M7BO: Hips 位移轨 {fixedTracks} 条改为去趋势（保 6.8cm 起伏，循环点对齐）");
            }
        }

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
            // M7AL：参考人物肩宽/发帽宽明显大于当前瘦高剪影，但身高已经对上。
            // 只做横向 1.18、纵深 1.06 的整体缩放，不拉高；脚底原点不变。
            model.Scale = new Vector3(AvatarWidthScale, 1f, AvatarDepthScale);
            AddChild(model);
            ScaleHeadCluster(model);
            _legL = (model.FindChild("LegL", true, false) as Node3D)!;
            _legR = (model.FindChild("LegR", true, false) as Node3D)!;
            _armL = (model.FindChild("ArmL", true, false) as Node3D)!;
            _armR = (model.FindChild("ArmR", true, false) as Node3D)!;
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
                hairCap.Scale = new Vector3(0.995f, 1.00f, 1.00f);
            // 参考图的短发把耳朵完全盖住；GLB 的耳片在低模头上是一块肉色圆片，
            // 直接从渲染里关掉，后脑由 HairCap/HairLock 兜底，不会露洞。
            foreach (var ear in model.FindChildren("*", "MeshInstance3D", true, false)
                         .OfType<MeshInstance3D>())
            {
                // 耳片：参考图短发完全盖耳，隐藏肉色圆片。
                // HairFlyaway：8 张侧后飞发卡片在 38° 越肩视角里会被暖轮廓光点成
                // 一枚橙点，读成耳钉；发壳 + HairLock 已有足够碎发，直接隐藏。
                string meshName = ear.Name.ToString();
                if (meshName.StartsWith("Ear") || meshName.StartsWith("HairFlyaway"))
                    ear.Visible = false;
            }
            // M7AH：曾把 HairMiddleVolume 缩到 0.96 让发束露出，但这会让 cap 与
            // 中段发壳错位，在背面形成一圈硬接缝。发壳与卡片的层次改由 Blender
            // 几何直接控制，这里不再缩放。
            // 耳侧兜底发片（HairSidePatchL/R）已删除：8mm 方盒在越肩视角会读成
            // 矩形覆盖块。发壳已盖住大部分鬓角，耳位仍有一小块皮肤缺口（已知项）。
            // 发帽下缘保持整圈光滑切线；此前在后脑补的碎发薄片在近景里
            // 会露出几何齿，已回退，不再用薄片切边。HairMiddleVolume 带骨骼父级，
            // 直接改 transform 会整体漂移，已回退。

            // 后颈领片已回退：任何贴片都会在发壳下缘露出横条，改用压暗颈皮肤。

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

        /// <summary>
        /// M7AL：GLB 的头/发/五官都是 AvatarRoot 的直接子网格，没有头骨父级。
        /// 把它们临时收到一个位于头部中心的新父节点下，再统一放大，避免逐网格缩放
        /// 因原点在脚底而把发帽拉成悬空月牙；颈部和领口不参与，保持接缝。
        /// </summary>
        private static void ScaleHeadCluster(Node3D model)
        {
            var headRoot = new Node3D
            {
                Name = "HeadScaleRoot",
                Position = new Vector3(0f, 1.52f, 0.02f),
            };
            model.AddChild(headRoot);

            string[] headPrefixes =
            {
                "Head", "Hair", "Eyelid", "EyeSocket", "Lip", "NoseBridgeTip",
            };
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false)
                         .OfType<MeshInstance3D>())
            {
                string name = mesh.Name.ToString();
                bool isHeadPart = headPrefixes.Any(name.StartsWith);
                if (!isHeadPart)
                {
                    continue;
                }
                mesh.Reparent(headRoot, true);
            }
            headRoot.Scale = new Vector3(AvatarHeadWidthScale, AvatarHeadHeightScale,
                AvatarHeadDepthScale);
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

        private static void ApplyHairRim(Node3D model)
        {
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                if (!mesh.Name.ToString().StartsWith("Hair"))
                {
                    continue;
                }
                int surfaces = mesh.Mesh.GetSurfaceCount();
                string meshName = mesh.Name.ToString();
                // 发壳/发束分开给边缘光：发壳靠较宽的暖边勾体积，发束只给极弱
                // Rim，避免某一束侧发在黄昏下被点成一枚橙色耳钉（M7X 实测）。
                bool isCard = meshName.Contains("Lock") || meshName.Contains("Bang")
                    || meshName.Contains("Flyaway");
                for (int i = 0; i < surfaces; i++)
                {
                    if (mesh.GetActiveMaterial(i) is not StandardMaterial3D mat)
                    {
                        continue;
                    }
                    var copy = (StandardMaterial3D)mat.Duplicate();
                    copy.RimEnabled = true;
                    copy.Rim = isCard ? 0.030f : 0.120f;
                    copy.RimTint = isCard ? 0.080f : 0.180f;
                    // 参考图的短发有细窄高光带；但发壳最宽处的低粗糙度镜面会把
                    // 天空地平线反射成一条横贯后脑的亮带（M7AH 实测）。改用高粗糙
                    // +低镜面，保留暖轮廓光，不再让地平线在发壳上“贴”一条缝。
                    copy.Roughness = 0.96f;
                    copy.Metallic = 0.0f;
                    copy.MetallicSpecular = 0.05f;
                    copy.AnisotropyEnabled = false;
                    // 发壳在逆光里容易压成一整块死黑；给一个近黑的极弱自发光，
                    // 只把发底抬半档，不依赖贴图，也不会把整头发成银白。
                    copy.EmissionEnabled = true;
                    copy.Emission = new Color(0.050f, 0.039f, 0.031f);
                    copy.EmissionTexture = null;
                    copy.EmissionEnergyMultiplier = 1.0f;
                    // 发片是单面开口网格，背面剔除可避免正反两层在同一条发束上打架。
                    copy.CullMode = BaseMaterial3D.CullModeEnum.Back;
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
                    else if (meshName.StartsWith("ShoulderPiping"))
                        key = "MvpNavy2";
                    else if (meshName is "ArmL_Mesh" or "ArmR_Mesh")
                        key = "MvpNavy";
                    if (!own.TryGetValue(key, out var copy))
                    {
                        copy = (StandardMaterial3D)mat.Duplicate();
                        switch (key)
                        {
                            case "MvpJacket":
                                copy.AlbedoColor = new Color(0.390f, 0.410f, 0.440f);
                                copy.Roughness = 0.94f;
                                copy.RimEnabled = true;
                                copy.Rim = 0.11f;
                                copy.RimTint = 0.08f;
                                break;
                            case "MvpNavy":
                                copy.AlbedoColor = new Color(0.115f, 0.135f, 0.19f);
                                copy.RimEnabled = true;
                                copy.Rim = 0.12f;
                                copy.RimTint = 0.10f;
                                break;
                            case "MvpHair":
                                copy.AlbedoColor = new Color(0.052f, 0.043f, 0.036f);
                                copy.NormalEnabled = false;
                                break;
                            case "MvpHairCards":
                                // 发束比发壳略暖半档，让侧后方的分层在逆光里读出来；
                                // 但不能太亮，否则单束卡片会像耳饰。
                                copy.AlbedoColor = new Color(0.058f, 0.047f, 0.039f);
                                copy.NormalEnabled = false;
                                break;
                            case "MvpFace":
                            case "MvpSkin":
                                // 短发后颈/耳侧皮肤在黄昏暖光里容易过亮；压一档并
                                // 去掉皮肤轮廓光，避免发缝里漏出的皮肤读成橙色耳钉/橙领。
                                copy.AlbedoColor = new Color(0.15f, 0.10f, 0.08f);
                                copy.Roughness = 0.80f;
                                copy.RimEnabled = false;
                                break;
                            case "MvpBag":
                                copy.AlbedoColor = new Color(0.030f, 0.034f, 0.044f);
                                copy.Roughness = 0.92f;
                                copy.Metallic = 0.0f;
                                copy.MetallicSpecular = 0.34f;
                                // 大黑包在黄昏里会读成一块无细节的洞；用极窄的暖边
                                // 把包体/拉链/侧袋的轮廓勾回来，强度远低于发壳。
                                copy.RimEnabled = true;
                                copy.Rim = 0.08f;
                                copy.RimTint = 0.08f;
                                break;
                            case "MvpBagStrap":
                                copy.AlbedoColor = new Color(0.020f, 0.024f, 0.032f);
                                copy.Roughness = 0.92f;
                                copy.MetallicSpecular = 0.25f;
                                copy.RimEnabled = true;
                                copy.Rim = 0.06f;
                                copy.RimTint = 0.06f;
                                break;
                            case "MvpShoe":
                                copy.AlbedoColor = new Color(0.10f, 0.105f, 0.115f);
                                copy.Roughness = 0.78f;
                                break;
                            case "MvpPants":
                                copy.AlbedoColor = new Color(0.10f, 0.12f, 0.17f);
                                break;
                            case "MvpNavy2":
                                copy.AlbedoColor = new Color(0.07f, 0.085f, 0.13f);
                                break;
                            case "MvpWhite":
                                copy.AlbedoColor = new Color(0.78f, 0.79f, 0.77f);
                                copy.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                                break;
                            case "MvpStripe":
                                copy.AlbedoColor = new Color(0.90f, 0.91f, 0.90f);
                                copy.Roughness = 0.58f;
                                copy.EmissionEnabled = true;
                                copy.Emission = new Color(0.46f, 0.48f, 0.50f);
                                copy.EmissionEnergyMultiplier = 0.22f;
                                copy.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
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
            // 参考图人物不是纯剪影：外套在逆光里仍有冷灰布面层次。加一枚只照
            // 角色的极弱冷填光（角色层 4），从相机一侧把背/袖/包口提起来。
            var fill = new OmniLight3D
            {
                Name = "AvatarFill",
                Position = new Vector3(0f, 1.15f, 0.62f),
                LightColor = new Color(0.58f, 0.66f, 0.82f),
                LightEnergy = 0.38f,
                OmniRange = 1.45f,
                ShadowEnabled = false,
                LightCullMask = 4,
            };
            AddChild(fill);
        }

        /// <summary>角色自阴影关闭后，用一张椭圆软阴影补回脚下的接地感。</summary>
        private void AddBlobShadow()
        {
            var image = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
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
                Mesh = new PlaneMesh { Size = new Vector2(1.14f, 0.68f) },
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(0f, 0.012f, 0f),
            };
            AddChild(blob);
        }

        /// <summary>
        /// 把 AI 步行动画定格到指定时间（取证姿势/回到待机首帧）。
        /// M7BP：定格用「保持播放 + speed_scale=0」而不是 Pause/Stop——
        /// 暂停后动画不再每帧重写姿态，蹲姿叠加的骨骼旋转会逐帧累积（膝盖反而被拉直）。
        /// </summary>
        private void SeekAiWalk(float time)
        {
            if (_aiAnim == null || _aiAnim.GetAnimationList().Length == 0)
            {
                return;
            }
            _activeClip = _clipWalk.Length > 0 ? _clipWalk : _aiAnim.GetAnimationList()[0];
            _aiAnim.Play(_activeClip);
            _aiAnim.Seek(time, true);
            _aiAnim.SpeedScale = 0f;
        }

        /// <summary>
        /// 按名字匹配动作。WO-09 起多了 crouch_idle / look_back / sit 三条姿态 clip，
        /// 必须**先认领姿态 clip 再认位移 clip**：`crouch_idle` 里含 "idle"，
        /// 若先扫 idle 会把蹲姿循环当成站立待机，主角站着不动时直接蹲下。
        /// 缺任一动作时退回单 clip 旧逻辑。
        /// </summary>
        private void ResolveAiClips()
        {
            string[] clips = _aiAnim!.GetAnimationList();
            _clipIdle = _clipWalk = _clipRun = "";
            _clipCrouchIdle = _clipLookBack = _clipSit = _clipSitBench = "";
            foreach (string name in clips)
            {
                string lower = name.ToLowerInvariant();
                if (_clipCrouchIdle.Length == 0 && lower.Contains("crouch"))
                    _clipCrouchIdle = name;
                else if (_clipLookBack.Length == 0 && lower.Contains("look"))
                    _clipLookBack = name;
                // sit_bench 也含 "sit"，必须排在 sit 前面认领，否则长凳坐姿会被当成坐地
                else if (_clipSitBench.Length == 0 && lower.Contains("sit") && lower.Contains("bench"))
                    _clipSitBench = name;
                else if (_clipSit.Length == 0 && lower.Contains("sit"))
                    _clipSit = name;
            }
            foreach (string name in clips)
            {
                string lower = name.ToLowerInvariant();
                if (name == _clipCrouchIdle || name == _clipLookBack
                    || name == _clipSit || name == _clipSitBench)
                    continue;
                if (_clipIdle.Length == 0 && lower.Contains("idle"))
                    _clipIdle = name;
                else if (_clipWalk.Length == 0 && lower.Contains("walk"))
                    _clipWalk = name;
                else if (_clipRun.Length == 0 && (lower.Contains("run") || lower.Contains("sprint")))
                    _clipRun = name;
            }
            _hasLocomotion = _clipIdle.Length > 0 && _clipWalk.Length > 0 && _clipRun.Length > 0;
            if (!_hasLocomotion)
            {
                _clipWalk = _clipWalk.Length > 0 ? _clipWalk : clips[0];
                _clipIdle = _clipWalk;
                _clipRun = _clipWalk;
                GD.Print($"WO-08b: 动作集不完整（{string.Join(",", clips)}），沿用单 clip 倍率映射");
            }
            GD.Print($"WO-09: 姿态 clip idle={_clipIdle} crouch={_clipCrouchIdle} " +
                $"look_back={_clipLookBack} sit={_clipSit} sit_bench={_clipSitBench}");
        }

        /// <summary>切 clip；同名且正在播时不重启，避免每帧 Play 把动画打回 0 帧。</summary>
        private void PlayAiClip(string clip, float blend = 0.18f)
        {
            if (_aiAnim == null || clip.Length == 0)
            {
                return;
            }
            if (_activeClip == clip && _aiAnim.IsPlaying())
            {
                return;
            }
            _activeClip = clip;
            _aiAnim.SpeedScale = 1f;
            _aiAnim.Play(clip, blend);
        }

        /// <summary>
        /// 三动作档位：停步 idle（1×）、正常移动 walk（2.0m/s，按实测 0.67m/周期反解 2.99×）、
        /// Shift 冲刺 run（3.2m/s，3.20× 上限，滑步比 0.12）；蹲行用 0.45m/周期的蹲姿地速反解。
        /// </summary>
        private void UpdateLocomotion(Vector3 velocity, float speed, float delta)
        {
            if (_aiAnim == null)
            {
                return;
            }
            // 坐下：整体让位给坐姿 clip。坐姿下速度为 0，不加这条会被 idle 覆盖成站着。
            // 长凳版与坐地版是两条 clip（sit_bench / sit），别混用：
            // sit 的髋只有 0.17，播在长凳上就是「悬空坐在凳前」。
            string sitClip = _seatedOnGround ? _clipSit : _clipSitBench;
            if (_seated && sitClip.Length > 0)
            {
                _gaitScale = 1f;
                _gaitIdle = true;
                _idleHold = false;
                _crouchClipActive = false;
                PlayAiClip(sitClip);
                _aiAnim.SpeedScale = 1f;
                return;
            }
            // WO-09d 幻听张望：一次性播 look_back。只在原地、未蹲、未坐时播——
            // 这条 clip 的腿是 idle 定格帧，走动着播会把腿钉住（滑步立刻看得见）。
            if (_glanceUntilMs > 0)
            {
                if (Time.GetTicksMsec() >= _glanceUntilMs)
                {
                    _glanceUntilMs = 0;
                }
                else if (speed < 0.12f && !_owner.IsCrouching && _clipLookBack.Length > 0)
                {
                    _gaitScale = 1f;
                    _gaitIdle = true;
                    _idleHold = false;
                    _crouchClipActive = false;
                    PlayAiClip(_clipLookBack);
                    _aiAnim.SpeedScale = 1f;
                    return;
                }
                else
                {
                    _glanceUntilMs = 0;
                }
            }
            if (speed < 0.12f)
            {
                _gaitScale = 1f;
                _gaitIdle = true;
                _idleHold = false;
                // WO-09：蹲住不动时播 crouch_idle（clip 自带髋降 36cm + 手到膝），
                // 程序化蹲姿在这一帧起让位，见 ApplyCrouchPose 的 _crouchClipActive。
                _crouchClipActive = _owner.IsCrouching && _clipCrouchIdle.Length > 0;
                PlayAiClip(_crouchClipActive ? _clipCrouchIdle : _clipIdle);
                _aiAnim.SpeedScale = 1f;
                return;
            }
            _crouchClipActive = false;
            string clip;
            float target;
            if (_owner.IsCrouching || !_owner.IsRunning)
            {
                clip = _clipWalk;
                target = _owner.IsCrouching
                    ? Mathf.Clamp(speed / CrouchClipGroundSpeedV3, 1f, GaitMaxScale)
                    : Mathf.Clamp(speed / WalkClipGroundSpeedV3, WalkPlayMin, GaitMaxScale);
            }
            else
            {
                clip = _clipRun;
                // CTL-02：跑姿上限改 3.7（3.2÷0.88），不再在 3.2× 截断留 12% 滑步。
                // HQ-07c：目标倍率必须按「这条 clip 1× 播放时的隐含地速」算，
                // 不能拿每周期步幅当地速（0.88m 是 0.533s clip 的步幅，隐含 1.65 m/s）。
                target = Mathf.Clamp(speed / ClipGroundSpeed(_clipRun, RunCycleMetersV3), RunPlayMin,
                    FootstepRules.RunGaitMaxScale);
            }
            if (velocity.Dot(-_owner.GlobalTransform.Basis.Z) < -0.05f)
            {
                target = -target;
            }
            // 程序化步态接管时腿不再吃 clip：底座固定 walk clip（ApplyWalkPose 会冻在
            // passing 相）。不锁的话 UpdateLocomotion 每帧把 run clip 切回来、
            // ApplyWalkPose 再切回 walk，两个 clip 互相 crossfade，姿态会抖。
            if (ProceduralGaitActive(speed))
            {
                clip = _clipWalk;
            }
            _gaitIdle = false;
            _idleHold = false;
            PlayAiClip(clip);
            _gaitScale = Mathf.MoveToward(_gaitScale, target, GaitAccel * delta);
            if (Mathf.Abs(_gaitScale) < 0.05f)
            {
                _gaitScale = Mathf.Sign(target) * 0.05f;
            }
            _aiAnim.SpeedScale = ProceduralGaitActive(speed) ? 0f : _gaitScale;
        }

        /// <summary>
        /// 程序化步态是否接管双腿：站姿、在地面、不在蹲/坐/空中，且有可见位移。
        /// UpdateLocomotion 与 ApplyWalkPose 共用同一条判据，避免两边状态打架。
        /// </summary>
        private bool ProceduralGaitActive(float speed)
        {
            return _hasLocomotion && _skel != null
                && !_owner.IsCrouching && !_seated
                && !_idleHold && !_crouchClipActive
                && _airBlend <= 0.05f && speed > 0.12f;
        }

        /// <summary>
        /// AI 主角只有一条 2.0s 步行循环。M7BO 起不再用「速度→拍脑袋倍率」的经验映射，
        /// 而是按实测步幅把播放倍率反解成「真实地速 ÷ clip 地速」：
        /// 蹲行 1.5m/s ≈ 2.05×（几乎不滑），走 4.0m/s 顶到 3.2× 上限。
        /// 倒退时给负倍率反向播；停步时缓到 0 再定格循环首帧，避免停在半跨步。
        /// </summary>
        private void UpdateAiWalk(Vector3 velocity, float delta)
        {
            if (_aiAnim == null)
            {
                return;
            }
            float speed = new Vector2(velocity.X, velocity.Z).Length();
            if (_hasLocomotion)
            {
                UpdateLocomotion(velocity, speed, delta);
                return;
            }
            float target;
            if (_gaitLegacy)
            {
                // A/B 对照组：M7BL 及以前的映射，供 --p22-stride 量化「改前」
                target = speed < 0.05f ? 0f : Mathf.Clamp(0.85f + speed * 0.12f, 0.85f, 1.6f);
            }
            else if (speed < 0.05f)
            {
                target = 0f;
            }
            else
            {
                target = Mathf.Clamp(speed / WalkClipGroundSpeed, GaitMinScale, GaitMaxScale);
                if (velocity.Dot(-_owner.GlobalTransform.Basis.Z) < -0.05f)
                {
                    target = -target;
                }
            }

            _gaitScale = Mathf.MoveToward(_gaitScale, target, GaitAccel * delta);
            if (Mathf.Abs(_gaitScale) < 0.02f)
            {
                _gaitScale = 0f;
                if (!_gaitIdle)
                {
                    _gaitIdle = true;
                    // M7BP：站立定格在 passing 相（双脚都在地上），不再是第 0 帧的半跨步；
                    // 保持 speed_scale=0 播放，动画每帧重写姿态，蹲姿叠加才不会累积。
                    _idleHold = false;
                    SeekAiWalk(IdlePoseSeconds);
                }
                return;
            }
            _gaitIdle = false;
            _idleHold = false;
            _aiAnim.SpeedScale = _gaitScale;
            if (!_aiAnim.IsPlaying())
            {
                // Stop() 之后不带名字的 Play() 起不来（实测 playing 一直是 false，
                // 姿态于是逐帧累积），必须显式给动画名。
                _aiAnim.Play(_clipWalk);
            }
        }

        /// <summary>clip 在 1× 播放时的隐含地速（m/s）：每周期步幅 ÷ clip 长度。</summary>
        private float ClipGroundSpeed(string clip, float metersPerCycle)
        {
            if (_aiAnim == null || clip.Length == 0)
                return metersPerCycle;
            double length = _aiAnim.GetAnimation(clip)?.Length ?? 0.0;
            return length > 0.01 ? metersPerCycle / (float)length : metersPerCycle;
        }

        /// <summary>A/B 取证用：切回旧的速度→倍率映射（`--p22-stride-legacy` 同款）。</summary>
        public void SetGaitLegacy(bool legacy) => _gaitLegacy = legacy;

        // —— M7BP 蹲姿屈膝 ——
        // 第三人称蹲下原先只有速度变化、姿态完全不变（第一人称也只是视点降 0.8m；
        // 胶囊底一直贴着地面，模型并没有沉进地里）。这里在动画写完之后再叠加一段
        // 「大腿前摆 + 小腿回折 + 脚背补偿」的旋转，把屈膝做出来；再把最低那个脚踝
        // 拉回站立时的踝高，身体随整体下沉——脚不穿地、也不浮空。
        // 旋转方向按骨骼实测（tools/probe_axes.gd）：绕局部 X 正转 = 腿向前摆。
        private const float CrouchBlendSpeed = Player.CrouchPose.BlendSpeed;
        private const float CrouchThighDeg = Player.CrouchPose.ThighDeg;
        private const float CrouchKneeDeg = Player.CrouchPose.KneeDeg;
        private const float CrouchLiftSpeed = Player.CrouchPose.LiftSpeed;
        private const float CrouchSpineDeg = Player.CrouchPose.SpineDeg;
        private const float CrouchSpine1Deg = Player.CrouchPose.Spine1Deg;
        // 蹲行收臂：绕**骨架空间**的 X 轴转，不是骨骼局部轴。
        // 左右手臂骨的局部轴并不镜像（tools/probe_arm_axes.gd 实测：右侧 Z+ 会把手臂甩到身后，
        // 左侧 Z+ 才是抬到胸前），所以局部轴只能一侧一侧地对；骨架 X 是同一条横轴，
        // 绕它转两只手一起往前抬，天然对称。手臂下垂时要往前摆＝绕骨架 **−X**（模型整体转了 180°，
        // 骨架 +X 落在人物的 −X 上；第一版用 +X，实测手往身后甩了 22cm）。
        private const float CrouchUpperArmDeg = Player.CrouchPose.UpperArmDeg;
        private const float CrouchElbowDeg = Player.CrouchPose.ElbowDeg;
        // 跳跃没有独立 clip：起跳后冻结 idle，按竖直速度叠一个对称收腿。
        // 竖直速度越大越接近顶点，收腿越深；落地前自动放平，避免空中还在跑步。
        private const float AirBlendSpeed = 10f;
        private const float AirThighDeg = 18f;
        private const float AirKneeDeg = 60f;
        private const float AirSpineDeg = 4f;
        // 站立定格帧：扫完整条 2s 步行循环（tools/probe_idle_frame.gd），
        // t=0.25 时两脚踝都在 0.140、差 0.000，是唯一「双脚都在地上」的 passing 相；
        // 用 rest 姿态站立会让手臂张成 A-pose，所以站立也借这一帧。
        private const float IdlePoseSeconds = 0.25f;

        private void ApplyCrouchPose(float delta)
        {
            if (_skel == null || _aiModelNode == null)
                return;
            EnsureBendAxes();
            // 怠速：动画保持播放但 speed_scale=0（每帧重写姿态，叠加的旋转才不会累积）
            if (_idleHold)
            {
                _skel.ResetBonePoses();
            }
            // 第一次调用时（还没加任何蹲姿）量一次 rest 姿态的最低踝高，作为钉地基准
            if (float.IsNaN(_ankleRestHeight))
            {
                _skel.ResetBonePoses();
                float probe = LowestAnkleY();
                if (float.IsNaN(probe))
                    return;
                _ankleRestHeight = probe;
            }
            float want = _owner.IsCrouching && !_poseLocked && !_crouchClipActive && !_seated ? 1f : 0f;
            _crouchBlend = Mathf.MoveToward(_crouchBlend, want, CrouchBlendSpeed * delta);
            bool posing = _crouchBlend > 0.0005f;
            // 站立定格帧是步行循环的最高点（脚离地 4.5cm），站立时也要钉地
            bool grounding = posing || Mathf.Abs(_gaitScale) < 0.02f;
            if (!posing && !grounding && Mathf.Abs(_crouchOffset) <= 0.0005f)
            {
                if (_crouchPosed)
                {
                    _crouchOffset = 0f;
                    _aiModelNode.Position = AiModelOffset;
                    _crouchPosed = false;
                }
                return;
            }

            float thigh = Mathf.DegToRad(CrouchThighDeg) * _crouchBlend;
            float knee = Mathf.DegToRad(CrouchKneeDeg) * _crouchBlend;
            BendBone(_upLegBoneL, thigh);
            BendBone(_upLegBoneR, thigh);
            BendBone(_shinBoneL, -knee);
            BendBone(_shinBoneR, -knee);
            // 脚背补偿：小腿回了 knee，脚要保持原来的朝向就得转回来。
            // 不猜脚骨轴向，直接把脚掌朝向钉回静止姿态（见 LevelFoot）。
            LevelFoot(_footBoneL, _crouchBlend);
            LevelFoot(_footBoneR, _crouchBlend);
            // M7BQ：上身前倾一点，否则侧看是「深蹲」不是「潜行蹲」。
            // 只动两节脊柱，头不单独补——补错方向反而会仰头。
            BendBone(_spineBone, Mathf.DegToRad(CrouchSpineDeg) * _crouchBlend);
            BendBone(_spine1Bone, Mathf.DegToRad(CrouchSpine1Deg) * _crouchBlend);
            // M7BR：手臂也收一点——上臂前摆 10°、肘弯 70°，手抬到身前；
            // 不这样做的话蹲行还是站着的摆臂，侧看头重脚轻。
            float upperArm = Mathf.DegToRad(CrouchUpperArmDeg) * _crouchBlend;
            float elbow = Mathf.DegToRad(CrouchElbowDeg) * _crouchBlend;
            BendBone(_upperArmBoneL, upperArm);
            BendBone(_upperArmBoneR, upperArm);
            PoseElbow(_foreArmBoneL, _elbowFixL, elbow);
            PoseElbow(_foreArmBoneR, _elbowFixR, elbow);

            if (grounding)
            {
                float lowest = LowestAnkleY();
                if (!float.IsNaN(lowest))
                {
                    // LowestAnkleY 已经含当前 offset，所以 need 是「还差多少」，
                    // 按比例累加（直接赋值会变成残差归零、身体停在半路）。
                    float need = _ankleRestHeight - lowest;
                    _crouchOffset += need * Mathf.Clamp(CrouchLiftSpeed * delta, 0f, 1f);
                }
            }
            else
            {
                // 正常走路时放开钉地，免得把步态的起伏压平
                _crouchOffset = Mathf.MoveToward(_crouchOffset, 0f, CrouchLiftSpeed * delta);
            }
            _crouchPosed = true;
            _aiModelNode.Position = AiModelOffset + new Vector3(0f, _crouchOffset, 0f);
        }

        /// <summary>把双腿骨恢复到绑定姿态，去掉 walk passing 相残留的左右不对称。</summary>
        private void ResetLegPoseToRest()
        {
            if (_skel == null)
                return;
            int[] bones = { _hipsBone, _spineBone, _spine1Bone,
                _upLegBoneL, _upLegBoneR, _shinBoneL, _shinBoneR, _footBoneL, _footBoneR };
            foreach (int bone in bones)
            {
                if (bone < 0)
                    continue;
                Transform3D rest = _skel.GetBoneRest(bone);
                _skel.SetBonePosePosition(bone, rest.Origin);
                _skel.SetBonePoseRotation(bone, rest.Basis.GetRotationQuaternion());
            }
        }

        /// <summary>空中以 walk passing 为底、叠对称收腿；不依赖 jump clip，落地由 locomotion 接管。</summary>
        private void ApplyJumpPose()
        {
            if (_skel == null || _aiModelNode == null || _airBlend <= 0.0005f)
                return;
            EnsureBendAxes();
            // 顶点附近 tuck=1，起跳/落地 tuck=0；用 smoothstep 让过渡不突然。
            float raw = Mathf.Clamp(1f - Mathf.Abs(_owner.Velocity.Y) / 4.5f, 0f, 1f);
            float tuck = raw * raw * (3f - 2f * raw);
            float blend = _airBlend;
            // 收腿是对称的：两条大腿一起往前抬、小腿一起回折。
            // 原来左右取相反符号（+L/−R），在局部 X 轴上确实是「对称」，
            // 换成真正的矢状面轴后就变成一条腿前一条腿后的大劈叉——必须同号。
            float thigh = Mathf.DegToRad(10f + AirThighDeg * tuck) * blend;
            float knee = Mathf.DegToRad(18f + AirKneeDeg * tuck) * blend;
            // 空中也要把上身的耸肩/含胸清掉，否则背影还是弓着
            ResetUpperBody();
            BendBone(_upLegBoneL, thigh);
            BendBone(_upLegBoneR, thigh);
            BendBone(_shinBoneL, -knee);
            BendBone(_shinBoneR, -knee);
            LevelFoot(_footBoneL, blend);
            LevelFoot(_footBoneR, blend);
            BendBone(_spineBone, Mathf.DegToRad(AirSpineDeg * tuck) * blend);
            // 手臂向后下方压，避免空中还保持待机时的抱手姿势。
            float arm = Mathf.DegToRad(8f + 14f * tuck) * blend;
            BendBone(_upperArmBoneL, -arm);
            BendBone(_upperArmBoneR, -arm);
            PoseElbow(_foreArmBoneL, _elbowFixL, Mathf.DegToRad(18f) * blend);
            PoseElbow(_foreArmBoneR, _elbowFixR, Mathf.DegToRad(18f) * blend);
        }

        /// <summary>
        /// HQ-07c 程序化步态：走与跑共用一条矢状面两骨 IK。把 walk 冻结在 passing 相，
        /// 腿按「支撑相脚踩世界、摆动相抬脚画弧」重写，手臂从 passing 相叠前后摆，
        /// 彻底绕开 clip 的交叉腿与超高步频。
        /// 走/跑只换步幅、占空比、抬脚高度与摆臂：跑步 duty&lt;0.5，双脚离地相自然出现，
        /// 不再靠把 clip 播到 3.6 倍去凑地速（那是「碎步风暴 + 滑步」的来源）。
        /// </summary>
        private void ApplyWalkPose(float delta)
        {
            if (_skel == null || _aiModelNode == null)
                return;
            float speed = new Vector2(_owner.Velocity.X, _owner.Velocity.Z).Length();
            bool gait = ProceduralGaitActive(speed)
                && (_activeClip == _clipWalk || _activeClip == _clipRun)
                && Mathf.Abs(_gaitScale) > 0.05f;
            if (!gait && _walkBlend <= 0.0005f)
            {
                _walkBlend = 0f;
                return;
            }
            EnsureWalkLegMetrics();
            if (_walkLegA <= 0f)
                return;
            EnsureBendAxes();
            // 起步 / 停步都走 10→0 的渐变：停步时腿不是「啪」一下从跨步跳回 idle，
            // 而是在 idle clip 的底姿上把步幅按同一个系数收回去（150ms 量级）。
            _walkBlend = Mathf.MoveToward(_walkBlend, gait ? 1f : 0f, (gait ? 10f : 8f) * delta);
            if (_walkBlend <= 0.0005f)
            {
                _walkBlend = 0f;
                if (_aiModelNode != null && !_crouchPosed)
                    _aiModelNode.Position = AiModelOffset + new Vector3(0f, _crouchOffset, 0f);
                return;
            }

            bool running = _owner.IsRunning;
            float halfSwing = running
                ? Mathf.Clamp(speed * 0.09f, 0.22f, RunHalfSwingMax)
                : WalkCycleMeters * WalkDuty * 0.5f;
            float duty = running ? RunDuty : WalkDuty;
            float lift = running ? RunFootLift : WalkFootLift;
            float hipDrop = running ? RunHipDrop : WalkHipDrop;
            float armDeg = running ? RunArmDeg : WalkArmDeg;
            float elbowDeg = running ? RunElbowDeg : WalkElbowDeg;
            float leanDeg = running ? RunSpineDeg : WalkSpineDeg;

            // 底座冻在 passing 相：手臂自然下垂、躯干中立。腿随后整体复位重写。
            // 停步渐变期间不再钉底座——那时底座已经 crossfade 到 idle，硬钉会打架。
            if (gait)
            {
                PlayAiClip(_clipWalk);
                _aiAnim!.SpeedScale = 0f;
                double length = _aiAnim.CurrentAnimationLength;
                if (length > 0.01)
                    _aiAnim.Seek(length * 0.25, true);
                ResetLegBonesToRest();
                ResetUpperBody();
            }

            float cycleMeters = Mathf.Max(0.25f, 2f * halfSwing / duty);
            if (gait)
            {
                _walkPhase = Mathf.Wrap(_walkPhase + speed / cycleMeters * Mathf.Tau * delta,
                    0f, Mathf.Tau);
            }
            float b = _walkBlend;
            // 竖直起伏：一个周期两步 → 频率 ×2；支撑中点最低、腾空中点最高。
            // 只靠腿的屈伸而身体高度不变，跑起来会读成「蹲着挪」——这 4.5cm 是跑姿的关键。
            float bounceAmp = running ? RunBounce : WalkBounce;
            float phase01 = _walkPhase / Mathf.Tau;
            float bounce = -bounceAmp
                * Mathf.Cos(Mathf.Tau * 2f * (phase01 - duty * 0.5f)) * b;
            // 身体沉下去多少，脚的目标就要在模型空间里抬回来多少，否则支撑脚会跟着沉进地面。
            float hipH = _walkHipToAnkle - hipDrop * b + bounce;

            // 髋下沉：脚保持 rest 踝高贴地，靠 Hips 骨在位（脚不穿地、身体微屈膝）。
            if (_hipsBone >= 0)
            {
                Transform3D hipsRest = _skel.GetBoneRest(_hipsBone);
                _skel.SetBonePosePosition(_hipsBone,
                    hipsRest.Origin + new Vector3(0f, -hipDrop * b / _walkSkelScale, 0f));
            }

            SolveWalkLeg(_upLegBoneL, _shinBoneL, _footBoneL, _walkPhase, halfSwing, hipH, b, duty, lift);
            SolveWalkLeg(_upLegBoneR, _shinBoneR, _footBoneR,
                Mathf.Wrap(_walkPhase + Mathf.Pi, 0f, Mathf.Tau), halfSwing, hipH, b, duty, lift);

            float armL = Mathf.DegToRad(armDeg) * Mathf.Sin(_walkPhase + Mathf.Pi) * b;
            float armR = Mathf.DegToRad(armDeg) * Mathf.Sin(_walkPhase) * b;
            BendBone(_upperArmBoneL, armL);
            BendBone(_upperArmBoneR, armR);
            // walk clip 的 passing 帧 + rest 姿态都把肘弯烘进去了（静止肘角 ~67°，
            // 正面看像「端着手机」）。摆臂前先掰掉大部分肘弯，再叠自己的肘角。
            PoseElbow(_foreArmBoneL, _elbowFixL, Mathf.DegToRad(elbowDeg) * b);
            PoseElbow(_foreArmBoneR, _elbowFixR, Mathf.DegToRad(elbowDeg) * b);
            if (leanDeg > 0f)
                BendBone(_spineBone, Mathf.DegToRad(leanDeg) * b);

            // 整体竖直位移（含蹲姿已有的 offset，两者不会同时非零）
            if (_aiModelNode != null)
                _aiModelNode.Position = AiModelOffset + new Vector3(0f, _crouchOffset + bounce, 0f);
        }

        /// <summary>单腿 IK：脚在半周期内沿地面从髋前扫到髋后，摆动相抬脚画弧。</summary>
        private void SolveWalkLeg(int upBone, int shinBone, int footBone,
            float phase, float halfSwing, float hipH, float blend, float duty, float liftMeters)
        {
            float p = Mathf.Wrap(phase / Mathf.Tau, 0f, 1f);
            float zf;
            float lift;
            if (p < duty)
            {
                float t = p / duty;
                zf = halfSwing * (1f - 2f * t);
                lift = 0f;
            }
            else
            {
                float t = (p - duty) / (1f - duty);
                zf = -halfSwing + 2f * halfSwing * t;
                lift = liftMeters * Mathf.Sin(t * Mathf.Pi);
            }
            float hf = hipH - lift;
            float d = Mathf.Sqrt(zf * zf + hf * hf);
            float reach = _walkLegA + _walkLegB - 0.004f;
            d = Mathf.Clamp(d, 0.15f, reach);
            float alpha = Mathf.Atan2(zf, hf);
            float beta = Mathf.Acos(Mathf.Clamp(
                (_walkLegA * _walkLegA + d * d - _walkLegB * _walkLegB)
                / (2f * _walkLegA * d), -1f, 1f));
            float knee = Mathf.Pi - Mathf.Acos(Mathf.Clamp(
                (_walkLegA * _walkLegA + _walkLegB * _walkLegB - d * d)
                / (2f * _walkLegA * _walkLegB), -1f, 1f));
            float thigh = alpha + beta;
            BendBone(upBone, thigh * blend);
            BendBone(shinBone, -knee * blend);
            LevelFoot(footBone, blend);
        }

        /// <summary>读一次大腿/小腿长与髋踝竖直距（rest，模型局部）。</summary>
        private void EnsureWalkLegMetrics()
        {
            if (_walkLegA > 0f || _skel == null)
                return;
            if (_upLegBoneL < 0 || _shinBoneL < 0 || _footBoneL < 0)
                return;
            Transform3D hip = _skel.GetBoneGlobalRest(_upLegBoneL);
            Transform3D knee = _skel.GetBoneGlobalRest(_shinBoneL);
            Transform3D ankle = _skel.GetBoneGlobalRest(_footBoneL);
            // 骨架空间与主角空间之间有导入缩放：腿长/髋高/下沉都换算到主角空间（米）。
            Transform3D skelToAvatar = GlobalTransform.AffineInverse() * _skel.GlobalTransform;
            _walkSkelScale = skelToAvatar.Basis.Scale.Y;
            if (_walkSkelScale <= 0.01f)
                _walkSkelScale = 1f;
            _walkLegA = (knee.Origin - hip.Origin).Length() * _walkSkelScale;
            _walkLegB = (ankle.Origin - knee.Origin).Length() * _walkSkelScale;
            _walkHipToAnkle = (hip.Origin.Y - ankle.Origin.Y) * _walkSkelScale;
            if (_walkHipToAnkle <= 0.2f)
                _walkHipToAnkle = _walkLegA + _walkLegB;
            GD.Print($"HQ-07c walk IK legA={_walkLegA:F3} legB={_walkLegB:F3} " +
                $"hipToAnkle={_walkHipToAnkle:F3}");
        }

        private void ResetLegBonesToRest()
        {
            if (_skel == null)
                return;
            int[] bones = { _upLegBoneL, _upLegBoneR, _shinBoneL, _shinBoneR,
                _footBoneL, _footBoneR };
            foreach (int bone in bones)
            {
                if (bone < 0)
                    continue;
                Transform3D rest = _skel.GetBoneRest(bone);
                _skel.SetBonePosePosition(bone, rest.Origin);
                _skel.SetBonePoseRotation(bone, rest.Basis.GetRotationQuaternion());
            }
        }

        /// <summary>把单根骨写回静止姿态（用来清掉 clip 里烘死的肘弯等底姿态）。</summary>
        private void ResetBoneToRest(int bone)
        {
            if (_skel == null || bone < 0)
                return;
            _skel.SetBonePoseRotation(bone, _skel.GetBoneRest(bone).Basis.GetRotationQuaternion());
        }

        /// <summary>
        /// 清掉 clip 烘进上身的耸肩 / 含胸 / 低头，回到直立底姿态。
        /// walk clip 的 passing 帧肩胛是往前扣的，背影看就是「弓着腰、头缩进肩里」；
        /// 腿和手臂都由 IK 接管之后，上身没有理由再跟着 clip 走。
        /// </summary>
        private void ResetUpperBody()
        {
            ResetBoneToRest(_spineBone);
            ResetBoneToRest(_spine1Bone);
            ResetBoneToRest(_upperChestBone);
            ResetBoneToRest(_neckBone);
            ResetBoneToRest(_headBone);
            ResetBoneToRest(_shoulderBoneL);
            ResetBoneToRest(_shoulderBoneR);
        }

        /// <summary>
        /// 屈伸：绕**骨架空间的左右横轴**转一段（正值＝向前/屈），方向和符号逐骨标定。
        /// 这套 Tripo 骨（v4/v3）的局部轴不是「X 就是前后」——实测绕局部 X 转是外展
        /// （腿往侧面甩、脚掌横着扫），绕局部 Z 才是矢状面屈伸；手臂骨的静止基还带
        /// 45° 左右的 roll，局部轴根本对不齐，所以统一走骨架横轴。
        /// pose 是「相对父骨的绝对朝向」（rest 时的 pose 就等于 rest），
        /// 想在骨架空间多转 A，写回 P⁻¹·A·P·pose 即可（P＝父骨当前全局旋转）。
        /// </summary>
        private void BendBone(int bone, float radians)
        {
            if (_skel == null || bone < 0 || Mathf.Abs(radians) < 0.00001f)
                return;
            Vector3 axis = _bendAxis.TryGetValue(bone, out Vector3 stored) ? stored : Vector3.Forward;
            int parent = _skel.GetBoneParent(bone);
            Quaternion parentRotation = parent >= 0
                ? _skel.GetBoneGlobalPose(parent).Basis.GetRotationQuaternion()
                : Quaternion.Identity;
            Quaternion world = new(axis, radians);
            Quaternion local = parentRotation.Inverse() * world * parentRotation;
            Quaternion q = _skel.GetBonePoseRotation(bone);
            _skel.SetBonePoseRotation(bone, local * q);
        }

        /// <summary>
        /// 逐骨算出「绕骨架横轴正转时末端往哪走」，把方向统一成「正角度＝向前」。
        /// 只读 rest 坐标、不写姿态，首帧量一次即可，不会有姿态闪一帧的副作用。
        /// </summary>
        private void EnsureBendAxes()
        {
            if (_bendReady || _skel == null || _upLegBoneL < 0 || _footBoneL < 0)
                return;
            _bendReady = true;
            CalibrateBend(_upLegBoneL, _toeBoneL >= 0 ? _toeBoneL : _footBoneL, "Left_UpperLeg");
            CalibrateBend(_upLegBoneR, _toeBoneR >= 0 ? _toeBoneR : _footBoneR, "Right_UpperLeg");
            CalibrateBend(_shinBoneL, _toeBoneL >= 0 ? _toeBoneL : _footBoneL, "Left_LowerLeg");
            CalibrateBend(_shinBoneR, _toeBoneR >= 0 ? _toeBoneR : _footBoneR, "Right_LowerLeg");
            CalibrateBend(_spineBone, _headBone, "Spine");
            CalibrateBend(_spine1Bone, _headBone, "Chest");
            CalibrateBend(_upperArmBoneL, _handBoneL, "Left_UpperArm");
            CalibrateBend(_upperArmBoneR, _handBoneR, "Right_UpperArm");
            CalibrateBend(_foreArmBoneL, _handBoneL, "Left_LowerArm");
            CalibrateBend(_foreArmBoneR, _handBoneR, "Right_LowerArm");
            _elbowFixL = ElbowRestFix(_upperArmBoneL, _foreArmBoneL, _handBoneL);
            _elbowFixR = ElbowRestFix(_upperArmBoneR, _foreArmBoneR, _handBoneR);
            GD.Print($"RIG-AXIS elbowFix L={Mathf.RadToDeg(_elbowFixL.GetAngle()):F1}deg " +
                     $"R={Mathf.RadToDeg(_elbowFixR.GetAngle()):F1}deg");
        }

        /// <summary>把前臂方向转到上臂方向的最短弧（骨架空间），用来清掉 rest 自带的肘弯。</summary>
        private Quaternion ElbowRestFix(int upper, int fore, int hand)
        {
            if (_skel == null || upper < 0 || fore < 0 || hand < 0)
                return Quaternion.Identity;
            Vector3 u = (_skel.GetBoneGlobalRest(fore).Origin
                - _skel.GetBoneGlobalRest(upper).Origin).Normalized();
            Vector3 f = (_skel.GetBoneGlobalRest(hand).Origin
                - _skel.GetBoneGlobalRest(fore).Origin).Normalized();
            if (u.LengthSquared() < 0.5f || f.LengthSquared() < 0.5f)
                return Quaternion.Identity;
            return new Quaternion(f, u);
        }

        /// <summary>在当前姿态上叠一段骨架空间的任意旋转（BendBone 的通用版）。</summary>
        private void RotateBoneSkeleton(int bone, Quaternion delta)
        {
            if (_skel == null || bone < 0)
                return;
            int parent = _skel.GetBoneParent(bone);
            Quaternion p = parent >= 0
                ? _skel.GetBoneGlobalPose(parent).Basis.GetRotationQuaternion()
                : Quaternion.Identity;
            Quaternion local = p.Inverse() * delta * p;
            _skel.SetBonePoseRotation(bone, local * _skel.GetBonePoseRotation(bone));
        }

        /// <summary>先把肘掰直（清掉 rest 肘弯），再按需要弯到目标角度。</summary>
        private void PoseElbow(int foreArmBone, Quaternion fix, float radians)
        {
            if (foreArmBone < 0)
                return;
            ResetBoneToRest(foreArmBone);
            // 只掰 65%：完全掰直会把袖口/下摆上那些绑定到前臂的顶点拉出细刺
            // （实测：--no-elbow-fix 时刺消失，掰直就出现）。留一点肘弯既自然又不拉丝。
            RotateBoneSkeleton(foreArmBone, Quaternion.Identity.Slerp(fix, ElbowFixWeight));
            BendBone(foreArmBone, radians);
        }

        private const float ElbowFixWeight = 0.65f;

        private void CalibrateBend(int bone, int effector, string label)
        {
            if (bone < 0 || effector < 0 || _skel == null)
                return;
            Transform3D skelToAvatar = GlobalTransform.AffineInverse() * _skel.GlobalTransform;
            Basis avatarToSkel = skelToAvatar.Basis.Inverse();
            Vector3 lateral = (avatarToSkel * Vector3.Right).Normalized();
            Vector3 forward = (avatarToSkel * Vector3.Forward).Normalized();
            // 绕 lateral 正转 θ 时，末端相对关节 r 的速度是 θ·(lateral × r)：
            // 它朝前就是「正角度＝前摆」，否则反过来。全程只读 rest 坐标，不写姿态，
            // 不依赖当前帧的缓存（实测：靠模拟试转会因为 global pose 缓存滞后量出 1.6m 假值）。
            Vector3 r = _skel.GetBoneGlobalRest(effector).Origin
                - _skel.GetBoneGlobalRest(bone).Origin;
            float score = lateral.Cross(r).Dot(forward);
            float sign = score >= 0f ? 1f : -1f;
            _bendAxis[bone] = lateral * sign;
            GD.Print($"RIG-AXIS {label} bone={bone} sign={sign:+0;-0} score={score:F4}");
        }

        /// <summary>
        /// 脚掌钉平：把脚骨在骨架空间的朝向写回静止姿态，抵消大腿＋小腿的累计旋转。
        /// 不去猜「脚骨的哪根局部轴是俯仰」——这套骨的脚骨三根轴都不干净（绕 Z 是横扫、
        /// 绕 X 是俯仰带侧偏）。pose 是相对父骨的绝对朝向，所以直接写
        /// P⁻¹·restGlobal 就能让脚掌回到静止朝向（实测与 rest basis 逐项相同）。
        /// </summary>
        private void LevelFoot(int bone, float weight)
        {
            if (_skel == null || bone < 0 || weight <= 0.0001f)
                return;
            int parent = _skel.GetBoneParent(bone);
            if (parent < 0)
                return;
            Quaternion p = _skel.GetBoneGlobalPose(parent).Basis.GetRotationQuaternion();
            Quaternion restGlobal = _skel.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion();
            Quaternion want = p.Inverse() * restGlobal;
            Quaternion q = _skel.GetBonePoseRotation(bone);
            _skel.SetBonePoseRotation(bone, weight >= 0.999f ? want : q.Slerp(want, weight));
        }

        /// <summary>两只脚踝在本节点（原点在脚底）坐标系里的最低高度。</summary>
        private float LowestAnkleY()
        {
            if (_skel == null || _footBoneL < 0 || _footBoneR < 0)
                return float.NaN;
            Transform3D skelToAvatar = GlobalTransform.AffineInverse() * _skel.GlobalTransform;
            float l = (skelToAvatar * _skel.GetBoneGlobalPose(_footBoneL).Origin).Y;
            float r = (skelToAvatar * _skel.GetBoneGlobalPose(_footBoneR).Origin).Y;
            return Mathf.Min(l, r);
        }

        private void ResetCrouchPose()
        {
            _crouchBlend = 0f;
            _crouchOffset = 0f;
            _crouchPosed = false;
            if (_aiModelNode != null)
                _aiModelNode.Position = AiModelOffset;
        }

        /// <summary>当前播放倍率（取证打印用，负数表示倒退）。</summary>
        public float GaitScale => _gaitScale;

        /// <summary>HQ-07c：正常走是否已由程序化 IK 步态接管（播放倍率不再参与推进）。</summary>
        public bool ProceduralWalkActive => _walkBlend > 0.5f;

        /// <summary>当前实际加载的主角资产文件名（HQ 取证日志用）。</summary>
        public string AssetFile => _aiAssetFile;

        /// <summary>当前资产是否带 walk/run 位移 clip。</summary>
        public bool HasLocomotion => _hasLocomotion;

        /// <summary>M7BO 取证：两只脚踝骨的世界坐标（脚底贴地判据用）。</summary>
        public bool TryGetFootWorld(out Vector3 left, out Vector3 right)
        {
            left = right = Vector3.Zero;
            if (_skel == null || _footBoneL < 0 || _footBoneR < 0)
            {
                return false;
            }
            Transform3D xform = _skel.GlobalTransform;
            left = xform * _skel.GetBoneGlobalPose(_footBoneL).Origin;
            right = xform * _skel.GetBoneGlobalPose(_footBoneR).Origin;
            return true;
        }

        /// <summary>M7BP 取证：一侧腿的髋/膝/踝世界坐标与膝角（度）。</summary>
        public bool TryGetLegWorld(bool left, out Vector3 hip, out Vector3 knee, out Vector3 ankle, out float kneeDeg)
        {
            hip = knee = ankle = Vector3.Zero;
            kneeDeg = 0f;
            if (_skel == null)
            {
                return false;
            }
            int up = left ? _upLegBoneL : _upLegBoneR;
            int shin = left ? _shinBoneL : _shinBoneR;
            int foot = left ? _footBoneL : _footBoneR;
            if (up < 0 || shin < 0 || foot < 0)
            {
                return false;
            }
            Transform3D xform = _skel.GlobalTransform;
            hip = xform * _skel.GetBoneGlobalPose(up).Origin;
            knee = xform * _skel.GetBoneGlobalPose(shin).Origin;
            ankle = xform * _skel.GetBoneGlobalPose(foot).Origin;
            Vector3 a = hip - knee;
            Vector3 b = ankle - knee;
            if (a.LengthSquared() < 0.000001f || b.LengthSquared() < 0.000001f)
            {
                return false;
            }
            kneeDeg = Mathf.RadToDeg(a.AngleTo(b));
            return true;
        }

        /// <summary>M7BP 取证：蹲姿混合值与身体下沉量（米，负值=下沉）。</summary>
        public float CrouchBlend => _crouchBlend;
        public float CrouchOffset => _crouchOffset;

        /// <summary>M7BP 调试：当前姿态下最低脚踝（本节点空间）与站立踝高。</summary>
        public float DebugLowestAnkleY => LowestAnkleY();
        public float DebugAnkleRestHeight => _ankleRestHeight;
        public bool DebugAnimPlaying => _aiAnim?.IsPlaying() ?? false;
        public bool DebugIdleHold => _idleHold;
        public float DebugGaitScale => _gaitScale;
        public float DebugAirBlend => _airBlend;
        /// <summary>WO-09d 取证：当前实际在播的 clip 名（张望/坐姿都要看这一眼）。</summary>
        public string DebugActiveClip => _activeClip;

        /// <summary>CTL-01 取证：第三人称当前实际相机距离（贴墙拉近后应明显小于 CamDist）。</summary>
        public float DebugCameraDistance => _currentCamDistance;

        /// <summary>T1 取证：当前实际生效的侧偏（米，含收臂时的同比缩放）。</summary>
        public float DebugCameraSide => _camDist > 0.01f
            ? _currentCamSide * Mathf.Clamp(_currentCamDistance / _camDist, 0f, 1f)
            : _currentCamSide;

        /// <summary>M7BP 取证：头骨世界坐标（蹲下后整体高度变化）。</summary>
        public bool TryGetHeadWorld(out Vector3 head)
        {
            head = Vector3.Zero;
            if (_skel == null)
            {
                return false;
            }
            int bone = _skel.FindBone("Head");
            if (bone < 0)
            {
                return false;
            }
            head = _skel.GlobalTransform * _skel.GetBoneGlobalPose(bone).Origin;
            return true;
        }

        /// <summary>
        /// WO-09d 取证：头骨相对**静止姿态**转过了多少度。
        /// 用「当前全局骨姿 vs 静止骨姿」的相对基矢取角，不去猜资产里的骨轴朝向——
        /// 轴口径猜错会把 74° 读成 12° 这种假数（look_back 的判据就是「头到底转过去没有」，
        /// 而头骨原点绕自身关节转，位移几乎不变，量坐标是量不出来的）。
        /// </summary>
        public float DebugHeadTurnDeg()
        {
            if (_skel == null)
            {
                return float.NaN;
            }
            int bone = _skel.FindBone("Head");
            if (bone < 0)
            {
                return float.NaN;
            }
            // Godot 4.7 的 C# 绑定里是 Basis.Inverse()（不是 GDScript 的 inverted()），
            // 也没有 Basis.GetRotationAngle()：取角走 Basis→Quaternion 再 2·acos(|w|)，
            // 与轴角表示等价且与轴序无关——不猜资产里的骨轴朝向。
            Basis rel = _skel.GetBoneRest(bone).Basis.Inverse()
                * _skel.GetBoneGlobalPose(bone).Basis;
            Quaternion q = new(rel);
            return Mathf.RadToDeg(2f * Mathf.Acos(Mathf.Clamp(Mathf.Abs(q.W), 0f, 1f)));
        }

        /// <summary>M7BR 取证：左右手骨的世界坐标（收臂是否真的把手抬到身前）。</summary>
        public bool TryGetHandWorld(bool left, out Vector3 hand)
        {
            hand = Vector3.Zero;
            int bone = left ? _skel?.FindBone("LeftHand") ?? -1 : _skel?.FindBone("RightHand") ?? -1;
            if (_skel == null || bone < 0)
            {
                return false;
            }
            hand = _skel.GlobalTransform * _skel.GetBoneGlobalPose(bone).Origin;
            return true;
        }

        public void EnableThirdPerson(bool on)
        {
            if (!on)
                EndDialogueCamera(false);
            // 取证/桌面机位：34° 长焦越肩；M7AM 把主角推到约 78% 屏高、画面左侧。
            _camSide = CamSide;
            _camHeight = CamHeight;
            _camDist = CamDist;
            _currentCamDistance = CamDist;
            _currentCamSide = CamSide;
            _third = on;
            Visible = on;
            _owner.SetCameraPitchOffset(on ? CamPitch : 0f);
            if (on)
            {
                _camera.Position = new Vector3(CamSide, CamHeight, CamDist);
                _camera.Rotation = new Vector3(CamPitch, 0f, 0f);
                _camera.Fov = CamFov;
            }
            else
            {
                _camera.Position = new Vector3(0f, 1.62f, 0f);
                _camera.Rotation = Vector3.Zero;
                _camera.Fov = 70f;
            }
        }

        /// <summary>
        /// 取证用：第三人称机位参数直改。_Process 每帧都会按 _camSide/_camHeight/_camDist
        /// 重写相机位置（UpdateCameraCollision），所以外部只能改这三个参数、改不了结果——
        /// 坐姿取证要一个斜前方的固定机位，dist 取负即把相机放到玩家前方。
        /// </summary>
        public void SetThirdPersonOffset(float side, float height, float dist)
        {
            _camSide = side;
            _camHeight = height;
            _camDist = dist;
            _currentCamDistance = dist;
            _currentCamSide = side;
        }

        /// <summary>
        /// 移动端第三人称：不走参考图的 34° 长焦贴背机位，改用 60°、4m 的常规越肩，
        /// 角色约占屏高 1/3，留出摇杆和路面的可视空间。
        /// </summary>
        public void SetMobileThirdPerson(bool on)
        {
            _camSide = MobileCamSide;
            _camHeight = MobileCamHeight;
            _camDist = MobileCamDist;
            _currentCamDistance = MobileCamDist;
            _currentCamSide = MobileCamSide;
            _third = on;
            Visible = on;
            _owner.SetCameraPitchOffset(0f); // 移动端常规越肩不做固定俯仰偏移
            if (on)
            {
                _camera.Position = new Vector3(MobileCamSide, MobileCamHeight, MobileCamDist);
                _camera.Rotation = new Vector3(0f, 0f, 0f);
                _camera.Fov = MobileCamFov;
            }
            else
            {
                _camera.Position = new Vector3(0f, 1.62f, 0f);
                _camera.Rotation = Vector3.Zero;
                _camera.Fov = 68f;
            }
        }

        // WO-01：PC 默认越肩。旧 1.72m/34° 在 16:9 下会把角色头部切出画外；
        // DLG/CTL-01（2026-12-13）：3.0m/40° 角色占屏约 78%，远高于任务书 25–40%；
        // 改为 4.0m/50°，角色约占屏 40%，同时留出对话机位/小房间收放空间。
        private const float CamSide = 0.85f;
        private const float CamHeight = 0.45f;
        private const float CamDist = 4.00f;
        private const float CamFov = 50f;
        private const float CamPitch = 0.02f;
        private const float MobileCamSide = 0.50f;
        private const float MobileCamHeight = 0.55f;
        private const float MobileCamDist = 4.00f;
        private const float MobileCamFov = 60f;
        // M7AL：参考人物的肩+背包横向剪影比当前模型宽约 18%，腿围保持克制。
        private const float AvatarWidthScale = 1.18f;
        private const float AvatarDepthScale = 1.06f;
        // 头部再单独放大，追平参考图 bob 发帽的相对宽度；高度只微调，避免颈缝。
        private const float AvatarHeadWidthScale = 1.12f;
        private const float AvatarHeadHeightScale = 1.03f;
        private const float AvatarHeadDepthScale = 1.08f;
        // M7AS：AI 主角原生身高 1.565m，统一放大到 1.7m；偏移来自同机位 A/B 实测
        // （脚底抬 8.6mm，横向/纵深按包围盒中心归零）。
        private const float AiModelScale = 1.0863f;
        /// <summary>v2 资产原生高 1.589m（Blender 静止姿态 bbox），放大到 1.7m。</summary>
        private const float V2ModelScale = 1.070f;
        /// <summary>Tripo 重贴图版 GLB 在 Blender 里做了数据级 +90°X 与 1.57 缩放，导出后与顶点色版同朝向，
        /// 原生身高 1.586m，放大到 1.7m。</summary>
        private const float TexturedModelScale = 1.072f;
        private static readonly Vector3 TexturedModelRotation = new(0f, 180f, 0f);
        private static readonly Vector3 AiModelOffset = new(-0.0009f, 0.0086f, 0.0326f);

        public bool ThirdPerson => _third;

        /// <summary>
        /// P22 取证用：锁一个中步行进姿势（腿一前一后、手臂反摆），
        /// 避免静止时角色像一根木桩；不影响真实玩法的速度驱动动画。
        /// </summary>
        public void ApplyEvidenceWalkPose(float phase = 1.15f, float amp = 0.36f)
        {
            _poseLocked = true;
            if (_aiModel)
            {
                SeekAiWalk(0.6f);
                return;
            }
            if (_legL == null || _legR == null || _armL == null || _armR == null)
            {
                return;
            }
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

        /// <summary>
        /// WO-09c/d 坐下交互：坐下时 locomotion 整体让位给坐姿 clip，
        /// 起身后下一帧由 UpdateLocomotion 按实际速度接管（速度为 0 会回到 idle）。
        /// 没有对应 clip 时退化为原地站住（不摆假姿势）。
        /// onGround=true 走坐地版 sit（髋 0.17，草地/石阶），否则长凳版 sit_bench（髋 0.52）。
        /// </summary>
        public void SetSeated(bool seated, bool onGround = false)
        {
            string clip = seated ? (onGround ? _clipSit : _clipSitBench) : "";
            if (_seated == seated && _seatedOnGround == (seated && onGround))
            {
                return;
            }
            _seated = seated;
            _seatedOnGround = seated && onGround;
            if (_aiAnim == null)
            {
                return;
            }
            if (seated && clip.Length > 0)
            {
                _gaitScale = 1f;
                _gaitIdle = true;
                PlayAiClip(clip);
                _aiAnim.SpeedScale = 1f;
                return;
            }
            // 起身：立刻回到 idle，避免残留坐姿一帧
            _idleHold = false;
            PlayAiClip(_clipIdle.Length > 0 ? _clipIdle : _clipWalk);
            _aiAnim.SpeedScale = 1f;
        }

        /// <summary>
        /// WO-09d：播一次「回头张望」（look_back，48 帧 @30fps = 1.6s）。
        /// 只开窗不直接 Play——真正切 clip 在 UpdateLocomotion 里做，
        /// 这样「窗口期内玩家起步/蹲下」能被就地作废，而不是把腿钉在 idle 定格帧上。
        /// </summary>
        public void PlayGlance()
        {
            if (_clipLookBack.Length == 0)
            {
                return;
            }
            _glanceUntilMs = Time.GetTicksMsec() + 1600;
        }

        /// <summary>幻听落地即张望（DelusionSystem 发事件，观感层只认时机不给方向）。</summary>
        private void OnWhisper(DelusionWhisperEvent _)
        {
            PlayGlance();
        }

        /// <summary>
        /// DLG-03：真实交互的对话开始时，把相机从越肩切到双人机位。
        /// 只有 DialogueSystem.FocusNode 存在才接管；P1A/P1e 的假 NPC 不受影响。
        /// </summary>
        private void OnDialogueStarted(DialogueStartedEvent _)
        {
            if (!_third)
                return;

            var focus = DormitoryNotes.NPC.DialogueSystem.Instance?.FocusNode;
            if (focus == null || !GodotObject.IsInstanceValid(focus))
                return;

            _dialogueFocus = focus;
            _dialogueCamera = true;
            _camera.TopLevel = true;
            UpdateDialogueCamera(0f, true);
        }

        private void OnDialogueEnded(DialogueEndedEvent _)
        {
            EndDialogueCamera();
        }

        private void UpdateDialogueCamera(float delta, bool snap = false)
        {
            if (_dialogueFocus == null || !GodotObject.IsInstanceValid(_dialogueFocus))
            {
                EndDialogueCamera();
                return;
            }

            var (want, lookAt) = DormitoryNotes.Player.DialogueCameraRules.Frame(
                _owner.GlobalPosition - Vector3.Up * 0.85f,
                _dialogueFocus.GlobalPosition - Vector3.Up *
                (DormitoryNotes.NPC.DialogueSystem.Instance?.FocusFeetOffset ?? 0.85f));

            // DLG-03：双人越肩——玩家保留为前景背肩，NPC 正脸在视线中心。
            // 相机已按房间宽度夹在说话人前 1.10–2.35m；玩家胶囊不会被塞进镜头。
            float blend = snap ? 1f : 1f - Mathf.Exp(-10f * Mathf.Max(0f, delta));
            _camera.GlobalPosition = _camera.GlobalPosition.Lerp(want, blend);
            if (_camera.GlobalPosition.DistanceSquaredTo(lookAt) > 0.0001f)
                _camera.LookAt(lookAt, Vector3.Up);
            _camera.Fov = Mathf.Lerp(_camera.Fov, DormitoryNotes.Player.DialogueCameraRules.Fov, blend);
            Visible = true;
        }

        private void EndDialogueCamera(bool restore = true)
        {
            if (!_dialogueCamera && _dialogueFocus == null)
                return;

            _dialogueCamera = false;
            _dialogueFocus = null;
            _camera.TopLevel = false;
            if (!restore)
                return;

            _camera.Position = CameraLocalPosition();
            _camera.Rotation = new Vector3(CamPitch, 0f, 0f);
            _camera.Fov = CamFov;
            if (_third)
                Visible = _currentCamDistance > 1.1f;
        }

        public override void _ExitTree()
        {
            EndDialogueCamera(false);
            EventBus.Unsubscribe<DelusionWhisperEvent>(OnWhisper);
            EventBus.Unsubscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        public void ClearEvidenceWalkPose()
        {
            _poseLocked = false;
            if (_aiModel)
            {
                // M7BP：清姿势回到站立定格（passing 相，双脚在地），不要 rest 的 A-pose
                if (_hasLocomotion)
                {
                    PlayAiClip(_clipIdle);
                    _aiAnim!.SpeedScale = 1f;
                }
                else
                {
                    SeekAiWalk(IdlePoseSeconds);
                }
                _idleHold = false;
                _gaitIdle = true;
                _gaitScale = 0f;
                return;
            }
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

        // T1（2026-12-16）：窄走廊/小房间贴墙。旧实现两个口子：
        // ① 零半径射线擦着墙面就放行，近剪裁面(0.05m)把墙切进画面——2F 走廊整屏灰褐、医务室/广播室右半屏是墙；
        // ② 射线从头部打到带侧偏的 want，命中后却只缩 _currentCamDistance、侧偏仍钉在 0.5/0.85，
        //    相机落在平行侧移线上而不是射线上，窄走廊里正好被留在墙那侧。
        // 现在：先沿侧偏方向球扫掠（撞墙收侧偏），再沿「头→相机」整条偏移球扫掠（按安全比例同时缩距离与侧偏，
        // 相机始终留在射线上）。球半径 0.28m 大于近剪裁面，贴着墙也是整屏实体墙面而不是切面。
        private const float CamProbeRadius = 0.28f;
        private const float CamProbeMargin = 0.03f;

        /// <summary>越肩相机防穿墙：球扫掠收侧偏 + 收臂，相机始终留在「头→机位」射线上。</summary>
        private void UpdateCameraCollision(float delta)
        {
            // 取证机位允许负距离（相机放到角色前方），这种机位不做碰撞/淡出。
            if (_camDist <= 0.01f)
            {
                _camera.Position = new Vector3(_camSide, _camHeight, _camDist);
                _camera.Fov = CamFov;
                Visible = _third;
                return;
            }

            var space = _owner.GetWorld3D().DirectSpaceState;
            _camProbeShape ??= new SphereShape3D { Radius = CamProbeRadius };
            var exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
            // 起点放头部（不再带肩侧偏移）：带偏移时人贴着柱子站，起点会落进柱子内部。
            Vector3 head = _owner.GlobalPosition + new Vector3(0f, _camHeight, 0f);
            Basis basis = _owner.GlobalTransform.Basis;

            // 1) 收侧偏：沿肩侧方向球扫掠，撞到墙/门框就把侧偏收到撞点（走廊贴墙时相机收到正后方）。
            float allowedSide = _camSide;
            if (Mathf.Abs(_camSide) > 0.001f)
            {
                float sideSafe = CastSafeFraction(space, head, basis * new Vector3(_camSide, 0f, 0f), exclude);
                allowedSide = _camSide * sideSafe;
            }
            float sideSpeed = Mathf.Abs(allowedSide) < Mathf.Abs(_currentCamSide) ? 24f : 5f;
            _currentCamSide = Mathf.MoveToward(_currentCamSide, allowedSide, sideSpeed * delta);

            // 2) 收臂：沿整条偏移球扫掠；安全比例同时缩放侧偏与距离（CameraLocalPosition 按同一比例算 X）。
            Vector3 offset = basis * new Vector3(_currentCamSide, 0f, _camDist);
            float full = offset.Length();
            float target = _camDist;
            if (full > 0.001f)
            {
                float safe = CastSafeFraction(space, head, offset, exclude);
                float allowedLen = Mathf.Max(0f, full * safe - CamProbeMargin);
                target = Mathf.Max(0.05f, _camDist * (allowedLen / full));
            }

            // 收快放慢：贴墙时立刻拉近，离开墙面时缓慢回位，避免镜头“弹”。
            float speed = target < _currentCamDistance ? 24f : 5f;
            _currentCamDistance = Mathf.MoveToward(_currentCamDistance, target, speed * delta);
            _camera.Position = CameraLocalPosition();

            // 近距：FOV 从 50/60° 放宽到 58°，角色背/背包不再占满画面；
            // 小于 1.1m 时隐藏角色，退化成肩后第一人称，避免镜头穿进后脑。
            float close = Mathf.Clamp(
                (_camDist - _currentCamDistance) / Mathf.Max(0.01f, _camDist - 1.1f), 0f, 1f);
            _camera.Fov = Mathf.Lerp(CamFov, 58f, close);
            Visible = _currentCamDistance > 1.1f;
        }

        /// <summary>T1：从 from 沿 motion 球扫掠，返回不碰墙的安全比例 [0,1]；起点已重叠时 Godot 返回 0。</summary>
        private float CastSafeFraction(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 motion,
            Godot.Collections.Array<Rid> exclude)
        {
            var parameters = new PhysicsShapeQueryParameters3D
            {
                Shape = _camProbeShape,
                Transform = new Transform3D(Basis.Identity, from),
                Motion = motion,
                CollisionMask = uint.MaxValue,
                CollideWithBodies = true,
                CollideWithAreas = false,
                Exclude = exclude,
            };
            float[] cast = space.CastMotion(parameters);
            if (cast == null || cast.Length == 0)
                return 1f;
            return Mathf.Clamp(cast[0], 0f, 1f);
        }

        /// <summary>T1：相机本地坐标。收臂时侧偏按 _currentCamDistance/_camDist 同比缩，保证相机在射线上。</summary>
        private Vector3 CameraLocalPosition()
        {
            float ratio = _camDist > 0.01f
                ? Mathf.Clamp(_currentCamDistance / _camDist, 0f, 1f)
                : 1f;
            return new Vector3(_currentCamSide * ratio, _camHeight, _currentCamDistance);
        }

        public override void _Process(double delta)
        {
            if (!_third)
            {
                // 第一人称下主角不可见：蹲姿复位，切回第三人称时不会带着旧姿态
                if (_crouchPosed || _crouchBlend > 0f)
                {
                    ResetCrouchPose();
                }
                return;
            }

            if (_dialogueCamera)
                UpdateDialogueCamera((float)delta);
            else
                UpdateCameraCollision((float)delta);
            float speed = new Vector2(_owner.Velocity.X, _owner.Velocity.Z).Length();
            if (_poseLocked)
            {
                return;
            }
            if (_aiModel)
            {
                // 楼梯/路沿的瞬时空脚不触发跳姿：竖直速度足够大，或已经进入空中姿态才继续。
                bool airborne = !_owner.IsOnFloor() && !_seated &&
                    (_airBlend > 0.15f || Mathf.Abs(_owner.Velocity.Y) > 1.0f);
                if (airborne && _hasLocomotion)
                {
                    _airBlend = Mathf.MoveToward(_airBlend, 1f, AirBlendSpeed * (float)delta);
                    // 空中不播跑步：把 walk 停在 passing 相（双臂自然下垂、双脚并拢），
                    // 再叠对称收腿。直接用 rest 会变成 A-pose 张臂，用 idle 会带进抱手。
                    if (_skel != null)
                    {
                        if (_clipWalk.Length > 0)
                        {
                            PlayAiClip(_clipWalk);
                            _aiAnim!.SpeedScale = 0f;
                            double length = _aiAnim.CurrentAnimationLength;
                            if (length > 0.01)
                                _aiAnim.Seek(length * 0.25, true);
                            ResetLegPoseToRest();
                        }
                        else
                        {
                            _aiAnim!.Stop();
                            _skel.ResetBonePoses();
                        }
                    }
                    _gaitIdle = true;
                    _idleHold = false;
                    _crouchClipActive = false;
                }
                else
                {
                    _airBlend = Mathf.MoveToward(_airBlend, 0f, AirBlendSpeed * (float)delta);
                    UpdateAiWalk(_owner.Velocity, (float)delta);
                }
                ApplyJumpPose();
                ApplyCrouchPose((float)delta);
                ApplyWalkPose((float)delta);
                return;
            }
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
        // —— M7BM 裤侧白条：沿裤面自造一条窄带 ——
        // 为什么不做贴图/材质岛：v2 资产是 Tripo 单网格三槽（body/pack/head），body 那张
        // 2048 basecolor 是多视图烘焙的图集、外缝正好压在 chart 边上，往上画会跨岛串色；
        // 也没有独立「裤子」槽可以换材质。所以取裤腿外缝附近的顶点当控制点，
        // 按高度分箱、挤压出一条 offset 4mm 的窄带，骨权重抄最近的源顶点，
        // 作为**同一 MeshInstance3D 的追加 surface**——Skin 天然共用，走跑时跟着腿变形。
        private const float StripeBottom = 0.14f;
        private const float StripeTop = 0.70f;
        private const float StripeLegAxisX = 0.095f;
        private const float StripeLegAxisZ = -0.015f;
        private const float StripeHalfAngle = 0.30f;
        private const float StripeHalfWidth = 0.017f;
        private const float StripeNormalOffset = 0.004f;

        private static void AddPantsStripe(Node3D model)
        {
            MeshInstance3D? body = null;
            int surface = -1;
            foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false)
                .OfType<MeshInstance3D>())
            {
                if (mesh.Mesh == null)
                    continue;
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.GetActiveMaterial(i)?.ResourceName == "tripo_tex_material")
                    {
                        body = mesh;
                        surface = i;
                        break;
                    }
                }
                if (body != null)
                    break;
            }

            if (body?.Mesh is not ArrayMesh source || surface < 0)
                return;

            var arrays = source.SurfaceGetArrays(surface);
            var verts = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (verts.Length == 0)
                return;
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();

            var stripeVerts = new List<Vector3>();
            var stripeNormals = new List<Vector3>();
            var stripeBones = new List<int>();
            var stripeWeights = new List<float>();
            var stripeIndices = new List<int>();
            var sideRings = new int[2];

            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? 1f : -1f;
                int bins = Mathf.CeilToInt((StripeTop - StripeBottom) / 0.02f);
                var ringRadius = new float[bins];
                var srcVert = new int[bins];
                var bestAngle = new float[bins];
                for (int i = 0; i < bins; i++)
                {
                    srcVert[i] = -1;
                    bestAngle[i] = StripeHalfAngle + 1f;
                }

                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 p = verts[i];
                    if (p.Y < StripeBottom || p.Y > StripeTop)
                        continue;
                    float ax = sign * p.X;
                    if (ax < 0.03f)
                        continue;
                    float dx = ax - StripeLegAxisX;
                    float dz = p.Z - StripeLegAxisZ;
                    float ang = Mathf.Abs(Mathf.Atan2(dz, dx));
                    if (ang > StripeHalfAngle)
                        continue;
                    int bin = Mathf.FloorToInt((p.Y - StripeBottom) / 0.02f);
                    if (bin < 0 || bin >= bins)
                        continue;
                    // 取「离外缝最正」的那个顶点当该高度的表面点：窗口内最大半径会把
                    // 垂在腿边的手/胯部外扩一起抓进来（手正好落在 0.3 rad 边界上）。
                    if (ang < bestAngle[bin])
                    {
                        bestAngle[bin] = ang;
                        ringRadius[bin] = Mathf.Sqrt(dx * dx + dz * dz);
                        srcVert[bin] = i;
                    }
                }

                // 空箱用左右邻接线性补齐，再做一次 1-2-1 平滑：裤腿是连续曲面，
                // 分层顶点的疏密不该在条纹上读成锯齿。
                int firstValid = -1;
                int lastValid = -1;
                for (int b = 0; b < bins; b++)
                {
                    if (srcVert[b] < 0)
                        continue;
                    if (firstValid < 0)
                        firstValid = b;
                    lastValid = b;
                }
                if (firstValid < 0 || lastValid <= firstValid)
                    continue;
                for (int b = firstValid; b <= lastValid; b++)
                {
                    if (srcVert[b] >= 0)
                        continue;
                    int prev = b - 1;
                    while (prev >= firstValid && srcVert[prev] < 0)
                        prev--;
                    int next = b + 1;
                    while (next <= lastValid && srcVert[next] < 0)
                        next++;
                    if (prev >= firstValid && next <= lastValid)
                    {
                        float t = (b - prev) / (float)(next - prev);
                        ringRadius[b] = Mathf.Lerp(ringRadius[prev], ringRadius[next], t);
                        srcVert[b] = t < 0.5f ? srcVert[prev] : srcVert[next];
                    }
                    else if (prev >= firstValid)
                    {
                        ringRadius[b] = ringRadius[prev];
                        srcVert[b] = srcVert[prev];
                    }
                    else
                    {
                        ringRadius[b] = ringRadius[next];
                        srcVert[b] = srcVert[next];
                    }
                }
                var smoothed = new float[bins];
                for (int b = firstValid; b <= lastValid; b++)
                {
                    float left = b > firstValid ? ringRadius[b - 1] : ringRadius[b];
                    float right = b < lastValid ? ringRadius[b + 1] : ringRadius[b];
                    smoothed[b] = 0.25f * left + 0.5f * ringRadius[b] + 0.25f * right;
                }

                var rings = new List<(float Y, float R, int Src)>();
                for (int b = firstValid; b <= lastValid; b++)
                {
                    float r = smoothed[b];
                    if (r < 0.03f || r > 0.16f)
                        continue;
                    rings.Add((StripeBottom + (b + 0.5f) * 0.02f, r, srcVert[b]));
                }
                if (rings.Count < 2)
                    continue;
                sideRings[side] = rings.Count;

                int baseIndex = stripeVerts.Count;
                foreach ((float y, float radius, int src) in rings)
                {
                    float outer = radius + StripeNormalOffset;
                    float halfArc = StripeHalfWidth / Mathf.Max(radius, 0.02f);
                    for (int k = 0; k < 2; k++)
                    {
                        float theta = k == 0 ? -halfArc : halfArc;
                        float ct = Mathf.Cos(theta);
                        float st = Mathf.Sin(theta);
                        stripeVerts.Add(new Vector3(
                            sign * (StripeLegAxisX + outer * ct), y, StripeLegAxisZ + outer * st));
                        stripeNormals.Add(new Vector3(sign * ct, 0f, st).Normalized());
                        for (int b = 0; b < 4; b++)
                        {
                            int vi = src * 4 + b;
                            stripeBones.Add(src >= 0 && vi < bones.Length ? bones[vi] : 0);
                            stripeWeights.Add(src >= 0 && vi < weights.Length
                                ? weights[vi]
                                : (b == 0 ? 1f : 0f));
                        }
                    }
                }

                for (int r = 0; r + 1 < rings.Count; r++)
                {
                    int a0 = baseIndex + r * 2;
                    int a1 = a0 + 1;
                    int b0 = a0 + 2;
                    int b1 = a0 + 3;
                    stripeIndices.Add(a0);
                    stripeIndices.Add(a1);
                    stripeIndices.Add(b1);
                    stripeIndices.Add(a0);
                    stripeIndices.Add(b1);
                    stripeIndices.Add(b0);
                }
            }

            if (stripeIndices.Count == 0)
                return;

            var stripeArrays = new Godot.Collections.Array();
            stripeArrays.Resize((int)Mesh.ArrayType.Max);
            stripeArrays[(int)Mesh.ArrayType.Vertex] = stripeVerts.ToArray();
            stripeArrays[(int)Mesh.ArrayType.Normal] = stripeNormals.ToArray();
            stripeArrays[(int)Mesh.ArrayType.Bones] = stripeBones.ToArray();
            stripeArrays[(int)Mesh.ArrayType.Weights] = stripeWeights.ToArray();
            stripeArrays[(int)Mesh.ArrayType.Index] = stripeIndices.ToArray();

            var rebuilt = new ArrayMesh();
            for (int s = 0; s < source.GetSurfaceCount(); s++)
            {
                rebuilt.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, source.SurfaceGetArrays(s));
                Material? surfaceMat = source.SurfaceGetMaterial(s);
                if (surfaceMat != null)
                    rebuilt.SurfaceSetMaterial(rebuilt.GetSurfaceCount() - 1, surfaceMat);
            }
            rebuilt.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, stripeArrays);

            var stripeMat = new StandardMaterial3D
            {
                ResourceName = "MvpStripeV2",
                AlbedoColor = new Color(0.90f, 0.91f, 0.90f),
                Roughness = 0.58f,
                Metallic = 0f,
                MetallicSpecular = 0.18f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                EmissionEnabled = true,
                Emission = new Color(0.46f, 0.48f, 0.50f),
                EmissionEnergyMultiplier = 0.10f,
            };
            rebuilt.SurfaceSetMaterial(rebuilt.GetSurfaceCount() - 1, stripeMat);
            body.Mesh = rebuilt;

            Vector3 lo = stripeVerts[0], hi = stripeVerts[0];
            foreach (Vector3 v in stripeVerts)
            {
                lo = lo.Min(v);
                hi = hi.Max(v);
            }
            GD.Print($"M7BM stripe surf={rebuilt.GetSurfaceCount() - 1} verts={stripeVerts.Count} " +
                $"tris={stripeIndices.Count / 3} rings R/L={sideRings[0]}/{sideRings[1]} " +
                $"min=({lo.X:F3},{lo.Y:F3},{lo.Z:F3}) max=({hi.X:F3},{hi.Y:F3},{hi.Z:F3})");
        }

    }
}








