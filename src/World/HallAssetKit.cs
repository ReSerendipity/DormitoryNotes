using System.Collections.Generic;
using DormitoryNotes.World;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// S07 水房 + 门厅走廊资产装配小工具：glb 实例化 + 共享材质 + .colliders.json 碰撞。
    /// 与 <see cref="DormAssetKit"/> 同口径（视觉换资产 / 碰撞读表），不碰交互、语义区与灯光。
    /// </summary>
    public partial class CampusSpike
    {
        private const string HallAssetDir = "res://assets/art/models/hall/";

        private Node3D? InstantiateHallAsset(string asset, Node3D parent, string name,
            Vector3 position, float yawDegrees = 0f)
        {
            var packed = GD.Load<PackedScene>(HallAssetDir + asset + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"S07 hall glb 未导入：{asset}");
                return null;
            }

            var inst = packed.Instantiate<Node3D>();
            // Godot glTF 导入默认在 glb 场景外再包一层 Node3D；单子节点时剥掉，
            // 让单件资产 root 直接是 MeshInstance3D（与 DormAssetKit 同口径）。
            while (inst is not MeshInstance3D && inst.GetChildCount() == 1
                   && inst.GetChild(0) is Node3D onlyChild)
            {
                inst.RemoveChild(onlyChild);
                inst.Free();
                inst = onlyChild;
            }

            inst.Name = name;
            inst.Position = position;
            inst.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
            parent.AddChild(inst);
            ApplySharedHallMaterial(inst, asset);
            return inst;
        }

        /// <summary>
        /// glb 自带材质逐实例复制会踩 AUD-541；每个资产只复制一次并缓存进
        /// GeometryKit.SolidCache，同资产的所有 MeshInstance 共用。
        /// </summary>
        private static void ApplySharedHallMaterial(Node root, string asset)
        {
            if (root is MeshInstance3D mesh)
            {
                Material? source = mesh.MaterialOverride;
                if (source == null && mesh.Mesh != null && mesh.Mesh.GetSurfaceCount() > 0)
                    source = mesh.Mesh.SurfaceGetMaterial(0);
                if (source is StandardMaterial3D std)
                    mesh.MaterialOverride = GeometryKit.SharedClone("HallAsset_" + asset, std);
            }

            foreach (Node child in root.GetChildren())
                ApplySharedHallMaterial(child, asset);
        }

        private static IReadOnlyList<ColliderBox> LoadHallColliders(string asset)
        {
            string path = HallAssetDir + asset + ".colliders.json";
            string json = FileAccess.GetFileAsString(path);
            if (string.IsNullOrEmpty(json))
                throw new System.InvalidOperationException($"S07 无法读取碰撞表 {path}");
            return PropColliders.Parse(json);
        }

        private StaticBody3D? AttachHallColliders(Node3D parent, string asset, string visualName,
            bool useBoxNames)
        {
            IReadOnlyList<ColliderBox> boxes = LoadHallColliders(asset);
            if (boxes.Count == 0)
                return null;
            return PropColliders.Attach(parent, visualName, boxes, useBoxNames);
        }
    }
}
