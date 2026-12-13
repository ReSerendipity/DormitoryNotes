using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// Godot 迁移注记（P2 第 1 批）：自源仓 EditorTools 逐字直迁为纯 C# 数据真源——
    /// 正文零改动，120 条社交事件 + 6 份对话与源仓 ContentDrafts.cs 完全一致。Unity 的
    /// 资产路径常量保留为资产的稳定登记键（管线按 path 定位对话；.tres 落盘候后续批次，
    /// 届时以本表为唯一真源生成资产文件）。Editor 专属的 AssetDatabase 落盘/审计环节不在
    /// Godot 侧复刻，幂等 upsert/防挤占 Choices/占位句拒绝语义落在 ContentPipeline。
    /// M4·T1 量产管线的**草稿源表**：社交事件与核心 NPC 对话句的唯一真源。
    /// 这里是"表"，落盘资产是"表导出物"——量产（T2~T5）只在本文件加行，
    /// 由 <see cref="ContentPipeline"/> 幂等 upsert 进资产，SceneWiringAudit 对账
    /// "表 ↔ 资产"（改了表没跑 Setup 会被审计抓红，防 §6 坑表第一条"改了字面量但资产没变"）。
    ///
    /// 转写基线（2026-10-18 T1）：A 对话 13 句 = EnsureNpcAssets 原 5 句字面量
    /// + EnsureErrandChoices 补的 8 句回复行（speaker 固定"周远"）；B 对话 3 句；
    /// 事件 6 条 = EnsureSocialEventAssets 原字面量。**逐字转写**以保证首轮 upsert
    /// 对已落库资产 changed=0（第二轮 0 日志的幂等自证不被转写噪声污染）。
    /// start 行的跑腿接/交**选项**不转写进草稿（由 EnsureErrandChoices 继续维护）——
    /// upsert 对已存在行刻意不覆写 Choices，覆写会把运行时插进去的跑腿选项挤掉。
    ///
    /// 文本口径（GDD §13 + M4-Backlog P-4）：80-90 年代县城中学口语，短句、具体名词
    /// （饭卡/热水瓶/广播操/值日表/占座条），不文绉绉、不用现代网络语；
    /// 新句**不许带"占位"标记**（管线预检拒绝 + 审计"落库占位句 =0"双保险）。
    /// </summary>
    public static class ContentDrafts
    {
        /// <summary>
        /// DLG-06 台词终稿版本（2026-12-13）：19 份登记对话的正文冻结于此版本；
        /// 任何正文改动必须同时升版本并跑 ContentDraftsTests 的终稿体检。
        /// </summary>
        public const string TextVersion = "2026-12-13.1";

        /// <summary>对话资产登记项：dialogueId ↔ 落盘路径（管线与审计共用同一份登记）。</summary>
        public class DialogueRegistration
        {
            public string DialogueId = "";
            public string Path = "";
        }

        public const string DialogueAPath = "Assets/Data/NPCs/D_Dialogue_RoommateA.asset";
        public const string DialogueBPath = "Assets/Data/NPCs/D_Dialogue_RoommateB.asset";
        public const string DialogueCPath = "Assets/Data/NPCs/D_Dialogue_RoommateC.asset";
        // M5·T5c 功能角色首批：课代表（GDD §6.5 班级事务接口，事件 E39/E98 已两度埋线）
        public const string DialogueRepPath = "Assets/Data/NPCs/D_Dialogue_ClassRep.asset";
        // M4 遗留队列②续批：班主任（GDD §13 功能角色 ≥8 句档；R05 值日表埋线的点名发布人）
        public const string DialogueHomeroomPath = "Assets/Data/NPCs/D_Dialogue_Homeroom.asset";
        // M4 遗留队列②尾批：科任（≥8 句档；与课代表分工——收作业归他，竞赛/备考/办公室归我）
        public const string DialogueSubjectPath = "Assets/Data/NPCs/D_Dialogue_Subject.asset";
        public const string DialogueAHookPath = "Assets/Data/NPCs/D_Dialogue_RoommateA_Hook.asset";
        public const string DialogueADeepPath = "Assets/Data/NPCs/D_Dialogue_RoommateA_Deep.asset";
        public const string DialogueBHookPath = "Assets/Data/NPCs/D_Dialogue_RoommateB_Hook.asset";
        public const string DialogueBDeepPath = "Assets/Data/NPCs/D_Dialogue_RoommateB_Deep.asset";
        public const string DialogueCHookPath = "Assets/Data/NPCs/D_Dialogue_RoommateC_Hook.asset";
        public const string DialogueCDeepPath = "Assets/Data/NPCs/D_Dialogue_RoommateC_Deep.asset";
        public const string DialogueRepHookPath = "Assets/Data/NPCs/D_Dialogue_ClassRep_Hook.asset";
        public const string DialogueRepDeepPath = "Assets/Data/NPCs/D_Dialogue_ClassRep_Deep.asset";
        public const string DialogueHomeroomHookPath = "Assets/Data/NPCs/D_Dialogue_Homeroom_Hook.asset";
        public const string DialogueHomeroomDeepPath = "Assets/Data/NPCs/D_Dialogue_Homeroom_Deep.asset";
        public const string DialogueSubjectHookPath = "Assets/Data/NPCs/D_Dialogue_Subject_Hook.asset";
        public const string DialogueSubjectDeepPath = "Assets/Data/NPCs/D_Dialogue_Subject_Deep.asset";
        public const string DialogueExamEvePath = "Assets/Data/NPCs/D_Dialogue_ExamEve.asset";

        /// <summary>已登记的对话资产（dlg_roommate_c＝M4·T2 赵磊 0→1，32 句按 P-1"每人 ≥30 句"口径）。</summary>
        public static DialogueRegistration[] RegisteredDialogues()
        {
            return new[]
            {
                new DialogueRegistration { DialogueId = "dlg_roommate_a", Path = DialogueAPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_b", Path = DialogueBPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_c", Path = DialogueCPath },
                new DialogueRegistration { DialogueId = "dlg_class_rep", Path = DialogueRepPath },
                new DialogueRegistration { DialogueId = "dlg_homeroom", Path = DialogueHomeroomPath },
                new DialogueRegistration { DialogueId = "dlg_subject", Path = DialogueSubjectPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_a_hook", Path = DialogueAHookPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_a_deep", Path = DialogueADeepPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_b_hook", Path = DialogueBHookPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_b_deep", Path = DialogueBDeepPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_c_hook", Path = DialogueCHookPath },
                new DialogueRegistration { DialogueId = "dlg_roommate_c_deep", Path = DialogueCDeepPath },
                new DialogueRegistration { DialogueId = "dlg_class_rep_hook", Path = DialogueRepHookPath },
                new DialogueRegistration { DialogueId = "dlg_class_rep_deep", Path = DialogueRepDeepPath },
                new DialogueRegistration { DialogueId = "dlg_homeroom_hook", Path = DialogueHomeroomHookPath },
                new DialogueRegistration { DialogueId = "dlg_homeroom_deep", Path = DialogueHomeroomDeepPath },
                new DialogueRegistration { DialogueId = "dlg_subject_hook", Path = DialogueSubjectHookPath },
                new DialogueRegistration { DialogueId = "dlg_subject_deep", Path = DialogueSubjectDeepPath },
                new DialogueRegistration { DialogueId = "dlg_exam_eve", Path = DialogueExamEvePath },
            };
        }

        /// <summary>
        /// 社交事件池草稿（现有 6 条，D3 原样）。事件目录是全量重写表
        /// （Clear+AddRange），所以这里**就是**事件池的唯一来源；T4 每批直接在数组里加行。
        /// 数值口径：信任±小额、理智±轻、压抑缓解为主（结算走既有 Restore/Drain/AddTrust 通道）。
        /// </summary>
        public static SocialEventDef[] SocialEvents()
        {
            return new[]
            {
                new SocialEventDef
                {
                    Id = "conflict_money", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周远试探着开口想跟你借钱，话到一半自己咽了回去——气氛僵了一下。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 3f, Seed = 11
                },
                new SocialEventDef
                {
                    Id = "conflict_quarrel", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "为一点小事你俩拌了句嘴，谁也没让谁。宿舍安静得有点难熬。",
                    TrustDelta = -4, SanityDelta = -2f, PressureDelta = 5f, Seed = 23
                },
                new SocialEventDef
                {
                    Id = "conflict_isolation", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "午饭时周远跟别人一桌坐，没叫你。你没说什么，就是有点堵。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 37
                },
                new SocialEventDef
                {
                    Id = "reconcile_share", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "周远把家里寄来的橘子分了你一半，剥着皮聊了两句，气氛松下来。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 5
                },
                new SocialEventDef
                {
                    Id = "reconcile_note", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "周远主动把笔记借你抄，笔迹乱得像鬼画符，但你心里暖了一下。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 2
                },
                new SocialEventDef
                {
                    Id = "reconcile_step", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他为前两天的事递了个台阶，你们装作没发生过，翻篇了。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 13
                },

                // ── M4·T4 首批 +30（P-3 拍板）：冲突 15 / 和解 15 按对追加；
                // NpcId 分布到三名室友（各 5+5）——Settle 按 def.NpcId 记信任、账本对 b/c 通；
                // 采样加权仍是原型口径（Director 单信任源，多 NPC 分组为其后续，T4 不动运行期语义）。
                // 数值走既有口径：信任 ±1~4、理智 ±1~2、压抑 ±2~6（和解给喘息）。
                // seed 全表互不相同（确定性节律的分布参数）；文本年代口语、零占位、
                // 不绑星期专属状态（触发=跨天抽点，与值日/课表无对撞面）。

                // 周远（失眠话痨）：夜聊/打水/占座/借笔记的日常摩擦与和好
                new SocialEventDef
                {
                    Id = "conflict_nighttalk", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周远的夜聊聊过了熄灯点，被外头值日生敲了门。连累你挨了半宿静。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 41
                },
                new SocialEventDef
                {
                    Id = "conflict_waterforget", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "他托你捎的热水，你忘了。缸子在窗台凉透了，他没说啥，自己又去打了一趟。",
                    TrustDelta = -3, SanityDelta = 0f, PressureDelta = 4f, Seed = 53
                },
                new SocialEventDef
                {
                    Id = "conflict_joke", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你拿他数羊的事在人家面前学了一遍。他脸挂了，两晚没搭理你。",
                    TrustDelta = -4, SanityDelta = -1f, PressureDelta = 5f, Seed = 67
                },
                new SocialEventDef
                {
                    Id = "conflict_notewet", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "借你的笔记让雨浸了，字糊了一片。他翻到头，一句没说，合上了。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 79
                },
                new SocialEventDef
                {
                    Id = "conflict_bump", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "半宿你翻身撞了床柱，他咳嗽一声，把被子蒙过去。这一夜谁都没再出声。",
                    TrustDelta = -1, SanityDelta = -1f, PressureDelta = 2f, Seed = 83
                },
                new SocialEventDef
                {
                    Id = "reconcile_waterfill", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他跑早操前把水打回来，也给你灌满一瓶。像顺手，可瓶摆在你床头。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 89
                },
                new SocialEventDef
                {
                    Id = "reconcile_secret", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "熄灯后他侧过头，讲了件只跟你说过的事。讲到两点你也没困。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 97
                },
                new SocialEventDef
                {
                    Id = "reconcile_pickles", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他从食堂捎回半份腌白菜，说是家里寄的，非要你尝尝咸淡。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 101
                },
                new SocialEventDef
                {
                    Id = "reconcile_windowsit", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "自习室他给你占下靠窗座，自己那本习题压在你桌上——占座条都没揭。",
                    TrustDelta = 2, SanityDelta = 0f, PressureDelta = -2f, Seed = 107
                },
                new SocialEventDef
                {
                    Id = "reconcile_dormlaugh", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他讲了个自己的段子，自己先笑，把全宿舍都逗醒了。那点闷气笑没了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 113
                },

                // 李笑（内卷省吃）：错题/小灯/家信/值日——安静人的别扭与照拂
                new SocialEventDef
                {
                    Id = "conflict_answerwrong", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "抄了李笑的习题，错了俩。他没说啥，把自己的本往回收了半掌。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 127
                },
                new SocialEventDef
                {
                    Id = "conflict_addmeat", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你替他说「加块肉」，他皱眉把你拦下。窗口前安静了一瞬，脸有点挂不住。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 131
                },
                new SocialEventDef
                {
                    Id = "conflict_biglight", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "他正钻被窝做题，你错手拉亮了大灯。他那一笔划出格，半天没言语。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 139
                },
                new SocialEventDef
                {
                    Id = "conflict_letterloud", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "传达室喊「李笑家里来信」，你顺嘴学了一遍。他把信塞进枕头底下，没吭声。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 149
                },
                new SocialEventDef
                {
                    Id = "conflict_dutyleave", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "轮他值日你提前溜了，他一个人拖完地。第二天黑板的值日表上多了一行小字。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 157
                },
                new SocialEventDef
                {
                    Id = "reconcile_eraser", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他把一块新橡皮掰成两半，半块搁在你桌角。动作生硬，一句话没有。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 163
                },
                new SocialEventDef
                {
                    Id = "reconcile_wrongbook", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "李笑把错题沓抱过来搁你架上，说了句「抄我的吧」，人就转回去了。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 173
                },
                new SocialEventDef
                {
                    Id = "reconcile_hallway", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "锁宣传栏那晚他在楼梯口等你。嘴上说的是楼道风大，不是等你。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 179
                },
                new SocialEventDef
                {
                    Id = "reconcile_bottle", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你熄灯前把暖水递到他床里侧。他先摁进被窝，过了一会儿说：是热的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 181
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoelace", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他鞋带断了拿铁丝拧。体育生要打趣，他自己先笑了，笑得挺响。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 191
                },

                // 赵磊（体育生·宿舍长）：晨跑/单杠/水房/查寝——直筒子的摩擦与照拂
                new SocialEventDef
                {
                    Id = "conflict_morningsleep", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "他喊你晨跑，你回了句「困」又睡过去。他出门那一下，门关得比平时重。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 193
                },
                new SocialEventDef
                {
                    Id = "conflict_pullups", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "测单杠他给你数数，数串了行，你少算了三个。你俩谁也没提这茬。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 197
                },
                new SocialEventDef
                {
                    Id = "conflict_hotwater", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "水房热水你接多了，剩的半瓶泼在池台。他端着盆站到别的龙头，没说你。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 199
                },
                new SocialEventDef
                {
                    Id = "conflict_checkanswer", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "查寝你替他应了一声，被值日生记了俩。他没告状，下铺脸绷着。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 211
                },
                new SocialEventDef
                {
                    Id = "conflict_ballpass", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "球场你传他传晚了，球丢了。他摆摆手，后半截再没朝你要过球。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 2f, Seed = 223
                },
                new SocialEventDef
                {
                    Id = "reconcile_waterdrop", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "早操铃没响他先回来，一瓶热水搁你床柱上。没说给你的，可瓶上还有热气。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 227
                },
                new SocialEventDef
                {
                    Id = "reconcile_curtain", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "查寝的灯扫过来前，他把帘子替你拉严了。嘴上说一句：别讲话。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 233
                },
                new SocialEventDef
                {
                    Id = "reconcile_slowrun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "跑到半圈他放慢半步，跟你并了肩。头也不回，说了句：顺着气。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 239
                },
                new SocialEventDef
                {
                    Id = "reconcile_thermos", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "他教你拿钳子正暖水瓶的把手。弄好了他把瓶塞你手里：下回自己弄。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 241
                },
                new SocialEventDef
                {
                    Id = "reconcile_squatback", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "测引体他蹲在你后头让你踩着背借力。闷哼一声，腰又挺直了。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 251
                },

                // ── M4 续批（事件池第二批 +30，2026-10-20）：仍按对追加（本批 15/15，全池 33/33）；
                // a/b/c 各 5+5；seed 257 起全表互异；数值口径同前（信任 ±1~4、理智 ±1~2、压抑 ±2~6）。
                // 埋线呼应：李笑"白球鞋"接对话 m3 线、"水果糖"接 f2 学费线；赵磊"传球/借钥匙"接
                // reconcile_slowrun/reconcile_curtain 的照拂升级；周远批接夜聊/占座/家信母题。

                // 周远 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_nightwhisper", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周远拉着你唠过了熄灯点，值日生敲门记了俩名字。你怨他，他嘟囔：记名怕啥——可流动红旗悬了。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 2f, Seed = 257
                },
                new SocialEventDef
                {
                    Id = "conflict_towel", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "他借你毛巾三天没还。你一提，他一拍头——那毛巾在他床底下都沤出味了。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 263
                },
                new SocialEventDef
                {
                    Id = "conflict_passnote", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "自习课你俩传条子，课代表把条子拍在桌沿：交不交？周远先笑了，你没笑。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 269
                },
                new SocialEventDef
                {
                    Id = "conflict_letterstare", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "他凑过来瞅你手里的家信，你顺手折了。他的手在半空停了一下，讪讪收回去。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 271
                },
                new SocialEventDef
                {
                    Id = "conflict_ballbed", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "球塞在周远床底下，他训练时一脚把它踢了出来，再蹬回你床边——没弯腰捡。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 447
                },
                // 周远 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_bun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他跑早操顺手捎回俩馒头，扔你一个：接着。还烫手——他自己那个先咬了半口。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 281
                },
                new SocialEventDef
                {
                    Id = "reconcile_alarm", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你睡过了，他摇醒你、又在门口替你挡了一嘴。早操缺半拍，没人查出来。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 293
                },
                new SocialEventDef
                {
                    Id = "reconcile_story", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他说起小时候县里的社戏，声音越压越低。那晚你没怎么翻身，他也没怎么说话。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 307
                },
                new SocialEventDef
                {
                    Id = "reconcile_umbrella", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "下雨你被困在教室，他折回来打伞接你。俩人一伞，他半边肩膀淋透了。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 311
                },
                new SocialEventDef
                {
                    Id = "reconcile_frost", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "早上玻璃上霜，他划了个小人说像你。你凑近一瞧：那明明像李笑。宿舍笑作一团。",
                    TrustDelta = 2, SanityDelta = 2f, PressureDelta = -4f, Seed = 313
                },

                // 李笑 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_latenight", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你夜里回屋拉了大灯。李笑的笔尖洇过格，没说啥，把小夜灯往里挪了挪——挪得离你更远。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 317
                },
                new SocialEventDef
                {
                    Id = "conflict_moneyforget", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "打饭借了李笑半张饭票，说好周一还，忘了。那几天他买饭总盯着自己那张票看。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 331
                },
                new SocialEventDef
                {
                    Id = "conflict_notebook", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "借他错题本你翻页太猛，撕下半页毛边。他拿回去把毛边压平，没说你的不是。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 337
                },
                new SocialEventDef
                {
                    Id = "conflict_curtainpull", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你俩夜聊声压不住，李笑把帘子蒙过了头。这一宿，他那帘子没再掀开。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 343
                },
                new SocialEventDef
                {
                    Id = "conflict_noseypaper", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "讲评卷你瞟他的答卷，他手一盖，把卷子往怀里挪了半寸。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 347
                },
                // 李笑 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_seatwarm", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "冬天他先把凳子挪到炉边、替你焐热了才坐回去。就一个字：坐。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 359
                },
                new SocialEventDef
                {
                    Id = "reconcile_correct", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他拿红笔给你圈错题，圈完把笔帽扣上。没说那句早跟你讲。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 367
                },
                new SocialEventDef
                {
                    Id = "reconcile_candy", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "月考完你桌角多了半块水果糖，他说是家里捎多了。你知道他家紧，糖还是收了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 373
                },
                new SocialEventDef
                {
                    Id = "reconcile_hotwater", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他暖壶灌满，见你没去水房，默默给你缸子也续了一杯，放回你桌上。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 379
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoes", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他爸应他的白球鞋真买来了。他打饭回来专绕着水洼走，冲人笑了一下——头一回那么爱笑。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -4f, Seed = 383
                },

                // 赵磊 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_dawnnoise", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "熄灯后你俩又唠上，对铺的床杆停了。赵磊打水回来把脸盆搁得很响，骂了句不懂暗号。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 389
                },
                new SocialEventDef
                {
                    Id = "conflict_balllate", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "班赛你晚到，缺人让外班抢下俩球。赵磊拧着眉：下回准时，或者别来。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 397
                },
                new SocialEventDef
                {
                    Id = "conflict_uniform", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "湿衣服挂他椅背上，把他训练服洇湿一片。他拎起来抖了两把，搭到外线去了。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 401
                },
                new SocialEventDef
                {
                    Id = "conflict_sneaklight", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你摸黑看闲书，赵磊把手电收走攥着，站了三秒才还。对铺一宿没动静。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 409
                },
                new SocialEventDef
                {
                    Id = "conflict_washday", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "周日大洗他占住俩龙头，你端着盆站着。他让出半个眼儿，脸上不松。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 419
                },
                // 赵磊 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_pass", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "班赛他连传你仨球，第三个进了。赵磊冲你点头——一天里唯一一回。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -4f, Seed = 421
                },
                new SocialEventDef
                {
                    Id = "reconcile_keytrust", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "放假前锁门，他把钥匙塞给你：看着屋。回来钥匙还在你手里，他就俩字——行啊。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 431
                },
                new SocialEventDef
                {
                    Id = "reconcile_coat", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "早操风硬，他把旧训练服扔过来：穿，哆嗦成那样。话糙，手挺轻。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 433
                },
                new SocialEventDef
                {
                    Id = "reconcile_snowball", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "初雪他忘了队列，拽上周远和你打雪仗，被老师记了名——仨人笑到肚子疼。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -5f, Seed = 439
                },
                new SocialEventDef
                {
                    Id = "reconcile_halfmop", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你拖完楼梯提桶下楼，赵磊迎面接过半桶，一句没讲。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 443
                },

                // ── 第三批 +30（2026-10-20，proto.58）：按对追加，全池 48/48；a/b/c 各 5+5；
                // seed 449~631 与前 66 个全互异；数值口径同前；埋线：E-snowpush 接白球鞋（E56），
                // conflict_lockup/keyreturn 接钥匙母题（E63），reconcile_notes 接错题本（E49/E53）。

                // 周远 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_nightwatch", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你替他值夜等广播室回信，等到十点他没来——信也没来。他第二天自己去了，没叫你。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 449
                },
                new SocialEventDef
                {
                    Id = "conflict_snowgrave", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你堆的雪人让他半夜起来尿尿碰塌了头。他心疼雪人不敢心疼你，站在门口念叨了一宿。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 457
                },
                new SocialEventDef
                {
                    Id = "conflict_waterfight", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "水房你俩抢水斗起水仗，湿着回去被赵磊逮个正着。周远嘴快说是你起的头——你没起。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 463
                },
                new SocialEventDef
                {
                    Id = "conflict_quarrelcloth", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "擦窗的抹布你俩一人拽一头，拽断了。你俩一人一半，谁也甭想擦全。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 467
                },
                new SocialEventDef
                {
                    Id = "conflict_sickbed", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周远装病逃早操，半句谎替你圆得严严实实，被查出来记俩名。他怨你嘴不严——可你也冤。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 471
                },
                // 周远 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_nightcap", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他把他那顶带耳朵的棉帽借你戴一宿，早上帽子回到他头上，耳朵是支棱着的，人是清醒的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 479
                },
                new SocialEventDef
                {
                    Id = "reconcile_sharefood", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他家里捎来一网兜柿饼，分你俩软乎的。他说话噎人，手不噎人。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 487
                },
                new SocialEventDef
                {
                    Id = "reconcile_snowman", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "雪后他重新堆了个雪人，头安得歪歪的，冲你挑挑眉：这回耐碰了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 491
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoeborrow", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你鞋开胶了，周远把他的旧球鞋借你应急。他脚大，你走路像踩船，可他全程替你挡着笑。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 499
                },
                new SocialEventDef
                {
                    Id = "reconcile_sickday", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你嗓子哑了，周远一晚上替你接了三回水、捎了半份粥，唠嗑都压着声。他记仇，也记好。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 503
                },

                // 李笑 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_wrongumbrella", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "雨里你拿了李笑那把黑伞就走，他把他的借给了别人。他在雨里跑回宿舍，书抱得高高的。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 509
                },
                new SocialEventDef
                {
                    Id = "conflict_pencilcase", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你借他的铅笔盒忘在教室，找回时少一支笔。他数了两遍，把盖子合上的声音很轻。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 517
                },
                new SocialEventDef
                {
                    Id = "conflict_borrowlate", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "说好借李笑半张草纸，你还回去一张用过的。他收下压在桌角，下回没再借你。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 521
                },
                new SocialEventDef
                {
                    Id = "conflict_lampbattery", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "李笑的小夜灯没电，你答应了捎电池又忘了。他那一晚就着走廊光做题，第二天眼下两团青。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 523
                },
                new SocialEventDef
                {
                    Id = "conflict_snowstep", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "雪后你踩了他晾在窗台的鞋印子，一排灰月牙。他擦鞋时没说你，擦得格外久。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 529
                },
                // 李笑 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_sharecandy", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你桌角多了半块水果糖。李笑不看你，说家里捎多了。他的谎说得比谁都拙。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 541
                },
                new SocialEventDef
                {
                    Id = "reconcile_glove", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他把自己那只旧手套塞给你——就一只，右手的。他自己的左手缩进袖子里，走得笔直。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 547
                },
                new SocialEventDef
                {
                    Id = "reconcile_extrapad", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你作业本用完了，李笑撕给你半本崭新的，撕得干脆，像早就想好了。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 551
                },
                new SocialEventDef
                {
                    Id = "reconcile_snowpush", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "雪堵了宿舍门口那条道，李笑把你那辆破车从雪里推出来。他鞋上还有水，没提这茬。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 557
                },
                new SocialEventDef
                {
                    Id = "reconcile_notes", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他的错题本递到你手里：这回撕页小心点。后头加了页角，新本旧本摂得整整齐齐。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 563
                },

                // 赵磊 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_wakeup", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你晨跑装肚子疼溜号，赵磊没揭你，自己跑了个双份。回来他把你的份也浇好了——脸是绷的。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 569
                },
                new SocialEventDef
                {
                    Id = "conflict_lockup", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "锁门钥匙你弄丢了一回，配的新钥匙迟了三天才给他。这三天他都睡门边那铺，和衣。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 577
                },
                new SocialEventDef
                {
                    Id = "conflict_ballstep", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "球场你踩了赵磊新球鞋，白鞋一月牙。他抱着鞋看了三秒，说：下回看脚。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 583
                },
                new SocialEventDef
                {
                    Id = "conflict_mopfight", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你俩抢同一把拖把，把它掰成两截。赵磊把两截都归置好，回头罚你俩一人拖一层楼。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 587
                },
                new SocialEventDef
                {
                    Id = "conflict_nightcheck", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "查寝你替赵磊应了声，应错了拍子，值日生听出不对。俩人罚站走廊，他一晚上没看你。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 593
                },
                // 赵磊 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_mittens", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "他训练戴的半指手套，回来扔你一副厚的：手都冻僵了还传球。话冲，东西是暖的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 599
                },
                new SocialEventDef
                {
                    Id = "reconcile_runwait", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "晨跑他在岔路口等你半圈。谁也没提等的事，并着肩跑完，像顺路。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 601
                },
                new SocialEventDef
                {
                    Id = "reconcile_sweepshare", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "雪天扫操场，他把背风那片让给你扫，自己包了下风口。扫完他头发上是雪，脸上是汗。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 607
                },
                new SocialEventDef
                {
                    Id = "reconcile_dumbbell", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "器械房他教你举轻的那副，自己压着重的练。你问他为啥，他说：你上回帮我数了一礼拜的数。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 611
                },
                new SocialEventDef
                {
                    Id = "reconcile_keyreturn", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你配的新钥匙他收了，转头把宿舍钥匙又塞回你手里一把：丢了回回配，不如俩人都留着。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 617
                },

                // ── 收尾批 +24（2026-10-20，proto.59）：冲突/和解按 12/12，全池 120 条达
                // GDD §13 事件池红线；a/b/c 各 4+4；seed 619~773 与既有 96 个互异；零占位。
                // 埋线续咬合：extrabaozi 接「家里捎多了」母题（E54/E82）、newbatteries 接
                // lampbattery（E80）、redflag 接 nightwatch 的流动红旗、parcelshare 接 f 链家信。

                // 周远 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_nightreading", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周远钻被窝看闲书，床板响了你半宿。他倒是先睡着了，你听着房梁到天亮。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 2f, Seed = 619
                },
                new SocialEventDef
                {
                    Id = "conflict_notebust", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "他借你的名儿递条子，让人当场逮了个半句。老师念的是你的姓，他低头扒饭装没这事。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 631
                },
                new SocialEventDef
                {
                    Id = "conflict_bookcoupon", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "他拿你的书券替他自己换了杂志，还回来时两手空空。你说算了，他心里记下了这个「算了」。",
                    TrustDelta = -3, SanityDelta = 0f, PressureDelta = 4f, Seed = 641
                },
                new SocialEventDef
                {
                    Id = "conflict_shoutname", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "大庭广众周远喊了你那诨名，一操场回头看你。你红着脸，他笑得直拍腿。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 2f, Seed = 643
                },
                // 周远 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_alarmwake", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "今早他比铃起得早，憋着没唠，只摇你两下：快走，占了头排。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 647
                },
                new SocialEventDef
                {
                    Id = "reconcile_fixedstool", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你那条瘸腿凳子，他晌午拿去拿铁丝捆了三道。你坐下，不晃了。他照旧咋咋呼呼。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 653
                },
                new SocialEventDef
                {
                    Id = "reconcile_extrabaozi", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "他打饭多捎了俩包子搁你桌上，说是窗口大姐多给的。这谎编得，跟李笑一个师门出来的。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 659
                },
                new SocialEventDef
                {
                    Id = "reconcile_mendsocks", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你袜底破了个洞，他丢过来一捆粗线：自己缝。回头瞅，他那头的针脚比你的密。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 661
                },

                // 李笑 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_steploud", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你晨起一脚踩了李笑晾床底的干橘子皮。他看了看，把渣扫进簸箕，一天没言语。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 673
                },
                new SocialEventDef
                {
                    Id = "conflict_pencilclip", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "借他那支唯一的钢笔忘了三天，还回去笔帽夹崩了。他写字时把有夹的那面朝下扣着。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 677
                },
                new SocialEventDef
                {
                    Id = "conflict_scoreask", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你当着人来问李笑月考考了多少。他说还行，走了。后来你才知道他那回没考好。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 683
                },
                new SocialEventDef
                {
                    Id = "conflict_raincoat", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "湿雨衣挂他椅背上，把他练习服又洇了一遍。他把两件衣裳一里一外错开挂，一晚上背对着你。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 691
                },
                // 李笑 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_desksun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他说窗那排晌午晒，硬把座位跟你换了。理由是省眼——他自己才最熬眼。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 701
                },
                new SocialEventDef
                {
                    Id = "reconcile_newbatteries", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你给他小夜灯捎了两节新电池。他那晚的灯很亮，他把灯往俩床当中推了推，照见两本习题。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 709
                },
                new SocialEventDef
                {
                    Id = "reconcile_fixtogether", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你抄他笔记抄错个习字，他拿红笔改，末了把你错的那几处也一一圈了。这回没说早跟你讲。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 719
                },
                new SocialEventDef
                {
                    Id = "reconcile_parcelshare", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "他家里寄来的包裹分了四份：赵磊一份，周远一份，你一份，他自己落几个橘子皮。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 727
                },

                // 赵磊 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_formsblank", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "班报项目你负责收，收到截止还空着俩。赵磊拿自己笔迹填了，回头骂了你半节下课。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 733
                },
                new SocialEventDef
                {
                    Id = "conflict_barsit", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你单杠半途一松，一屁股坐垫上。赵磊憋笑背过身，肩膀抖了老半天，没扶你。",
                    TrustDelta = -1, SanityDelta = -1f, PressureDelta = 2f, Seed = 739
                },
                new SocialEventDef
                {
                    Id = "conflict_grease", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你擦完咸菜没抹手，往他白训练服上一靠，两道油印。他在水房搓了两遍，那件小了一号。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 743
                },
                new SocialEventDef
                {
                    Id = "conflict_missingbib", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "让你看管的号码布他自己忘带了，你替缺席了一项目。他脸比你还黑，跑了趟教务替你说话。",
                    TrustDelta = -1, SanityDelta = 0f, PressureDelta = 3f, Seed = 751
                },
                // 赵磊 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_iodine", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你小腿磕在水泥沿上，他背你去医务室，碘酒倒得比棉球还大方，就说了句：别乱动。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 757
                },
                new SocialEventDef
                {
                    Id = "reconcile_whitesheet", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "宿舍白被单得了九十八分，值日生说挂起来给人看。他说挂就挂——睡里侧那位没挪窝。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 761
                },
                new SocialEventDef
                {
                    Id = "reconcile_relaybaton", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "班接力缺棒次，他把棒塞你手里：第四棒，别掉。冲线那会儿全班喊的是你名。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 769
                },
                new SocialEventDef
                {
                    Id = "reconcile_redflag", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "卫生流动红旗回来了，他把旗杆搁柜顶：轮值擦，别碰倒。那宿，全宿舍睡得都瓷实。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 773
                }
            };
        }

        // 课代表（M5·T5c 功能角色首批）。GDD §6.5 班级事务接口、§13 功能角色 ≥8 句/人红线：
        // 交付 9 句。人设=收发作业、嘴硬心软的秩序通；站位教学楼前步道（事件 E39/E98 传条子
        // 被抓的"课代表"即此人，R05 值日表/宣传栏线互相咬合）。结构：线性 3 + 一次 2 选项
        // 分支 + 续线性 3 + 收尾（同屏 ≤4 格；无跑腿挂点）。零占位，基调 P-4。
        private static List<DialogueLineData> ClassRepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "课代表",
                    "课代表正把交作业的顺序表按在教室外的墙上。看见你，他拿图钉的手朝板报点了点：「数学卷，交齐没有？」", "r2"),
                Line("r2", "课代表",
                    "你点头，把卷递给他。他翻了一圈，压在那摞最上头：「这一摞四十二份。就差最后一份。」", "r3"),
                Line("r3", "课代表",
                    "「晚自习第一节前送办公室。赶不上就跟我说一声——我记『迟交』，不记『未交』，这俩差着一截。」", "r4"),
                Line("r4", "课代表",
                    "他把图钉盒往你那边推了推，忽然压低声音：「你今天去教导处来着——补考的榜，贴了没有？」",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("贴了，下周一考", "r5a", trustDelta: 1),
                        Choice("没细瞅", "r5b")
                    }),
                Line("r5a", "课代表",
                    "他轻轻「嗯」了一声，像松了口气：「下周一，那白天的课就讲不成了。值日表也得跟着往后错两格。」", "rend"),
                Line("r5b", "课代表",
                    "他耸耸肩：「那你回头交卷子时瞅一眼。念不念是我的差事，听不听是你的造化。」", "rend"),
                Line("rend", "课代表",
                    "「对了。宣传栏换了新玻璃，值日登记表挂在角上——你收卷子经过，别碰倒它。」", "r7"),
                Line("r7", "课代表",
                    "他说着把最后一张表按上图钉，抱着那摞作业往办公室去了。走到台阶又回头：「迟交可记得说一声。」", "end"),
                Line("end", "", "顺序表在风里扑了两下。图钉按得挺牢。")
            };
        }

        // 班主任（M4 遗留队列②续批）。GDD §13 功能角色 ≥8 句/人，交付 10。人设=面硬理直的
        // 班级秩序脸：排名、值日表、大考三样东西不离手；关切全是具体动作（留座、9选1、三天宽限），
        // 零空洞说教（记忆红线：禁"要努力"式）。与课代表线刻意分工不重叠（收作业归他，榜单归我）。
        // R05 值日表埋线的"班主任版本"在此兑现。结构：线性 3 + 一次 2 选项 + 续线性 4 + 收尾。
        private static List<DialogueLineData> HomeroomLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "班主任",
                    "晚自习铃还没响，班主任站在二号楼前墙的窗根底下，胳膊底下夹着一沓对折的油印榜。看见你，他把纸抖开：「名次比上回进三名。先别乐——上次你栽的那类题，这回还空着最后一大问。」", "r2"),
                Line("r2", "班主任",
                    "他把榜纸角往你手里一按：「拿去。看榜别看名字，看名次后头那行单元名。上回月考你栽在哪个单元，这回还栽在哪儿——我圈出来了，铅笔的，就一道。」", "r3"),
                Line("r3", "班主任",
                    "「三天，宽限你三天。三天后你来抽背——全班就抽你这一个大组，你去把名单抄门后头，别抄串了行。」", "r4"),
                Line("r4", "班主任",
                    "他声音压下来半格：「还有个事，往后两周的值日表，擦黑板那一栏是你。别瞪，名字我签的字。」",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("知道了，课代表跟我提过", "r5a", trustDelta: 1),
                        Choice("咋是我？", "r5b")
                    }),
                Line("r5a", "班主任",
                    "他嘴角动了动，不算笑：「他嘴松，但没说全。表我签发在后黑板角上——你擦的那一横排，擦完拍下手，灰别往过道扬。」", "rend"),
                Line("r5b", "班主任",
                    "「轮着来的。」他说得不高也不低，「桌有人替你擦过两学期，轮到黑板轮到谁，表上写得清清楚楚，我不改别人的名字。」", "rend"),
                Line("rend", "班主任",
                    "「对了。」他像想起什么，把那沓榜在膝上磕齐，「大考那天别踩点。考场就二号楼——第一排那个座，我本来就没给你挪。」", "r8"),
                Line("r8", "班主任",
                    "铃响前半格，他还站在窗根底下，就着西边最后那点日头把名单又念了俩名字，纸边卷得像揉过一回的。", "r9"),
                Line("r9", "班主任",
                    "「回班吧。」他把名单折回袖子里，「我不在的时候，题照做。我在的时候——」他抬下巴点了点班里靠后的方向，「有不会的，进来问。」", "r10"),
                Line("r10", "",
                    "你走出两步，身后那沓纸「啪」地在膝上拍了一声。他的声音追上来半句，不高：「练习卷那三大题，挑九道会做的先交。剩那一道——想通了再来找我。」")
            };
        }

        // 科任（M4 遗留队列②尾批）。GDD §13 功能角色 ≥8 句档，交付 10。人设=只讲题不讲人的
        // 办公室灯：竞赛报名、备考题号、办公室三样，与课代表分工不重叠（收作业归他、排名归我，
        // 本份只碰竞赛/考期/问问题；宣传栏钩子与课代表 rend 行同源不同事）。班主任的"进来问"
        // 在这里有了下文——办公室那盏灯亮到熄灯前一刻。结构：线性 3 + 一次 2 选项 + 续线性 4。
        private static List<DialogueLineData> SubjectLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "科任",
                    "课间操散场，科任抱着一沓蜡纸刻的卷子从二号楼前头过，风把最上头那张掀得哗啦响。他截住你，抖开一张：「县里竞赛的报名——名字那栏你看一眼。是我自己去教务处誊的，没走别人的手。」", "r2"),
                Line("r2", "科任",
                    "「不急着答。」他把卷子拢回肋下，「只跟你算一笔账：报名截止后天，考期十四号，一场半钟头——你晚自习那三个钟头匀出半个来，账算得过来。」", "r3"),
                Line("r3", "科任",
                    "他忽然把卷子翻到背面，指头在你错的那道大题上敲了敲：「这问你不是不会——是算到一半抬头看了回钟。竞赛不扣表的钟。下回把钟给我摁下去。」", "r4"),
                Line("r4", "科任",
                    "半截铅笔在他手里转了半圈，最后报名表角上画了个圈：「去不去，今天给个话。不去我也誊，留着明年——可这道你今儿得做，一码归一码。」",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("去。名字您誊吧", "r5a", trustDelta: 1),
                        Choice("让我掂量掂量", "r5b")
                    }),
                Line("r5a", "科任",
                    "他点点头，多一个字没有，把那半截铅笔往耳朵后一别：「书我替你借。下礼拜晚自习后来办公室——门锁弹簧松，敲重些，听见没？」", "rend"),
                Line("r5b", "科任",
                    "「掂量，行。」他把表塞回最底下一页，「只一条：十四号前掂出个结果，来办公室言语一声。我不问第二遍，表就在抽屉里搁着。」", "rend"),
                Line("rend", "科任",
                    "他转身下了两级台阶又回头：「还有，备考的题号我下月抄宣传栏后头。你别抄题——抄日子，哪晚做哪栏，把日子抄明白了再去做题。」", "r7"),
                Line("r7", "科任",
                    "「办公室那盏灯，亮到熄灯前一刻。」他说得平平的，「你不问，我不讲。你问了，我不困。」", "r8"),
                Line("r8", "科任",
                    "风把那沓卷子又掀起一角，他腾出一只手按住，冲走廊那头抬了抬下巴——意思是该回班了，他也该上楼了。", "r9"),
                Line("r9", "",
                    "楼梯响了一阵，往上三趟。办公楼的灯今天比平常早亮了半刻，蜡纸味隔着门缝能闻见。")
            };
        }

        /// <summary>按 dialogueId 取该份对话的草稿行（未知 id 返回空表——登记即须有内容）。</summary>
        public static List<DialogueLineData> DialogueLines(string dialogueId)
        {
            switch (dialogueId)
            {
                case "dlg_roommate_a": return RoommateALines();
                case "dlg_roommate_b": return RoommateBLines();
                case "dlg_roommate_c": return RoommateCLines();
                case "dlg_class_rep": return ClassRepLines();
                case "dlg_homeroom": return HomeroomLines();
                case "dlg_subject": return SubjectLines();
                case "dlg_roommate_a_hook": return RoommateAHookLines();
                case "dlg_roommate_a_deep": return RoommateADeepLines();
                case "dlg_roommate_b_hook": return RoommateBHookLines();
                case "dlg_roommate_b_deep": return RoommateBDeepLines();
                case "dlg_roommate_c_hook": return RoommateCHookLines();
                case "dlg_roommate_c_deep": return RoommateCDeepLines();
                case "dlg_class_rep_hook": return ClassRepHookLines();
                case "dlg_class_rep_deep": return ClassRepDeepLines();
                case "dlg_homeroom_hook": return HomeroomHookLines();
                case "dlg_homeroom_deep": return HomeroomDeepLines();
                case "dlg_subject_hook": return SubjectHookLines();
                case "dlg_subject_deep": return SubjectDeepLines();
                case "dlg_exam_eve": return ExamEveLines();
                default: return new List<DialogueLineData>();
            }
        }

        // 周远（上铺·失眠话痨）。转写基线见类注释；start 行只带原 3 个普通选项，
        // 跑腿接/交选项由 SceneSetupTool.EnsureErrandChoices 幂等补插。
        // M4·T3：支线纵向加深 17 句（13→30，GDD §13 每人 ≥30 达标）。结构约束＝
        // start 普通选项已到同屏 4 格上限（3 普通+跑腿门控占位），新内容只能挂支线深处：
        // press/brush/food 三行 NextLineId 从 "end" 改接各自新链头（upsert 标量同步），
        // 各链尾仍收束共用 end；原句文本一律不动（press 的占位标记已清除）。
        // 人设：话痨·夜聊带动者·重度失眠；钩子：帮打水（press6）、失眠偏方（brush 链）、
        // 食堂搭子（food 链）。异常=可现实解释（房梁弹响、越数越像），不 jump scare。
        private static List<DialogueLineData> RoommateALines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "周远",
                    "昨晚熄灯以后，走廊里那串脚步声，你也听见了吧？",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("追问：什么样的脚步声？", "press", trustDelta: 2),
                        Choice("敷衍：你幻听了吧。", "brush", trustDelta: -2),
                        Choice("转移话题：食堂今天有红烧肉。", "food")
                    }),
                Line("press", "周远",
                    "那脚步拖得很慢，在404门口停下。我室友以前说，那间屋不住学生。", "press2"),
                Line("press2", "周远", "不是只有一晚。我搬来第一周就开始数了，一礼拜顶多三回，都在两点往后。", "press3"),
                Line("press3", "周远", "有一回我掀帘子瞅了一眼。走廊空的，尽头那门关着。声音不是从尽头来的，是从上头来的。", "press4"),
                Line("press4", "周远", "前楼的王师傅说，这楼老了，房梁干了就弹，弹得跟脚步似的，咯噔，咯噔。木头的事，不怪楼。", "press5"),
                Line("press5", "周远", "我知道是房梁。可天一黑，人就忍不住数。数着数着，房梁也像我听见的那样。", "press6"),
                Line("press6", "周远", "你别笑。你明儿帮我把水打了，我这心一半是热的，一半就不管那点动静了。", "end"),
                Line("brush", "周远", "……也是。可能是我最近没睡好。", "brush2"),
                Line("brush2", "周远", "我也盼着是幻听。熄了灯数自己的呼吸，吸三个数呼三个数，体育生教的。我数到三千还没困。", "brush3"),
                Line("brush3", "周远", "数羊我也试过。羊先睡着了，我还醒着——真的，数到二百只，那羊在我脑子里趴下了。", "brush4"),
                Line("brush4", "周远", "跟你说个偏方：舌尖顶着上腭，嘴闭严，光用鼻子出气，顶个三五十下。邪乎是邪乎，管用。", "brush5"),
                Line("brush5", "周远", "你别不当真。管用的话明儿我告诉李笑去——他比我还睡不成，硬撑。", "end"),
                Line("food", "周远", "就知道吃。他笑骂了一句，翻了个身。", "food2"),
                Line("food2", "周远", "红烧肉得赶第四节课下课就冲，晚一步，前头排的全是饿了一礼拜的。", "food3"),
                Line("food3", "周远", "今儿座位我给你占下了，靠窗。占座条插桌缝里，谁都不好揭。", "food4"),
                Line("food4", "周远", "李笑打菜只肯半份素的。你说给他加肉他跟你急——他饭票比咱们薄，他自己不说。", "food5"),
                Line("food5", "周远", "上回我拿过他的票替他打饭，他推了三回才接。接的时候笑了一下，那笑跟偷来的似的。", "food6"),
                Line("food6", "周远", "食堂大姐认得我。我说半勺汤，她把锅一斜，多的那半勺算白送。", "food7"),
                Line("food7", "周远", "你也别学我磨蹭。赵磊说李笑洗漱最短，毛巾打湿擦把脸就回床。我这是唠，他那是躲。", "food8"),
                Line("food8", "周远", "想起来我家腌白菜拌饭了。县里买的那米面炒不开，就着咸菜才吃出点饭样。", "food9"),
                Line("food9", "周远", "行了行了，说得我自己都馋。睡。明儿红烧肉出盆，我替你占着那份。", "end"),
                Line("end", "", "他不说话了。上铺的床板轻轻响了一下。"),
                Line("errand_take", "周远",
                    "他揉了揉眼睛：「行，那我等着。过了早饭点我可不吃了。」\n" +
                    "（跑腿：早餐时段内去食堂窗口取一份早餐，再回来交给他。过期作废）"),
                Line("errand_done", "周远",
                    "他把餐盘接过去，先喝了口粥，含混地说了句谢了，下回帮你占座。"),
                Line("meal_take", "周远",
                    "他点点头：「中午我走不开，麻烦你了。过了饭点我可不收。」\n" +
                    "（跑腿：午餐时段内去食堂便当柜取一份便当，再回来交给他。过期作废）"),
                Line("meal_done", "周远",
                    "他接过保温桶，揭开盖看了一眼：「还是热的。谢了。」"),
                Line("seat_take", "周远",
                    "他拍拍你肩：「下午自习室没位子，午休帮我把占座条带回来。」\n" +
                    "（跑腿：午休时段去教学楼步道取一张占座条，再回来交给他。过期作废）"),
                Line("seat_done", "周远",
                    "他把占座条压在桌角，冲你比了个 OK。"),
                Line("hw_take", "周远",
                    "他递来一支笔：「晚自习前把作业补了，自由活动时段去取纸。」\n" +
                    "（跑腿：自由活动时段去教学楼取一叠作业纸，再回来交给他。过期作废）"),
                Line("hw_done", "周远",
                    "他翻了翻你补的作业，挑眉：「字比我的还工整。」")
            };
        }


        // ── P7 批 3a（2026-11-17）：日常钩子段与深交段初稿（候用户审改，P8-7 流程）。
        // 每段 3~5 句；结算增量登记在 RelationshipSystem.HookRewards（Trust/Confidence/
        // Suspicion），一次性发放（IsHookDone 防刷）。人设对齐 GDD §6.5。

        /// <summary>周远·日常钩子：睡前占水房龙头（帮打水的具体化）。</summary>
        private static List<DialogueLineData> RoommateAHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "周远",
                    "哎，来得正好。水房晚自习人挤，龙头就那么几个，我去晚了就得等。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("行，我先去给你占着。", "took", trustDelta: 3),
                        Choice("你自己不也起得晚？", "tease", trustDelta: -2)
                    }),
                Line("took", "周远",
                    "够意思！左边第二个龙头，水流最冲。占到了喊我一声就行。", "took2"),
                Line("took2", "周远",
                    "跟你住一层，省了半条命——不然我今晚又得数着龙头睡。", "end"),
                Line("tease", "周远",
                    "我那是……收尾工作做得细。行吧行吧，我自己抢去。", "end"),
                Line("end", "", "他抓起洗漱袋晃出门，走廊里哼起了不成调的歌。"),
            };
        }

        /// <summary>周远·深交段（信任≥51）：失眠的根子是想家。</summary>
        private static List<DialogueLineData> RoommateADeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "周远",
                    "跟你说个真事，你别往外传。那脚步声，我其实早就知道是什么了。", "s2"),
                Line("s2", "周远",
                    "上个月我妈来电话，说她夜里也睡不着，起来在院里走。一步，一步。我在电话这头听着，就听懂了。", "s3"),
                Line("s3", "周远",
                    "哪是什么房梁。是想家的人，走到了对方梦里。", "s4"),
                Line("s4", "周远",
                    "这话说出去太矫情了，你就当我是梦话。", "end"),
                Line("end", "", "他翻身面墙，被子拉过了头顶。"),
            };
        }

        /// <summary>李笑·日常钩子：午餐捎份素菜（他省饭票，不肯明说）。</summary>
        private static List<DialogueLineData> RoommateBHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "李笑",
                    "（他正把饭票数了一遍，又折起来塞进笔袋。）……你中午去食堂？",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("去。给你捎一份？", "offer", trustDelta: 3),
                        Choice("那你先去吧。", "wrong")
                    }),
                Line("offer", "李笑",
                    "不用不用……唉，那你看着办。素的多半份就行，别加肉。", "ok2"),
                Line("ok2", "李笑",
                    "钱我照付。多谢。……下回你值日我替你擦黑板。", "end"),
                Line("wrong", "李笑",
                    "（他愣了一下）我……先不去了。你先去吧。", "end"),
                Line("end", "", "他把笔袋又按了按，低头继续刷题。"),
            };
        }

        /// <summary>李笑·深交段（信任≥51）：饭票薄的底细是家信与学费。</summary>
        private static List<DialogueLineData> RoommateBDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "李笑",
                    "那天你看见了吧，我对着成绩单发呆。……嗯，被你看见了。", "s2"),
                Line("s2", "李笑",
                    "我妈在家信里说，今年收成还行。她总说还行。", "s3"),
                Line("s3", "李笑",
                    "我算过，到高考还有两年，学费加生活费，省着点够。就是饭票得一张一张数着花。", "s4"),
                Line("s4", "李笑",
                    "你别跟周远说。他嘴快。……不过你人稳，我知道。", "end"),
                Line("end", "", "他难得笑了一下，又把台灯拧暗了一格。"),
            };
        }

        /// <summary>赵磊·日常钩子：明早拉你晨跑（活动钩子）。</summary>
        private static List<DialogueLineData> RoommateCHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵磊",
                    "明儿早操提前十分钟起。我带你在操场外围先跑两圈，再把方阵站了。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("行，叫我。", "ok", trustDelta: 3),
                        Choice("两圈？我腿得废。", "worry")
                    }),
                Line("ok", "赵磊",
                    "痛快！跑完你会谢我——脑子里那点乱七八糟的，跑起来全颠出去。", "ok2"),
                Line("ok2", "赵磊",
                    "宿舍长权威就在这儿：六点整，门口集合，迟到一分钟，俯卧撑十个。", "end"),
                Line("worry", "赵磊",
                    "废什么废，第一天半圈也行。人得动，动了心眼才活。", "end"),
                Line("end", "", "他把秒表在腕上绕了两圈，摆出一副裁判的架势。"),
            };
        }

        /// <summary>赵磊·深交段（信任≥51）：查寝掩护的背后是护着这个寝室。</summary>
        private static List<DialogueLineData> RoommateCDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵磊",
                    "查寝那晚我拉窗帘，你以为是我手滑。", "s2"),
                Line("s2", "赵磊",
                    "不是。周远那阵子失眠，躺下俩钟头睡不着。灯一亮，宿管进来，他那点觉就更没了。", "s3"),
                Line("s3", "赵磊",
                    "宿舍长嘛，账都在我心里记着：谁的觉浅、谁的饭票薄、谁的信来得勤。", "s4"),
                Line("s4", "赵磊",
                    "护着这三个人，就是我的活。体育生别的不会，站岗在行。", "end"),
                Line("end", "", "他关灯上床，床板响了一下，再无动静。"),
            };
        }

        /// <summary>课代表·日常钩子：传纸条被抓，一起挨批（共患难）。</summary>
        private static List<DialogueLineData> ClassRepHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "课代表",
                    "刚才物理课那张纸条……是我让你递的，被逮住了你还替我顶了半句。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("谁让咱们是共犯。", "ok", trustDelta: 3),
                        Choice("下次你自己传。", "worry")
                    }),
                Line("ok", "课代表",
                    "行，这句够意思。作业本我替你多领一份，算封口费。", "ok2"),
                Line("ok2", "课代表",
                    "跟你说，收作业这门差事，眼要尖嘴要严——跟做地下工作似的。", "end"),
                Line("worry", "课代表",
                    "……也是，是我连累你。下回我练练臂力，扔准点。", "end"),
                Line("end", "", "他把作业本码齐了，嘴角还挂着点没绷住的笑。"),
            };
        }

        /// <summary>课代表·深交段（信任≥51）：收发作业见尽班级众生相。</summary>
        private static List<DialogueLineData> ClassRepDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "课代表",
                    "你知道收作业能看到什么吗？谁能交、谁在抄、谁连名字都懒得写。", "s2"),
                Line("s2", "课代表",
                    "李笑的本子永远最干净，就是边角都磨毛了——那本子用了半年。", "s3"),
                Line("s3", "课代表",
                    "我也替他叹口气。不过叹气没用，把多领的那份给他才是正事。", "s4"),
                Line("s4", "课代表",
                    "这话你知我知。班主任面前，我可是一个字都不提。", "end"),
                Line("end", "", "他把最上面一本摆正，像整理一段秘密。"),
            };
        }

        /// <summary>班主任·日常钩子：查寝后的走廊谈话（权威节点的日常面）。</summary>
        private static List<DialogueLineData> HomeroomHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "班主任",
                    "今天熄灯前，203 的吵闹你也有份吧。……嗯，我没说是谁。", "t2"),
                Line("t2", "班主任",
                    "你们这个寝室，成绩不差，纪律……有待打磨。", "t3"),
                Line("t3", "班主任",
                    "下回晚自习后到我这儿来一趟，把上周的周记补了。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("好，我记下了。", "ok", trustDelta: 2),
                        Choice("能不能宽限到周末？", "ask")
                    }),
                Line("ok", "班主任",
                    "记住就好。去睡吧。", "end"),
                Line("ask", "班主任",
                    "……周五之前。再拖，按班规来。", "end"),
                Line("end", "", "他转身回办公室，走廊的灯在他身后一盏盏灭。"),
            };
        }

        /// <summary>班主任·深交段（信任≥51）：谈话里读出的关切。</summary>
        private static List<DialogueLineData> HomeroomDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "班主任",
                    "我教了十几年书，谁家里有事，我看一眼就知道。", "s2"),
                Line("s2", "班主任",
                    "你们这届，烦心事不少。有人省饭票，有人睡不着——都写在脸上。", "s3"),
                Line("s3", "班主任",
                    "我说不出什么大道理。但班里这盏灯，晚自习我总留到最后。", "s4"),
                Line("s4", "班主任",
                    "谁想说话，随时来。我不一定有答案，但我有耳朵。", "end"),
                Line("end", "", "他把保温杯拧上，办公室只剩他一盏灯。"),
            };
        }

        /// <summary>科任·日常钩子：抽查背诵（特色 NPC：说话慢悠悠）。</summary>
        private static List<DialogueLineData> SubjectHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "科任",
                    "来，把昨天的段落……背一下。背不下来也不罚站，就是……多抄两遍。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("（背）「秋阴不散霜飞晚……」", "ok", trustDelta: 2),
                        Choice("（卡壳）这段太长了……", "fail")
                    }),
                Line("ok", "科任",
                    "嗯……节奏不错。声断气不断的，才算读进去了。", "ok2"),
                Line("ok2", "科任",
                    "回去把后一段也捋熟。别……别指望我天天抽查你，我也有别的事。", "end"),
                Line("fail", "科任",
                    "……不急。书读百遍。你先回去，抄两遍，明儿我听。", "end"),
                Line("end", "", "他抱着教案慢慢走远，皮鞋声一格一格的。"),
            };
        }

        /// <summary>
        /// 考前夜（P7 批 3e-2，2026-11-18：day7 熄灯后触发三选一，GDD §12.1「考前关键选择」；
        /// 结算走 RelationshipSystem.HookRewards 扩展表——Sanity/Pressure 增量 3e 批新增维度）。
        /// day7 熄灯后交互任一命名 NPC 即进入；一次性（IsHookDone 防刷）。初稿候审改。
        /// </summary>
        private static List<DialogueLineData> ExamEveLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "",
                    "熄灯铃响过，走廊安静下来。明天就是最后一科。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("去找周远夜谈", "talk", trustDelta: 4),
                        Choice("打着手电把错题再过一遍", "review", trustDelta: 1),
                        Choice("早点躺下，什么也不想", "sleep", trustDelta: 0)
                    }),
                Line("talk", "周远",
                    "（上铺探出头来）你也睡不着？……跟你说，明天那科，咱们都会的。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("嗯。都会的。", "talk2", trustDelta: 2)
                    }),
                Line("talk2", "周远",
                    "走廊的脚步声今晚没来。就当是有人替咱们把走廊看住了。睡吧。", "talk3"),
                Line("talk3", "", "上铺安静下来。这一晚你睡得很沉。", "end"),
                Line("review", "", "手电的光圈罩在错题本上，一页，两页。", "review2"),
                Line("review2", "", "合上本子的时候，你发现自己不慌了——会的都过了一遍，不会的睡一觉再说。", "end"),
                Line("sleep", "", "你把被子拉过头顶，闭上眼。走廊的脚步声今晚没有来。", "sleep2"),
                Line("sleep2", "", "这一晚你睡得很沉。", "end"),
                Line("end", "", "明天，最后一科。"),
            };
        }

        /// <summary>科任·深交段（信任≥51）：慢悠悠背后的私房话。</summary>
        private static List<DialogueLineData> SubjectDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "科任",
                    "你们是不是……都觉得我讲课慢？", "s2"),
                Line("s2", "科任",
                    "慢有慢的道理。这篇文章我教了十几年，越教越……越舍不得快。", "s3"),
                Line("s3", "科任",
                    "你们这个年纪，觉得日子长。其实……日子比课文翻得还快。", "s4"),
                Line("s4", "科任",
                    "所以别嫌我慢。慢的地方，才是要记的地方。", "end"),
                Line("end", "", "他推了推眼镜，把教案抱得紧了些。"),
            };
        }

        // 李笑（邻床·值日生·内卷省吃）。M4·T3：3→30 句（GDD §13 每人 ≥30 达标）。
        // 原 3 句线性段保留：start→b→c；c（带占位标记，原文不动）的 NextLineId 由空改接 c2
        // ——叙事上"让你回屋"后又被叫住，正合他"开口前要过三遍心"的性格。
        // c2 挂 4 选项（周远被跑腿占位、李笑无跑腿，恰在上限内）：成绩/打饭/家信/宿舍日常
        // 四支线，各线尾收束共用 e1。人设钩子照 GDD §6.5：借笔记对答案、替他带便宜菜、
        // 枕头下小夜灯刷题、午餐吃得省；家信/学费心事（f 链）点到即止**不破泪点**——
        // 压抑是底色，不煽情、不超自然。
        private static List<DialogueLineData> RoommateBLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "李笑",
                    "今天轮到我锁宣传栏。听说那排玻璃碎了一块，到现在没人承认是谁干的。", "b"),
                Line("b", "李笑",
                    "最邪门的是——碎的那块，是从里面向外爆开的。", "hubL"),

                // ── M5·T5b 枢纽行：李笑「代取包裹」跑腿接单口。设计口径（T5 预研）：
                // 纯线性行不可直接挂门控选项（全隐会卡在无 next 的行上）——枢纽行自带
                // 2 个常驻普通选项保推进，接/交选项由 EnsureErrandChoices 幂等插补；
                // 同屏至多 2 常驻 + 1接/1交 = 4 格，不越 MaxDisplayedChoices。──
                Line("hubL", "李笑",
                    "他跟你说完玻璃的事，忽然把话头低下去，像是下了回心才开口。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("问他要不要帮什么忙", "parcel_intro", trustDelta: 1),
                        Choice("接着说宣传栏", "c")
                    }),
                Line("parcel_intro", "李笑",
                    "「传达室扣着我一个包裹，搁两天了。」他盯着习题册，不看你，「下了晚自习顺路替我捎回来。报名字就给了。」", "hubL"),
                Line("parcel_take", "李笑",
                    "他把台灯往自己那边拉了拉：「趁人少去。人多眼杂。」\n（跑腿：晚自习时段内去传达室取包裹，再回来交给他。过了晚自习作废）"),
                Line("parcel_done", "李笑",
                    "他双手接过去，不当面拆，只捏了捏包纸的角：「是家里的东西。」这就算他今天说得最长的一句。"),

                Line("c", "李笑",
                    "行了不说了。快熄灯了，你也回屋吧。", "c2"),
                Line("c2", "李笑", "他安静了会儿，从枕头底下摸出一本习题，拧开一盏小夜灯。又像想起什么，抬了下眼。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("问问周测月考", "s1", trustDelta: 1),
                        Choice("问问打饭的事", "m1", trustDelta: 1),
                        Choice("问问家里的信", "f1", trustDelta: 1),
                        Choice("聊聊宿舍日常", "n1", trustDelta: 1)
                    }),

                // ── 成绩线（内卷：排名公布、周测；GDD 锚点"被关照→好感"）──
                Line("s1", "李笑", "榜上头一名一礼拜换一个。我卡在中不溜秋那块，上不去，也没下来。", "s2"),
                Line("s2", "李笑", "月考不可怕，周测才可怕。周五考，下周一老师当堂念名字。", "s3"),
                Line("s3", "李笑", "他说我数学进了。不算进——是同一类型题撞上了两回，第三回谁都会。", "s4"),
                Line("s4", "李笑", "赵磊说我死读书。也对。全家指着这个，你就不敢懒，懒一个字都不敢。", "s5"),
                Line("s5", "李笑", "老师讲，卡在中间的人最吃力。往上冲要有狠劲，守中间得一直有。", "s6"),
                Line("s6", "李笑", "这页写完我就睡。你先睡，别等我。", "e1"),

                // ── 打饭线（省吃；"让他多打一份便宜的菜他不肯"）──
                Line("m1", "李笑", "我就吃这个。半份素的，一个馒头泡汤里，正好。", "m2"),
                Line("m2", "李笑", "红烧肉五毛一份。省五回，就是一本新习题集。划算。", "m3"),
                Line("m3", "李笑", "不是没有，是家里紧。我爸说期末考得好，给我带双白球鞋。我说不要——是要。", "m4"),
                Line("m4", "李笑", "第二个窗口的大姐手松，我知道。就是不爱老在那儿露脸。", "m5"),
                Line("m5", "李笑", "周远那回要替我加肉，我推了。钱能推，人情不好推。欠了睡不踏实。", "m6"),
                Line("m6", "李笑", "你明白就别说出去。说出去他又该觉得自己做的是事了。", "m7"),
                Line("m7", "李笑", "馒头你挑后头的。头锅的虚，后锅的坠手。这法子我不告诉别人。", "e1"),

                // ── 家信线（学费心事；点到即止不煽情）──
                Line("f1", "李笑", "信是礼拜四到的。邮戳是我们县。", "f2"),
                Line("f2", "李笑", "家里说弟弟开蒙上学了，学费两处凑。我妈捎话，叫我别操心，把饭吃够。", "f3"),
                Line("f3", "李笑", "信我收了，成绩单我也看了。两样都是花钱的东西。", "f4"),
                Line("f4", "李笑", "还没回。写什么都像撒谎：写好，是谎；写不好，她夜里睡不成。", "f5"),
                Line("f5", "李笑", "你要瞅见我回信，别围着看。我给我妈写信，落款就一个字。", "e1"),

                // ── 宿舍日常线（小夜灯刷题、旁观室友；与周远/赵磊线互相呼应）──
                Line("n1", "李笑", "这夜灯是县里代销点买的。被窝里照得住，两页题就出来了，旁床瞅不见。", "n2"),
                Line("n2", "李笑", "你们夜头说话我不打搅。就是走廊有动静那会儿，我也数过——数了就不困。", "n3"),
                Line("n3", "李笑", "周远讲我是闷话痨。不算错。我一句要过三遍心才出口，所以说得慢。", "n4"),
                Line("n4", "李笑", "赵磊那个「随便」我听得懂。随便是不管。所以他打水把我的瓶也拎了，一个字不吭。", "n5"),
                Line("n5", "李笑", "宣传栏那事，你们担心也没用。该扣分扣分，值日的写数，谁也跑不了。", "n6"),
                Line("n6", "李笑", "错题我攒了一沓。对答案可以借你。周远能借，你也能。", "n7"),
                Line("n7", "李笑", "周远夜头说话，我听着。谁都睡不老实。他靠说，我靠熬。", "e1"),

                // 共用收尾（narrative speaker 空，周远 end 同款写法）
                Line("e1", "", "夜灯熄了。过了一会儿，邻床那边翻过一页纸。")
            };
        }

        // 赵磊（对铺·体育生·宿舍长）。M4·T2 从 0 到 1，31 句 ≥30 句/人（GDD §13 / P-1 口径）。
        // 人设按 GDD §6.5：关灯锁门管水房、清晨跑步、查寝掩护；"你们聊"式疏离——话短、
        // 不热络，末句自己收。基调 P-4 年代口语：短句、具体名词（跑道/暖水瓶/值日表/水房/名单）。
        // 异常只当点缀（night5~7 楼梯口/半夜水房=可被现实解释），不 jump scare、不碰超自然定性。
        // 结构：start 恰 4 选项（面板 MaxDisplayedChoices=4 上限）→ 四支线线性 → 共用 end。
        // 选项信任增量走 DialogueSystem.AddTrust 既有机制（+1 小额，周远同款），不新增任何机制。
        private static List<DialogueLineData> RoommateCLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵磊",
                    "赵磊训练回来，正坐在床沿压腿。看你推门进来，他只抬了下眼：「回来了？」",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("聊晨跑：你真天天跑？", "run1", trustDelta: 1),
                        Choice("聊值日表：值日怎么排的？", "duty1", trustDelta: 1),
                        Choice("问查寝熄灯：查寝是什么流程？", "night1", trustDelta: 1),
                        Choice("提水房：水房又让人祸害了？", "water1", trustDelta: 1)
                    }),

                // ── 晨跑线（GDD 钩子：早上拉你一起晨跑→信赖）──
                Line("run1", "赵磊", "六圈。少半圈教练都看得出来。", "run2"),
                Line("run2", "赵磊", "早操跑道冻得硬，头几步咯吱咯吱响，跑开了身上就没了。", "run3"),
                Line("run3", "赵磊", "回来先灌一瓶暖水，盖儿不拧紧，晾一晾入口正好。", "run4"),
                Line("run4", "赵磊", "跑三天你就天天想去了。不是毅力，是教练把门一堵，你没地方躲。", "run5"),
                Line("run5", "赵磊", "你？别硬撑。睡懒觉的两圈就吐，吐完还得我们架着你走回宿舍。", "run6"),
                Line("run6", "赵磊", "……看吧。睡。明天的事明天说。", "end"),

                // ── 值日线（GDD 钩子：值日搭档；宿舍长管锁门关灯）──
                Line("duty1", "赵磊", "值日表贴墙上呢。轮到谁，我不喊，谁都装忘。", "dutyhub"),

                // ── M5·T5b 枢纽行：赵磊「送值日表」跑腿接单口。与 dlgB hubL 同一设计口径：
                // 2 常驻普通选项保推进，接/交由 EnsureErrandChoices 幂等插补，同屏 ≤4 格。──
                Line("dutyhub", "赵磊",
                    "他说着说着把值日表从墙上揭下来，冲你扬了扬，边角都卷了。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("问他有什么差事", "roster_intro", trustDelta: 1),
                        Choice("接着听值日的规矩", "duty2")
                    }),
                Line("roster_intro", "赵磊",
                    "「教务要重印值日表。明儿早起，你先去教导处领一沓空白表，晨练前交我，我往上填名字。」", "dutyhub"),
                Line("roster_take", "赵磊",
                    "他撕了半张纸写上班号塞你手里：「就说是 203 的，赵磊让取的。」\n（跑腿：清晨时段内去教导处领一沓值日表，交给赵磊。过了晨练作废）"),
                Line("roster_done", "赵磊",
                    "他数了数张数，点了头，当场在表头写下自己名字。打那以后，你值日那格他替你扫过两回。"),
                Line("duty2", "赵磊", "先扫后拖。拖把头天夜里泡桶里，第二天一早冻成一疙瘩。", "duty3"),
                Line("duty3", "赵磊", "我睡门边，就是因为这屋归我锁。熄灯、锁门、管水房，我起最早。", "duty4"),
                Line("duty4", "赵磊", "你们睡里侧的，不知道这门的合页一天响多少回。", "duty5"),
                Line("duty5", "赵磊", "你上回周五值日，走得倒利索。下次别这样，检查的人从楼梯口窜出来，全宿舍垫背。", "duty6"),
                Line("duty6", "赵磊", "轮到你的时候，提前跟我说一声。我给你搭个手。别指望回回都行。", "duty7"),
                Line("duty7", "赵磊", "……就这些。值日表自己看，贴着呢。", "end"),

                // ── 查寝熄光线（GDD 钩子：查寝时掩护；异常=点缀且可被现实解释）──
                Line("night1", "赵磊", "熄灯哨一响，我从走廊中间过，每屋门敲两下。没人应，我就算查过了。", "night2"),
                Line("night2", "赵磊", "查寝别嘴碎。值日生听见，名字记上去，第二天贴出来。", "night3"),
                Line("night3", "赵磊", "手电从窗户扫过去的时候都别动。你昨晚咳嗽那几声，捂着点。", "night4"),
                Line("night4", "赵磊", "别多想。你们那点动静我听着了——写上呢，明儿整层挨批，谁也不落好。", "night5"),
                Line("night5", "赵磊", "三楼楼梯口那事，是我起的头。你们底下传的，没一句对。", "night6"),
                Line("night6", "赵磊", "哪有那么多邪乎的。半夜跑操的、洗把脸的，走廊里天天有人。", "night7"),
                Line("night7", "赵磊", "水房龙头冬天滴水，一滴一滴，那是水管的事。你越数它越响。", "night8"),
                Line("night8", "赵磊", "……行了。灯一关，都睡。", "end"),

                // ── 水房线（GDD：宿舍长管水房；年代生活细节）──
                Line("water1", "赵磊", "水房第三个龙头把手又让人拧掉了。这礼拜第二个。", "water2"),
                Line("water2", "赵磊", "打水自己带缸子。暖水瓶里头水垢，越晃越响，过十一点就别喝了。", "water3"),
                Line("water3", "赵磊", "冬天热水就三个眼儿。你别抢，抢也接不满一瓶。", "water4"),
                Line("water4", "赵磊", "早上盆子冻地上，倒点热水激一激再端。硬掰，底下就给你掉了。", "water5"),
                Line("water5", "赵磊", "周远洗漱最磨叽。一条毛巾打湿了擦把脸，回头就躺下唠。", "water6"),
                Line("water6", "赵磊", "湿毛巾挂门后头。别搭栏杆上——值日生瞧见，我们宿舍扣一分。", "water7"),
                Line("water7", "赵磊", "体育生用水多，轮着你等就等。抢龙头的，没有不挨通报的。", "water8"),
                Line("water8", "赵磊", "……就这样。明天早上我跑步，要起就起，不起来拉倒。", "end"),

                // 共用收尾（narrative speaker 空，周远同款写法）
                Line("end", "", "对铺的床板响了两下，随后没了动静。")
            };
        }

        // ── 行/选项构造 helper（原 SceneSetupTool 私有版迁入，全库唯一构造入口）──

        public static DialogueLineData Line(string lineId, string speaker, string text,
            string nextLineId = "", List<DialogueChoiceData>? choices = null)
        {
            // DLG-04：混写句在这一处拆干净（旁白 beat 与台词分家），
            // 全部 199 行（含运行时补丁行）共用同一条入口，呈现层不再猜。
            Core.DialogueBeat beat = Core.DialoguePresentation.Normalize(speaker, text);

            return new DialogueLineData
            {
                LineId = lineId,
                Speaker = beat.Speaker,
                Text = beat.Text,
                Narration = beat.Narration,
                NextLineId = nextLineId,
                Choices = choices ?? new List<DialogueChoiceData>()
            };
        }

        public static DialogueChoiceData Choice(string label, string nextLineId, int trustDelta = 0)
        {
            return new DialogueChoiceData
            {
                Label = label,
                NextLineId = nextLineId,
                TrustDelta = trustDelta
            };
        }
    }
}
