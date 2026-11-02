using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 生活费系统（C2 / F-0013-C2）。
    ///
    /// 账本三件：余额（int，元）、上次发放的游戏历月序号、收支流水（封顶
    /// MoneyLedgerMax 条，从最旧的开始丢）。每月第一天（游戏历 30 天一个月）发生活费，
    /// 幂等由"按月序号记账"保证——与 DirtSystem 的 DirtyPenaltyDay 同一口径。
    ///
    /// 消费入口 TrySpend：余额不足时**优雅拒绝**（发通知、返回 false、不记账），
    /// 调用方（CanteenWindow）据此不推进时间、不结算用餐——与"可交互但拒绝并说明"口径一致。
    ///
    /// 存档：三件走 Collect/Apply 事件自报告（ADR-0004，同 DirtSystem）。
    /// 日期用 DayChangedEvent 缓存，流水记的是"第几天"。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：MonoBehaviour→Node；Instance 单例先例同
    /// DutySystem/AcademicSystem（_Ready/_ExitTree 置位）；OnEnable/OnDisable→
    /// _EnterTree/_ExitTree；Debug.Log→GD.Print；SceneSetupProbe.HasMoney 场景探针
    /// 不迁移（P1a 注记先例）。初始余额非 new() 判空：SaveData 全字段初始化器兜底。
    /// </summary>
    public partial class MoneySystem : Node
    {
        public static MoneySystem? Instance { get; private set; }

        private int _balance = GameConstants.MoneyAllowancePerMonth;
        private int _lastGrantMonth;   // 0 = 开局当月已随初始余额发过（MonthIndexOf(1..30)=0）
        private int _currentDay = 1;   // 由 DayChangedEvent 缓存（流水记账用）
        private readonly List<MoneyLedgerSaveData> _ledger = new();

        public int Balance => _balance;
        public int LastGrantMonth => _lastGrantMonth;
        public int LedgerCount => _ledger.Count;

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
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        private void OnDayChanged(DayChangedEvent e)
        {
            _currentDay = e.NewDay;

            // 每月第一天发生活费（换月才发；同月重复判定不会重复发）
            if (!MoneyRules.NeedsGrant(_lastGrantMonth, e.NewDay))
                return;

            int old = _balance;
            _lastGrantMonth = MoneyRules.MonthIndexOf(e.NewDay);
            _balance += GameConstants.MoneyAllowancePerMonth;

            AppendLedger(e.NewDay, GameConstants.MoneyAllowancePerMonth, "生活费（月发）");
            EventBus.Publish(new MoneyChangedEvent(old, _balance, "生活费（月发）"));
            EventBus.Publish(new NoticeEvent(
                $"月初了，生活费打进饭卡：+{GameConstants.MoneyAllowancePerMonth} 元。"));
            GD.Print($"[Money] 生活费发放，余额 {_balance}");
        }

        /// <summary>
        /// 花一笔钱（三餐扣款走这里；后续小卖部/补给复用）。余额不足 → 优雅拒绝：
        /// 发"余额不够"通知、返回 false、不扣款不记账不耗时——调用方据此中断本次交互。
        /// </summary>
        public bool TrySpend(int amount, string reason)
        {
            if (amount <= 0)
                return false;

            if (!MoneyRules.CanAfford(_balance, amount))
            {
                EventBus.Publish(new NoticeEvent(
                    $"饭卡余额不够（剩 {_balance} 元，要 {amount} 元）——月底了，省着点。"));
                return false;
            }

            int old = _balance;
            _balance = MoneyRules.NextBalanceAfterSpend(_balance, amount);
            AppendLedger(_currentDay, -amount, reason);
            EventBus.Publish(new MoneyChangedEvent(old, _balance, reason));
            return true;
        }

        /// <summary>流水追加 + 封顶裁剪（从最旧的开始丢）。</summary>
        private void AppendLedger(int day, int amount, string reason)
        {
            _ledger.Add(new MoneyLedgerSaveData { Day = day, Amount = amount, Reason = reason });
            while (MoneyRules.ShouldTrimLedger(_ledger.Count))
                _ledger.RemoveAt(0);
        }

        /// <summary>DebugTool 读数 / 测试夹具：直接设定余额（下限 0）。</summary>
        public void DebugSetBalance(int value)
        {
            _balance = MoneyRules.ClampBalance(value);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.MoneyBalance = _balance;
            e.Data.MoneyLastGrantMonth = _lastGrantMonth;
            e.Data.MoneyLedger = new List<MoneyLedgerSaveData>(_ledger);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _balance = MoneyRules.ClampBalance(e.Data.MoneyBalance);
            _lastGrantMonth = e.Data.MoneyLastGrantMonth;
            _ledger.Clear();
            if (e.Data.MoneyLedger != null)
                _ledger.AddRange(e.Data.MoneyLedger);
        }
    }
}
