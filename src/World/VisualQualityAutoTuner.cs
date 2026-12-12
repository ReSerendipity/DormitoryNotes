using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// P9-7 画质提示器（2026-12-07 HQ-10：只提示、不自动改档）。
    /// PC 默认 Medium；玩家在设置面板选 Low/Medium/High，本节点不再写
    /// <see cref="VisualQualitySettings.Current"/>，也不改渲染比例。
    /// 进入 Playing 后预热 2.5s，再取 3s 平均；低于 45 fps 只发一次
    /// 「可在设置中降低画质」提示，避免自动降档覆盖玩家选择。
    /// </summary>
    public partial class VisualQualityAutoTuner : Node
    {
        private const double WarmupSeconds = 2.5;
        private const double SampleSeconds = 3.0;
        private const double MinimumAverageFps = 45.0;

        private double _elapsed;
        private double _sampleTime;
        private double _sum;
        private int _samples;
        private bool _done;

        public override void _Process(double delta)
        {
            if (_done)
                return;

            // 主菜单/暂停/对话的帧率不代表游戏内负载；离开 Playing 时重新预热。
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
            {
                ResetSampling();
                return;
            }

            _elapsed += delta;
            if (_elapsed < WarmupSeconds)
                return;

            _sampleTime += delta;
            _sum += Engine.GetFramesPerSecond();
            _samples++;

            if (_sampleTime < SampleSeconds)
                return;

            _done = true;
            double average = _samples > 0 ? _sum / _samples : 0.0;
            VisualQuality quality = VisualQualitySettings.Current;
            if (average >= MinimumAverageFps)
            {
                GD.Print($"[P9] quality={quality} average={average:F1}fps (>=45, player-selected)");
                return;
            }

            GD.Print($"[P9] quality={quality} average={average:F1}fps (<45, player-selected; " +
                     "auto downgrade disabled)");
            EventBus.Publish(new NoticeEvent("帧率偏低，可在设置中降低画质。"));
        }

        private void ResetSampling()
        {
            _elapsed = 0;
            _sampleTime = 0;
            _sum = 0;
            _samples = 0;
        }
    }
}
