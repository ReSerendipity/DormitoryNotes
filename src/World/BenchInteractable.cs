using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;
using DormitoryNotes.Spike;

namespace DormitoryNotes.World;

/// <summary>
/// 长凳坐下交互（WO-09c）。InteractionSystem 的射线打到 SeatBody，沿父链找到挂在
/// Bench_N 根上的本组件，按 E 切换「坐下 / 起身」。
///
/// 落点按骨架实测算，不靠试（数值来自 art/tools/derive_hero_poses.py 的 DERIVE_SITB）：
/// sit_bench 姿态里髋关节在 rig 原点上方 (x −0.034, z 0.520)、脚踝在脸前方 0.237。
/// 长凳座面 0.45、坐向 +Z（靠背在 −Z），所以
///   玩家原点 = 座面中心沿坐向后移 0.034 → 髋关节正好压在座面中心正上方；
///   朝向 = 让玩家前向（−Z）对齐长凳 +Z。
/// 起身退回「坐向前移 0.30」：胶囊（半径 0.35）离开座面，不会卡在长凳里。
/// </summary>
public partial class BenchInteractable : InteractableObject
{
    /// <summary>座面高度（CampusSpike BuildBenches：Seat 0.42 + 半厚 0.03）。</summary>
    private const float SeatTopY = 0.45f;

    /// <summary>髋关节相对 rig 原点的「朝脸方向」偏移，米。</summary>
    private const float HipForwardOffset = 0.034f;

    /// <summary>
    /// 起身后沿坐向前移的距离，米。必须让胶囊整个退出座面：
    /// 胶囊半径 0.35 + 座面半深 0.25 + 骨盆偏移 0.034 ⇒ 0.634 起步，
    /// 取 0.70 留 6.6cm 余量，否则起身瞬间胶囊还嵌在长凳里会被物理顶到座面上。
    /// </summary>
    private const float StandBackOffset = 0.70f;

    /// <summary>
    /// 玩家根原点是**胶囊中心**（FirstPersonController 注：脚底在 −0.85），
    /// 站着时 y = 地面 + 0.85。坐下的落点也要按这个口径换算，否则整个人陷进地里。
    /// </summary>
    private const float CapsuleCenterY = 0.85f;

    private bool _seated;
    private Vector3 _pelvis;
    private Vector3 _forward;
    private float _yawDeg;
    private InteractionSystem? _interaction;

    public bool IsSeated => _seated;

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
        // 坐向：长凳局部 +Z（靠背在 −Z），只取水平分量；长凳没俯仰但不假设
        Vector3 fwd = GlobalTransform.Basis.Z;
        fwd.Y = 0f;
        fwd = fwd.LengthSquared() > 1e-6f ? fwd.Normalized() : Vector3.Back;
        _forward = fwd;
        _yawDeg = Mathf.RadToDeg(Mathf.Atan2(-fwd.X, -fwd.Z)); // 玩家前向 −Z 对齐 fwd

        Vector3 seatCenter = new(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z);
        _pelvis = seatCenter - fwd * HipForwardOffset;
        _pelvis.Y = GlobalPosition.Y + CapsuleCenterY;

        // 蹲着坐下会叠成两截姿态（程序化蹲 + clip 蹲），先起身
        player.ForceStand();
        // 先摘碰撞再落位：胶囊与长凳穿插，带碰撞落位会被物理顶到座面上
        player.SetSeated(true);
        PlayerMover.Teleport(player, _pelvis, _yawDeg);
        avatar?.SetSeated(true);
        // 视点下沉后射线不再指向长凳，仍要能按 E 起身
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
        Vector3 stand = _pelvis + _forward * StandBackOffset;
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
