using System.Collections.Generic;
using DormitoryNotes.World;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// S06 宿舍 203 资产装配小工具：glb 实例化 + 共享材质 + .colliders.json 碰撞。
    /// 只做「视觉换资产 / 碰撞读表」，不碰交互、语义区与灯光。
    /// </summary>
    public partial class CampusSpike
    {
        private const string DormAssetDir = "res://assets/art/models/dorm/";

        private Node3D? InstantiateDormAsset(string asset, Node3D parent, string name,
            Vector3 position, float yawDegrees = 0f, Vector3? scale = null)
        {
            var packed = GD.Load<PackedScene>(DormAssetDir + asset + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"S06 dorm glb 未导入：{asset}");
                return null;
            }

            var inst = packed.Instantiate<Node3D>();
            // Godot glTF 导入默认在 glb 场景外再包一层 Node3D；单子节点时剥掉，
            // 让单件资产 root 直接是 MeshInstance3D（P1a 的 BedQuilt 按名取 MeshInstance3D）。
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
            if (scale.HasValue)
                inst.Scale = scale.Value;
            parent.AddChild(inst);
            ApplySharedDormMaterial(inst, asset);
            return inst;
        }

        /// <summary>
        /// glb 自带材质逐实例复制会踩 AUD-541；这里每个资产只复制一次并缓存进
        /// GeometryKit.SolidCache，同资产的所有 MeshInstance 共用。
        /// </summary>
        private static void ApplySharedDormMaterial(Node root, string asset)
        {
            if (root is MeshInstance3D mesh)
            {
                Material? source = mesh.MaterialOverride;
                if (source == null && mesh.Mesh != null && mesh.Mesh.GetSurfaceCount() > 0)
                    source = mesh.Mesh.SurfaceGetMaterial(0);
                if (source is StandardMaterial3D std)
                    mesh.MaterialOverride = GeometryKit.SharedClone("DormAsset_" + asset, std);
            }

            foreach (Node child in root.GetChildren())
                ApplySharedDormMaterial(child, asset);
        }

        /// <summary>
        /// S43：把多 mesh 墙壳 GLB 的指定子节点提升到目标父节点的**直接子级**
        /// （P1a 用 `<room>/<Name>` 直接路径取值），移动前后保持 GlobalTransform，
        /// 之后释放只剩空壳的 glb 根。只搬 <paramref name="names"/> 里列出的 mesh，
        /// 其余子节点随根一起释放；每件按名换回调用方给的共享材质。
        /// S44：改成递归找——glTF 里常出现「导入根 → 资产名 Node3D → mesh」两层
        /// （dorm_glow_panes 就是这种），只扫直接子级会一个都匹配不上，最后整包被释放。
        /// </summary>
        private static void AdoptDormShell(Node3D? root, Node3D parent, string[] names, Material mat)
        {
            if (root == null)
                return;

            var keep = new HashSet<string>(names);
            var meshes = new List<MeshInstance3D>();
            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mesh && keep.Contains(mesh.Name.ToString()))
                    meshes.Add(mesh);
            }

            foreach (MeshInstance3D mesh in meshes)
            {
                Transform3D global = mesh.GlobalTransform;
                // 递归找到的 mesh 可能是孙节点（导入根 → 资产名 → mesh），从真实父级摘。
                mesh.GetParent()?.RemoveChild(mesh);
                parent.AddChild(mesh);
                mesh.GlobalTransform = global;
                mesh.MaterialOverride = mat;
            }

            root.QueueFree();
        }

        /// <summary>
        /// B1（2026-12-22）：实例化 S57 多 mesh 套件（dorm_shell_real_s57 / dorm_floor_stairs_real_s57），
        /// 返回挂到 parent 下的临时 kit 根；调用方随后用 AdoptDormKitMesh 按名把 mesh 摘到目标父级，
        /// 最后用 ReleaseDormKit 释放只剩空壳的根（不留在树里，不参与按前缀计数）。
        /// </summary>
        private static Node3D? InstantiateDormKit(Node3D parent, string asset, string kitName)
        {
            var packed = GD.Load<PackedScene>(DormAssetDir + asset + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"B1 dorm glb 未导入：{asset}");
                return null;
            }
            var inst = packed.Instantiate<Node3D>();
            inst.Name = kitName;
            parent.AddChild(inst);
            return inst;
        }

        /// <summary>
        /// B2（2026-12-23）：通用多 mesh kit 实例化（目录由调用方给；不剥导入壳，
        /// 调用方用 FindKitMesh 取 Mesh 或用 AdoptKitMesh 按名摘取，最后 ReleaseKitRoot）。
        /// </summary>
        private static Node3D? InstantiateKitAsset(string dir, Node3D parent, string asset, string kitName)
        {
            var packed = GD.Load<PackedScene>(dir + asset + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"B2 kit glb 未导入：{asset}");
                return null;
            }
            var inst = packed.Instantiate<Node3D>();
            inst.Name = kitName;
            parent.AddChild(inst);
            return inst;
        }

        /// <summary>B2：在 kit 子树里按名取 Mesh（外壳整 mesh 直接挂给 BuildingWithDoor 用）。</summary>
        private static Mesh? FindKitMesh(Node3D? kit, string meshName)
        {
            if (kit == null)
                return null;
            foreach (Node node in kit.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mi && mi.Name.ToString() == meshName)
                    return mi.Mesh;
            }
            return null;
        }

        /// <summary>
        /// B1：在 kit 子树里按名找 MeshInstance3D，摘到 targetParent 并换共享材质（AUD-541）。
        /// 摘取前后保持全局变换；目标父级均为原点单位阵时 Position 即世界坐标，可显式重钉（position）。
        /// </summary>
        private static MeshInstance3D? AdoptDormKitMesh(Node3D? kit, string meshName, Node3D targetParent,
            Material mat, Vector3? position = null)
            => AdoptKitMesh(kit, meshName, targetParent, mat, position);

        /// <summary>B2：AdoptDormKitMesh 的通用名（教楼/立面 kit 复用同一摘取逻辑）。</summary>
        private static MeshInstance3D? AdoptKitMesh(Node3D? kit, string meshName, Node3D targetParent,
            Material mat, Vector3? position = null)
        {
            if (kit == null)
                return null;
            MeshInstance3D? found = null;
            foreach (Node node in kit.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mi && mi.Name.ToString() == meshName)
                {
                    found = mi;
                    break;
                }
            }
            if (found == null)
            {
                GD.PushError($"B1 在 {kit.Name} 中找不到 mesh：{meshName}");
                return null;
            }
            Transform3D global = found.GlobalTransform;
            found.GetParent()?.RemoveChild(found);
            ClearOwnership(found);
            targetParent.AddChild(found);
            found.GlobalTransform = global;
            if (position.HasValue)
                found.Position = position.Value;
            found.MaterialOverride = mat;
            return found;
        }

        private static void ReleaseDormKit(Node3D? kit) => ReleaseKitRoot(kit);

        private static void ReleaseKitRoot(Node3D? kit)
        {
            if (kit == null)
                return;
            kit.GetParent()?.RemoveChild(kit);
            kit.QueueFree();
        }

        private static IReadOnlyList<ColliderBox> LoadDormColliders(string asset)
        {
            string path = DormAssetDir + asset + ".colliders.json";
            string json = FileAccess.GetFileAsString(path);
            if (string.IsNullOrEmpty(json))
                throw new System.InvalidOperationException($"S06 无法读取碰撞表 {path}");
            return PropColliders.Parse(json);
        }

        private StaticBody3D? AttachDormColliders(Node3D parent, string asset, string visualName,
            bool useBoxNames)
        {
            IReadOnlyList<ColliderBox> boxes = LoadDormColliders(asset);
            if (boxes.Count == 0)
                return null;
            return PropColliders.Attach(parent, visualName, boxes, useBoxNames);
        }
    }
}
