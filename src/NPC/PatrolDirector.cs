using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 巡查编排器（F-0006）。管三件事：
    /// ① 按 时段×星期 把密度档位下发给全体巡查员（AC1 夜巡加密、AC7 周日联动）；
    /// ② 汇总"玩家当前是否处于该罚状态"的共享事实（在不在宿舍区、是否蹲下）——
    ///    这两个事实各让五个守卫订阅一份就会退订时机不一致，集中在此只订一份；
    /// ③ 执行抓捕后果链（AC3：推时间 → 传送回宿舍 → 记违规 → 弹通知）。
    ///
    /// 刻意不并进 CampusPopulationDirector：那个调度器的语义是"学生人流与异常表现"，
    /// 保安塞进去会让"调学生出勤顺手改到保安"，两者不该同生共死。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node；Awake/Start→_Ready；
    /// OnEnable/OnDisable→_EnterTree/_ExitTree；SceneSetupProbe.HasPatrol 场景探针
    /// 不迁移（P1a 注记先例）；Transform→Node3D（CapturePlayer）。
    /// </summary>
    public partial class PatrolDirector : Node
    {
        /// <summary>全体巡查员，由场景搭建写入。</summary>
        private SecurityGuardNPC[] _guards = new SecurityGuardNPC[0];

        private Vector3 _dormReturnPoint;
        private float _dormReturnYaw;

        private bool _playerInDormitory;
        private bool _playerCrouching;
        private bool _punishedThisPeriod;
        private TimePeriod _currentPeriod;
        private Weekday _currentWeekday;

        /// <summary>当前档位，供调试面板读取。</summary>
        public PatrolProfile CurrentProfile => PatrolRules.ProfileFor(_currentPeriod, _currentWeekday);
        public bool PlayerInDormitory => _playerInDormitory;
        public bool PlayerCrouching => _playerCrouching;

        /// <summary>由场景搭建写入守卫清单与处置落点。</summary>
        public void Configure(SecurityGuardNPC[] guards, Vector3 dormReturnPoint, float dormReturnYaw)
        {
            _guards = guards ?? new SecurityGuardNPC[0];
            _dormReturnPoint = dormReturnPoint;
            _dormReturnYaw = dormReturnYaw;
        }

        public override void _Ready()
        {
            // 反向引用必须在运行期建立（源仓注释：Configure 是编辑期调用的，
            // 而 guard 的 _director 是私有字段，不会随场景存盘——
            // 只在编辑期 Attach 会让运行时全部为 null，表现为"巡查员永远不抓人"）。
            foreach (SecurityGuardNPC guard in _guards)
            {
                if (guard != null)
                    guard.AttachDirector(this);
            }

            var gm = GameManager.Instance;
            if (gm != null && gm.Time != null)
            {
                _currentPeriod = gm.Time.CurrentPeriod;
                _currentWeekday = gm.CurrentWeekday;
            }

            ApplyProfile();
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<DormitoryZoneChangedEvent>(OnDormitoryZoneChanged);
            EventBus.Subscribe<PlayerPostureChangedEvent>(OnPostureChanged);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<DormitoryZoneChangedEvent>(OnDormitoryZoneChanged);
            EventBus.Unsubscribe<PlayerPostureChangedEvent>(OnPostureChanged);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            _currentPeriod = e.NewPeriod;

            // 换时段即解除"本时段只处置一次"，新时段的违规重新计
            _punishedThisPeriod = false;
            ApplyProfile();
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentWeekday = e.NewWeekday;
            ApplyProfile();
        }

        private void OnDormitoryZoneChanged(DormitoryZoneChangedEvent e)
        {
            _playerInDormitory = e.Inside;
        }

        private void OnPostureChanged(PlayerPostureChangedEvent e)
        {
            _playerCrouching = e.Crouching;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            // 巡查状态刻意不入档（见 docs/TechDebt.md 的口径说明）：违规分、处分档、
            // 玩家位置三样本来就各自在档，"本时段是否已被处置"跨读档延续只会造成
            // 读档后无法再被处罚的空窗。姿态与区域按保守值重置，
            // 玩家实际位置由 DormitoryZone 的下一次触发回调纠正。
            _punishedThisPeriod = false;
            _playerInDormitory = false;
            _playerCrouching = false;

            var gm = GameManager.Instance;
            if (gm != null && gm.Time != null)
            {
                _currentPeriod = gm.Time.CurrentPeriod;
                _currentWeekday = gm.CurrentWeekday;
            }

            ApplyProfile();
        }

        private void ApplyProfile()
        {
            PatrolProfile profile = PatrolRules.ProfileFor(_currentPeriod, _currentWeekday);

            for (int i = 0; i < _guards.Length; i++)
            {
                if (_guards[i] == null)
                    continue;

                _guards[i].Configure(profile.SpeedMultiplier,
                    profile.HalfAngleDegrees, profile.DetectRange);
                // 室内门卫绕过室外密度闸门：仅夜巡时段在岗（"保留 1 条夜巡"），不占 ActiveGuards 名额
                if (_guards[i].IsIndoorGuard)
                    _guards[i].SetOnDuty(PatrolRules.IsNightPatrol(_currentPeriod));
                else
                    _guards[i].SetOnDuty(i < profile.ActiveGuards);
            }
        }

        /// <summary>
        /// 此刻是否该处罚玩家：只在夜巡时段、且玩家不在宿舍区。
        /// 白天学生在楼间穿行是正常作息，抓捕只在熄灯后成立——
        /// 否则白天主干道上一次也不该走，与本作的日常基调冲突。
        /// </summary>
        public bool ShouldPunishPlayer()
        {
            if (_punishedThisPeriod)
                return false;

            // 教学楼内由室内门卫专属负责，室外守卫不透过窗洞误抓楼内玩家（C.5）
            bool insideTeaching = AreaRegistry.Instance != null && AreaRegistry.Instance.IsInsideTeachingBuilding();
            return PatrolRules.IsNightPatrol(_currentPeriod) && !_playerInDormitory && !insideTeaching;
        }

        /// <summary>
        /// 室内门卫专用闸门（C.5）：仅在夜巡时段、且玩家处于教学楼区域内才处罚。
        /// 与 ShouldPunishPlayer 并列，把"进楼是否免抓"的口径收敛到编排器——
        /// 室外守卫不会跨窗抓人，楼内仍保留一条夜巡（docs/BuildingInteriors.md §8 问题2）。
        /// </summary>
        public bool ShouldPunishPlayerIndoor()
        {
            if (_punishedThisPeriod)
                return false;

            bool insideTeaching = AreaRegistry.Instance != null && AreaRegistry.Instance.IsInsideTeachingBuilding();
            return PatrolRules.IsNightPatrol(_currentPeriod) && insideTeaching;
        }

        /// <summary>
        /// 执行抓捕后果（AC3）。顺序有讲究：先推时间，让夜巡窗口自然关闭；
        /// 再传送，避免"推时间触发的回调读到玩家仍在原地"；最后记违规并通知。
        /// 推时间前后要括住 PunishmentSystem 的强制处置标记，否则跨过 FreeTime 结尾
        /// 会白吞一次禁足配额，等于同一件事罚两遍。
        /// </summary>
        public void CapturePlayer(Node3D player)
        {
            if (_punishedThisPeriod)
                return;

            _punishedThisPeriod = true;

            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            if (gm.Time != null)
            {
                if (gm.Punishment != null)
                    gm.Punishment.BeginForcedAdvance();

                try
                {
                    gm.Time.AdvanceToNextPeriod();
                }
                finally
                {
                    if (gm.Punishment != null)
                        gm.Punishment.EndForcedAdvance();
                }
            }

            PlayerMover.Teleport(player, _dormReturnPoint, _dormReturnYaw);

            gm.Violation?.AddViolation(GameConstants.CaptureViolationAmount,
                "熄灯后游荡被巡查员发现");

            EventBus.Publish(new NoticeEvent("巡查员把你送回了宿舍，记违规一次。"));
        }
    }
}
