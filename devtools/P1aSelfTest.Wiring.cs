using System.Threading.Tasks;
using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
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

        // 交付前验收缺陷 1 回归：运行时角色必须参与存档收集与读档复位。
        // 此前运行时是 FirstPersonController（未挂 PlayerController），
        // CollectSave 无人写 PlayerPosition，存档里恒为 (0,0,0)。
        var saveProbe = new SaveData();
        EventBus.Publish(new CollectSaveEvent(saveProbe));
        Check(saveProbe.PlayerPosition.ToVector3().DistanceTo(temp.GlobalPosition) < 0.01f
              && Mathf.IsEqualApprox(saveProbe.PlayerRotationY, temp.RotationDegrees.Y),
            "接线 运行时角色 CollectSave 写入实时坐标/朝向（缺陷 1 回归）");
        temp.ApplySave(new Vector3(3f, 1f, 5f), 90f);
        Check(temp.Position.DistanceTo(new Vector3(3f, 1f, 5f)) < 0.01f
              && Mathf.IsEqualApprox(temp.RotationDegrees.Y, 90f),
            "接线 运行时角色 ApplySave 复位坐标/朝向（缺陷 1 回归）");

        RemoveChild(temp);
        temp.Free();
        Check(!SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _),
            "接线 FirstPersonController._ExitTree 注销 PlayerKey");
        if (prior != null)
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, prior);

        // —— (1b) 运行时蹲伏（B1：源仓 PlayerController.HandleCrouch 逐值直译到 spike 角色）——
        bool priorDrive = spikePlayer.SelfTestDrive;
        Vector2 priorMove = spikePlayer.SelfTestMoveInput;
        spikePlayer.SelfTestDrive = true;
        spikePlayer.SelfTestMoveInput = Vector2.Zero;
        Camera3D playerCamera = spikePlayer.GetNode<Camera3D>("Camera3D");
        CollisionShape3D? playerShape = null;
        foreach (Node child in spikePlayer.GetChildren())
        {
            if (child is CollisionShape3D shape) { playerShape = shape; break; }
        }
        float standCameraY = playerCamera.Position.Y;
        float standShapeHeight = ((CapsuleShape3D?)playerShape?.Shape)?.Height ?? -1f;

        var postureLog = new List<bool>();
        void OnPosture(PlayerPostureChangedEvent e) => postureLog.Add(e.Crouching);
        EventBus.Subscribe<PlayerPostureChangedEvent>(OnPosture);

        Check(!spikePlayer.IsCrouching, "接线 蹲伏前置：站立");
        spikePlayer.SelfTestCrouchEdge = true;
        await WaitP1b(0.5f);
        Check(spikePlayer.IsCrouching, "接线 C 键沿 → IsCrouching（源仓蹲伏状态机，速度档 1.5）");
        Check(postureLog.Count > 0 && postureLog[^1],
            "接线 蹲伏广播 PlayerPostureChangedEvent(true)（巡查员发现距离据此缩放）");
        Check(playerCamera.Position.Y < standCameraY - 0.6f,
            $"接线 蹲伏视点下降：{playerCamera.Position.Y:F3}（源仓 1.7→0.9 的 0.8m 直译）");
        Check(playerShape != null
              && Mathf.IsEqualApprox(((CapsuleShape3D)playerShape.Shape).Height, 0.9f, 0.01f)
              && Mathf.IsEqualApprox(playerShape.Position.Y, -0.4f, 0.01f),
            "接线 蹲伏碰撞胶囊 1.7→0.9 且脚底贴地（中心下移 0.4）");

        spikePlayer.SelfTestCrouchEdge = true;
        await WaitP1b(0.5f);
        EventBus.Unsubscribe<PlayerPostureChangedEvent>(OnPosture);
        Check(!spikePlayer.IsCrouching && postureLog.Count >= 2 && !postureLog[^1],
            "接线 再按 C 起身 → IsCrouching=false + 广播 false");
        Check(Mathf.Abs(playerCamera.Position.Y - standCameraY) < 0.05f
              && playerShape != null
              && Mathf.IsEqualApprox(((CapsuleShape3D)playerShape.Shape).Height, standShapeHeight, 0.01f)
              && Mathf.IsEqualApprox(playerShape.Position.Y, 0f, 0.01f),
            "接线 起身后视点/胶囊完全还原（可重复蹲起）");
        spikePlayer.SelfTestDrive = priorDrive;
        spikePlayer.SelfTestMoveInput = priorMove;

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
        // B5：Godot 默认会在 hover/pressed/focus/disabled 换字体色（0.92→1.0），
        // 造成「菜单悬停变亮 +2.3%」而与源仓 ColorTint 语义相反；六档必须钉回同一文字色。
        bool fontStatesFixed = true;
        foreach (string slot in new[]
                 {
                     "font_color", "font_hover_color", "font_pressed_color",
                     "font_hover_pressed_color", "font_focus_color", "font_disabled_color",
                 })
        {
            fontStatesFixed &= button.GetThemeColor(slot) == HudTheme.TextColor;
        }
        Check(fontStatesFixed,
            "接线 六档文字色均为 TextColor（悬停/按下/聚焦/禁用不换色，源仓文字不参与 ColorTint）");
        Check(button.GetThemeStylebox("focus") is StyleBoxEmpty,
            "接线 聚焦态空描边（源仓四态无 outline，避免点击后常驻提亮）");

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
