using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.NPC;

/// <summary>
/// 人群视觉 LOD（M7BY）：玩法里的 22 名人群学生原来只有胶囊三件套，
/// 走近看是一根根柱子。换成 v2 真模型后，22 套 52 骨/1.4 万顶点常驻对移动端
/// 是未知开销，所以每人保留两档：近档 = v2 静态步行帧模型，远档 = 原胶囊。
/// 只在越过 26m 阈值时切一次可见性，0.25s 轮询（人群速度 ≤1.6m/s，
/// 四分之一秒最多 0.4m，不会在阈值附近抖）。
///
/// 判定用玩家相机根（SpawnAnchors.ResolvePlayerTransform），与 StudentNPC 的
/// 疏离走近判定同一口径。Absent 等行为仍由 StudentNPC.SetVisualsVisible 直接关网格，
/// 与这里的容器可见性互不覆盖：父节点 Visible=false 时子网格的 Visible 保持原值。
/// </summary>
public partial class CrowdLod : Node3D
{
    /// <summary>近档显示距离（米）。</summary>
    public const float NearDistance = 26f;

    private const float PollSeconds = 0.25f;

    private readonly List<(Node3D Root, Node3D Detail, Node3D Simple)> _items = new();
    private float _timer;

    /// <summary>注册一名学生；detail 近档、simple 远档。</summary>
    public void Register(Node3D root, Node3D detail, Node3D simple)
    {
        _items.Add((root, detail, simple));
        SetNear(detail, simple, false);
    }

    public override void _Process(double delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        _timer -= (float)delta;
        if (_timer > 0f)
        {
            return;
        }

        _timer = PollSeconds;
        // P1-1：视点取当前主相机（游玩=玩家第一人称相机；实拍=取景相机），
        // 无相机退回玩家锚——与 NpcRiggedLod 同一口径（LodViewEye）。
        if (!LodViewEye.TryResolve(out Vector3 eye))
        {
            return;
        }

        foreach ((Node3D root, Node3D detail, Node3D simple) in _items)
        {
            if (!IsInstanceValid(root) || !IsInstanceValid(detail))
            {
                continue;
            }

            bool near = root.GlobalPosition.DistanceTo(eye) <= NearDistance;
            SetNear(detail, simple, near);
        }
    }

    private static void SetNear(Node3D detail, Node3D simple, bool near)
    {
        detail.Visible = near;
        simple.Visible = !near;
    }
}
