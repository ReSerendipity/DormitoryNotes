using Godot;
using System.Collections.Generic;

namespace DormitoryNotes;

/// <summary>
/// 纯静态装饰子树的合批：把「同材质 + 同渲染层 + 同投影设置」的基元网格烘成一张 ArrayMesh。
///
/// 为什么只做这一层：M7CD 数出整帧 2895 个 draw call，其中 Vis_TeachFacade 一块就 574，
/// 是「一窗一节点」建出来的必然结果；但这批件全是 BoxMesh/CylinderMesh 的纯色基元，
/// 合并后视觉完全一致（同一个材质实例、同一份几何，只是换了个提交单位）。
///
/// 严格的跳过条件（宁可少合，不可合错）：
/// - 有子节点（挂灯的亮窗 pane、带附件的组）——灯是 per-pane 的，合了就丢；
/// - 名字以 WGlow 开头（P1f 断言要求 WGlowT_0 是父节点直接子节点）；
/// - 多 surface 网格、非 PrimitiveMesh（GLB、ArrayMesh 一律不动）；
/// - 没有 MaterialOverride（材质不在 GeometryKit 缓存里的，AUD-541 本来就会红）。
/// </summary>
public static class VisualMeshBatcher
{
    private sealed class Bucket
    {
        public Material Material = null!;
        public uint Layers;
        public GeometryInstance3D.ShadowCastingSetting Shadow;
        public readonly List<MeshInstance3D> Nodes = new();
    }

    /// <summary>把 group 的直接子节点按桶合并，返回省下的 MeshInstance 数。</summary>
    public static int Batch(Node3D group)
    {
        var buckets = new Dictionary<string, Bucket>();
        foreach (Node child in group.GetChildren())
        {
            if (child is not MeshInstance3D mi || mi.Mesh == null || mi.MaterialOverride == null)
            {
                continue;
            }
            if (mi.GetChildCount() > 0 || mi.Mesh.GetSurfaceCount() != 1 || mi.Mesh is not PrimitiveMesh)
            {
                continue;
            }
            if (mi.Name.ToString().StartsWith("WGlow", System.StringComparison.Ordinal))
            {
                continue;
            }

            string key = $"{mi.MaterialOverride.GetInstanceId()}|{mi.Layers}|{(int)mi.CastShadow}";
            if (!buckets.TryGetValue(key, out Bucket? bucket))
            {
                bucket = new Bucket
                {
                    Material = mi.MaterialOverride,
                    Layers = (uint)mi.Layers,
                    Shadow = mi.CastShadow,
                };
                buckets[key] = bucket;
            }
            bucket.Nodes.Add(mi);
        }

        int removed = 0;
        int seq = 0;
        foreach (Bucket bucket in buckets.Values)
        {
            if (bucket.Nodes.Count < 2)
            {
                continue;
            }

            var merged = MergeIntoGroupSpace(group, bucket.Nodes);
            if (merged == null)
            {
                continue;
            }

            var mi = new MeshInstance3D
            {
                Name = $"Batch_{bucket.Material.ResourceName}_{seq++}",
                Mesh = merged,
                MaterialOverride = bucket.Material,
                Layers = bucket.Layers,
                CastShadow = bucket.Shadow,
            };
            group.AddChild(mi);
            foreach (MeshInstance3D node in bucket.Nodes)
            {
                group.RemoveChild(node);
                node.QueueFree();
                removed++;
            }
        }

        return removed;
    }

    private static ArrayMesh? MergeIntoGroupSpace(Node3D group, List<MeshInstance3D> nodes)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var tangents = new List<float>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        bool hasTangent = true, hasUv = true;

        foreach (MeshInstance3D node in nodes)
        {
            var primitive = (PrimitiveMesh)node.Mesh;
            Godot.Collections.Array arrays = primitive.GetMeshArrays();
            Vector3[] v = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            Vector3[] n = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            float[] t = arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
            Vector2[] uv = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            int[] idx = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();

            // 组内节点都是 group 的直接子节点，直接用局部 Transform（烘焙进顶点），不依赖是否已进树。
            Transform3D xf = group.GlobalTransform.AffineInverse() * node.GlobalTransform;
            Basis basis = xf.Basis;
            Basis normalBasis = basis.Inverse().Transposed();
            int baseIndex = vertices.Count;

            foreach (Vector3 p in v)
            {
                vertices.Add(xf * p);
            }
            foreach (Vector3 nn in n)
            {
                normals.Add((normalBasis * nn).Normalized());
            }
            if (t.Length == v.Length * 4)
            {
                for (int i = 0; i < v.Length; i++)
                {
                    var tv = new Vector3(t[i * 4], t[i * 4 + 1], t[i * 4 + 2]);
                    Vector3 tw = (basis * tv).Normalized();
                    tangents.Add(tw.X);
                    tangents.Add(tw.Y);
                    tangents.Add(tw.Z);
                    tangents.Add(t[i * 4 + 3]);
                }
            }
            else
            {
                hasTangent = false;
            }
            if (uv.Length == v.Length)
            {
                uvs.AddRange(uv);
            }
            else
            {
                hasUv = false;
            }

            if (idx.Length > 0)
            {
                foreach (int i in idx)
                {
                    indices.Add(baseIndex + i);
                }
            }
            else
            {
                for (int i = 0; i < v.Length; i++)
                {
                    indices.Add(baseIndex + i);
                }
            }
        }

        if (vertices.Count == 0)
        {
            return null;
        }

        var surface = new Godot.Collections.Array();
        surface.Resize((int)Mesh.ArrayType.Max);
        surface[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        surface[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        if (hasTangent)
        {
            surface[(int)Mesh.ArrayType.Tangent] = tangents.ToArray();
        }
        if (hasUv)
        {
            surface[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        }
        surface[(int)Mesh.ArrayType.Index] = indices.ToArray();

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, surface);
        return mesh;
    }
}
