using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.NPC;

/// <summary>
/// v2 校服配色变体（M7BS）。校服颜色不在贴图里，在 COLOR_0 顶点色上——
/// `tools/probe_v2_parts.gd` 按顶点色分组量出来：
/// 外套拼色（藏青块）#4f575f（4269 顶点，y 0.85–1.29）、领口 #5f676f（983，y 1.15–1.32）、
/// 裤腿 #17171f（2360，y 0.13–1.19）、手 #bf7f5f（1045，y 0.87–0.98）、鞋底 #ffffff（614，y 0–0.10）。
/// 外套主体则是**贴图上的近白色**（顶点色接近 1），所以配色要分两路：
/// 一路把近白主体往目标色拉，一路把藏青拼色块乘色；皮肤（r0.75/g0.50）和鞋底（y&lt;0.15）都排除，
/// 否则会出现蓝手蓝鞋。整模乘色会把皮肤染蓝、白条染脏——那是旧 tint 只能做明度变化的原因。
/// 顶点色可能是线性空间，拼色块用**相对原色乘算**表达，主体用**向目标色插值**，都不依赖色彩空间定义。
/// </summary>
public static class UniformVariants
{
    /// <summary>变体数（0 = 主角同款原色，留作对照）。</summary>
    public const int Count = 5;

    public static readonly string[] Names = { "原色", "藏青", "深灰", "墨绿", "酒红" };

    private readonly struct Palette
    {
        public readonly Color Body;      // 近白主体要拉到的颜色
        public readonly float BodyPull;  // 插值强度（0 = 不动）
        public readonly Vector3 Dark;    // 藏青拼色块的乘算色偏

        public Palette(Color body, float bodyPull, Vector3 dark)
        {
            Body = body;
            BodyPull = bodyPull;
            Dark = dark;
        }
    }

    private static readonly Palette[] Palettes =
    {
        new(Colors.White, 0f, Vector3.One),                    // 0 原色（对照，不重写）
        new(new Color(0.40f, 0.48f, 0.64f), 0.72f, new Vector3(0.38f, 0.45f, 0.78f)),  // 1 藏青
        new(new Color(0.70f, 0.71f, 0.72f), 0.55f, new Vector3(0.62f, 0.62f, 0.62f)),  // 2 浅灰
        new(new Color(0.42f, 0.54f, 0.45f), 0.70f, new Vector3(0.55f, 0.86f, 0.62f)),  // 3 墨绿
        new(new Color(0.58f, 0.34f, 0.33f), 0.70f, new Vector3(0.62f, 0.26f, 0.25f)),  // 4 酒红
    };

    // 藏青拼色块的包围盒（实测主色 ± 烘焙明暗差；白 1.0、裤腿 0.12、皮肤 r0.75 都在盒外）
    private const float FamilyRMin = 0.25f, FamilyRMax = 0.42f;
    private const float FamilyGMin = 0.27f, FamilyGMax = 0.45f;
    private const float FamilyBMin = 0.29f, FamilyBMax = 0.47f;
    // 近白主体的判据与「鞋底以上」的高度门槛（脚在 mesh 局部 y 0–0.10）
    private const float WhiteMin = 0.80f;
    private const float MinBodyY = 0.15f;

    private const string BodyMaterial = "tripo_tex_material";

    // 同一份源网格 × 同一变体只重建一次（换人只换引用，不重复拷 1.4 万顶点）
    private static readonly Dictionary<string, ArrayMesh> Cache = new();

    public static Vector3 DarkTintOf(int variant) => Palettes[Mod(variant)].Dark;

    /// <summary>
    /// 单个顶点色的重写规则（纯函数，M7BZ 抽出给单测）：不碰任何 Godot 对象。
    /// 判据与 Apply/Retint 完全同一条路径——藏青拼色块相对原色乘算、近白主体向目标色插值、
    /// 皮肤与鞋底（y &lt; 0.15）原样返回、variant 0 整条短路。
    /// </summary>
    public static Color RetintColor(Color c, float y, int variant, out bool changed)
    {
        changed = false;
        variant = Mod(variant);
        if (variant == 0)
        {
            return c;
        }

        Palette v = Palettes[variant];
        bool navy = c.R >= FamilyRMin && c.R <= FamilyRMax
            && c.G >= FamilyGMin && c.G <= FamilyGMax
            && c.B >= FamilyBMin && c.B <= FamilyBMax;
        if (navy)
        {
            changed = true;
            return new Color(
                Mathf.Clamp(c.R * v.Dark.X, 0f, 1f),
                Mathf.Clamp(c.G * v.Dark.Y, 0f, 1f),
                Mathf.Clamp(c.B * v.Dark.Z, 0f, 1f),
                c.A);
        }
        bool white = c.R >= WhiteMin && c.G >= WhiteMin && c.B >= WhiteMin && y >= MinBodyY;
        if (!white)
        {
            return c;
        }
        changed = true;
        float t = v.BodyPull;
        return new Color(
            Mathf.Lerp(c.R, v.Body.R, t),
            Mathf.Lerp(c.G, v.Body.G, t),
            Mathf.Lerp(c.B, v.Body.B, t),
            c.A);
    }

    /// <summary>把模型外套换成第 variant 号配色。variant 0 是原色，返回 0。</summary>
    public static int Apply(Node3D model, int variant)
    {
        variant = Mod(variant);
        if (variant == 0 || model == null)
        {
            return 0;
        }

        int rewritten = 0;
        foreach (Node child in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D meshInstance || meshInstance.Mesh is not ArrayMesh mesh)
            {
                continue;
            }
            bool hasBody = false;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                if (meshInstance.GetActiveMaterial(s) is BaseMaterial3D mat
                    && mat.ResourceName == BodyMaterial)
                {
                    hasBody = true;
                    break;
                }
            }
            if (!hasBody)
            {
                continue;
            }

            string key = mesh.GetRid() + ":" + variant;
            if (!Cache.TryGetValue(key, out ArrayMesh? rebuilt))
            {
                rebuilt = Rebuild(mesh, variant, out rewritten);
                if (rebuilt == null)
                {
                    return 0;
                }
                Cache[key] = rebuilt;
            }
            meshInstance.Mesh = rebuilt;
        }
        return rewritten;
    }

    /// <summary>
    /// 给 v2 模型套「可读顶点色」的材质（每实例一份，互不串色）：
    /// `VertexColorUseAsAlbedo` 必须显式打开，否则 COLOR_0 根本不参与渲染——
    /// M7BS 第一版探针就栽在这：五个人全白，因为只在人群那边开了这个开关。
    /// 亮度 brightness 乘在 albedo 上（黑书包的颜色写在 albedo_color 里，只能乘不能赋值）。
    /// </summary>
    public static void ApplyLook(Node3D model, Color brightness)
    {
        var own = new Dictionary<string, BaseMaterial3D>();
        foreach (Node child in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D mesh || mesh.Mesh == null)
            {
                continue;
            }
            for (int s = 0; s < mesh.Mesh.GetSurfaceCount(); s++)
            {
                if (mesh.GetActiveMaterial(s) is not BaseMaterial3D mat)
                {
                    continue;
                }
                string key = mat.ResourceName;
                if (!own.TryGetValue(key, out BaseMaterial3D? copy))
                {
                    copy = (BaseMaterial3D)mat.Duplicate();
                    copy.VertexColorUseAsAlbedo = true;
                    copy.Roughness = key == "pack_shell" ? 0.92f : 0.86f;
                    if (key == "pack_shell")
                    {
                        // 与 PlayerAvatar 同口径：壳面没有贴图，压镜面消掉竖直背面那块「浅灰卡片」。
                        copy.AlbedoTexture = null;
                        copy.AlbedoColor = new Color(0.012f, 0.013f, 0.016f) * brightness;
                    }
                    else
                    {
                        copy.AlbedoColor = mat.AlbedoColor * brightness;
                    }
                    if (copy is StandardMaterial3D standard)
                    {
                        standard.Metallic = 0f;
                        standard.MetallicSpecular = key == "pack_shell" ? 0.05f : 0.16f;
                    }
                    own[key] = copy;
                }
                mesh.SetSurfaceOverrideMaterial(s, copy);
            }
        }
    }

    /// <summary>复制整套 arrays、只改身体那层的 COLOR_0，其余层原样重建（骨骼/蒙皮数组跟着走）。</summary>
    private static ArrayMesh? Rebuild(ArrayMesh mesh, int variant, out int rewritten)
    {
        rewritten = 0;
        var result = new ArrayMesh();
        bool touched = false;
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            Godot.Collections.Array arrays = mesh.SurfaceGetArrays(s);
            bool isBody = mesh.SurfaceGetMaterial(s) is BaseMaterial3D mat
                && mat.ResourceName == BodyMaterial;
            if (isBody
                && arrays[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.PackedColorArray
                && arrays[(int)Mesh.ArrayType.Vertex].VariantType == Variant.Type.PackedVector3Array)
            {
                var colors = arrays[(int)Mesh.ArrayType.Color].As<Color[]>();
                var verts = arrays[(int)Mesh.ArrayType.Vertex].As<Vector3[]>();
                if (colors is { Length: > 0 } && verts is { Length: > 0 } && verts.Length == colors.Length)
                {
                    var copy = new Color[colors.Length];
                    for (int i = 0; i < colors.Length; i++)
                    {
                        copy[i] = RetintColor(colors[i], verts[i].Y, variant, out bool oneChanged);
                        if (oneChanged)
                        {
                            rewritten++;
                        }
                    }
                    arrays[(int)Mesh.ArrayType.Color] = copy;
                    touched = true;
                }
            }
            result.AddSurfaceFromArrays(mesh.SurfaceGetPrimitiveType(s), arrays);
            result.SurfaceSetMaterial(result.GetSurfaceCount() - 1, mesh.SurfaceGetMaterial(s));
        }
        return touched ? result : null;
    }

    private static int Mod(int v) => ((v % Count) + Count) % Count;
}



