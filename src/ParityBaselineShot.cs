using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// WO-00 视觉对标基线：全校 10 个固定机位，一次进程出图，供与参考图并排对照。
/// 触发：`godot --path . -- --parity-shot`；图落 reports/parity-*.png。
/// 只移动玩家/相机与推进时钟，不改场景内容；每张图打印 dc 与图元数。
/// </summary>
public partial class ParityBaselineShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--parity-shot")
                return true;
        }
        return false;
    }

    public override void _Ready()
    {
        _ = Run();
    }

    private async Task Run()
    {
        GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
        TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
        if (game == null)
        {
            game = new GameManager { Name = "ParityGameManager" };
            AddChild(game);
        }
        if (clock == null)
        {
            clock = new TimeManager { Name = "ParityClock" };
            AddChild(clock);
        }
        game.StartNewGame();

        if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
            AddChild(new World.DayNightLighting { Name = "ParityLighting" });
        if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
            AddChild(new World.EnvironmentManager { Name = "ParityEnvironment" });

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D camera = player.GetNode<Camera3D>("Camera3D");
        PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");

        // 时钟只能向前推进（TimeManager.AdvanceMinutes 无回退），所以固定机位按时间升序拍：
        // 09:00 → 09:14 → 12:00 → 17:30 → 17:50 → 21:00，避免「后面的白天机位实际停在黄昏」。
        // 1) 校门正视（刻字/铁门/门卫；与参考同一侧，读「第一中学」）
        await Shoot(clock, player, camera, 540, new Vector3(-2f, 1.7f, 16f), 0f, 0.03f,
            "parity-gate-front-0900.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 2) 教学楼南立面
        await Shoot(clock, player, camera, 540, new Vector3(-14f, 1.7f, -34f), 0f, 0.10f,
            "parity-teach-facade-0900.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 3) 宿舍 203（门内向北）
        await Shoot(clock, player, camera, 540, new Vector3(23.2f, 3.85f, -85.1f), 0f, 0.02f,
            "parity-dorm-203-0900.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 4) 教室（后排向北）
        await Shoot(clock, player, camera, 554, new Vector3(-22.4f, 0.85f, -55.1f), 0f, 0.02f,
            "parity-classroom-0914.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 5) 食堂打饭窗口（西侧向东看）
        await Shoot(clock, player, camera, 720, new Vector3(8.2f, 1.7f, -49f), -90f, 0.0f,
            "parity-canteen-window-1200.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 6) 操场黄昏
        await Shoot(clock, player, camera, 1050, new Vector3(-36f, 1.7f, -8f), 0f, 0.03f,
            "parity-playground-1730.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 7) 湖面黄昏
        await Shoot(clock, player, camera, 1050, new Vector3(-6f, 1.7f, -84f), 0f, 0.02f,
            "parity-lake-1730.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 8) 参考图同构：黄昏越肩（主角左、校门右、教学楼在中）
        await Shoot(clock, player, camera, 1070, new Vector3(-2f, 0.85f, 9f), 0f, 0.20f,
            "parity-gate-over-shoulder-dusk.png", thirdPerson: true, showHud: true, avatar: avatar);

        // 9) 主干道黄昏（树/路灯/路面）
        await Shoot(clock, player, camera, 1070, new Vector3(-2f, 1.7f, -2f), 0f, 0.04f,
            "parity-main-road-dusk.png", thirdPerson: false, showHud: false, avatar: avatar);

        // 10) 夜景校门（门灯/窗光）
        await Shoot(clock, player, camera, 1260, new Vector3(-2f, 1.7f, 16f), 0f, 0.03f,
            "parity-night-gate-2100.png", thirdPerson: false, showHud: false, avatar: avatar);

        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName,
        bool thirdPerson, bool showHud, PlayerAvatar? avatar)
    {
        int step = minute - clock.CurrentTime;
        if (step > 0)
            clock.AdvanceMinutes(step);

        player.SetThirdPerson(thirdPerson);
        if (thirdPerson && avatar != null)
            avatar.ApplyEvidenceWalkPose(1.15f);

        player.ProbeTeleport(position, yaw);
        camera.Rotation = new Vector3(pitch, 0f, 0f);

        await Settle();
        HideDebugChrome();

        if (showHud)
            PrepareReferenceHud();
        else if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
            hud.Visible = false;

        await ToSignal(GetTree().CreateTimer(0.22f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SaveShot(fileName);

        if (thirdPerson && avatar != null)
        {
            avatar.ClearEvidenceWalkPose();
            player.SetThirdPerson(false);
        }
    }

    private void PrepareReferenceHud()
    {
        Node root = GetTree().Root;
        if (root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
            hud.Visible = true;
        if (root.FindChild("HudAutoFade", true, false) is DormitoryNotes.UI.HudAutoFade fade)
            fade.Poke();
        HideDebugChrome();

        if (root.FindChild("QuestPanel", true, false) is DormitoryNotes.UI.QuestPanel questPanel)
            questPanel.Show("返校", "同迁教学楼 · 181m", false);

        if (root.FindChild("TopLeft", true, false) is Control topLeft)
        {
            foreach (string name in new[] { "TimeDisplay", "DayDisplay", "PeriodDisplay" })
                if (topLeft.GetNodeOrNull<Control>(name) is { } c)
                    c.Visible = false;
        }
        if (root.FindChild("TopRight", true, false) is Control topRight)
        {
            foreach (string name in new[] { "SanityText", "StaminaTextTop", "BatteryText" })
                if (topRight.GetNodeOrNull<Control>(name) is { } c)
                    c.Visible = false;
            if (topRight.GetNodeOrNull<Control>("StatusBack") is { } sb)
                sb.Visible = false;
        }
        if (root.FindChild("QuestPanel", true, false) is DormitoryNotes.UI.QuestPanel qp
            && qp.GetNodeOrNull<Control>("Background") is { } questBg)
            questBg.Visible = false;
    }

    private void HideDebugChrome()
    {
        Node root = GetTree().Root;
        if (root.FindChild("DebugOverlay", true, false) is CanvasLayer overlay)
            overlay.Visible = false;
        if (root.FindChild("NoticePanel", true, false) is Control notice)
            notice.Visible = false;
        if (root.FindChild("InteractionPrompt", true, false) is Control prompt)
            prompt.Visible = false;
        if (root.FindChild("GuardRoom", true, false) is Node3D guardRoom)
            guardRoom.Visible = false;
        if (root.FindChild("AnnouncementBoard", true, false) is Node3D board)
            board.Visible = false;
    }

    private async Task Settle()
    {
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void SaveShot(string fileName)
    {
        string path = ReportPaths.ShotFile(fileName);
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int dc = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        long prims = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
        GD.Print(err == Error.Ok
            ? $"PARITY_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} dc={dc} prims={prims}"
            : $"PARITY_SHOT_FAILED {path} {err}");
    }
}
