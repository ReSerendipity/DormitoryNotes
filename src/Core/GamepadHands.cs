using System;
using Godot;

namespace DormitoryNotes.Core;

/// <summary>
/// 手柄「谁在玩」桥接（2026-12-27 EXT-01 运行期提示接入）。
/// 复用 addons/gamepad_glyphs 的 GamepadKind：输入事件经 Note() 转给 GamepadKind.note(e)，
/// 由它统一处理摇杆/扳机死区（0.5）、键盘鼠标接管与鼠标 12px 漂移防抖，并记录 pad_last 与设备号；
/// 提示控件只读 PadActive / GlyphFamily，并订阅 Changed 切换显示（键鼠 ↔ 手柄）。
/// </summary>
public static class GamepadHands
{
    public const string KindScriptPath = "res://addons/gamepad_glyphs/gamepad_kind.gd";

    private static GDScript? _kind;
    private static bool _padActive;

    /// <summary>玩家已切到手柄（GamepadKind.pad_last 的缓存；由 Note / SetPad / Reset 维护）。</summary>
    public static bool PadActive => _padActive;

    /// <summary>当前要画的字形家族（GamepadKind.Family：0 KEYBOARD / 1 XBOX / 2 PLAY_STATION / 3 NINTENDO；无手柄按 Xbox 兜底）。</summary>
    public static int GlyphFamily
    {
        get
        {
            GDScript? kind = Kind;
            return kind == null ? 1 : kind.Call("glyph_family").AsInt32();
        }
    }

    /// <summary>谁在玩发生切换（键鼠 ↔ 手柄）。无参数：读 PadActive / GlyphFamily。</summary>
    public static event Action? Changed;

    private static GDScript? Kind => _kind ??= GD.Load<GDScript>(KindScriptPath);

    /// <summary>把一次输入事件交给 GamepadKind.note；状态翻转时触发 Changed。</summary>
    public static void Note(InputEvent e)
    {
        if (e == null)
            return;
        // note() 的鼠标漂移只在 pad_last 时累计；键盘回声（echo）不计——这两种直接跳过省一次 GDScript 调用。
        if (e is InputEventMouseMotion && !_padActive)
            return;
        if (e is InputEventKey k && k.Echo)
            return;

        GDScript? kind = Kind;
        if (kind == null)
            return;
        kind.Call("note", e);
        Sync();
    }

    /// <summary>强制指定由谁操作（自检 / 截图用；走 GamepadKind.use）。</summary>
    public static void SetPad(bool pad)
    {
        GDScript? kind = Kind;
        if (kind == null)
            return;
        kind.Call("use", pad);
        Sync();
    }

    /// <summary>回到「键鼠在玩」并清掉测试假手柄（GamepadKind.reset；自检清理用）。</summary>
    public static void Reset()
    {
        GDScript? kind = Kind;
        if (kind != null)
            kind.Call("reset");
        Sync();
    }

    /// <summary>某 Token 在当前手柄家族下的按钮名（"A" / "Cross" / "B" ...）；纯文本提示用。</summary>
    public static string DisplayLabel(string token)
    {
        GDScript? kind = Kind;
        return kind == null ? token : kind.Call("label", token).AsString();
    }

    /// <summary>GamepadKind.family_now() != KEYBOARD ⇔ pad_last；缓存翻转时广播 Changed。</summary>
    private static void Sync()
    {
        GDScript? kind = Kind;
        bool now = kind != null && kind.Call("family_now").AsInt32() != 0;
        if (now == _padActive)
            return;
        _padActive = now;
        Changed?.Invoke();
    }
}