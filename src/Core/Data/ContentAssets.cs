using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// P2 27 个数据资产的持有者（Unity 侧 27 个 ScriptableObject 落盘件的等价物：
    /// 3 目录 + 12 物品 + 6 对话 + 6 NPC）。Unity 的"资产"是 AssetDatabase 里的 .asset 文件
    /// （按 path 寻址）；Godot 本批采用数据等价路线（.tres 需 Resource 继承 + [GlobalClass]，
    /// 会把纯逻辑内容测试挤出引擎外 xUnit 宿主，且 SDK 8 环境未就绪无法验证类注册——
    /// 取舍见批次报告），故资产=库内实例，Unity 资产 path 逐字保留作登记键。
    ///
    /// D8-b 复核（2026-11-05）：该结论仍成立，且已拿到实测证据——在 xUnit 宿主内构造
    /// `new Godot.Resource()` 会直接崩溃（0xC0000005），栈顶为
    /// `Godot.Resource..cctor() → godotsharp_string_new_with_utf16_chars`（native 未初始化）。
    /// 因此 27 件真源若改为 Resource 子类，ContentAssetsTests/Dialogue/NPC 等纯逻辑用例
    /// 全部无法运行。不采用「并行 Resource 镜像」方案（会造成双真源漂移）：.tres 如确有
    /// 需要，只能作为引擎内导出的派生产物，不能替代 POCO 真源。
    /// </summary>
    public class ContentLibrary
    {
        /// <summary>物品资产表（path 键，12 件）。</summary>
        public Dictionary<string, ItemData> ItemAssets = new();

        /// <summary>物品目录（id→资产对照表，Unity D_ItemCatalog_Items.asset 等价物）。</summary>
        public ItemCatalog ItemCatalog = new();

        /// <summary>跑腿目录（Unity D_ErrandCatalog.asset 等价物，6 趟）。</summary>
        public ErrandCatalog ErrandCatalog = new();

        /// <summary>社交事件目录（Unity D_SocialEventCatalog.asset 等价物，120 条）。</summary>
        public SocialEventCatalog SocialEventCatalog = new();

        /// <summary>对话资产表（path 键，6 份）。</summary>
        public Dictionary<string, DialogueData> DialogueAssets = new();

        /// <summary>NPC 资产表（path 键，6 份）。</summary>
        public Dictionary<string, NPCData> NpcAssets = new();

        /// <summary>按 dialogueId 取对话资产（登记表 id↔path 的反查）。</summary>
        public DialogueData? DialogueById(string dialogueId)
        {
            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                if (reg.DialogueId == dialogueId && DialogueAssets.TryGetValue(reg.Path, out DialogueData? dialogue))
                    return dialogue;
            }
            return null;
        }

        /// <summary>按 NpcId 取 NPC 资产（运行时信任记账与对话入口用）。</summary>
        public NPCData? NpcById(string npcId)
        {
            foreach (KeyValuePair<string, NPCData> entry in NpcAssets)
            {
                if (entry.Value != null && entry.Value.NpcId == npcId)
                    return entry.Value;
            }
            return null;
        }

        /// <summary>按 ItemId 取物品（存档解析，走 ItemCatalog 通道）。</summary>
        public ItemData? ItemById(string itemId)
        {
            return ItemCatalog.TryResolve(itemId, out ItemData? item) ? item : null;
        }
    }

    /// <summary>
    /// 一轮物化的观测量（幂等自证的口径载体）：Unity 靠编辑器日志判"第二轮零补入"
    /// （"补入/同步 N 句"与"跑腿选项已补入"两行日志），Godot 无编辑器日志面板，
    /// 判定落在 report——**同一库二轮 EnsureAll 必须 Idempotent==true**。
    /// </summary>
    public class ContentReport
    {
        /// <summary>本轮对话 upsert 补入/同步总句数（新建资产自带草稿行，首轮亦为 0；草稿加深时>0）。</summary>
        public int DialogueUpsertChanged;

        /// <summary>本轮补插了跑腿选项的对话份数（首轮 6，二轮必 0）。</summary>
        public int ErrandChoicesChanged;

        /// <summary>本轮首建物品数（首轮 12，二轮必 0）。</summary>
        public int ItemsCreated;

        /// <summary>本轮首建 NPC 数（首轮 6，二轮必 0）。</summary>
        public int NpcsCreated;

        public int ItemCount;
        public int ErrandCount;
        public int SocialEventCount;
        public int SocialConflictCount;
        public int SocialReconcileCount;
        public int DialogueCount;
        public int NpcCount;

        /// <summary>P2 验收口径：3 目录 + 12 物品 + 6 对话 + 6 NPC = 27。</summary>
        public int AssetCount => 3 + ItemCount + DialogueCount + NpcCount;

        /// <summary>幂等自证：四项观测量全零（对应 Unity"重复执行应为 0"日志口径）。</summary>
        public bool Idempotent =>
            DialogueUpsertChanged == 0 && ErrandChoicesChanged == 0 &&
            ItemsCreated == 0 && NpcsCreated == 0;
    }

    /// <summary>
    /// P2 内容物化入口：Unity Setup Scene 内容侧流程（EnsureSocialEventAssets →
    /// EnsureItemAssets → EnsureItemCatalog → EnsureErrandAssets → EnsureNpcAssets，
    /// SceneSetupTool 字面量逐字转写）的等价物。幂等：同一 ContentLibrary 重复
    /// EnsureAll 零补入（report.Idempotent），坏定义记入 errors 不进库。
    /// 场景接线（取物点/命名 NPC 摆位）不在此——那是场景批职能，本批只出数据资产。
    /// </summary>
    public static class ContentAssets
    {
        // ── 资产登记键（Unity 资产路径逐字保留；.tres 批次落盘沿用同一份登记）──
        public const string ItemFolder = "Assets/Data/Items";
        public const string ItemCatalogPath = "Assets/Data/D_ItemCatalog_Items.asset";
        public const string NpcFolder = "Assets/Data/NPCs";
        public const string ErrandCatalogPath = "Assets/Data/D_ErrandCatalog.asset";

        /// <summary>本版本生成的唯一一趟跑腿的稳定 id（对话选项与取物点都引用它）。</summary>
        public const string ErrandBreakfastId = "errand_breakfast";

        /// <summary>D1 三趟日常帮助跑腿的稳定 id（对话选项与取物点都引用）。</summary>
        public const string ErrandBringMealId = "errand_bring_meal";
        public const string ErrandReserveSeatId = "errand_reserve_seat";
        public const string ErrandCopyHomeworkId = "errand_copy_homework";

        /// <summary>T5b 两趟跑腿的稳定 id（枢纽行选项与取物点引用）。</summary>
        public const string ErrandParcelId = "errand_parcel";
        public const string ErrandRosterId = "errand_roster";

        /// <summary>
        /// 幂等物化全部 27 个资产（空库首跑=全量落库；已物化库重跑=零补入）。
        /// 返回观测量报告（二轮判 Idempotent）。坏定义/预检拒绝记入 errors，不静默。
        /// </summary>
        public static ContentReport EnsureAll(ContentLibrary library, List<string>? errors = null)
        {
            int itemsBefore = library.ItemAssets.Count;
            int npcsBefore = library.NpcAssets.Count;
            var report = new ContentReport();

            // ── D3：社交事件池（全量重写表，草稿即资产）──
            library.SocialEventCatalog = ContentPipeline.EnsureSocialEventCatalog(
                library.SocialEventCatalog, errors);

            // ── F-0011/D1/T5b：物品 → 物品目录 → 跑腿 → NPC 与对话 ──（Setup Scene 同序）
            EnsureItemAssets(library);
            ContentPipeline.RefreshItemCatalog(library.ItemCatalog, library.ItemAssets);
            EnsureErrandAssets(library, errors);
            EnsureNpcAssets(library, report, errors);

            report.ItemsCreated = library.ItemAssets.Count - itemsBefore;
            report.NpcsCreated = library.NpcAssets.Count - npcsBefore;
            report.ItemCount = library.ItemAssets.Count;
            report.ErrandCount = library.ErrandCatalog.Errands.Count;
            report.SocialEventCount = library.SocialEventCatalog.Count;
            report.DialogueCount = library.DialogueAssets.Count;
            report.NpcCount = library.NpcAssets.Count;
            foreach (SocialEventDef e in library.SocialEventCatalog.Events)
            {
                if (e == null) continue;
                if (e.Kind == SocialEventKind.Conflict) report.SocialConflictCount++;
                else report.SocialReconcileCount++;
            }
            return report;
        }

        // ──────────────────────────────────────────────
        // 物品资产（Unity SceneSetupTool.EnsureItemAssets 字面量逐字）
        // ──────────────────────────────────────────────

        private static void EnsureItemAssets(ContentLibrary library)
        {
            // 电池：手电补给（Effect=Battery +50%，MaxStack 4）
            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_Battery.asset", item =>
            {
                item.ItemId = "battery";
                item.DisplayName = "电池";
                item.Description = "给手电筒补充 50% 电量。";
                item.Effect = ItemUseEffect.Battery;
                item.EffectAmount = 50f;
                item.MaxStack = 4;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_Notebook.asset", item =>
            {
                item.ItemId = "notebook";
                item.DisplayName = "笔记本";
                item.Description = "封面写着\"值日记录\"。内页大多是占座涂鸦，翻到最后一页，\n有人用铅笔反复写着一句话：别回头。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            // 安宁之物（F-0008）：压抑值唯一可逆的来源，因此刻意稀少、且越有效越难拿。
            // 文案一律落在"家人/旧物"这类日常锚点上，不碰任何超自然解释（基调见 GDD §1.2）
            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_ChildhoodPhoto.asset", item =>
            {
                item.ItemId = "childhood_photo";
                item.DisplayName = "童年照片";
                item.Description = "背面用圆珠笔写着“七岁生日”。照片里的人笑得毫无防备。";
                item.Effect = ItemUseEffect.PressureReduce;
                item.EffectAmount = 1f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_FamilyLetter.asset", item =>
            {
                item.ItemId = "family_letter";
                item.DisplayName = "家书";
                item.Description = "母亲的字迹。末尾一句“家里都好，不用惦记”，笔画上有处洇开的墨。";
                item.Effect = ItemUseEffect.PressureReduce;
                item.EffectAmount = 2f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_OldTicket.asset", item =>
            {
                item.ItemId = "old_ticket";
                item.DisplayName = "旧票根";
                item.Description = "一张电影票根，场次早就散场了。座位号被指甲掐进了纸里。";
                item.Effect = ItemUseEffect.PressureReduce;
                item.EffectAmount = 2f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_ChamArmulet.asset", item =>
            {
                item.ItemId = "cloth_armulet";
                item.DisplayName = "护身符";
                item.Description = "庙里求来的红布护身符，边角磨得发白。握在手里有点温度。";
                item.Effect = ItemUseEffect.PressureReduce;
                item.EffectAmount = 3f;
                item.MaxStack = 1;
            });

            // 跑腿物品（F-0011）：Effect 必须是 None——它的用途只有"交到该交的人手里"，
            // 半路吃掉等于把任务物品当补给，玩家会在不自知的情况下把跑腿办黄
            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_CanteenBreakfast.asset", item =>
            {
                item.ItemId = "canteen_breakfast";
                item.DisplayName = "一份早餐";
                item.Description = "食堂窗口的稀饭加一个馒头，装在塑料餐盘里，还烫手。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            // D1 日常帮助小任务物品：同样是「只能交付、不能吃」的跑腿物资（Effect=None）
            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_LunchBox.asset", item =>
            {
                item.ItemId = "lunch_box";
                item.DisplayName = "一份便当";
                item.Description = "保温桶里匀出来的午饭，盒盖上还沾着一点油星。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_SeatTag.asset", item =>
            {
                item.ItemId = "seat_tag";
                item.DisplayName = "占座条";
                item.Description = "一张写着「此座有主」的纸条，边角被捏得发软。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_HomeworkSheet.asset", item =>
            {
                item.ItemId = "homework_sheet";
                item.DisplayName = "一叠作业纸";
                item.Description = "刚发下来的习题，墨迹还没干透，最后一题空着。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            // T5b：两趟新跑腿的专属物资（同「只能交付、不能吃」口径，Effect=None）
            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_MailParcel.asset", item =>
            {
                item.ItemId = "mail_parcel";
                item.DisplayName = "一个牛皮纸包裹";
                item.Description = "传达室代管的包裹，麻绳十字口，回执单被汗捏得起了毛边。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });

            ContentPipeline.EnsureItemAsset(library.ItemAssets, ItemFolder + "/D_Item_DutyRoster.asset", item =>
            {
                item.ItemId = "duty_roster";
                item.DisplayName = "一沓空白值日表";
                item.Description = "教务油印的新表，红表头还香着，第一行空着等人写名字。";
                item.Effect = ItemUseEffect.None;
                item.EffectAmount = 0f;
                item.MaxStack = 1;
            });
        }

        // ──────────────────────────────────────────────
        // 跑腿清单（Unity SceneSetupTool.EnsureErrandAssets 字面量逐字）
        // ──────────────────────────────────────────────

        private static void EnsureErrandAssets(ContentLibrary library, List<string>? errors)
        {
            // 早餐跑腿（F-0011，既有）
            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandBreakfastId,
                RequesterNpcId = "roommate_a",
                Title = "帮周晚带早餐",
                Description = "早自习前答应了她：早餐时段内去食堂窗口取一份早餐，" +
                              "再回宿舍楼前广场交给她。过了早餐时段就作废。",
                ItemPlaceName = "食堂早餐窗口",
                DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "canteen_breakfast",
                ItemCount = 1,
                AcceptFrom = TimePeriod.Dawn,
                AcceptTo = TimePeriod.MorningStudy,
                DeadlinePeriod = TimePeriod.Breakfast,
                TrustReward = 10,
                SanityReward = 3f,
                ExpireNotice = "食堂窗口把餐盘摞起来了，周晚的早餐没等到——这趟作废。",
                Repeatable = true
            });

            // D1 日常帮助小任务（F-0013-D1）：带饭 / 占座 / 抄作业，皆为每日可重复的信任+ 跑腿。
            // 三趟各占一个互不相干的时段（午餐 / 早自习 / 自由活动），同一时刻至多 1 个可接，
            // 不会踩 ErrandManager 单任务槽限制；信任度由 DialogueSystem 经 ErrandCompletedEvent 记账。
            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandBringMealId,
                RequesterNpcId = "roommate_a",
                Title = "帮周晚带午饭",
                Description = "周晚中午被组长留住帮忙，托你午餐时段去食堂窗口取一份便当，再交给她。过了午餐时段就作废。",
                ItemPlaceName = "食堂便当柜",
                DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "lunch_box",
                ItemCount = 1,
                AcceptFrom = TimePeriod.Lunch,
                AcceptTo = TimePeriod.Lunch,
                DeadlinePeriod = TimePeriod.Lunch,
                TrustReward = 8,
                SanityReward = 2f,
                ExpireNotice = "午餐窗口收了，周晚的便当没等到——这趟作废。",
                Repeatable = true
            });

            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandReserveSeatId,
                RequesterNpcId = "roommate_a",
                Title = "帮周晚占座",
                Description = "午休时周晚要去自习室，托你趁午休去教学楼步道取一张占座条，再交给她。过了午休时段就作废。",
                ItemPlaceName = "教学楼步道",
                DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "seat_tag",
                ItemCount = 1,
                AcceptFrom = TimePeriod.NoonBreak,
                AcceptTo = TimePeriod.NoonBreak,
                DeadlinePeriod = TimePeriod.NoonBreak,
                TrustReward = 6,
                SanityReward = 1f,
                ExpireNotice = "午休结束，占座条没送到——这趟作废。",
                Repeatable = true
            });

            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandCopyHomeworkId,
                RequesterNpcId = "roommate_a",
                Title = "帮周晚抄作业",
                Description = "晚自习后周晚要补作业，托你自由活动时段取一叠作业纸，再交给她。过了自由活动时段就作废。",
                ItemPlaceName = "教学楼步道",
                DeliverPlaceName = "宿舍楼前广场·周晚",
                ItemId = "homework_sheet",
                ItemCount = 1,
                AcceptFrom = TimePeriod.FreeTime,
                AcceptTo = TimePeriod.FreeTime,
                DeadlinePeriod = TimePeriod.FreeTime,
                TrustReward = 6,
                SanityReward = 1f,
                ExpireNotice = "自由活动结束，作业纸没送到——这趟作废。",
                Repeatable = true
            });

            // T5b·赵蕾「送值日表」：接单窗=清晨（D1 四趟都没占的时段），交付截至晨练。
            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandRosterId,
                RequesterNpcId = "roommate_c",
                Title = "替赵蕾领值日表",
                Description = "教务重印值日表，赵蕾托你清晨去教导处领一沓空白表，晨练前交到她手里。" +
                              "过了晨练就作废——表头等着填名字。",
                // 教导处=二号楼（序章：进门左手第二栋楼，二楼）；取物柱立在二号楼南门口。
                ItemPlaceName = "二号楼（教务处）门口",
                DeliverPlaceName = "宿舍楼前广场·赵蕾",
                ItemId = "duty_roster",
                ItemCount = 1,
                AcceptFrom = TimePeriod.Dawn,
                AcceptTo = TimePeriod.Dawn,
                DeadlinePeriod = TimePeriod.MorningExercise,
                TrustReward = 8,
                SanityReward = 2f,
                ExpireNotice = "晨练集合铃响过，值日表还没到手——这趟作废。",
                Repeatable = true
            });

            // T5b·李笑「代取包裹」：接单窗=晚自习（与作业纸的自由活动错开一格），
            // 交付截至熄灯前。她少求人，这趟的 Trust 给足。
            ContentPipeline.UpsertErrand(library.ErrandCatalog, new ErrandDef
            {
                Id = ErrandParcelId,
                RequesterNpcId = "roommate_b",
                Title = "替李笑取包裹",
                Description = "李笑的家里寄了包裹到传达室，扣了两天。她托你下了晚自习顺路捎回来，" +
                              "熄灯前交给她。过了时段传达室落锁，这趟作废。",
                ItemPlaceName = "传达室门口",
                DeliverPlaceName = "宿舍楼前广场·李笑",
                ItemId = "mail_parcel",
                ItemCount = 1,
                AcceptFrom = TimePeriod.EveningStudy,
                AcceptTo = TimePeriod.EveningStudy,
                DeadlinePeriod = TimePeriod.DormitoryDuty,
                TrustReward = 8,
                SanityReward = 2f,
                ExpireNotice = "传达室落了锁，包裹还压在架子上——这趟作废。",
                Repeatable = true
            });
        }

        // ──────────────────────────────────────────────
        // NPC 与对话资产（Unity SceneSetupTool.EnsureNpcAssets 字面量逐字）
        // ──────────────────────────────────────────────

        private static void EnsureNpcAssets(ContentLibrary library, ContentReport report, List<string>? errors)
        {
            // M4·T1 量产管线：对话句的唯一真源在 ContentDrafts。首建资产直接带草稿行；
            // 已存在则按草稿幂等补入/同步标量字段（本库首建后 upsert 恒 0，防挤占自证见测试）。
            DialogueData dlgA = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueAPath, "dlg_roommate_a", ContentDrafts.DialogueLines("dlg_roommate_a"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgA, ContentDrafts.DialogueLines("dlg_roommate_a"), errors);

            DialogueData dlgB = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueBPath, "dlg_roommate_b", ContentDrafts.DialogueLines("dlg_roommate_b"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgB, ContentDrafts.DialogueLines("dlg_roommate_b"), errors);

            // M4·T2 赵蕾（对铺·体育生·宿舍长）从 0 到 1：草稿经同一管线首建落盘。
            // M5·T5b 起本对话也有跑腿选项（dutyhub 枢纽行，与 dlgB hubL 同款）。
            DialogueData dlgC = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueCPath, "dlg_roommate_c", ContentDrafts.DialogueLines("dlg_roommate_c"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgC, ContentDrafts.DialogueLines("dlg_roommate_c"), errors);

            // M5·T5c 课代表（功能角色首批）：草稿走同一管线落盘。NpcId=class_rep——
            // 信任账本与 DialogueSystem.GetTrust 同源（T4 已证通用），无需任何账本改动。
            DialogueData dlgRep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueRepPath, "dlg_class_rep", ContentDrafts.DialogueLines("dlg_class_rep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgRep, ContentDrafts.DialogueLines("dlg_class_rep"), errors);

            // M4 遗留队列②续批·班主任：同一管线落盘。NpcId=homeroom。
            DialogueData dlgHomeroom = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueHomeroomPath, "dlg_homeroom", ContentDrafts.DialogueLines("dlg_homeroom"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgHomeroom, ContentDrafts.DialogueLines("dlg_homeroom"), errors);

            // M4 遗留队列②尾批·科任：同一管线落盘。NpcId=subject。
            DialogueData dlgSubject = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueSubjectPath, "dlg_subject", ContentDrafts.DialogueLines("dlg_subject"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgSubject, ContentDrafts.DialogueLines("dlg_subject"), errors);

            // P7 批 3e-2：考前夜三选一（day7 熄灯后选择器优先）
            DialogueData dlgExamEve = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueExamEvePath, "dlg_exam_eve", ContentDrafts.DialogueLines("dlg_exam_eve"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgExamEve, ContentDrafts.DialogueLines("dlg_exam_eve"), errors);

            // v0.2 序章：新开局播一次（不是 NPC 交互，由 PrologueDirector 播放）
            DialogueData dlgPrologue = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueProloguePath, "dlg_prologue", ContentDrafts.DialogueLines("dlg_prologue"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgPrologue, ContentDrafts.DialogueLines("dlg_prologue"), errors);

            // v0.2 第一天：班主任点名（前三天一次性，选择器特判优先）
            DialogueData dlgHomeroomFirst = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueHomeroomFirstPath, "dlg_homeroom_first",
                ContentDrafts.DialogueLines("dlg_homeroom_first"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgHomeroomFirst, ContentDrafts.DialogueLines("dlg_homeroom_first"), errors);

            // v0.2 第二天下午：领被褥（T7 #2 起由宿舍楼前 NPC_Logistics 后勤老师的默认对话承载）
            DialogueData dlgIssueSupplies = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueIssueSuppliesPath, "dlg_issue_supplies",
                ContentDrafts.DialogueLines("dlg_issue_supplies"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgIssueSupplies, ContentDrafts.DialogueLines("dlg_issue_supplies"), errors);

            // v0.2 第六天放学：传达室电话（一次性叙述场）
            DialogueData dlgPhoneHome = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialoguePhoneHomePath, "dlg_phone_home",
                ContentDrafts.DialogueLines("dlg_phone_home"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgPhoneHome, ContentDrafts.DialogueLines("dlg_phone_home"), errors);

            // v0.2 第二批 day4–9 其余五场
            string[] secondBatchIds =
            {
                "dlg_midterm_day", "dlg_score_board", "dlg_term_end_night",
                "dlg_winter_leave", "dlg_winter_return", "dlg_term_start",
                "dlg_blackout", "dlg_first_mock", "dlg_mock_score", "dlg_knee", "dlg_parent_meeting",
                "dlg_graduation_photo", "dlg_second_mock",
                "dlg_gaokao_day1", "dlg_gaokao_day2", "dlg_last_day",
            };
            foreach (string id in secondBatchIds)
            {
                DialogueData dlg = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                    ContentDrafts.PathFor(id), id, ContentDrafts.DialogueLines(id));
                report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                    dlg, ContentDrafts.DialogueLines(id), errors);
            }

            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgAHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueAHookPath, "dlg_roommate_a_hook", ContentDrafts.DialogueLines("dlg_roommate_a_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgAHook, ContentDrafts.DialogueLines("dlg_roommate_a_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgADeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueADeepPath, "dlg_roommate_a_deep", ContentDrafts.DialogueLines("dlg_roommate_a_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgADeep, ContentDrafts.DialogueLines("dlg_roommate_a_deep"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgBHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueBHookPath, "dlg_roommate_b_hook", ContentDrafts.DialogueLines("dlg_roommate_b_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgBHook, ContentDrafts.DialogueLines("dlg_roommate_b_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgBDeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueBDeepPath, "dlg_roommate_b_deep", ContentDrafts.DialogueLines("dlg_roommate_b_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgBDeep, ContentDrafts.DialogueLines("dlg_roommate_b_deep"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgCHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueCHookPath, "dlg_roommate_c_hook", ContentDrafts.DialogueLines("dlg_roommate_c_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgCHook, ContentDrafts.DialogueLines("dlg_roommate_c_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgCDeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueCDeepPath, "dlg_roommate_c_deep", ContentDrafts.DialogueLines("dlg_roommate_c_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgCDeep, ContentDrafts.DialogueLines("dlg_roommate_c_deep"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgRepHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueRepHookPath, "dlg_class_rep_hook", ContentDrafts.DialogueLines("dlg_class_rep_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgRepHook, ContentDrafts.DialogueLines("dlg_class_rep_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgRepDeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueRepDeepPath, "dlg_class_rep_deep", ContentDrafts.DialogueLines("dlg_class_rep_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgRepDeep, ContentDrafts.DialogueLines("dlg_class_rep_deep"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgHomeroomHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueHomeroomHookPath, "dlg_homeroom_hook", ContentDrafts.DialogueLines("dlg_homeroom_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgHomeroomHook, ContentDrafts.DialogueLines("dlg_homeroom_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgHomeroomDeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueHomeroomDeepPath, "dlg_homeroom_deep", ContentDrafts.DialogueLines("dlg_homeroom_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgHomeroomDeep, ContentDrafts.DialogueLines("dlg_homeroom_deep"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgSubjectHook = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueSubjectHookPath, "dlg_subject_hook", ContentDrafts.DialogueLines("dlg_subject_hook"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgSubjectHook, ContentDrafts.DialogueLines("dlg_subject_hook"), errors);
            // P7 批 3a：钩子/深交段（选择器按一次性标记与信任档位取用）
            DialogueData dlgSubjectDeep = ContentPipeline.EnsureDialogueAsset(library.DialogueAssets,
                ContentDrafts.DialogueSubjectDeepPath, "dlg_subject_deep", ContentDrafts.DialogueLines("dlg_subject_deep"));
            report.DialogueUpsertChanged += ContentPipeline.UpsertDialogue(
                dlgSubjectDeep, ContentDrafts.DialogueLines("dlg_subject_deep"), errors);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_RoommateA.asset",
                "roommate_a", "周晚（上铺）", dlgA);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_RoommateB.asset",
                "roommate_b", "李笑（值日生）", dlgB);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_RoommateC.asset",
                "roommate_c", "赵蕾（对铺）", dlgC);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_ClassRep.asset",
                "class_rep", "课代表", dlgRep);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_Homeroom.asset",
                "homeroom", "班主任", dlgHomeroom);
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_Subject.asset",
                "subject", "科任", dlgSubject);
            // T7 #2 遗留补齐（2026-12-16）：「领东西」场后勤老师实体化——NpcId=logistics，默认对话复用
            // dlg_issue_supplies。不新增对话资产（仍 39 份）；NPC 6→7、资产总量 60→61。
            ContentPipeline.EnsureNpcAsset(library.NpcAssets, NpcFolder + "/D_NPC_Logistics.asset",
                "logistics", "后勤老师", dlgIssueSupplies);

            // 跑腿选项补进已落库的对话（F-0011 + D1）：早餐 + 3 日常帮助，各自带独立的
            // 接/交选项与回复句，互不相干。对话面板最多同时显示 4 行，但跑腿接/交选项经
            // IsChoiceAvailable 门控互斥可见——同一时刻最多 1 接 + 1 交在场，不会溢出。
            if (ContentPipeline.EnsureErrandChoices(dlgA, "start", ErrandBreakfastId, "errand_take", "errand_done",
                acceptLabel: "答应她：去食堂窗口带一份早餐",
                deliverLabel: "把早餐交给她",
                acceptText: "她揉了揉眼睛：「行，那我等着。过了早饭点我可不吃了。」\n" +
                            "（跑腿：早餐时段内去食堂窗口取一份早餐，再回来交给她。过期作废）",
                deliverText: "她把餐盘接过去，先喝了口粥，含混地说了句谢了，下回帮你占座。"))
                report.ErrandChoicesChanged++;

            if (ContentPipeline.EnsureErrandChoices(dlgA, "start", ErrandBringMealId, "meal_take", "meal_done",
                acceptLabel: "答应她：中午去食堂带一份便当",
                deliverLabel: "把便当交给她",
                acceptText: "她点点头：「中午我走不开，麻烦你了。过了饭点我可不收。」\n" +
                            "（跑腿：午餐时段内去食堂便当柜取一份便当，再回来交给她。过期作废）",
                deliverText: "她接过保温桶，揭开盖看了一眼：「还是热的。谢了。」"))
                report.ErrandChoicesChanged++;

            if (ContentPipeline.EnsureErrandChoices(dlgA, "start", ErrandReserveSeatId, "seat_take", "seat_done",
                acceptLabel: "答应她：午休去教学楼帮她带占座条",
                deliverLabel: "把占座条交给她",
                acceptText: "她拍拍你肩：「下午自习室没位子，午休帮我把占座条带回来。」\n" +
                            "（跑腿：午休时段去教学楼步道取一张占座条，再回来交给她。过期作废）",
                deliverText: "她把占座条压在桌角，冲你比了个「没问题」的手势。"))
                report.ErrandChoicesChanged++;

            if (ContentPipeline.EnsureErrandChoices(dlgA, "start", ErrandCopyHomeworkId, "hw_take", "hw_done",
                acceptLabel: "答应她：自由活动时段帮她取作业纸",
                deliverLabel: "把作业纸交给她",
                acceptText: "她递来一支笔：「晚自习前把作业补了，自由活动时段去取纸。」\n" +
                            "（跑腿：自由活动时段去教学楼取一叠作业纸，再回来交给她。过期作废）",
                deliverText: "她翻了翻你补的作业，挑眉：「字比我的还工整。」"))
                report.ErrandChoicesChanged++;

            // T5b 两趟：接单口=枢纽行（hubL/dutyhub，自带 2 个常驻普通选项保推进——
            // 纯线性行不可直接挂门控选项，全隐会卡在无 next 的行上，见 ContentDrafts 注释）。
            // 接/交由本补丁幂等插补；回复行正文在草稿里，此处同文仅作缺位补入。
            if (ContentPipeline.EnsureErrandChoices(dlgB, "hubL", ErrandParcelId, "parcel_take", "parcel_done",
                acceptLabel: "答应她：下了晚自习去传达室取包裹",
                deliverLabel: "把包裹交给她",
                acceptText: "她把台灯往自己那边拉了拉：「趁人少去。人多眼杂。」\n" +
                            "（跑腿：晚自习时段内去传达室取包裹，再回来交给她。过了晚自习作废）",
                deliverText: "她双手接过去，不当面拆，只捏了捏包纸的角：「是家里的东西。」" +
                             "这就算她今天说得最长的一句。"))
                report.ErrandChoicesChanged++;

            if (ContentPipeline.EnsureErrandChoices(dlgC, "dutyhub", ErrandRosterId, "roster_take", "roster_done",
                acceptLabel: "应下来：清晨去教导处领值日表",
                deliverLabel: "把值日表交给她",
                acceptText: "她撕了半张纸写上班号塞你手里：「就说是 203 的，赵蕾让取的。」\n" +
                            "（跑腿：清晨时段内去教导处领一沓值日表，交给赵蕾。过了晨练作废）",
                deliverText: "她数了数张数，点了头，当场在表头写下自己名字。打那以后，" +
                             "你值日那格她替你扫过两回。"))
                report.ErrandChoicesChanged++;
        }
    }
}
