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
/// 只补「没有 events」的动作，不覆盖玩家/工程里已配置的绑定。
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

        _registered = true;
    }

    private static void AddKey(string action, Key physicalKey)
    {
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action);

        // 已有绑定（工程或玩家改键）不覆盖
        if (InputMap.ActionGetEvents(action).Count > 0)
            return;

        InputMap.ActionAddEvent(action, new InputEventKey
        {
            PhysicalKeycode = physicalKey,
            Device = -1,
        });
    }
}
