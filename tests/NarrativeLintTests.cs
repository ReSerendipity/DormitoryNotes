using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// C 组门禁（T5，2026-12-16）——之前只有零散覆盖，这里一次补齐成可回归的门：
    ///   P0-20 叙事 lint（占位词 / 旧校名 / 旧人名 / 现代词）
    ///   P0-25 年代一致性（旧年代词 / 后年代词；2006 写实元素不误伤）
    ///   P0-23 一致性真源（校名全称字面量只在 GameConstants 一处；黑板不写死日期）
    ///   P0-24 对话完整性（全 39 份：start 入口、跳转可达、end 可达、无死链/孤儿行）
    /// 纯逻辑、不挂 Godot 树，dotnet test 直接跑。
    /// </summary>
    public class NarrativeLintTests
    {
        // ── 词表（工单 P0-20 / P0-25 + 交接文档 §4 禁用词）──
        private static readonly string[] PlaceholderWords =
            { "任务目标", "(0/1)", "TODO", "XXX", "占位", "待补", "待定", "拖着，停顿" };

        private static readonly string[] OldNameWords =
            { "实验中学", "临江县", "周远", "赵磊" };

        private static readonly string[] ModernWords =
        {
            "微信", "朋友圈", "外卖", "奶茶", "便利店", "智能手机", "扫码", "直播", "网购",
            "抖音", "快手", "内卷", "emo", "PUA"
        };

        private static readonly string[] OldEraWords =
        {
            "1996", "1995", "传呼", "粮票", "二八杠", "供销社", "饭票", "政审", "委培",
            "成人礼", "十八岁成人宣誓", "7 月 7", "7月7"
        };

        // 工单 P0-20 里的临床词 / 占位答复词；「住校手记」是标题不是内容，不扫。
        private static readonly string[] ClinicalWords = { "抑郁", "焦虑", "OK" };

        private static string[] AllBannedWords()
        {
            var all = new List<string>();
            all.AddRange(PlaceholderWords);
            all.AddRange(OldNameWords);
            all.AddRange(ModernWords);
            all.AddRange(OldEraWords);
            all.AddRange(ClinicalWords);
            return all.ToArray();
        }

        /// <summary>纯函数：逐条文本找禁用词，返回「出处 含「词」：原文」。注入一条即可验 FAIL。</summary>
        internal static List<string> Lint(IEnumerable<(string Source, string Text)> texts,
            IEnumerable<string> bannedWords)
        {
            string[] words = bannedWords.ToArray();
            var hits = new List<string>();
            foreach (var (source, text) in texts)
            {
                if (string.IsNullOrEmpty(text))
                    continue;
                foreach (string word in words)
                {
                    if (text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                        hits.Add($"{source} 含「{word}」：{text}");
                }
            }
            return hits;
        }

        /// <summary>把游戏里所有玩家能读到的叙事文本收齐：39 份对话 + 120 条社交事件 + 21 条每日事件 + 情报 + 物品 + NPC 名。</summary>
        internal static List<(string Source, string Text)> AllNarrativeTexts()
        {
            var texts = new List<(string, string)>();
            void Add(string source, string? text)
            {
                if (!string.IsNullOrEmpty(text))
                    texts.Add((source, text!));
            }

            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                foreach (DialogueLineData line in ContentDrafts.DialogueLines(reg.DialogueId))
                {
                    Add($"{reg.DialogueId}:{line.LineId}:Text", line.Text);
                    Add($"{reg.DialogueId}:{line.LineId}:Narration", line.Narration);
                    foreach (DialogueChoiceData choice in line.Choices)
                        Add($"{reg.DialogueId}:{line.LineId}:Choice", choice.Label);
                }
            }
            foreach (SocialEventDef ev in ContentDrafts.SocialEvents())
                Add($"social:{ev.Id}:Notice", ev.Notice);
            foreach (DailyEventDef day in DailyEventRules.All)
            {
                Add($"daily:day{day.Day}:Title", day.Title);
                Add($"daily:day{day.Day}:Text", day.Text);
            }
            foreach (InfoDef info in InfoCatalog.All)
                Add($"info:{info.Id}", info.Text);

            var library = new ContentLibrary();
            ContentAssets.EnsureAll(library, new List<string>());
            foreach (ItemData item in library.ItemAssets.Values)
            {
                Add($"item:{item.ItemId}:Name", item.DisplayName);
                Add($"item:{item.ItemId}:Desc", item.Description);
            }
            foreach (NPCData npc in library.NpcAssets.Values)
                Add($"npc:{npc.NpcId}:Name", npc.DisplayName);
            return texts;
        }

        // ── P0-20 + P0-25：存量内容必须干净 ──

        [Fact]
        public void NarrativeLint_AllContent_NoBannedWords()
        {
            var texts = AllNarrativeTexts();
            Assert.True(texts.Count > 500, $"叙事文本条数不像全量（实={texts.Count}）");

            List<string> hits = Lint(texts, AllBannedWords());
            Assert.True(hits.Count == 0,
                $"叙事 lint 命中 {hits.Count} 条：\n" + string.Join("\n", hits.Take(20)));
        }

        [Theory]
        [InlineData("微信")]
        [InlineData("外卖")]
        [InlineData("实验中学")]
        [InlineData("赵磊")]
        [InlineData("饭票")]
        [InlineData("1996")]
        [InlineData("内卷")]
        [InlineData("抑郁")]
        [InlineData("TODO")]
        public void NarrativeLint_InjectedViolation_IsCaught(string banned)
        {
            // 验收「故意注入一条 → FAIL」：同一把尺子，干净句子过、带词句子挂
            var clean = new[] { ("clean", "晚自习下了，走廊里只剩一盏灯。") };
            var dirty = new[] { ("injected", $"这句话里故意塞了「{banned}」两个字。") };

            Assert.Empty(Lint(clean, AllBannedWords()));
            List<string> hits = Lint(dirty, AllBannedWords());
            Assert.Single(hits);
            Assert.Contains(banned, hits[0]);
        }

        [Fact]
        public void EraLint_AllowsRealistic2006Elements()
        {
            // 工单 P0-25：2006 写实元素（MP3/小灵通/网吧/诺基亚/QQ/手机）允许出现，不误伤
            var ok = new[]
            {
                ("a", "她把诺基亚揣进兜里，周末去网吧查分。"),
                ("b", "小灵通在桌洞里震了一下，MP3 还插着耳机。"),
                ("c", "墙上贴着 QQ 号码，旁边写着手机号。"),
            };
            Assert.Empty(Lint(ok, OldEraWords.Concat(ModernWords)));
        }

        // ── P0-23：一致性真源 ──

        private static string FindRepoRoot()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "DormitoryNotesGodot.csproj")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new InvalidOperationException("找不到仓库根（DormitoryNotesGodot.csproj）");
        }

        [Fact]
        public void SourceTruth_SchoolFullNameLiteral_OnlyInGameConstants()
        {
            string root = FindRepoRoot();
            const string literal = "\"上犹中学\"";
            var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories);
            var owners = files
                .Where(f => File.ReadAllText(f).Contains(literal, StringComparison.Ordinal))
                .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
                .ToList();

            Assert.Equal(new[] { "src/Core/GameConstants.cs" }, owners);
            Assert.Equal("上犹中学", GameConstants.SchoolName);
            Assert.Equal(2006, GameConstants.StoryYear);
        }

        /// <summary>去掉 // 行注释与 /* */ 块注释，避免把「原来写死 10月28日」这类说明当硬编码。</summary>
        private static string StripCsComments(string source)
        {
            source = System.Text.RegularExpressions.Regex.Replace(
                source, @"/\*.*?\*/", string.Empty,
                System.Text.RegularExpressions.RegexOptions.Singleline);
            return System.Text.RegularExpressions.Regex.Replace(source, @"//[^\n]*", string.Empty);
        }

        [Fact]
        public void SourceTruth_NoOldSchoolNames_OrHardcodedBlackboardDate()
        {
            string root = FindRepoRoot();
            var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories);
            var offenders = new List<string>();
            foreach (string f in files)
            {
                string rel = Path.GetRelativePath(root, f).Replace('\\', '/');
                string text = StripCsComments(File.ReadAllText(f));
                foreach (string bad in new[] { "实验中学", "临江县", "10月28日", "10 月 28 日", "10月28" })
                {
                    if (text.Contains(bad, StringComparison.Ordinal))
                        offenders.Add($"{rel} 含「{bad}」");
                }
            }
            Assert.True(offenders.Count == 0, string.Join("\n", offenders));
        }

        // ── P0-24：对话完整性（全 39 份，不只核心 6 份）──

        [Fact]
        public void DialogueIntegrity_AllRegistered_NoDeadLinks_AndAllLinesReachableFromStart()
        {
            // 用物化后的最终资产（EnsureAll 会往核心 3 份对话里插跑腿选项/回复行），
            // 不是草稿快照——跑腿回复行 errand_take / seat_done 等就是靠游戏 Start 上的选项接上的。
            var library = new ContentLibrary();
            ContentAssets.EnsureAll(library, new List<string>());
            var offenders = new List<string>();
            int checkedLines = 0;
            int checkedDialogues = 0;

            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                string id = reg.DialogueId;
                DialogueData? dialogue = library.DialogueById(id);
                if (dialogue == null)
                {
                    offenders.Add($"{id}: 物化后资产缺失");
                    continue;
                }
                checkedDialogues++;
                List<DialogueLineData> lines = dialogue.Lines;
                if (lines.Count == 0)
                {
                    offenders.Add($"{id}: 空对话");
                    continue;
                }

                if (lines[0].LineId != "start")
                    offenders.Add($"{id}: 入口不是 start（{lines[0].LineId}）");

                var byId = new Dictionary<string, DialogueLineData>();
                foreach (DialogueLineData line in lines)
                {
                    checkedLines++;
                    if (string.IsNullOrEmpty(line.LineId) || !byId.TryAdd(line.LineId, line))
                        offenders.Add($"{id}: 行 id 空或重复「{line.LineId}」");
                    if (string.IsNullOrWhiteSpace(line.Text))
                        offenders.Add($"{id}:{line.LineId}: 空文本");
                }

                // 跳转落点：NextLineId 与选项目标要么空（结束），要么必须存在
                foreach (DialogueLineData line in lines)
                {
                    if (!string.IsNullOrEmpty(line.NextLineId) && !byId.ContainsKey(line.NextLineId))
                        offenders.Add($"{id}:{line.LineId}: NextLineId 悬空→{line.NextLineId}");
                    foreach (DialogueChoiceData c in line.Choices)
                    {
                        if (!string.IsNullOrEmpty(c.NextLineId) && !byId.ContainsKey(c.NextLineId))
                            offenders.Add($"{id}:{line.LineId}: 选项「{c.Label}」落点悬空→{c.NextLineId}");
                        if (string.IsNullOrWhiteSpace(c.Label))
                            offenders.Add($"{id}:{line.LineId}: 选项文本为空");
                    }
                }

                if (!byId.ContainsKey("start"))
                    continue;

                // 正向可达（BFS）
                HashSet<string> reachable = Reachable(byId, "start", reverse: false);
                foreach (DialogueLineData line in lines)
                    if (!reachable.Contains(line.LineId))
                        offenders.Add($"{id}:{line.LineId}: 从 start 不可达（孤儿行）");

                // 终止行（无下一句、无选项）必须从 start 可达
                var terminals = lines
                    .Where(l => string.IsNullOrEmpty(l.NextLineId) && l.Choices.Count == 0)
                    .Select(l => l.LineId).ToHashSet();
                if (!terminals.Any(reachable.Contains))
                    offenders.Add($"{id}: start 走不到任何终止行（无 end 可达）");

                // 每条可达行都必须能走到某个终止行（反向 BFS；排除「进得去出不来」的死循环）
                HashSet<string> canEnd = Reachable(byId, terminals, reverse: true);
                foreach (string rid in reachable)
                    if (!canEnd.Contains(rid))
                        offenders.Add($"{id}:{rid}: 走到这里出不去（到不了终止行）");
            }

            Assert.Equal(39, checkedDialogues);
            Assert.True(checkedLines > 600, $"对话总行数不像全量（实={checkedLines}）");
            Assert.True(offenders.Count == 0,
                $"对话完整性命中 {offenders.Count} 条：\n" + string.Join("\n", offenders.Take(30)));
        }

        private static HashSet<string> Reachable(Dictionary<string, DialogueLineData> byId, string start, bool reverse)
        {
            var result = new HashSet<string>();
            if (!reverse)
            {
                var queue = new Queue<string>();
                queue.Enqueue(start);
                result.Add(start);
                while (queue.Count > 0)
                {
                    DialogueLineData line = byId[queue.Dequeue()];
                    var nexts = new List<string>();
                    if (!string.IsNullOrEmpty(line.NextLineId))
                        nexts.Add(line.NextLineId);
                    foreach (DialogueChoiceData c in line.Choices)
                        if (!string.IsNullOrEmpty(c.NextLineId))
                            nexts.Add(c.NextLineId);
                    foreach (string n in nexts)
                        if (byId.ContainsKey(n) && result.Add(n))
                            queue.Enqueue(n);
                }
                return result;
            }

            // 反向图：谁指向我
            var pred = new Dictionary<string, List<string>>();
            foreach (DialogueLineData line in byId.Values)
            {
                var outs = new List<string>();
                if (!string.IsNullOrEmpty(line.NextLineId))
                    outs.Add(line.NextLineId);
                foreach (DialogueChoiceData c in line.Choices)
                    if (!string.IsNullOrEmpty(c.NextLineId))
                        outs.Add(c.NextLineId);
                foreach (string o in outs)
                {
                    if (!pred.TryGetValue(o, out List<string>? list))
                        pred[o] = list = new List<string>();
                    list.Add(line.LineId);
                }
            }
            var q = new Queue<string>();
            foreach (string s in start.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                if (byId.ContainsKey(s) && result.Add(s))
                    q.Enqueue(s);
            }
            while (q.Count > 0)
            {
                string cur = q.Dequeue();
                if (!pred.TryGetValue(cur, out List<string>? list))
                    continue;
                foreach (string p in list)
                    if (result.Add(p))
                        q.Enqueue(p);
            }
            return result;
        }

        private static HashSet<string> Reachable(Dictionary<string, DialogueLineData> byId,
            IEnumerable<string> starts, bool reverse)
        {
            return Reachable(byId, string.Join("\n", starts), reverse);
        }
    }
}