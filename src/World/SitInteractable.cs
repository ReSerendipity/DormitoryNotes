using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.Spike;

namespace DormitoryNotes.World;

/// <summary>
/// 坐下交互（WO-09c 长凳 / WO-09d 地面）。InteractionSystem 的射线打到 SeatBody，
/// 沿父链找到挂在根节点上的本组件，按 E 切换「坐下 / 起身」。
///
/// 两种坐法只差三件事，共用同一套落点与状态机：
/// ① clip：长凳 sit_bench（髋 0.52）/ 地面 sit（髋 0.17）；
/// ② 第一人称视高下沉：长凳 0.324 / 地面 0.695（头骨 1.098、0.727 vs 站立 1.422）；
/// ③ 骨盆对齐：长凳要把髋挪到座面中心正上方，地面没有凳面可对齐，就地坐下。
///
/// 落点按骨架实测算，不靠试（数值来自 art/tools/derive_hero_poses.py 的 DERIVE_SITB/DERIVE_SIT）：
/// 长凳座面 0.45、坐向 +Z（靠背在 −Z），sit_bench 里髋关节在 rig 原点上方 (x −0.034, z 0.520)，
/// 所以玩家原点 = 座面中心沿坐向后移 0.034，朝向让玩家前向（−Z）对齐长凳 +Z。
/// 起身退回坐向前 StandBack：胶囊（半径 0.35）必须整个退出座面，否则起身那一帧又被顶回去。
/// </summary>
public partial class SitInteractable : InteractableObject
{
    /// <summary>座面高度（CampusSpike BuildBenches：Seat 0.42 + 半厚 0.03）。</summary>
    private const float SeatTopY = 0.45f;

    /// <summary>髋关节相对 rig 原点的「朝脸方向」偏移，米（仅长凳需要，用来压住座面中心）。</summary>
    private const float HipForwardOffset = 0.034f;

    /// <summary>
    /// 起身后沿坐向前移的距离，米（长凳）。必须让胶囊整个退出座面：
    /// 半径 0.35 + 座面半深 0.25 + 骨盆偏移 0.034 ⇒ 0.634 起步，取 0.70 留 6.6cm 余量。
    /// </summary>
    private const float BenchStandBack = 0.70f;

    /// <summary>
    /// 起身位移（地面），米。席地坐点自己也有一块贴地碰撞盒（射线要能瞄上），
    /// 原地起身等于站在盒子上——实测胶囊被顶到 1.35（盒顶 0.5 + 囊心 0.85）。
    /// 所以地面版同样要退开：盒半深 0.45 + 胶囊半径 0.35 + 余量 0.10。
    /// </summary>
    private const float GroundStandBack = 0.90f;

    /// <summary>
    /// 玩家根原点是**胶囊中心**（FirstPersonController 注：脚底在 −0.85），
    /// 站着时 y = 地面 + 0.85。两种坐法的脚都还在地面上，所以落点口径一致。
    /// </summary>
    private const float CapsuleCenterY = 0.85f;

    /// <summary>第一人称视高下沉：长凳 / 地面（坐姿头骨 1.098、0.727 vs 站立 1.422）。</summary>
    private const float BenchEyeDrop = 0.324f;
    private const float GroundEyeDrop = 0.695f;

    private bool _seated;
    private bool _onGround;
    private Vector3 _pelvis;
    private Vector3 _forward;
    private float _yawDeg;
    private InteractionSystem? _interaction;

    public bool IsSeated => _seated;

    /// <summary>该坐点是席地（sit clip）还是长凳（sit_bench clip）。取证读数按它选目标髋高。</summary>
    public bool OnGround => _onGround;

    /// <summary>改成地面坐法（草地/台阶），用 sit clip、就地坐下。</summary>
    public void SetGroundMode(bool onGround)
    {
        _onGround = onGround;
    }

    public override void Interact(Node interactor)
    {
        FirstPersonController? player = FindPlayer(interactor);
        if (player == null)
        {
            return;
        }
        PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (_seated)
        {
            StandUp(player, avatar);
        }
        else
        {
            SitDown(player, avatar);
        }
    }

    private void SitDown(FirstPersonController player, PlayerAvatar? avatar)
    {
        // 坐向：节点局部 +Z（长凳靠背在 −Z），只取水平分量；没俯仰但不假设
        Vector3 fwd = GlobalTransform.Basis.Z;
        fwd.Y = 0f;
        fwd = fwd.LengthSquared() > 1e-6f ? fwd.Normalized() : Vector3.Back;
        _forward = fwd;
        _yawDeg = Mathf.RadToDeg(Mathf.Atan2(-fwd.X, -fwd.Z)); // 玩家前向 −Z 对齐 fwd

        _pelvis = GlobalPosition - fwd * (_onGround ? 0f : HipForwardOffset);
        _pelvis.Y = GlobalPosition.Y + CapsuleCenterY;

        // 蹲着坐下会叠成两截姿态（程序化蹲 + clip 蹲），先起身
        player.ForceStand();
        // 先摘碰撞再落位：胶囊与长凳穿插，带碰撞落位会被物理顶到座面上
        player.SetSeated(true, _onGround ? GroundEyeDrop : BenchEyeDrop);
        PlayerMover.Teleport(player, _pelvis, _yawDeg);
        avatar?.SetSeated(true, _onGround);
        // 视点下沉后射线不再指向这个交互件，仍要能按 E 起身
        _interaction = player.GetNodeOrNull<InteractionSystem>("InteractionSystem");
        if (_interaction != null)
        {
            _interaction.ForcedTarget = this;
        }
        _seated = true;
        SetPromptText("起身");
    }

    private void StandUp(FirstPersonController player, PlayerAvatar? avatar)
    {
        Vector3 stand = _pelvis + _forward * (_onGround ? GroundStandBack : BenchStandBack);
        stand.Y = _pelvis.Y;
        // 先退到空位再恢复碰撞：带碰撞的胶囊不能从长凳内部「挤出来」
        PlayerMover.Teleport(player, stand, _yawDeg);
        player.SetSeated(false);
        avatar?.SetSeated(false);
        if (_interaction != null)
        {
            _interaction.ForcedTarget = null;
        }
        _seated = false;
        SetPromptText("坐下");
    }

    /// <summary>interactor 是玩家根（InteractionSystem 传 GetParent()）；向子树找控制器。</summary>
    private static FirstPersonController? FindPlayer(Node? node)
    {
        if (node == null)
        {
            return null;
        }
        if (node is FirstPersonController direct)
        {
            return direct;
        }
        foreach (Node child in node.GetChildren())
        {
            if (FindPlayer(child) is FirstPersonController found)
            {
                return found;
            }
        }
        return null;
    }
}
