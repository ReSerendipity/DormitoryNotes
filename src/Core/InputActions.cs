using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Core;

/// <summary>
/// 输入动作注册表（2026-12-12 审查收口）。
///
/// 此前全仓没有一处 InputMap：移动/跳跃/蹲/交互全是硬编码物理键，导致
/// 不可改键、无手柄、无死区，移动端只能另写一套。这里把动作名收成常量，
/// 启动时幂等注册默认键位；以后要做改键面板，只需换 InputMap 里的 events，
/// 业务代码不用动。
///
/// CTL-02（2026-12-13）：补手柄按钮与左摇杆轴；对话推进/选项也走 InputMap，
/// 不再在 DialogueSystem 里硬编码 E/Enter/Space/1-4。
/// </summary>
public static class InputActions
{
    public const string MoveForward = "dn_move_forward";
    public const string MoveBack = "dn_move_back";
    public const string MoveLeft = "dn_move_left";
    public const string MoveRight = "dn_move_right";
    public const string Sprint = "dn_sprint";
    public const string Jump = "dn_jump";
    public const string Crouch = "dn_crouch";
    public const string Interact = "dn_interact";
    public const string ToggleView = "dn_toggle_view";
    public const string DialogueAdvance = "dn_dialogue_advance";
    public const string DialogueChoice1 = "dn_dialogue_choice_1";
    public const string DialogueChoice2 = "dn_dialogue_choice_2";
    public const string DialogueChoice3 = "dn_dialogue_choice_3";
    public const string DialogueChoice4 = "dn_dialogue_choice_4";
    public const string DialogueChoice5 = "dn_dialogue_choice_5";
    public const string DialogueChoice6 = "dn_dialogue_choice_6";
    public const string LookLeft = "dn_look_left";
    public const string LookRight = "dn_look_right";
    public const string LookUp = "dn_look_up";
    public const string LookDown = "dn_look_down";

    private static bool _registered;

    /// <summary>注册默认键位；重复调用无副作用（CampusSpike._Ready 调一次）。</summary>
    public static void EnsureRegistered()
    {
        if (_registered)
            return;

        AddKey(MoveForward, Key.W);
        AddKey(MoveBack, Key.S);
        AddKey(MoveLeft, Key.A);
        AddKey(MoveRight, Key.D);
        AddKey(Sprint, Key.Shift);
        AddKey(Jump, Key.Space);
        AddKey(Crouch, Key.C);
        AddKey(Interact, Key.E);
        AddKey(ToggleView, Key.V);

        // 对话：E/Enter/Space 推进；1-6 选项（与鼠标点击共用同一语义）。
        AddKey(DialogueAdvance, Key.E);
        AddKey(DialogueAdvance, Key.Enter);
        AddKey(DialogueAdvance, Key.Space);
        AddKey(DialogueChoice1, Key.Key1);
        AddKey(DialogueChoice2, Key.Key2);
        AddKey(DialogueChoice3, Key.Key3);
        AddKey(DialogueChoice4, Key.Key4);
        AddKey(DialogueChoice5, Key.Key5);
        AddKey(DialogueChoice6, Key.Key6);

        // 手柄：A 跳/推进，B 蹲，X 交互，Y 切视角，左摇杆移动。
        AddJoyButton(Jump, JoyButton.A);
        AddJoyButton(Crouch, JoyButton.B);
        AddJoyButton(Interact, JoyButton.X);
        AddJoyButton(ToggleView, JoyButton.Y);
        AddJoyButton(DialogueAdvance, JoyButton.A);
        AddJoyButton(DialogueChoice1, JoyButton.DpadUp);
        AddJoyButton(DialogueChoice2, JoyButton.DpadRight);
        AddJoyButton(DialogueChoice3, JoyButton.DpadDown);
        AddJoyButton(DialogueChoice4, JoyButton.DpadLeft);
        AddJoyButton(DialogueChoice5, JoyButton.LeftShoulder);
        AddJoyButton(DialogueChoice6, JoyButton.RightShoulder);

        AddJoyAxis(MoveForward, JoyAxis.LeftY, -1f);
        AddJoyAxis(MoveBack, JoyAxis.LeftY, 1f);
        AddJoyAxis(MoveLeft, JoyAxis.LeftX, -1f);
        AddJoyAxis(MoveRight, JoyAxis.LeftX, 1f);
        AddJoyAxis(LookLeft, JoyAxis.RightX, -1f);
        AddJoyAxis(LookRight, JoyAxis.RightX, 1f);
        AddJoyAxis(LookUp, JoyAxis.RightY, -1f);
        AddJoyAxis(LookDown, JoyAxis.RightY, 1f);

        SetDeadzone(MoveForward, 0.18f);
        SetDeadzone(MoveBack, 0.18f);
        SetDeadzone(MoveLeft, 0.18f);
        SetDeadzone(MoveRight, 0.18f);
        SetDeadzone(LookLeft, 0.18f);
        SetDeadzone(LookRight, 0.18f);
        SetDeadzone(LookUp, 0.18f);
        SetDeadzone(LookDown, 0.18f);

        _registered = true;
    }

    /// <summary>
    /// CTL-04：按当前改键表重写可改键动作的键盘事件（手柄按钮/摇杆轴原样保留）。
    /// 每个动作先清空键盘事件再写，避免换绑后旧键残留；
    /// 对话推进额外保留回车/空格两个内置次键（面板只暴露一个主键）。
    /// </summary>
    public static void ApplyKeyBindings(IReadOnlyDictionary<string, Key> bindings)
    {
        EnsureRegistered();

        foreach (KeyBindingDef def in KeyBindingRules.Definitions)
        {
            Key key = bindings.TryGetValue(def.Action, out Key bound) && KeyBindingRules.IsBindable(bound)
                ? bound
                : def.Default;

            RemoveKeyEvents(def.Action);
            AddKey(def.Action, key);

            foreach (Key secondary in SecondaryKeys(def.Action))
            {
                if (secondary != key)
                    AddKey(def.Action, secondary);
            }
        }
    }

    /// <summary>当前输入表里某动作的第一个键盘键（取证/自检用）。</summary>
    public static Key PrimaryKey(string action)
    {
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventKey key && key.PhysicalKeycode != Key.None)
                return key.PhysicalKeycode;
        }
        return Key.None;
    }

    /// <summary>对话推进的次键：回车/空格始终可用，鼠标点击另有面板入口。</summary>
    private static Key[] SecondaryKeys(string action)
    {
        return action == DialogueAdvance
            ? new[] { Key.Enter, Key.Space }
            : System.Array.Empty<Key>();
    }

    private static void RemoveKeyEvents(string action)
    {
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventKey)
                InputMap.ActionEraseEvent(action, existing);
        }
    }

    private static void EnsureAction(string action)
    {
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action);
    }

    private static void AddKey(string action, Key physicalKey)
    {
        EnsureAction(action);

        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventKey key && key.PhysicalKeycode == physicalKey)
                return;
        }

        InputMap.ActionAddEvent(action, new InputEventKey
        {
            PhysicalKeycode = physicalKey,
            Device = -1,
        });
    }

    private static void AddJoyButton(string action, JoyButton button)
    {
        EnsureAction(action);

        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventJoypadButton joy && joy.ButtonIndex == button)
                return;
        }

        InputMap.ActionAddEvent(action, new InputEventJoypadButton
        {
            ButtonIndex = button,
            Device = -1,
        });
    }

    private static void AddJoyAxis(string action, JoyAxis axis, float value)
    {
        EnsureAction(action);

        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (existing is InputEventJoypadMotion motion &&
                motion.Axis == axis && Mathf.IsEqualApprox(motion.AxisValue, value))
                return;
        }

        InputMap.ActionAddEvent(action, new InputEventJoypadMotion
        {
            Axis = axis,
            AxisValue = value,
            Device = -1,
        });
    }

    private static void SetDeadzone(string action, float deadzone)
    {
        EnsureAction(action);
        InputMap.ActionSetDeadzone(action, deadzone);
    }
}
