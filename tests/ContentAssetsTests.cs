using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// P2 逐项对账：ContentAssets 物化的资产（3 目录 + 12 物品 + 18 对话（含 P7 批 3a 钩子/深交 12）+ 6 NPC）
    /// 与 Unity 侧内容真源（SceneSetupTool.EnsureItemAssets/EnsureErrandAssets/EnsureNpcAssets
    /// 的字面量 + ContentDrafts）逐字段核对；幂等自证（同库二轮 EnsureAll 观测量全零）；
    /// 防挤占端到端（物化后再跑草稿 upsert，跑腿选项不丢）。对应迁移计划 §4 P2 验收
    /// "27 个数据资产等价生成……逐项对账"。
    /// </summary>
    public class ContentAssetsTests
    {
        private static (ContentLibrary Library, ContentReport Report, List<string> Errors) BuildStandard()
        {
            var library = new ContentLibrary();
            var errors = new List<string>();
            ContentReport report = ContentAssets.EnsureAll(library, errors);
            return (library, report, errors);
        }

        // ── 27 资产总量与幂等 ──

        [Fact]
        public void EnsureAll_FreshLibrary_Creates27Assets()
        {
            var (library, report, errors) = BuildStandard();

            Assert.Empty(errors);
            Assert.Equal(61, report.AssetCount); // +序章/点名/领被褥/电话+五场；T7 #2 加后勤老师 NPC（6→7）
            Assert.Equal(12, report.ItemCount);
            Assert.Equal(6, report.ErrandCount);
            Assert.Equal(120, report.SocialEventCount);
            Assert.Equal(60, report.SocialConflictCount);
            Assert.Equal(60, report.SocialReconcileCount);
            Assert.Equal(39, report.DialogueCount); // +序章/点名/领被褥/电话+五场（T7 #2 复用 dlg_issue_supplies，对话不变）
            Assert.Equal(7, report.NpcCount); // T7 #2：+ logistics 后勤老师

            // 首跑观测量：物品/NPC 全新建，对话首建自带草稿行（upsert 0），
            // 跑腿选项六次插补（dlgA×4 + dlgB/dlgC 枢纽行各 1）
            Assert.Equal(12, report.ItemsCreated);
            Assert.Equal(7, report.NpcsCreated);
            Assert.Equal(0, report.DialogueUpsertChanged);
            Assert.Equal(6, report.ErrandChoicesChanged);
        }

        [Fact]
        public void EnsureAll_SecondRun_IsIdempotent_WithSameInstances()
        {
            var (library, firstReport, errors) = BuildStandard();
            ItemData batteryBefore = library.ItemById("battery")!;
            DialogueData dlgABefore = library.DialogueById("dlg_roommate_a")!;
            NPCData npcCBefore = library.NpcById("roommate_c")!;

            // 二轮幂等自证：观测量全零（Unity"重复执行应为 0"日志口径）
            ContentReport second = ContentAssets.EnsureAll(library, errors);

            Assert.True(second.Idempotent,
                $"二轮必须零补入：upsert={second.DialogueUpsertChanged} choices={second.ErrandChoicesChanged} " +
                $"items={second.ItemsCreated} npcs={second.NpcsCreated}");
            Assert.Empty(errors);
            Assert.Equal(61, second.AssetCount); // +五场同步；T7 #2 NPC 6→7

            // ADR-0003「已存在不覆盖」：资产实例原样返回，不被重建
            Assert.Same(batteryBefore, library.ItemById("battery"));
            Assert.Same(dlgABefore, library.DialogueById("dlg_roommate_a"));
            Assert.Same(npcCBefore, library.NpcById("roommate_c"));

            // 跑腿选项防挤占：二轮后仍在场（upsert 刻意不覆写已存在行的 Choices）
            Assert.Equal(11, ContentPipeline.FindLine(dlgABefore, "start")!.Choices.Count);
        }

        [Fact]
        public void EnsureAll_ThenUpsertAllDraftDialogues_ZeroChangesAndChoicesIntact()
        {
            // 防挤占的端到端场景（Unity 语义：改了草稿重跑 Setup，运行时插进去的跑腿选项不丢）
            var (library, _, errors) = BuildStandard();
            DialogueData dlgA = library.DialogueById("dlg_roommate_a")!;
            DialogueData dlgB = library.DialogueById("dlg_roommate_b")!;
            DialogueData dlgC = library.DialogueById("dlg_roommate_c")!;

            Assert.Equal(0, ContentPipeline.UpsertAllDraftDialogues(library.DialogueAssets, errors));
            Assert.Empty(errors);
            Assert.Equal(11, ContentPipeline.FindLine(dlgA, "start")!.Choices.Count);
            Assert.Equal(4, ContentPipeline.FindLine(dlgB, "hubL")!.Choices.Count);
            Assert.Equal(4, ContentPipeline.FindLine(dlgC, "dutyhub")!.Choices.Count);
        }

        // ── 12 物品逐字段对账（Unity SceneSetupTool.EnsureItemAssets 字面量）──

        public static TheoryData<string, string, string, ItemUseEffect, float, int> ItemRows => new()
        {
            { "battery", "电池", "给手电筒补充 50% 电量。", ItemUseEffect.Battery, 50f, 4 },
            { "notebook", "笔记本", "封面写着\"值日记录\"。内页大多是占座涂鸦，翻到最后一页，\n有人用铅笔反复写着一句话：别回头。",
                ItemUseEffect.None, 0f, 1 },
            { "childhood_photo", "童年照片", "背面用圆珠笔写着“七岁生日”。照片里的人笑得毫无防备。",
                ItemUseEffect.PressureReduce, 1f, 1 },
            { "family_letter", "家书", "母亲的字迹。末尾一句“家里都好，不用惦记”，笔画上有处洇开的墨。",
                ItemUseEffect.PressureReduce, 2f, 1 },
            { "old_ticket", "旧票根", "一张电影票根，场次早就散场了。座位号被指甲掐进了纸里。",
                ItemUseEffect.PressureReduce, 2f, 1 },
            { "cloth_armulet", "护身符", "庙里求来的红布护身符，边角磨得发白。握在手里有点温度。",
                ItemUseEffect.PressureReduce, 3f, 1 },
            { "canteen_breakfast", "一份早餐", "食堂窗口的稀饭加一个馒头，装在塑料餐盘里，还烫手。",
                ItemUseEffect.None, 0f, 1 },
            { "lunch_box", "一份便当", "保温桶里匀出来的午饭，盒盖上还沾着一点油星。",
                ItemUseEffect.None, 0f, 1 },
            { "seat_tag", "占座条", "一张写着「此座有主」的纸条，边角被捏得发软。",
                ItemUseEffect.None, 0f, 1 },
            { "homework_sheet", "一叠作业纸", "刚发下来的习题，墨迹还没干透，最后一题空着。",
                ItemUseEffect.None, 0f, 1 },
            { "mail_parcel", "一个牛皮纸包裹", "传达室代管的包裹，麻绳十字口，回执单被汗捏得起了毛边。",
                ItemUseEffect.None, 0f, 1 },
            { "duty_roster", "一沓空白值日表", "教务油印的新表，红表头还香着，第一行空着等人写名字。",
                ItemUseEffect.None, 0f, 1 }
        };

        [Theory]
        [MemberData(nameof(ItemRows))]
        public void Items_AllTwelve_VerbatimFromSource(string itemId, string displayName, string description,
            ItemUseEffect effect, float effectAmount, int maxStack)
        {
            var (library, _, errors) = BuildStandard();
            Assert.Empty(errors);

            ItemData item = library.ItemById(itemId)!;
            Assert.NotNull(item);
            Assert.Equal(displayName, item.DisplayName);
            Assert.Equal(description, item.Description);
            Assert.Equal(effect, item.Effect);
            Assert.Equal(effectAmount, item.EffectAmount);
            Assert.Equal(maxStack, item.MaxStack);
            // 图标属后续资产批（P1e 注记：未接时面板回退物品名首字）
            Assert.Null(item.Icon);
        }

        // ── 6 跑腿逐字段对账（Unity SceneSetupTool.EnsureErrandAssets 字面量）──

        private static void AssertErrandEquals(ErrandDef expected, ErrandDef actual)
        {
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.RequesterNpcId, actual.RequesterNpcId);
            Assert.Equal(expected.Title, actual.Title);
            Assert.Equal(expected.Description, actual.Description);
            // 导航审查 2026-12-29：取物/交付阶段的地点显示名
            Assert.Equal(expected.ItemPlaceName, actual.ItemPlaceName);
            Assert.Equal(expected.DeliverPlaceName, actual.DeliverPlaceName);
            Assert.Equal(expected.ItemId, actual.ItemId);
            Assert.Equal(expected.ItemCount, actual.ItemCount);
            Assert.Equal(expected.AcceptFrom, actual.AcceptFrom);
            Assert.Equal(expected.AcceptTo, actual.AcceptTo);
            Assert.Equal(expected.DeadlinePeriod, actual.DeadlinePeriod);
            Assert.Equal(expected.TrustReward, actual.TrustReward);
            Assert.Equal(expected.SanityReward, actual.SanityReward);
            Assert.Equal(expected.ExpireNotice, actual.ExpireNotice);
            Assert.Equal(expected.Repeatable, actual.Repeatable);
            // 体检必须全过
            Assert.Null(ErrandRules.DescribeProblem(actual));
        }

        [Fact]
        public void Errands_AllSix_VerbatimFromSource()
        {
            var (library, _, errors) = BuildStandard();
            Assert.Empty(errors);

            // 早餐跑腿（F-0011，既有）
            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_breakfast", RequesterNpcId = "roommate_a", Title = "帮周晚带早餐",
                Description = "早自习前答应了她：早餐时段内去食堂窗口取一份早餐，再回宿舍楼前广场交给她。过了早餐时段就作废。",
                ItemPlaceName = "食堂早餐窗口", DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "canteen_breakfast", ItemCount = 1,
                AcceptFrom = TimePeriod.Dawn, AcceptTo = TimePeriod.MorningStudy,
                DeadlinePeriod = TimePeriod.Breakfast,
                TrustReward = 10, SanityReward = 3f,
                ExpireNotice = "食堂窗口把餐盘摞起来了，周晚的早餐没等到——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_breakfast"));

            // D1 日常帮助小任务：带饭 / 占座 / 抄作业
            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_bring_meal", RequesterNpcId = "roommate_a", Title = "帮周晚带午饭",
                Description = "周晚中午被组长留住帮忙，托你午餐时段去食堂窗口取一份便当，再交给她。过了午餐时段就作废。",
                ItemPlaceName = "食堂便当柜", DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "lunch_box", ItemCount = 1,
                AcceptFrom = TimePeriod.Lunch, AcceptTo = TimePeriod.Lunch, DeadlinePeriod = TimePeriod.Lunch,
                TrustReward = 8, SanityReward = 2f,
                ExpireNotice = "午餐窗口收了，周晚的便当没等到——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_bring_meal"));

            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_reserve_seat", RequesterNpcId = "roommate_a", Title = "帮周晚占座",
                Description = "午休时周晚要去自习室，托你趁午休去教学楼步道取一张占座条，再交给她。过了午休时段就作废。",
                ItemPlaceName = "教学楼步道", DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "seat_tag", ItemCount = 1,
                AcceptFrom = TimePeriod.NoonBreak, AcceptTo = TimePeriod.NoonBreak,
                DeadlinePeriod = TimePeriod.NoonBreak,
                TrustReward = 6, SanityReward = 1f,
                ExpireNotice = "午休结束，占座条没送到——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_reserve_seat"));

            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_copy_homework", RequesterNpcId = "roommate_a", Title = "帮周晚抄作业",
                Description = "晚自习后周晚要补作业，托你自由活动时段取一叠作业纸，再交给她。过了自由活动时段就作废。",
                ItemPlaceName = "教学楼步道", DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "homework_sheet", ItemCount = 1,
                AcceptFrom = TimePeriod.FreeTime, AcceptTo = TimePeriod.FreeTime,
                DeadlinePeriod = TimePeriod.FreeTime,
                TrustReward = 6, SanityReward = 1f,
                ExpireNotice = "自由活动结束，作业纸没送到——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_copy_homework"));

            // T5b 两趟（赵蕾值日表 / 李笑包裹）
            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_roster", RequesterNpcId = "roommate_c", Title = "替赵蕾领值日表",
                Description = "教务重印值日表，赵蕾托你清晨去教导处领一沓空白表，晨练前交到她手里。过了晨练就作废——表头等着填名字。",
                ItemPlaceName = "二号楼（教务处）门口", DeliverPlaceName = "宿舍楼前广场·赵蕾",
                ItemId = "duty_roster", ItemCount = 1,
                AcceptFrom = TimePeriod.Dawn, AcceptTo = TimePeriod.Dawn,
                DeadlinePeriod = TimePeriod.MorningExercise,
                TrustReward = 8, SanityReward = 2f,
                ExpireNotice = "晨练集合铃响过，值日表还没到手——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_roster"));

            AssertErrandEquals(new ErrandDef
            {
                Id = "errand_parcel", RequesterNpcId = "roommate_b", Title = "替李笑取包裹",
                Description = "李笑的家里寄了包裹到传达室，扣了两天。她托你下了晚自习顺路捎回来，熄灯前交给她。过了时段传达室落锁，这趟作废。",
                ItemPlaceName = "传达室门口", DeliverPlaceName = "宿舍楼前广场·李笑",
                ItemId = "mail_parcel", ItemCount = 1,
                AcceptFrom = TimePeriod.EveningStudy, AcceptTo = TimePeriod.EveningStudy,
                DeadlinePeriod = TimePeriod.DormitoryDuty,
                TrustReward = 8, SanityReward = 2f,
                ExpireNotice = "传达室落了锁，包裹还压在架子上——这趟作废。",
                Repeatable = true
            }, Resolve(library, "errand_parcel"));
        }

        // 导航审查（2026-12-29）阶段 4：每趟跑腿都有取物/交付两段地点名，
        // 且取物地点名与任务描述里的去向一致（文案-位置冲突回归门禁）。
        [Theory]
        [InlineData("errand_breakfast", "食堂")]
        [InlineData("errand_bring_meal", "食堂")]
        [InlineData("errand_reserve_seat", "教学楼步道")]
        [InlineData("errand_copy_homework", "教学楼步道")]
        [InlineData("errand_roster", "二号楼")]
        [InlineData("errand_parcel", "传达室")]
        public void Errands_PlaceNames_PresentAndMatchDescription(string errandId, string itemPlaceKeyword)
        {
            var (library, _, errors) = BuildStandard();
            Assert.Empty(errors);

            ErrandDef def = Resolve(library, errandId);
            Assert.False(string.IsNullOrWhiteSpace(def.ItemPlaceName));
            Assert.False(string.IsNullOrWhiteSpace(def.DeliverPlaceName));
            Assert.NotEqual(def.Title, def.ItemPlaceName);
            Assert.NotEqual(def.Title, def.DeliverPlaceName);
            Assert.Contains(itemPlaceKeyword, def.ItemPlaceName);
            Assert.Contains("宿舍楼前广场", def.DeliverPlaceName);
            Assert.Contains("·", def.DeliverPlaceName);
        }

        private static ErrandDef Resolve(ContentLibrary library, string errandId)
        {
            Assert.True(library.ErrandCatalog.TryResolve(errandId, out ErrandDef? def),
                $"跑腿目录缺「{errandId}」");
            return def!;
        }

        // ── 6 NPC 与对话接线对账 ──

        public static TheoryData<string, string, string> NpcRows => new()
        {
            { "roommate_a", "周晚（上铺）", "dlg_roommate_a" },
            { "roommate_b", "李笑（值日生）", "dlg_roommate_b" },
            { "roommate_c", "赵蕾（对铺）", "dlg_roommate_c" },
            { "class_rep", "课代表", "dlg_class_rep" },
            { "homeroom", "班主任", "dlg_homeroom" },
            { "subject", "科任", "dlg_subject" }
        };

        [Theory]
        [MemberData(nameof(NpcRows))]
        public void Npcs_AllSix_VerbatimAndWiredToDefaultDialogue(string npcId, string displayName,
            string dialogueId)
        {
            var (library, _, _) = BuildStandard();

            NPCData npc = library.NpcById(npcId)!;
            Assert.NotNull(npc);
            Assert.Equal(displayName, npc.DisplayName);
            Assert.NotNull(npc.DefaultDialogue);
            Assert.Equal(dialogueId, npc.DefaultDialogue!.DialogueId);
            // 对话入口行位：DialogueSystem 渲染 Lines[0]，放错=静默开错头
            Assert.Equal("start", npc.DefaultDialogue!.Lines[0].LineId);
        }

        [Fact]
        public void Dialogues_AppliedShapeMatchesDrafts_NoPlaceholders()
        {
            var (library, _, _) = BuildStandard();
            int placeholderTotal = 0;

            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                DialogueData applied = library.DialogueById(reg.DialogueId)!;
                // 落库句数=草稿句数
                Assert.Equal(ContentDrafts.DialogueLines(reg.DialogueId).Count, applied.Lines.Count);
                foreach (DialogueLineData line in applied.Lines)
                {
                    if (line.Text.Contains("占位"))
                        placeholderTotal++;
                }
            }

            // 落库态占位句已清零（2026-11-28 收口）
            Assert.Equal(0, placeholderTotal);
        }

        // ── 跑腿选项落库形态（Unity EnsureErrandChoices 插补顺序与门控字段）──

        [Fact]
        public void ErrandChoices_RoommateAStart_HasFourErrandPairsBeforeBaseChoices()
        {
            // 插补序（后插者在前）：作业纸 → 占座 → 便当 → 早餐 → 3 基座选项，共 11 格
            var (library, _, _) = BuildStandard();
            var start = ContentPipeline.FindLine(library.DialogueById("dlg_roommate_a"), "start")!;

            Assert.Equal(11, start.Choices.Count);

            string[] expectedLabels =
            {
                "答应她：自由活动时段帮她取作业纸", "把作业纸交给她",
                "答应她：午休去教学楼帮她带占座条", "把占座条交给她",
                "答应她：中午去食堂带一份便当", "把便当交给她",
                "答应她：去食堂窗口带一份早餐", "把早餐交给她",
                "追问：什么样的脚步声？", "敷衍：你幻听了吧。", "转移话题：食堂今天有红烧肉。"
            };
            string[] expectedTargets =
            {
                "hw_take", "hw_done", "seat_take", "seat_done",
                "meal_take", "meal_done", "errand_take", "errand_done",
                "press", "brush", "food"
            };
            ErrandChoiceAction[] expectedActions =
            {
                ErrandChoiceAction.Accept, ErrandChoiceAction.Deliver,
                ErrandChoiceAction.Accept, ErrandChoiceAction.Deliver,
                ErrandChoiceAction.Accept, ErrandChoiceAction.Deliver,
                ErrandChoiceAction.Accept, ErrandChoiceAction.Deliver,
                ErrandChoiceAction.None, ErrandChoiceAction.None, ErrandChoiceAction.None
            };
            string[] expectedErrandIds =
            {
                "errand_copy_homework", "errand_copy_homework",
                "errand_reserve_seat", "errand_reserve_seat",
                "errand_bring_meal", "errand_bring_meal",
                "errand_breakfast", "errand_breakfast",
                "", "", ""
            };

            for (int i = 0; i < expectedLabels.Length; i++)
            {
                Assert.Equal(expectedLabels[i], start.Choices[i].Label);
                Assert.Equal(expectedTargets[i], start.Choices[i].NextLineId);
                Assert.Equal(expectedActions[i], start.Choices[i].Action);
                Assert.Equal(expectedErrandIds[i], start.Choices[i].ErrandId);
            }
        }

        [Fact]
        public void ErrandChoices_HubLines_HaveParcelAndRosterPairs()
        {
            var (library, _, _) = BuildStandard();
            DialogueData dlgB = library.DialogueById("dlg_roommate_b")!;
            DialogueData dlgC = library.DialogueById("dlg_roommate_c")!;

            var hubL = ContentPipeline.FindLine(dlgB, "hubL")!;
            Assert.Equal(4, hubL.Choices.Count);
            Assert.Equal("答应她：下了晚自习去传达室取包裹", hubL.Choices[0].Label);
            Assert.Equal(ErrandChoiceAction.Accept, hubL.Choices[0].Action);
            Assert.Equal("errand_parcel", hubL.Choices[0].ErrandId);
            Assert.Equal("parcel_take", hubL.Choices[0].NextLineId);
            Assert.Equal("把包裹交给她", hubL.Choices[1].Label);
            Assert.Equal(ErrandChoiceAction.Deliver, hubL.Choices[1].Action);
            Assert.Equal("问她要不要帮什么忙", hubL.Choices[2].Label);
            Assert.Equal("接着说宣传栏", hubL.Choices[3].Label);

            var dutyhub = ContentPipeline.FindLine(dlgC, "dutyhub")!;
            Assert.Equal(4, dutyhub.Choices.Count);
            Assert.Equal("应下来：清晨去教导处领值日表", dutyhub.Choices[0].Label);
            Assert.Equal(ErrandChoiceAction.Accept, dutyhub.Choices[0].Action);
            Assert.Equal("errand_roster", dutyhub.Choices[0].ErrandId);
            Assert.Equal("roster_take", dutyhub.Choices[0].NextLineId);
            Assert.Equal("把值日表交给她", dutyhub.Choices[1].Label);
            Assert.Equal(ErrandChoiceAction.Deliver, dutyhub.Choices[1].Action);
            Assert.Equal("问她有什么差事", dutyhub.Choices[2].Label);
            Assert.Equal("接着听值日的规矩", dutyhub.Choices[3].Label);

            // dlgC 的 start 无跑腿（值日表接单口在 dutyhub 枢纽行）——4 基座选项不动
            Assert.Equal(4, ContentPipeline.FindLine(dlgC, "start")!.Choices.Count);
        }

        [Fact]
        public void ErrandChoices_ReplyLines_KeptVerbatimFromDrafts()
        {
            // 回复行正文在草稿里（Unity 侧是 EnsureErrandChoices 字面量的逐字转写基线），
            // 管线插补"缺则补"——落库态必须与草稿逐字一致
            var (library, _, _) = BuildStandard();
            DialogueData dlgA = library.DialogueById("dlg_roommate_a")!;

            // DLG-04 起落库态是「旁白 beat 与台词分家」的呈现口径：Text 只留可听见的话，
            // 动作 beat 进 Narration（跑腿提示行仍逐字保留在正文尾部）。
            DialogueLineData take = ContentPipeline.FindLine(dlgA, "errand_take")!;
            Assert.Equal("行，那我等着。过了早饭点我可不吃了。\n" +
                         "（跑腿：早餐时段内去食堂窗口取一份早餐，再回来交给她。过期作废）",
                take.Text);
            Assert.Equal("她揉了揉眼睛。", take.Narration);

            DialogueLineData hw = ContentPipeline.FindLine(dlgA, "hw_take")!;
            Assert.Equal("晚自习前把作业补了，自由活动时段去取纸。\n" +
                         "（跑腿：自由活动时段去教学楼取一叠作业纸，再回来交给她。过期作废）",
                hw.Text);
            Assert.Equal("她递来一支笔。", hw.Narration);

            DialogueLineData roster = ContentPipeline.FindLine(
                library.DialogueById("dlg_roommate_c"), "roster_take")!;
            Assert.Equal("就说是 203 的，赵蕾让取的。\n" +
                         "（跑腿：清晨时段内去教导处领一沓值日表，交给赵蕾。过了晨练作废）",
                roster.Text);
            Assert.Equal("她撕了半张纸写上班号塞你手里。", roster.Narration);
        }

        [Fact]
        public void SocialEventCatalog_AppliedTable_MatchesDraftsVerbatim()
        {
            var (library, _, _) = BuildStandard();
            // SocialEvents() 每次调用构造新实例（源仓同语义："表"是方法不是静态缓存），
            // 落库表与重取草稿须逐字段值等
            SocialEventDef[] drafts = ContentDrafts.SocialEvents();

            Assert.Equal(drafts.Length, library.SocialEventCatalog.Count);
            Assert.Empty(library.SocialEventCatalog.DescribeProblems());
            for (int i = 0; i < drafts.Length; i++)
            {
                SocialEventDef expected = drafts[i];
                SocialEventDef actual = library.SocialEventCatalog.Events[i];
                Assert.Equal(expected.Id, actual.Id);
                Assert.Equal(expected.Kind, actual.Kind);
                Assert.Equal(expected.NpcId, actual.NpcId);
                Assert.Equal(expected.Notice, actual.Notice);
                Assert.Equal(expected.TrustDelta, actual.TrustDelta);
                Assert.Equal(expected.SanityDelta, actual.SanityDelta);
                Assert.Equal(expected.PressureDelta, actual.PressureDelta);
                Assert.Equal(expected.Seed, actual.Seed);
            }
        }

        [Fact]
        public void LibraryLookups_ResolveById()
        {
            var (library, _, _) = BuildStandard();

            Assert.Equal("dlg_roommate_a", library.DialogueById("dlg_roommate_a")!.DialogueId);
            Assert.Null(library.DialogueById("dlg_unknown"));
            Assert.Equal("周晚（上铺）", library.NpcById("roommate_a")!.DisplayName);
            Assert.Null(library.NpcById("npc_unknown"));
            Assert.Equal("护身符", library.ItemById("cloth_armulet")!.DisplayName);
            Assert.Null(library.ItemById("item_unknown"));
        }
    }
}
