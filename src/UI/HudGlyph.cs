using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 参考图 HUD 的线性图标：背包 / 任务 / 地图 / 设置 / 跑 / 蹲 / 体力。
    /// 全部用 Control._Draw 画，不引入图片资产，保证桌面与移动端同源。
    /// </summary>
    public enum HudGlyphKind
    {
        Backpack, Quest, Map, Settings, Run, Crouch, Stamina,
    }

    public partial class HudGlyph : Control
    {
        public HudGlyphKind Kind { get; set; }
        public Color Tint { get; set; } = new(0.93f, 0.94f, 0.94f, 0.92f);

        public HudGlyph()
        {
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float w = Size.X, h = Size.Y;
            if (w <= 0f || h <= 0f) return;
            float u = Mathf.Min(w, h);
            Vector2 c = new(w * 0.5f, h * 0.5f);
            Color col = Tint;
            float line = Mathf.Max(1.2f, u * 0.055f);

            switch (Kind)
            {
                case HudGlyphKind.Backpack:
                    DrawRect(new Rect2(w * 0.25f, h * 0.28f, w * 0.50f, h * 0.58f), col, false, line);
                    DrawRect(new Rect2(w * 0.32f, h * 0.20f, w * 0.36f, h * 0.12f), col, false, line);
                    DrawRect(new Rect2(w * 0.37f, h * 0.55f, w * 0.26f, h * 0.20f), col, false, line);
                    DrawLine(new Vector2(w * 0.28f, h * 0.32f), new Vector2(w * 0.17f, h * 0.52f), col, line, true);
                    DrawLine(new Vector2(w * 0.72f, h * 0.32f), new Vector2(w * 0.83f, h * 0.52f), col, line, true);
                    break;

                case HudGlyphKind.Quest:
                    DrawRect(new Rect2(w * 0.27f, h * 0.14f, w * 0.46f, h * 0.72f), col, false, line);
                    DrawLine(new Vector2(w * 0.33f, h * 0.31f), new Vector2(w * 0.67f, h * 0.31f), col, line * 0.72f, true);
                    DrawLine(new Vector2(w * 0.33f, h * 0.44f), new Vector2(w * 0.67f, h * 0.44f), col, line * 0.72f, true);
                    DrawLine(new Vector2(w * 0.33f, h * 0.57f), new Vector2(w * 0.57f, h * 0.57f), col, line * 0.72f, true);
                    break;

                case HudGlyphKind.Map:
                    DrawPolyline(new[]
                    {
                        new Vector2(w * 0.18f, h * 0.28f),
                        new Vector2(w * 0.40f, h * 0.20f),
                        new Vector2(w * 0.60f, h * 0.29f),
                        new Vector2(w * 0.82f, h * 0.21f),
                        new Vector2(w * 0.82f, h * 0.78f),
                        new Vector2(w * 0.60f, h * 0.86f),
                        new Vector2(w * 0.40f, h * 0.77f),
                        new Vector2(w * 0.18f, h * 0.85f),
                        new Vector2(w * 0.18f, h * 0.28f),
                    }, col, line, true);
                    DrawLine(new Vector2(w * 0.40f, h * 0.20f), new Vector2(w * 0.40f, h * 0.77f), col, line * 0.5f, true);
                    DrawLine(new Vector2(w * 0.60f, h * 0.29f), new Vector2(w * 0.60f, h * 0.86f), col, line * 0.5f, true);
                    break;

                case HudGlyphKind.Settings:
                    DrawArc(c, u * 0.22f, 0f, Mathf.Tau, 24, col, line, true);
                    DrawArc(c, u * 0.09f, 0f, Mathf.Tau, 20, col, line * 0.8f, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.Tau / 8f;
                        Vector2 p0 = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * u * 0.23f;
                        Vector2 p1 = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * u * 0.34f;
                        DrawLine(p0, p1, col, line * 0.95f, true);
                    }
                    break;

                case HudGlyphKind.Run:
                    DrawCircle(new Vector2(w * 0.57f, h * 0.17f), u * 0.09f, col);
                    DrawLine(new Vector2(w * 0.53f, h * 0.26f), new Vector2(w * 0.43f, h * 0.53f), col, line, true);
                    DrawLine(new Vector2(w * 0.49f, h * 0.36f), new Vector2(w * 0.70f, h * 0.42f), col, line, true);
                    DrawLine(new Vector2(w * 0.49f, h * 0.36f), new Vector2(w * 0.31f, h * 0.47f), col, line, true);
                    DrawLine(new Vector2(w * 0.43f, h * 0.53f), new Vector2(w * 0.63f, h * 0.72f), col, line, true);
                    DrawLine(new Vector2(w * 0.63f, h * 0.72f), new Vector2(w * 0.72f, h * 0.91f), col, line, true);
                    DrawLine(new Vector2(w * 0.43f, h * 0.53f), new Vector2(w * 0.27f, h * 0.70f), col, line, true);
                    DrawLine(new Vector2(w * 0.27f, h * 0.70f), new Vector2(w * 0.16f, h * 0.90f), col, line, true);
                    break;

                case HudGlyphKind.Crouch:
                    DrawCircle(new Vector2(w * 0.46f, h * 0.23f), u * 0.09f, col);
                    DrawLine(new Vector2(w * 0.46f, h * 0.32f), new Vector2(w * 0.38f, h * 0.55f), col, line, true);
                    DrawLine(new Vector2(w * 0.42f, h * 0.40f), new Vector2(w * 0.61f, h * 0.49f), col, line, true);
                    DrawLine(new Vector2(w * 0.38f, h * 0.55f), new Vector2(w * 0.58f, h * 0.64f), col, line, true);
                    DrawLine(new Vector2(w * 0.58f, h * 0.64f), new Vector2(w * 0.73f, h * 0.82f), col, line, true);
                    DrawLine(new Vector2(w * 0.38f, h * 0.55f), new Vector2(w * 0.27f, h * 0.70f), col, line, true);
                    DrawLine(new Vector2(w * 0.27f, h * 0.70f), new Vector2(w * 0.18f, h * 0.83f), col, line, true);
                    break;

                case HudGlyphKind.Stamina:
                    DrawPolyline(new[]
                    {
                        new Vector2(w * 0.56f, h * 0.08f),
                        new Vector2(w * 0.30f, h * 0.48f),
                        new Vector2(w * 0.50f, h * 0.48f),
                        new Vector2(w * 0.43f, h * 0.92f),
                        new Vector2(w * 0.72f, h * 0.42f),
                        new Vector2(w * 0.52f, h * 0.42f),
                        new Vector2(w * 0.56f, h * 0.08f),
                    }, col, line, true);
                    break;
            }
        }
    }
}
