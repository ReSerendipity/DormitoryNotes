using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 线索定义（GDD §7.2 五类：物品/对话/环境/文档/事件）。
    /// IsTrue=false 的为臆想假线索（可现实解释，多来源对照可甄别）。
    /// </summary>
    public class ClueDef
    {
        public string Id = "";
        public string Name = "";
        /// <summary>收集通道：Item/Dialogue/Environment/Document/Event（GDD §7.2）。</summary>
        public string Channel = "";
        public string Description = "";
        /// <summary>真线索=true；臆想假线索=false（GDD §7.3：需要玩家判断）。</summary>
        public bool IsTrue = true;
    }

    /// <summary>
    /// 线索账本（P7 批 3c，2026-11-17；GDD §7 系统最小充分实现）：
    /// 五通道统一 Collect 入口；真假标记；收集进度供结局面板佐证行（只加展示行，
    /// 不改 E1~E4 判定线——提案口径）。运行期内存账（P8-1 同款口径，不入存档）。
    /// </summary>
    public partial class ClueSystem : Node
    {
        private static ClueSystem? _instance;
        public static ClueSystem? Instance => _instance;

        /// <summary>线索总表（8 条：真 4 + 假 4；剧情期扩充走同表追加）。</summary>
        private static readonly List<ClueDef> Catalog = new()
        {
            new() { Id = "clue_steps_true", Name = "走廊的脚步声", Channel = "Dialogue",
                Description = "周远数了两周：两点后的脚步停在 404 门口。他自己说，是想家的人走到了梦里。（真·对话）",
                IsTrue = true },
            new() { Id = "clue_lixy_note", Name = "李笑的饭票", Channel = "Dialogue",
                Description = "饭票一张张数着花，本子边角磨毛了半年——家信里那句「收成还行」是宽你的心。（真·对话）",
                IsTrue = true },
            new() { Id = "clue_zhao_shield", Name = "查寝的窗帘", Channel = "Dialogue",
                Description = "赵磊拉窗帘不是手滑：谁的觉浅、谁的饭票薄，宿舍长心里有本账。（真·对话）",
                IsTrue = true },
            new() { Id = "clue_teacher_lamp", Name = "办公室的灯", Channel = "Dialogue",
                Description = "晚自习后班主任总留到最晚——「我不一定有答案，但我有耳朵」。（真·对话）",
                IsTrue = true },
            new() { Id = "clue_fake_404", Name = "404 不住学生", Channel = "Environment",
                Description = "走廊尽头那扇门总关着。周远说那屋不住学生——可门缝里明明晾着毛巾。（臆想）",
                IsTrue = false },
            new() { Id = "clue_fake_lake", Name = "湖心的反光", Channel = "Environment",
                Description = "夜里的湖面偶尔亮一下，像手电。走近了看，只是对岸路灯的倒影。（臆想）",
                IsTrue = false },
            new() { Id = "clue_fake_roster", Name = "多出来的名单", Channel = "Environment",
                Description = "公告栏的成绩单上好像多了一个名字。凑近再看，纸面只有墨渍。（臆想）",
                IsTrue = false },
            new() { Id = "clue_fake_shadow", Name = "天台的影子", Channel = "Environment",
                Description = "头顶好像有人影掠过。抬头只有云，和一只过路的鸟。（臆想）",
                IsTrue = false },
        };

        private readonly HashSet<string> _collected = new();

        public override void _EnterTree() => _instance = this;
        public override void _ExitTree()
        {
            if (_instance == this) _instance = null;
        }

        /// <summary>新开局重置（线索是可重复体验的过程，不入存档）。</summary>
        public void ResetRuntime() => _collected.Clear();

        public static IReadOnlyList<ClueDef> All => Catalog;

        public bool IsCollected(string clueId) => _collected.Contains(clueId);
        public int CollectedCount => _collected.Count;
        public int TotalCount => Catalog.Count;
        public int TrueCollectedCount
        {
            get
            {
                int n = 0;
                foreach (ClueDef def in Catalog)
                    if (_collected.Contains(def.Id) && def.IsTrue) n++;
                return n;
            }
        }
        public int TrueTotalCount
        {
            get
            {
                int n = 0;
                foreach (ClueDef def in Catalog)
                    if (def.IsTrue) n++;
                return n;
            }
        }

        /// <summary>五通道统一收集入口（重复收集幂等）。已收/新增都发事件供 UI 刷新。</summary>
        public bool Collect(string clueId)
        {
            bool known = _collected.Contains(clueId);
            if (!known)
            {
                _collected.Add(clueId);
                EventBus.Publish(new ClueCollectedEvent(clueId));
            }
            return !known;
        }

        /// <summary>结局面板佐证行（GDD §7.3「收集进度影响可触发的结局」的最小呈现：
        /// 真线索 N/4；不改 E1~E4 判定线）。</summary>
        public string BasisText()
        {
            return $"线索佐证：{TrueCollectedCount}/{TrueTotalCount}（真线索）· 已探索 {CollectedCount}/{TotalCount} 条";
        }
    }
}
