using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// P9-7（2026-11-18 拍板）：默认高档；实测平均低于 45 fps 时自动降中档并记录。
    /// 仅在正常 GUI 启动（无 `--` 用户参数、非 headless）时运行，避免污染审计/截图/
    /// 自检基线；跳过前 2.5s（着色器编译/首帧抖动），再取 3s 平均。
    /// 降档只重写环境/太阳的画质项，不改雾密度基线/天空数值。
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
            if (average >= MinimumAverageFps)
            {
                GD.Print($"[P9] quality=High average={average:F1}fps (>=45)");
                return;
            }

            if (VisualQualitySettings.Current == VisualQuality.Low)
                return;

            VisualQualitySettings.Current = VisualQuality.Medium;
            var worldEnv = GetTree().Root.FindChild("WorldEnvironment", true, false)
                as WorldEnvironment;
            var sun = GetTree().Root.FindChild("SunLight", true, false) as DirectionalLight3D;
            if (worldEnv?.Environment is Environment environment)
                VisualQualitySettings.ApplyEnvironment(environment);
            if (sun != null)
                VisualQualitySettings.ApplySun(sun);

            GD.Print($"[P9] auto quality=Medium average={average:F1}fps (<45), " +
                     "SSIL/体积雾关闭、阴影距离收到 55m");
        }
    }
}
