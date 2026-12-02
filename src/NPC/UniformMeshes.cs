using System.Collections.Generic;
using System.Linq;
using DormitoryNotes.Spike;
using Godot;

namespace DormitoryNotes.NPC;

/// <summary>
/// S08 学生校服：Blender 贴壳建模的三套 <c>uni_*.glb</c>（夏/秋/体育）装配。
///
/// 口径（工单 + PIPELINE）：
/// - 每套单 mesh、单材质，贴图共用 <c>assets/art/textures/npc/npc_uni_atlas.png</c>（2K）；
/// - glb 内骨骼名/层级/rest 与 Kenney character-a.fbx 完全一致，实例化后把
///   <see cref="MeshInstance3D.Skeleton"/> 指向学生**现有**的 <see cref="Skeleton3D"/>
///   （骨骼名一致即可复用 FBX 自带 walk/idle 动画），随后释放 glb 自带的 Armature；
/// - 材质走 <see cref="GeometryKit.SharedClone"/> 共享实例（AUD-541 口径，逐实例克隆会红）；
/// - 蒙皮网格带 Skeleton 路径，天然排除在静态合批集合之外（AUD-541 M7BY 口径）。
///
/// 只服务 Kenney 骨架的命名学生（BuildNamedStudent）；人群用 v2 骨骼模型（53 关节），
/// 与 Kenney 骨骼名不同构，不在此路径。
/// </summary>
public static class UniformMeshes
{
    private const string Dir = "res://assets/art/models/npc/";
    private const string AtlasPath = "res://assets/art/textures/npc/npc_uni_atlas.png";
    private const string OrmPath = "res://assets/art/textures/npc/npc_uni_orm.png";
    private const string NormalPath = "res://assets/art/textures/npc/npc_uni_normal.png";

    public enum UniformStyle
    {
        Summer = 0,
        Autumn = 1,
        Pe = 2,
    }

    private static readonly string[] Files = { "uni_summer", "uni_autumn", "uni_pe" };

    private static readonly Dictionary<string, PackedScene> SceneCache = new();

    /// <summary>按名字稳定分配款式（原色对照不需要：三套轮换，确定性即可）。</summary>
    public static UniformStyle StyleFor(string nodeName)
    {
        int hash = CampusSpike.StableNameHash(nodeName);
        return (UniformStyle)(System.Math.Abs(hash) % Files.Length);
    }

    /// <summary>
    /// 给学生模型挂一套校服。返回挂上的节点（失败返回 null，不阻断学生出场）。
    /// 必须在 <paramref name="studentModel"/> 已入树后调用（要解析 Skeleton 绝对路径）。
    /// </summary>
    public static Node3D? Attach(Node3D studentModel, UniformStyle style)
    {
        if (studentModel == null)
        {
            return null;
        }

        Skeleton3D? skeleton = studentModel.FindChildren("*", "Skeleton3D", true, false)
            .OfType<Skeleton3D>().FirstOrDefault();
        if (skeleton == null)
        {
            GD.PushWarning($"[S08] 学生模型没有 Skeleton3D，跳过校服：{studentModel.GetPath()}");
            return null;
        }

        string key = Files[(int)style];
        if (!SceneCache.TryGetValue(key, out PackedScene? scene))
        {
            if (!ResourceLoader.Exists(Dir + key + ".glb"))
            {
                GD.PushWarning($"[S08] 校服资产缺失：{key}.glb");
                return null;
            }
            scene = GD.Load<PackedScene>(Dir + key + ".glb");
            if (scene == null)
            {
                GD.PushWarning($"[S08] 校服资产加载失败：{key}.glb");
                return null;
            }
            SceneCache[key] = scene;
        }

        Node3D? instance = scene.Instantiate<Node3D>();
        if (instance == null)
        {
            return null;
        }

        var meshes = new List<MeshInstance3D>();
        foreach (Node node in instance.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is MeshInstance3D mesh && mesh.Mesh != null)
            {
                meshes.Add(mesh);
            }
        }
        if (meshes.Count == 0)
        {
            GD.PushWarning($"[S08] 校服 glb 内没有网格：{key}");
            instance.Free();
            return null;
        }

        // 先把网格摘到学生模型下（继承模型的自适应缩放/落位），再指向学生现有骨架。
        // glb 自带的 Armature 是导出陪衬，绑定完成后整棵空壳释放。
        var host = new Node3D { Name = key };
        studentModel.AddChild(host);
        host.Position = Vector3.Zero;
        StandardMaterial3D material = SharedMaterial();

        foreach (MeshInstance3D mesh in meshes)
        {
            Node parent = mesh.GetParent();
            parent.RemoveChild(mesh);
            mesh.Owner = null; // 摘出 glb 场景时清 owner，避免改名后的 owner 一致性告警
            host.AddChild(mesh);
            mesh.Skeleton = skeleton.GetPath();
            mesh.MaterialOverride = material;
        }

        // glb 根（Armature/Skeleton3D）是导出陪衬，网格已全部摘出——整棵空壳释放。
        instance.Free();
        return host;
    }

    /// <summary>
    /// 三套校服共用的唯一材质实例：albedo 走 npc_uni_atlas 2K，ORM 走同目录
    /// npc_uni_orm（G=roughness / B=metallic），法线 npc_uni_normal。
    /// 按名进 GeometryKit.SolidCache（AUD-541 判据：共享实例）。
    /// </summary>
    public static StandardMaterial3D SharedMaterial()
    {
        var template = new StandardMaterial3D { ResourceName = "npc_uni_material" };
        if (GD.Load<Texture2D>(AtlasPath) is Texture2D atlas)
        {
            template.AlbedoTexture = atlas;
        }
        if (GD.Load<Texture2D>(OrmPath) is Texture2D orm)
        {
            template.RoughnessTexture = orm;
            template.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
            template.MetallicTexture = orm;
            template.MetallicTextureChannel = BaseMaterial3D.TextureChannel.Blue;
        }
        if (GD.Load<Texture2D>(NormalPath) is Texture2D normal)
        {
            template.NormalEnabled = true;
            template.NormalTexture = normal;
        }
        template.Roughness = 0.82f;
        template.Metallic = 0.0f;
        template.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps;
        return GeometryKit.SharedClone("NpcUniformAtlas", template);
    }
}
