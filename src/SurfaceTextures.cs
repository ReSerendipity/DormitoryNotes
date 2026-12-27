using System;
using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// 程序化表面贴图（AUD-401 程序化那半）：Unity `Editor/SurfaceTextures.cs` 的 Godot 直迁。
/// 11 张 Def 各自固定种子、512×512、四方连续；运行期生成 `ImageTexture` 并缓存，
/// **不落盘、不进 res://、零外部资源**（仓库迄今零 png 的惯例不破）。
/// 生成物由 GeometryKit.Textured 挂到材质（AlbedoTexture + Uv1Scale），审计按
/// 缓存实例逐张核对。
/// </summary>
public static class SurfaceTextures
{
    public const int Size = 512;

    public sealed class Def
    {
        public string Name = string.Empty;
        /// <summary>一块贴图代表的物理边长（米）——记录源仓口径，供 Uv1Scale 换算。</summary>
        public float MetresPerTile = 1f;
        public Action<Color[], Def> Paint = (_, _) => { };
    }

    public static readonly Def Terrazzo = new() { Name = "T_Terrazzo", MetresPerTile = 2.0f, Paint = PaintTerrazzo };
    public static readonly Def Plaster = new() { Name = "T_Plaster", MetresPerTile = 3.0f, Paint = PaintPlaster };
    public static readonly Def GreenPaint = new() { Name = "T_GreenPaint", MetresPerTile = 3.0f, Paint = PaintGreenPaint };
    public static readonly Def Cement = new() { Name = "T_Cement", MetresPerTile = 4.0f, Paint = PaintCement };
    public static readonly Def Wood = new() { Name = "T_Wood", MetresPerTile = 1.2f, Paint = PaintWood };
    public static readonly Def IronPaint = new() { Name = "T_IronPaint", MetresPerTile = 2.0f, Paint = PaintIron };
    public static readonly Def Water = new() { Name = "T_Water", MetresPerTile = 4.0f, Paint = PaintWater };
    public static readonly Def Grass = new() { Name = "T_Grass", MetresPerTile = 2.5f, Paint = PaintGrass };
    public static readonly Def Asphalt = new() { Name = "T_Asphalt", MetresPerTile = 3.0f, Paint = PaintAsphalt };
    public static readonly Def WindowGlass = new() { Name = "T_WindowGlass", MetresPerTile = 1.5f, Paint = PaintWindowGlass };
    public static readonly Def Dirt = new() { Name = "T_Dirt", MetresPerTile = 2.5f, Paint = PaintDirt };

    /// <summary>源仓 `All` 同序 11 张（审计按此对账）。</summary>
    public static readonly IReadOnlyList<Def> All = new List<Def>
    {
        Terrazzo, Plaster, GreenPaint, Cement, Wood, IronPaint, Water, Grass, Asphalt, WindowGlass, Dirt,
    };

    /// <summary>
    /// 磁盘贴图覆盖。命中则跳过程序化画笔，直接用磁盘贴图。
    /// 尺寸必须等于 <see cref="Size"/>（512），否则回落程序化，避免 Uv1Scale 口径漂移。
    /// 历史：P11-6 曾用 Blender 生成的 GEN_Terrazzo_512.png；2026-12-27 起 T_Terrazzo 换成
    /// ambientCG CC0 的 Terrazzo011（1024 下采样 512 + 按旧 GEN 均值/标准差调平，见 docs/external-assets.md §5）。
    /// </summary>
    private static readonly Dictionary<string, string> FileOverrides = new()
    {
        { "T_Terrazzo", "res://assets/art/surfaces/AC_Terrazzo011_Diffuse.jpg" },
    };

    /// <summary>取证/审计用：某张贴图当前是否走磁盘覆盖，是的返回 res:// 路径。</summary>
    public static bool TryGetOverridePath(string name, out string path)
    {
        if (FileOverrides.TryGetValue(name, out string? found) && !string.IsNullOrEmpty(found))
        {
            path = found;
            return true;
        }
        path = string.Empty;
        return false;
    }

    private static readonly Dictionary<string, ImageTexture> Cache = new();

    /// <summary>生成时的非纯色自证（审计用；纯色占位贴图会被判假）。</summary>
    private static readonly Dictionary<string, bool> NonFlatCache = new();

    /// <summary>是否已生成（审计只查缓存，不触发生成）。</summary>
    public static bool IsGenerated(Def def) => Cache.ContainsKey(def.Name);

    /// <summary>生成物是否为非纯色（抽样逐点比对；未生成返回 false）。</summary>
    public static bool IsNonFlat(Def def) => NonFlatCache.TryGetValue(def.Name, out bool v) && v;

    /// <summary>取纹理（首次生成并缓存；幂等）。</summary>
    public static ImageTexture Get(Def def)
    {
        if (Cache.TryGetValue(def.Name, out ImageTexture? cached))
        {
            return cached;
        }

        if (FileOverrides.TryGetValue(def.Name, out string? filePath)
            && filePath != null
            && TryLoadOverride(filePath, out ImageTexture? fromFile, out bool fromFileNonFlat))
        {
            Cache[def.Name] = fromFile;
            NonFlatCache[def.Name] = fromFileNonFlat;
            return fromFile;
        }

        Color[] px = PaintBuffer(def);
        Color first = px[0];
        bool flat = true;
        for (int i = 0; i < px.Length; i += 4096)
        {
            if (!px[i].IsEqualApprox(first))
            {
                flat = false;
                break;
            }
        }

        NonFlatCache[def.Name] = !flat;
        byte[] bytes = new byte[px.Length * 4];
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            // 画笔沿用 Unity 的“y=0 在底”行序；Image 行序自上而下，写入时翻转
            int row = i / Size;
            int src = (Size - 1 - row) * Size + (i % Size);
            bytes[src * 4 + 0] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.R, 0f, 1f) * 255f);
            bytes[src * 4 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.G, 0f, 1f) * 255f);
            bytes[src * 4 + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.B, 0f, 1f) * 255f);
            bytes[src * 4 + 3] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.A, 0f, 1f) * 255f);
        }

        var image = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, bytes);
        // P9-B2：生成 mipmap，供世界空间草地着色器用 textureLod 取低频大尺度斑块；
        // 同时改善远距离平铺的闪烁。尺寸/像素不变，AUD-401 口径不受影响。
        image.GenerateMipmaps();
        var texture = ImageTexture.CreateFromImage(image);
        Cache[def.Name] = texture;
        return texture;
    }

    /// <summary>
    /// P11-6：从 res:// 读覆盖贴图。文件缺失、尺寸不符、解码失败都返回 false 并回落程序化。
    /// 读入后同样生成 mipmap（与程序化路径一致，避免远处平铺闪烁口径不同）。
    /// </summary>
    private static bool TryLoadOverride(string path, out ImageTexture texture, out bool nonFlat)
    {
        texture = null!;
        nonFlat = false;
        if (!ResourceLoader.Exists(path))
        {
            return false;
        }

        Texture2D? source = GD.Load<Texture2D>(path);
        Image? image = source?.GetImage();
        if (image == null || image.GetWidth() != Size || image.GetHeight() != Size)
        {
            return false;
        }

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Convert(Image.Format.Rgba8);
        image.GenerateMipmaps();

        Color first = image.GetPixel(0, 0);
        bool flat = true;
        for (int i = 0; i < Size * Size; i += 4096)
        {
            if (!image.GetPixel(i % Size, i / Size).IsEqualApprox(first))
            {
                flat = false;
                break;
            }
        }

        nonFlat = !flat;
        texture = ImageTexture.CreateFromImage(image);

        return true;
    }

    /// <summary>纯像素缓冲（可在引擎外单元测试里核对非纯色/尺寸）。</summary>
    public static Color[] PaintBuffer(Def def)
    {
        var px = new Color[Size * Size];
        def.Paint(px, def);
        return px;
    }

    // ──────────────────────────────────────────────
    // 噪声工具（四方连续；与源仓同式）
    // ──────────────────────────────────────────────

    private static uint Hash(int x, int y, uint seed)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + seed * 2246822519u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    private static float Lattice(int x, int y, int period, uint seed)
    {
        x = ((x % period) + period) % period;
        y = ((y % period) + period) % period;
        return Hash(x, y, seed) / (float)uint.MaxValue;
    }

    private static float ValueNoise(float x, float y, int period, uint seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * (3f - 2f * xf);
        float v = yf * yf * (3f - 2f * yf);

        float a = Lattice(xi, yi, period, seed);
        float b = Lattice(xi + 1, yi, period, seed);
        float c = Lattice(xi, yi + 1, period, seed);
        float d = Lattice(xi + 1, yi + 1, period, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    private static float Fbm(float u, float v, int basePeriod, int octaves, uint seed)
    {
        float sum = 0f, amp = 1f, norm = 0f;
        int period = basePeriod;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * ValueNoise(u * period, v * period, period, seed + (uint)o * 7919u);
            norm += amp;
            amp *= 0.5f;
            period *= 2;
        }
        return sum / norm;
    }

    private static void DrawSplat(Color[] px, float cx, float cy, float r, Color col, float strength)
    {
        int ri = Mathf.CeilToInt(r);
        for (int offY = -1; offY <= 1; offY++)
        for (int offX = -1; offX <= 1; offX++)
        {
            float scx = cx + offX * Size;
            float scy = cy + offY * Size;

            for (int py = (int)scy - ri; py <= (int)scy + ri; py++)
            for (int pxx = (int)scx - ri; pxx <= (int)scx + ri; pxx++)
            {
                float dx = pxx - scx, dy = py - scy;
                float d2 = dx * dx + dy * dy;
                if (d2 > r * r)
                    continue;

                int ix = ((pxx % Size) + Size) % Size;
                int iy = ((py % Size) + Size) % Size;
                float t = strength * (1f - Mathf.Sqrt(d2) / r);
                px[iy * Size + ix] = px[iy * Size + ix].Lerp(col, Mathf.Clamp(t, 0f, 1f));
            }
        }
    }

    private static void Clear(Color[] px, Color c)
    {
        for (int i = 0; i < px.Length; i++)
            px[i] = c;
    }

    private static float Next01(Random rng) => (float)rng.NextDouble();

    // ──────────────────────────────────────────────
    // 画法（源仓同名 Paint* 直迁；种子逐字保留）
    // ──────────────────────────────────────────────

    private static void PaintTerrazzo(Color[] px, Def def)
    {
        Clear(px, new Color(0.58f, 0.57f, 0.54f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float n = Fbm(x / (float)Size, y / (float)Size, 4, 4, 11u);
            px[y * Size + x] = new Color(0.58f, 0.57f, 0.54f) * (0.94f + 0.10f * n);
        }

        var rng = new Random(20260922);
        Color[] chips =
        {
            new(0.86f, 0.86f, 0.83f), new(0.42f, 0.42f, 0.44f),
            new(0.72f, 0.66f, 0.56f), new(0.30f, 0.31f, 0.33f),
            new(0.62f, 0.60f, 0.57f),
        };
        for (int i = 0; i < 5200; i++)
        {
            float cx = Next01(rng) * Size;
            float cy = Next01(rng) * Size;
            float r = 1.1f + Next01(rng) * 3.1f;
            Color col = chips[rng.Next(chips.Length)] * (0.9f + Next01(rng) * 0.2f);
            DrawSplat(px, cx, cy, r, col, 0.85f);
        }

        for (int i = 0; i < 9000; i++)
        {
            int cx = rng.Next(Size), cy = rng.Next(Size);
            Color dark = new(0.40f, 0.40f, 0.42f);
            Color light = new(0.80f, 0.80f, 0.78f);
            Color c = rng.Next(2) == 0 ? dark : light;
            px[cy * Size + cx] = px[cy * Size + cx].Lerp(c, 0.5f);
        }
    }

    private static void PaintPlaster(Color[] px, Def def)
    {
        Clear(px, new Color(0.90f, 0.90f, 0.88f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float lo = Fbm(u, v, 5, 3, 23u);
            float hi = Fbm(u, v, 96, 2, 31u);
            float k = 0.94f + 0.07f * lo + 0.03f * hi;
            px[y * Size + x] = new Color(0.90f, 0.90f, 0.88f) * k;
        }

        var rng = new Random(77001);
        for (int i = 0; i < 1400; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 0.8f,
                new Color(0.74f, 0.74f, 0.72f), 0.25f);
    }

    private static void PaintGreenPaint(Color[] px, Def def)
    {
        Clear(px, new Color(0.14f, 0.24f, 0.20f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 6, 3, 41u);
            float roller = 0.015f * Mathf.Sin(v * Mathf.Pi * 2f * 7f + n * 3f);
            Color baseC = new(0.14f, 0.24f, 0.20f);
            px[y * Size + x] = baseC * (0.95f + 0.08f * n) + new Color(roller, roller, roller);
        }

        var rng = new Random(77002);
        for (int i = 0; i < 36; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 6f + Next01(rng) * 14f,
                new Color(0.30f, 0.36f, 0.32f), 0.18f);
    }

    private static void PaintCement(Color[] px, Def def)
    {
        Clear(px, new Color(0.56f, 0.55f, 0.52f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 6, 4, 57u);
            float column = Fbm(u, 0.5f, 24, 2, 71u);
            float streak = Mathf.Clamp((v * 0.65f + 0.35f) * (column - 0.45f) * 1.6f, 0f, 1f);
            Color baseC = new Color(0.56f, 0.55f, 0.52f) * (0.93f + 0.12f * n);
            px[y * Size + x] = baseC.Lerp(baseC * 0.80f, streak * 0.6f);
        }

        var rng = new Random(77003);
        for (int i = 0; i < 7; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 18f + Next01(rng) * 30f,
                rng.Next(2) == 0 ? new Color(0.62f, 0.61f, 0.58f) : new Color(0.46f, 0.46f, 0.45f), 0.22f);
    }

    private static void PaintWood(Color[] px, Def def)
    {
        Clear(px, new Color(0.34f, 0.26f, 0.20f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float warp = Fbm(u, v, 8, 3, 83u);
            float grain = 0.5f + 0.5f * Mathf.Sin((u * 22f + warp * 4.2f) * Mathf.Pi * 2f);
            float fine = Fbm(u, v, 128, 2, 97u);
            float k = 0.86f + 0.22f * grain + 0.05f * fine;
            px[y * Size + x] = new Color(0.34f, 0.26f, 0.20f) * k;
        }

        var rng = new Random(77004);
        for (int i = 0; i < 5; i++)
        {
            float cx = Next01(rng) * Size;
            float cy = Next01(rng) * Size;
            for (int k = -1; k <= 1; k++)
                DrawSplat(px, cx, cy + k * Size, 4f + Next01(rng) * 5f,
                    new Color(0.18f, 0.13f, 0.10f), 0.5f);
        }
    }

    private static void PaintIron(Color[] px, Def def)
    {
        Clear(px, new Color(0.27f, 0.30f, 0.29f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 60, 3, 101u);
            px[y * Size + x] = new Color(0.27f, 0.30f, 0.29f) * (0.95f + 0.09f * n);
        }

        var rng = new Random(77005);
        for (int i = 0; i < 26; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 1.2f + Next01(rng) * 3f,
                new Color(0.10f, 0.10f, 0.11f), 0.75f);
    }

    private static void PaintWater(Color[] px, Def def)
    {
        Color baseC = new(0.050f, 0.110f, 0.170f);
        Clear(px, baseC);

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;

            float lo = Fbm(u, v, 5, 3, 131u);
            float warp = Fbm(u, v, 12, 2, 149u);
            float fine = Fbm(u, v, 96, 2, 167u);

            float rippleA = 0.5f + 0.5f * Mathf.Sin((v * 13f + warp * 2.2f) * Mathf.Pi * 2f);
            float rippleB = 0.5f + 0.5f * Mathf.Sin((u * 7f + v * 11f + warp * 1.5f) * Mathf.Pi * 2f);

            float crest = Mathf.Pow(rippleA, 6f) * 0.55f + Mathf.Pow(rippleB, 8f) * 0.22f;

            Color c = baseC * (0.88f + 0.24f * lo);
            c += new Color(crest * 0.26f, crest * 0.34f, crest * 0.38f);
            c *= 0.97f + 0.06f * fine;
            px[y * Size + x] = c;
        }
    }

    private static void PaintGrass(Color[] px, Def def)
    {
        Clear(px, new Color(0.20f, 0.30f, 0.16f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 5, 4, 91u);
            float r = 0.20f + (n - 0.5f) * 0.14f;
            float g = 0.30f + (n - 0.5f) * 0.16f;
            float b = 0.16f + (n - 0.5f) * 0.08f;
            float dry = Fbm(u, v, 3, 4, 57u);
            if (dry > 0.62f)
            {
                float k = (dry - 0.62f) / 0.38f * 0.45f;
                r += (0.42f - r) * k;
                g += (0.40f - g) * k;
                b += (0.20f - b) * k;
            }

            px[y * Size + x] = new Color(r, g, b);
        }

        var rng = new Random(77003);
        for (int i = 0; i < 120; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 2f + Next01(rng) * 5f,
                new Color(0.13f, 0.22f, 0.11f), 0.35f);
        for (int i = 0; i < 40; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 2f + Next01(rng) * 4f,
                new Color(0.28f, 0.40f, 0.20f), 0.28f);
    }

    private static void PaintAsphalt(Color[] px, Def def)
    {
        // P11-8：去蓝调改暖中性。原版 B 通道 ×1.12 让整条主路在正午偏冷灰，
        // 三栋楼暖化后路面成了画面里唯一的冷色块；这里把明度留在同一档、只挪色相。
        Clear(px, new Color(0.168f, 0.160f, 0.148f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 6, 4, 31u);
            float c = 0.168f + (n - 0.5f) * 0.05f;
            px[y * Size + x] = new Color(c * 1.02f, c * 0.99f, c * 0.92f);
        }

        // P11-8：亮点数量 2600→1400、亮度上限 0.38→0.265、融合 0.5→0.4。
        // 原版这些小 splat 在夜间被路灯一照就是“路面细密高光噪点”，与走廊雪花点同源。
        var rng = new Random(77004);
        for (int i = 0; i < 1400; i++)
        {
            float s = 0.5f + Next01(rng) * 1.2f;
            float shade = 0.165f + Next01(rng) * 0.10f;
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, s,
                new Color(shade, shade, shade * 0.98f), 0.4f);
        }

        for (int i = 0; i < 5; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 14f + Next01(rng) * 18f,
                new Color(0.24f, 0.235f, 0.225f), 0.35f);
    }

    private static void PaintWindowGlass(Color[] px, Def def)
    {
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float gBase = Mathf.Lerp(0.045f, 0.155f, v);
            float r = gBase * 0.72f, b = gBase * 1.55f;
            float fine = Fbm(u, v, 96, 2, 211u);
            float warp = Fbm(u, v, 8, 2, 233u);
            float streak = 0.5f + 0.5f * Mathf.Sin((u * 3f + v * 5f) * Mathf.Pi * 2f + warp * 4f);
            float k = 0.92f + 0.10f * fine + 0.05f * Mathf.Pow(streak, 5f);
            px[y * Size + x] = new Color(r * k, gBase * k, b * k);
        }
    }

    private static void PaintDirt(Color[] px, Def def)
    {
        Clear(px, new Color(0.32f, 0.29f, 0.24f));

        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size, v = y / (float)Size;
            float n = Fbm(u, v, 5, 4, 413u);
            float shade = (n - 0.5f) * 0.10f;
            float r = 0.32f + shade, g = 0.29f + shade, b = 0.24f + shade * 0.7f;
            float pebble = Fbm(u * 3f, v * 3f, 3, 5, 414u);
            if (pebble > 0.66f)
            {
                float k = (pebble - 0.66f) / 0.34f * 0.5f;
                r += (0.52f - r) * k;
                g += (0.49f - g) * k;
                b += (0.43f - b) * k;
            }

            float dry = Fbm(u, v, 3, 4, 415u);
            if (dry > 0.64f)
            {
                float k = (dry - 0.64f) / 0.36f * 0.35f;
                r += (0.30f - r) * k;
                g += (0.28f - g) * k;
                b += (0.16f - b) * k;
            }

            px[y * Size + x] = new Color(r, g, b);
        }

        var rng = new Random(77004);
        for (int i = 0; i < 90; i++)
            DrawSplat(px, Next01(rng) * Size, Next01(rng) * Size, 1.5f + Next01(rng) * 4f,
                new Color(0.50f, 0.47f, 0.41f), 0.35f);
    }
}
