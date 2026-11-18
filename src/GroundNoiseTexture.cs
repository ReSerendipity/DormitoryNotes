using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// P9-B2 运行时大尺度噪声图（128²，零外部资产）：R=低频斑块、G=中频、
/// B=较细纹路。周期可平铺，供草地/主路着色器用一次纹理采样替代逐像素
/// ALU 噪声（实拍证明 2 层 ALU 噪声在 1080p 下要吃掉约 12 fps）。
/// 该图独立于 SurfaceTextures 的 11 张表面贴图，不改变 AUD-401 口径。
/// </summary>
public static class GroundNoiseTexture
{
    private const int Size = 128;
    private static ImageTexture? _cached;

    public static ImageTexture Get()
    {
        if (_cached != null)
        {
            return _cached;
        }

        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float u = x / (float)Size;
            float v = y / (float)Size;
            px[y * Size + x] = new Color(
                Fbm(u, v, 4, 3, 17u),
                Fbm(u, v, 8, 2, 53u),
                Fbm(u, v, 16, 1, 91u),
                1f);
        }

        byte[] bytes = new byte[px.Length * 4];
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            bytes[i * 4 + 0] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.R, 0f, 1f) * 255f);
            bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.G, 0f, 1f) * 255f);
            bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.B, 0f, 1f) * 255f);
            bytes[i * 4 + 3] = 255;
        }

        var image = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, bytes);
        image.GenerateMipmaps();
        _cached = ImageTexture.CreateFromImage(image);
        return _cached;
    }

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
}
