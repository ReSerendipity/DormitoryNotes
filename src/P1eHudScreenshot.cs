using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P1e HUD 渲染验证（第 12 批）：以窗口模式跑一次真实渲染并截图存 reports/。
    /// 触发：`godot --path <repo> -- --p1e-shot`（`--` 后的用户参数，P1c 盘点口径的
    /// 既有 GUI 截图手段；headless 无渲染表面不适用本工具）。
    ///
    /// 鼠标注记：窗口模式下 spike 的 FirstPersonController 会捕获鼠标（P0 老问题，
    /// ui_cancel 可释放）——截图取的是视口纹理，不受捕获影响；进程退出即释放，
    /// 全程无需人工干预。HUD 数据源：构造 GameManager+TimeManager 进入 Playing
    /// （HUDManager 的可见性门禁），并对全部六件发布一轮演示事件让 QuestPanel/
    /// DistanceIndicator/NoticePanel/InteractionPrompt 都可见，验证「文本非方块、
    /// 控件未出屏、无重叠」。
    /// </summary>
    public partial class P1eHudScreenshot : Node
    {
        private const string ShotPath = "C:\\Users\\user\\TODO\\reports\\p1e-hud-screenshot.png";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p1e-shot")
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
            // 数据源：进 Playing 才开 HUD 可见性门
            var game = new GameManager { Name = "P1eShotGameManager" };
            var clock = new TimeManager { Name = "P1eShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);

            // 演示事件：让常驻隐藏的三件（alpha 初始 0）在截图里可见
            EventBus.Publish(new QuestStartedEvent("任务目标",
                "赶在早自习前到达教室 (0/1)", "教学楼入口", isFake: false));
            EventBus.Publish(new QuestProgressedEvent("教学楼入口", 13f, withinDisplayRange: true));
            EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
            EventBus.Publish(new NoticeEvent("巡考老师从前门进来了，别东张西望。"));
            EventBus.Publish(new StaminaChangedEvent(86f, 62f));
            EventBus.Publish(new BatteryChangedEvent(70f, 55f, true));

            // 等布局/字体/Tween 首帧稳定
            await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);

            var image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(ShotPath);
            GD.Print(err == Error.Ok
                ? $"P1E_SHOT_SAVED {ShotPath} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P1E_SHOT_FAILED {err}");

            GetTree().Quit(0);
        }
    }
}
