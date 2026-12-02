using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// D16 放行后的 6 张 CC0 磁盘贴图（只从自家 Unity 源仓复制，不下载、不改源仓）。
/// 目录与源仓同构：`assets/art/surfaces/AC_*_Diffuse.jpg`；许可与来源留痕在同目录
/// `LICENSE-ambientcg.txt` / `LICENSE-polyhaven.txt`，人工说明见 `docs/cc0-surfaces.md`。
/// 文件字节、SHA256、尺寸在此冻结：AUD-402 逐张核对，任一被替换/缺图即 FAIL。
/// </summary>
public static class Cc0SurfaceTextures
{
    public sealed class Def
    {
        public string MaterialName = string.Empty;
        public string FileName = string.Empty;
        public long Bytes;
        public string Sha256 = string.Empty;
        public int Width;
        public int Height;

        /// <summary>
        /// 退役贴图：文件仍入库且哈希冻结（磁盘账照核），但代码里已不再有材质使用它。
        /// S14 起校园树改走 Blender veg kit + nature 贴图，`AC_Bark004` 失去最后一个使用者。
        /// </summary>
        public bool Retired;
    }

    public static readonly Def Asphalt009 = new()
    {
        MaterialName = "MainRoad",
        FileName = "AC_Asphalt009_Diffuse.jpg",
        Bytes = 3107052,
        Sha256 = "BC0CAB5FD263059DACB7A435D98B400CF3FF53250EE42EDE3A8837F68181EECC",
        Width = 2048, Height = 2048,
    };

    public static readonly Def Concrete030 = new()
    {
        MaterialName = "GateConcrete",
        FileName = "AC_Concrete030_Diffuse.jpg",
        Bytes = 3535485,
        Sha256 = "DBD2447513AED53BC2DD3335274312EE5B545066DD1C7320AE3526A86FC806A1",
        Width = 2048, Height = 2048,
    };

    public static readonly Def Tiles038 = new()
    {
        MaterialName = "WashTile",
        FileName = "AC_Tiles038_Diffuse.jpg",
        Bytes = 905703,
        Sha256 = "E7FB75BE6B72586B31EFF330D80A7F4E0EB312A324606EC633A2E83BD3C44091",
        Width = 2048, Height = 1024,
    };

    public static readonly Def Bark004 = new()
    {
        MaterialName = "TreeBark",
        FileName = "AC_Bark004_Diffuse.jpg",
        Bytes = 5686988,
        Sha256 = "0F58EE777450FD5A709FA2CD1046E8A224C6EFD60E221507F2E61D0AA1E3C682",
        Width = 2048, Height = 2048,
        // S14：唯一使用者（程序化 BuildTree 的树皮 Box）已换成 Blender veg kit，
        // 磁盘账保留（bytes/SHA256 仍锁），材质/使用两项按退役跳过。
        Retired = true,
    };

    public static readonly Def BrownMud03 = new()
    {
        MaterialName = "ShoreWet",
        FileName = "AC_brown_mud_03_Diffuse.jpg",
        Bytes = 2133326,
        Sha256 = "57A87DAE26769677578AB53B8829FE9B1E4DFEC1AE1726F2942CE99FC73F400B",
        Width = 2048, Height = 2048,
    };

    public static readonly Def PaintedMetal003 = new()
    {
        MaterialName = "LampGlow",
        FileName = "AC_PaintedMetal003_Diffuse.jpg",
        Bytes = 5385729,
        Sha256 = "3348B8B6DBEAF53E386BCE4B7368DFA94DE9F528D62A6FBD4854A8C302C7973D",
        Width = 2048, Height = 2048,
    };

    public static readonly IReadOnlyList<Def> All = new[]
    {
        Asphalt009, Concrete030, Tiles038, Bark004, BrownMud03, PaintedMetal003,
    };

    /// <summary>
    /// 导入规格真源（AUD-551 单一口径）——源仓 `AssetHealthAudit.ExternalSurfaceSpecOk`
    /// 的 Godot 等价物。源仓 `.meta` 实测：textureType=Default、sRGBTexture=1、
    /// wrapU/V=Repeat、maxTextureSize=2048、enableMipMap=1。
    /// Godot 侧落点：颜色贴图（normal/channel_pack=0）、mipmaps/generate=true、
    /// process/size_limit=2048；wrap 与 sRGB 由材质侧（TextureRepeat / AlbedoTexture
    /// 颜色槽）承担。压缩是唯一有意偏差：源仓为平台自动 DXT，Godot 冻结
    /// compress/mode=0（无损）+ detect_3d/compress_to=0，保证规格账可复现、
    /// 不被编辑器按 3D 用法自动改写。
    /// </summary>
    public const int ImportSizeLimit = 2048;

    private static readonly Dictionary<string, Texture2D> Cache = new();

    public static string ResPath(Def def) => "res://assets/art/surfaces/" + def.FileName;

    /// <summary>导入规格文件路径（`.import` 与源图同目录，随仓库入库）。</summary>
    public static string ImportPath(Def def) => ResPath(def) + ".import";

    /// <summary>加载导入后的 Texture2D（按文件名缓存）；缺文件返回 null，由 AUD-402 判 FAIL。</summary>
    public static Texture2D? Get(Def def)
    {
        if (Cache.TryGetValue(def.FileName, out var cached))
        {
            return cached;
        }

        string path = ResPath(def);
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var texture = GD.Load<Texture2D>(path);
        if (texture != null)
        {
            Cache[def.FileName] = texture;
        }
        return texture;
    }
}
