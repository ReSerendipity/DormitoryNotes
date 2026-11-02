using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 处分执行器。把 ViolationManager 的分数档位换算成真实可玩的后果（GDD §3.5）：
    /// 等级2 禁足   —— 封锁接下来 1 个自由活动时段（FreeTime），期间不得离校；
    /// 等级3 家长谈话 —— 封锁次日起 1 整天的自由时段（NoonBreak + FreeTime）；
    /// 等级4 留校察看 —— 此后所有自由时段永久封锁。
    /// 处分按档位只执行一次：记录已执行到的档位，违规分回不去、处分也不重发。
    ///
    /// Godot 迁移注记（P1a 第 5 批）：MonoBehaviour → Node；OnEnable/OnDisable → _EnterTree/_ExitTree；
    /// Start 的时段初始化并入 _Ready（经 GameManager.Time 懒解析——spike 装配序不保证兄弟先就位）；
    /// SceneSetupProbe 校验与 Tooltip 为 Unity 场景管理专属，不迁移（语义注记见类头）。
    /// </summary>
    public partial class PunishmentSystem : Node
    {
        /// <summary>已执行的最高处分档位（0=无）。</summary>
        [Export] private int _servedTier;
        /// <summary>待封锁的 FreeTime 时段个数（禁足配额）。</summary>
        [Export] private int _freeSlotLocks;
        /// <summary>待封锁的整天自由配额（家长谈话），在本天 FreeTime 结束时整体扣减。</summary>
        [Export] private int _dayLocks;
        /// <summary>留校察看：永久封锁所有自由时段。</summary>
        [Export] private bool _permanentLockdown;

        private TimePeriod _currentPeriod;
        private bool _confinementActive;
        private string _confinementLabel = string.Empty;

        // 抓捕等强制处置正在推进时段时为 true：本次跨 FreeTime 结尾不吞禁足配额
        private bool _forcedAdvance;

        public int ServedTier => _servedTier;
        public int FreeSlotLocks => _freeSlotLocks;
        public int DayLocks => _dayLocks;
        public bool PermanentLockdown => _permanentLockdown;
        public bool ConfinementActive => _confinementActive;
        public string ConfinementLabel => _confinementLabel;

        /// <summary>导出处分状态供存档。</summary>
        public PunishmentSaveData CaptureSave()
        {
            return new PunishmentSaveData
            {
                ServedTier = _servedTier,
                FreeSlotLocks = _freeSlotLocks,
                DayLocks = _dayLocks,
                PermanentLockdown = _permanentLockdown
            };
        }

        /// <summary>
        /// 读档用：整份覆盖处分状态，再刷新封锁显示。
        /// 覆盖而非累加，否则读旧档会叠出存档里没有的配额。
        /// </summary>
        public void ApplySave(PunishmentSaveData data)
        {
            _servedTier = Mathf.Max(0, data.ServedTier);
            _freeSlotLocks = Mathf.Max(0, data.FreeSlotLocks);
            _dayLocks = Mathf.Max(0, data.DayLocks);
            _permanentLockdown = data.PermanentLockdown;

            RefreshConfinementState();
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<ViolationChangedEvent>(OnViolationChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<ViolationChangedEvent>(OnViolationChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        public override void _Ready()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return;

            _currentPeriod = gm.Time.CurrentPeriod;
            RefreshConfinementState();
        }

        /// <summary>
        /// 指定时段当前是否被封锁。供翻墙点等外部系统查询。
        /// </summary>
        public bool IsPeriodLocked(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.FreeTime:
                    return _permanentLockdown || _freeSlotLocks > 0 || _dayLocks > 0;
                case TimePeriod.NoonBreak:
                    return _permanentLockdown || _dayLocks > 0;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 非违规来源的自由时段锁（A3 / F-0013-A3）：考试不及格的补课/抄写占用自由时段。
        /// 与违规档位驱动的锁共用同一池子与消耗机制（FreeTime 结束扣减）、同一落档
        /// （PunishmentSaveData）——不另立第二套封锁。锁定立即生效（当天的下一个自由时段即被占）。
        /// 通知由调用方（AcademicSystem）随结算文案一并发出，本方法只记账。
        /// </summary>
        public void AddFreeSlotLocks(int count, string reason)
        {
            if (count <= 0)
                return;

            _freeSlotLocks += count;
            RefreshConfinementState();
            GD.Print($"[Punishment] 自由时段锁 +{count}（{reason}），现存 {_freeSlotLocks}");
        }

        /// <summary>
        /// 标记"接下来的时段推进属于强制处置"（巡查抓捕把人送回宿舍）。
        /// 强制推进若恰好跨过 FreeTime 结尾，本会白吞一次禁足配额——
        /// 同一件事已经由违规 +3 处罚过，再扣一次配额等于同一行为罚两遍。
        /// 必须与 EndForcedAdvance 成对使用：TimeManager 的事件同步发布，
        /// 括号内一定完成全部时段结算，不会漏清标记。
        /// </summary>
        public void BeginForcedAdvance()
        {
            _forcedAdvance = true;
        }

        public void EndForcedAdvance()
        {
            _forcedAdvance = false;
        }

        private void OnViolationChanged(ViolationChangedEvent e)
        {
            int tier = ViolationManager.TierForScore(e.NewScore);
            if (tier <= _servedTier)
                return;

            _servedTier = tier;

            string punishmentName = ViolationManager.GetPunishmentName(tier);
            string effectText;

            switch (tier)
            {
                case 1:
                    effectText = "班主任严肃谈话，记过一次。";
                    break;
                case 2:
                    _freeSlotLocks += 1;
                    effectText = "处禁足：接下来的自由活动时段禁止离校。";
                    break;
                case 3:
                    _dayLocks += 1;
                    effectText = "家长到校谈话：次日起整天自由时段被没收。";
                    break;
                default:
                    _permanentLockdown = true;
                    effectText = "留校察看：此后的自由活动时段全部封锁。";
                    break;
            }

            EventBus.Publish(new PunishmentAppliedEvent(tier, punishmentName, effectText));

            // 处分若落在自由时段进行中，需立即反映到封锁状态
            RefreshConfinementState();
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            ConsumeExpiredLocks(e.OldPeriod);
            _currentPeriod = e.NewPeriod;
            RefreshConfinementState();
        }

        /// <summary>
        /// 时段离开时结算配额。"整天自由"与"单次自由"都以当天 FreeTime 的结束为终点扣减；
        /// NoonBreak 结束不扣，因为同一天的 FreeTime 还在后面。
        /// </summary>
        private void ConsumeExpiredLocks(TimePeriod leaving)
        {
            if (leaving != TimePeriod.FreeTime)
                return;

            // 强制处置（被抓送回宿舍）导致的跨时段不计配额，见 BeginForcedAdvance
            if (_forcedAdvance)
                return;

            if (_freeSlotLocks > 0)
                _freeSlotLocks--;
            if (_dayLocks > 0)
                _dayLocks--;
        }

        private void RefreshConfinementState()
        {
            bool active = IsPeriodLocked(_currentPeriod);
            string label = active ? ActiveLabel() : string.Empty;

            if (active == _confinementActive && label == _confinementLabel)
                return;

            _confinementActive = active;
            _confinementLabel = label;
            EventBus.Publish(new ConfinementStateChangedEvent(active, label));
        }

        private string ActiveLabel()
        {
            if (_permanentLockdown)
                return "留校察看";
            if (_dayLocks > 0)
                return "家长谈话";
            return "禁足";
        }
    }
}
