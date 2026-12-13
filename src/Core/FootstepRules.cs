using System;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// CTL-02 脚步/步态纯逻辑（2026-12-13）：
    /// - 每走多少米落一脚（走/蹲 0.45m、跑 0.88m，取自 clip 实测步幅）；
    /// - 音量随档位/速度；
    /// - 播放倍率按「真实速度 ÷ clip 地速」反解，支撑相滑移 = 0 的数学条件；
    /// - 支撑相滑移的量化式（P1A/报告共用同一口径）。
    /// 不碰 Godot 节点，xUnit 可直测。
    /// </summary>
    public static class FootstepRules
    {
        /// <summary>停步/极慢速不落脚步（与 PlayerAvatar 的 idle 阈值 0.12 同口径）。</summary>
        public const float MinSpeed = 0.12f;

        /// <summary>走/蹲一步 0.45m（WalkCycleMeters 0.9 / 2）。</summary>
        public const float WalkStepMeters = 0.45f;

        /// <summary>跑一步 0.88m（HQ run clip 实测单脚行程）。</summary>
        public const float RunStepMeters = 0.88f;

        /// <summary>蹲行步幅被蹲姿压到 0.45m（HQ 实测）。</summary>
        public const float CrouchStepMeters = 0.45f;

        /// <summary>跑姿播放倍率上限：3.2m/s ÷ 0.88m/s = 3.64，取 3.7 留 2% 余量。</summary>
        public const float RunGaitMaxScale = 3.7f;

        public static FootstepKind KindFor(bool crouching, bool running)
        {
            if (crouching)
                return FootstepKind.Crouch;
            return running ? FootstepKind.Run : FootstepKind.Walk;
        }

        public static float StepMetersFor(bool crouching, bool running)
        {
            if (crouching)
                return CrouchStepMeters;
            return running ? RunStepMeters : WalkStepMeters;
        }

        /// <summary>单次脚步音量（0..1）：蹲行最轻，跑步最重；落地按下落速度加。</summary>
        public static float VolumeFor(FootstepKind kind, float speed)
        {
            float speedFactor = Math.Clamp(speed / 3.2f, 0f, 1f);
            return kind switch
            {
                FootstepKind.Walk => 0.28f + speedFactor * 0.10f,
                FootstepKind.Run => 0.46f + speedFactor * 0.12f,
                FootstepKind.Crouch => 0.16f + speedFactor * 0.06f,
                FootstepKind.Jump => 0.32f,
                FootstepKind.Land => 0.42f + speedFactor * 0.28f,
                _ => 0.3f,
            };
        }

        /// <summary>
        /// 按地速反解动画播放倍率。speed 小于停步阈值返回 0；
        /// clipGroundSpeed 非法时回 min。
        /// </summary>
        public static float PlaybackScale(float speed, float clipGroundSpeed, float min, float max)
        {
            if (speed < MinSpeed || clipGroundSpeed <= 0.001f)
                return 0f;

            return Math.Clamp(speed / clipGroundSpeed, min, max);
        }

        /// <summary>
        /// 支撑相滑移（m/s）：真实速度与「clip 地速 × 播放倍率」之差。
        /// 播放倍率按 speed/clipGroundSpeed 反解时恒为 0；被上限截断才出现正值。
        /// </summary>
        public static float SupportSlip(float speed, float clipGroundSpeed, float scale)
        {
            return Math.Max(0f, Math.Abs(speed) - clipGroundSpeed * Math.Abs(scale));
        }

        /// <summary>
        /// 一次位移窗口应落几脚（余量留在 accumulator 里，不丢小数）。
        /// </summary>
        public static int StepsIn(float meters, float stepMeters)
        {
            if (meters <= 0f || stepMeters <= 0.001f)
                return 0;

            return (int)Math.Floor(meters / stepMeters);
        }
    }
}
