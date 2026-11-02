using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 巡查规则（F-0006）。纯静态：不读场景、不碰引擎对象、不依赖 Node，
    /// 以便 xUnit 穷举断言（TestingStrategy §4.1 纯逻辑分离）。
    /// 巡查员本体与编排只负责"取参数、执行"，所有判定口径集中在此处，避免散落。
    /// （P1d 第 10 批直迁；UnityEngine.Mathf→Godot Mathf 纯托管，Vector3 同构；
    /// xUnit 见 tests/PatrolRulesTests.cs。）
    /// </summary>
    public static class PatrolRules
    {
        /// <summary>
        /// 是否夜巡时段。仅熄灯（23:30-05:30）算夜巡：宿舍自习时段学生仍在楼内活动，
        /// 提高密度会显得无缘由。
        /// </summary>
        public static bool IsNightPatrol(TimePeriod period)
        {
            return period == TimePeriod.LightsOut;
        }

        /// <summary>
        /// 时段×星期 → 巡查档位。周日按 F-0005 半休日与人流共用 SundayAttendanceFactor
        /// 下调在岗人数（周六与工作日一致，因周六全天照常上课）；
        /// 下调后至少留一人，否则周日等于把整套校纪执行关掉。
        /// </summary>
        public static PatrolProfile ProfileFor(TimePeriod period, Weekday weekday)
        {
            bool night = IsNightPatrol(period);

            int active = night ? GameConstants.GuardActiveNight : GameConstants.GuardActiveDay;
            float speed = night ? GameConstants.GuardNightSpeedMultiplier : 1f;
            float halfAngle = night ? GameConstants.GuardHalfAngleNight : GameConstants.GuardHalfAngleDay;
            float range = night ? GameConstants.GuardDetectRangeNight : GameConstants.GuardDetectRangeDay;

            if (weekday == Weekday.Sunday)
                active = Mathf.RoundToInt(active * GameConstants.SundayAttendanceFactor);

            active = Mathf.Clamp(active, 1, GameConstants.GuardTotalCount);

            return new PatrolProfile(active, speed, halfAngle, range);
        }

        /// <summary>
        /// 实际探测距离。蹲下缩短被发现距离（AC4）——玩家蹲速 1.5 已低于巡查常态，
        /// 再缩短视锥，"贴墙根蹲行"才真正可通行。
        /// </summary>
        public static float DetectRange(float baseRange, bool crouching)
        {
            return crouching ? baseRange * GameConstants.GuardCrouchDetectScale : baseRange;
        }

        /// <summary>
        /// 目标是否处于视野锥内：展平 y 后比水平夹角与水平距离。
        /// 贴身（≤ closeRange）不论朝向一律判定发现——正后方贴脸不算隐蔽。
        /// 朝向向量退化（零长）时只保留贴身判定。
        /// </summary>
        public static bool IsInFrustum(Vector3 from, Vector3 forward, Vector3 target,
            float halfAngleDegrees, float range, float closeRange)
        {
            Vector3 to = target - from;
            to.Y = 0f;

            float distance = to.Length();
            if (distance > range)
                return false;

            if (distance <= closeRange)
                return true;

            Vector3 heading = forward;
            heading.Y = 0f;
            if (heading.LengthSquared() < 0.0001f)
                return false;

            float dot = Mathf.Clamp(
                heading.Normalized().Dot(to.Normalized()), -1f, 1f);
            float offset = Mathf.Acos(dot) * 180f / Mathf.Pi;

            return offset <= halfAngleDegrees;
        }

        /// <summary>
        /// 禁足期需要盯人的时段：只有可能被封锁的两类自由时段
        /// （与 PunishmentSystem.IsPeriodLocked 的口径严格一致，别处不另立名单）。
        /// </summary>
        public static bool IsConfinementWatchPeriod(TimePeriod period)
        {
            return period == TimePeriod.FreeTime || period == TimePeriod.NoonBreak;
        }
    }

    /// <summary>
    /// 同一时段内全体巡查员共用的密度档位。
    /// </summary>
    public readonly struct PatrolProfile
    {
        /// <summary>本时段应在岗（可见可动）的巡查员数。</summary>
        public readonly int ActiveGuards;

        /// <summary>巡逻速度倍率，夜巡提速。</summary>
        public readonly float SpeedMultiplier;

        /// <summary>视野锥半角（度）。</summary>
        public readonly float HalfAngleDegrees;

        /// <summary>基础探测距离（米），未经蹲下修正。</summary>
        public readonly float DetectRange;

        public PatrolProfile(int activeGuards, float speedMultiplier,
            float halfAngleDegrees, float detectRange)
        {
            ActiveGuards = activeGuards;
            SpeedMultiplier = speedMultiplier;
            HalfAngleDegrees = halfAngleDegrees;
            DetectRange = detectRange;
        }
    }

    /// <summary>
    /// 禁足滞留计时器（纯逻辑，xUnit 可喂分钟序列断言）。
    /// 口径是"持续"处于区外：回一次宿舍即归零（AC5 原文为持续超阈值），
    /// 因此累计的是连续分钟数而非全天总和。
    /// </summary>
    public sealed class StrayMeter
    {
        /// <summary>已连续处于区外的游戏分钟数。</summary>
        public int Minutes { get; private set; }

        /// <summary>
        /// 推进一分钟。counting=false 表示此刻不该计数（在宿舍区内、时段不受管、
        /// 或禁足未生效），连续计数立即清零。
        /// </summary>
        public void Tick(bool counting)
        {
            Minutes = counting ? Minutes + 1 : 0;
        }

        /// <summary>是否已达阈值。</summary>
        public bool Tripped(int limitMinutes)
        {
            return Minutes >= limitMinutes;
        }

        public void Reset()
        {
            Minutes = 0;
        }
    }
}
