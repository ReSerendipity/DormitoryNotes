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
    /// + EnsureErrandChoices 补的 8 句回复行（speaker 固定"周晚"）；B 对话 3 句；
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
        // M4 遗留队列②尾批：科任（≥8 句档；与课代表分工——收作业归她，竞赛/备考/办公室归我）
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
        // v0.2 序章（2026-12-15）：新开局在 203 之前的那一段，只播一次。
        public const string DialogueProloguePath = "Assets/Data/NPCs/D_Dialogue_Prologue.asset";
        // v0.2 第一天（2026-12-15）：班主任点名 + 三件事，只在前三天生效。
        public const string DialogueHomeroomFirstPath = "Assets/Data/NPCs/D_Dialogue_Homeroom_First.asset";
        // v0.2 第二天下午：宿舍楼下领被褥，四个女生第一次一起干活。
        public const string DialogueIssueSuppliesPath = "Assets/Data/NPCs/D_Dialogue_Issue_Supplies.asset";
        // v0.2 第六天放学：传达室接家里电话。
        public const string DialoguePhoneHomePath = "Assets/Data/NPCs/D_Dialogue_Phone_Home.asset";
        public const string DialogueMidtermDayPath = "Assets/Data/NPCs/D_Dialogue_Midterm_Day.asset";
        public const string DialogueScoreBoardPath = "Assets/Data/NPCs/D_Dialogue_Score_Board.asset";
        public const string DialogueTermEndNightPath = "Assets/Data/NPCs/D_Dialogue_Term_End_Night.asset";
        public const string DialogueWinterLeavePath = "Assets/Data/NPCs/D_Dialogue_Winter_Leave.asset";
        public const string DialogueWinterReturnPath = "Assets/Data/NPCs/D_Dialogue_Winter_Return.asset";
        public const string DialogueTermStartPath = "Assets/Data/NPCs/D_Dialogue_Term_Start.asset";
        public const string DialogueBlackoutPath = "Assets/Data/NPCs/D_Dialogue_Blackout.asset";
        public const string DialogueFirstMockPath = "Assets/Data/NPCs/D_Dialogue_First_Mock.asset";
        public const string DialogueMockScorePath = "Assets/Data/NPCs/D_Dialogue_Mock_Score.asset";
        public const string DialogueKneePath = "Assets/Data/NPCs/D_Dialogue_Knee.asset";
        public const string DialogueParentMeetingPath = "Assets/Data/NPCs/D_Dialogue_Parent_Meeting.asset";
        public const string DialogueGraduationPhotoPath = "Assets/Data/NPCs/D_Dialogue_Graduation_Photo.asset";
        public const string DialogueSecondMockPath = "Assets/Data/NPCs/D_Dialogue_Second_Mock.asset";
        public const string DialogueGaokaoDay1Path = "Assets/Data/NPCs/D_Dialogue_Gaokao_Day1.asset";
        public const string DialogueGaokaoDay2Path = "Assets/Data/NPCs/D_Dialogue_Gaokao_Day2.asset";
        public const string DialogueLastDayPath = "Assets/Data/NPCs/D_Dialogue_Last_Day.asset";

        /// <summary>已登记的对话资产（dlg_roommate_c＝M4·T2 赵蕾 0→1，32 句按 P-1"每人 ≥30 句"口径）。</summary>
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
                new DialogueRegistration { DialogueId = "dlg_prologue", Path = DialogueProloguePath },
                new DialogueRegistration { DialogueId = "dlg_homeroom_first", Path = DialogueHomeroomFirstPath },
                new DialogueRegistration { DialogueId = "dlg_issue_supplies", Path = DialogueIssueSuppliesPath },
                new DialogueRegistration { DialogueId = "dlg_phone_home", Path = DialoguePhoneHomePath },
                new DialogueRegistration { DialogueId = "dlg_midterm_day", Path = DialogueMidtermDayPath },
                new DialogueRegistration { DialogueId = "dlg_score_board", Path = DialogueScoreBoardPath },
                new DialogueRegistration { DialogueId = "dlg_term_end_night", Path = DialogueTermEndNightPath },
                new DialogueRegistration { DialogueId = "dlg_winter_leave", Path = DialogueWinterLeavePath },
                new DialogueRegistration { DialogueId = "dlg_winter_return", Path = DialogueWinterReturnPath },
                new DialogueRegistration { DialogueId = "dlg_term_start", Path = DialogueTermStartPath },
                new DialogueRegistration { DialogueId = "dlg_blackout", Path = DialogueBlackoutPath },
                new DialogueRegistration { DialogueId = "dlg_first_mock", Path = DialogueFirstMockPath },
                new DialogueRegistration { DialogueId = "dlg_mock_score", Path = DialogueMockScorePath },
                new DialogueRegistration { DialogueId = "dlg_knee", Path = DialogueKneePath },
                new DialogueRegistration { DialogueId = "dlg_parent_meeting", Path = DialogueParentMeetingPath },
                new DialogueRegistration { DialogueId = "dlg_graduation_photo", Path = DialogueGraduationPhotoPath },
                new DialogueRegistration { DialogueId = "dlg_second_mock", Path = DialogueSecondMockPath },
                new DialogueRegistration { DialogueId = "dlg_gaokao_day1", Path = DialogueGaokaoDay1Path },
                new DialogueRegistration { DialogueId = "dlg_gaokao_day2", Path = DialogueGaokaoDay2Path },
                new DialogueRegistration { DialogueId = "dlg_last_day", Path = DialogueLastDayPath },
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
                    Notice = "周晚试探着开口想跟你借钱，话到一半自己咽了回去——气氛僵了一下。",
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
                    Notice = "午饭时周晚跟别人一桌坐，没叫你。你没说什么，就是有点堵。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 37
                },
                new SocialEventDef
                {
                    Id = "reconcile_share", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "周晚把家里寄来的橘子分了你一半，剥着皮聊了两句，气氛松下来。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 5
                },
                new SocialEventDef
                {
                    Id = "reconcile_note", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "周晚主动把笔记借你抄，笔迹乱得像鬼画符，但你心里暖了一下。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 2
                },
                new SocialEventDef
                {
                    Id = "reconcile_step", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她为前两天的事递了个台阶，你们装作没发生过，翻篇了。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 13
                },

                // ── M4·T4 首批 +30（P-3 拍板）：冲突 15 / 和解 15 按对追加；
                // NpcId 分布到三名室友（各 5+5）——Settle 按 def.NpcId 记信任、账本对 b/c 通；
                // 采样加权仍是原型口径（Director 单信任源，多 NPC 分组为其后续，T4 不动运行期语义）。
                // 数值走既有口径：信任 ±1~4、理智 ±1~2、压抑 ±2~6（和解给喘息）。
                // seed 全表互不相同（确定性节律的分布参数）；文本年代口语、零占位、
                // 不绑星期专属状态（触发=跨天抽点，与值日/课表无对撞面）。

                // 周晚（失眠话痨）：夜聊/打水/占座/借笔记的日常摩擦与和好
                new SocialEventDef
                {
                    Id = "conflict_nighttalk", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周晚的夜聊聊过了熄灯点，被外头值日生敲了门。连累你挨了半宿静。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 41
                },
                new SocialEventDef
                {
                    Id = "conflict_waterforget", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "她托你捎的热水，你忘了。缸子在窗台凉透了，她没说啥，自己又去打了一趟。",
                    TrustDelta = -3, SanityDelta = 0f, PressureDelta = 4f, Seed = 53
                },
                new SocialEventDef
                {
                    Id = "conflict_joke", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你拿她数羊的事在人家面前学了一遍。她脸挂了，两晚没搭理你。",
                    TrustDelta = -4, SanityDelta = -1f, PressureDelta = 5f, Seed = 67
                },
                new SocialEventDef
                {
                    Id = "conflict_notewet", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "借你的笔记让雨浸了，字糊了一片。她翻到头，一句没说，合上了。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 79
                },
                new SocialEventDef
                {
                    Id = "conflict_bump", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "半宿你翻身撞了床柱，她咳嗽一声，把被子蒙过去。这一夜谁都没再出声。",
                    TrustDelta = -1, SanityDelta = -1f, PressureDelta = 2f, Seed = 83
                },
                new SocialEventDef
                {
                    Id = "reconcile_waterfill", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她跑早操前把水打回来，也给你灌满一瓶。像顺手，可瓶摆在你床头。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 89
                },
                new SocialEventDef
                {
                    Id = "reconcile_secret", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "熄灯后她侧过头，讲了件只跟你说过的事。讲到两点你也没困。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 97
                },
                new SocialEventDef
                {
                    Id = "reconcile_pickles", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她从食堂捎回半份腌白菜，说是家里寄的，非要你尝尝咸淡。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 101
                },
                new SocialEventDef
                {
                    Id = "reconcile_windowsit", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "自习室她给你占下靠窗座，自己那本习题压在你桌上——占座条都没揭。",
                    TrustDelta = 2, SanityDelta = 0f, PressureDelta = -2f, Seed = 107
                },
                new SocialEventDef
                {
                    Id = "reconcile_dormlaugh", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她讲了个自己的段子，自己先笑，把全宿舍都逗醒了。那点闷气笑没了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 113
                },

                // 李笑（内卷省吃）：错题/小灯/家信/值日——安静人的别扭与照拂
                new SocialEventDef
                {
                    Id = "conflict_answerwrong", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "抄了李笑的习题，错了俩。她没说啥，把自己的本往回收了半掌。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 127
                },
                new SocialEventDef
                {
                    Id = "conflict_addmeat", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你替她说「加块肉」，她皱眉把你拦下。窗口前安静了一瞬，脸有点挂不住。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 131
                },
                new SocialEventDef
                {
                    Id = "conflict_biglight", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "她正钻被窝做题，你错手拉亮了大灯。她那一笔划出格，半天没言语。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 139
                },
                new SocialEventDef
                {
                    Id = "conflict_letterloud", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "传达室喊「李笑家里来信」，你顺嘴学了一遍。她把信塞进枕头底下，没吭声。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 149
                },
                new SocialEventDef
                {
                    Id = "conflict_dutyleave", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "轮她值日你提前溜了，她一个人拖完地。第二天黑板的值日表上多了一行小字。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 157
                },
                new SocialEventDef
                {
                    Id = "reconcile_eraser", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她把一块新橡皮掰成两半，半块搁在你桌角。动作生硬，一句话没有。",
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
                    Notice = "锁宣传栏那晚她在楼梯口等你。嘴上说的是楼道风大，不是等你。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 179
                },
                new SocialEventDef
                {
                    Id = "reconcile_bottle", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你熄灯前把暖水递到她床里侧。她先摁进被窝，过了一会儿说：是热的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 181
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoelace", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她鞋带断了拿铁丝拧。体育生要打趣，她自己先笑了，笑得挺响。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 191
                },

                // 赵蕾（体育生·宿舍长）：晨跑/单杠/水房/查寝——直筒子的摩擦与照拂
                new SocialEventDef
                {
                    Id = "conflict_morningsleep", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "她喊你晨跑，你回了句「困」又睡过去。她出门那一下，门关得比平时重。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 193
                },
                new SocialEventDef
                {
                    Id = "conflict_pullups", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "测单杠她给你数数，数串了行，你少算了三个。你俩谁也没提这茬。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 197
                },
                new SocialEventDef
                {
                    Id = "conflict_hotwater", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "水房热水你接多了，剩的半瓶泼在池台。她端着盆站到别的龙头，没说你。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 199
                },
                new SocialEventDef
                {
                    Id = "conflict_checkanswer", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "查寝你替她应了一声，被值日生记了俩。她没告状，下铺脸绷着。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 211
                },
                new SocialEventDef
                {
                    Id = "conflict_ballpass", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "球场你传她传晚了，球丢了。她摆摆手，后半截再没朝你要过球。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 2f, Seed = 223
                },
                new SocialEventDef
                {
                    Id = "reconcile_waterdrop", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "早操铃没响她先回来，一瓶热水搁你床柱上。没说给你的，可瓶上还有热气。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 227
                },
                new SocialEventDef
                {
                    Id = "reconcile_curtain", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "查寝的灯扫过来前，她把帘子替你拉严了。嘴上说一句：别讲话。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 233
                },
                new SocialEventDef
                {
                    Id = "reconcile_slowrun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "跑到半圈她放慢半步，跟你并了肩。头也不回，说了句：顺着气。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 239
                },
                new SocialEventDef
                {
                    Id = "reconcile_thermos", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "她教你拿钳子正暖水瓶的把手。弄好了她把瓶塞你手里：下回自己弄。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 241
                },
                new SocialEventDef
                {
                    Id = "reconcile_squatback", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "测引体她蹲在你后头让你踩着背借力。闷哼一声，腰又挺直了。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 251
                },

                // ── M4 续批（事件池第二批 +30，2026-10-20）：仍按对追加（本批 15/15，全池 33/33）；
                // a/b/c 各 5+5；seed 257 起全表互异；数值口径同前（信任 ±1~4、理智 ±1~2、压抑 ±2~6）。
                // 埋线呼应：李笑"白球鞋"接对话 m3 线、"水果糖"接 f2 学费线；赵蕾"传球/借钥匙"接
                // reconcile_slowrun/reconcile_curtain 的照拂升级；周晚批接夜聊/占座/家信母题。

                // 周晚 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_nightwhisper", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周晚拉着你唠过了熄灯点，值日生敲门记了俩名字。你怨她，她嘟囔：记名怕啥——可流动红旗悬了。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 2f, Seed = 257
                },
                new SocialEventDef
                {
                    Id = "conflict_towel", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "她借你毛巾三天没还。你一提，她一拍头——那毛巾在她床底下都沤出味了。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 263
                },
                new SocialEventDef
                {
                    Id = "conflict_passnote", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "自习课你俩传条子，课代表把条子拍在桌沿：交不交？周晚先笑了，你没笑。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 269
                },
                new SocialEventDef
                {
                    Id = "conflict_letterstare", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "她凑过来瞅你手里的家信，你顺手折了。她的手在半空停了一下，讪讪收回去。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 271
                },
                new SocialEventDef
                {
                    Id = "conflict_ballbed", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "球塞在周晚床底下，她训练时一脚把它踢了出来，再蹬回你床边——没弯腰捡。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 447
                },
                // 周晚 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_bun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她跑早操顺手捎回俩馒头，扔你一个：接着。还烫手——她自己那个先咬了半口。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 281
                },
                new SocialEventDef
                {
                    Id = "reconcile_alarm", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你睡过了，她摇醒你、又在门口替你挡了一嘴。早操缺半拍，没人查出来。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 293
                },
                new SocialEventDef
                {
                    Id = "reconcile_story", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她说起小时候县里的社戏，声音越压越低。那晚你没怎么翻身，她也没怎么说话。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 307
                },
                new SocialEventDef
                {
                    Id = "reconcile_umbrella", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "下雨你被困在教室，她折回来打伞接你。俩人一伞，她半边肩膀淋透了。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 311
                },
                new SocialEventDef
                {
                    Id = "reconcile_frost", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "早上玻璃上霜，她划了个小人说像你。你凑近一瞧：那明明像李笑。宿舍笑作一团。",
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
                    Notice = "打饭借了李笑两块钱，说好周一还，忘了。那几天她买饭总盯着自己那点零钱看。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 331
                },
                new SocialEventDef
                {
                    Id = "conflict_notebook", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "借她错题本你翻页太猛，撕下半页毛边。她拿回去把毛边压平，没说你的不是。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 337
                },
                new SocialEventDef
                {
                    Id = "conflict_curtainpull", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你俩夜聊声压不住，李笑把帘子蒙过了头。这一宿，她那帘子没再掀开。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 343
                },
                new SocialEventDef
                {
                    Id = "conflict_noseypaper", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "讲评卷你瞟她的答卷，她手一盖，把卷子往怀里挪了半寸。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 347
                },
                // 李笑 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_seatwarm", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "冬天她先把凳子挪到炉边、替你焐热了才坐回去。就一个字：坐。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 359
                },
                new SocialEventDef
                {
                    Id = "reconcile_correct", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她拿红笔给你圈错题，圈完把笔帽扣上。没说那句早跟你讲。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 367
                },
                new SocialEventDef
                {
                    Id = "reconcile_candy", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "月考完你桌角多了半块水果糖，她说是家里捎多了。你知道她家紧，糖还是收了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 373
                },
                new SocialEventDef
                {
                    Id = "reconcile_hotwater", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她暖壶灌满，见你没去水房，默默给你缸子也续了一杯，放回你桌上。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 379
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoes", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她爸应她的白球鞋真买来了。她打饭回来专绕着水洼走，冲人笑了一下——头一回那么爱笑。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -4f, Seed = 383
                },

                // 赵蕾 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_dawnnoise", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "熄灯后你俩又唠上，对铺的床杆停了。赵蕾打水回来把脸盆搁得很响，骂了句不懂暗号。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 389
                },
                new SocialEventDef
                {
                    Id = "conflict_balllate", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "班赛你晚到，缺人让外班抢下俩球。赵蕾拧着眉：下回准时，或者别来。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 397
                },
                new SocialEventDef
                {
                    Id = "conflict_uniform", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "湿衣服挂她椅背上，把她训练服洇湿一片。她拎起来抖了两把，搭到外线去了。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 401
                },
                new SocialEventDef
                {
                    Id = "conflict_sneaklight", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你摸黑看闲书，赵蕾把手电收走攥着，站了三秒才还。对铺一宿没动静。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 409
                },
                new SocialEventDef
                {
                    Id = "conflict_washday", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "周日大洗她占住俩龙头，你端着盆站着。她让出半个眼儿，脸上不松。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 419
                },
                // 赵蕾 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_pass", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "班赛她连传你仨球，第三个进了。赵蕾冲你点头——一天里唯一一回。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -4f, Seed = 421
                },
                new SocialEventDef
                {
                    Id = "reconcile_keytrust", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "放假前锁门，她把钥匙塞给你：看着屋。回来钥匙还在你手里，她就俩字——行啊。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 431
                },
                new SocialEventDef
                {
                    Id = "reconcile_coat", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "早操风硬，她把旧训练服扔过来：穿，哆嗦成那样。话糙，手挺轻。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 433
                },
                new SocialEventDef
                {
                    Id = "reconcile_snowball", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "初雪她忘了队列，拽上周晚和你打雪仗，被老师记了名——仨人笑到肚子疼。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -5f, Seed = 439
                },
                new SocialEventDef
                {
                    Id = "reconcile_halfmop", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你拖完楼梯提桶下楼，赵蕾迎面接过半桶，一句没讲。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 443
                },

                // ── 第三批 +30（2026-10-20，proto.58）：按对追加，全池 48/48；a/b/c 各 5+5；
                // seed 449~631 与前 66 个全互异；数值口径同前；埋线：E-snowpush 接白球鞋（E56），
                // conflict_lockup/keyreturn 接钥匙母题（E63），reconcile_notes 接错题本（E49/E53）。

                // 周晚 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_nightwatch", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你替她值夜等广播室回信，等到十点她没来——信也没来。她第二天自己去了，没叫你。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 449
                },
                new SocialEventDef
                {
                    Id = "conflict_snowgrave", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "你堆的雪人让她半夜起来尿尿碰塌了头。她心疼雪人不敢心疼你，站在门口念叨了一宿。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 457
                },
                new SocialEventDef
                {
                    Id = "conflict_waterfight", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "水房你俩抢水斗起水仗，湿着回去被赵蕾逮个正着。周晚嘴快说是你起的头——你没起。",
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
                    Notice = "周晚装病逃早操，半句谎替你圆得严严实实，被查出来记俩名。她怨你嘴不严——可你也冤。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 471
                },
                // 周晚 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_nightcap", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她把她那顶带耳朵的棉帽借你戴一宿，早上帽子回到她头上，耳朵是支棱着的，人是清醒的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 479
                },
                new SocialEventDef
                {
                    Id = "reconcile_sharefood", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她家里捎来一网兜柿饼，分你俩软乎的。她说话噎人，手不噎人。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 487
                },
                new SocialEventDef
                {
                    Id = "reconcile_snowman", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "雪后她重新堆了个雪人，头安得歪歪的，冲你挑挑眉：这回耐碰了。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 491
                },
                new SocialEventDef
                {
                    Id = "reconcile_shoeborrow", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你鞋开胶了，周晚把她的旧球鞋借你应急。她脚大，你走路像踩船，可她全程替你挡着笑。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 499
                },
                new SocialEventDef
                {
                    Id = "reconcile_sickday", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你嗓子哑了，周晚一晚上替你接了三回水、捎了半份粥，唠嗑都压着声。她记仇，也记好。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 503
                },

                // 李笑 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_wrongumbrella", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "雨里你拿了李笑那把黑伞就走，她把她的借给了别人。她在雨里跑回宿舍，书抱得高高的。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 509
                },
                new SocialEventDef
                {
                    Id = "conflict_pencilcase", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你借她的铅笔盒忘在教室，找回时少一支笔。她数了两遍，把盖子合上的声音很轻。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 517
                },
                new SocialEventDef
                {
                    Id = "conflict_borrowlate", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "说好借李笑半张草纸，你还回去一张用过的。她收下压在桌角，下回没再借你。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 521
                },
                new SocialEventDef
                {
                    Id = "conflict_lampbattery", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "李笑的小夜灯没电，你答应了捎电池又忘了。她那一晚就着走廊光做题，第二天眼下两团青。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 523
                },
                new SocialEventDef
                {
                    Id = "conflict_snowstep", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "雪后你踩了她晾在窗台的鞋印子，一排灰月牙。她擦鞋时没说你，擦得格外久。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 529
                },
                // 李笑 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_sharecandy", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你桌角多了半块水果糖。李笑不看你，说家里捎多了。她的谎说得比谁都拙。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 541
                },
                new SocialEventDef
                {
                    Id = "reconcile_glove", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她把自己那只旧手套塞给你——就一只，右手的。她自己的左手缩进袖子里，走得笔直。",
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
                    Notice = "雪堵了宿舍门口那条道，李笑把你那辆破车从雪里推出来。她鞋上还有水，没提这茬。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 557
                },
                new SocialEventDef
                {
                    Id = "reconcile_notes", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她的错题本递到你手里：这回撕页小心点。后头加了页角，新本旧本摂得整整齐齐。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 563
                },

                // 赵蕾 冲突 5
                new SocialEventDef
                {
                    Id = "conflict_wakeup", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你晨跑装肚子疼溜号，赵蕾没揭你，自己跑了个双份。回来她把你的份也浇好了——脸是绷的。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 569
                },
                new SocialEventDef
                {
                    Id = "conflict_lockup", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "锁门钥匙你弄丢了一回，配的新钥匙迟了三天才给她。这三天她都睡门边那铺，和衣。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 577
                },
                new SocialEventDef
                {
                    Id = "conflict_ballstep", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "球场你踩了赵蕾新球鞋，白鞋一月牙。她抱着鞋看了三秒，说：下回看脚。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 583
                },
                new SocialEventDef
                {
                    Id = "conflict_mopfight", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你俩抢同一把拖把，把它掰成两截。赵蕾把两截都归置好，回头罚你俩一人拖一层楼。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 587
                },
                new SocialEventDef
                {
                    Id = "conflict_nightcheck", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "查寝你替赵蕾应了声，应错了拍子，值日生听出不对。俩人罚站走廊，她一晚上没看你。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 593
                },
                // 赵蕾 和解 5
                new SocialEventDef
                {
                    Id = "reconcile_mittens", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "她训练戴的半指手套，回来扔你一副厚的：手都冻僵了还传球。话冲，东西是暖的。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 599
                },
                new SocialEventDef
                {
                    Id = "reconcile_runwait", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "晨跑她在岔路口等你半圈。谁也没提等的事，并着肩跑完，像顺路。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 601
                },
                new SocialEventDef
                {
                    Id = "reconcile_sweepshare", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "雪天扫操场，她把背风那片让给你扫，自己包了下风口。扫完她头发上是雪，脸上是汗。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 607
                },
                new SocialEventDef
                {
                    Id = "reconcile_dumbbell", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "器械房她教你举轻的那副，自己压着重的练。你问她为啥，她说：你上回帮我数了一礼拜的数。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 611
                },
                new SocialEventDef
                {
                    Id = "reconcile_keyreturn", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你配的新钥匙她收了，转头把宿舍钥匙又塞回你手里一把：丢了回回配，不如俩人都留着。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 617
                },

                // ── 收尾批 +24（2026-10-20，proto.59）：冲突/和解按 12/12，全池 120 条达
                // GDD §13 事件池红线；a/b/c 各 4+4；seed 619~773 与既有 96 个互异；零占位。
                // 埋线续咬合：extrabaozi 接「家里捎多了」母题（E54/E82）、newbatteries 接
                // lampbattery（E80）、redflag 接 nightwatch 的流动红旗、parcelshare 接 f 链家信。

                // 周晚 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_nightreading", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "周晚钻被窝看闲书，床板响了你半宿。她倒是先睡着了，你听着房梁到天亮。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 2f, Seed = 619
                },
                new SocialEventDef
                {
                    Id = "conflict_notebust", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "她借你的名儿递条子，让人当场逮了个半句。老师念的是你的姓，她低头扒饭装没这事。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 631
                },
                new SocialEventDef
                {
                    Id = "conflict_bookcoupon", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "她拿你的书券替她自己换了杂志，还回来时两手空空。你说算了，她心里记下了这个「算了」。",
                    TrustDelta = -3, SanityDelta = 0f, PressureDelta = 4f, Seed = 641
                },
                new SocialEventDef
                {
                    Id = "conflict_shoutname", Kind = SocialEventKind.Conflict, NpcId = "roommate_a",
                    Notice = "大庭广众周晚喊了你那诨名，一操场回头看你。你红着脸，她笑得直拍腿。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 2f, Seed = 643
                },
                // 周晚 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_alarmwake", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "今早她比铃起得早，憋着没唠，只摇你两下：快走，占了头排。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 647
                },
                new SocialEventDef
                {
                    Id = "reconcile_fixedstool", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你那条瘸腿凳子，她晌午拿去拿铁丝捆了三道。你坐下，不晃了。她照旧咋咋呼呼。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 653
                },
                new SocialEventDef
                {
                    Id = "reconcile_extrabaozi", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "她打饭多捎了俩包子搁你桌上，说是窗口大姐多给的。这谎编得，跟李笑一个师门出来的。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 659
                },
                new SocialEventDef
                {
                    Id = "reconcile_mendsocks", Kind = SocialEventKind.Reconcile, NpcId = "roommate_a",
                    Notice = "你袜底破了个洞，她丢过来一捆粗线：自己缝。回头瞅，她那头的针脚比你的密。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 661
                },

                // 李笑 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_steploud", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你晨起一脚踩了李笑晾床底的干橘子皮。她看了看，把渣扫进簸箕，一天没言语。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 673
                },
                new SocialEventDef
                {
                    Id = "conflict_pencilclip", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "借她那支唯一的钢笔忘了三天，还回去笔帽夹崩了。她写字时把有夹的那面朝下扣着。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 677
                },
                new SocialEventDef
                {
                    Id = "conflict_scoreask", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "你当着人来问李笑月考考了多少。她说还行，走了。后来你才知道她那回没考好。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 683
                },
                new SocialEventDef
                {
                    Id = "conflict_raincoat", Kind = SocialEventKind.Conflict, NpcId = "roommate_b",
                    Notice = "湿雨衣挂她椅背上，把她练习服又洇了一遍。她把两件衣裳一里一外错开挂，一晚上背对着你。",
                    TrustDelta = -2, SanityDelta = 0f, PressureDelta = 3f, Seed = 691
                },
                // 李笑 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_desksun", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她说窗那排晌午晒，硬把座位跟你换了。理由是省眼——她自己才最熬眼。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 701
                },
                new SocialEventDef
                {
                    Id = "reconcile_newbatteries", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你给她小夜灯捎了两节新电池。她那晚的灯很亮，她把灯往俩床当中推了推，照见两本习题。",
                    TrustDelta = 2, SanityDelta = 1f, PressureDelta = -3f, Seed = 709
                },
                new SocialEventDef
                {
                    Id = "reconcile_fixtogether", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "你抄她笔记抄错个习字，她拿红笔改，末了把你错的那几处也一一圈了。这回没说早跟你讲。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 719
                },
                new SocialEventDef
                {
                    Id = "reconcile_parcelshare", Kind = SocialEventKind.Reconcile, NpcId = "roommate_b",
                    Notice = "她家里寄来的包裹分了四份：赵蕾一份，周晚一份，你一份，她自己落几个橘子皮。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 727
                },

                // 赵蕾 冲突 4
                new SocialEventDef
                {
                    Id = "conflict_formsblank", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "班报项目你负责收，收到截止还空着俩。赵蕾拿自己笔迹填了，回头骂了你半节下课。",
                    TrustDelta = -2, SanityDelta = -1f, PressureDelta = 3f, Seed = 733
                },
                new SocialEventDef
                {
                    Id = "conflict_barsit", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你单杠半途一松，一屁股坐垫上。赵蕾憋笑背过身，肩膀抖了老半天，没扶你。",
                    TrustDelta = -1, SanityDelta = -1f, PressureDelta = 2f, Seed = 739
                },
                new SocialEventDef
                {
                    Id = "conflict_grease", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "你擦完咸菜没抹手，往她白训练服上一靠，两道油印。她在水房搓了两遍，那件小了一号。",
                    TrustDelta = -3, SanityDelta = -1f, PressureDelta = 4f, Seed = 743
                },
                new SocialEventDef
                {
                    Id = "conflict_missingbib", Kind = SocialEventKind.Conflict, NpcId = "roommate_c",
                    Notice = "让你看管的号码布她自己忘带了，你替缺席了一项目。她脸比你还黑，跑了趟教务替你说话。",
                    TrustDelta = -1, SanityDelta = 0f, PressureDelta = 3f, Seed = 751
                },
                // 赵蕾 和解 4
                new SocialEventDef
                {
                    Id = "reconcile_iodine", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "你小腿磕在水泥沿上，她背你去医务室，碘酒倒得比棉球还大方，就说了句：别乱动。",
                    TrustDelta = 3, SanityDelta = 1f, PressureDelta = -4f, Seed = 757
                },
                new SocialEventDef
                {
                    Id = "reconcile_whitesheet", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "宿舍白被单得了九十八分，值日生说挂起来给人看。她说挂就挂——睡里侧那位没挪窝。",
                    TrustDelta = 3, SanityDelta = 2f, PressureDelta = -5f, Seed = 761
                },
                new SocialEventDef
                {
                    Id = "reconcile_relaybaton", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "班接力缺棒次，她把棒塞你手里：第四棒，别掉。冲线那会儿全班喊的是你名。",
                    TrustDelta = 4, SanityDelta = 2f, PressureDelta = -6f, Seed = 769
                },
                new SocialEventDef
                {
                    Id = "reconcile_redflag", Kind = SocialEventKind.Reconcile, NpcId = "roommate_c",
                    Notice = "卫生流动红旗回来了，她把旗杆搁柜顶：轮值擦，别碰倒。那宿，全宿舍睡得都瓷实。",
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

        // ── 第六天放学 · 传达室电话（v0.2）：母亲问三句，她答三个字 ──
        // 写法：通话对方只出现在 speaker 里（"母亲（听筒）"），不写她那边的情景；
        // 电流声与电视声都放旁白，不解释。挂电话后老陈那句话是这场唯一的暖。
        private static List<DialogueLineData> PhoneHomeLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（老陈从传达室窗口探出头，手里举着一张纸条。）", "p2"),
                Line("p2", "老陈", "203，林晓！电话！", "p3"),
                Line("p3", "", "（传达室里一股煤炉和旧报纸的味道。老陈把听筒递给她，自己往门外站了站。）", "p4"),
                Line("p4", "林晓", "喂。", "p5"),
                Line("p5", "母亲（听筒）", "晓晓？", "p6"),
                Line("p6", "林晓", "妈。", "p7"),
                Line("p7", "母亲（听筒）", "吃饭了没有？", "p8"),
                Line("p8", "林晓", "吃了。", "p9"),
                Line("p9", "母亲（听筒）", "钱够不够？", "p10"),
                Line("p10", "林晓", "够。", "p11"),
                Line("p11", "", "（听筒里有电流声，很远。母亲那边好像有人在看电视。）", "p12"),
                Line("p12", "母亲（听筒）", "你爸说，别省。该吃吃。", "p13"),
                Line("p13", "林晓", "知道了。", "p14"),
                Line("p14", "", "（母亲停了一下。）", "p15"),
                Line("p15", "母亲（听筒）", "学习……累不累？", "p16"),
                Line("p16", "", "（林晓看着窗外。）", "p17"),
                Line("p17", "林晓", "不累。", "p18"),
                Line("p18", "母亲（听筒）", "那就好。那就好。", "p19"),
                Line("p19", "", "（又停了一下。）", "p20"),
                Line("p20", "母亲（听筒）", "家里都好，不用惦记。", "p21"),
                Line("p21", "林晓", "嗯。", "p22"),
                Line("p22", "母亲（听筒）", "那……挂了吧。电话费贵。", "p23"),
                Line("p23", "林晓", "妈。", "p24"),
                Line("p24", "母亲（听筒）", "嗯？", "p25"),
                Line("p25", "林晓", "……没事。挂了。", "p26"),
                Line("p26", "", "（她把听筒放回去。老陈进来，把一张单子推给她。）", "p27"),
                Line("p27", "老陈", "三分钟。一毛五。", "p28"),
                Line("p28", "", "（林晓从口袋里摸出零钱，数了三个五分的硬币，放在柜台上。）", "p29"),
                Line("p29", "老陈", "你妈声音挺亮的。", "p30"),
                Line("p30", "林晓", "……嗯。", "p31"),
                Line("p31", "老陈", "亮好。亮说明身子好。", "p32"),
                Line("p32", "", "（他低头继续听收音机。林晓站了一会儿，走出传达室。）", "p33"),
                Line("p33", "", "（外面天已经暗了。广播室的喇叭响了一下，又没了。）"),
            };
        }

        // ── 第四天 · 期中（v0.2）：数学最后一道空着，陈晨替他圆场 ──
        // ── 第四天 · 期中（v0.2）：数学最后一道空着，陈晨替他圆场 ──
        private static List<DialogueLineData> MidtermDayLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（考场是按班级打乱的。林晓坐在第三列第五排，前面是个不认识的男生，后面是陈晨。）", "p2"),
                Line("p2", "", "（第一场语文。作文题：《熟悉的地方》。）", "p3"),
                Line("p3", "", "（她写了校门。写到“铁门漆成绿色，掉了漆的地方露出锈”时，停了很久。）", "p4"),
                Line("p4", "", "（第二场数学。最后一道大题，她看了三遍，还是只写了一个“解”。）", "p5"),
                Line("p5", "", "（收卷前五分钟，前面那个男生回头看了一眼。监考老师敲了敲桌子。）", "p6"),
                Line("p6", "监考老师", "往前看。", "p7"),
                Line("p7", "", "（男生转回去。林晓低头，把草稿纸翻了个面。）", "p8"),
                Line("p8", "", "（考完出来，走廊里全是人对答案。陈晨从后面追上来。）", "p9"),
                Line("p9", "陈晨", "最后一道，你算出来多少？", "p10"),
                Line("p10", "林晓", "……我空着。", "p11"),
                Line("p11", "", "（陈晨愣了一下，然后说。）", "p12"),
                Line("p12", "陈晨", "哦。那道题超纲了。", "p13"),
                Line("p13", "林晓", "超纲？", "p14"),
                Line("p14", "陈晨", "最后一步要用下学期的内容。老师说了，做不出来不扣分。", "p15"),
                Line("p15", "", "（他说完就走了，走得很快，像怕她追问。）", "p16"),
                Line("p16", "", "（林晓站在原地。她知道他在撒谎——那道题上学期讲过，在课本最后一页的边角上。）"),
            };
        }

        // ── 第五天 · 出分（v0.2）：红榜、周晚前十、孙玉梅一句“不敢写？” ──
        private static List<DialogueLineData> ScoreBoardLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（红纸贴出来的时候，人已经围了三层。）", "p2"),
                Line("p2", "", "（林晓从人缝里往里看。她从下往上看，找到自己的名字：第 29 名。数学 61。）", "p3"),
                Line("p3", "", "（她退出来，站在台阶上。周晚从人群里挤出来，头发乱了。）", "p4"),
                Line("p4", "周晚", "我第 8！我第 8！（喘气）我从来没进过前十。", "p5"),
                Line("p5", "林晓", "……恭喜。", "p6"),
                Line("p6", "周晚", "你呢你呢？", "p7"),
                Line("p7", "林晓", "29。", "p8"),
                Line("p8", "周晚", "哦。那也挺好。上回你多少？", "p9"),
                Line("p9", "林晓", "没考过。", "p10"),
                Line("p10", "", "（两个人都没说话。风把红纸的一角吹起来，又落下。）", "p11"),
                Line("p11", "", "（李笑从旁边过去，手里拿着一张折起来的纸。她没看榜。）", "p12"),
                Line("p12", "周晚", "她第一。", "p13"),
                Line("p13", "林晓", "嗯。", "p14"),
                Line("p14", "周晚", "她每次都不看。她说看了心里乱。", "p15"),
                Line("p15", "", "（赵蕾从楼里出来，手里夹着值日表。）", "p16"),
                Line("p16", "赵蕾", "都在这儿干什么。走了，吃饭。", "p17"),
                Line("p17", "", "（三个人跟在她后面。走到半路，孙玉梅从办公室方向过来，叫住林晓。）", "p18"),
                Line("p18", "孙玉梅", "林晓。", "p19"),
                Line("p19", "林晓", "孙老师。", "p20"),
                Line("p20", "", "（孙玉梅把手里的卷子递过来。）", "p21"),
                Line("p21", "孙玉梅", "你的数学卷。最后一道，为什么空着？", "p22"),
                Line("p22", "林晓", "不会。", "p23"),
                Line("p23", "", "（孙玉梅看了她两秒。）", "p24"),
                Line("p24", "孙玉梅", "是不会，还是不敢写？", "p25"),
                Line("p25", "", "（林晓没说话。）", "p26"),
                Line("p26", "孙玉梅", "空着是零分。写错了，也可能给步骤分。这个道理你懂。", "p27"),
                Line("p27", "林晓", "……懂。", "p28"),
                Line("p28", "", "（孙玉梅把卷子往她手里一按。）", "p29"),
                Line("p29", "孙玉梅", "懂就好。下回不许空。", "p30"),
                Line("p30", "", "（她说完就走了，皮鞋声一格一格地远了。）"),
            };
        }

        // ── 第七天夜 · 期末（v0.2）：周晚拿出姐姐留下的旧诺基亚 ──
        private static List<DialogueLineData> TermEndNightLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（期末考完那天晚上，宿舍里没人看书。）", "p2"),
                Line("p2", "", "（周晚躺在床上，举着一个东西，在灯下看。是一台旧诺基亚，直板，外壳磨得发亮。）", "p3"),
                Line("p3", "周晚", "我姐的。", "p4"),
                Line("p4", "林晓", "你姐？", "p5"),
                Line("p5", "周晚", "在南方。2003 年走的，走的时候把这个留给我。说等我有事就打。", "p6"),
                Line("p6", "林晓", "你打过吗？", "p7"),
                Line("p7", "", "（周晚摇头。）", "p8"),
                Line("p8", "周晚", "没有。她在厂里，白天不让带电话。", "p9"),
                Line("p9", "", "（她把手机翻过来，后盖里贴着一张小小的照片，看不清脸。）", "p10"),
                Line("p10", "周晚", "她说厂里一个月八百。寄回来六百。", "p11"),
                Line("p11", "林晓", "……那她留两百。", "p12"),
                Line("p12", "周晚", "嗯。她说够。", "p13"),
                Line("p13", "", "（李笑从上铺探出头。她今天话比平时多一点。）", "p14"),
                Line("p14", "李笑", "我哥也在外面。", "p15"),
                Line("p15", "周晚", "在哪儿？", "p16"),
                Line("p16", "李笑", "东莞。做鞋。", "p17"),
                Line("p17", "", "（她把头缩回去。屋子里安静了一会儿。）", "p18"),
                Line("p18", "赵蕾", "睡吧。明天还要收拾东西。", "p19"),
                Line("p19", "", "（周晚把手机塞到枕头底下。）", "p20"),
                Line("p20", "周晚", "林晓。", "p21"),
                Line("p21", "林晓", "嗯。", "p22"),
                Line("p22", "周晚", "你说，她们在外面，过得好不好？", "p23"),
                Line("p23", "", "（林晓看着天花板。走廊的灯从门缝里照进来，一条细线。）", "p24"),
                Line("p24", "林晓", "……应该好吧。", "p25"),
                Line("p25", "周晚", "嗯。应该好。", "p26"),
                Line("p26", "", "（她翻了个身。床板响了一下。）"),
            };
        }

        // ── 第八天上午 · 放假（v0.2）：校门口收拾行李，赵蕾塞腊肉 ──
        private static List<DialogueLineData> WinterLeaveLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（放假那天，校门口全是人。编织袋、被褥卷、塑料桶，堆在路边。）", "p2"),
                Line("p2", "", "（林晓的东西不多：一个编织袋，一床卷起来的被子。）", "p3"),
                Line("p3", "", "（周晚拖着一个大箱子。）", "p4"),
                Line("p4", "周晚", "你帮我看着点，我去买两个包子。", "p5"),
                Line("p5", "林晓", "好。", "p6"),
                Line("p6", "", "（李笑站在离人群远一点的地方，脚边只有一个书包。）", "p7"),
                Line("p7", "", "（赵蕾走过去。）", "p8"),
                Line("p8", "赵蕾", "你东西呢？", "p9"),
                Line("p9", "李笑", "就这些。", "p10"),
                Line("p10", "", "（赵蕾看了一眼那个书包。）", "p11"),
                Line("p11", "赵蕾", "被子呢？", "p12"),
                Line("p12", "李笑", "不带了。家里有。", "p13"),
                Line("p13", "", "（赵蕾没说话，把自己手里的一个袋子递过去。）", "p14"),
                Line("p14", "李笑", "什么？", "p15"),
                Line("p15", "赵蕾", "我妈做的腊肉。拿着。", "p16"),
                Line("p16", "李笑", "我不要。", "p17"),
                Line("p17", "赵蕾", "拿着。", "p18"),
                Line("p18", "", "（赵蕾把袋子塞进她怀里。）", "p19"),
                Line("p19", "赵蕾", "又不是给你的。给你家的。", "p20"),
                Line("p20", "", "（李笑抱着那个袋子，站了一会儿，说了句什么，声音很小。）", "p21"),
                Line("p21", "", "（班车来了。老陈在门口维持秩序，喊得嗓子哑。）", "p22"),
                Line("p22", "老陈", "排队！一个个来！别挤！", "p23"),
                Line("p23", "", "（林晓上车前，回头看了一眼校门。铁门还是那个铁门，绿漆又掉了一块。）"),
            };
        }

        // ── 第九天清晨 · 返校（v0.2）：李笑提前一晚住宿舍，404 毛巾不见了 ──
        private static List<DialogueLineData> WinterReturnLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（正月初八，六点半的班车。）", "p2"),
                Line("p2", "", "（车上全是回县城的学生。过道里堆着行李，有人站着。车窗上全是哈气。）", "p3"),
                Line("p3", "", "（林晓靠窗坐着，脚边是一只编织袋，袋子里有一罐咸菜，用塑料袋裹了三层。）", "p4"),
                Line("p4", "", "（车过收费站，天刚亮。）", "p5"),
                Line("p5", "", "（到校门口的时候，周晚已经在等了，鼻子冻得通红。）", "p6"),
                Line("p6", "周晚", "你可算来了！我等了半个钟头！", "p7"),
                Line("p7", "林晓", "车晚点。", "p8"),
                Line("p8", "周晚", "走走走，食堂还有热粥。", "p9"),
                Line("p9", "", "（203 里，赵蕾先到了，正在擦床板。李笑坐在自己的床上，面前放着一个小布包。）", "p10"),
                Line("p10", "周晚", "李笑，你什么时候到的？", "p11"),
                Line("p11", "李笑", "昨天。", "p12"),
                Line("p12", "周晚", "昨天？你住哪儿？", "p13"),
                Line("p13", "李笑", "宿舍。", "p14"),
                Line("p14", "", "（赵蕾直起腰，看了她一眼。）", "p15"),
                Line("p15", "赵蕾", "你一个人住了一晚上？", "p16"),
                Line("p16", "李笑", "嗯。", "p17"),
                Line("p17", "", "（赵蕾没再问，把抹布拧干。）", "p18"),
                Line("p18", "赵蕾", "吃饭。", "p19"),
                Line("p19", "", "（四个人下楼。走廊里还有别的宿舍在开门，声音一层一层地响。）", "p20"),
                Line("p20", "", "（林晓走在最后。经过 404 那扇门的时候，她看了一眼。）", "p21"),
                Line("p21", "", "（门缝下面的毛巾不在了。）"),
            };
        }

        // ── 第十六天放学 · 二模（v0.2）：孙玉梅一句“稳是好事，别让它变成慢” ──
        private static List<DialogueLineData> SecondMockLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（二模的分数贴在一张白纸上，压在讲台的玻璃板下面。）", "p2"),
                Line("p2", "", "（林晓从窗外看见自己的名次：第 21 名。数学 74。）", "p3"),
                Line("p3", "", "（孙玉梅在讲台上收卷子，抬头看见她。）", "p4"),
                Line("p4", "孙玉梅", "进来。", "p5"),
                Line("p5", "", "（林晓进去。教室里只有她们两个人。）", "p6"),
                Line("p6", "孙玉梅", "看见了吧。", "p7"),
                Line("p7", "林晓", "嗯。", "p8"),
                Line("p8", "孙玉梅", "比一模高 13 分。你知道为什么吗？", "p9"),
                Line("p9", "林晓", "……最后一道写满了。", "p10"),
                Line("p10", "", "（孙玉梅摇头。）", "p11"),
                Line("p11", "孙玉梅", "因为你前面少算了七分钟。", "p12"),
                Line("p12", "", "（她把一叠答题卡推到桌角。）", "p13"),
                Line("p13", "孙玉梅", "你现在的问题不是不会，是“不放心”。每道题做完要回头看三遍。", "p14"),
                Line("p14", "林晓", "……", "p15"),
                Line("p15", "孙玉梅", "高考没有三遍。只有一遍。", "p16"),
                Line("p16", "", "（她说完，把答题卡抱起来，走了。走到门口又停下。）", "p17"),
                Line("p17", "孙玉梅", "林晓。", "p18"),
                Line("p18", "林晓", "嗯。", "p19"),
                Line("p19", "孙玉梅", "你是我这届最稳的一个。稳是好事。别让它变成慢。"),
            };
        }

        // ── 第十九天清晨 · 高考第一天（v0.2）：警戒线外，只看人不看题 ──
        private static List<DialogueLineData> GaokaoDay1Lines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（六月七日，早上七点。校门口拉起了警戒线。）", "p2"),
                Line("p2", "", "（老陈站在线外面，挨个看准考证。）", "p3"),
                Line("p3", "老陈", "准考证！都拿出来！别到门口再翻！", "p4"),
                Line("p4", "", "（孙玉梅穿了一件红色的短袖，站在门内侧，跟每个学生击掌。）", "p5"),
                Line("p5", "孙玉梅", "稳住。会的都写上。", "p6"),
                Line("p6", "", "（周晚击掌的时候手是凉的。）", "p7"),
                Line("p7", "周晚", "我腿软。", "p8"),
                Line("p8", "林晓", "我也是。", "p9"),
                Line("p9", "", "（周晚愣了一下，笑了。）", "p10"),
                Line("p10", "周晚", "你也会腿软？", "p11"),
                Line("p11", "林晓", "嗯。", "p12"),
                Line("p12", "", "（赵蕾从后面过来，右腿还是有点拖，但走得很稳。）", "p13"),
                Line("p13", "赵蕾", "走了。别迟到。", "p14"),
                Line("p14", "", "（李笑最后到，手里攥着准考证，指节发白。）"),
            };
        }

        // ── 第二十天下午 · 高考第二天（v0.2）：考完了，现在可以疼了 ──
        private static List<DialogueLineData> GaokaoDay2Lines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（最后一门外语。考完的人陆续出来，脸上都差不多。）", "p2"),
                Line("p2", "", "（林晓出来的时候，周晚已经蹲在树荫下，抱着膝盖。）", "p3"),
                Line("p3", "周晚", "考完了。", "p4"),
                Line("p4", "林晓", "嗯。考完了。", "p5"),
                Line("p5", "", "（两个人坐了一会儿，谁也没说话。）", "p6"),
                Line("p6", "周晚", "我刚才在考场里想，要是考不上怎么办。", "p7"),
                Line("p7", "林晓", "……", "p8"),
                Line("p8", "周晚", "然后我想，考不上就考不上吧。我姐也没考上。", "p9"),
                Line("p9", "", "（她说完，把头靠在膝盖上。）", "p10"),
                Line("p10", "", "（赵蕾出来得晚。她走路的时候，右腿明显拖着。）", "p11"),
                Line("p11", "林晓", "你腿……", "p12"),
                Line("p12", "赵蕾", "考完了。现在可以疼了。", "p13"),
                Line("p13", "", "（她说完，坐在台阶上，没再起来。）", "p14"),
                Line("p14", "", "（李笑最后一个出来，手里拿着一张草稿纸，叠得整整齐齐。）", "p15"),
                Line("p15", "周晚", "你留那个干什么？", "p16"),
                Line("p16", "李笑", "……纪念。"),
            };
        }

        // ── 第二十一天上午 · 离校（v0.2）：404 门开着，窗台上放着那台旧诺基亚 ──
        private static List<DialogueLineData> LastDayLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（六月九日，回校领答案、估分、填志愿草表。）", "p2"),
                Line("p2", "", "（教务处门口排着队。每个人领到一本答案册和一张草表。）", "p3"),
                Line("p3", "", "（孙玉梅在门口支了张桌子，挨个看草表。）", "p4"),
                Line("p4", "孙玉梅", "第一志愿想好了？", "p5"),
                Line("p5", "林晓", "省城师范。", "p6"),
                Line("p6", "", "（孙玉梅点头。）", "p7"),
                Line("p7", "孙玉梅", "分够了就稳。分不够，第二志愿填个保底的。", "p8"),
                Line("p8", "林晓", "嗯。", "p9"),
                Line("p9", "", "（周晚的草表上，第一志愿写着“省城师范”，跟林晓一样。）", "p10"),
                Line("p10", "林晓", "你也填这个？", "p11"),
                Line("p11", "周晚", "嗯。我姐说，当老师好。", "p12"),
                Line("p12", "", "（李笑的草表上，第一志愿是“省城美术”。）", "p13"),
                Line("p13", "", "（赵蕾看了一眼。）", "p14"),
                Line("p14", "赵蕾", "你文化分够吗？", "p15"),
                Line("p15", "李笑", "不知道。先填。", "p16"),
                Line("p16", "", "（赵蕾自己的草表，第一志愿是“省体院”。）", "p17"),
                Line("p17", "周晚", "你腿这样，还考？", "p18"),
                Line("p18", "赵蕾", "考。考完再说。", "p19"),
                Line("p19", "", "（填完表，四个人往宿舍走。走到楼下，林晓停住了。）", "p20"),
                Line("p20", "林晓", "我上去一趟。", "p21"),
                Line("p21", "周晚", "拿什么？我帮你。", "p22"),
                Line("p22", "林晓", "不用。我自己去。", "p23"),
                Line("p23", "", "（她一个人上了楼。三楼，四楼。走廊尽头那扇门。）", "p24"),
                Line("p24", "", "（404 的门开着。门缝下的毛巾不见了，门里是空的——床板、桌子、一只掉了漆的暖水瓶，都没有了。）", "p25"),
                Line("p25", "", "（只有窗台上放着一个东西。是一台旧诺基亚，直板，外壳磨得发亮。）", "p26"),
                Line("p26", "", "（林晓站在门口，没有进去。）", "p27"),
                Line("p27", "", "（走廊尽头，广播室的喇叭响了一下。）"),
            };
        }

        // ── 第十七天下午 · 毕业照（v0.2）：赵蕾站最后一排最右边，李笑换了新书包带 ──
        private static List<DialogueLineData> GraduationPhotoLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（照相师傅把三脚架架在看台前面，一块红布挂在后面。）", "p2"),
                Line("p2", "", "（全班排成三排。孙玉梅坐第一排中间，膝盖上放着一张名单。）", "p3"),
                Line("p3", "照相师傅", "高的站后头！矮的站前头！中间那个，别挡着老师！", "p4"),
                Line("p4", "", "（赵蕾站在最后一排最右边。她站得很直，右腿微微分开。）", "p5"),
                Line("p5", "周晚", "你往中间站点。", "p6"),
                Line("p6", "赵蕾", "不用。这儿挺好。", "p7"),
                Line("p7", "", "（李笑站在第二排边上，头发梳得很整齐，书包带子换过了，是新的。）", "p8"),
                Line("p8", "照相师傅", "看镜头——笑一笑——一、二、三。", "p9"),
                Line("p9", "", "（快门响了一声。）", "p10"),
                Line("p10", "", "（解散的时候，周晚拉住林晓。）", "p11"),
                Line("p11", "周晚", "你说，十年以后我们会在哪儿？", "p12"),
                Line("p12", "林晓", "不知道。", "p13"),
                Line("p13", "周晚", "我姐说，她十年以后要开个店。", "p14"),
                Line("p14", "林晓", "……卖什么？", "p15"),
                Line("p15", "周晚", "不知道。她就那么一说。", "p16"),
                Line("p16", "", "（她笑了一下，跑开了。）"),
            };
        }

        // ── 第十一天夜 · 停电（v0.2）：广播室的电流声，像有人在里面呼吸 ──
        private static List<DialogueLineData> BlackoutLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（晚自习第二节课，灯忽然全灭了。）", "p2"),
                Line("p2", "", "（教室里先是安静，然后炸开。）", "p3"),
                Line("p3", "某男生", "停电了！", "p4"),
                Line("p4", "某女生", "别吵！老师还在呢！", "p5"),
                Line("p5", "", "（孙玉梅的声音从讲台那边传过来，很稳。）", "p6"),
                Line("p6", "孙玉梅", "都坐着。别动。班长去门口看看。", "p7"),
                Line("p7", "", "（陈晨摸黑往门口走，撞了一下桌子。）", "p8"),
                Line("p8", "", "（窗外，教学楼的灯也灭了。只有操场那边还有一点光——广播室的窗户亮着。）", "p9"),
                Line("p9", "", "（黑暗里，有人小声说话。）", "p10"),
                Line("p10", "周晚", "你听。", "p11"),
                Line("p11", "林晓", "听什么？", "p12"),
                Line("p12", "周晚", "喇叭。", "p13"),
                Line("p13", "", "（林晓侧耳听。很远的地方，广播室的喇叭里有极轻的电流声，一下，一下，像有人在里面呼吸。）", "p14"),
                Line("p14", "林晓", "……是电流。", "p15"),
                Line("p15", "周晚", "嗯。是电流。", "p16"),
                Line("p16", "", "（她说完，两个人都没再说话。）", "p17"),
                Line("p17", "", "（十分钟后，灯亮了。广播室的窗也黑了。）", "p18"),
                Line("p18", "孙玉梅", "好了。继续。"),
            };
        }

        // ── 第十二天上午 · 一模（v0.2）：这次写满了，最后一问空着 ──
        private static List<DialogueLineData> FirstMockLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（一模的卷子比期中难。）", "p2"),
                Line("p2", "", "（数学卷发下来，林晓先翻到最后一道。她看了一会儿，拿起笔，写了“解”。）", "p3"),
                Line("p3", "", "（然后她没停，一行一行往下写。写到第三步，卡住了。）", "p4"),
                Line("p4", "", "（她抬头看了一眼钟。还有四十分钟。）", "p5"),
                Line("p5", "", "（她低下头，把第三步划掉，重写。）", "p6"),
                Line("p6", "", "（收卷的时候，她最后一道写满了，但最后一问空着。）"),
            };
        }

        // ── 第十三天下午 · 出分（v0.2）：孙玉梅点破“时间怎么用” ──
        private static List<DialogueLineData> MockScoreLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（孙玉梅把卷子摊在桌上，用手指点着最后一道题。）", "p2"),
                Line("p2", "孙玉梅", "这一步，你为什么这么写？", "p3"),
                Line("p3", "林晓", "……时间不够。", "p4"),
                Line("p4", "", "（孙玉梅抬头看她。）", "p5"),
                Line("p5", "孙玉梅", "不是时间不够。是你前面那道选择题，算了十二分钟。", "p6"),
                Line("p6", "", "（林晓没说话。）", "p7"),
                Line("p7", "孙玉梅", "你会的题，你反复检查。不会的题，你看一眼就放。", "p8"),
                Line("p8", "", "（她把卷子翻过来。）", "p9"),
                Line("p9", "孙玉梅", "这次你最后一道写满了。为什么？", "p10"),
                Line("p10", "林晓", "……您说，不许空。", "p11"),
                Line("p11", "", "（孙玉梅停了一下，笑了一下，很轻。）", "p12"),
                Line("p12", "孙玉梅", "我说过这话？", "p13"),
                Line("p13", "林晓", "说过。", "p14"),
                Line("p14", "孙玉梅", "那我再说一遍。空着是零分，写满了，可能三分。", "p15"),
                Line("p15", "", "（她把卷子推回去。）", "p16"),
                Line("p16", "孙玉梅", "你差的不是脑子，是时间怎么用。这个问题，没人能替你解决。"),
            };
        }

        // ── 第十四天下午 · 膝盖（v0.2）：赵蕾的伤从上学期拖到现在 ──
        private static List<DialogueLineData> KneeLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（体育课，女生在跑八百米。赵蕾没跑，坐在看台上。）", "p2"),
                Line("p2", "", "（林晓跑完，撑着膝盖喘气，抬头看见赵蕾在揉右膝。）", "p3"),
                Line("p3", "林晓", "你真没事？", "p4"),
                Line("p4", "赵蕾", "真没事。", "p5"),
                Line("p5", "", "（她把裤腿放下来。林晓看见她膝盖上贴着一块膏药，边缘已经卷了。）", "p6"),
                Line("p6", "林晓", "多久了？", "p7"),
                Line("p7", "", "（赵蕾停了一下。）", "p8"),
                Line("p8", "赵蕾", "上学期。", "p9"),
                Line("p9", "林晓", "……那你还跑？", "p10"),
                Line("p10", "赵蕾", "不跑，怎么考。", "p11"),
                Line("p11", "", "（她说完，站起来，走了两步，又坐下。）", "p12"),
                Line("p12", "赵蕾", "别跟她们说。", "p13"),
                Line("p13", "林晓", "……", "p14"),
                Line("p14", "赵蕾", "尤其别跟周晚说。她嘴快。", "p15"),
                Line("p15", "", "（林晓点头。远处体育老师在吹哨子。）"),
            };
        }

        // ── 第十五天下午 · 家长会（v0.2）：母亲没来，老陈给了一个红薯 ──
        private static List<DialogueLineData> ParentMeetingLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（家长会两点开始。一点半，校门口就站满了人。）", "p2"),
                Line("p2", "", "（林晓站在传达室旁边，看着一个个家长往里走。）", "p3"),
                Line("p3", "", "（老陈搬了张凳子出来，放在她旁边。）", "p4"),
                Line("p4", "老陈", "坐着等。", "p5"),
                Line("p5", "林晓", "不用。", "p6"),
                Line("p6", "老陈", "坐着。站着累。", "p7"),
                Line("p7", "", "（她坐下了。）", "p8"),
                Line("p8", "", "（两点。两点半。三点。）", "p9"),
                Line("p9", "", "（家长会散了。人一批一批地出来。周晚的妈来了，赵蕾的爸来了；李笑的父亲没来，来的是她哥——从东莞回来的，穿着一件不合身的西装。）", "p10"),
                Line("p10", "", "（林晓一直坐到四点。）", "p11"),
                Line("p11", "", "（老陈从窗口探出头。）", "p12"),
                Line("p12", "老陈", "你妈……是不是不来了？", "p13"),
                Line("p13", "林晓", "嗯。家里忙。", "p14"),
                Line("p14", "", "（老陈停了一下。）", "p15"),
                Line("p15", "老陈", "打电话了？", "p16"),
                Line("p16", "林晓", "打了。昨天。", "p17"),
                Line("p17", "老陈", "那就行。来了也就是听老师念一遍分。", "p18"),
                Line("p18", "", "（他缩回去，过了一会儿又探出来，手里拿着一个烤红薯。）", "p19"),
                Line("p19", "老陈", "给。刚出炉的。", "p20"),
                Line("p20", "林晓", "我有钱。", "p21"),
                Line("p21", "老陈", "不要钱。我孙子拿来的，吃不完。", "p22"),
                Line("p22", "", "（林晓接过来。红薯很烫，她两只手倒着拿。）", "p23"),
                Line("p23", "", "（天开始暗了。操场上有人在收旗。）"),
            };
        }

        // ── 第十天清晨 · 开学（v0.2）：倒计时牌 120 天，赵蕾的右腿开始拖 ──
        private static List<DialogueLineData> TermStartLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（门厅里立着一块木牌，红纸黑字：距高考还有 120 天。）", "p2"),
                Line("p2", "", "（牌子是新的，木框上还有没擦干净的胶。）", "p3"),
                Line("p3", "", "（林晓站在牌子前面看。周晚从后面撞了她一下。）", "p4"),
                Line("p4", "周晚", "看什么呢，走了。", "p5"),
                Line("p5", "林晓", "120 天。", "p6"),
                Line("p6", "", "（周晚也看了一眼。）", "p7"),
                Line("p7", "周晚", "哦。我姐说，她那年是 98 天的时候开始慌的。", "p8"),
                Line("p8", "林晓", "那你呢？", "p9"),
                Line("p9", "周晚", "我现在就慌。", "p10"),
                Line("p10", "", "（她说完自己笑了，笑得有点干。）", "p11"),
                Line("p11", "", "（赵蕾从旁边过去，手里拎着一个暖水瓶。她走路的时候右腿有点拖。）", "p12"),
                Line("p12", "林晓", "赵蕾，你腿怎么了？", "p13"),
                Line("p13", "赵蕾", "没事。昨天搬东西扭了一下。", "p14"),
                Line("p14", "", "（她没停，直接上了楼。）", "p15"),
                Line("p15", "周晚", "她这个“没事”，跟你那个“没事”一模一样。", "p16"),
                Line("p16", "", "（林晓没接话。）", "p17"),
                Line("p17", "", "（李笑最后进来，书包带子断了一边，用一根红绳系着。）"),
            };
        }

        // ── 第二天下午 · 领被褥（v0.2）：四个人第一次一起干活，李笑第一次开口 ──
        // 只有这一场让李笑主动说完整句子；之后她照旧短句，别把人物写软。
        private static List<DialogueLineData> IssueSuppliesLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（宿舍楼前摆着几张长桌，桌上堆着被褥、床单、枕头，用麻绳捆着。）", "s2"),
                Line("s2", "后勤老师", "203，周晚。", "s3"),
                Line("s3", "周晚", "这儿。", "s4"),
                Line("s4", "后勤老师", "一套。签字。", "s5"),
                Line("s5", "", "（周晚签完，抱起那捆东西，往林晓怀里塞了一半。）", "s6"),
                Line("s6", "周晚", "帮我拿点，太重了。", "s7"),
                Line("s7", "林晓", "这被子上有股味儿。", "s8"),
                Line("s8", "", "（周晚低头闻了闻被子。）", "s9"),
                Line("s9", "周晚", "太阳味。晒过的。", "s10"),
                Line("s10", "", "（赵蕾已经领完，一手拎着两捆，站着等她们。）", "s11"),
                Line("s11", "赵蕾", "李笑呢？", "s12"),
                Line("s12", "周晚", "她说她自己去领。", "s13"),
                Line("s13", "", "（赵蕾皱了皱眉。）", "s14"),
                Line("s14", "赵蕾", "她一个人拿得动？", "s15"),
                Line("s15", "周晚", "她……应该行吧。", "s16"),
                Line("s16", "", "（赵蕾没说话，把手里的东西往地上一放，往队伍那头走。）", "s17"),
                Line("s17", "", "（过了一会儿，她回来了，身后跟着李笑。李笑怀里抱着一捆被褥，脸憋得有点红。）", "s18"),
                Line("s18", "", "（赵蕾伸手把李笑那捆接过去，夹在腋下。）", "s19"),
                Line("s19", "赵蕾", "走。", "s20"),
                Line("s20", "李笑", "我自己能……", "s21"),
                Line("s21", "赵蕾", "能什么。走。", "s22"),
                Line("s22", "", "（李笑看了她一眼，没再说话，跟在后面。）", "s23"),
                Line("s23", "", "（二楼拐角，周晚在后面喘。）", "s24"),
                Line("s24", "周晚", "林晓，你等等我……我这人，一爬楼就说不出话……", "s25"),
                Line("s25", "", "（203。四床被子摊在床板上，晒过的味道散开来。）", "s26"),
                Line("s26", "", "（李笑蹲在自己床边，把被套的四个角一个一个系好，系得很慢，很仔细。）", "s27"),
                Line("s27", "", "（周晚躺下，把被子盖到下巴。）", "s28"),
                Line("s28", "周晚", "我不铺了。晚上直接盖。", "s29"),
                Line("s29", "赵蕾", "不行。潮。晚上凉。", "s30"),
                Line("s30", "", "（周晚哀嚎一声，爬起来。）", "s31"),
                Line("s31", "", "（林晓把被套抖开。棉花是旧的，有几处结了块。她用手一块一块地捏开。）", "s32"),
                Line("s32", "李笑", "你那样捏不匀。", "s33"),
                Line("s33", "林晓", "啊？", "s34"),
                Line("s34", "", "（李笑走过来，伸出手。）", "s35"),
                Line("s35", "李笑", "给我。", "s36"),
                Line("s36", "", "（她把被套翻过来，抓住两个角，用力一抖。棉花散开了。）", "s37"),
                Line("s37", "李笑", "得这么抖。你抓那两个角。", "s38"),
                Line("s38", "", "（两个人一人抓两个角，把被子抻平。李笑低着头，动作很利索。）", "s39"),
                Line("s39", "李笑", "行了。", "s40"),
                Line("s40", "林晓", "谢谢。", "s41"),
                Line("s41", "", "（李笑点了一下头，回自己床边。）", "s42"),
                Line("s42", "", "（周晚在旁边看着，凑近林晓。）", "s43"),
                Line("s43", "周晚", "她就这样。人挺好，就是话少。", "s44"),
                Line("s44", "", "（窗外的太阳斜下来，把四床被子照得发白。）"),
            };
        }

        // ── 第一天 · 班主任点名（v0.2）：先说"这学期有五次大考"，再把规则一次讲清 ──
        // 只在前三天走这段（DialogueSystem 的选择器特判），之后回落到排名/值日表默认线。
        private static List<DialogueLineData> HomeroomFirstLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "班主任", "都坐好。我姓孙，孙玉梅。这学期我教你们语文，也是班主任。", "h2"),
                Line("h2", "班主任", "点个名。点到谁，站起来，说一句「到」，让我看看人。", "h3"),
                Line("h3", "", "（她翻开铁皮点名册，一个一个点。教室里只有应到声和翻页声。）", "h4"),
                Line("h4", "班主任", "周晚。", "h5"),
                Line("h5", "周晚", "到。", "h6"),
                Line("h6", "班主任", "名单上第一名。别坐门口了，往后挪两排，靠墙那个位置。", "h7"),
                Line("h7", "周晚", "……哦。", "h8"),
                Line("h8", "", "（她收拾东西往后走。经过你旁边时小声说了句「换地方了」，还笑了一下。）", "h9"),
                Line("h9", "班主任", "李笑。", "h10"),
                Line("h10", "李笑", "到。", "h11"),
                Line("h11", "班主任", "嗯。", "h12"),
                Line("h12", "班主任", "林晓。", "h13"),
                Line("h13", "林晓", "到。", "h14"),
                Line("h14", "班主任", "乡下来的？", "h15"),
                Line("h15", "林晓", "……是。", "h16"),
                Line("h16", "班主任", "住校？", "h17"),
                Line("h17", "林晓", "住。", "h18"),
                Line("h18", "班主任", "坐下。", "h19"),
                Line("h19", "", "（她合上点名册。）", "h20"),
                Line("h20", "班主任",
                    "说三件事。第一，这学期五次大考：今天下午摸底，九月末期中，十一月期末，明年三月一模，六月高考。", "h21"),
                Line("h21", "", "（教室里有人吸了口气。）", "h22"),
                Line("h22", "班主任", "第二，晚自习到十点半，十一点半熄灯。谁受不了，现在就可以说。", "h23"),
                Line("h23", "", "（没有人说话。）", "h24"),
                Line("h24", "班主任", "第三，我办公室在二号楼一层最东头。门开着，随时可以进；门关着，就在门口等。", "h25"),
                Line("h25", "班主任", "我知道你们有些人怕我。不用怕。我不吃人。", "h26"),
                Line("h26", "", "（有人笑了一声，很快收住。）", "h27"),
                Line("h27", "班主任", "下午摸底，考语文和数学。考场就在本班。书都收起来。", "h28"),
                Line("h28", "", "（她说完就走了。粉笔灰在窗口的光里飘。）"),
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
                case "dlg_prologue": return PrologueLines();
                case "dlg_homeroom_first": return HomeroomFirstLines();
                case "dlg_issue_supplies": return IssueSuppliesLines();
                case "dlg_phone_home": return PhoneHomeLines();
                case "dlg_midterm_day": return MidtermDayLines();
                case "dlg_score_board": return ScoreBoardLines();
                case "dlg_term_end_night": return TermEndNightLines();
                case "dlg_winter_leave": return WinterLeaveLines();
                case "dlg_winter_return": return WinterReturnLines();
                case "dlg_term_start": return TermStartLines();
                case "dlg_blackout": return BlackoutLines();
                case "dlg_first_mock": return FirstMockLines();
                case "dlg_mock_score": return MockScoreLines();
                case "dlg_knee": return KneeLines();
                case "dlg_parent_meeting": return ParentMeetingLines();
                case "dlg_graduation_photo": return GraduationPhotoLines();
                case "dlg_second_mock": return SecondMockLines();
                case "dlg_gaokao_day1": return GaokaoDay1Lines();
                case "dlg_gaokao_day2": return GaokaoDay2Lines();
                case "dlg_last_day": return LastDayLines();
                default: return new List<DialogueLineData>();
            }
        }

        // ── 序章（v0.2，2026-12-15）：校门 → 教务处 → 203 → 第一夜 ──
        // 写法：旁白句 speaker 留空，动作不解释情绪；恐怖只给"听见一下"，不解释 404。
        // 这是"可玩版"（54 行），完整文学稿见聊天目录《序章与第一章文案 v0.1》。
        private static List<DialogueLineData> PrologueLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "", "（蝉声。一辆中巴刹住，气刹放气的声音很长。）", "p2"),
                Line("p2", "", $"（校门口。铁门漆成绿色，门柱上挂着白底黑字的牌子：{GameConstants.SchoolName}。）", "p3"),
                Line("p3", "", "（林晓提着一只红白蓝编织袋，袋口用尼龙绳扎了两道。）", "p4"),
                Line("p4", "林晓", "……到了。", "p5"),
                Line("p5", "", "（门卫室里，一个五十来岁的男人正把搪瓷缸里的茶叶沫子往嘴里倒。）", "p6"),
                Line("p6", "老陈", "新生？报到去教务处，进门左手第二栋楼，二楼。", "p7"),
                Line("p7", "林晓", "谢谢师傅。", "p8"),
                Line("p8", "老陈", "别叫师傅，叫老陈。以后你天天从这儿过。", "p9"),
                Line("p9", "林晓", "……老陈。这儿，能出去吗？", "p10"),
                Line("p10", "老陈", "能。晚自习下了能。白天不行。", "p11"),
                Line("p11", "", "（铁门被风推了一下，哐当一声。她没回头。）", "p12"),
                Line("p12", "", "（教务处门口贴着红纸：高三年级分班名单。人很多，家长比学生多。）", "p13"),
                Line("p13", "", "（她的手指在名单上往下滑，停住：高三（二）班 林晓。）", "p14"),
                Line("p14", "林晓", "……高三（二）班。", "p15"),
                Line("p15", "", "（名单最上面一行：周晚。名字后面用铅笔写了个小小的「1」。）", "p16"),
                Line("p16", "林晓", "第一名。", "p17"),
                Line("p17", "", "（教务处。戴眼镜的女老师正在给一沓表格盖章。）", "p18"),
                Line("p18", "教务老师", "叫什么？", "p19"),
                Line("p19", "林晓", "林晓。", "p20"),
                Line("p20", "教务老师", "学费交了？", "p21"),
                Line("p21", "林晓", "交了。在乡里交的。", "p22"),
                Line("p22", "", "（她从编织袋最底下摸出一个手绢包，打了三个结。一个一个解开。）", "p23"),
                Line("p23", "", "（十块的、五块的，最上面一张是五十。她数了两遍。）", "p24"),
                Line("p24", "林晓", "……一百八。", "p25"),
                Line("p25", "教务老师", "宿舍 203。钥匙押金十块，退宿的时候退。", "p26"),
                Line("p26", "教务老师", "203 是六人间，现在住四个人。你们班三个，还有一个复读的。", "p27"),
                Line("p27", "林晓", "复读的……也住我们屋？", "p28"),
                Line("p28", "教务老师", "住。她比你们大一岁，人稳。有事问她。", "p29"),
                Line("p29", "教务老师", "熄灯十一点半。不许点蜡烛，不许用热得快。", "p30"),
                Line("p30", "", "（203 在三楼东头。门虚掩着，里面有说话声。）", "p31"),
                Line("p31", "周晚", "……我说了不是那个意思。她要是来了，你别一上来就问人家考多少分。", "p32"),
                Line("p32", "赵蕾", "我问了吗？", "p33"),
                Line("p33", "周晚", "你上回就问的我。", "p34"),
                Line("p34", "", "（林晓抬手，敲了两下。里面静了一秒。）", "p35"),
                Line("p35", "周晚", "进！", "p36"),
                Line("p36", "周晚", "你就是林晓吧？我叫周晚，晚上的晚。我睡你上铺。", "p37"),
                Line("p37", "周晚", "你睡下铺行不行？我睡觉不老实，怕掉下来砸着你。", "p38"),
                Line("p38", "林晓", "行。", "p39"),
                Line("p39", "赵蕾", "赵蕾。花蕾的蕾。我是宿舍长，打水、值日、查寝，有事找我。", "p40"),
                Line("p40", "赵蕾", "靠窗那个是李笑，她去食堂了。", "p41"),
                Line("p41", "周晚", "（压低声音）李笑是咱们班第一。", "p42"),
                Line("p42", "林晓", "名单上第一名不是……", "p43"),
                Line("p43", "周晚", "哦，那个是我。（笑）我是倒数第五。我俩名字挨着，好多人搞混。", "p44"),
                Line("p44", "", "（天黑。李笑回来了，手里拎着一个搪瓷缸。）", "p45"),
                Line("p45", "李笑", "李笑。", "p46"),
                Line("p46", "林晓", "林晓。", "p47"),
                Line("p47", "", "（她坐下，翻开书，就没再抬头。）", "p48"),
                Line("p48", "", "（十一点半，灯灭了。走廊的声控灯亮了一盏，光从门缝里挤进来。）", "p49"),
                Line("p49", "", "（林晓睁着眼。上铺的床板偶尔响一下。隔壁床传来很轻的翻书声。）", "p50"),
                Line("p50", "", "（走廊尽头，有一个声音。很轻的，缓慢的脚步声。一下，一下。走到某处，停了。）", "p51"),
                Line("p51", "周晚", "（从上铺探出头，小声）别看了，那是 404 那边。", "p52"),
                Line("p52", "林晓", "404？", "p53"),
                Line("p53", "周晚", "走廊最里头那间。锁着的。反正没人住。睡吧。", "p54"),
                Line("p54", "", "（她把被子往上拉了拉，闭上眼睛。）"),
            };
        }

        // 周晚（上铺·失眠话痨）。转写基线见类注释；start 行只带原 3 个普通选项，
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
                Line("start", "周晚",
                    "昨晚熄灯以后，走廊里那串脚步声，你也听见了吧？",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("追问：什么样的脚步声？", "press", trustDelta: 2),
                        Choice("敷衍：你幻听了吧。", "brush", trustDelta: -2),
                        Choice("转移话题：食堂今天有红烧肉。", "food")
                    }),
                Line("press", "周晚",
                    "那脚步拖得很慢，在404门口停下。我室友以前说，那间屋不住学生。", "press2"),
                Line("press2", "周晚", "不是只有一晚。我搬来第一周就开始数了，一礼拜顶多三回，都在两点往后。", "press3"),
                Line("press3", "周晚", "有一回我掀帘子瞅了一眼。走廊空的，尽头那门关着。声音不是从尽头来的，是从上头来的。", "press4"),
                Line("press4", "周晚", "前楼的王师傅说，这楼老了，房梁干了就弹，弹得跟脚步似的，咯噔，咯噔。木头的事，不怪楼。", "press5"),
                Line("press5", "周晚", "我知道是房梁。可天一黑，人就忍不住数。数着数着，房梁也像我听见的那样。", "press6"),
                Line("press6", "周晚", "你别笑。你明儿帮我把水打了，我这心一半是热的，一半就不管那点动静了。", "end"),
                Line("brush", "周晚", "……也是。可能是我最近没睡好。", "brush2"),
                Line("brush2", "周晚", "我也盼着是幻听。熄了灯数自己的呼吸，吸三个数呼三个数，体育生教的。我数到三千还没困。", "brush3"),
                Line("brush3", "周晚", "数羊我也试过。羊先睡着了，我还醒着——真的，数到二百只，那羊在我脑子里趴下了。", "brush4"),
                Line("brush4", "周晚", "跟你说个偏方：舌尖顶着上腭，嘴闭严，光用鼻子出气，顶个三五十下。邪乎是邪乎，管用。", "brush5"),
                Line("brush5", "周晚", "你别不当真。管用的话明儿我告诉李笑去——她比我还睡不成，硬撑。", "end"),
                Line("food", "周晚", "就知道吃。她笑骂了一句，翻了个身。", "food2"),
                Line("food2", "周晚", "红烧肉得赶第四节课下课就冲，晚一步，前头排的全是饿了一礼拜的。", "food3"),
                Line("food3", "周晚", "今儿座位我给你占下了，靠窗。占座条插桌缝里，谁都不好揭。", "food4"),
                Line("food4", "周晚", "李笑打菜只肯半份素的。你说给她加肉她跟你急——她钱比咱们紧，她自己不说。", "food5"),
                Line("food5", "周晚", "上回我拿过她的钱替她打饭，她推了三回才接。接的时候笑了一下，那笑跟偷来的似的。", "food6"),
                Line("food6", "周晚", "食堂大姐认得我。我说半勺汤，她把锅一斜，多的那半勺算白送。", "food7"),
                Line("food7", "周晚", "你也别学我磨蹭。赵蕾说李笑洗漱最短，毛巾打湿擦把脸就回床。我这是唠，她那是躲。", "food8"),
                Line("food8", "周晚", "想起来我家腌白菜拌饭了。县里买的那米面炒不开，就着咸菜才吃出点饭样。", "food9"),
                Line("food9", "周晚", "行了行了，说得我自己都馋。睡。明儿红烧肉出盆，我替你占着那份。", "end"),
                Line("end", "", "她不说话了。上铺的床板轻轻响了一下。"),
                Line("errand_take", "周晚",
                    "她揉了揉眼睛：「行，那我等着。过了早饭点我可不吃了。」\n" +
                    "（跑腿：早餐时段内去食堂窗口取一份早餐，再回来交给她。过期作废）"),
                Line("errand_done", "周晚",
                    "她把餐盘接过去，先喝了口粥，含混地说了句谢了，下回帮你占座。"),
                Line("meal_take", "周晚",
                    "她点点头：「中午我走不开，麻烦你了。过了饭点我可不收。」\n" +
                    "（跑腿：午餐时段内去食堂便当柜取一份便当，再回来交给她。过期作废）"),
                Line("meal_done", "周晚",
                    "她接过保温桶，揭开盖看了一眼：「还是热的。谢了。」"),
                Line("seat_take", "周晚",
                    "她拍拍你肩：「下午自习室没位子，午休帮我把占座条带回来。」\n" +
                    "（跑腿：午休时段去教学楼步道取一张占座条，再回来交给她。过期作废）"),
                Line("seat_done", "周晚",
                    "她把占座条压在桌角，冲你比了个「没问题」的手势。"),
                Line("hw_take", "周晚",
                    "她递来一支笔：「晚自习前把作业补了，自由活动时段去取纸。」\n" +
                    "（跑腿：自由活动时段去教学楼取一叠作业纸，再回来交给她。过期作废）"),
                Line("hw_done", "周晚",
                    "她翻了翻你补的作业，挑眉：「字比我的还工整。」")
            };
        }


        // ── P7 批 3a（2026-11-17）：日常钩子段与深交段初稿（候用户审改，P8-7 流程）。
        // 每段 3~5 句；结算增量登记在 RelationshipSystem.HookRewards（Trust/Confidence/
        // Suspicion），一次性发放（IsHookDone 防刷）。人设对齐 GDD §6.5。

        /// <summary>周晚·日常钩子：睡前占水房龙头（帮打水的具体化）。</summary>
        private static List<DialogueLineData> RoommateAHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "周晚",
                    "哎，来得正好。水房晚自习人挤，龙头就那么几个，我去晚了就得等。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("行，我先去给你占着。", "took", trustDelta: 3),
                        Choice("你自己不也起得晚？", "tease", trustDelta: -2)
                    }),
                Line("took", "周晚",
                    "够意思！左边第二个龙头，水流最冲。占到了喊我一声就行。", "took2"),
                Line("took2", "周晚",
                    "跟你住一层，省了半条命——不然我今晚又得数着龙头睡。", "end"),
                Line("tease", "周晚",
                    "我那是……收尾工作做得细。行吧行吧，我自己抢去。", "end"),
                Line("end", "", "她抓起洗漱袋晃出门，走廊里哼起了不成调的歌。"),
            };
        }

        /// <summary>周晚·深交段（信任≥51）：失眠的根子是想家。</summary>
        private static List<DialogueLineData> RoommateADeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "周晚",
                    "跟你说个真事，你别往外传。那脚步声，我其实早就知道是什么了。", "s2"),
                Line("s2", "周晚",
                    "上个月我妈来电话，说她夜里也睡不着，起来在院里走。一步，一步。我在电话这头听着，就听懂了。", "s3"),
                Line("s3", "周晚",
                    "哪是什么房梁。是想家的人，走到了对方梦里。", "s4"),
                Line("s4", "周晚",
                    "这话说出去太矫情了，你就当我是梦话。", "end"),
                Line("end", "", "她翻身面墙，被子拉过了头顶。"),
            };
        }

        /// <summary>李笑·日常钩子：午餐捎份素菜（她省钱，不肯明说）。</summary>
        private static List<DialogueLineData> RoommateBHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "李笑",
                    "（她正把零钱数了一遍，又折起来塞进笔袋。）……你中午去食堂？",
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
                    "（她愣了一下）我……先不去了。你先去吧。", "end"),
                Line("end", "", "她把笔袋又按了按，低头继续刷题。"),
            };
        }

        /// <summary>李笑·深交段（信任≥51）：钱紧的底细是家信与学费。</summary>
        private static List<DialogueLineData> RoommateBDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "李笑",
                    "那天你看见了吧，我对着成绩单发呆。……嗯，被你看见了。", "s2"),
                Line("s2", "李笑",
                    "我妈在家信里说，今年收成还行。她总说还行。", "s3"),
                Line("s3", "李笑",
                    "我算过，到高考还有两年，学费加生活费，省着点够。就是钱得一块一块数着花。", "s4"),
                Line("s4", "李笑",
                    "你别跟周晚说。她嘴快。……不过你人稳，我知道。", "end"),
                Line("end", "", "她难得笑了一下，又把台灯拧暗了一格。"),
            };
        }

        /// <summary>赵蕾·日常钩子：明早拉你晨跑（活动钩子）。</summary>
        private static List<DialogueLineData> RoommateCHookLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵蕾",
                    "明儿早操提前十分钟起。我带你在操场外围先跑两圈，再把方阵站了。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("行，叫我。", "ok", trustDelta: 3),
                        Choice("两圈？我腿得废。", "worry")
                    }),
                Line("ok", "赵蕾",
                    "痛快！跑完你会谢我——脑子里那点乱七八糟的，跑起来全颠出去。", "ok2"),
                Line("ok2", "赵蕾",
                    "宿舍长权威就在这儿：六点整，门口集合，迟到一分钟，俯卧撑十个。", "end"),
                Line("worry", "赵蕾",
                    "废什么废，第一天半圈也行。人得动，动了心眼才活。", "end"),
                Line("end", "", "她把秒表在腕上绕了两圈，摆出一副裁判的架势。"),
            };
        }

        /// <summary>赵蕾·深交段（信任≥51）：查寝掩护的背后是护着这个寝室。</summary>
        private static List<DialogueLineData> RoommateCDeepLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵蕾",
                    "查寝那晚我拉窗帘，你以为是我手滑。", "s2"),
                Line("s2", "赵蕾",
                    "不是。周晚那阵子失眠，躺下俩钟头睡不着。灯一亮，宿管进来，她那点觉就更没了。", "s3"),
                Line("s3", "赵蕾",
                    "宿舍长嘛，账都在我心里记着：谁的觉浅、谁的钱紧、谁的信来得勤。", "s4"),
                Line("s4", "赵蕾",
                    "护着这三个人，就是我的活。体育生别的不会，站岗在行。", "end"),
                Line("end", "", "她关灯上床，床板响了一下，再无动静。"),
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
                Line("end", "", "她把作业本码齐了，嘴角还挂着点没绷住的笑。"),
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
                    "我也替她叹口气。不过叹气没用，把多领的那份给她才是正事。", "s4"),
                Line("s4", "课代表",
                    "这话你知我知。班主任面前，我可是一个字都不提。", "end"),
                Line("end", "", "她把最上面一本摆正，像整理一段秘密。"),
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
                    "你们这届，烦心事不少。有人省钱，有人睡不着——都写在脸上。", "s3"),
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
                        Choice("去找周晚夜谈", "talk", trustDelta: 4),
                        Choice("打着手电把错题再过一遍", "review", trustDelta: 1),
                        Choice("早点躺下，什么也不想", "sleep", trustDelta: 0)
                    }),
                Line("talk", "周晚",
                    "（上铺探出头来）你也睡不着？……跟你说，明天那科，咱们都会的。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("嗯。都会的。", "talk2", trustDelta: 2)
                    }),
                Line("talk2", "周晚",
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
        // c2 挂 4 选项（周晚被跑腿占位、李笑无跑腿，恰在上限内）：成绩/打饭/家信/宿舍日常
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
                    "她跟你说完玻璃的事，忽然把话头低下去，像是下了回心才开口。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("问她要不要帮什么忙", "parcel_intro", trustDelta: 1),
                        Choice("接着说宣传栏", "c")
                    }),
                Line("parcel_intro", "李笑",
                    "「传达室扣着我一个包裹，搁两天了。」她盯着习题册，不看你，「下了晚自习顺路替我捎回来。报名字就给了。」", "hubL"),
                Line("parcel_take", "李笑",
                    "她把台灯往自己那边拉了拉：「趁人少去。人多眼杂。」\n（跑腿：晚自习时段内去传达室取包裹，再回来交给她。过了晚自习作废）"),
                Line("parcel_done", "李笑",
                    "她双手接过去，不当面拆，只捏了捏包纸的角：「是家里的东西。」这就算她今天说得最长的一句。"),

                Line("c", "李笑",
                    "行了不说了。快熄灯了，你也回屋吧。", "c2"),
                Line("c2", "李笑", "她安静了会儿，从枕头底下摸出一本习题，拧开一盏小夜灯。又像想起什么，抬了下眼。",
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
                Line("s3", "李笑", "她说我数学进了。不算进——是同一类型题撞上了两回，第三回谁都会。", "s4"),
                Line("s4", "李笑", "赵蕾说我死读书。也对。全家指着这个，你就不敢懒，懒一个字都不敢。", "s5"),
                Line("s5", "李笑", "老师讲，卡在中间的人最吃力。往上冲要有狠劲，守中间得一直有。", "s6"),
                Line("s6", "李笑", "这页写完我就睡。你先睡，别等我。", "e1"),

                // ── 打饭线（省吃；"让她多打一份便宜的菜她不肯"）──
                Line("m1", "李笑", "我就吃这个。半份素的，一个馒头泡汤里，正好。", "m2"),
                Line("m2", "李笑", "红烧肉五毛一份。省五回，就是一本新习题集。划算。", "m3"),
                Line("m3", "李笑", "不是没有，是家里紧。我爸说期末考得好，给我带双白球鞋。我说不要——是要。", "m4"),
                Line("m4", "李笑", "第二个窗口的大姐手松，我知道。就是不爱老在那儿露脸。", "m5"),
                Line("m5", "李笑", "周晚那回要替我加肉，我推了。钱能推，人情不好推。欠了睡不踏实。", "m6"),
                Line("m6", "李笑", "你明白就别说出去。说出去她又该觉得自己做的是事了。", "m7"),
                Line("m7", "李笑", "馒头你挑后头的。头锅的虚，后锅的坠手。这法子我不告诉别人。", "e1"),

                // ── 家信线（学费心事；点到即止不煽情）──
                Line("f1", "李笑", "信是礼拜四到的。邮戳是我们县。", "f2"),
                Line("f2", "李笑", "家里说弟弟开蒙上学了，学费两处凑。我妈捎话，叫我别操心，把饭吃够。", "f3"),
                Line("f3", "李笑", "信我收了，成绩单我也看了。两样都是花钱的东西。", "f4"),
                Line("f4", "李笑", "还没回。写什么都像撒谎：写好，是谎；写不好，她夜里睡不成。", "f5"),
                Line("f5", "李笑", "你要瞅见我回信，别围着看。我给我妈写信，落款就一个字。", "e1"),

                // ── 宿舍日常线（小夜灯刷题、旁观室友；与周晚/赵蕾线互相呼应）──
                Line("n1", "李笑", "这夜灯是县里代销点买的。被窝里照得住，两页题就出来了，旁床瞅不见。", "n2"),
                Line("n2", "李笑", "你们夜头说话我不打搅。就是走廊有动静那会儿，我也数过——数了就不困。", "n3"),
                Line("n3", "李笑", "周晚讲我是闷话痨。不算错。我一句要过三遍心才出口，所以说得慢。", "n4"),
                Line("n4", "李笑", "赵蕾那个「随便」我听得懂。随便是不管。所以她打水把我的瓶也拎了，一个字不吭。", "n5"),
                Line("n5", "李笑", "宣传栏那事，你们担心也没用。该扣分扣分，值日的写数，谁也跑不了。", "n6"),
                Line("n6", "李笑", "错题我攒了一沓。对答案可以借你。周晚能借，你也能。", "n7"),
                Line("n7", "李笑", "周晚夜头说话，我听着。谁都睡不老实。她靠说，我靠熬。", "e1"),

                // 共用收尾（narrative speaker 空，周晚 end 同款写法）
                Line("e1", "", "夜灯熄了。过了一会儿，邻床那边翻过一页纸。")
            };
        }

        // 赵蕾（对铺·体育生·宿舍长）。M4·T2 从 0 到 1，31 句 ≥30 句/人（GDD §13 / P-1 口径）。
        // 人设按 GDD §6.5：关灯锁门管水房、清晨跑步、查寝掩护；"你们聊"式疏离——话短、
        // 不热络，末句自己收。基调 P-4 年代口语：短句、具体名词（跑道/暖水瓶/值日表/水房/名单）。
        // 异常只当点缀（night5~7 楼梯口/半夜水房=可被现实解释），不 jump scare、不碰超自然定性。
        // 结构：start 恰 4 选项（面板 MaxDisplayedChoices=4 上限）→ 四支线线性 → 共用 end。
        // 选项信任增量走 DialogueSystem.AddTrust 既有机制（+1 小额，周晚同款），不新增任何机制。
        private static List<DialogueLineData> RoommateCLines()
        {
            return new List<DialogueLineData>
            {
                Line("start", "赵蕾",
                    "赵蕾训练回来，正坐在床沿压腿。看你推门进来，她只抬了下眼：「回来了？」",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("聊晨跑：你真天天跑？", "run1", trustDelta: 1),
                        Choice("聊值日表：值日怎么排的？", "duty1", trustDelta: 1),
                        Choice("问查寝熄灯：查寝是什么流程？", "night1", trustDelta: 1),
                        Choice("提水房：水房又让人祸害了？", "water1", trustDelta: 1)
                    }),

                // ── 晨跑线（GDD 钩子：早上拉你一起晨跑→信赖）──
                Line("run1", "赵蕾", "六圈。少半圈教练都看得出来。", "run2"),
                Line("run2", "赵蕾", "早操跑道冻得硬，头几步咯吱咯吱响，跑开了身上就没了。", "run3"),
                Line("run3", "赵蕾", "回来先灌一瓶暖水，盖儿不拧紧，晾一晾入口正好。", "run4"),
                Line("run4", "赵蕾", "跑三天你就天天想去了。不是毅力，是教练把门一堵，你没地方躲。", "run5"),
                Line("run5", "赵蕾", "你？别硬撑。睡懒觉的两圈就吐，吐完还得我们架着你走回宿舍。", "run6"),
                Line("run6", "赵蕾", "……看吧。睡。明天的事明天说。", "end"),

                // ── 值日线（GDD 钩子：值日搭档；宿舍长管锁门关灯）──
                Line("duty1", "赵蕾", "值日表贴墙上呢。轮到谁，我不喊，谁都装忘。", "dutyhub"),

                // ── M5·T5b 枢纽行：赵蕾「送值日表」跑腿接单口。与 dlgB hubL 同一设计口径：
                // 2 常驻普通选项保推进，接/交由 EnsureErrandChoices 幂等插补，同屏 ≤4 格。──
                Line("dutyhub", "赵蕾",
                    "她说着说着把值日表从墙上揭下来，冲你扬了扬，边角都卷了。",
                    choices: new List<DialogueChoiceData>
                    {
                        Choice("问她有什么差事", "roster_intro", trustDelta: 1),
                        Choice("接着听值日的规矩", "duty2")
                    }),
                Line("roster_intro", "赵蕾",
                    "「教务要重印值日表。明儿早起，你先去教导处领一沓空白表，晨练前交我，我往上填名字。」", "dutyhub"),
                Line("roster_take", "赵蕾",
                    "她撕了半张纸写上班号塞你手里：「就说是 203 的，赵蕾让取的。」\n（跑腿：清晨时段内去教导处领一沓值日表，交给赵蕾。过了晨练作废）"),
                Line("roster_done", "赵蕾",
                    "她数了数张数，点了头，当场在表头写下自己名字。打那以后，你值日那格她替你扫过两回。"),
                Line("duty2", "赵蕾", "先扫后拖。拖把头天夜里泡桶里，第二天一早冻成一疙瘩。", "duty3"),
                Line("duty3", "赵蕾", "我睡门边，就是因为这屋归我锁。熄灯、锁门、管水房，我起最早。", "duty4"),
                Line("duty4", "赵蕾", "你们睡里侧的，不知道这门的合页一天响多少回。", "duty5"),
                Line("duty5", "赵蕾", "你上回周五值日，走得倒利索。下次别这样，检查的人从楼梯口窜出来，全宿舍垫背。", "duty6"),
                Line("duty6", "赵蕾", "轮到你的时候，提前跟我说一声。我给你搭个手。别指望回回都行。", "duty7"),
                Line("duty7", "赵蕾", "……就这些。值日表自己看，贴着呢。", "end"),

                // ── 查寝熄光线（GDD 钩子：查寝时掩护；异常=点缀且可被现实解释）──
                Line("night1", "赵蕾", "熄灯哨一响，我从走廊中间过，每屋门敲两下。没人应，我就算查过了。", "night2"),
                Line("night2", "赵蕾", "查寝别嘴碎。值日生听见，名字记上去，第二天贴出来。", "night3"),
                Line("night3", "赵蕾", "手电从窗户扫过去的时候都别动。你昨晚咳嗽那几声，捂着点。", "night4"),
                Line("night4", "赵蕾", "别多想。你们那点动静我听着了——写上呢，明儿整层挨批，谁也不落好。", "night5"),
                Line("night5", "赵蕾", "三楼楼梯口那事，是我起的头。你们底下传的，没一句对。", "night6"),
                Line("night6", "赵蕾", "哪有那么多邪乎的。半夜跑操的、洗把脸的，走廊里天天有人。", "night7"),
                Line("night7", "赵蕾", "水房龙头冬天滴水，一滴一滴，那是水管的事。你越数它越响。", "night8"),
                Line("night8", "赵蕾", "……行了。灯一关，都睡。", "end"),

                // ── 水房线（GDD：宿舍长管水房；年代生活细节）──
                Line("water1", "赵蕾", "水房第三个龙头把手又让人拧掉了。这礼拜第二个。", "water2"),
                Line("water2", "赵蕾", "打水自己带缸子。暖水瓶里头水垢，越晃越响，过十一点就别喝了。", "water3"),
                Line("water3", "赵蕾", "冬天热水就三个眼儿。你别抢，抢也接不满一瓶。", "water4"),
                Line("water4", "赵蕾", "早上盆子冻地上，倒点热水激一激再端。硬掰，底下就给你掉了。", "water5"),
                Line("water5", "赵蕾", "周晚洗漱最磨叽。一条毛巾打湿了擦把脸，回头就躺下唠。", "water6"),
                Line("water6", "赵蕾", "湿毛巾挂门后头。别搭栏杆上——值日生瞧见，我们宿舍扣一分。", "water7"),
                Line("water7", "赵蕾", "体育生用水多，轮着你等就等。抢龙头的，没有不挨通报的。", "water8"),
                Line("water8", "赵蕾", "……就这样。明天早上我跑步，要起就起，不起来拉倒。", "end"),

                // 共用收尾（narrative speaker 空，周晚同款写法）
                Line("end", "", "对铺的床板响了两下，随后没了动静。")
            };
        }

        // ── 行/选项构造 helper（原 SceneSetupTool 私有版迁入，全库唯一构造入口）──

        public static string PathFor(string dialogueId)
        {
            foreach (var reg in RegisteredDialogues())
            {
                if (reg.DialogueId == dialogueId)
                    return reg.Path;
            }
            return "";
        }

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
