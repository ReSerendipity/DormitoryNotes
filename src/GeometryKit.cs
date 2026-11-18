using Godot;
using System.Collections.Generic;

namespace DormitoryNotes.Spike;

/// <summary>
/// 纯色基元工厂 —— Unity 仓 GeometryKit 的 Godot spike 移植子集。
/// 语义保留：Solid(name,color) 按名复用（单一真源）、基元即建即用、米制尺寸。
/// Textured(name, def, uvScale) 为 AUD-401 程序化贴图路线（运行期 ImageTexture，零资源文件）。
/// 非目标：BoxUV 贴图族（米制烘焙 UV）仍候 P1 正式移植；当前用材质级 Uv1Scale 平铺。
/// </summary>
public static class GeometryKit
{
    private static readonly Dictionary<string, StandardMaterial3D> SolidCache = new();

    private static readonly Dictionary<string, ShaderMaterial> ShaderCache = new();

    private static readonly Dictionary<string, SurfaceTextures.Def> TexturedCatalog = new();

    private static readonly Dictionary<string, Cc0SurfaceTextures.Def> ExternalCatalog = new();

    /// <summary>按名复用的纯色材质（对应 Unity 仓 GeometryKit.Solid 单一真源语义）。</summary>
    public static StandardMaterial3D Solid(string name, Color color)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D { AlbedoColor = color };
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// 缓存内的双面材质变体：由源材质复制**一次**后按名入缓存，之后所有调用返回同一实例
    /// （不是逐实例克隆；凹壳/内壁可见件与 AUD-541「静态几何共享材质」判据同口径）。
    /// </summary>
    public static StandardMaterial3D DoubleSided(string name, StandardMaterial3D source)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = (StandardMaterial3D)source.Duplicate();
        mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// 是否为 SolidCache 中的共享实例（AUD-541 判据：静态几何不得挂逐实例材质克隆）。
    /// 按引用相等判断；Duplicate() 出来的副本即便字段全同也返回 false。
    /// </summary>
    public static bool IsSharedMaterial(Material? mat)
    {
        if (mat == null)
        {
            return false;
        }

        foreach (var cached in SolidCache.Values)
        {
            if (cached == mat)
            {
                return true;
            }
        }

        // P9-B1：程序化着色器材质也走同一份共享缓存（AUD-541 同一判据）。
        foreach (var cached in ShaderCache.Values)
        {
            if (cached == mat)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// P9-B1 建筑外墙程序化材质（零资产、世界空间噪声）：按名共享，
    /// 三栋楼只差 base_color/潮渍高度；shader 缺失时回退 Solid 并吵一声。
    /// </summary>
    public static Material BuildingWall(string name, Color baseColor, float grimeHeight = 1.35f)
    {
        if (ShaderCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        Shader? shader = GD.Load<Shader>(BuildingWallShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[P9] wall shader not found: {BuildingWallShaderPath}; fallback to Solid");
            return Solid(name + "_Fallback", baseColor);
        }

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("base_color", baseColor);
        mat.SetShaderParameter("grime_height", grimeHeight);
        ShaderCache[name] = mat;
        return mat;
    }

    public const string BuildingWallShaderPath = "res://src/Shaders/BuildingWall.gdshader";

    /// <summary>
    /// 程序化贴图材质（AUD-401 程序化那半）：运行期 ImageTexture + 按名共享缓存。
    /// 源仓口径：贴图承载颜色、tint 近 1（E1 color×texture 相乘红线）；Uv1Scale 放大
    /// 0..1 基元 UV，按“一块贴图 = MetresPerTile 米”换算平铺次数（逐材质，非逐网格）。
    /// </summary>
    public static StandardMaterial3D Textured(string name, SurfaceTextures.Def def, Vector3 uvScale,
        Color? tint = null)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = tint ?? Colors.White,
            AlbedoTexture = SurfaceTextures.Get(def),
            Uv1Scale = uvScale,
        };
        SolidCache[name] = mat;
        TexturedCatalog[name] = def;
        return mat;
    }

    /// <summary>已挂程序化贴图的材质 → Def（审计按此对账 11 张全覆盖）。</summary>
    public static IReadOnlyDictionary<string, SurfaceTextures.Def> TexturedMaterials => TexturedCatalog;

    /// <summary>
    /// CC0 磁盘贴图材质（D16）：与程序化贴图同一套 SolidCache 共享语义，
    /// 运行期 `GD.Load` 导入后的 JPG，不生成、不克隆；AUD-402 按此对账。
    /// </summary>
    public static StandardMaterial3D TexturedAsset(string name, Cc0SurfaceTextures.Def def,
        Vector3 uvScale, Color tint)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = tint,
            AlbedoTexture = Cc0SurfaceTextures.Get(def),
            Uv1Scale = uvScale,
        };
        SolidCache[name] = mat;
        ExternalCatalog[name] = def;
        return mat;
    }

    /// <summary>
    /// 灯头类发光材质挂 CC0 底材：白昼灭 Emission 时露出 PaintedMetal 贴图，
    /// 夜间恢复暖光；共享缓存口径与 Solid/Textured 相同（AUD-541 不破）。
    /// </summary>
    public static StandardMaterial3D TexturedGlow(string name, Cc0SurfaceTextures.Def def,
        Color baseColor, Color glowColor, Vector3 uvScale, float energy = 1f)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = baseColor,
            AlbedoTexture = Cc0SurfaceTextures.Get(def),
            Uv1Scale = uvScale,
            EmissionEnabled = true,
            Emission = glowColor,
            EmissionEnergyMultiplier = energy,
        };
        SolidCache[name] = mat;
        ExternalCatalog[name] = def;
        return mat;
    }

    /// <summary>已挂 CC0 磁盘贴图的材质 → Def（AUD-402 逐张对账用）。</summary>
    public static IReadOnlyDictionary<string, Cc0SurfaceTextures.Def> ExternalMaterials => ExternalCatalog;

    /// <summary>按名取缓存材质（审计核对 AlbedoTexture/Uv1Scale 用；未建立返回 null）。</summary>
    public static StandardMaterial3D? GetCached(string name)
    {
        return SolidCache.TryGetValue(name, out var mat) ? mat : null;
    }

    /// <summary>发光材质（对应 Unity 仓 _EmissionColor/_EMISSION 语义，LampGlow 族）。</summary>
    public static StandardMaterial3D Glow(string name, Color color, float energy = 1.0f)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = energy,
        };
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// P9-B2 湿面材质（积水/金属盖）：低粗糙 + 高 specular，靠天空反射读出"湿"；
    /// 与 Solid 同缓存，AUD-541 的共享材质口径不变。
    /// </summary>
    public static StandardMaterial3D Glossy(string name, Color color, float roughness,
        float specular = 0.6f, float metallic = 0f)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            Roughness = roughness,
            Metallic = metallic,
            MetallicSpecular = specular,
        };
        SolidCache[name] = mat;
        return mat;
    }
    /// <summary>
    /// 发光材质（底色与自发光色分离）：白昼灭 Emission 时露出中性底材，夜间恢复暖光。
    /// 终版复验 #3：源仓 BuildStreetlight 灯头是 PaintedMetal（基色 0.92/0.93/0.95），
    /// 独立 Glow 盒承载暖光；spike 无该贴图资源，以同基色中性底 + 暖 Emission 合并近似。
    /// </summary>
    public static StandardMaterial3D GlowWithBase(string name, Color baseColor, Color glowColor,
        float energy = 1.0f)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            AlbedoColor = baseColor,
            EmissionEnabled = true,
            Emission = glowColor,
            EmissionEnergyMultiplier = energy,
        };
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>纯色盒基元（对应 GeometryKit.Box）。size=全尺寸（米制）。</summary>
    public static MeshInstance3D Box(string name, Vector3 size, Vector3 pos, Material mat)
    {
        var mesh = new BoxMesh { Size = size };
        return Place(name, mesh, pos, mat);
    }

    /// <summary>纯色柱基元（对应 GeometryKit.Cylinder）。height=全高，diameter=直径。</summary>
    public static MeshInstance3D Cylinder(string name, float height, float diameter, Vector3 pos, Material mat)
    {
        var mesh = new CylinderMesh { Height = height, TopRadius = diameter / 2f, BottomRadius = diameter / 2f };
        return Place(name, mesh, pos, mat);
    }

    /// <summary>椭球基元（对应 GeometryKit.Sphere 的近似：XZ 同径，Y 为全高）。</summary>
    public static MeshInstance3D Sphere(string name, Vector3 size, Vector3 pos, Material mat)
    {
        var mesh = new SphereMesh { Height = size.Y, Radius = size.X / 2f };
        return Place(name, mesh, pos, mat);
    }

    /// <summary>与网格同尺寸的静态碰撞体（程序化建筑的碰撞随建随挂）。</summary>
    public static StaticBody3D StaticBox(string name, Vector3 size, Vector3 pos)
    {
        var body = new StaticBody3D { Name = name, Position = pos };
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
        body.AddChild(shape);
        return body;
    }

    private static MeshInstance3D Place(string name, Mesh mesh, Vector3 pos, Material mat)
    {
        var mi = new MeshInstance3D { Name = name, Mesh = mesh, Position = pos };
        if (mat != null)
        {
            mi.MaterialOverride = mat;
        }

        return mi;
    }
}
