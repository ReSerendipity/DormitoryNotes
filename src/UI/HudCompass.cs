using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 参考图左上罗盘：半透明圆环 + 30°刻度 + 当前朝向指针 + 极简校园剪影。
    /// 只读玩家节点朝向，不参与移动/存档；无玩家时保持正北。
    /// </summary>
    public partial class HudCompass : Control
    {
        private float _headingDegrees;
        private float _lastDrawnHeading = float.NaN;

        public HudCompass()
        {
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetProcess(true);
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            Node? player = GetTree().GetFirstNodeInGroup("Player");
            if (player is Node3D node3D)
            {
                _headingDegrees = node3D.RotationDegrees.Y;
            }

            if (!float.IsNaN(_lastDrawnHeading)
                && Mathf.Abs(Mathf.Wrap(_headingDegrees - _lastDrawnHeading, -180f, 180f)) < 0.15f)
            {
                return;
            }

            _lastDrawnHeading = _headingDegrees;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float u = Mathf.Min(Size.X, Size.Y);
            if (u <= 0f) return;
            Vector2 c = Size * 0.5f;
            float radius = u * 0.45f;
            // P1-2：罗盘配色收进 HudTheme token（冷灰边 PanelBorder / 暖橙指针 AccentText / 主线 TextColor），
// 与任务卡、玻璃窗同一色系（原自行取色 0.84/0.88/0.90 与 0.96/0.72/0.34）。
            Color ring = new(HudTheme.PanelBorder.R, HudTheme.PanelBorder.G, HudTheme.PanelBorder.B, 0.64f);
            Color faint = new(HudTheme.PanelBorder.R, HudTheme.PanelBorder.G, HudTheme.PanelBorder.B, 0.24f);
            Color warm = new(HudTheme.AccentText.R, HudTheme.AccentText.G, HudTheme.AccentText.B, 0.92f);
            Color tipColor = new(HudTheme.TextColor.R, HudTheme.TextColor.G, HudTheme.TextColor.B, 0.94f);
            Color dotColor = new(HudTheme.TextColor.R, HudTheme.TextColor.G, HudTheme.TextColor.B, 0.92f);

            // 罗盘内部：远处教学楼剪影 + 回校路线，给圆盘一点“地图感”。
            DrawRect(new Rect2(c.X - radius * 0.38f, c.Y + radius * 0.12f,
                radius * 0.30f, radius * 0.22f), faint, true);
            DrawRect(new Rect2(c.X - radius * 0.04f, c.Y + radius * 0.04f,
                radius * 0.34f, radius * 0.30f), faint, true);
            DrawRect(new Rect2(c.X + radius * 0.18f, c.Y + radius * 0.20f,
                radius * 0.20f, radius * 0.14f), faint, true);
            DrawLine(new Vector2(c.X, c.Y + radius * 0.54f),
                new Vector2(c.X + radius * 0.04f, c.Y + radius * 0.18f), warm, 1.5f, true);
            DrawCircle(new Vector2(c.X + radius * 0.04f, c.Y + radius * 0.18f), 3.2f, warm);

            DrawArc(c, radius, 0f, Mathf.Tau, 64, ring, 1.6f, true);
            DrawArc(c, radius * 0.86f, 0f, Mathf.Tau, 48,
                new Color(HudTheme.PanelBorder.R, HudTheme.PanelBorder.G, HudTheme.PanelBorder.B, 0.18f), 1f, true);

            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.Tau / 24f - Mathf.Pi * 0.5f;
                float inner = i % 6 == 0 ? radius * 0.74f : radius * 0.82f;
                float outer = radius * 0.92f;
                Vector2 p0 = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * inner;
                Vector2 p1 = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * outer;
                DrawLine(p0, p1, i % 6 == 0 ? ring : faint, i % 6 == 0 ? 1.6f : 1f, true);
            }

            // 指针：yaw 0 面向 -Z（场景北），屏幕上北=上。
            float heading = Mathf.DegToRad(_headingDegrees);
            Vector2 dir = new(Mathf.Sin(heading), -Mathf.Cos(heading));
            Vector2 side = new(-dir.Y, dir.X);
            Vector2 tip = c + dir * radius * 0.58f;
            Vector2 base0 = c + dir * radius * 0.16f + side * radius * 0.10f;
            Vector2 base1 = c + dir * radius * 0.16f - side * radius * 0.10f;
            DrawColoredPolygon(new[] { tip, base0, base1 }, tipColor);
            DrawCircle(c, radius * 0.045f, dotColor);
        }
    }
}
