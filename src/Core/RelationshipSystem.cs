using DormitoryNotes.Core.Events;
using Godot;
using System.Collections.Generic;
namespace DormitoryNotes.Core
{
    /// <summary>
    /// 关系档位（GDD §6.2/§6.5）：由信任度（DialogueSystem 既有账本，随存档落盘）
    /// 推导五档阶段；可疑度/亲密度为运行期内存账（P8-1 拍板：不入存档字段，续局重置；
    /// 入档候三闸门单独拍板）。日常钩子/深交段的一次性完成标记也在此登记。
    ///
    /// 档位表（GDD §6.5）：陌生 0-20 / 熟络 21-50 / 信任 51-75 / 深交 76-100。
    /// 深交段对话解锁 = Trust ≥ 51（信任档起）。
    /// </summary>
    public enum RelationshipStage
    {
        Stranger,
        Acquaintance,
        Trusted,
        Close,
    }

    /// <summary>
    /// 亲密度/可疑度内存账 + 档位推导 + 钩子登记（P7 批 3a，2026-11-17）。
    /// 订阅 DialogueEndedEvent：若结束的对话命中钩子/深交段登记表，一次性发放
    /// 数值奖励（重复对话不再结算）。查询走 GetStage / GetConfidence / GetSuspicion。
    /// </summary>
    public partial class RelationshipSystem : Node
    {
        /// <summary>深交段解锁阈值（GDD §6.5 信任档 51-75 起可倾诉心事）。</summary>
        public const int DeepUnlockTrust = 51;

        private static RelationshipSystem? _instance;
        public static RelationshipSystem? Instance => _instance;

        private readonly Dictionary<string, int> _confidence = new();
        private readonly Dictionary<string, int> _suspicion = new();
        private readonly HashSet<string> _doneHooks = new();

        /// <summary>
        /// 钩子/深交段结算表：dialogueId → (Trust, Confidence, Suspicion, Sanity, Pressure) 增量。
        /// P7 批 3e-2：扩展 Sanity/Pressure 维度（考前夜三选一的"小幅影响"，GDD §12.1）。
        /// P0-09：Trust 以前只写不读（配置看着有奖励，实际信任一分没加）。
        /// Core 不反依赖 NPC 层，故由 <see cref="ReportDialogueFinished"/> 把 Trust 回传给
        /// DialogueSystem，由它记到既有信任账本（那份账本本来就随档落盘）。
        /// </summary>
        private static readonly Dictionary<string, (int Trust, int Conf, int Susp, int Sanity, int Pressure)> HookRewards =
            new()
            {
                // 周晚：帮打水（日常钩子）；失眠心事（深交段）
                ["dlg_roommate_a_hook"] = (new() { Trust = 6, Conf = 5, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_roommate_a_deep"] = (new() { Trust = 4, Conf = 8, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 李笑：替带便宜的菜（日常钩子）；家信心事（深交段）
                ["dlg_roommate_b_hook"] = (new() { Trust = 5, Conf = 6, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_roommate_b_deep"] = (new() { Trust = 4, Conf = 8, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 赵蕾：晨跑搭子（日常钩子）；查寝掩护（深交段）
                ["dlg_roommate_c_hook"] = (new() { Trust = 6, Conf = 5, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_roommate_c_deep"] = (new() { Trust = 4, Conf = 8, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 课代表：传纸条共患难（日常钩子）；班级事务底细（深交段）
                ["dlg_class_rep_hook"] = (new() { Trust = 5, Conf = 4, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_class_rep_deep"] = (new() { Trust = 3, Conf = 7, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 班主任：查寝谈话（日常钩子）；谈话里读出的关切（深交段）
                ["dlg_homeroom_hook"] = (new() { Trust = 4, Conf = 3, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_homeroom_deep"] = (new() { Trust = 3, Conf = 6, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 科任：抽查背诵（日常钩子）；科任的私房话（深交段）
                ["dlg_subject_hook"] = (new() { Trust = 4, Conf = 3, Susp = 0, Sanity = 0, Pressure = 0 }),
                ["dlg_subject_deep"] = (new() { Trust = 3, Conf = 6, Susp = 0, Sanity = 0, Pressure = 0 }),
                // 3e-2：考前夜三选一（一次性；Sanity 正=恢复、Pressure 正=增压）
                ["dlg_exam_eve"] = (new() { Trust = 4, Conf = 0, Susp = 0, Sanity = 2, Pressure = -2 }),
                // v0.2：开学第一天点名（一次性；只负责"讲清规矩"，不给数值）
                ["dlg_homeroom_first"] = (new() { Trust = 0, Conf = 0, Susp = 0, Sanity = 0, Pressure = 0 }),
                // T7 #2（2026-12-16）：「领被褥」场后勤老师 NPC 交互（一次性钩子，不给数值；原先由
                // SuppliesSceneDirector 进场手动 MarkHookDone，改 NPC 后走 ReportDialogueFinished 统一记账）
                ["dlg_issue_supplies"] = (new() { Trust = 0, Conf = 0, Susp = 0, Sanity = 0, Pressure = 0 }),
            };

        public override void _EnterTree()
        {
            _instance = this;
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (_instance == this)
                _instance = null;
        }

        /// <summary>StartNewGame/读档旧局时清内存账（Trust 既有存档账本不受影响）。</summary>
        public void ResetRuntime()
        {
            _confidence.Clear();
            _suspicion.Clear();
            _doneHooks.Clear();
        }

        /// <summary>
        /// 对话结束上报（DialogueSystem.EndDialogue 在**真的走到末尾**时调用）。
        /// 返回本次应加的信任增量（0 = 没命中/已结算过）；由调用方记进信任账本，
        /// 避免 Core 反向引用 NPC 层。
        /// </summary>
        public int ReportDialogueFinished(string dialogueId, string npcId)
        {
            if (dialogueId.Length == 0 || _doneHooks.Contains(dialogueId)
                || !HookRewards.TryGetValue(dialogueId, out var reward))
                return 0;

            _doneHooks.Add(dialogueId);
            if (reward.Conf != 0)
                AddConfidence(npcId, reward.Conf);
            if (reward.Susp != 0)
                AddSuspicion(npcId, reward.Susp);

            // 3e-2：考前夜维度的数值结算（Sanity 正=恢复走 Restore；Pressure 正=增压）
            GameManager? gm = GameManager.Instance;
            if (gm?.Sanity != null && reward.Sanity > 0)
                gm.Sanity.Restore(reward.Sanity, "考前夜");
            if (gm?.Pressure != null && reward.Pressure != 0)
                gm.Pressure.AddPressure(reward.Pressure, "考前夜");

            // P7 批 3c：深交段完成 → 收对应真线索（对话通道，GDD §7.2）
            if (dialogueId.EndsWith("_deep") && ClueSystem.Instance != null)
            {
                string clueId = dialogueId switch
                {
                    "dlg_roommate_a_deep" => "clue_steps_true",
                    "dlg_roommate_b_deep" => "clue_lixy_note",
                    "dlg_roommate_c_deep" => "clue_zhao_shield",
                    "dlg_homeroom_deep" => "clue_teacher_lamp",
                    _ => ""
                };
                if (clueId.Length > 0)
                    ClueSystem.Instance.Collect(clueId);
            }

            return reward.Trust;
        }

        public bool IsHookDone(string dialogueId) => _doneHooks.Contains(dialogueId);

        /// <summary>
        /// 手动记一次性钩子（序章这类"不是 NPC 交互、但要只播一次"的段落用）。
        /// 账本随档落盘（SaveData.DoneHooks），新开局由 StartNewRun 清空。
        /// </summary>
        public void MarkHookDone(string dialogueId)
        {
            if (!string.IsNullOrEmpty(dialogueId))
                _doneHooks.Add(dialogueId);
        }

        public void AddConfidence(string npcId, int delta)
        {
            _confidence[npcId] = Mathf.Clamp(GetConfidence(npcId) + delta, 0, 100);
            EventBus.Publish(new RelationshipChangedEvent(npcId));
        }

        public void AddSuspicion(string npcId, int delta)
        {
            _suspicion[npcId] = Mathf.Clamp(GetSuspicion(npcId) + delta, 0, 100);
            EventBus.Publish(new RelationshipChangedEvent(npcId));
        }

        public int GetConfidence(string npcId)
            => _confidence.TryGetValue(npcId, out int v) ? v : 0;

        public int GetSuspicion(string npcId)
            => _suspicion.TryGetValue(npcId, out int v) ? v : 0;

        /// <summary>档位推导（由 DialogueSystem 信任账本）。</summary>
        public static RelationshipStage StageOf(int trust)
        {
            if (trust >= 76) return RelationshipStage.Close;
            if (trust >= 51) return RelationshipStage.Trusted;
            if (trust >= 21) return RelationshipStage.Acquaintance;
            return RelationshipStage.Stranger;
        }

        /// <summary>深交段解锁：信任 ≥51（信任档起）。</summary>
        public static bool DeepUnlocked(int trust) => trust >= DeepUnlockTrust;

        /// <summary>
        /// 钩子/深交段的一次性完成标记随档落盘（P0-04）。
        /// 不存的话读档后同一段钩子能再拿一次信任/亲密度，深交线索也会重复弹。
        /// Confidence/Suspicion 仍按 P8-1 口径只做运行期账（读档重置）。
        /// </summary>
        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.DoneHooks = new List<string>(_doneHooks);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _doneHooks.Clear();
            if (e.Data.DoneHooks != null)
            {
                foreach (string id in e.Data.DoneHooks)
                    _doneHooks.Add(id);
            }
        }
    }
}
