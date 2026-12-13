namespace DormitoryNotes.Player
{
    /// <summary>
    /// 移动纯逻辑判据（P1b 第 8 批，自 Unity PlayerController 抽出的纯函数，
    /// P1a GameFlowRules 先例）。跳跃初速度换算与三档速度选择逐字对齐源仓
    /// GetCurrentSpeed 与 Awake 的 v=sqrt(2*g*h)；速度值不作硬编码，
    /// 由调用方传入（源仓为 [SerializeField] 可调，Godot 侧 [Export]）。
    /// xUnit 直测见 tests/LocomotionRulesTests.cs。
    /// </summary>
    public static class LocomotionRules
    {
        /// <summary>
        /// 由重力与目标跳跃高度换算起跳初速度（源仓 Awake：v = sqrt(2*|g|*h)，
        /// _gravity 为负值故取绝对值）。Mathf.Sqrt 为纯托管实现，可进引擎外宿主。
        /// </summary>
        public static float JumpVelocityFor(float gravity, float jumpHeight)
        {
            return Godot.Mathf.Sqrt(2f * Godot.Mathf.Abs(gravity) * jumpHeight);
        }

        /// <summary>
        /// 三档速度选择（源仓 GetCurrentSpeed）：蹲下优先（蹲时不跑），
        /// 其次奔跑，默认行走。
        /// </summary>
        public static float SelectSpeed(bool isCrouching, bool isRunning,
            float walkSpeed, float runSpeed, float crouchSpeed)
        {
            if (isCrouching)
                return crouchSpeed;
            if (isRunning)
                return runSpeed;
            return walkSpeed;
        }

        /// <summary>
        /// CTL-03：水平速度按加速度/减速度收敛。accel 或 dt 为负/零时保持原值，
        /// 避免脚本误传把速度反向拉。
        /// </summary>
        public static float MoveTowards(float current, float target, float acceleration, float delta)
        {
            float maxDelta = Godot.Mathf.Max(0f, acceleration) * Godot.Mathf.Max(0f, delta);
            return Godot.Mathf.MoveToward(current, target, maxDelta);
        }
    }
}
