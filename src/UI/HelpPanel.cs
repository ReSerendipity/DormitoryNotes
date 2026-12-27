using System.Collections.Generic;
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
        /// <summary>
        /// 2026-12-27（EXT-01）：键位表「键」列 → Playful Inputs 暗色键帽 SVG 文件名（不含 _vector.svg 后缀）。
        /// 映射的是默认键位（CTL-04 改键只改 InputMap，不刷新本表，与原文字表口径一致）；
        /// 「鼠标」不在表内，保留原文字（套件只有按键/滚轮变体，无通用鼠标图）。
        /// </summary>
        private static readonly Dictionary<string, string[]> KeyCapMap = new()
        {
            ["W A S D"] = new[] { "Keyboard_W", "Keyboard_A", "Keyboard_S", "Keyboard_D" },
            ["Shift"] = new[] { "Keyboard_Shift" },
            ["C"] = new[] { "Keyboard_C" },
            ["空格"] = new[] { "Keyboard_Spacebar" },
            ["E"] = new[] { "Keyboard_E" },
            ["1 2 3 4"] = new[] { "Keyboard_1", "Keyboard_2", "Keyboard_3", "Keyboard_4" },
            ["F"] = new[] { "Keyboard_F" },
            ["Tab"] = new[] { "Keyboard_Tab" },
            ["J"] = new[] { "Keyboard_J" },
            ["M"] = new[] { "Keyboard_M" },
            ["O"] = new[] { "Keyboard_O" },
            ["V"] = new[] { "Keyboard_V" },
            ["Esc"] = new[] { "Keyboard_Echap" },
        };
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

        private static Control KeyCell(string text, float minWidth, Color color)
        {
            if (KeyCapMap.TryGetValue(text, out string[]? caps))
            {
                var row = new HBoxContainer
                {
                    Name = "KeyCapCell",
                    CustomMinimumSize = new Vector2(minWidth, 28f),
                    Alignment = BoxContainer.AlignmentMode.Begin,
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                row.AddThemeConstantOverride("separation", 3);
                foreach (string cap in caps)
                {
                    row.AddChild(new TextureRect
                    {
                        Name = cap,
                        Texture = GD.Load<Texture2D>(HudCanvasBuilder.InputIconDir + cap + "_vector.svg"),
                        CustomMinimumSize = new Vector2(26f, 26f),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsVertical = SizeFlags.ShrinkCenter,
                        MouseFilter = MouseFilterEnum.Ignore,
                    });
                }
                return row;
            }

            Label label = HudTheme.MakeLabel("KeyCell", 18, HorizontalAlignment.Left);
            label.Text = text;
            label.CustomMinimumSize = new Vector2(minWidth, 28f);
            label.AddThemeColorOverride("font_color", color);
            return label;
        }
    }
}
