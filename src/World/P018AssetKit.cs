using System.Text.RegularExpressions;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P0-18 / T7 资产装配（2026-12-18 审查收口）：把 2026-12-15/16 新增的 85 处
    /// 代码盒迁到 Blender GLB，GLB 节点名/局部坐标与原代码盒逐项一致；
    /// 碰撞 `*_Body` / `StaticBox` 仍由 CampusSpike 代码提供。
    /// 材质按网格节点名（支持 `*` 通配）覆写回 GeometryKit 共享实例，
    /// 漏配的网格才走 GLB 自带材质的共享克隆兜底，保证 AUD-541 不红。
    /// </summary>
    public partial class CampusSpike
    {
        private static Node3D? InstantiateNamedAsset(string dir, string asset, Node3D parent,
            string name, Vector3 position, params (string Pattern, Material Mat)[] overrides)
        {
            var packed = GD.Load<PackedScene>(dir + asset + ".glb");
            if (packed == null)
            {
                GD.PushError($"P0-18 资产 glb 未导入：{asset}");
                return null;
            }

            var inst = packed.Instantiate<Node3D>();
            inst.Name = name;
            inst.Position = position;
            parent.AddChild(inst);

            int fallbackCount = 0;
            foreach (MeshInstance3D mesh in EnumeratePropMeshes(inst))
            {
                string nodeName = mesh.Name.ToString();
                Material? chosen = null;
                foreach (var (pattern, mat) in overrides)
                {
                    if (MatchesMeshPattern(pattern, nodeName))
                    {
                        chosen = mat;
                        break;
                    }
                }

                if (chosen != null)
                {
                    mesh.MaterialOverride = chosen;
                }
                else
                {
                    // 兜底：未列名网格把 GLB 自带材质共享克隆一次（AUD-541 仍成立）。
                    Material? source = mesh.Mesh != null && mesh.Mesh.GetSurfaceCount() > 0
                        ? mesh.Mesh.SurfaceGetMaterial(0) : null;
                    if (source is StandardMaterial3D std)
                        mesh.MaterialOverride = GeometryKit.SharedClone($"P018_{asset}_{nodeName}", std);
                    fallbackCount++;
                }
            }

            if (fallbackCount > 0)
                GD.PushWarning($"[P0-18] {asset} 有 {fallbackCount} 个网格未按名覆写材质，已走共享克隆兜底");
            return inst;
        }

        private static bool MatchesMeshPattern(string pattern, string nodeName)
        {
            if (pattern == "*")
                return true;
            if (!pattern.Contains('*'))
                return pattern == nodeName;
            string regex = "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$";
            return Regex.IsMatch(nodeName, regex);
        }

        /// <summary>按名给 GLB 子网格加前缀（如 Dorm3F_Stair_Step_1 / _Rail_0）。</summary>
        private static void PrefixMeshChildren(Node root, string prefix)
        {
            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mesh)
                    mesh.Name = prefix + "_" + mesh.Name;
            }
        }
    }
}
