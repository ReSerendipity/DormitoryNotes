using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 校园地图（M 键）。示意图：教学楼（一/二/三号楼）/ 宿舍 / 食堂 / 图书馆 / 操场 /
    /// 湖 / 停车场 / 校门 / 传达室，黄点是玩家当前位置。
    /// 不是导航数据，只解决“不知道自己在哪、各楼在哪”的问题。
    /// 2026-12-29 导航审查：底图地标改为 MapRules 常量（与当前场景真实坐标对齐）、
    /// 画布改等比投影（不再横向拉宽 3 倍）；本类只负责配色与绘制。
    /// 2026-12-29 阶段 6：提示文案区分桌面/移动端（HudCanvasBuilder.MapHintText）；
    /// 画布文字随字号档缩放（IFontScaleAware → 重绘时读 HudTheme.ScaledFontSize）；
    /// 目标/玩家文案改成带底气泡并避让地标文字（MapRules.PlaceMarkerLabelCenter）。
    /// </summary>
    public partial class MapPanel : InfoOverlayPanel, IFontScaleAware
    {
        public static MapPanel? Instance { get; private set; }

        private CampusMapView? _view;
        private DormitoryNotes.Quest.QuestManager? _quest;

        /// <summary>视图节点（自检读数用；生产不依赖）。</summary>
        public CampusMapView? View => _view;

        public override void _Ready()
        {
            Instance = this;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// quest 注入同 QuestLogPanel.Build(panels, quest) 的既有口径（QA-MAPMARKER）。
        /// 传 null 时地图退回「只有玩家黄点」的旧行为，自检/截图夹具不受影响。
        /// </summary>
        public void Build(CanvasLayer panels, DormitoryNotes.Quest.QuestManager? quest = null)
        {
            _quest = quest;
            // 2026-12-29：地图画布改为等比投影（内容区约 508×534px），面板收窄到 780 宽
            // 免两侧大片空绿；高 780 不变，标题/提示/关闭按钮沿用 InfoOverlayPanel 布局。
            BuildShell(panels, "MapPanel", "校园地图", new Vector2(780f, 780f));
            HintLabel!.Text = HudCanvasBuilder.MapHintText(HudCanvasBuilder.MobileUi);

            _view = new CampusMapView
            {
                Name = "CampusMapView",
                Position = new Vector2(38f, 86f),
                Size = new Vector2(704f, 570f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            PanelRoot!.AddChild(_view);
        }

        /// <summary>字号档变化（HudTheme.SetFontScale → FontScaleLayout 派发）：画布文字按新档重绘。</summary>
        public void ApplyFontScaleLayout(float scale)
        {
            _view?.QueueRedraw();
        }

        public override void Open(bool resumeOnClose = true)
        {
            base.Open(resumeOnClose);
            RefreshTargetMarker();
            _view?.QueueRedraw();
        }

        /// <summary>
        /// 开图时即时读当前显示槽的目标。刻意不订阅任务事件：地图是按需打开的覆盖层，
        /// 打开那一刻的读数就是玩家要用的读数，省掉一套跨层订阅与清理。
        /// 公开是为了让自检能直接验这条读数链，不必走 Open 的暂停/光标副作用。
        /// </summary>
        public void RefreshTargetMarker()
        {
            if (_view == null)
                return;

            if (_quest != null && GodotObject.IsInstanceValid(_quest)
                && _quest.TryGetDisplayedTargetPosition(out Vector3 pos, out string name))
            {
                _view.HasTarget = true;
                _view.TargetPosition = pos;
                _view.TargetName = name;
            }
            else
            {
                _view.HasTarget = false;
                _view.TargetName = string.Empty;
            }
        }
    }

    /// <summary>
    /// 只画图的 Control。世界坐标到画布像素统一走 MapRules.Project（等比缩放、居中、
    /// 上北下南左西右东）；地标矩形/湖心/半径全部来自 MapRules 常量（2026-12-29）。
    /// 文字尺寸全部经 HudTheme.ScaledFontSize（150% 字号档不缩成小字）；
    /// 玩家/目标文案是带边框的深色气泡，位置由 MapRules.PlaceMarkerLabelCenter 避让地标文字。
    /// </summary>
    public partial class CampusMapView : Control
    {
        private static readonly Color Bg = new(0.075f, 0.09f, 0.115f);
        private static readonly Color Border = new(0.55f, 0.60f, 0.66f, 0.55f);
        private static readonly Color RoadColor = new(0.30f, 0.32f, 0.35f);
        private static readonly Color Grass = new(0.16f, 0.24f, 0.17f);
        private static readonly Color BlockColor = new(0.62f, 0.66f, 0.72f);
        private static readonly Color DormColor = new(0.72f, 0.58f, 0.52f);
        private static readonly Color LibraryColor = new(0.55f, 0.64f, 0.72f);
        private static readonly Color CanteenColor = new(0.66f, 0.60f, 0.50f);
        private static readonly Color ParkingColor = new(0.38f, 0.38f, 0.40f);
        private static readonly Color GateColor = new(0.70f, 0.70f, 0.68f);
        private static readonly Color GuardRoomColor = new(0.58f, 0.60f, 0.62f);
        private static readonly Color TrackOuterColor = new(0.55f, 0.22f, 0.22f);
        private static readonly Color TrackInnerColor = new(0.20f, 0.35f, 0.22f);
        private static readonly Color LakeFill = new(0.15f, 0.30f, 0.42f);
        private static readonly Color LakeRim = new(0.45f, 0.62f, 0.72f, 0.8f);
        private static readonly Color AccentColor = new(0.95f, 0.72f, 0.32f);
        private static readonly Color TargetColor = new(0.98f, 0.45f, 0.35f);
        private static readonly Color PillFill = new(0.05f, 0.06f, 0.08f, 0.88f);

        /// <summary>当前任务目标（QA-MAPMARKER），由 MapPanel 开图时写入。</summary>
        public bool HasTarget;
        public Vector3 TargetPosition;
        public string TargetName = string.Empty;

        private Font? _font;
        /// <summary>本次重绘里已画出的文字占位（地标名 + 标记气泡），供后续气泡避让。</summary>
        private readonly List<Rect2> _labelRects = new();

        public override void _Draw()
        {
            _font ??= HudTheme.CreateUiFont();
            _labelRects.Clear();

            Rect2 frame = new(Vector2.Zero, Size);
            DrawRect(frame, Bg, true);
            DrawRect(frame, Border, false, 2f);

            // 草地底
            Rect2 field = InsetRect(frame, MapRules.MapPad);
            DrawRect(field, Grass, true);

            // 主干道（x[-3,3], z[-87,2]，南端接校门）
            DrawArea(MapRules.RoadX, MapRules.RoadZ, MapRules.RoadWidth, MapRules.RoadDepth, RoadColor, "");

            // 操场：红色跑道包围绿色球场（x[-52,-20], z[-42,-14]）
            DrawArea(MapRules.TrackX, MapRules.TrackZ, MapRules.TrackWidth, MapRules.TrackDepth,
                TrackOuterColor, "");
            DrawArea(MapRules.TrackX + MapRules.TrackInnerInsetX, MapRules.TrackZ + MapRules.TrackInnerInsetZ,
                MapRules.TrackWidth - MapRules.TrackInnerInsetX * 2f,
                MapRules.TrackDepth - MapRules.TrackInnerInsetZ * 2f, TrackInnerColor, "");
            DrawLabel(ToMap(MapRules.TrackX + MapRules.TrackWidth / 2f,
                    MapRules.TrackZ + MapRules.TrackDepth / 2f),
                "操场", 13, new Color(0.95f, 0.86f, 0.84f));

            // 未名湖：等比投影下世界半径 × MapScale 就是屏幕圆半径（不再被横向压扁）
            Vector2 lake = ToMap(MapRules.LakeCenterX, MapRules.LakeCenterZ);
            float lakeR = MapRules.LakeRadius * MapRules.MapScale(Size.X, Size.Y);
            DrawCircle(lake, lakeR, LakeFill);
            DrawArc(lake, lakeR, 0f, Mathf.Tau, 48, LakeRim, 2f);
            DrawLabel(lake + new Vector2(0f, 5f), "未名湖", 14, new Color(0.80f, 0.88f, 0.94f));

            // 建筑（按当前校园真实世界坐标；z 越小越靠北，图上越靠上）
            DrawArea(MapRules.Teaching1X, MapRules.Teaching1Z, MapRules.Teaching1Width,
                MapRules.Teaching1Depth, BlockColor, "教学楼", 14);
            DrawArea(MapRules.Teaching2X, MapRules.Teaching2Z, MapRules.Teaching2Width,
                MapRules.Teaching2Depth, BlockColor, "二号楼", 12);
            DrawArea(MapRules.Teaching3X, MapRules.Teaching3Z, MapRules.Teaching3Width,
                MapRules.Teaching3Depth, BlockColor, "三号楼", 12);
            DrawArea(MapRules.DormX, MapRules.DormZ, MapRules.DormWidth, MapRules.DormDepth,
                DormColor, "宿舍楼", 14);
            DrawArea(MapRules.LibraryX, MapRules.LibraryZ, MapRules.LibraryWidth, MapRules.LibraryDepth,
                LibraryColor, "图书馆", 13);
            DrawArea(MapRules.CanteenX, MapRules.CanteenZ, MapRules.CanteenWidth, MapRules.CanteenDepth,
                CanteenColor, "食堂", 14);
            DrawArea(MapRules.ParkingX, MapRules.ParkingZ, MapRules.ParkingWidth, MapRules.ParkingDepth,
                ParkingColor, "停车场", 14);

            // 校门（横跨主干道南端 z≈0）与门卫室/传达室 (12,-3)
            DrawArea(MapRules.GateX, MapRules.GateZ, MapRules.GateWidth, MapRules.GateDepth, GateColor, "");
            DrawArea(MapRules.GuardRoomX, MapRules.GuardRoomZ, MapRules.GuardRoomWidth,
                MapRules.GuardRoomDepth, GuardRoomColor, "");
            DrawLabel(ToMap(-14f, MapRules.GateZ + MapRules.GateDepth * 0.5f), "校门", 13,
                new Color(0.92f, 0.92f, 0.90f));

            // 玩家（2026-12-29 阶段 5：在二层时黄点文案补 (2F)，俯视图不再把 2F 当成 1F）
            bool hasPlayer = SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? player)
                             && player != null;
            Vector3 playerPos = hasPlayer ? player!.GlobalPosition : Vector3.Zero;
            Vector2 dot = hasPlayer ? ToMap(playerPos.X, playerPos.Z) : Vector2.Zero;
            if (hasPlayer)
            {
                DrawCircle(dot, 7f, new Color(0f, 0f, 0f, 0.55f));
                DrawCircle(dot, 5.5f, AccentColor);
                DrawArc(dot, 11f, 0f, Mathf.Tau, 32, new Color(1f, 0.9f, 0.6f, 0.8f), 1.5f);
                DrawMarkerLabel(dot, MapRules.PlayerMarkerName(playerPos.Y), 13, AccentColor,
                    preferBelow: false);
            }

            // 当前任务目标（QA-MAPMARKER）：目标在 50m 外时 HUD 没有距离读数
            // （QuestDisplayRange=50），这张图是长距离时的指向手段之一。
            if (HasTarget)
            {
                Vector2 t = ToMap(TargetPosition.X, TargetPosition.Z);

                if (hasPlayer)
                {
                    // 细连线给「往哪边偏」的粗方位；不画箭头避免被读成导航路径
                    DrawLine(dot, t, new Color(TargetColor.R, TargetColor.G, TargetColor.B, 0.45f), 1.5f);
                }

                DrawCircle(t, 10f, new Color(0f, 0f, 0f, 0.55f));
                Vector2[] diamond =
                {
                    t + new Vector2(0f, -8.5f), t + new Vector2(8.5f, 0f),
                    t + new Vector2(0f, 8.5f), t + new Vector2(-8.5f, 0f),
                };
                DrawPolygon(diamond, new[] { TargetColor, TargetColor, TargetColor, TargetColor });
                // 阶段 5：目标自带 (2F) 楼层标注；与玩家不同层再补「·楼上/·楼下」。
                // 阶段 6：文字画在带底气泡里并避让地标名（旧「教室门口」压「教学楼」下沿）。
                DrawMarkerLabel(t, MapRules.TargetDisplayNameFor(TargetName, TargetPosition.Y,
                        hasPlayer ? playerPos.Y : TargetPosition.Y),
                    13, TargetColor, preferBelow: true);
            }

            DrawLabel(new Vector2(150f, 26f), "上北 · 下南 · 左西 · 右东", 12,
                new Color(0.75f, 0.78f, 0.82f, 0.75f), reserve: false);
        }

        private void DrawArea(float x, float z, float w, float d, Color color, string label, int labelSize = 14)
        {
            Vector2 a = ToMap(x, z);
            Vector2 b = ToMap(x + w, z + d);
            Rect2 rect = new(a, b - a);
            DrawRect(rect, color, true);
            DrawRect(rect, new Color(0.05f, 0.06f, 0.08f, 0.65f), false, 1.5f);
            if (!string.IsNullOrEmpty(label))
                DrawLabel(rect.GetCenter() + new Vector2(0f, 5f), label, labelSize,
                    new Color(0.08f, 0.08f, 0.10f));
        }

        /// <summary>画一行居中文字（字号按当前字号档缩放），并登记占位矩形供气泡避让（reserve=false 不登记）。</summary>
        private void DrawLabel(Vector2 center, string text, int baseSize, Color color, bool reserve = true)
        {
            if (_font == null)
                return;
            int px = HudTheme.ScaledFontSize(baseSize);
            Vector2 ts = _font.GetStringSize(text, HorizontalAlignment.Left, -1, px);
            DrawString(_font, new Vector2(center.X - ts.X * 0.5f, center.Y), text,
                HorizontalAlignment.Left, -1, px, color);
            if (reserve)
                _labelRects.Add(new Rect2(center.X - ts.X * 0.5f, center.Y - ts.Y * 0.85f, ts.X, ts.Y + 2f));
        }

        /// <summary>
        /// 画带深色底+描边的标记气泡（玩家/目标）。位置由 MapRules.PlaceMarkerLabelCenter
        /// 在 下/上/右/左 候选里避开已登记的地标文字与视图边界；气泡矩形登记进 _labelRects。
        /// </summary>
        private void DrawMarkerLabel(Vector2 anchor, string text, int baseSize, Color color, bool preferBelow)
        {
            if (_font == null)
                return;
            int px = HudTheme.ScaledFontSize(baseSize);
            Vector2 ts = _font.GetStringSize(text, HorizontalAlignment.Left, -1, px);
            const float padX = 7f, padY = 3f;
            float w = ts.X + padX * 2f;
            float h = ts.Y + padY * 2f;

            (float X, float Y, float W, float H)[] obstacles =
                new (float, float, float, float)[_labelRects.Count];
            for (int i = 0; i < _labelRects.Count; i++)
            {
                Rect2 r = _labelRects[i];
                obstacles[i] = (r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);
            }

            (float cx, float cy) = MapRules.PlaceMarkerLabelCenter(anchor.X, anchor.Y, w, h,
                Size.X, Size.Y, obstacles, preferBelow);
            Rect2 pill = new(cx - w * 0.5f, cy - h * 0.5f, w, h);
            DrawRect(pill, PillFill, true);
            DrawRect(pill, new Color(color.R, color.G, color.B, 0.6f), false, 1.2f);
            DrawString(_font, new Vector2(cx - ts.X * 0.5f, cy + ts.Y * 0.32f), text,
                HorizontalAlignment.Left, -1, px, color);
            _labelRects.Add(new Rect2(pill.Position - new Vector2(2f, 2f), pill.Size + new Vector2(4f, 4f)));
        }

        /// <summary>世界 (x,z) → 画布像素（等比投影，居中；越界钳到内框边）。</summary>
        private Vector2 ToMap(float x, float z)
        {
            (float px, float py) = MapRules.Project(x, z, Size.X, Size.Y);
            return new Vector2(px, py);
        }

        private static Rect2 InsetRect(Rect2 r, float pad) =>
            new(r.Position + new Vector2(pad, pad), r.Size - new Vector2(pad * 2f, pad * 2f));
    }
}