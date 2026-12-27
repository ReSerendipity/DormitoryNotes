using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 操作说明（F1 / 主菜单底部提示）。一页中文键位表，替代原先默认铺在
    /// 左侧的英文调试浮层（调试信息仍可用 F12 打开）。
    /// </summary>
    public partial class HelpPanel : InfoOverlayPanel
    {
        public static HelpPanel? Instance { get; private set; }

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
            // 2026-12-27（EXT-01）：新增「手柄」图标条后正文增高约 70px，面板高 760 → 850（BodyBox 570 → 660），
            // 避免末行小提示与底部 HintLabel/关闭按钮重叠（--ui-panels-shot 实拍复核）。
            BuildShell(panels, "HelpPanel", "操作说明", new Vector2(980f, 850f));
            HintLabel!.Text = "F1 关闭 · 手机端用屏幕按钮";

            AddBodyLabel("电脑", 18, new Color(0.95f, 0.72f, 0.32f));

            var grid = new GridContainer { Name = "KeyGrid", Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 18);
            grid.AddThemeConstantOverride("v_separation", 8);
            grid.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            BodyBox!.AddChild(grid);

            AddKeyRow(grid, "移动", "W A S D", "转视角", "鼠标");
            AddKeyRow(grid, "奔跑", "Shift", "蹲下", "C");
            AddKeyRow(grid, "跳跃", "空格", "交互/推进对话", "E");
            AddKeyRow(grid, "对话选项", "1 2 3 4", "手电", "F");
            AddKeyRow(grid, "背包", "Tab", "本子（要做的事）", "J");
            AddKeyRow(grid, "地图", "M", "设置", "O");
            AddKeyRow(grid, "切换视角", "V", "暂停菜单", "Esc");

            AddBodyLabel("调试信息  F12（开发用，正常游玩不用按）", 15, new Color(0.8f, 0.8f, 0.8f, 0.8f));

            // 2026-12-27（EXT-01）：手柄图标条——Gamepad Glyphs 插件代码绘制，随手柄家族切换。
            AddBodyLabel("手柄（图标随 Xbox / PlayStation / Switch 自动切换）", 18, new Color(0.95f, 0.72f, 0.32f));
            var padStrip = new GamepadGlyphStrip
            {
                Name = "GamepadGlyphStrip",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            BodyBox!.AddChild(padStrip);

            AddBodyLabel("", 8);
            AddBodyLabel("手机", 18, new Color(0.95f, 0.72f, 0.32f));
            AddBodyLabel("左侧摇杆移动，右侧空白处拖动转视角；", 17);
            AddBodyLabel("屏幕右下角按钮：跑 / 蹲 / 视 / 用 / 跳。", 17);
            AddBodyLabel("顶部图标对应：背包 Tab · 任务 J · 地图 M · 设置 O。", 17);

            AddBodyLabel("", 8);
            AddBodyLabel("小提示", 18, new Color(0.95f, 0.72f, 0.32f));
            AddBodyLabel("屏幕中央出现 [E] 时，靠近门、人或物品即可交互。", 17);
            AddBodyLabel("手电会消耗电量，电池在背包里查看；熄灯后尤其有用。", 17);
            AddBodyLabel("第一次玩先按 J 看当前任务，再按 M 找方向。", 17);
        }

        private void AddKeyRow(GridContainer grid, string actionA, string keyA,
            string actionB, string keyB)
        {
            grid.AddChild(KeyCell(actionA, 108f, new Color(0.94f, 0.94f, 0.94f)));
            grid.AddChild(KeyCell(keyA, 104f, new Color(0.95f, 0.76f, 0.42f)));
            grid.AddChild(KeyCell(actionB, 148f, new Color(0.94f, 0.94f, 0.94f)));
            grid.AddChild(KeyCell(keyB, 72f, new Color(0.95f, 0.76f, 0.42f)));
        }

        private static Label KeyCell(string text, float minWidth, Color color)
        {
            Label label = HudTheme.MakeLabel("KeyCell", 18, HorizontalAlignment.Left);
            label.Text = text;
            label.CustomMinimumSize = new Vector2(minWidth, 28f);
            label.AddThemeColorOverride("font_color", color);
            return label;
        }
    }
}
