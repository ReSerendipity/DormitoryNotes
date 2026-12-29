using System;
using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>一条可改键动作：动作名（InputMap）、面板文案、默认物理键。</summary>
    public readonly record struct KeyBindingDef(string Action, string Label, Key Default);

    /// <summary>
    /// CTL-04 改键纯逻辑（2026-12-13）：动作清单、默认键、冲突裁决、键名文案、
    /// 配置串/字典载入。抽成不碰 InputMap/ConfigFile 的纯函数，xUnit 可直测；
    /// 真正改 InputMap 在 <see cref="InputActions.ApplyKeyBindings"/>，
    /// 落盘在 <c>UI.UiSettings</c>。
    ///
    /// 口径：
    /// - 只改键盘主键；手柄按钮/摇杆轴保持默认（键盘/手柄两条路径都不回归）。
    /// - Esc 保留给菜单/取消，不允许绑定；None 视为无效。
    /// - 同键冲突整条拒绝（不静默换绑），由面板提示占用者。
    /// </summary>
    public static class KeyBindingRules
    {
        /// <summary>可改键动作顺序即面板行顺序；至少覆盖验收要求的移动/跳跃/蹲/交互/对话推进。</summary>
        public static readonly KeyBindingDef[] Definitions =
        {
            new(InputActions.MoveForward, "前进", Key.W),
            new(InputActions.MoveBack, "后退", Key.S),
            new(InputActions.MoveLeft, "左移", Key.A),
            new(InputActions.MoveRight, "右移", Key.D),
            new(InputActions.Sprint, "冲刺", Key.Shift),
            new(InputActions.Jump, "跳跃", Key.Space),
            new(InputActions.Crouch, "蹲下", Key.C),
            new(InputActions.Interact, "交互", Key.E),
            new(InputActions.DialogueAdvance, "对话推进", Key.E),
            new(InputActions.ToggleView, "切换视角", Key.V),
        };

        private static readonly Dictionary<string, Key> CurrentBindings = new();

        static KeyBindingRules()
        {
            ResetDefaults();
        }

        /// <summary>当前绑定快照（只读副本；调用方可安全遍历）。</summary>
        public static IReadOnlyDictionary<string, Key> Snapshot()
        {
            var copy = new Dictionary<string, Key>(CurrentBindings.Count);
            foreach (KeyValuePair<string, Key> pair in CurrentBindings)
                copy[pair.Key] = pair.Value;
            return copy;
        }

        /// <summary>动作是否在可改键清单内。</summary>
        public static bool IsRebindable(string action) => Find(action) != null;

        /// <summary>动作当前键；未知动作回 Key.None。</summary>
        public static Key Get(string action)
        {
            return CurrentBindings.TryGetValue(action, out Key key) ? key : Key.None;
        }

        /// <summary>动作中文名；未知动作回动作名本身。</summary>
        public static string ActionLabel(string action)
        {
            KeyBindingDef? def = Find(action);
            return def != null ? def.Value.Label : action;
        }

        /// <summary>全部回默认（面板「恢复默认」与启动缺配置时共用）。</summary>
        public static void ResetDefaults()
        {
            CurrentBindings.Clear();
            foreach (KeyBindingDef def in Definitions)
                CurrentBindings[def.Action] = def.Default;
        }

        /// <summary>
        /// 从持久化字典载入。未知动作忽略；非法键（None/Escape）与缺项回默认；
        /// 同键冲突按清单顺序先到先得，后到者回默认（损坏配置不能造出双绑定）。
        /// </summary>
        public static void Load(IReadOnlyDictionary<string, Key>? saved)
        {
            ResetDefaults();

            if (saved == null)
                return;

            foreach (KeyBindingDef def in Definitions)
            {
                if (!saved.TryGetValue(def.Action, out Key key) || !IsBindable(key))
                    continue;

                if (ConflictingAction(def.Action, key) != null)
                    continue;

                CurrentBindings[def.Action] = key;
            }
        }

        /// <summary>
        /// 试改一键。失败原因：未知动作 / 非法键 / 与其它动作冲突。
        /// 冲突动作经 <paramref name="conflictAction"/> 返回，面板据此提示「已被 XX 使用」。
        /// </summary>
        public static bool TrySet(string action, Key key, out string? conflictAction)
        {
            conflictAction = null;

            if (!IsRebindable(action) || !IsBindable(key))
                return false;

            conflictAction = ConflictingAction(action, key);
            if (conflictAction != null)
                return false;

            CurrentBindings[action] = key;
            return true;
        }

        /// <summary>除 <paramref name="action"/> 外，是否有动作已占用该键。</summary>
        public static string? ConflictingAction(string action, Key key)
        {
            Key actionDefault = Find(action)?.Default ?? Key.None;
            foreach (KeyBindingDef def in Definitions)
            {
                if (def.Action == action)
                    continue;
                if (!CurrentBindings.TryGetValue(def.Action, out Key bound) || bound != key)
                    continue;

                // 2026-12-29（UI 审查）：默认表共享同一键的上下文互斥动作不算冲突——
                // 「交互」与「对话推进」默认同为 E（游戏里一个只在探索态、一个只在对话态）。
                // 仅当本次绑定就是该动作自己的默认键时放行（改回默认/恢复默认不再被拒）；
                // 其它动作想抢 E（如把跳跃改到 E）仍按冲突拒绝。
                if (actionDefault == key && def.Default == key)
                    continue;

                return def.Action;
            }
            return null;
        }

        /// <summary>可绑定键：非 None、非 Esc（菜单保留）。</summary>
        public static bool IsBindable(Key key) => key != Key.None && key != Key.Escape;

        /// <summary>
        /// 键位短文案：字母/数字原样，方向键箭头，其余走中文常用名。
        /// 面板按钮和冲突提示共用同一口径，避免两处写法漂移。
        /// </summary>
        public static string Describe(Key key)
        {
            return key switch
            {
                Key.None => "未绑定",
                Key.Space => "空格",
                Key.Enter or Key.KpEnter => "回车",
                Key.Tab => "Tab",
                Key.Backspace => "退格",
                Key.Shift => "Shift",
                Key.Ctrl => "Ctrl",
                Key.Alt => "Alt",
                Key.Meta => "Meta",
                Key.Capslock => "Caps",
                Key.Up => "↑",
                Key.Down => "↓",
                Key.Left => "←",
                Key.Right => "→",
                Key.Insert => "Insert",
                Key.Delete => "Delete",
                Key.Home => "Home",
                Key.End => "End",
                Key.Pageup => "PgUp",
                Key.Pagedown => "PgDn",
                Key.Escape => "Esc",
                _ => key.ToString(),
            };
        }

        /// <summary>配置串 → Key；无法解析回 Key.None（调用方按无效处理）。</summary>
        public static Key Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Key.None;

            return Enum.TryParse(text, ignoreCase: true, out Key key) ? key : Key.None;
        }

        /// <summary>Key → 配置串（Godot 枚举名，跨平台稳定，不用本地化键名）。</summary>
        public static string Serialize(Key key) => key.ToString();

        private static KeyBindingDef? Find(string action)
        {
            foreach (KeyBindingDef def in Definitions)
            {
                if (def.Action == action)
                    return def;
            }
            return null;
        }
    }
}
