using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// HUD 与安卓触屏操作层的自绘线性 SVG 图标清单（2026-12-28，项目自有，无第三方许可）。
    /// 资源位于 res://assets/ui/hud_icons/（96×96 导入，24×24 viewBox，白色描边，运行时用 Tint 染色）。
    /// 桌面与移动端共用同一套文件：HudGlyph 负责 HUD 7 枚，MobileControls 负责触屏 6 枚 + 摇杆 move。
    /// </summary>
    public static class HudIcons
    {
        public const string Dir = "res://assets/ui/hud_icons/";

        public const string Backpack = "backpack";
        public const string Quest = "quest";
        public const string Map = "map";
        public const string Settings = "settings";
        public const string Stamina = "stamina";
        public const string Run = "run";
        public const string Crouch = "crouch";
        public const string Jump = "jump";
        public const string View = "view";
        public const string Interact = "interact";
        public const string Pause = "pause";
        public const string Move = "move";

        /// <summary>全部 12 枚自绘 SVG 名称（HUD 7 + 触屏专属 jump/view/interact/pause + 摇杆 move）。</summary>
        public static readonly string[] AllNames =
        {
            Backpack, Quest, Map, Settings, Stamina, Run, Crouch,
            Jump, View, Interact, Pause, Move,
        };

        /// <summary>安卓触屏操作层实际挂图的 7 枚（6 个圆形按键 + 摇杆下方 move 标记）。</summary>
        public static readonly string[] TouchNames =
        {
            Jump, Interact, Crouch, Run, View, Pause, Move,
        };

        /// <summary>HUD 7 种线性图标对应的 SVG 文件名（不含扩展名）。</summary>
        public static string FileName(HudGlyphKind kind) => kind switch
        {
            HudGlyphKind.Backpack => Backpack,
            HudGlyphKind.Quest => Quest,
            HudGlyphKind.Map => Map,
            HudGlyphKind.Settings => Settings,
            HudGlyphKind.Run => Run,
            HudGlyphKind.Crouch => Crouch,
            _ => Stamina,
        };

        public static string PathOf(string name) => Dir + name + ".svg";

        public static string PathOf(HudGlyphKind kind) => PathOf(FileName(kind));

        /// <summary>按名称加载已导入的 SVG 纹理；缺失/导入失败返回 null（调用方不绘制图标）。</summary>
        public static Texture2D? Load(string name)
        {
            string path = PathOf(name);
            if (!ResourceLoader.Exists(path))
                return null;
            return GD.Load<Texture2D>(path);
        }

        public static Texture2D? Load(HudGlyphKind kind) => Load(FileName(kind));
    }
}