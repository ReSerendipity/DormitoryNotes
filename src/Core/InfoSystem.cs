using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 情报系统（D2 / F-0013-D2 最小情报载体）："听过哪些情报"的账本（存档）。
    /// 挂在 GameManager 同级随其常驻（Unity SceneSetupTool 在 gmObj 上 AddComponent）。
    ///
    /// 学习途径（"同学间口耳相传"，GDD §3.6-D）：社交短事件（D3 的冲突/和解）发生时，
    /// SocialEventDirector 调 <see cref="LearnNextUnlearned"/> 附带学一条未听过的情报——
    /// 选条用 day 做确定性取样（同 D3/SocialEventRules 口径，无随机，公式在
    /// <see cref="InfoRules"/>）。后续对话/探索等载体接入时调 <see cref="Learn"/> 即可，
    /// 账本与目录不变。
    ///
    /// 存档：LearnedInfoIds 走 Collect/Apply 事件自报告（v9，与 E3 日记合并一次升版）。
    ///
    /// Godot 迁移注记（情报批，第 38 批）：MonoBehaviour→Node（P1a 先例）；
    /// Awake/OnDestroy→_Ready/_ExitTree（Instance 守卫）；OnEnable/OnDisable→
    /// _EnterTree/_ExitTree（DiarySystem 同口径）；SceneSetupProbe.HasInfo 不迁移
    /// （P1a 注记先例，探针整族未迁）。判定逐字直迁，仅选条算术外提为纯函数。
    /// </summary>
    public partial class InfoSystem : Node
    {
        public static InfoSystem? Instance { get; private set; }

        private readonly HashSet<string> _learned = new();

        public int LearnedCount => _learned.Count;
        public int TotalCount => InfoCatalog.All.Length;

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
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            if (Instance == this)
                Instance = null;
        }

        /// <summary>学一条指定情报（幂等：已听过返回 false）。学到的瞬间以通知展示。</summary>
        public bool Learn(string infoId)
        {
            InfoDef? def = InfoCatalog.Find(infoId);
            if (def == null || !_learned.Add(infoId))
                return false;

            EventBus.Publish(new NoticeEvent($"记下了一件事：{def.Text}"));
            return true;
        }

        /// <summary>
        /// 口耳相传：从还没听过的情报里，按 day 确定性选一条学（无随机；全学完则静默跳过）。
        /// 供 SocialEventDirector 在社交事件发生时调用。
        /// </summary>
        public bool LearnNextUnlearned(int day)
        {
            List<string> remaining = new();
            foreach (InfoDef def in InfoCatalog.All)
            {
                if (!_learned.Contains(def.Id))
                    remaining.Add(def.Id);
            }

            if (remaining.Count == 0)
                return false;

            int pick = InfoRules.PickNextIndex(day, remaining.Count);
            return Learn(remaining[pick]);
        }

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.LearnedInfoIds = new List<string>(_learned);
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data == null)
                return;

            _learned.Clear();
            if (e.Data.LearnedInfoIds != null)
            {
                foreach (string id in e.Data.LearnedInfoIds)
                    _learned.Add(id);
            }
        }
    }
}
