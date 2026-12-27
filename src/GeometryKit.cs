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

        var mat = new StandardMaterial3D { AlbedoColor = color, VertexColorUseAsAlbedo = name == "TrackRed" || name == "FieldGreen" || name == "PhoneBoothSignMat" || name == "DormPlaqueBoard" || name == "SouthGatePylonBoard" || name == "CanteenWindowBoard" || name == "CanteenSignMat" };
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
    /// 外部 glb 材质复制一次并按名缓存进 SolidCache：同一 glb 的所有 MeshInstance 共用
    /// 这一份，AUD-541「非逐实例克隆」判据仍成立。贴图资源不复制（Duplicate 浅拷贝）。
    /// </summary>
    public static StandardMaterial3D SharedClone(string name, StandardMaterial3D source)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = (StandardMaterial3D)source.Duplicate();
        mat.ResourceName = name;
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
    public static Material BuildingWall(string name, Color baseColor, float grimeHeight = 1.35f,
        float panelScale = 0f, float panelStrength = 0f)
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
        // WO-05：预制板分缝（默认 0 = 关闭，食堂/宿舍维持原观感）。
        if (panelScale > 0.001f)
        {
            mat.SetShaderParameter("panel_scale", panelScale);
            mat.SetShaderParameter("panel_strength", panelStrength);
        }
        // P11-5：Blender 生成的灰泥细节图（世界空间采样，不依赖 UV）
        Texture2D? detail = WallDetailTexture;
        if (detail != null)
        {
            mat.SetShaderParameter("detail_tex", detail);
            mat.SetShaderParameter("detail_strength", 0.16f);
        }
        ShaderCache[name] = mat;
        return mat;
    }

    public const string BuildingWallShaderPath = "res://src/Shaders/BuildingWall.gdshader";

    public const string WindowGlassShaderPath = "res://src/Shaders/WindowGlass.gdshader";

    /// <summary>
    /// M7BC：窗玻璃程序化材质（上亮下暗的天光渐变 + 顶部反光条），按名共享。
    /// 同 BuildingWall：三栋楼/两翼所有窗户共用一份 ShaderMaterial，
    /// AUD-541「静态几何必须挂共享材质」才成立；shader 缺失时回退 Solid 深蓝。
    /// </summary>
    public static Material WindowGlass(string name = "Vis_WindowGlass")
    {
        if (ShaderCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        Shader? shader = GD.Load<Shader>(WindowGlassShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[M7BC] window glass shader not found: {WindowGlassShaderPath}; fallback to Solid");
            return Solid(name + "_Fallback", new Color(0.19f, 0.23f, 0.27f));
        }

        var mat = new ShaderMaterial { Shader = shader };
        ShaderCache[name] = mat;
        return mat;
    }

    /// <summary>P11-5：tools/blender/gen_wall_detail.py 生成的灰泥细节图（1024²、均值 0.5）。</summary>
    public const string WallDetailTexturePath = "res://assets/art/surfaces/GEN_PlasterDetail_1024.png";

    private static Texture2D? _wallDetailTexture;

    private static Texture2D? WallDetailTexture
    {
        get
        {
            if (_wallDetailTexture == null)
                _wallDetailTexture = GD.Load<Texture2D>(WallDetailTexturePath);
            return _wallDetailTexture;
        }
    }

    public const string GroundGrassShaderPath = "res://src/Shaders/GroundGrass.gdshader";
    public const string GroundAsphaltShaderPath = "res://src/Shaders/GroundAsphalt.gdshader";
    public const string PlazaPavingShaderPath = "res://src/Shaders/PlazaPaving.gdshader";
    public const string MetalWearShaderPath = "res://src/Shaders/MetalWear.gdshader";
    public const string FoliageKeyShaderPath = "res://src/Shaders/FoliageKey.gdshader";
    public const string TreeLeafShaderPath = "res://src/Shaders/TreeLeaf.gdshader";

    /// <summary>
    /// P9-B2：着色器材质采样了哪张程序化/CC0 贴图。审计据此在
    /// StandardMaterial3D 路线之外承认「ShaderMaterial + 贴图 uniform」的挂载，
    /// 但仍要求 ①uniform 真指向该贴图 ②shader 声明 repeat_enable
    /// ③detail_scale &gt; 0 ④材质被 MeshInstance3D 使用（使用检查在调用侧）。
    /// </summary>
    public sealed class ShaderTextureBinding
    {
        public string MaterialName = string.Empty;
        public string TextureParam = string.Empty;
        public Texture2D? Texture;
    }

    private static readonly Dictionary<string, ShaderTextureBinding> ShaderTextureCatalog = new();

    /// <summary>着色器材质名 → 贴图绑定（AUD-401/402/552 对账用）。</summary>
    public static IReadOnlyDictionary<string, ShaderTextureBinding> ShaderTextureMaterials
        => ShaderTextureCatalog;

    public static ShaderMaterial? GetShaderCached(string name)
        => ShaderCache.TryGetValue(name, out ShaderMaterial? mat) ? mat : null;

    /// <summary>
    /// P22：按名共享的 ShaderMaterial（外部 GLB 覆盖材质也走 ShaderCache，
    /// AUD-541「静态几何共享材质」判据不破；同一 name 全场景返回同一实例）。
    /// </summary>
    public static ShaderMaterial SharedShader(string name, Shader shader)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
        {
            return cached;
        }

        var mat = new ShaderMaterial { Shader = shader };
        ShaderCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// P9-B2 草地世界空间材质：程序化 T_Grass 由世界坐标采样，叠大尺度冷暖斑块与
    /// 主路两侧踩踏带；仍是 ShaderCache 共享实例（AUD-541 口径不变）。
    /// </summary>
    public static Material GroundGrass(string name)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
            return cached;

        Shader? shader = GD.Load<Shader>(GroundGrassShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[P9] grass shader not found: {GroundGrassShaderPath}; fallback to Textured");
            return Textured(name, SurfaceTextures.Grass, new Vector3(48f, 68f, 1f));
        }

        Texture2D? texture = SurfaceTextures.Get(SurfaceTextures.Grass);
        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("macro_noise", GroundNoiseTexture.Get());
        mat.SetShaderParameter("detail_scale", 0.35f);
        mat.SetShaderParameter("macro_scale", 0.022f);
        mat.SetShaderParameter("dirt_strength", 0.70f);
        mat.SetShaderParameter("road_center_x", 0f);
        mat.SetShaderParameter("road_half_width", 3f);
        mat.SetShaderParameter("road_wear_width", 4.5f);
        mat.SetShaderParameter("road_z_min", -87f);
        mat.SetShaderParameter("road_z_max", 2f);
        ShaderCache[name] = mat;
        BindShaderTexture(name, "albedo_tex", texture);
        return mat;
    }

    /// <summary>
    /// P9-B2 主路世界空间材质：CC0 Asphalt009 世界坐标采样，叠大尺度补丁、
    /// 路缘磨白、轮迹抛光与少量裂缝；共享缓存/碰撞/路宽均不变。
    /// </summary>
    public static Material GroundAsphalt(string name)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
            return cached;

        Shader? shader = GD.Load<Shader>(GroundAsphaltShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[P9] asphalt shader not found: {GroundAsphaltShaderPath}; fallback to TexturedAsset");
            return TexturedAsset(name, Cc0SurfaceTextures.Asphalt009,
                new Vector3(6f / 3f, 89f / 3f, 1f), new Color(0.98f, 0.98f, 1f));
        }

        Texture2D? texture = Cc0SurfaceTextures.Get(Cc0SurfaceTextures.Asphalt009);
        if (texture == null)
        {
            GD.PushWarning("[P9] Asphalt009 texture unavailable; fallback to TexturedAsset");
            return TexturedAsset(name, Cc0SurfaceTextures.Asphalt009,
                new Vector3(6f / 3f, 89f / 3f, 1f), new Color(0.98f, 0.98f, 1f));
        }

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("macro_noise", GroundNoiseTexture.Get());
        mat.SetShaderParameter("detail_scale", 1f / 3f);
        mat.SetShaderParameter("macro_scale", 0.035f);
        mat.SetShaderParameter("edge_strength", 0.70f);
        mat.SetShaderParameter("half_width", 3f);
        mat.SetShaderParameter("edge_width", 1.0f);
        mat.SetShaderParameter("tire_offset", 1.05f);
        mat.SetShaderParameter("tire_width", 0.62f);
        ShaderCache[name] = mat;
        BindShaderTexture(name, "albedo_tex", texture);
        return mat;
    }

    /// <summary>
    /// WO-06：前庭石板铺装。世界坐标分格 + 湿斑，共享 ShaderCache（AUD-541 口径不变）。
    /// </summary>
    public static Material PlazaPaving(string name)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
            return cached;

        Shader? shader = GD.Load<Shader>(PlazaPavingShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[WO-06] plaza shader not found: {PlazaPavingShaderPath}; fallback to TexturedAsset");
            return TexturedAsset(name, Cc0SurfaceTextures.Concrete030,
                new Vector3(16f, 30f, 1f), new Color(0.86f, 0.84f, 0.80f));
        }

        Texture2D? texture = Cc0SurfaceTextures.Get(Cc0SurfaceTextures.Concrete030);
        if (texture == null)
        {
            GD.PushWarning("[WO-06] Concrete030 unavailable; fallback to TexturedAsset");
            return TexturedAsset(name, Cc0SurfaceTextures.Concrete030,
                new Vector3(16f, 30f, 1f), new Color(0.86f, 0.84f, 0.80f));
        }

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("detail_scale", 0.42f);
        mat.SetShaderParameter("tile_size", 2.0f);
        mat.SetShaderParameter("wet_amount", 0.45f);
        mat.SetShaderParameter("base_tint", new Color(0.86f, 0.84f, 0.80f));
        ShaderCache[name] = mat;
        BindShaderTexture(name, "albedo_tex", texture);
        return mat;
    }

    /// <summary>
    /// WO-07 树冠叶片：共享 ShaderMaterial（叶图集 + 风摆 + 裁切）。
    /// 只用于树 kit v2 的叶面，不参与 AUD-541 的 SolidCache 集合。
    /// </summary>
    public static ShaderMaterial TreeLeaf(string name, string texturePath, Color tint)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
            return cached;

        Shader? shader = GD.Load<Shader>(TreeLeafShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[WO-07] tree leaf shader not found: {TreeLeafShaderPath}");
            return new ShaderMaterial();
        }

        Texture2D? texture = GD.Load<Texture2D>(texturePath);
        if (texture == null)
            GD.PushWarning($"[WO-07] tree leaf texture missing: {texturePath}");

        var mat = new ShaderMaterial { Shader = shader, ResourceName = name };
        if (texture != null)
            mat.SetShaderParameter("albedo_tex", texture);
        mat.SetShaderParameter("tint", tint);
        mat.SetShaderParameter("wind_strength", 0.035f);
        ShaderCache[name] = mat;
        BindShaderTexture(name, "albedo_tex", texture);
        return mat;
    }

    private static void BindShaderTexture(string materialName, string param, Texture2D? texture)    {
        ShaderTextureCatalog[materialName] = new ShaderTextureBinding
        {
            MaterialName = materialName,
            TextureParam = param,
            Texture = texture,
        };
    }

    /// <summary>
    /// P9-B3 金属磨损材质：可选采样程序化 IronPaint（路灯），或纯色底（长椅铁架）。
    /// 世界空间噪声驱动底部锈渍/雨痕；共享缓存，AUD-541 口径不变。
    /// </summary>
    public static Material MetalWear(string name, Color baseColor, bool sampleIronPaint,
        float wearStrength, float roughness, float metallic)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
            return cached;

        Shader? shader = GD.Load<Shader>(MetalWearShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[P9] metal shader not found: {MetalWearShaderPath}; fallback to Solid/Textured");
            return sampleIronPaint
                ? Textured(name, SurfaceTextures.IronPaint, new Vector3(1f, 3f, 1f), baseColor)
                : Solid(name, baseColor);
        }

        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("base_color", baseColor);
        mat.SetShaderParameter("detail_scale", 3f);
        mat.SetShaderParameter("wear_strength", wearStrength);
        mat.SetShaderParameter("rust_height", 0.75f);
        mat.SetShaderParameter("roughness_base", roughness);
        mat.SetShaderParameter("metallic_base", metallic);
        mat.SetShaderParameter("wear_noise", GroundNoiseTexture.Get());
        if (sampleIronPaint)
        {
            Texture2D texture = SurfaceTextures.Get(SurfaceTextures.IronPaint);
            mat.SetShaderParameter("albedo_tex", texture);
            BindShaderTexture(name, "albedo_tex", texture);
        }

        ShaderCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// P9-E（2026-11-19）：Quaternius Stylized Nature（CC0）自然资产材质。
    /// 贴图由导入的 PNG 加载；树叶走 AlphaScissor + 双面，树皮不透明。
    /// 沿用 SolidCache 的按名共享口径，AUD-541 静态合批判据不变。
    /// </summary>
    public static StandardMaterial3D Cc0Nature(string name, string texturePath, bool cutout,
        string? normalPath = null)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        Texture2D? texture = GD.Load<Texture2D>(texturePath);
        if (texture == null)
        {
            GD.PushWarning($"[P9] CC0 nature texture missing: {texturePath}");
        }

        var mat = new StandardMaterial3D
        {
            ResourceName = name,
            AlbedoColor = Colors.White,
            AlbedoTexture = texture,
            Roughness = cutout ? 0.92f : 0.96f,
            Metallic = 0f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
        if (normalPath != null)
        {
            Texture2D? normal = GD.Load<Texture2D>(normalPath);
            if (normal != null)
            {
                mat.NormalEnabled = true;
                mat.NormalTexture = normal;
                mat.NormalScale = 1.0f;
            }
            else
            {
                GD.PushWarning($"[P9] CC0 nature normal missing: {normalPath}");
            }
        }

        if (cutout)
        {
            mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
            mat.AlphaScissorThreshold = 0.35f;
            mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }

        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// P23：带贴图的花岗岩/锈铁（贴图来自 Blender 侧烘焙的 PNG），三平面投影免 UV 接缝；
    /// 仍按名进 SolidCache 共享（AUD-541 判据不变）。
    /// </summary>
    public static StandardMaterial3D GateTextured(string name, string albedoPath, string roughPath,
        string? normalPath = null, float uvScale = 0.32f, float metallic = 0f, float baseRoughness = 0.62f,
        Color? tint = null)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        Texture2D? albedo = GD.Load<Texture2D>(albedoPath);
        Texture2D? rough = GD.Load<Texture2D>(roughPath);
        var mat = new StandardMaterial3D
        {
            ResourceName = name,
            AlbedoColor = tint ?? Colors.White,
            AlbedoTexture = albedo,
            Metallic = metallic,
            Roughness = baseRoughness,
            Uv1Triplanar = true,
            Uv1Scale = new Vector3(uvScale, uvScale, uvScale),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
        if (rough != null)
        {
            mat.RoughnessTexture = rough;
            mat.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Red;
        }
        if (normalPath != null && GD.Load<Texture2D>(normalPath) is Texture2D normal)
        {
            mat.NormalEnabled = true;
            mat.NormalTexture = normal;
        }
        SolidCache[name] = mat;
        return mat;
    }

    /// <summary>
    /// P9-E 追加：把无 α 的白色底草地贴图 / 带 α 的花卉图集当裁切卡片用
    /// （FoliageKey shader 丢弃近白与透明像素，并处理双面法线/透光）。共享 ShaderCache；
    /// 只用于 MultiMesh 植被，不参与 AUD-541 的 MeshInstance 集。
    /// </summary>
    public static ShaderMaterial Cc0KeyedFoliage(string name, string texturePath, Vector2 uvScale,
        Vector2? uvOffset = null, float keyThreshold = 0.90f)
    {
        if (ShaderCache.TryGetValue(name, out ShaderMaterial? cached))
        {
            return cached;
        }

        Shader? shader = GD.Load<Shader>(FoliageKeyShaderPath);
        if (shader == null)
        {
            GD.PushWarning($"[P9] foliage shader not found: {FoliageKeyShaderPath}");
        }

        Texture2D? texture = GD.Load<Texture2D>(texturePath);
        if (texture == null)
        {
            GD.PushWarning($"[P9] CC0 foliage texture missing: {texturePath}");
        }

        var mat = new ShaderMaterial { Shader = shader, ResourceName = name };
        if (texture != null)
        {
            mat.SetShaderParameter("albedo_tex", texture);
        }
        mat.SetShaderParameter("uv_scale", uvScale);
        mat.SetShaderParameter("uv_offset", uvOffset ?? Vector2.Zero);
        mat.SetShaderParameter("key_threshold", keyThreshold);
        ShaderCache[name] = mat;
        BindShaderTexture(name, "albedo_tex", texture);
        return mat;
    }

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
    /// 单张 PNG 材质（Cowork 生成的海报/贴纸）：按名进 SolidCache 共享，
    /// 不做逐实例克隆；调用方负责路径存在与导入。
    /// </summary>
    public static StandardMaterial3D PngAsset(string name, string path,
        Vector3 uvScale, Color tint)
    {
        if (SolidCache.TryGetValue(name, out var cached))
            return cached;

        Texture2D? texture = GD.Load<Texture2D>(path);
        if (texture == null)
            GD.PushWarning($"PngAsset 贴图未导入：{path}");

        var mat = new StandardMaterial3D
        {
            AlbedoColor = tint,
            AlbedoTexture = texture,
            Uv1Scale = uvScale,
            Roughness = 0.95f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
            // 海报用 QuadMesh，墙面朝向容错：双面渲染避免 +/-X 轴约定差异导致背面剔除。
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        SolidCache[name] = mat;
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

    /// <summary>
    /// 磁盘 atlas 材质（S21 prop kit）：一张 trim + 一张 ORM + 一张 normal，
    /// 一次 GD.Load、按名进 SolidCache 共享。与 `Textured`/`TexturedAsset` 同一判据，
    /// AUD-541 认它是共享实例；跨资产共用一个材质也意味着显存里只有一份图集
    /// （S20 的 cls 是「每件 glb 各带一份 2K 图」，此处不再重蹈）。
    /// </summary>
    public static StandardMaterial3D AtlasAsset(string name, string albedoPath, string ormPath,
        string normalPath, Vector3? uvScale = null, bool doubleSided = false)
    {
        if (SolidCache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var mat = new StandardMaterial3D
        {
            ResourceName = name,
            AlbedoColor = Colors.White,
            AlbedoTexture = GD.Load<Texture2D>(albedoPath),
            OrmTexture = GD.Load<Texture2D>(ormPath),
            NormalTexture = GD.Load<Texture2D>(normalPath),
            Uv1Scale = uvScale ?? Vector3.One,
        };
        if (doubleSided)
        {
            mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }

        SolidCache[name] = mat;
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
