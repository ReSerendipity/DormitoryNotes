using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// CTL-02 脚步驱动（2026-12-13）：按玩家**实际位移**落脚步，按离地/落地沿发起跳/落地。
    ///
    /// 为什么按位移而不是按动画帧：步态有两套（程序化走姿 / run clip），
    /// 但「走 0.45m 落一脚、跑 0.88m 落一脚」是地面事实；按位移发事件不会因
    /// 播放倍率被上限截断而错拍，也天然同步支撑相。
    ///
    /// 音量/档位判据在 <see cref="FootstepRules"/>（纯函数，xUnit 直测）；
    /// 本类只做累计与事件发布，消费端是 AudioManager。
    /// </summary>
    public partial class FootstepDriver : Node
    {
        private FirstPersonController? _owner;
        private float _accum;
        private float _airTime;
        private bool _wasOnFloor = true;

        /// <summary>本次运行累计落脚步数（P1A/诊断读口）。</summary>
        public int StepCount { get; private set; }

        public int LandCount { get; private set; }
        public int JumpCount { get; private set; }

        public override void _Ready()
        {
            _owner = GetParent() as FirstPersonController;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_owner == null)
                return;

            float dt = (float)delta;
            Vector3 velocity = _owner.Velocity;
            float speed = new Vector2(velocity.X, velocity.Z).Length();
            bool onFloor = _owner.IsOnFloor();

            if (!onFloor)
            {
                // 起跳沿：离地当帧向上速度足够，才不是走下台阶。
                if (_wasOnFloor && velocity.Y > 0.8f)
                {
                    JumpCount++;
                    EventBus.Publish(new FootstepEvent(FootstepKind.Jump,
                        FootstepRules.VolumeFor(FootstepKind.Jump, speed)));
                }

                _airTime += dt;
                _accum = 0f;
            }
            else
            {
                if (!_wasOnFloor && _airTime > 0.10f)
                {
                    LandCount++;
                    EventBus.Publish(new FootstepEvent(FootstepKind.Land,
                        FootstepRules.VolumeFor(FootstepKind.Land, Mathf.Abs(velocity.Y))));
                }

                _airTime = 0f;

                if (speed >= FootstepRules.MinSpeed && !_owner.Seated)
                {
                    _accum += speed * dt;
                    EmitSteps(speed, _owner.IsCrouching, _owner.IsRunning);
                }
            }

            _wasOnFloor = onFloor;
        }

        /// <summary>
        /// 自检直驱：把一段位移塞进脚步累计（等价于玩家真的走了这段路）。
        /// 返回本次落了几脚。
        /// </summary>
        public int DebugAdvanceMeters(float meters, bool crouching, bool running)
        {
            _accum += Mathf.Max(0f, meters);
            return EmitSteps(3.2f, crouching, running);
        }

        private int EmitSteps(float speed, bool crouching, bool running)
        {
            float stepMeters = FootstepRules.StepMetersFor(crouching, running);
            int emitted = 0;

            while (_accum >= stepMeters)
            {
                _accum -= stepMeters;
                FootstepKind kind = FootstepRules.KindFor(crouching, running);
                StepCount++;
                emitted++;
                EventBus.Publish(new FootstepEvent(kind,
                    FootstepRules.VolumeFor(kind, speed)));
            }

            return emitted;
        }
    }
}
