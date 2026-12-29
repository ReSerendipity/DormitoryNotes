using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 参考图左上罗盘：半透明圆环 + 15°刻度（每 6 格一根 90° 长刻）+ 当前朝向指针 + 极简校园剪影
    /// + 当前任务目标方位刻度（2026-12-29 导航审查：目标 >50m 时距离行隐藏，罗盘仍常驻指向）。
    /// 只读玩家节点朝向与任务进度事件，不参与移动/存档；无玩家时保持正北。
    /// 指针/方位向量走 Core.NavigationRules（纯逻辑直测），不要在这里重写符号。
    /// </summary>
    public partial class HudCompass : Control
    {
        private float _headingDegrees;
        private float _lastDrawnHeading = float.NaN;

        // 目标方位（表盘固定北朝上：0=正北、顺时针）。由 QuestProgressedEvent 驱动；
        // 新任务/清除/完成/假任务开始先熄掉，等下一次进度事件再亮（≤0.25s）。
        private bool _hasTargetBearing;
        private float _targetBearingDegrees;

        /// <summary>自检读数：当前是否显示目标方位刻度。</summary>
        public bool HasTargetBearing => _hasTargetBearing;

        /// <summary>自检读数：目标方位角（0=北，顺时针：东 90°/南 180°/西 270°）。</summary>
        public float TargetBearingDegrees => _targetBearingDegrees;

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

        public override void _EnterTree()
        {
            EventBus.Subscribe<QuestProgressedEvent>(OnQuestProgressed);
            EventBus.Subscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Subscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<QuestProgressedEvent>(OnQuestProgressed);
            EventBus.Unsubscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Unsubscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        private void OnQuestProgressed(QuestProgressedEvent e)
        {
            bool has = e.HasBearing;
            float bearing = has ? e.BearingDegrees : 0f;
            if (_hasTargetBearing == has
                && (!has || Mathf.Abs(Mathf.Wrap(bearing - _targetBearingDegrees, -180f, 180f)) < 0.2f))
            {
                return;
            }

            _hasTargetBearing = has;
            _targetBearingDegrees = bearing;
            QueueRedraw();
        }

        private void OnQuestStarted(QuestStartedEvent e) => ClearTargetBearing();
        private void OnQuestCleared(QuestClearedEvent e) => ClearTargetBearing();
        private void OnQuestCompleted(QuestCompletedEvent e) => ClearTargetBearing();

        private void ClearTargetBearing()
        {
            if (!_hasTargetBearing && _targetBearingDegrees == 0f)
                return;
            _hasTargetBearing = false;
            _targetBearingDegrees = 0f;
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

            // 任务目标方位（2026-12-29）：固定北朝上的暖金菱形落在刻度圈上，
            // 白色指针仍指玩家当前朝向——两者夹角就是目标在本人哪一侧；目标 >50m 时也常驻。
            if (_hasTargetBearing)
            {
                (float bx, float by) = NavigationRules.BearingPointer(_targetBearingDegrees);
                Vector2 mark = c + new Vector2(bx, by) * radius * 0.80f;
                Color markColor = new(0.98f, 0.72f, 0.30f, 0.96f);
                DrawCircle(mark, radius * 0.105f, new Color(0f, 0f, 0f, 0.55f));
                float d = radius * 0.085f;
                Vector2[] diamond =
                {
                    mark + new Vector2(0f, -d), mark + new Vector2(d, 0f),
                    mark + new Vector2(0f, d), mark + new Vector2(-d, 0f),
                };
                DrawColoredPolygon(diamond, markColor);
            }

            // 指针：yaw 0 面向 -Z（场景北），屏幕上北=上；yaw 正角向左 →
            // 屏幕向量 (-sin, -cos)（旧式 +sin 会左右镜像，2026-12-29 修）。
            (float dirX, float dirY) = NavigationRules.CompassPointer(_headingDegrees);
            Vector2 dir = new(dirX, dirY);
            Vector2 side = new(-dir.Y, dir.X);
            Vector2 tip = c + dir * radius * 0.58f;
            Vector2 base0 = c + dir * radius * 0.16f + side * radius * 0.10f;
            Vector2 base1 = c + dir * radius * 0.16f - side * radius * 0.10f;
            DrawColoredPolygon(new[] { tip, base0, base1 }, tipColor);
            DrawCircle(c, radius * 0.045f, dotColor);
        }
    }
}