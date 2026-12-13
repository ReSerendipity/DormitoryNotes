using System.Collections.Generic;
using System.Linq;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// P2 内容管线·真源形态对账：ContentDrafts 逐字直迁自源仓 Editor/ContentDrafts.cs
    /// （1216 行：6 对话 + 120 事件），本套锚定其**存量形态**——句数/入口行/占位冻结/
    /// seed 互异/数值口径与"表"的分布不变量。逐字的字段级对账（物品/跑腿/NPC 字面量）
    /// 在 ContentAssetsTests；管线行为（幂等/防挤占/占位拒绝）在 ContentPipelineTests。
    /// 对应 Unity 仓 EditMode ContentPipelineTests 的草稿体检用例 + M4·T1 量产口径。
    /// </summary>
    public class ContentDraftsTests
    {
        private static readonly string[] RegisteredIds =
        {
            "dlg_roommate_a", "dlg_roommate_b", "dlg_roommate_c",
            "dlg_class_rep", "dlg_homeroom", "dlg_subject"
        };

        // ── 社交事件池（120 条，GDD §13 事件池红线）──

        [Fact]
        public void SocialEvents_CountIs120_WithBalancedKindSplit()
        {
            var events = ContentDrafts.SocialEvents();

            Assert.Equal(120, events.Length);
            Assert.Equal(60, events.Count(e => e.Kind == SocialEventKind.Conflict));
            Assert.Equal(60, events.Count(e => e.Kind == SocialEventKind.Reconcile));
        }

        [Fact]
        public void SocialEvents_AllIdsAndSeedsUnique()
        {
            var events = ContentDrafts.SocialEvents();

            Assert.Equal(120, events.Select(e => e.Id).Distinct().Count());
            Assert.Equal(120, events.Select(e => e.Seed).Distinct().Count());
        }

        [Fact]
        public void SocialEvents_NpcIdDistribution_MatchesSourceBatches()
        {
            // 基线 6 条全 roommate_a（D3 原样）；M4 三批 10/10/10 + 收尾 8/8/8 → a=44 / b=38 / c=38
            var events = ContentDrafts.SocialEvents();

            Assert.Equal(44, events.Count(e => e.NpcId == "roommate_a"));
            Assert.Equal(38, events.Count(e => e.NpcId == "roommate_b"));
            Assert.Equal(38, events.Count(e => e.NpcId == "roommate_c"));
        }

        [Fact]
        public void SocialEvents_NumericProfile_FollowsM4Canon()
        {
            // 数值口径（M4 批注）：信任 ±1~4、理智 ±1~2、压抑 ±2~6（和解给喘息）；
            // 冲突=伤关系加压抑、和解=补关系给喘息，符号不许写反（DescribeProblem 兜底，此处对全量）
            var events = ContentDrafts.SocialEvents();

            foreach (var e in events)
            {
                Assert.InRange(e.TrustDelta, -4, 4);
                Assert.InRange(e.SanityDelta, -2f, 2f);
                Assert.InRange(e.PressureDelta, -6f, 6f);
            }

            Assert.All(events.Where(e => e.Kind == SocialEventKind.Conflict), e =>
            {
                Assert.True(e.TrustDelta < 0, $"{e.Id} 冲突须信任-");
                Assert.True(e.SanityDelta <= 0f, $"{e.Id} 冲突理智不为正");
                Assert.True(e.PressureDelta > 0f, $"{e.Id} 冲突压抑为正");
            });
            Assert.All(events.Where(e => e.Kind == SocialEventKind.Reconcile), e =>
            {
                Assert.True(e.TrustDelta > 0, $"{e.Id} 和解须信任+");
                Assert.True(e.SanityDelta >= 0f, $"{e.Id} 和解理智不为负");
                Assert.True(e.PressureDelta < 0f, $"{e.Id} 和解压抑为负（喘息）");
            });
        }

        [Fact]
        public void SocialEvents_CatalogValidation_PassesWithNoProblems()
        {
            var problems = SocialEventRules.DescribeCatalogProblems(ContentDrafts.SocialEvents());
            Assert.Empty(problems);
        }

        [Fact]
        public void SocialEvents_FirstMiddleLast_AreVerbatimFromSource()
        {
            var events = ContentDrafts.SocialEvents();

            // 首条（D3 原样）
            var money = events[0];
            Assert.Equal("conflict_money", money.Id);
            Assert.Equal(SocialEventKind.Conflict, money.Kind);
            Assert.Equal("roommate_a", money.NpcId);
            Assert.Equal("周远试探着开口想跟你借钱，话到一半自己咽了回去——气氛僵了一下。", money.Notice);
            Assert.Equal(-3, money.TrustDelta);
            Assert.Equal(-1f, money.SanityDelta);
            Assert.Equal(3f, money.PressureDelta);
            Assert.Equal(11, money.Seed);

            // 第二批首条（M4 续批，seed 257 起）
            var nightwhisper = events[36];
            Assert.Equal("conflict_nightwhisper", nightwhisper.Id);
            Assert.Equal("周远拉着你唠过了熄灯点，值日生敲门记了俩名字。你怨他，他嘟囔：记名怕啥——可流动红旗悬了。",
                nightwhisper.Notice);
            Assert.Equal(257, nightwhisper.Seed);

            // 末条（收尾批收束，seed 773）
            var redflag = events[119];
            Assert.Equal("reconcile_redflag", redflag.Id);
            Assert.Equal(SocialEventKind.Reconcile, redflag.Kind);
            Assert.Equal("roommate_c", redflag.NpcId);
            Assert.Equal("卫生流动红旗回来了，他把旗杆搁柜顶：轮值擦，别碰倒。那宿，全宿舍睡得都瓷实。",
                redflag.Notice);
            Assert.Equal(2, redflag.TrustDelta);
            Assert.Equal(1f, redflag.SanityDelta);
            Assert.Equal(-3f, redflag.PressureDelta);
            Assert.Equal(773, redflag.Seed);
        }

        // ── 对话登记表与草稿形态 ──

        [Fact]
        public void RegisteredDialogues_SixInCanonicalOrder()
        {
            var registrations = ContentDrafts.RegisteredDialogues();

            // P7 批 3a：6 默认 + 12 钩子/深交段 = 18 份（原 6 份顺序在前，钩子/深交随后）
            Assert.Equal(19, registrations.Length); // 批 3a 18 + 3e-2 考前夜 1
            Assert.Equal(RegisteredIds, registrations.Take(6).Select(r => r.DialogueId).ToArray());
            // 资产路径常量 = Unity 侧稳定登记键（逐字保留；.tres 批次落盘时沿用同一份登记）
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_RoommateA.asset", registrations[0].Path);
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_RoommateB.asset", registrations[1].Path);
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_RoommateC.asset", registrations[2].Path);
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_ClassRep.asset", registrations[3].Path);
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_Homeroom.asset", registrations[4].Path);
            Assert.Equal("Assets/Data/NPCs/D_Dialogue_Subject.asset", registrations[5].Path);
        }

        public static TheoryData<string, int> DialogueLineCounts => new()
        {
            { "dlg_roommate_a", 30 },  // M4·T3 交付 30（Unity 测试 Equal(30) 同口径）
            { "dlg_roommate_b", 34 },  // T5b 后交付 34（Unity 测试 Equal(34) 同口径）
            { "dlg_roommate_c", 35 },  // T2 交付 31 + T5b 枢纽行 4 = 35（Unity 断言 ≥30，此处锚定实际值）
            { "dlg_class_rep", 9 },    // T5c 交付 9
            { "dlg_homeroom", 10 },    // 队列②续批交付 10
            { "dlg_subject", 10 }      // 队列②尾批交付 10
        };

        [Theory]
        [MemberData(nameof(DialogueLineCounts))]
        public void DialogueLines_CountMatchesDelivery(string dialogueId, int expected)
        {
            Assert.Equal(expected, ContentDrafts.DialogueLines(dialogueId).Count);
        }

        [Theory]
        [MemberData(nameof(DialogueLineCounts))]
        public void DialogueLines_EntryIsFirstLine_AndWellFormed(string dialogueId, int _)
        {
            // DialogueSystem 渲染 Lines[0] 而非按 id 找 start——放错即静默开错头（Unity 用例同语义）
            var draft = ContentDrafts.DialogueLines(dialogueId);

            Assert.Equal("start", draft[0].LineId);

            var ids = new HashSet<string>();
            foreach (var line in draft)
            {
                Assert.False(string.IsNullOrEmpty(line.LineId), $"{dialogueId} 行 id 不可为空");
                Assert.False(string.IsNullOrEmpty(line.Text), $"{dialogueId}「{line.LineId}」文本不可为空");
                Assert.True(ids.Add(line.LineId), $"{dialogueId}「{line.LineId}」重复");
            }
        }

        [Theory]
        [MemberData(nameof(DialogueLineCounts))]
        public void DialogueLines_AllJumpTargetsResolveWithinDraft(string dialogueId, int _)
        {
            // 悬空跳转预检的草稿级对应：NextLineId 与选项目标要么空（=结束）要么在批内可解析
            var draft = ContentDrafts.DialogueLines(dialogueId);
            var known = draft.Select(l => l.LineId).ToHashSet();

            foreach (var line in draft)
            {
                if (!string.IsNullOrEmpty(line.NextLineId))
                    Assert.True(known.Contains(line.NextLineId),
                        $"{dialogueId}「{line.LineId}」NextLineId→「{line.NextLineId}」悬空");

                foreach (var choice in line.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextLineId))
                        Assert.True(known.Contains(choice.NextLineId),
                            $"{dialogueId}「{line.LineId}」选项「{choice.Label}」→「{choice.NextLineId}」悬空");
                }
            }
        }

        [Fact]
        public void DialogueLines_NoPlaceholderSentencesRemain()
        {
            // 落库占位句已清零（2026-11-28）：管线仍拒绝新增占位句，存量 6 句已全部清掉
            var offenders = new List<string>();

            foreach (string dialogueId in RegisteredIds)
            {
                foreach (var line in ContentDrafts.DialogueLines(dialogueId))
                {
                    if (line.Text.Contains("占位"))
                        offenders.Add($"{dialogueId}:{line.LineId}");
                }
            }

            Assert.Empty(offenders);
        }

        [Fact]
        public void DialogueTextFreeze_AllNineteenScriptsClosedAndClean()
        {
            Assert.False(string.IsNullOrWhiteSpace(ContentDrafts.TextVersion));

            var offenders = new List<string>();
            ContentDrafts.DialogueRegistration[] regs = ContentDrafts.RegisteredDialogues();
            Assert.Equal(19, regs.Length);

            foreach (ContentDrafts.DialogueRegistration reg in regs)
            {
                foreach (DialogueLineData line in ContentDrafts.DialogueLines(reg.DialogueId))
                {
                    string id = $"{reg.DialogueId}:{line.LineId}";
                    if (line.Text.Contains("拖着，停顿") || line.Text.Contains("TODO")
                        || line.Text.Contains("待补") || line.Text.Contains("待定"))
                        offenders.Add(id + " 残留草稿标记");

                    if (line.Text.Length == 0)
                        offenders.Add(id + " 空文本");
                    else if ("，、：—-".Contains(line.Text[^1]))
                        offenders.Add(id + " 半句结尾 " + line.Text[^1]);
                }
            }

            Assert.Empty(offenders);
        }

        [Fact]
        public void RoommateA_StartChoices_AreVerbatimThreeBaseOptions()
        {
            // start 行只带 3 个普通选项（跑腿接/交由管线幂等插补，不进草稿——防挤占的另一半）
            var start = ContentDrafts.DialogueLines("dlg_roommate_a")[0];

            Assert.Equal(3, start.Choices.Count);
            Assert.Equal("追问：什么样的脚步声？", start.Choices[0].Label);
            Assert.Equal("press", start.Choices[0].NextLineId);
            Assert.Equal(2, start.Choices[0].TrustDelta);
            Assert.Equal("敷衍：你幻听了吧。", start.Choices[1].Label);
            Assert.Equal("brush", start.Choices[1].NextLineId);
            Assert.Equal(-2, start.Choices[1].TrustDelta);
            Assert.Equal("转移话题：食堂今天有红烧肉。", start.Choices[2].Label);
            Assert.Equal("food", start.Choices[2].NextLineId);
            Assert.Equal(0, start.Choices[2].TrustDelta);
            Assert.All(start.Choices, c => Assert.Equal(ErrandChoiceAction.None, c.Action));
        }
    }
}
