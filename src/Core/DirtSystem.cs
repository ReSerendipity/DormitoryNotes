using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 脏衣度系统（F-0013-B2）。玩家层面的持续状态：每天就寝跨日 +DirtDailyGain；
    /// 进入内务时段若够脏且当日未罚 → 发 DirtyClothesPenaltyEvent（社交减益由
    /// DialogueSystem 记账——Core 不引用 NPC）+ 提示。
    /// 手洗（World/LaundryTub）调 Washed() 归零。
    /// 存档：脏衣度与"本日已罚日"两个字段都走事件自报告落盘（ADR-0004 v5，
    /// 读档不丢状态、不会靠 reload 重刷惩罚）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：MonoBehaviour→Node；[SerializeField] _dirt=10f→
    /// [Export]；Instance 单例先例同 MoneySystem；SceneSetupProbe.HasDirt 不迁移
    /// （P1a 注记先例）。
    /// </summary>
    public partial class DirtSystem : Node
    {
        public static DirtSystem? Instance { get; private set; }

        [Export] private float _dirt = 10f; // 入学第一天也不算崭新

        /// <summary>最近一次施加脏衣社交罚的绝对天数（0=从未）。</summary>
        private int _lastPenaltyDay;

        public float Dirt => _dirt;

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        /// <summary>手洗完成：脏衣度归零（洗衣盆调用）。</summary>
        public void Washed()
        {
            _dirt = 0f;
        }

        /// <summary>DebugTool Y 键：脏衣度增减验证（夹 0-100）。</summary>
        public void DebugAddDirt(float amount)
        {
            _dirt = Mathf.Clamp(_dirt + amount, 0f, 100f);
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _dirt = DirtRules.NextDirt(_dirt);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            if (e.NewPeriod != TimePeriod.DormitoryDuty)
                return;

            int today = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 0;
            if (today <= 0 || !DirtRules.ShouldPenalizeToday(_dirt, _lastPenaltyDay, today))
                return;

            _lastPenaltyDay = today;

            // 对象先选室友周远（离得最近、人设话最多）；群体侧目等 D 块社交玩法再扩
            EventBus.Publish(new DirtyClothesPenaltyEvent("roommate_a",
                GameConstants.DirtyPenaltyTrustDelta));
            EventBus.Publish(new NoticeEvent(
                "路过周远时他皱了皱鼻子：「你这件衣服……穿了有几天了吧。」"));
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.DirtValue = _dirt;
            e.Data.DirtyPenaltyDay = _lastPenaltyDay;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _dirt = Mathf.Clamp(e.Data.DirtValue, 0f, 100f);
            _lastPenaltyDay = e.Data.DirtyPenaltyDay;
        }
    }
}
