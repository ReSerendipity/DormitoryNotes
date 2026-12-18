using System.Threading.Tasks;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>临时诊断（S11b）：打印指定点被哪些节点包围盒命中，用于定位立面遮挡。</summary>
public partial class S11Probe : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg == "--s11-probe")
                return true;
        return false;
    }

    public override void _Ready()
    {
        _ = Run();
    }

    private async Task Run()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        Vector3[] probes =
        {
            new(-14f, 5.5f, -54.02f),
            new(-14f, 8.6f, -54.02f),
            new(-14f, 11.7f, -54.02f),
            new(-14f, 14.8f, -54.02f),
            new(-14f, 2.4f, -54.02f),
            new(-23.6f, 5.5f, -53.95f),
        };
        foreach (var p in probes)
        {
            GD.Print($"S11PROBE point {p}");
            int hits = 0;
            foreach (Node node in GetTree().Root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mi || !mi.IsVisibleInTree())
                    continue;
                Aabb local = mi.GetAabb();
                Transform3D xf = mi.GlobalTransform;
                // 保守：把 8 个角变换后取包围盒
                var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                var mx = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = new((i & 1) == 0 ? local.Position.X : local.End.X,
                        (i & 2) == 0 ? local.Position.Y : local.End.Y,
                        (i & 4) == 0 ? local.Position.Z : local.End.Z);
                    Vector3 w = xf * c;
                    mn = new Vector3(Mathf.Min(mn.X, w.X), Mathf.Min(mn.Y, w.Y), Mathf.Min(mn.Z, w.Z));
                    mx = new Vector3(Mathf.Max(mx.X, w.X), Mathf.Max(mx.Y, w.Y), Mathf.Max(mx.Z, w.Z));
                }
                if (p.X >= mn.X && p.X <= mx.X && p.Y >= mn.Y && p.Y <= mx.Y && p.Z >= mn.Z && p.Z <= mx.Z)
                {
                    GD.Print($"S11PROBE   hit {mi.GetPath()} aabb={mn}..{mx} mat={(mi.MaterialOverride?.ResourcePath ?? mi.Mesh?.SurfaceGetMaterial(0)?.ResourcePath ?? "?")}");
                    hits++;
                }
            }
            GD.Print($"S11PROBE   hits={hits}");
        }

        var mm = GetTree().Root.FindChild("Vis_TeachWinFrameBatch", true, false) as MultiMeshInstance3D;
        if (mm != null)
        {
            GD.Print($"S11PROBE frameBatch n={mm.Multimesh.InstanceCount}");
            for (int i = 0; i < mm.Multimesh.InstanceCount; i++)
            {
                var t = mm.Multimesh.GetInstanceTransform(i);
                if (Mathf.Abs(t.Origin.X + 14f) < 0.05f || Mathf.Abs(t.Origin.X + 23.6f) < 0.05f)
                    GD.Print($"S11PROBE   inst[{i}] origin={t.Origin} basisZ={t.Basis.Z}");
            }
        }
        GetTree().Quit(0);
    }
}
