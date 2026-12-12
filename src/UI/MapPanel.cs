using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 校园地图（M 键）。示意图：教学楼 / 宿舍 / 食堂 / 图书馆 / 操场 / 湖 / 校门，
    /// 黄点是玩家当前位置。不是导航数据，只解决“不知道自己在哪、各楼在哪”的问题。
    /// </summary>
    public partial class MapPanel : InfoOverlayPanel
    {
        public static MapPanel? Instance { get; private set; }

        private CampusMapView? _view;

        public override void _Ready()
        {
            Instance = this;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Build(CanvasLayer panels)
        {
            BuildShell(panels, "MapPanel", "校园地图", new Vector2(1200f, 780f));
            HintLabel!.Text = "M 关闭 · 示意图，方位以左上罗盘为准";

            _view = new CampusMapView
            {
                Name = "CampusMapView",
                Position = new Vector2(38f, 86f),
                Size = new Vector2(1124f, 570f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            PanelRoot!.AddChild(_view);
        }

        public override void Open(bool resumeOnClose = true)
        {
            base.Open(resumeOnClose);
            _view?.QueueRedraw();
        }
    }

    /// <summary>只画图的 Control；世界坐标 x∈[-60,60]、z∈[-135,45] 线性映射到画布。</summary>
    public partial class CampusMapView : Control
    {
        private static readonly Color Bg = new(0.075f, 0.09f, 0.115f);
        private static readonly Color Border = new(0.55f, 0.60f, 0.66f, 0.55f);
        private static readonly Color RoadColor = new(0.30f, 0.32f, 0.35f);
        private static readonly Color Grass = new(0.16f, 0.24f, 0.17f);
        private static readonly Color BlockColor = new(0.62f, 0.66f, 0.72f);
        private static readonly Color DormColor = new(0.72f, 0.58f, 0.52f);
        private static readonly Color AccentColor = new(0.95f, 0.72f, 0.32f);

        private Font? _font;

        private const float WorldMinX = -60f;
        private const float WorldMaxX = 60f;
        private const float WorldMinZ = -135f;
        private const float WorldMaxZ = 45f;

        public override void _Draw()
        {
            _font ??= HudTheme.CreateUiFont();

            Rect2 frame = new(Vector2.Zero, Size);
            DrawRect(frame, Bg, true);
            DrawRect(frame, Border, false, 2f);

            // 草地底 + 主路
            Rect2 field = InsetRect(frame, 18f);
            DrawRect(field, Grass, true);

            Vector2 roadA = ToMap(-3f, -87f);
            Vector2 roadB = ToMap(3f, 7f);
            DrawRect(new Rect2(roadA.X, roadA.Y, roadB.X - roadA.X, roadB.Y - roadA.Y), RoadColor, true);

            // 操场：红色跑道包围绿色球场，位置与 TrackCenter(-36,-28) 对齐。
            DrawArea(-48f, -42f, 24f, 28f, new Color(0.55f, 0.22f, 0.22f), "");
            DrawArea(-45f, -38f, 18f, 20f, new Color(0.20f, 0.35f, 0.22f), "");

            // 湖
            Vector2 lake = ToMap(0f, -102f);
            float lakeR = Mathf.Min(Mathf.Abs(ToMap(14f, -102f).X - lake.X), Mathf.Abs(ToMap(0f, -88f).Y - lake.Y));
            DrawCircle(lake, lakeR, new Color(0.15f, 0.30f, 0.42f));
            DrawArc(lake, lakeR, 0f, Mathf.Tau, 48, new Color(0.45f, 0.62f, 0.72f, 0.8f), 2f);
            DrawLabel(lake + new Vector2(0f, 5f), "未名湖", 14, new Color(0.80f, 0.88f, 0.94f));

            // 建筑（按当前校园真实世界坐标；z 越小越靠北，图上越靠上）
            DrawArea(-26f, -72f, 24f, 20f, BlockColor, "教学楼");
            DrawArea(8f, -89f, 16f, 12f, DormColor, "宿舍楼");
            DrawArea(-57f, -60f, 13f, 12f, new Color(0.55f, 0.64f, 0.72f), "图书馆");
            DrawArea(11f, -50f, 14f, 10f, new Color(0.66f, 0.60f, 0.50f), "食堂");
            DrawArea(-9f, 36f, 18f, 5f, new Color(0.70f, 0.70f, 0.68f), "");
            // 校门贴地图下缘：标签单独上移，避免压到内框边线。
            DrawLabel(ToMap(0f, 38.5f) + new Vector2(0f, -12f), "校门", 13,
                new Color(0.92f, 0.92f, 0.90f));
            DrawLabel(ToMap(-36f, -28f), "操场", 13, new Color(0.95f, 0.88f, 0.86f));
            DrawArea(-44f, -72f, 12f, 8f, new Color(0.38f, 0.38f, 0.40f), "停车场");

            // 玩家
            if (SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? player) && player != null)
            {
                Vector3 p = player.GlobalPosition;
                Vector2 dot = ToMap(p.X, p.Z);
                DrawCircle(dot, 7f, new Color(0f, 0f, 0f, 0.55f));
                DrawCircle(dot, 5.5f, AccentColor);
                DrawArc(dot, 11f, 0f, Mathf.Tau, 32, new Color(1f, 0.9f, 0.6f, 0.8f), 1.5f);
                DrawLabel(dot + new Vector2(0f, -16f), "你在这里", 13, AccentColor);
            }

            DrawLabel(new Vector2(180f, 26f), "上北 · 下南 · 左西 · 右东", 12,
                new Color(0.75f, 0.78f, 0.82f, 0.75f));
        }

        private void DrawArea(float x, float z, float w, float d, Color color, string label)
        {
            Vector2 a = ToMap(x, z);
            Vector2 b = ToMap(x + w, z + d);
            Rect2 rect = new(a, b - a);
            DrawRect(rect, color, true);
            DrawRect(rect, new Color(0.05f, 0.06f, 0.08f, 0.65f), false, 1.5f);
            if (!string.IsNullOrEmpty(label))
                DrawLabel(rect.GetCenter() + new Vector2(0f, 5f), label, 14,
                    new Color(0.08f, 0.08f, 0.10f));
        }

        private void DrawLabel(Vector2 center, string text, int size, Color color)
        {
            if (_font == null)
                return;
            DrawString(_font, center - new Vector2(120f, 0f), text,
                HorizontalAlignment.Center, 240f, size, color);
        }

        private Vector2 ToMap(float x, float z)
        {
            const float pad = 18f;
            float w = Size.X - pad * 2f;
            float h = Size.Y - pad * 2f;
            return new Vector2(
                pad + Mathf.Clamp((x - WorldMinX) / (WorldMaxX - WorldMinX), 0f, 1f) * w,
                pad + Mathf.Clamp((z - WorldMinZ) / (WorldMaxZ - WorldMinZ), 0f, 1f) * h);
        }

        private static Rect2 InsetRect(Rect2 r, float pad) =>
            new(r.Position + new Vector2(pad, pad), r.Size - new Vector2(pad * 2f, pad * 2f));
    }
}
