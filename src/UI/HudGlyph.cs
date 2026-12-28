using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// HUD 线性图标：背包 / 任务 / 地图 / 设置 / 跑 / 蹲 / 体力。
    /// 2026-12-28 起改读项目自绘 SVG（res://assets/ui/hud_icons/，96×96 导入、白色描边），
    /// 通过 Tint 染色；桌面与移动端仍共用同一套资源与节点（名称/类型/坐标不变）。
    /// </summary>
    public enum HudGlyphKind
    {
        Backpack, Quest, Map, Settings, Run, Crouch, Stamina,
    }

    public partial class HudGlyph : Control
    {
        private HudGlyphKind _kind;
        private Texture2D? _texture;

        public HudGlyphKind Kind
        {
            get => _kind;
            set
            {
                if (_kind == value && _texture != null)
                    return;
                _kind = value;
                _texture = null;
                if (IsNodeReady())
                {
                    _texture = HudIcons.Load(_kind);
                    QueueRedraw();
                }
            }
        }

        public Color Tint { get; set; } = new(0.93f, 0.94f, 0.94f, 0.92f);

        /// <summary>SVG 纹理是否已加载（供审计/自检核对，不参与绘制）。</summary>
        public bool TextureReady => _texture != null;

        /// <summary>实际加载的 SVG 资源路径（未加载时为空串）。</summary>
        public string TexturePath => _texture?.ResourcePath ?? string.Empty;

        public HudGlyph()
        {
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            _texture = HudIcons.Load(_kind);
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Size.X <= 0f || Size.Y <= 0f)
                return;
            _texture ??= HudIcons.Load(_kind);
            if (_texture == null)
                return;
            float side = Mathf.Min(Size.X, Size.Y);
            var dest = new Rect2((Size.X - side) * 0.5f, (Size.Y - side) * 0.5f, side, side);
            DrawTextureRect(_texture, dest, false, Tint);
        }
    }
}