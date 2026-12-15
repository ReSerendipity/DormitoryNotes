using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// P2 内容管线语义回归：ContentPipeline.UpsertDialogue 等的 Unity EditMode
    /// ContentPipelineTests（14 用例）逐用例语义等价直迁。核心口径三条（M4-Backlog §5 T1）：
    /// **缺则补、二轮零改动（幂等自证）**、**已存在行只同步标量、Choices 刻意不动**
    /// （覆写会把 EnsureErrandChoices 运行时插入的跑腿接/交选项挤掉）；预检坏行
    /// （空 LineId / 空 Text / 同批重复 / 悬空跳转 / 新增占位句）整行拒绝并记入
    /// errors——"故意塞重复 id 必须红"的录入侧落点（Unity LogAssert → errors.Contains）。
    /// 另补：事件目录全量重写、跑腿/物品/NPC 的 upsert 语义、跑腿选项插补幂等。
    /// </summary>
    public class ContentPipelineTests
    {
        private static DialogueData NewDialogue(params DialogueLineData[] lines)
        {
            var dialogue = new DialogueData();
            dialogue.DialogueId = "dlg_test";
            dialogue.Lines = new List<DialogueLineData>(lines);
            return dialogue;
        }

        // ── UpsertDialogue（Unity 用例 1:1）──

        [Fact]
        public void Upsert_AddsMissingLines_ThenZeroOnSecondRun()
        {
            DialogueData dialogue = NewDialogue(ContentDrafts.Line("start", "周晚", "甲"));
            var draft = new List<DialogueLineData>
            {
                ContentDrafts.Line("start", "周晚", "甲"),
                ContentDrafts.Line("b", "周晚", "乙"),
                ContentDrafts.Line("c", "周晚", "丙", "b") // 指向同批将新增行：允许
            };
            var errors = new List<string>();

            // 首轮补入 b、c 两句（start 已在且同值，不算改动）
            Assert.Equal(2, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
            Assert.Empty(errors);
            Assert.Equal(3, dialogue.Lines.Count);

            // 第二轮必须 0 改动——两轮 Setup 幂等自证的单元级对应
            Assert.Equal(0, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
        }

        [Fact]
        public void Upsert_SyncsScalarFields_WhenDraftDiffers()
        {
            DialogueData dialogue = NewDialogue(ContentDrafts.Line("start", "周晚", "旧文本"));
            var draft = new List<DialogueLineData> { ContentDrafts.Line("start", "周晚", "新文本") };
            var errors = new List<string>();

            Assert.Equal(1, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
            // 草稿是量产唯一真源：已存在行的标量字段按草稿同步
            Assert.Equal("新文本", ContentPipeline.FindLine(dialogue, "start")!.Text);

            // 同步后再跑必须归零（改一轮就绿，不留持续性 diff）
            Assert.Equal(0, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
            Assert.Empty(errors);
        }

        [Fact]
        public void Upsert_KeepsChoices_OnExistingLines()
        {
            DialogueLineData existing = ContentDrafts.Line("start", "周晚", "甲");
            existing.Choices.Add(new DialogueChoiceData { Label = "运行时插入的跑腿选项", NextLineId = "" });
            DialogueData dialogue = NewDialogue(existing);

            var draftLine = ContentDrafts.Line("start", "周晚", "甲",
                choices: new List<DialogueChoiceData>
                {
                    new() { Label = "草稿里的另一组选项" }
                });
            int changed = ContentPipeline.UpsertDialogue(dialogue, new List<DialogueLineData> { draftLine });

            Assert.Equal(0, changed);
            Assert.Single(dialogue.Lines[0].Choices);
            // 已存在行的 Choices 绝不能被草稿覆写（EnsureErrandChoices 补丁会整批丢失）
            Assert.Equal("运行时插入的跑腿选项", dialogue.Lines[0].Choices[0].Label);
        }

        [Fact]
        public void Upsert_RejectsEmptyText()
        {
            DialogueData dialogue = NewDialogue();
            var errors = new List<string>();

            int changed = ContentPipeline.UpsertDialogue(dialogue,
                new List<DialogueLineData> { ContentDrafts.Line("b", "周晚", "") }, errors);

            Assert.Equal(0, changed);
            Assert.Empty(dialogue.Lines);
            Assert.Contains(errors, e => e.Contains("Text 为空"));
            // 空句不落盘（否则必撞审计"空文本"断言），且只吵一条
            Assert.Single(errors);
        }

        [Fact]
        public void Upsert_RejectsDanglingNextLineId()
        {
            DialogueData dialogue = NewDialogue();
            var errors = new List<string>();

            int changed = ContentPipeline.UpsertDialogue(dialogue,
                new List<DialogueLineData> { ContentDrafts.Line("b", "周晚", "乙", "nope") }, errors);

            Assert.Equal(0, changed);
            // 跳转到不存在目标的行为整行拒绝（悬空链=对话走死路，测试直绑实例揭不出）
            Assert.Null(ContentPipeline.FindLine(dialogue, "b"));
            Assert.Contains(errors, e => e.Contains("不可解析"));
        }

        [Fact]
        public void Upsert_RejectsDuplicateLineIdInBatch()
        {
            DialogueData dialogue = NewDialogue();
            var errors = new List<string>();

            int changed = ContentPipeline.UpsertDialogue(dialogue, new List<DialogueLineData>
            {
                ContentDrafts.Line("b", "周晚", "乙"),
                ContentDrafts.Line("b", "周晚", "乙二")
            }, errors);

            // 先到者落盘、后到者拒——重复必须红但不崩链
            Assert.Equal(1, changed);
            Assert.Equal("乙", ContentPipeline.FindLine(dialogue, "b")!.Text);
            Assert.Contains(errors, e => e.Contains("同批重复 LineId"));
        }

        [Fact]
        public void Upsert_RejectsNewLineWithPlaceholderMarker()
        {
            DialogueData dialogue = NewDialogue();
            var errors = new List<string>();

            int changed = ContentPipeline.UpsertDialogue(dialogue, new List<DialogueLineData>
            {
                ContentDrafts.Line("b", "周晚", "先占个位，回头再写\n（占位文本，待剧情主线定稿替换）")
            }, errors);

            // 新行带"占位"标记即拒——落库占位已清零，不许再引入
            Assert.Equal(0, changed);
            Assert.Contains(errors, e => e.Contains("占位"));
        }

        [Fact]
        public void Upsert_AllowsSameBatchCrossReference_InChoices()
        {
            DialogueData dialogue = NewDialogue();
            var draft = new List<DialogueLineData>
            {
                ContentDrafts.Line("start", "周晚", "甲", choices: new List<DialogueChoiceData>
                {
                    ContentDrafts.Choice("选乙", "b")
                }),
                ContentDrafts.Line("b", "周晚", "乙")
            };
            var errors = new List<string>();

            // 同批新增行之间允许互引（选项指向同批 b）
            Assert.Equal(2, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
            Assert.Empty(errors);
        }

        // ── 六份草稿的落库态体检（Unity 用例 1:1）──

        [Fact]
        public void RoommateCDraft_UpsertsIntoEmptyAsset_WithNoRejections()
        {
            // M4·T2 验收口径：赵蕾草稿（GDD §13 每人 ≥30 句红线）整批走量产管线
            // 可全量落入空资产。**本用例兼任草稿体检**——若含空句/悬空跳转/占位标记，
            // UpsertDialogue 的预检会把 errors 判红，不必等无头链。
            var draft = ContentDrafts.DialogueLines("dlg_roommate_c");
            Assert.True(draft.Count >= 30, "赵蕾草稿句数达每人口径线（T2 交付 31 + T5b 枢纽 4 = 35）");

            DialogueData dialogue = NewDialogue();
            dialogue.DialogueId = "dlg_roommate_c";
            var errors = new List<string>();

            // 空资产首建=全量补入（一行都不该被预检拒收）
            Assert.Equal(draft.Count, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
            Assert.Empty(errors);
            // 第二轮必须 0（幂等自证的单元级对应）
            Assert.Equal(0, ContentPipeline.UpsertDialogue(dialogue, draft, errors));
        }

        [Fact]
        public void RoommateADraft_PersistedShapeIsIdempotent_AndEntryIsFirstLine()
        {
            // M4·T3：周晚 13→30 句（支线纵向加深——start 选项位已被跑腿门控占满，
            // 新内容只能挂 press/brush/food 链深处）。本用例模拟**落库态**（资产 Lines=草稿全量）
            // → upsert 必须 0 改动，这是 Setup 第 2 轮起 0 补入的单元级对应。
            // （"新行禁占位"预检刻意只打 Add 分支——落库占位已清零，此条保留防回归。）
            var draft = ContentDrafts.DialogueLines("dlg_roommate_a");
            Assert.Equal(30, draft.Count);
            // Lines[0] 必须就是入口行——DialogueSystem 渲染 Lines[0] 而非按 id 找 start
            Assert.Equal("start", draft[0].LineId);

            DialogueData persisted = NewDialogue();
            persisted.DialogueId = "dlg_roommate_a";
            persisted.Lines = new List<DialogueLineData>(draft);

            // 落库态再 upsert 必须 0（幂等自证）
            Assert.Equal(0,
                ContentPipeline.UpsertDialogue(persisted, ContentDrafts.DialogueLines("dlg_roommate_a")));
        }

        [Fact]
        public void ClassRepDraft_PersistedShapeIsIdempotent_AndEntryIsFirstLine()
        {
            // M5·T5c 功能角色首批：课代表 9 句（GDD §13 功能角色 ≥8 句/人）。同落库态体检语义。
            var draft = ContentDrafts.DialogueLines("dlg_class_rep");
            Assert.True(draft.Count >= 8, "课代表草稿达功能角色口径线（T5c 交付 9）");
            Assert.Equal("start", draft[0].LineId);

            DialogueData persisted = NewDialogue();
            persisted.DialogueId = "dlg_class_rep";
            persisted.Lines = new List<DialogueLineData>(draft);

            Assert.Equal(0,
                ContentPipeline.UpsertDialogue(persisted, ContentDrafts.DialogueLines("dlg_class_rep")));
        }

        [Fact]
        public void HomeroomDraft_PersistedShapeIsIdempotent_AndEntryIsFirstLine()
        {
            // M4 遗留队列②续批·班主任 10 句（功能角色 ≥8 句/人）。同课代表用例语义。
            var draft = ContentDrafts.DialogueLines("dlg_homeroom");
            Assert.True(draft.Count >= 8, "班主任草稿达功能角色口径线（队列②首批交付 10）");
            Assert.Equal("start", draft[0].LineId);

            DialogueData persisted = NewDialogue();
            persisted.DialogueId = "dlg_homeroom";
            persisted.Lines = new List<DialogueLineData>(draft);

            Assert.Equal(0,
                ContentPipeline.UpsertDialogue(persisted, ContentDrafts.DialogueLines("dlg_homeroom")));
        }

        [Fact]
        public void SubjectDraft_PersistedShapeIsIdempotent_AndEntryIsFirstLine()
        {
            // M4 遗留队列②尾批·科任 10 句（功能角色 ≥8 句/人）。同班主任用例语义。
            var draft = ContentDrafts.DialogueLines("dlg_subject");
            Assert.True(draft.Count >= 8, "科任草稿达功能角色口径线（队列②尾批交付 10）");
            Assert.Equal("start", draft[0].LineId);

            DialogueData persisted = NewDialogue();
            persisted.DialogueId = "dlg_subject";
            persisted.Lines = new List<DialogueLineData>(draft);

            Assert.Equal(0,
                ContentPipeline.UpsertDialogue(persisted, ContentDrafts.DialogueLines("dlg_subject")));
        }

        [Fact]
        public void RoommateBDraft_PersistedShapeIsIdempotent_AndEntryIsFirstLine()
        {
            // M4·T3 李笑 3→30 句；M5·T5b 再 +4（hubL 枢纽行+intro/take/done）=34。落库态语义同上。
            var draft = ContentDrafts.DialogueLines("dlg_roommate_b");
            Assert.Equal(34, draft.Count);
            // Lines[0] 入口行位（同 A 用例，防静默开错头）
            Assert.Equal("start", draft[0].LineId);

            DialogueData persisted = NewDialogue();
            persisted.DialogueId = "dlg_roommate_b";
            persisted.Lines = new List<DialogueLineData>(draft);

            Assert.Equal(0,
                ContentPipeline.UpsertDialogue(persisted, ContentDrafts.DialogueLines("dlg_roommate_b")));
        }

        [Fact]
        public void BranchDeepening_OnExistingOldTree_SyncsThenZero()
        {
            // T3 的落库路径模拟：已落库"旧树"资产 + "加深后新草稿" → 已存在行的
            // NextLineId 按草稿同步（1 行）+ 新链头补入（1 行）= 首轮 2；第二轮 0。
            DialogueData oldAsset = NewDialogue();
            oldAsset.DialogueId = "dlg_roommate_a";
            oldAsset.Lines = new List<DialogueLineData>
            {
                ContentDrafts.Line("start", "周晚", "甲",
                    choices: new List<DialogueChoiceData> { ContentDrafts.Choice("追问", "press") }),
                ContentDrafts.Line("press", "周晚", "乙", "end"),
                ContentDrafts.Line("end", "", "丙")
            };
            var newDraft = new List<DialogueLineData>
            {
                ContentDrafts.Line("start", "周晚", "甲",
                    choices: new List<DialogueChoiceData> { ContentDrafts.Choice("追问", "press") }),
                ContentDrafts.Line("press", "周晚", "乙", "press2"),
                ContentDrafts.Line("press2", "周晚", "丁", "end"),
                ContentDrafts.Line("end", "", "丙")
            };

            // press 行 next 同步 1 + press2 补入 1
            Assert.Equal(2, ContentPipeline.UpsertDialogue(oldAsset, newDraft));
            Assert.Equal("press2", ContentPipeline.FindLine(oldAsset, "press")!.NextLineId);
            // 支线加深的第二轮必须 0——落库只发生一次
            Assert.Equal(0, ContentPipeline.UpsertDialogue(oldAsset, newDraft));
        }

        // ── Godot 补充：管线其余环节的 Unity 语义对应 ──

        [Fact]
        public void EnsureDialogueAsset_CopiesListShell_ExistingReturnedUntouched()
        {
            var assets = new Dictionary<string, DialogueData>();
            var draftLines = ContentDrafts.DialogueLines("dlg_class_rep");

            DialogueData created = ContentPipeline.EnsureDialogueAsset(assets,
                "Assets/Data/NPCs/D_Dialogue_ClassRep.asset", "dlg_class_rep", draftLines);

            // 只拷列表壳，不与调用方共享 List 实例（Unity 同注释）
            Assert.NotSame(draftLines, created.Lines);
            Assert.Equal(draftLines.Count, created.Lines.Count);
            Assert.Same(created, assets["Assets/Data/NPCs/D_Dialogue_ClassRep.asset"]);

            // 已存在则原样返回：ADR-0003「已存在不覆盖」——覆写只归 UpsertDialogue
            DialogueData again = ContentPipeline.EnsureDialogueAsset(assets,
                "Assets/Data/NPCs/D_Dialogue_ClassRep.asset", "dlg_class_rep", draftLines);
            Assert.Same(created, again);
        }

        [Fact]
        public void UpsertAllDraftDialogues_MissingAssets_ReportAllSixAndReturnZero()
        {
            var assets = new Dictionary<string, DialogueData>();
            var errors = new List<string>();

            Assert.Equal(0, ContentPipeline.UpsertAllDraftDialogues(assets, errors));
            // 登记表 20 份对话资产全缺（批 3a 18 + 3e-2 考前夜 1 + v0.2 序章 1）——逐条吵，不静默漏量
            Assert.Equal(35, errors.Count);
            Assert.All(errors, e => Assert.Contains("不存在", e));
        }

        [Fact]
        public void EnsureSocialEventCatalog_RewritesTable_VerbatimFromDrafts()
        {
            var seeded = new SocialEventCatalog();
            seeded.Events.Add(new SocialEventDef { Id = "stale_junk", Seed = 1 });
            var errors = new List<string>();

            SocialEventCatalog ensured = ContentPipeline.EnsureSocialEventCatalog(seeded, errors);

            // 传入目录即被重写的目录（全量重写表：草稿即资产）
            Assert.Same(seeded, ensured);
            Assert.Equal(120, ensured.Count);
            Assert.Empty(errors);
            // 旧内容被草稿全量置换
            Assert.Equal("conflict_money", ensured.Events[0].Id);
            // 二轮重跑同一目录：结果不变（重写表的幂等口径）
            ContentPipeline.EnsureSocialEventCatalog(ensured, errors);
            Assert.Equal(120, ensured.Count);
            Assert.Empty(errors);
        }

        [Fact]
        public void UpsertErrand_AppendsThenReplacesById_RejectsInvalid()
        {
            var catalog = new ErrandCatalog();
            var first = new ErrandDef
            {
                Id = "errand_test", RequesterNpcId = "roommate_a", ItemId = "battery",
                AcceptFrom = TimePeriod.Dawn, AcceptTo = TimePeriod.MorningStudy,
                DeadlinePeriod = TimePeriod.Breakfast, Title = "旧标题"
            };
            ContentPipeline.UpsertErrand(catalog, first);
            Assert.Single(catalog.Errands);

            var updated = new ErrandDef
            {
                Id = "errand_test", RequesterNpcId = "roommate_a", ItemId = "battery",
                AcceptFrom = TimePeriod.Dawn, AcceptTo = TimePeriod.MorningStudy,
                DeadlinePeriod = TimePeriod.Breakfast, Title = "新标题"
            };
            ContentPipeline.UpsertErrand(catalog, updated);
            // 同 id 置换不追加（改数值要能靠重跑生效）
            Assert.Single(catalog.Errands);
            Assert.Equal("新标题", catalog.Errands[0].Title);

            var errors = new List<string>();
            ContentPipeline.UpsertErrand(catalog, new ErrandDef { Id = "errand_bad" }, errors);
            // 定义不合法整条拒收——宁可不派，不派交付不掉的
            Assert.Single(catalog.Errands);
            Assert.Contains(errors, e => e.Contains("不合法，已跳过"));

            Assert.True(catalog.TryResolve("errand_test", out ErrandDef? resolved));
            Assert.Equal("新标题", resolved!.Title);
            Assert.False(catalog.TryResolve("errand_missing", out _));
        }

        [Fact]
        public void EnsureItemAsset_DoesNotOverwriteExisting_CreatesNew()
        {
            var assets = new Dictionary<string, ItemData>();
            var handEdited = new ItemData { ItemId = "battery", DisplayName = "手改过的名字", MaxStack = 9 };
            assets["Assets/Data/Items/D_Item_Battery.asset"] = handEdited;

            ItemData result = ContentPipeline.EnsureItemAsset(assets, "Assets/Data/Items/D_Item_Battery.asset",
                item => { item.ItemId = "battery"; item.DisplayName = "电池"; item.MaxStack = 4; });

            // ADR-0003：物品已存在不覆盖（保留手改数值）
            Assert.Same(handEdited, result);
            Assert.Equal("手改过的名字", result.DisplayName);
            Assert.Equal(9, result.MaxStack);

            ItemData created = ContentPipeline.EnsureItemAsset(assets, "Assets/Data/Items/D_Item_Notebook.asset",
                item =>
                {
                    item.ItemId = "notebook";
                    item.DisplayName = "笔记本";
                    item.MaxStack = 1;
                });
            Assert.Equal("notebook", created.ItemId);
            Assert.Same(created, assets["Assets/Data/Items/D_Item_Notebook.asset"]);
        }

        [Fact]
        public void RefreshItemCatalog_RebuildsFromStore_InRegistrationOrder()
        {
            var assets = new Dictionary<string, ItemData>();
            ContentPipeline.EnsureItemAsset(assets, "Assets/Data/Items/D_Item_Battery.asset",
                item => item.ItemId = "battery");
            ContentPipeline.EnsureItemAsset(assets, "Assets/Data/Items/D_Item_Notebook.asset",
                item => item.ItemId = "notebook");

            var catalog = new ItemCatalog();
            ContentPipeline.RefreshItemCatalog(catalog, assets);

            Assert.Equal(2, catalog.Items.Count);
            // 登记序（Unity 为目录扫描序；id 全唯一，序不参与解析）
            Assert.Equal("battery", catalog.Items[0].ItemId);
            Assert.True(catalog.TryResolve("notebook", out ItemData? item));
            Assert.Same(assets["Assets/Data/Items/D_Item_Notebook.asset"], item);
        }

        [Fact]
        public void EnsureErrandChoices_InsertsAcceptThenDeliver_ThenIdempotent()
        {
            DialogueData dialogue = NewDialogue(ContentDrafts.Line("start", "赵蕾", "甲",
                choices: new List<DialogueChoiceData>
                {
                    ContentDrafts.Choice("基座一", "end"),
                    ContentDrafts.Choice("基座二", "end")
                }),
                ContentDrafts.Line("end", "", "收"));
            var errors = new List<string>();

            Assert.True(ContentPipeline.EnsureErrandChoices(dialogue, "start", "errand_test",
                "take_line", "done_line",
                acceptText: "接单正文", deliverText: "交付正文",
                acceptLabel: "接下这趟", deliverLabel: "把东西交给她", errors: errors));

            var start = ContentPipeline.FindLine(dialogue, "start")!;
            // 同屏 ≤4：接在 0、交在 min(1,count)，基座选项不被挤掉
            Assert.Equal(4, start.Choices.Count);
            Assert.Equal("接下这趟", start.Choices[0].Label);
            Assert.Equal(ErrandChoiceAction.Accept, start.Choices[0].Action);
            Assert.Equal("errand_test", start.Choices[0].ErrandId);
            Assert.Equal("take_line", start.Choices[0].NextLineId);
            Assert.Equal("把东西交给她", start.Choices[1].Label);
            Assert.Equal(ErrandChoiceAction.Deliver, start.Choices[1].Action);
            Assert.Equal("基座一", start.Choices[2].Label);
            Assert.Equal("基座二", start.Choices[3].Label);
            // 回复行缺则补（草稿已有则原样保真）
            Assert.Equal("接单正文", ContentPipeline.FindLine(dialogue, "take_line")!.Text);
            // 回复行 speaker 沿用源仓口径（回复行草稿在库时本字段不生效）
            Assert.Equal("周晚", ContentPipeline.FindLine(dialogue, "take_line")!.Speaker);

            // 重跑必须零补入（幂等自证）
            Assert.False(ContentPipeline.EnsureErrandChoices(dialogue, "start", "errand_test",
                "take_line", "done_line",
                acceptText: "接单正文", deliverText: "交付正文",
                acceptLabel: "接下这趟", deliverLabel: "把东西交给她", errors: errors));
            Assert.Empty(errors);
        }

        [Fact]
        public void EnsureErrandChoices_MissingLine_ReportsAndReturnsFalse()
        {
            DialogueData dialogue = NewDialogue(ContentDrafts.Line("start", "周晚", "甲"));
            var errors = new List<string>();

            Assert.False(ContentPipeline.EnsureErrandChoices(dialogue, "no_such_line",
                "errand_test", "take", "done", errors: errors));
            Assert.Contains(errors, e => e.Contains("没有句子 no_such_line"));
            // 坏行号只吵不动表
            Assert.Single(dialogue.Lines);
        }

        [Fact]
        public void EnsureErrandChoices_DefaultTexts_AreVerbatimFromSource()
        {
            // 不传文案时的兜底字面量（源仓 SceneSetupTool 同文）：跑腿系统级默认，
            // 与六趟已定稿文案不同——只在"回复行草稿缺位"时才会落进资产
            DialogueData dialogue = NewDialogue(ContentDrafts.Line("start", "周晚", "甲"));
            ContentPipeline.EnsureErrandChoices(dialogue, "start", "errand_test", "take", "done");

            // DLG-04：兜底字面量也走 ContentDrafts.Line 的 beat 拆分口径。
            DialogueLineData take = ContentPipeline.FindLine(dialogue, "take")!;
            Assert.Equal("行，那我等着。过了时候我可不收了。\n" +
                         "（跑腿：在对应时段内去取物品，再回来交给她。过期作废）",
                take.Text);
            Assert.Equal("她揉了揉眼睛。", take.Narration);

            DialogueLineData done = ContentPipeline.FindLine(dialogue, "done")!;
            Assert.Equal("她接过去，含混地说了句谢了。", done.Text);
            Assert.Equal("", done.Speaker);
            Assert.Equal("答应她：去取了东西再回来交给她",
                ContentPipeline.FindLine(dialogue, "start")!.Choices[0].Label);
            Assert.Equal("把东西交给她",
                ContentPipeline.FindLine(dialogue, "start")!.Choices[1].Label);
        }

        [Fact]
        public void EnsureNpcAsset_ExistingReturned_NewCarriesDialogue()
        {
            var assets = new Dictionary<string, NPCData>();
            var dialogue = new DialogueData { DialogueId = "dlg_a" };

            NPCData created = ContentPipeline.EnsureNpcAsset(assets, "Assets/Data/NPCs/D_NPC_RoommateA.asset",
                "roommate_a", "周晚（上铺）", dialogue);
            Assert.Equal("roommate_a", created.NpcId);
            Assert.Equal("周晚（上铺）", created.DisplayName);
            Assert.Same(dialogue, created.DefaultDialogue);

            NPCData existing = ContentPipeline.EnsureNpcAsset(assets, "Assets/Data/NPCs/D_NPC_RoommateA.asset",
                "roommate_a", "被手改的名字", null);
            Assert.Same(created, existing);
            // 已存在不覆盖
            Assert.Equal("周晚（上铺）", existing.DisplayName);
        }
    }
}
