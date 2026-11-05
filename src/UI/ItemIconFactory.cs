using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 物品图标程序化生成（D8-a，Unity 侧 Assets/Scripts/Editor/ItemIcons.cs 直迁）。
    /// 64×64 透明底、像素级矩形/椭圆/线段拼出剪影；纯代码、零资源、零下载。
    /// 与源仓差异：Unity 写 PNG 到 Assets/Art/Icons 并走 TextureImporter；Godot 无编辑器
    /// 导入链路，改为运行期把像素缓冲直接转 ImageTexture 挂到 ItemData.Icon（不落盘、
    /// 不进 res://）。幂等：每个 itemId 一张缓存纹理；未知 id 返回 null 由面板首字回退。
    /// </summary>
    public static class ItemIconFactory
    {
        public const int Size = 64;

        private delegate void Painter(Color[] px);

        private static readonly Dictionary<string, Painter> Painters = new()
        {
            { "battery", PaintBattery },
            { "notebook", PaintNotebook },
            { "childhood_photo", PaintPhoto },
            { "family_letter", PaintLetter },
            { "old_ticket", PaintTicket },
            { "cloth_armulet", PaintArmulet },
            { "canteen_breakfast", PaintBreakfast },
            { "lunch_box", PaintLunchBox },
            { "seat_tag", PaintSeatTag },
            { "homework_sheet", PaintHomework },
            // M5·T5b 新跑腿物资（只交付、不使用）
            { "mail_parcel", PaintMailParcel },
            { "duty_roster", PaintDutyRoster },
        };

        private static readonly Dictionary<string, ImageTexture> Cache = new();

        /// <summary>该稳定 id 是否有程序化画笔（源仓 Painters 同一份 id 集）。</summary>
        public static bool HasPainter(string itemId) => Painters.ContainsKey(itemId);

        /// <summary>画笔集合的 id 快照（测试/审计对账用，顺序稳定）。</summary>
        public static IReadOnlyCollection<string> PaintedIds => Painters.Keys;

        /// <summary>生成 64×64 像素缓冲（RGBA，行序自上而下与 Godot Image 一致）。
        /// 纯内存运算，可在引擎外 xUnit 宿主调用。</summary>
        public static Color[] PaintBuffer(string itemId)
        {
            var px = new Color[Size * Size];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color(0f, 0f, 0f, 0f); // 全透明底
            if (Painters.TryGetValue(itemId, out Painter? painter))
                painter(px);
            return px;
        }

        /// <summary>取该物品的图标纹理（缓存）；无画笔返回 null。</summary>
        public static ImageTexture? Get(string itemId)
        {
            if (Cache.TryGetValue(itemId, out ImageTexture? cached))
                return cached;
            if (!Painters.ContainsKey(itemId))
                return null;

            Color[] px = PaintBuffer(itemId);
            byte[] bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                bytes[i * 4 + 0] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.R, 0f, 1f) * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.G, 0f, 1f) * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.B, 0f, 1f) * 255f);
                bytes[i * 4 + 3] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.A, 0f, 1f) * 255f);
            }

            var image = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, bytes);
            var texture = ImageTexture.CreateFromImage(image);
            Cache[itemId] = texture;
            return texture;
        }

        /// <summary>给内容库里尚未挂图标的物品挂上程序化图标；返回本次新挂数量。
        /// 已挂图标的物品跳过（幂等，尊重外部挂图）。</summary>
        public static int Apply(ContentLibrary library)
        {
            int applied = 0;
            foreach (ItemData item in library.ItemCatalog.Items)
            {
                if (item == null || item.Icon != null || !HasPainter(item.ItemId))
                    continue;
                item.Icon = Get(item.ItemId);
                if (item.Icon != null)
                    applied++;
            }
            return applied;
        }

        // ──────────────────────────────────────────────
        // 画笔（像素级，坐标沿用 Unity 的 y 向上；Put 统一翻转成 Godot Image
        // 的自上而下行序，故 PaintBuffer 输出可直接按行喂 Image.CreateFromData）
        // ──────────────────────────────────────────────

        private static void Put(Color[] px, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size)
                return;
            px[(Size - 1 - y) * Size + x] = c;
        }

        private static void Rect(Color[] px, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    Put(px, x, y, c);
        }

        private static void Oval(Color[] px, float cx, float cy, float rx, float ry, Color c,
            bool filled = true, int ringThickness = 3)
        {
            for (int y = Mathf.Max(0, Mathf.FloorToInt(cy - ry) - 1); y <= Mathf.Min(Size - 1, Mathf.CeilToInt(cy + ry) + 1); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(cx - rx) - 1); x <= Mathf.Min(Size - 1, Mathf.CeilToInt(cx + rx) + 1); x++)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                float d = dx * dx + dy * dy;
                if (filled)
                {
                    if (d <= 1f)
                        Put(px, x, y, c);
                }
                else if (d <= 1f && d >= 1f - ringThickness * 0.06f)
                {
                    Put(px, x, y, c);
                }
            }
        }

        private static void Line(Color[] px, int x0, int y0, int x1, int y1, Color c, int thickness = 3)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps == 0)
                steps = 1;
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + (x1 - x0) * i / steps;
                int y = y0 + (y1 - y0) * i / steps;
                Rect(px, x - thickness / 2, y - thickness / 2, thickness, thickness, c);
            }
        }

        // ──────────────────────────────────────────────
        // 十二枚剪影（逐笔与 Unity ItemIcons 同值）
        // ──────────────────────────────────────────────

        private static readonly Color Steel = new(0.55f, 0.57f, 0.60f, 1f);

        private static void PaintBattery(Color[] px)
        {
            Rect(px, 20, 10, 24, 40, new Color(0.24f, 0.42f, 0.32f, 1f));      // 机身
            Rect(px, 20, 10, 24, 6, new Color(0.18f, 0.32f, 0.25f, 1f));       // 底段阴影
            Rect(px, 26, 50, 12, 5, Steel);                                     // 正极帽
            Rect(px, 24, 28, 16, 4, Colors.White.With(0.92f));                   // ＋
            Rect(px, 30, 22, 4, 16, Colors.White.With(0.92f));
            Line(px, 22, 48, 26, 44, Colors.White.With(0.35f), 2);               // 高光一笔
        }

        private static void PaintNotebook(Color[] px)
        {
            Rect(px, 14, 8, 36, 48, new Color(0.22f, 0.30f, 0.40f, 1f));       // 封面
            Rect(px, 14, 8, 7, 48, new Color(0.14f, 0.19f, 0.27f, 1f));        // 书脊
            Rect(px, 26, 44, 20, 4, new Color(0.85f, 0.82f, 0.74f, 1f));       // 书签条
            Rect(px, 26, 16, 22, 3, Colors.White.With(0.25f));                  // 封面压线
            Rect(px, 49, 9, 2, 46, Colors.White.With(0.18f));                   // 页缘
        }

        private static void PaintPhoto(Color[] px)
        {
            Rect(px, 10, 12, 44, 42, new Color(0.92f, 0.90f, 0.86f, 1f));      // 相纸白框
            Rect(px, 14, 16, 36, 30, new Color(0.62f, 0.70f, 0.74f, 1f));      // 天空
            Oval(px, 42, 38, 4f, 4f, new Color(0.95f, 0.86f, 0.60f, 1f));      // 太阳
            for (int r = 0; r < 12; r++)                                        // 远山（递增横条堆三角）
                Rect(px, 16 + (12 - r), 16 + r, r * 2 + 8, 1, new Color(0.34f, 0.44f, 0.40f, 1f));
            Rect(px, 14, 16, 36, 4, new Color(0.30f, 0.38f, 0.36f, 1f));       // 地面
        }

        private static void PaintLetter(Color[] px)
        {
            Rect(px, 8, 16, 48, 32, new Color(0.88f, 0.86f, 0.80f, 1f));       // 信封
            Line(px, 8, 48, 32, 28, new Color(0.55f, 0.58f, 0.62f, 1f), 3);    // 盖 V 左笔
            Line(px, 56, 48, 32, 28, new Color(0.55f, 0.58f, 0.62f, 1f), 3);   // 盖 V 右笔
            Rect(px, 8, 16, 48, 3, new Color(0.70f, 0.68f, 0.62f, 1f));        // 底缘阴影
            Oval(px, 46, 22, 5f, 5f, new Color(0.55f, 0.18f, 0.15f, 1f));      // 火漆点
        }

        private static void PaintTicket(Color[] px)
        {
            Rect(px, 6, 22, 52, 22, new Color(0.52f, 0.17f, 0.14f, 1f));       // 票身
            Oval(px, 6, 33, 4f, 4f, new Color(0f, 0f, 0f, 0f));                // 左撕口
            Oval(px, 58, 33, 4f, 4f, new Color(0f, 0f, 0f, 0f));               // 右撕口
            for (int y = 24; y < 42; y += 3)                                    // 骑缝虚线
                Rect(px, 40, y, 2, 2, Colors.White.With(0.55f));
            Rect(px, 12, 28, 22, 3, Colors.White.With(0.30f));                  // 字迹条
            Rect(px, 12, 34, 16, 3, Colors.White.With(0.22f));
        }

        private static void PaintArmulet(Color[] px)
        {
            // 布袋符：上小下大两块三角堆 + 金束带 + 穗
            for (int r = 0; r < 14; r++)
                Rect(px, 32 - r, 34 + r, r * 2 + 1, 1, new Color(0.48f, 0.15f, 0.13f, 1f));
            for (int r = 0; r < 16; r++)
                Rect(px, 16 + r, 18 + (15 - r), 31 - r * 2, 1, new Color(0.48f, 0.15f, 0.13f, 1f));
            Rect(px, 18, 32, 28, 4, new Color(0.78f, 0.66f, 0.32f, 1f));       // 金带
            Rect(px, 30, 8, 4, 10, new Color(0.78f, 0.66f, 0.32f, 1f));        // 穗
            Oval(px, 32, 46, 3f, 3f, new Color(0.78f, 0.66f, 0.32f, 1f));      // 符眼
        }

        private static void PaintBreakfast(Color[] px)
        {
            Oval(px, 32, 22, 24f, 9f, new Color(0.33f, 0.35f, 0.38f, 1f));     // 餐盘
            Oval(px, 32, 24, 20f, 6f, new Color(0.42f, 0.44f, 0.47f, 1f));
            Oval(px, 24, 34, 9f, 8f, new Color(0.90f, 0.87f, 0.78f, 1f));       // 馒头
            Oval(px, 22, 37, 3f, 2f, Colors.White.With(0.5f));
            Rect(px, 38, 28, 14, 10, new Color(0.66f, 0.68f, 0.72f, 1f));       // 稀饭碗
            Rect(px, 39, 36, 12, 2, new Color(0.85f, 0.83f, 0.76f, 1f));        // 粥面
            Line(px, 46, 40, 54, 56, Steel, 2);                                  // 筷子
            Line(px, 50, 40, 58, 56, Steel, 2);
        }

        // ── D1 日常帮助物品三枚 ──

        private static void PaintLunchBox(Color[] px)
        {
            Rect(px, 12, 14, 40, 26, new Color(0.62f, 0.44f, 0.28f, 1f));       // 保温桶身
            Rect(px, 12, 14, 40, 5, new Color(0.50f, 0.35f, 0.22f, 1f));        // 底段阴影
            Rect(px, 10, 40, 44, 6, Steel);                                      // 桶盖
            Rect(px, 28, 46, 8, 5, Steel);                                       // 盖钮
            Line(px, 16, 36, 24, 30, Colors.White.With(0.30f), 2);                // 提梁一笔
            Rect(px, 16, 24, 18, 3, Colors.White.With(0.20f));                    // 桶身标签条
        }

        private static void PaintSeatTag(Color[] px)
        {
            Rect(px, 16, 10, 32, 44, new Color(0.90f, 0.88f, 0.82f, 1f));       // 竖纸条
            Rect(px, 16, 10, 32, 4, new Color(0.74f, 0.72f, 0.66f, 1f));        // 底缘阴影
            Rect(px, 21, 40, 22, 3, new Color(0.35f, 0.40f, 0.52f, 1f));        // 「此座」两横
            Rect(px, 21, 32, 16, 3, new Color(0.35f, 0.40f, 0.52f, 1f));
            Rect(px, 21, 24, 22, 3, new Color(0.35f, 0.40f, 0.52f, 1f));        // 「有主」
            Rect(px, 27, 16, 3, 6, new Color(0.35f, 0.40f, 0.52f, 1f));         // 末笔
            Line(px, 42, 54, 46, 50, new Color(0.55f, 0.18f, 0.15f, 1f), 3);    // 边角红印
        }

        // M5·T5b：传达室包裹——牛皮纸方包 + 麻绳十字 + 右下一角回执单
        private static void PaintMailParcel(Color[] px)
        {
            Rect(px, 10, 12, 40, 38, new Color(0.72f, 0.60f, 0.44f, 1f));       // 牛皮纸包体
            Rect(px, 10, 12, 40, 4, new Color(0.58f, 0.48f, 0.34f, 1f));        // 底缘阴影
            Rect(px, 28, 12, 4, 38, new Color(0.86f, 0.82f, 0.72f, 1f));        // 麻绳竖
            Rect(px, 10, 29, 40, 4, new Color(0.86f, 0.82f, 0.72f, 1f));        // 麻绳横
            Rect(px, 36, 36, 12, 10, new Color(0.94f, 0.92f, 0.86f, 1f));       // 回执单
            Rect(px, 38, 41, 8, 2, new Color(0.35f, 0.40f, 0.52f, 1f));         // 单据两笔
            Rect(px, 38, 38, 6, 2, new Color(0.35f, 0.40f, 0.52f, 1f));
        }

        // M5·T5b：值日表——一沓白纸 + 红表头 + 表格线
        private static void PaintDutyRoster(Color[] px)
        {
            Rect(px, 12, 10, 40, 46, new Color(0.80f, 0.79f, 0.76f, 1f));       // 后页错位
            Rect(px, 14, 12, 38, 44, new Color(0.94f, 0.93f, 0.90f, 1f));       // 前页
            Rect(px, 14, 50, 38, 5, new Color(0.62f, 0.20f, 0.16f, 1f));        // 红表头
            Rect(px, 18, 42, 30, 2, new Color(0.35f, 0.40f, 0.52f, 1f));        // 格线三横
            Rect(px, 18, 34, 30, 2, new Color(0.35f, 0.40f, 0.52f, 1f));
            Rect(px, 18, 26, 30, 2, new Color(0.35f, 0.40f, 0.52f, 1f));
            Rect(px, 30, 16, 2, 28, new Color(0.45f, 0.50f, 0.60f, 1f));        // 一竖列线
        }

        private static void PaintHomework(Color[] px)
        {
            // 三张错位叠放的作业纸
            Rect(px, 10, 12, 38, 42, new Color(0.80f, 0.79f, 0.76f, 1f));
            Rect(px, 14, 14, 38, 42, new Color(0.88f, 0.87f, 0.84f, 1f));
            Rect(px, 18, 16, 36, 40, Colors.White.With(0.95f));
            for (int y = 46; y >= 26; y -= 6)                                    // 字迹行
                Rect(px, 23, y, 26, 2, new Color(0.35f, 0.40f, 0.50f, 1f));
            Rect(px, 23, 20, 12, 2, new Color(0.35f, 0.40f, 0.50f, 1f));        // 最后一题空着
        }

        /// <summary>Unity 的 `Color.With(a)` 语义：只乘 alpha，不改 RGB。</summary>
        private static Color With(this Color c, float a)
        {
            return new Color(c.R, c.G, c.B, c.A * a);
        }
    }
}

