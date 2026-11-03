using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P1f A 块昼夜光照实拍验收（第 20 批）：窗口模式跑真实渲染，按
    /// 黎明/白昼/黄昏/深夜四时段各拍一张，验证雾、天空色、太阳角度与能量、
    /// 路灯分层、走廊灯分组、窗光分档的连续可辨变化。
    /// 触发：`godot --path <repo> -- --p1f-shot`（--p1e-shot 同款门控先例）。
    ///
    /// 驱动：TimeManager.AdvanceMinutes 逐分钟推到目标时刻（TimeChangedEvent →
    /// DayNightLighting.Refresh 分钟节拍）；雾密度经 EnvironmentManager 的
    /// delta*2 平滑插值，每拍前等 0.6s 收敛。玩家取 spike 场景南门站位
    /// （路灯分层按真实距离衰减——黎明/深夜近灯亮、远灯灭可辨）。
    /// </summary>
    public partial class P1fLightingScreenshot : Node
    {
        private const string DawnShotPath = "C:\\Users\\user\\TODO\\reports\\p1f-lighting-dawn-screenshot.png";
        private const string NoonShotPath = "C:\\Users\\user\\TODO\\reports\\p1f-lighting-noon-screenshot.png";
        private const string DuskShotPath = "C:\\Users\\user\\TODO\\reports\\p1f-lighting-dusk-screenshot.png";
        private const string NightShotPath = "C:\\Users\\user\\TODO\\reports\\p1f-lighting-night-screenshot.png";
        private const string FogParticleShotPath = "C:\\Users\\user\\TODO\\reports\\p1f-fogparticle-screenshot.png";

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p1f-shot")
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
            var game = new GameManager { Name = "P1fShotGameManager" };
            var clock = new TimeManager { Name = "P1fShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "P1fShotLighting" };
            var environment = new World.EnvironmentManager { Name = "P1fShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            // 首拍刷新 + 雾平滑起步（05:30 晨间过渡的初始态先跑一拍）
            await Wait(0.8f);

            // 雾粒子可见性（第 22 批；OSS-05 GPUFog→GPUParticles3D 重做，
            // Preprocess=10 挂树即满场——05:30 晨间光下拍摄不依赖时段推进）
            SaveShot(FogParticleShotPath);

            AdvanceTo(clock, 360);   // 黎明 06:00（过渡中段：太阳半强/晨雾/路灯仍亮）
            await Wait(0.6f);
            SaveShot(DawnShotPath);

            AdvanceTo(clock, 720);   // 白昼 12:00（太阳顶点/雾最淡/路灯熄）
            await Wait(0.6f);
            SaveShot(NoonShotPath);

            AdvanceTo(clock, 1140); // 黄昏 19:00（橙红渐暗/窗光起亮/路灯未到点）
            await Wait(0.6f);
            SaveShot(DuskShotPath);

            AdvanceTo(clock, 1380); // 深夜 23:00（路灯分层亮/走廊灯亮/宿舍窗亮/教学楼窗 22:30 已灭）
            await Wait(0.6f);
            SaveShot(NightShotPath);

            GetTree().Quit(0);
        }

        private static void AdvanceTo(TimeManager clock, int targetMinute)
        {
            int step = targetMinute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
        }

        private async Task Wait(float seconds)
        {
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        }

        private void SaveShot(string path)
        {
            var image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P1F_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P1F_SHOT_FAILED {err}");
        }
    }
}
