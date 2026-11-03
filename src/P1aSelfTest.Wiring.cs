using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike;

/// <summary>
/// 本轮接线修复的可 headless 判接缝（第 4 条整链 + PanelFactory ColorTint）。
/// 真实 GUI 路径证据另存 reports/fix-pause-2026-11-03/（wiring-*.png、hover-*.png），
/// 这里把判定与状态机固定住防回归。
/// 红证（mutation：去掉 FPC 登记 + 高亮色退回 normal）→ P1A_FAIL failures=5，
/// 还原 → P1A_PASS。
/// </summary>
public partial class P1aSelfTest
{
    private async Task TestWiringRound()
    {
        // —— (1) 真实场景玩家接进区体识别链 ——
        FirstPersonController spikePlayer = GetNode<FirstPersonController>("../Player");
        Check(spikePlayer.IsInGroup("Player"),
            "接线 真实玩家入 \"Player\" 组（源仓 CompareTag 的 Godot 等价入口）");

        // 登记/注销生命周期：临时玩家（先让出 key，测完还原，避免「key 被占用」警告）
        SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? prior);
        if (prior != null)
            SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, prior);

        var temp = new FirstPersonController { Name = "WiringTempPlayer" };
        temp.AddChild(new Camera3D { Name = "Camera3D" });
        AddChild(temp);
        Check(SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? registered) && registered == temp,
            "接线 FirstPersonController._Ready 登记 SpawnAnchors.PlayerKey");
        Check(SpawnAnchors.ResolvePlayerTransform() == temp,
            "接线 玩家解析走登记表（AreaVolume/DormitoryZone/SaveSystem 同一真源）");
        RemoveChild(temp);
        temp.Free();
        Check(!SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _),
            "接线 FirstPersonController._ExitTree 注销 PlayerKey");
        if (prior != null)
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, prior);

        // —— (2) QuestManager 四目标点注入（源仓 SceneSetupTool 赋值的等价缝）——
        var quest = new Quest.QuestManager { Name = "WiringQuestManager" };
        var classroom = new Node3D { Name = "WiringClassroom" };
        var track = new Node3D { Name = "WiringTrack" };
        var dorm = new Node3D { Name = "WiringDorm" };
        var canteen = new Node3D { Name = "WiringCanteen" };
        quest.ConfigureTargets(classroom, track, dorm, canteen);
        Check(quest.TargetsConfigured,
            "接线 QuestManager 四目标点全部注入 → TargetsConfigured（不再「未配置目标点，已跳过」）");
        quest.ConfigureTargets(classroom, track, null, canteen);
        Check(!quest.TargetsConfigured, "接线 QuestManager 缺一目标点即判未接线");
        quest.Free();
        classroom.Free();
        track.Free();
        dorm.Free();
        canteen.Free();

        // —— (3) PanelFactory 四态 ColorTint（源仓 Button 默认 ColorBlock）——
        var host = new Control { Name = "WiringTintHost" };
        AddChild(host);
        Button button = PanelFactory.MakeCenteredButton(host, "WiringTintButton", "样式",
            0f, 0f, 160f, 46f);

        Color normal = ((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor;
        Color highlight = ((StyleBoxFlat)button.GetThemeStylebox("hover")).BgColor;
        Color pressed = ((StyleBoxFlat)button.GetThemeStylebox("pressed")).BgColor;
        Color disabled = ((StyleBoxFlat)button.GetThemeStylebox("disabled")).BgColor;

        Check(Mathf.IsEqualApprox(normal.A, 0.14f) && Mathf.IsEqualApprox(normal.R, 1f),
            "接线 按钮 normal 底 = 源仓 Image 白 14%");
        Check(Mathf.IsEqualApprox(highlight.R, PanelFactory.TintHighlighted.R, 0.001f)
              && Mathf.IsEqualApprox(highlight.A, 0.14f),
            "接线 按钮 hover 底 = highlightedColor 0.9607843（乘 14%）");
        Check(Mathf.IsEqualApprox(pressed.R, PanelFactory.TintPressed.R, 0.001f)
              && Mathf.IsEqualApprox(pressed.A, 0.14f),
            "接线 按钮 pressed 底 = pressedColor 0.78431374");
        Check(Mathf.IsEqualApprox(disabled.G, PanelFactory.TintPressed.G, 0.001f)
              && Mathf.IsEqualApprox(disabled.A, 0.14f * PanelFactory.TintDisabledAlpha, 0.001f),
            "接线 按钮 disabled 底 = disabledColor alpha 0.5019608（乘 14%）");
        Check(button.GetThemeColor("font_color") == HudTheme.TextColor
              && Mathf.IsEqualApprox(PanelFactory.TintFadeDuration, 0.1f),
            "接线 文字色不参与 ColorTint（源仓 targetGraphic 仅 Image）+ 过渡 0.1s");

        // 过渡接线（0.1s 补间）：悬停后 hover 底色收敛到高亮值
        button.EmitSignal(Control.SignalName.MouseEntered);
        await WaitP1b(0.25f);
        Check(Mathf.IsEqualApprox(((StyleBoxFlat)button.GetThemeStylebox("hover")).BgColor.R,
                PanelFactory.TintHighlighted.R, 0.002f),
            "接线 hover 0.1s 补间收敛到高亮色");
        button.EmitSignal(Control.SignalName.MouseExited);
        await WaitP1b(0.25f);
        Check(Mathf.IsEqualApprox(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor.R, 1f, 0.002f)
              && Mathf.IsEqualApprox(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor.A, 0.14f, 0.002f),
            "接线 移出 0.1s 补间还原 normal 底");
        host.QueueFree();
        await WaitP1b(0.05f);
    }
}
