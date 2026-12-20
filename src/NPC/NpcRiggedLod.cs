using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.NPC;

/// <summary>
/// P1-1：具名 rigged NPC 的近/远两档切换。
/// 近档 = 主角 v4 HQ 全量模型（ai_hero_v4_hq.glb：body 92k + head 15.6k 面，与主角同源同贴图）；
/// 远档 = 现有 npc_lod_v1.glb（body 23k + head 7k，25%/45% 减面，StudentModel 节点名不变）。
/// 两档共用同一套 NpcRiggedVisual 材质（NpcUniform / NpcHead）与同一套 idle 动画（同一帧起点
/// 常驻播放），切换只翻 Visible —— 不换人、不跳姿态。0.25s 轮询当前主相机（无相机退回玩家锚，
/// 同 CrowdLod 口径），10.5m 进近档、11.5m 回远档（滞回，阈值附近不抖；住宿舍楼前验收机位
/// 距 A/B/C 三室友 8.5–9.8m，须全部落在近档内才拍到 HQ）。
/// </summary>
public partial class NpcRiggedLod : Node
{
    /// <summary>进近档距离（米）。</summary>
    public const float NearEnterDistance = 10.5f;

    /// <summary>回远档距离（米）。</summary>
    public const float NearExitDistance = 11.5f;

    private const float PollSeconds = 0.25f;

    private sealed class Entry
    {
        public Node3D Root = null!;
        public Node3D Near = null!;
        public Node3D Far = null!;
        public bool IsNear;
    }

    private readonly List<Entry> _items = new();
    private float _timer;

    /// <summary>注册一名具名 NPC；near = HQ 模型，far = npc_lod_v1（StudentModel）。</summary>
    public void Register(Node3D root, Node3D near, Node3D far)
    {
        var entry = new Entry { Root = root, Near = near, Far = far, IsNear = false };
        _items.Add(entry);
        Apply(entry, false);
    }

    public override void _Process(double delta)
    {
        if (_items.Count == 0)
            return;

        _timer -= (float)delta;
        if (_timer > 0f)
            return;

        _timer = PollSeconds;
        if (!LodViewEye.TryResolve(out Vector3 eye))
            return;

        foreach (Entry entry in _items)
        {
            if (!IsInstanceValid(entry.Root) || !IsInstanceValid(entry.Near) || !IsInstanceValid(entry.Far))
                continue;

            float dist = entry.Root.GlobalPosition.DistanceTo(eye);
            bool near = entry.IsNear ? dist <= NearExitDistance : dist < NearEnterDistance;
            if (near != entry.IsNear)
                Apply(entry, near);
        }
    }

    private static void Apply(Entry entry, bool near)
    {
        entry.IsNear = near;
        entry.Near.Visible = near;
        entry.Far.Visible = !near;
    }
}