using System.Collections.Generic;
using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// DLG-03 对话机位实拍（dev-only）。
/// `--dlg03-shot`：单张，优先院内真实 NPC（Kenney→具名 NPC），否则在空地放受控说话人。
/// `--dlg03-five`：宿舍 203 / 校门 / 教室 / 2F 走廊 / 夜 五个场景各出一张，
/// 走真实 StartDialogue(npc, focusNode) 路径，用来验「双人越肩」在五种空间里都不穿模。
/// 触发示例：`godot --path . -- --dlg03-five`。不参与 P1A/发布包。
/// </summary>
public partial class Dlg03Shot : Node
{
    private TimeManager _clock = null!;
    private FirstPersonController _player = null!;
    private NPC.DialogueSystem _dialogue = null!;

    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--dlg03-shot" || arg == "--dlg03-five")
                return true;
        }
        return false;
    }

    private static bool FiveShots()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--dlg03-five")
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
        var game = new GameManager { Name = "Dlg03GameManager" };
        _clock = new TimeManager { Name = "Dlg03Clock" };
        AddChild(game);
        AddChild(_clock);
        game.StartNewGame();
        game.ChangeState(GameState.Playing);

        AddChild(new World.DayNightLighting { Name = "Dlg03Lighting" });
        AddChild(new World.EnvironmentManager { Name = "Dlg03Environment" });

        _player = GetNode<FirstPersonController>("../Player");
        _player.SetThirdPerson(true);

        _dialogue = NPC.DialogueSystem.Instance ?? new NPC.DialogueSystem { Name = "Dlg03Dialogue" };
        if (_dialogue.GetParent() == null)
            AddChild(_dialogue);

        if (FiveShots())
        {
            await FiveLocations();
            GetTree().Quit(0);
            return;
        }

        await SingleShot();
        GetTree().Quit(0);
    }

    private async Task SingleShot()
    {
        bool indoor = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--dlg03-indoor") >= 0;
        Node3D focus;
        Core.Data.NPCData npc;
        var npcNode = indoor ? null : GetTree().Root.FindChild("NPC_Roommate_B", true, false)
            as NPC.NpcDialogueInteractable;
        if (npcNode?.NpcData != null)
        {
            Vector3 npcRoot = npcNode.GlobalPosition;
            _player.ApplySave(new Vector3(npcRoot.X, 0.85f, npcRoot.Z + 2.40f), 180f);
            focus = npcNode;
            npc = npcNode.NpcData;
        }
        else
        {
            focus = AddSpeaker(new Vector3(0f, 0.85f, -67.40f), 90f, 0);
            npc = MakeNpc();
            _player.ApplySave(new Vector3(0f, 0.85f, -66.00f), 0f);
        }

        await Capture("p1e-dialogue-camera.png");
    }

    private async Task FiveLocations()
    {
        // 1) 宿舍 203：09:02，玩家站在床脚，周远在床边——小房间里机位夹到 1.55m。
        await Shot(542, new Vector3(23.20f, 3.85f, -86.00f), 0f,
            new Vector3(23.20f, 3.85f, -87.60f), 180f, 0, "dlg03-dorm-0902.png");

        // 2) 校门：09:12，进门主路上正面相对——开阔地走满 2.25m 越肩。
        await Shot(552, new Vector3(0f, 0.85f, 8.60f), 0f,
            new Vector3(0f, 0.85f, 6.20f), 180f, 1, "dlg03-gate-0912.png");

        // 3) 教室：09:22，讲台前——桌椅密集，验相机不顶进课桌。
        await Shot(562, new Vector3(-19.20f, 0.85f, -57.20f), 90f,
            new Vector3(-21.20f, 0.85f, -57.20f), 270f, 2, "dlg03-class-0922.png");

        // 4) 2F 走廊：12:10，走廊西段——墙距 2.4m，验窄通道不穿墙。
        await Shot(730, new Vector3(12.60f, 3.95f, -83.00f), 90f,
            new Vector3(10.40f, 4.05f, -83.00f), 270f, 3, "dlg03-hall-1210.png");

        // 5) 夜：21:05，校门路灯下——验夜景曝光下脸仍可读。
        await Shot(1265, new Vector3(0f, 0.85f, 8.60f), 0f,
            new Vector3(0f, 0.85f, 6.20f), 180f, 4, "dlg03-night-2105.png", fillLight: true);
        GD.Print("DLG03_FIVE_PASS shots=5");
    }

    private async Task Shot(int minute, Vector3 playerPos, float playerYaw,
        Vector3 speakerPos, float speakerYaw, int variant, string fileName,
        bool fillLight = false)
    {
        if (_dialogue.IsActive)
            _dialogue.RequestFarewell();
        await Wait(0.35f);

        int step = minute - _clock.CurrentTime;
        if (step > 0)
            _clock.AdvanceMinutes(step);

        _player.ApplySave(playerPos, playerYaw);
        // 朝向相机而不是朝向玩家：模型自身朝 -X（yaw 0），要正脸入镜就按
        // 「NPC→相机」的水平向量反解 yaw = atan2(dz, -dx)。
        var focus = AddSpeaker(speakerPos, FaceCameraYaw(playerPos, speakerPos), variant);
        if (fillLight)
        {
            // 夜景校门这一段路灯照不到 NPC 正脸，取证夹具补一盏 4m 暖光（不进发布包）。
            focus.AddChild(new OmniLight3D
            {
                Name = "Dlg03Fill",
                Position = new Vector3(-0.55f, 0.62f, 0f),
                LightColor = new Color(1f, 0.86f, 0.68f),
                LightEnergy = 1.6f,
                OmniRange = 3.5f,
            });
        }
        await Wait(0.55f);

        _dialogue.StartDialogue(MakeNpc(), focus);
        await Wait(0.90f);
        await Capture(fileName);
        _dialogue.RequestFarewell();
        await Wait(0.35f);
        focus.QueueFree();
    }

    private static float FaceCameraYaw(Vector3 playerPos, Vector3 speakerPos)
    {
        var (camera, _) = Player.DialogueCameraRules.Frame(
            playerPos - Vector3.Up * 0.85f, speakerPos - Vector3.Up * 0.85f);
        Vector3 d = camera - speakerPos;
        return Mathf.RadToDeg(Mathf.Atan2(d.Z, -d.X));
    }

    private Node3D AddSpeaker(Vector3 position, float yaw, int variant)
    {
        var speaker = new Node3D { Name = "Dlg03Speaker", Position = position, RotationDegrees = new Vector3(0f, yaw, 0f) };
        AddChild(speaker);
        var packed = ResourceLoader.Load<PackedScene>(
            "res://assets/art/models/npc/npc_lod_v1.glb");
        if (packed != null)
        {
            var model = packed.Instantiate<Node3D>();
            model.Name = "Dlg03SpeakerModel";
            model.Position = new Vector3(0f, -0.85f, 0f);
            speaker.AddChild(model);
            model.Scale = Vector3.One * 1.22f; // npc_lod_v1 原生 1.39m → 目标 1.70m
            NPC.NpcRiggedVisual.Apply(model, variant);
            var anim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            if (anim != null && anim.HasAnimation("idle"))
                anim.Play("idle");
        }
        else
        {
            speaker.AddChild(new MeshInstance3D
            {
                Name = "Body",
                Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.45f },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.62f, 0.66f, 0.72f),
                    Roughness = 0.9f,
                },
            });
        }
        return speaker;
    }

    private async Task Capture(string fileName)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = GetViewport().GetTexture().GetImage();
        string path = ReportPaths.ShotFile(fileName);
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"DLG03_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"DLG03_SHOT_FAILED {fileName} {err}");
    }

    private async Task Wait(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    private static Core.Data.NPCData MakeNpc()
    {
        var npc = new Core.Data.NPCData { NpcId = "dlg03_speaker", DisplayName = "周远" };
        var script = new Core.Data.DialogueData { DialogueId = "dlg_dlg03_speaker" };
        script.Lines.Add(Core.Data.ContentDrafts.Line("l1", "周远",
            "他把名单折回袖子里，声音压得很低：「今晚熄灯以后别急着睡。走廊尽头那扇门要是响了三下，你先别应声。」",
            "l2"));
        var line2 = Core.Data.ContentDrafts.Line("l2", "周远",
            "等我把手电递给你，我们再一起过去看。");
        line2.Choices.Add(new Core.Data.DialogueChoiceData
        {
            Label = "好", NextLineId = "l3", TrustDelta = 5,
        });
        script.Lines.Add(line2);
        script.Lines.Add(Core.Data.ContentDrafts.Line("l3", "",
            "他点点头，先回床那边去了。"));
        npc.DefaultDialogue = script;
        return npc;
    }
}
