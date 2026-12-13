using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// DLG-03 对话机位实拍（dev-only）：把玩家放在 203、在门前放一个说话人节点，
/// 走真实 StartDialogue(npc, focusNode) 路径，截一张双人机位图。
/// 触发：`godot --path . -- --dlg03-shot`；不参与 P1A/发布包。
/// </summary>
public partial class Dlg03Shot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--dlg03-shot")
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
        var clock = new TimeManager { Name = "Dlg03Clock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();
        game.ChangeState(GameState.Playing);

        var lighting = new World.DayNightLighting { Name = "Dlg03Lighting" };
        var environment = new World.EnvironmentManager { Name = "Dlg03Environment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");

        // 优先用院内真实 NPC（Kenney 模型 + 真实台词）；找不到再退回胶囊占位。
        Node3D focus;
        Core.Data.NPCData npc;
        var npcNode = GetTree().Root.FindChild("NPC_Roommate_A", true, false)
            as NPC.NpcDialogueInteractable;
        if (npcNode?.NpcData != null)
        {
            Vector3 npcRoot = npcNode.GlobalPosition;
            player.ApplySave(new Vector3(npcRoot.X, 0.85f, npcRoot.Z + 2.40f), 0f);
            focus = npcNode;
            npc = npcNode.NpcData;
        }
        else
        {
            player.ApplySave(new Vector3(23.20f, 3.85f, -87.40f), 180f);
            var speaker = new Node3D
            {
                Name = "Dlg03Speaker",
                Position = new Vector3(23.20f, 3.85f, -85.00f),
            };
            AddChild(speaker);
            speaker.AddChild(new MeshInstance3D
            {
                Name = "Body",
                Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.45f },
                Position = new Vector3(0f, 0.725f, 0f),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.62f, 0.66f, 0.72f),
                    Roughness = 0.9f,
                },
            });
            focus = speaker;
            npc = MakeNpc();
        }

        player.SetThirdPerson(true);

        var dialogue = NPC.DialogueSystem.Instance;
        if (dialogue == null)
        {
            dialogue = new NPC.DialogueSystem { Name = "Dlg03Dialogue" };
            AddChild(dialogue);
        }

        dialogue.StartDialogue(npc, focus);
        await ToSignal(GetTree().CreateTimer(1.0f), SceneTreeTimer.SignalName.Timeout);

        var image = GetViewport().GetTexture().GetImage();
        string path = ReportPaths.ShotFile("p1e-dialogue-camera.png");
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"DLG03_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"DLG03_SHOT_FAILED {err}");

        dialogue.RequestFarewell();
        await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(0);
    }

    private static Core.Data.NPCData MakeNpc()
    {
        var npc = new Core.Data.NPCData { NpcId = "dlg03_speaker", DisplayName = "周远" };
        var script = new Core.Data.DialogueData { DialogueId = "dlg_dlg03_speaker" };
        script.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l1",
            Text = "他把名单折回袖子里，声音压得很低：「今晚熄灯以后别急着睡。走廊尽头那扇门要是响了三下，你先别应声。」",
            NextLineId = "l2",
        });
        var line2 = new Core.Data.DialogueLineData
        {
            LineId = "l2",
            Text = "「等我把手电递给你，我们再一起过去看。」",
        };
        line2.Choices.Add(new Core.Data.DialogueChoiceData
        {
            Label = "好", NextLineId = "l3", TrustDelta = 5,
        });
        script.Lines.Add(line2);
        script.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l3", Text = "他点点头，先回床那边去了。", NextLineId = "",
        });
        npc.DefaultDialogue = script;
        return npc;
    }
}
