namespace DormitoryNotes.Player
{
    /// <summary>
    /// 蹲姿规格（M7BP/M7BR 的取证数值，M7BZ 抽成纯常量并补单测）。
    /// PlayerAvatar 的私有常量直接指向这里，运行期行为一字未改；
    /// 抽出来的目的只有一个：让 tests/CrouchPoseTests.cs 锁住「40°/80°、10°/6°、10°/70°」
    /// 这组经过 A/B 取证的数字，后续调姿态时若悄悄改掉，单测先红。
    ///
    /// 口径（M7BP 取证，`--p22-crouch` 打印膝角/踝高/头高）：
    /// 大腿前摆 40°、小腿回折 80° → 实测膝角 78°、头高 1.103m、最低脚踝钉在 0.108m；
    /// 脊柱 10°+6° 是让上身跟着下沉、不僵成一块板；收臂 10°+70° 绕**骨架** −X
    /// （左右臂局部轴不镜像，M7BR 的坑）。
    /// </summary>
    public static class CrouchPose
    {
        /// <summary>蹲/站过渡速度（每秒 blend 比例，6 = 约 0.17s 到位）。</summary>
        public const float BlendSpeed = 6f;

        /// <summary>大腿绕局部 X 前摆角（度）。</summary>
        public const float ThighDeg = 40f;

        /// <summary>小腿回折角（度）。</summary>
        public const float KneeDeg = 80f;

        /// <summary>落踝补偿的插值速度（每秒，14 = 站起时脚不会「弹」一下）。</summary>
        public const float LiftSpeed = 14f;

        /// <summary>脊柱前倾（度）。</summary>
        public const float SpineDeg = 10f;

        /// <summary>上段脊柱前倾（度）。</summary>
        public const float Spine1Deg = 6f;

        /// <summary>蹲行收臂：上臂前摆（度，绕骨架 −X）。</summary>
        public const float UpperArmDeg = 10f;

        /// <summary>蹲行收臂：肘部回折（度）。</summary>
        public const float ElbowDeg = 70f;
    }
}
