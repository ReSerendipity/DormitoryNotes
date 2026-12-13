using Godot;
using DormitoryNotes.Player;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike;

/// <summary>
/// 玩家装配的唯一真源（2026-12-12 审查收口）。
///
/// 背景：生产用 <see cref="FirstPersonController"/>，P1a 自检另有一套手搭玩家，
/// 相机高度/胶囊尺寸/体力组件各自复制，已经漂移（生产 0.6/1.7，夹具 1.7/1.8）。
/// 现在生产与自检都走本工厂：数值只有一份，自检验证的就是玩家真正跑的那套装配。
///
/// 不放进 Core：本类要引用 Spike 控制器与 Player 程序集，Core 不允许反向引用。
/// </summary>
public static class PlayerFactory
{
    /// <summary>站立胶囊半径（米）。源仓 CharacterController 默认 0.5，spike 手感校准后 0.35。</summary>
    public const float StandCapsuleRadius = 0.35f;

    /// <summary>站立胶囊高度（米）。</summary>
    public const float StandCapsuleHeight = 1.7f;

    /// <summary>第一人称眼高（相对胶囊中心，米）：根节点在胶囊中心，1.45m 视高 ≈ 0.6+0.85。</summary>
    public const float EyeHeight = 0.6f;

    /// <summary>相机视野（度）。</summary>
    public const float CameraFov = 68f;

    /// <summary>默认玩家名（SpawnAnchors 与各系统按此名/组寻人）。</summary>
    public const string DefaultPlayerName = "Player";

    /// <summary>
    /// 组装一个可入树的玩家：控制器 + 胶囊 + 相机 + 手电 + 体力。
    /// </summary>
    /// <param name="name">节点名。</param>
    /// <param name="selfTestDrive">headless 自检直驱；不加景深。</param>
    /// <param name="withDepthOfField">高档 PC 是否给相机加远景景深。</param>
    public static FirstPersonController Build(
        string name = DefaultPlayerName,
        bool selfTestDrive = false,
        bool withDepthOfField = true)
    {
        var player = new FirstPersonController { Name = name, SelfTestDrive = selfTestDrive };

        player.AddChild(new CollisionShape3D
        {
            Name = "CollisionShape3D",
            Shape = new CapsuleShape3D { Radius = StandCapsuleRadius, Height = StandCapsuleHeight },
        });

        // 生产相机是当前相机；自检不需要抢 Current（headless 无渲染）
        var camera = new Camera3D
        {
            Name = "Camera3D",
            Position = new Vector3(0f, EyeHeight, 0f),
            Fov = CameraFov,
            Current = !selfTestDrive,
        };

        // WO-03：PC 高档开一档很轻的远景景深；中低档/自检不挂，避免额外采样。
        if (withDepthOfField && !selfTestDrive && !OS.HasFeature("mobile")
            && VisualQualitySettings.Current == VisualQuality.High)
        {
            camera.Attributes = new CameraAttributesPractical
            {
                DofBlurFarEnabled = true,
                DofBlurFarDistance = 32f,
                DofBlurFarTransition = 18f,
                DofBlurAmount = 0.05f,
            };
        }

        player.AddChild(camera);

        // 试玩缺陷 5（源仓偏离）：手电挂在玩家根，光锥由 Flashlight 自己挂到相机下。
        player.AddChild(new Flashlight { Name = "Flashlight" });
        // 体力结算/跳跃消耗/读档：运行时角色也必须挂，否则跳跃不扣体力。
        player.AddChild(new PlayerStats { Name = "PlayerStats" });

        // CTL-02：脚步/起跳/落地按实际位移与离地沿发声（P1A 与正式玩法同一装配）。
        player.AddChild(new FootstepDriver { Name = "FootstepDriver" });

        // 外观由调用方在入树后挂（PlayerAvatar.Attach），避免工厂依赖资产加载时序。
        return player;
    }
}
