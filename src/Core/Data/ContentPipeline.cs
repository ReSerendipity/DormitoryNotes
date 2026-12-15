using System;
using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// Godot 迁移注记（P2 第 2 批）：自源仓 Editor/ContentPipeline.cs + SceneSetupTool 的内容
    /// 侧 upsert 语义直迁为纯 C#（零引擎依赖，可进 xUnit 双轨）。与 Unity 版的三处环境差：
    /// ① AssetDatabase 落盘不存在——"资产"是调用方（ContentAssets）持有的内存实例表，
    ///   按 Unity 资产 path 作登记键；② Debug.LogError → errors 收集参数（List&lt;string&gt;?，
    ///   Unity 测试的 LogAssert.Expect 断言语义由测试侧 Contains 对应）；③ EditorUtility
    ///   SetDirty/SaveAssets/IsPersistent 持久化环节无对应物，判定口径落在返回值与 errors——
    ///   **第二轮 UpsertDialogue/UpsertErrand 变更必须为 0 即幂等自证**（Unity"重复执行
    ///   应为 0 日志"的单元级对应）。
    ///
    /// M4·T1 量产管线（源仓注释原样）：把 <see cref="ContentDrafts"/> 的草稿**幂等 upsert** 进
    /// 资产，并让"重复 id / 悬空跳转 / 空文本 / 新增占位句"在录入侧就吵（errors 记录 + 跳过坏行），
    /// 在自检侧必红（断言 errors 为空 + 对账"表 ↔ 资产"）。
    ///
    /// 为什么要它：EnsureDialogueAsset 走 ADR-0003「已存在不覆盖」，只往代码字面量加句
    /// 跑一百遍 Setup 也不会进资产（§6 坑表第一条）；批量量产必须走"按 id 查找→缺则补→
    /// 已存在则按草稿同步标量字段"的 upsert，且**重跑第二轮零补入**才算幂等自证。
    ///
    /// 覆写语义的边界（防挤掉运行时补丁）：已存在行只覆写 Speaker/Text/NextLineId，
    /// **刻意不覆写 Choices**——start 行的跑腿接/交选项由 EnsureErrandChoices 运行时插入，
    /// 草稿不登记它们，覆写即丢失。草稿里"新行"自带的 Choices 会随整行落盘。
    /// </summary>
    public static class ContentPipeline
    {
        /// <summary>事件目录登记键（Unity 资产路径逐字保留；.tres 批次落盘沿用同一份登记）。</summary>
        public const string SocialEventCatalogPath = "Assets/Data/D_SocialEventCatalog.asset";

        // ──────────────────────────────────────────────
        // 社交事件池（全量重写表：草稿即资产）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 幂等确保事件目录存在，并按草稿表全量重写。
        /// 目录级体检（空字段/语义写反/**重复 id**）逐条记入 errors 但仍落表——
        /// 故意塞重复 id 时自检必红，靠的就是"录入吵 + 审计兜"两层都看得见现场。
        /// （Unity：LoadAssetAtPath 或 CreateAsset → 本版：catalog 为空则新建，由调用方持有。）
        /// </summary>
        public static SocialEventCatalog EnsureSocialEventCatalog(SocialEventCatalog? catalog,
            List<string>? errors = null)
        {
            SocialEventCatalog ensured = catalog ?? new SocialEventCatalog();

            if (ensured.Events == null)
                ensured.Events = new List<SocialEventDef>();

            ensured.Events.Clear(); // 生成表：每次重写自己这批（同 ErrandCatalog 幂等口径）
            ensured.Events.AddRange(ContentDrafts.SocialEvents());

            foreach (string problem in ensured.DescribeProblems())
                errors?.Add("[SceneSetup] 生成的事件定义不合法：" + problem);

            return ensured;
        }

        // ──────────────────────────────────────────────
        // 对话资产（存在即对账、缺句即补入）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 幂等确保对话资产存在（首建时直接带上草稿行；已存在则原样返回，覆写交给 UpsertDialogue）。
        /// lines 传入的是草稿表构造出的**新**对象列表，这里只拷一份列表壳，避免与调用方共享 List 实例。
        /// （Unity：LoadAssetAtPath/CreateAsset 按 path → 本版：assets[path] 登记表。）
        /// </summary>
        public static DialogueData EnsureDialogueAsset(IDictionary<string, DialogueData> assets,
            string path, string dialogueId, List<DialogueLineData>? lines)
        {
            if (assets.TryGetValue(path, out DialogueData? existing))
                return existing;

            DialogueData asset = new DialogueData();
            asset.DialogueId = dialogueId;
            asset.Lines = lines != null ? new List<DialogueLineData>(lines) : new List<DialogueLineData>();
            assets[path] = asset;
            return asset;
        }

        /// <summary>
        /// 按 LineId 幂等 upsert 一批对话行，返回本轮补入/同步的行数（第二轮必须为 0）。
        /// 预检逐行自拒并记入 errors：空 LineId、空 Text、同批重复 LineId、跳转目标（含选项）
        /// 指向"既不在资产、也不在本批"的死路、**新增**行带"占位"标记（落库占位句已清零，
        /// 新内容不许再拿占位凑数）。
        /// </summary>
        public static int UpsertDialogue(DialogueData? dialogue, IReadOnlyList<DialogueLineData>? draft,
            List<string>? errors = null)
        {
            if (dialogue == null || draft == null)
                return 0;
            if (dialogue.Lines == null)
                dialogue.Lines = new List<DialogueLineData>();

            // 第一遍：批内自检（缺字段与批内重复 id 直接拒——重复必须红）
            var batchIds = new HashSet<string>();
            var wellFormed = new List<DialogueLineData>();
            foreach (DialogueLineData line in draft)
            {
                if (line == null || string.IsNullOrEmpty(line.LineId))
                {
                    errors?.Add("[ContentPipeline] 对话草稿含空 LineId 行，已拒绝（LineId 是对账与跳转的锚点）");
                    continue;
                }
                if (string.IsNullOrEmpty(line.Text))
                {
                    errors?.Add($"[ContentPipeline] 草稿行「{line.LineId}」：Text 为空，已拒绝（空句会进审计\"对话不允许空文本\"）");
                    continue;
                }
                if (!batchIds.Add(line.LineId))
                {
                    errors?.Add($"[ContentPipeline] 草稿行「{line.LineId}」：同批重复 LineId，已拒绝（后到者丢弃）");
                    continue;
                }
                wellFormed.Add(line);
            }

            // 可解析目标集 = 资产已有行 ∪ 本批将新增行（允许同批内互引）
            var known = new HashSet<string>();
            foreach (DialogueLineData existing in dialogue.Lines)
                if (existing != null && !string.IsNullOrEmpty(existing.LineId))
                    known.Add(existing.LineId);
            foreach (string id in batchIds)
                known.Add(id);

            // 第二遍：跳转闭合预检（悬空 NextLineId / 选项目标不存在的行整行拒）
            var accepted = new List<DialogueLineData>();
            foreach (DialogueLineData line in wellFormed)
            {
                bool ok = true;
                if (!string.IsNullOrEmpty(line.NextLineId) && !known.Contains(line.NextLineId))
                {
                    errors?.Add($"[ContentPipeline] 草稿行「{line.LineId}」：NextLineId→「{line.NextLineId}」不可解析，已拒绝");
                    ok = false;
                }
                if (ok && line.Choices != null)
                {
                    foreach (DialogueChoiceData choice in line.Choices)
                    {
                        if (choice != null && !string.IsNullOrEmpty(choice.NextLineId) && !known.Contains(choice.NextLineId))
                        {
                            errors?.Add($"[ContentPipeline] 草稿行「{line.LineId}」：选项「{choice.Label}」目标「{choice.NextLineId}」不可解析，整行已拒绝");
                            ok = false;
                            break;
                        }
                    }
                }
                if (ok)
                    accepted.Add(line);
            }

            // 第三遍：upsert。缺→补入；已存在→只同步标量三字段（Choices 见类注释，刻意不动）
            int changed = 0;
            foreach (DialogueLineData line in accepted)
            {
                DialogueLineData? existing = FindLine(dialogue, line.LineId);
                if (existing == null)
                {
                    if (line.Text.Contains("占位"))
                    {
                        errors?.Add($"[ContentPipeline] 新草稿行「{line.LineId}」带\"占位\"标记——新内容必须直接给可用正文（落库占位句已清零，不许再引入）");
                        continue;
                    }
                    dialogue.Lines.Add(line);
                    changed++;
                }
                else if (existing.Speaker != line.Speaker
                         || existing.Text != line.Text
                         || existing.Narration != line.Narration
                         || existing.NextLineId != line.NextLineId)
                {
                    existing.Speaker = line.Speaker;
                    existing.Text = line.Text;
                    existing.Narration = line.Narration;
                    existing.NextLineId = line.NextLineId;
                    changed++;
                    // Unity 在此打"已按草稿同步（upsert 覆写标量字段，Choices 不动）"信息日志——
                    // Godot 侧无编辑器日志面板，观测口径=changed 计数（幂等自证：第二轮为 0）
                }
            }

            return changed;
        }

        /// <summary>
        /// 遍历登记表，按草稿 upsert 已存在的对话资产；返回本轮补入/同步总句数。
        /// 登记表里"资产尚不存在"的条目会跳过并记入 errors——只靠物化流程兜底，
        /// 自检的"对话草稿已全量落盘"断言会因此红，不会静默漏量。
        /// </summary>
        public static int UpsertAllDraftDialogues(IDictionary<string, DialogueData> assets,
            List<string>? errors = null)
        {
            int total = 0;
            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                if (!assets.TryGetValue(reg.Path, out DialogueData? dialogue))
                {
                    errors?.Add($"[ContentPipeline] 对话草稿登记了「{reg.DialogueId}」但资产 {reg.Path} 不存在——" +
                                   "新建对话还需 NPC 资产与场景接线，请先跑 Setup Scene（本条已被审计对账断言钉住）");
                    continue;
                }
                total += UpsertDialogue(dialogue, ContentDrafts.DialogueLines(reg.DialogueId), errors);
            }
            return total;
        }

        /// <summary>按 LineId 找行（原 SceneSetupTool 私有版迁入，管线与跑腿补选项共用）。</summary>
        public static DialogueLineData? FindLine(DialogueData? dialogue, string lineId)
        {
            if (dialogue == null || dialogue.Lines == null)
                return null;

            for (int i = 0; i < dialogue.Lines.Count; i++)
            {
                DialogueLineData candidate = dialogue.Lines[i];
                if (candidate != null && candidate.LineId == lineId)
                    return candidate;
            }

            return null;
        }

        // ──────────────────────────────────────────────
        // 跑腿清单（Unity SceneSetupTool.UpsertErrand 直迁）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 幂等 upsert 一趟跑腿定义：定义自体检不过就跳过并记入 errors（宁可不派，
        /// 也不派一趟永远交付不掉的）。生成的表每次重写自己那几条，手工加在表里的
        /// 其它跑腿不动（改数值要能靠重跑生效）。
        /// </summary>
        public static void UpsertErrand(ErrandCatalog catalog, ErrandDef def, List<string>? errors = null)
        {
            string? problem = ErrandRules.DescribeProblem(def);
            if (problem != null)
            {
                errors?.Add($"[SceneSetup] 生成的跑腿定义「{def.Id}」不合法，已跳过：" + problem);
                return;
            }

            if (catalog.Errands == null)
                catalog.Errands = new List<ErrandDef>();

            int found = -1;
            for (int i = 0; i < catalog.Errands.Count; i++)
            {
                ErrandDef? existing = catalog.Errands[i];
                if (existing != null && existing.Id == def.Id)
                {
                    found = i;
                    break;
                }
            }

            if (found >= 0)
                catalog.Errands[found] = def;
            else
                catalog.Errands.Add(def);
        }

        // ──────────────────────────────────────────────
        // 物品清单（Unity SceneSetupTool.EnsureItemAsset/EnsureItemCatalog 直迁）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 幂等确保物品资产存在并返回（Unity：LoadAssetAtPath 按 path，缺则 CreateInstance
        /// + configure + CreateAsset）。遵循 ADR-0003：物品是纯数据，已存在则不覆盖
        /// （保留用户手改的数值）——本版语义：登记表命中即原实例返回。
        /// </summary>
        public static ItemData EnsureItemAsset(IDictionary<string, ItemData> assets, string path,
            Action<ItemData> configure)
        {
            if (assets.TryGetValue(path, out ItemData? existing))
                return existing;

            ItemData item = new ItemData();
            configure(item);
            assets[path] = item;
            return item;
        }

        /// <summary>
        /// 幂等重建物品清单：把登记表内全部物品写入对照表（Unity：FindAssets 扫描目录，
        /// 每次全量刷新 Items），使读档能把存档里的 ItemId 解析回资产。新增物品只要在
        /// 物化流程登记即自动纳入，无需改此处（ADR-0004）。
        /// </summary>
        public static ItemCatalog RefreshItemCatalog(ItemCatalog catalog,
            IDictionary<string, ItemData> itemAssets)
        {
            var items = new List<ItemData>();
            foreach (KeyValuePair<string, ItemData> entry in itemAssets)
                if (entry.Value != null)
                    items.Add(entry.Value);

            catalog.Items = items;
            return catalog;
        }

        // ──────────────────────────────────────────────
        // NPC 资产（Unity SceneSetupTool.EnsureNpcAsset 直迁）
        // ──────────────────────────────────────────────

        /// <summary>幂等确保 NPC 资产存在（已存在原样返回，ADR-0003 不覆盖）。</summary>
        public static NPCData EnsureNpcAsset(IDictionary<string, NPCData> assets, string path,
            string npcId, string displayName, DialogueData? dialogue)
        {
            if (assets.TryGetValue(path, out NPCData? existing))
                return existing;

            NPCData asset = new NPCData();
            asset.NpcId = npcId;
            asset.DisplayName = displayName;
            asset.DefaultDialogue = dialogue;
            assets[path] = asset;
            return asset;
        }

        // ──────────────────────────────────────────────
        // 跑腿选项插补（Unity SceneSetupTool.EnsureErrandChoices 直迁）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 幂等把跑腿选项补进一段对话：在 <paramref name="lineId"/> 那句上挂
        /// 「接下跑腿」与「交付物品」两个动作选项（互斥可见，见 DialogueSystem.IsChoiceAvailable），
        /// 并补上它们各自跳转的回复句。返回本轮是否有补入（重复执行必须 false = 幂等自证）。
        ///
        /// 存在理由：EnsureDialogueAsset 遵守 ADR-0003「已存在不覆盖」，
        /// 只改上面的字面量会让新选项永远进不到已落库的资产里——
        /// 实机表现为"跟周晚说什么都不提带饭的事"，而代码看起来是对的。
        /// </summary>
        public static bool EnsureErrandChoices(DialogueData? dialogue, string lineId,
            string errandId, string acceptLineId, string deliverLineId,
            string? acceptText = null, string? deliverText = null,
            string? acceptLabel = null, string? deliverLabel = null,
            List<string>? errors = null)
        {
            if (dialogue == null || dialogue.Lines == null)
                return false;

            DialogueLineData? line = FindLine(dialogue, lineId);

            if (line == null)
            {
                errors?.Add($"[SceneSetup] 对话「{dialogue.DialogueId}」里没有句子 {lineId}，" +
                               "跑腿选项未补入。请检查该资产是否被手改过。");
                return false;
            }

            if (line.Choices == null)
                line.Choices = new List<DialogueChoiceData>();

            bool changed = false;

            if (!HasErrandChoice(line, ErrandChoiceAction.Accept, errandId))
            {
                line.Choices.Insert(0, new DialogueChoiceData
                {
                    Label = acceptLabel ?? "答应她：去取了东西再回来交给她",
                    NextLineId = acceptLineId,
                    Action = ErrandChoiceAction.Accept,
                    ErrandId = errandId
                });
                changed = true;
            }

            if (!HasErrandChoice(line, ErrandChoiceAction.Deliver, errandId))
            {
                line.Choices.Insert(Math.Min(1, line.Choices.Count), new DialogueChoiceData
                {
                    Label = deliverLabel ?? "把东西交给她",
                    NextLineId = deliverLineId,
                    Action = ErrandChoiceAction.Deliver,
                    ErrandId = errandId
                });
                changed = true;
            }

            string acceptDefault = "她揉了揉眼睛：「行，那我等着。过了时候我可不收了。」\n" +
                                   "（跑腿：在对应时段内去取物品，再回来交给她。过期作废）";
            string deliverDefault = "她接过去，含混地说了句谢了。";

            if (EnsureErrandReplyLine(dialogue, acceptLineId, "周晚",
                    acceptText ?? acceptDefault))
                changed = true;

            if (EnsureErrandReplyLine(dialogue, deliverLineId, "周晚",
                    deliverText ?? deliverDefault))
                changed = true;

            return changed;
        }

        private static bool HasErrandChoice(DialogueLineData line, ErrandChoiceAction action, string errandId)
        {
            for (int i = 0; i < line.Choices.Count; i++)
            {
                DialogueChoiceData choice = line.Choices[i];
                if (choice != null && choice.Action == action && choice.ErrandId == errandId)
                    return true;
            }

            return false;
        }

        private static bool EnsureErrandReplyLine(DialogueData dialogue, string lineId,
            string speaker, string text)
        {
            if (FindLine(dialogue, lineId) != null)
                return false;

            dialogue.Lines.Add(ContentDrafts.Line(lineId, speaker, text));
            return true;
        }
    }
}
