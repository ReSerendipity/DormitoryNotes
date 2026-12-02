using Godot;
using System;

namespace DormitoryNotes.World;

/// <summary>
/// S15：场地模块铺设器。视觉几何全部来自 `assets/art/models/site/*.glb`（Blender 建），
/// 这里只做「按 1m 网格铺 + 共享材质 + MultiMesh 合批」，不生成任何几何。
///
/// 口径：
/// ① 模块 pivot 在**顶面中心**（Blender 里顶面 z=0、厚度向下），因此落位参数是「顶面 y」，
///    与既有地面高差（Ground 顶 0.00 / MainRoad 顶 0.06 / 步道 0.07）一一对应，不改高度。
/// ② 铺装极端行/列按剩余尺寸非等比缩放（例：主路 89m ÷ 6m = 14 整段 + 5m 收尾），
///    保证总覆盖与旧 Box 完全等长，P1a 行走面（Ground 碰撞盒）不受影响。
/// ③ 所有模块共用一个 2K atlas 材质（`site_ground_trim.png` 九区，UV 已烘进 glb），
///    材质按名进 GeometryKit.SolidCache，AUD-541 的「共享材质」判据不变。
/// </summary>
public static class SiteTiles
{
    public const string Dir = "res://assets/art/models/site/";

    private static StandardMaterial3D? _trim;
    private static StandardMaterial3D? _props;
    private static readonly System.Collections.Generic.Dictionary<string, Mesh> Cache = new();

    /// <summary>场地共享材质：albedo + ORM(G=rough, B=metal) + normal，2K。</summary>
    public static StandardMaterial3D Trim()
    {
        if (_trim != null)
            return _trim;

        var mat = new StandardMaterial3D
        {
            ResourceName = "SiteGroundTrim",
            AlbedoTexture = GD.Load<Texture2D>("res://assets/art/textures/site/site_ground_trim.png"),
            NormalEnabled = true,
            NormalTexture = GD.Load<Texture2D>("res://assets/art/textures/site/site_ground_normal.png"),
            Roughness = 0.9f,
            Metallic = 0f,
            Uv1Scale = Vector3.One,
            VertexColorUseAsAlbedo = true,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        Texture2D? orm = GD.Load<Texture2D>("res://assets/art/textures/site/site_ground_orm.png");
        if (orm != null)
        {
            mat.RoughnessTexture = orm;
            mat.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
            mat.MetallicTexture = orm;
            mat.MetallicTextureChannel = BaseMaterial3D.TextureChannel.Blue;
            mat.AOEnabled = true;
            mat.AOTexture = orm;
            mat.AOTextureChannel = BaseMaterial3D.TextureChannel.Red;
            mat.AOLightAffect = 0.35f;
        }
        _trim = mat;
        return mat;
    }

    /// <summary>S16 小件共享材质：props atlas（墙身/压顶/露砖/花岗岩/漆铁/篮板/白漆/胶面/石）。</summary>
    public static StandardMaterial3D Props()
    {
        if (_props != null)
            return _props;

        var mat = new StandardMaterial3D
        {
            ResourceName = "SitePropsTrim",
            AlbedoTexture = GD.Load<Texture2D>("res://assets/art/textures/site/site_props_trim.png"),
            NormalEnabled = true,
            NormalTexture = GD.Load<Texture2D>("res://assets/art/textures/site/site_props_normal.png"),
            Roughness = 0.85f,
            Metallic = 0f,
            Uv1Scale = Vector3.One,
            VertexColorUseAsAlbedo = true,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        Texture2D? orm = GD.Load<Texture2D>("res://assets/art/textures/site/site_props_orm.png");
        if (orm != null)
        {
            mat.RoughnessTexture = orm;
            mat.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
            mat.MetallicTexture = orm;
            mat.MetallicTextureChannel = BaseMaterial3D.TextureChannel.Blue;
            mat.AOEnabled = true;
            mat.AOTexture = orm;
            mat.AOTextureChannel = BaseMaterial3D.TextureChannel.Red;
            mat.AOLightAffect = 0.35f;
        }
        _props = mat;
        return mat;
    }

    public static Mesh? Mesh(string module)
    {
        if (Cache.TryGetValue(module, out Mesh? cached))
            return cached;

        var packed = GD.Load<PackedScene>(Dir + module + ".glb");
        if (packed == null)
        {
            GD.PushWarning($"[S15] site module missing: {module}");
            return null;
        }
        var inst = packed.Instantiate<Node3D>();
        MeshInstance3D? mi = FindMesh(inst);
        Mesh? mesh = mi?.Mesh;
        inst.Free();
        if (mesh != null)
            Cache[module] = mesh;
        return mesh;
    }

    private static MeshInstance3D? FindMesh(Node node)
    {
        if (node is MeshInstance3D mi && mi.Mesh != null)
            return mi;
        foreach (Node child in node.GetChildren())
        {
            MeshInstance3D? found = FindMesh(child);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>
    /// 按网格铺一片。`area` 用 XZ 平面矩形（在世界系；父节点须无旋转/缩放），
    /// `topY` 是模块顶面高度，cellX/cellZ 是模块尺寸。返回 MultiMeshInstance3D。
    /// </summary>
    public static MultiMeshInstance3D? Field(Node3D parent, string name, string module,
        Rect2 area, float topY, float cellX, float cellZ, Material material,
        bool castShadow = true, float colorJitter = 0f)
    {
        Mesh? mesh = Mesh(module);
        if (mesh == null)
            return null;

        int cols = Mathf.Max(1, Mathf.RoundToInt(area.Size.X / cellX));
        int rows = Mathf.Max(1, Mathf.RoundToInt(area.Size.Y / cellZ));
        // 整除优先：剩余不足一件时把末列/末行按比例缩，保证总长严格等于 area
        float stepX = area.Size.X / cols;
        float stepZ = area.Size.Y / rows;

        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
        };
        // Godot 要求实例数还是 0 的时候切换 use_colors
        mm.UseColors = colorJitter > 0f;
        mm.InstanceCount = cols * rows;
        mm.CustomAabb = new Aabb(
            new Vector3(area.Position.X, topY - 0.6f, area.Position.Y),
            new Vector3(area.Size.X, 1.2f, area.Size.Y));

        var rng = new Random(20261130);
        int i = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var pos = new Vector3(
                    area.Position.X + (c + 0.5f) * stepX,
                    topY,
                    area.Position.Y + (r + 0.5f) * stepZ);
                var basis = Basis.Identity.Scaled(new Vector3(stepX / cellX, 1f, stepZ / cellZ));
                mm.SetInstanceTransform(i, new Transform3D(basis, pos));
                if (colorJitter > 0f)
                {
                    // 逐件明度微差（±colorJitter）：打散同一 2m/6m 模块的平铺重复感。
                    float k = 1f + ((float)rng.NextDouble() * 2f - 1f) * colorJitter;
                    mm.SetInstanceColor(i, new Color(k, k, k, 1f));
                }
                i++;
            }
        }

        var node = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(node);
        return node;
    }

    /// <summary>单件铺（路缘石/雨水篦子）：同一模块的多实例仍走 MultiMesh。</summary>
    public static MultiMeshInstance3D? Row(Node3D parent, string name, string module,
        System.Collections.Generic.List<Transform3D> transforms, Material material,
        Aabb bounds, bool castShadow = true)
    {
        Mesh? mesh = Mesh(module);
        if (mesh == null || transforms.Count == 0)
            return null;

        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count,
            CustomAabb = bounds,
        };
        for (int i = 0; i < transforms.Count; i++)
            mm.SetInstanceTransform(i, transforms[i]);

        var node = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(node);
        return node;
    }

    /// <summary>
    /// 沿一条线铺固定长度模块（围墙 3m 段 / 跑道 3m 标线）：`from`→`to` 用 XZ 平面点，
    /// 模块长边在 +x、pivot 在底/顶面中心，末段按 `realStep/moduleLen` 非等比缩放保证总长精确。
    /// </summary>
    public static MultiMeshInstance3D? Strip(Node3D parent, string name, string module,
        Vector2 from, Vector2 to, float topY, float moduleLen, float halfWidth,
        Material material, float height = 3.4f, bool castShadow = true)
    {
        Mesh? mesh = Mesh(module);
        if (mesh == null)
            return null;

        Vector2 d = to - from;
        float len = d.Length();
        if (len < 0.01f)
            return null;
        Vector2 dir = d / len;
        float yaw = Mathf.Atan2(-dir.Y, dir.X);
        int count = Mathf.Max(1, Mathf.RoundToInt(len / moduleLen));
        float realStep = len / count;

        var list = new System.Collections.Generic.List<Transform3D>(count);
        for (int i = 0; i < count; i++)
        {
            Vector2 p = from + dir * ((i + 0.5f) * realStep);
            var basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(realStep / moduleLen, 1f, 1f));
            list.Add(new Transform3D(basis, new Vector3(p.X, topY, p.Y)));
        }

        Vector3 lo = new(Mathf.Min(from.X, to.X) - halfWidth, topY - 0.4f,
            Mathf.Min(from.Y, to.Y) - halfWidth);
        Vector3 hi = new(Mathf.Max(from.X, to.X) + halfWidth, topY + height,
            Mathf.Max(from.Y, to.Y) + halfWidth);
        return Row(parent, name, module, list, material, new Aabb(lo, hi - lo), castShadow);
    }

    /// <summary>沿一条线摆 1m 件（路缘石）：`from`→`to` 间隔 step，yaw 让长边沿走向。</summary>
    public static void Along(System.Collections.Generic.List<Transform3D> into,
        Vector2 from, Vector2 to, float topY, float step)
    {
        Vector2 d = to - from;
        float len = d.Length();
        if (len < 0.01f)
            return;
        Vector2 dir = d / len;
        // 模块长边在 +x：绕 Up 转 θ 后 +x → (cos θ, 0, -sin θ)，要它等于 (dir.X, 0, dir.Y)
        float yaw = Mathf.Atan2(-dir.Y, dir.X);
        int count = Mathf.Max(1, Mathf.RoundToInt(len / step));
        float realStep = len / count;
        for (int i = 0; i < count; i++)
        {
            Vector2 p = from + dir * ((i + 0.5f) * realStep);
            var basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(realStep / step, 1f, 1f));
            into.Add(new Transform3D(basis, new Vector3(p.X, topY, p.Y)));
        }
    }
}
