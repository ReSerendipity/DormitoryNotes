using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// S21 操场道具资产装配：glb 实例化 + 单一图集材质（跨资产共一份）。
    /// 只做「视觉换资产」，碰撞仍由 CampusSpike 里的 StaticBox 承担；
    /// 长椅铁件保留旧节点名（LegL/LegR/BenchArm_L/BenchArm_R），材质继续走
    /// `GeometryKit.MetalWear("BenchMetalWear", …)` 的同一个共享实例（audit P9-B3）。
    /// </summary>
    public partial class CampusSpike
    {
        private const string PropAssetDir = "res://assets/art/models/prop/";
        private const string PropTexDir = "res://assets/art/textures/prop/";

        /// <summary>长椅铁件节点名前缀（audit 按名取材质，改名会让 P9-B3 判红）。</summary>
        private static readonly string[] BenchMetalPrefixes =
        {
            "Leg", "BenchArm", "Iron_",
        };

        /// <summary>道闸铁件前缀：立柱/机箱/配重。</summary>
        private static readonly string[] GateMetalPrefixes =
        {
            "ParkGate_Post", "GateBox", "Iron_",
        };

        /// <summary>整个 kit 共用一份图集材质（VRAM 里只有一份 2K）。</summary>
        private static StandardMaterial3D PropAtlas()
        {
            return GeometryKit.AtlasAsset("PropAtlas",
                PropTexDir + "prop_trim.png", PropTexDir + "prop_orm.png",
                PropTexDir + "prop_normal.png");
        }

        /// <summary>旗面专用：同图集、关背面剔除（薄片双面可见）。</summary>
        private static StandardMaterial3D PropAtlasCloth()
        {
            return GeometryKit.AtlasAsset("PropAtlasCloth",
                PropTexDir + "prop_trim.png", PropTexDir + "prop_orm.png",
                PropTexDir + "prop_normal.png", doubleSided: true);
        }

        private Node3D? InstantiatePropAsset(string stem, Node3D parent, string name,
            Vector3 position, float yawDegrees, Material? metal = null,
            string[]? metalPrefixes = null)
        {
            var packed = GD.Load<PackedScene>(PropAssetDir + stem + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"S21 prop glb 未导入：{stem}");
                return null;
            }

            Node inst = packed.Instantiate();
            while (inst is not MeshInstance3D && inst.GetChildCount() == 1
                   && inst.GetChild(0) is Node3D onlyChild)
            {
                inst.RemoveChild(onlyChild);
                inst.Free();
                inst = onlyChild;
            }

            if (inst is not Node3D root)
            {
                var wrap = new Node3D { Name = name };
                wrap.AddChild(inst);
                parent.AddChild(wrap);
                wrap.Position = position;
                wrap.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
                ApplyPropMaterials(wrap, metal, metalPrefixes);
                return wrap;
            }

            root.Name = name;
            root.Position = position;
            root.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
            parent.AddChild(root);
            ApplyPropMaterials(root, metal, metalPrefixes);
            return root;
        }

        /// <summary>按节点名分流材质：铁件 → MetalWear 共享实例，旗面 → 双面图集，其余 → 图集。</summary>
        private static void ApplyPropMaterials(Node root, Material? metal, string[]? metalPrefixes)
        {
            StandardMaterial3D atlas = PropAtlas();
            StandardMaterial3D cloth = PropAtlasCloth();
            foreach (MeshInstance3D mesh in EnumeratePropMeshes(root))
            {
                string nodeName = mesh.Name.ToString();
                if (metal != null && metalPrefixes != null && MatchesAnyPrefix(nodeName, metalPrefixes))
                {
                    mesh.MaterialOverride = metal;
                }
                else if (nodeName.StartsWith("Flag"))
                {
                    mesh.MaterialOverride = cloth;
                }
                else
                {
                    mesh.MaterialOverride = atlas;
                }
            }
        }

        private static bool MatchesAnyPrefix(string name, IReadOnlyList<string> prefixes)
        {
            for (int i = 0; i < prefixes.Count; i++)
            {
                if (name.StartsWith(prefixes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static IEnumerable<MeshInstance3D> EnumeratePropMeshes(Node node)
        {
            if (node is MeshInstance3D mesh)
            {
                yield return mesh;
            }

            foreach (Node child in node.GetChildren())
            {
                foreach (MeshInstance3D found in EnumeratePropMeshes(child))
                {
                    yield return found;
                }
            }
        }
    }
}
