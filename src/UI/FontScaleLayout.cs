using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 字号档（100% / 125% / 150%）需要重排自身布局的面板/控件。
    /// HudTheme.SetFontScale 在刷新完字号后统一派发，建造器 Bind 末尾也会按当前档位调一次
    /// （持久化档位在建树前就读入，不能只等运行时切换）。
    /// </summary>
    public interface IFontScaleAware
    {
        void ApplyFontScaleLayout(float scale);
    }

    /// <summary>
    /// 字号档布局派发与整窗等比缩放工具（2026-12-29 UI 审查收口）。
    ///
    /// 背景：P9-D3 只乘字号不改布局，125%/150% 下 HUD 时间块三行叠字、主菜单标题压副标题、
    /// 结局正文压数值卡。重排分两类：
    ///   ① 整窗面板（设置/背包/改键）——以 100% 设计稿为基准，整体等比缩放（窗口仍放得下）；
    ///   ② 全屏页与 HUD 簇（HUD 左上/右上、主菜单、暂停、对话、结局、通知条）——各自在
    ///      IFontScaleAware 里按字号重排关键坐标（见各类的 ApplyFontScaleLayout）。
    /// 所有方法幂等：多次调用（100→150→100）都从首次记录的基准值重算，不累计误差。
    /// </summary>
    public static class FontScaleLayout
    {
        public const string BaseOffLeft = "p9_base_off_l";
        public const string BaseOffRight = "p9_base_off_r";
        public const string BaseOffTop = "p9_base_off_t";
        public const string BaseOffBottom = "p9_base_off_b";

        /// <summary>对树中所有 IFontScaleAware 节点派发一次布局重排。</summary>
        public static void ApplyRecursive(Node? root, float scale)
        {
            if (root == null)
                return;

            if (root is IFontScaleAware aware)
                aware.ApplyFontScaleLayout(scale);

            foreach (Node child in root.GetChildren())
                ApplyRecursive(child, scale);
        }

        /// <summary>
        /// 以 100% 基准矩形等比缩放整棵子树：每个 Control 首次记录锚点四边偏移为基准，
        /// 之后按 scale 写回。锚点本身不动，所以中心锚/左上锚的子控件都绕各自锚点正确缩放。
        /// 不触碰 MouseFilter / 可见性 / 主题。
        /// </summary>
        public static void ScaleSubtree(Control root, float scale)
        {
            float s = Mathf.Max(1f, scale);
            ScaleOne(root, s);
            foreach (Node child in root.GetChildren())
            {
                if (child is Control control)
                    ScaleSubtree(control, s);
            }
        }

        private static void ScaleOne(Control control, float s)
        {
            if (!control.HasMeta(BaseOffLeft))
            {
                control.SetMeta(BaseOffLeft, control.OffsetLeft);
                control.SetMeta(BaseOffRight, control.OffsetRight);
                control.SetMeta(BaseOffTop, control.OffsetTop);
                control.SetMeta(BaseOffBottom, control.OffsetBottom);
            }

            control.OffsetLeft = control.GetMeta(BaseOffLeft).AsSingle() * s;
            control.OffsetRight = control.GetMeta(BaseOffRight).AsSingle() * s;
            control.OffsetTop = control.GetMeta(BaseOffTop).AsSingle() * s;
            control.OffsetBottom = control.GetMeta(BaseOffBottom).AsSingle() * s;
        }
    }
}