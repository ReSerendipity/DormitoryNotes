using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Quest;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// 三块信息面板的 GUI 自检实拍：`--ui-panels-shot`。
    /// 只建 HUD/面板，不依赖校园世界；依次打开 M 地图、J 任务、F1 操作说明并截图。
    /// </summary>
    public partial class UiPanelsShot : Node
    {
        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--ui-panels-shot")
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
            var game = new GameManager { Name = "UiPanelsShotGameManager" };
            AddChild(game);
            game.StartNewGame();

            HudCanvasBuilder.Build(this);
            var panels = GetNode<CanvasLayer>("PanelsCanvas");

            var quest = new QuestManager { Name = "UiPanelsShotQuest" };
            AddChild(quest);

            var map = new MapPanel { Name = "MapPanelNode" };
            map.Build(panels, quest);
            var questLog = new QuestLogPanel { Name = "QuestLogPanelNode" };
            questLog.Build(panels, quest);
            var help = new HelpPanel { Name = "HelpPanelNode" };
            help.Build(panels);

            string prefix = "";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--shot-prefix="))
                    prefix = arg.Substring("--shot-prefix=".Length);
            }

            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            await Shot(map, prefix + "_check-map.png");
            await Shot(questLog, prefix + "_check-quest.png");
            await Shot(help, prefix + "_check-help.png");

            GetTree().Quit(0);
        }

        private async Task Shot(InfoOverlayPanel panel, string fileName)
        {
            panel.Open();
            await ToSignal(GetTree().CreateTimer(0.45), SceneTreeTimer.SignalName.Timeout);
            Image image = GetViewport().GetTexture().GetImage();
            string path = ReportPaths.ShotFile(fileName);
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--shot-dir="))
                {
                    string dir = arg.Substring("--shot-dir=".Length);
                    System.IO.Directory.CreateDirectory(dir);
                    path = System.IO.Path.Combine(dir, fileName);
                }
            }
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"UI_PANEL_SHOT_SAVED {fileName}"
                : $"UI_PANEL_SHOT_FAILED {fileName} {err}");
            panel.Close();
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
        }
    }
}
