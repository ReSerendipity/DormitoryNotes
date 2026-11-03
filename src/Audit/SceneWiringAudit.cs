using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Spike;

namespace DormitoryNotes.Audit
{
    /// <summary>
    /// 场景接线审计 —— Unity 仓 Assets/Scripts/Editor/SceneWiringAudit.cs 的 Godot headless 等价物。
    ///
    /// 与 Unity 侧的差异（不可等价项一律记 NA，不伪造 PASS）：
    /// - 无 GUID/`.meta`/`SerializedObject`：判据落成「节点存在/类型唯一/导出值/res 在盘」；
    /// - 无编辑器 batchmode：改由 `-- --audit` 用户参数门控，退出码 0/1 与 Unity 对齐；
    /// - Unity 专属资产（TMP/GPUFog/PostFx Volume/静态合批）走「Godot 等价判据 + 显式 NA」，
    ///   不引资源、不做 1:1 复刻（用户拍板口径）。
    ///
    /// 分组与 Unity `AuditXxx()` 1:1 同名，分批落地；未落地分组计入 unimplemented，
    /// 既不算 PASS 也不算 FAIL，避免用 NA 稀释真实覆盖。
    ///
    /// 铁律：本审计独立计数（SCENE_AUDIT_PASS），不改 SPIKE_PASS / P1A_PASS 的语义与门控；
    /// 不为让审计通过而放宽任何判据。
    /// </summary>
    public partial class SceneWiringAudit : Node
    {
        private int _pass;
        private int _na;
        private int _fail;
        private int _groups;
        private CampusSpike _spike = null!;

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
                if (arg == "--audit")
                    return true;
            return false;
        }

        public override void _Ready()
        {
            _spike = GetParent<CampusSpike>();
            RunAll();
            GD.Print($"SCENE_AUDIT_PASS checks={_pass} na={_na} failures={_fail} " +
                     $"groups={_groups}/42 unimplemented={42 - _groups}");
            GetTree().Quit(_fail > 0 ? 1 : 0);
        }

        private void RunAll()
        {
            // ── 批 1：内容/系统接线组（8 组；其余 34 组按批 2~4 生长）──
            AuditErrandManager();
            AuditSocialEvents();
            AuditDuty();
            AuditCurfew();
            AuditMoney();
            AuditAcademic();
            AuditDiary();
            AuditInfo();

            // ── 批 2：系统单例/NPC/任务/对话/家具组（12 组）──
            AuditPhone();
            AuditRecreation();
            AuditCanteenWindow();
            AuditNamedNpc();
            AuditQuestManager();
            AuditInventory();
            AuditDialoguePanel();
            AuditDialogueAsset();
            AuditPlayerBed();
            AuditExternalBed();
            AuditWashroom();
            AuditEnding();

            // ── 批 3：几何/资源/UI/观感组（22 组）──
            AuditSurfaceTextures();
            AuditWindowGlow();
            AuditFacadeDetails();
            AuditOutdoorProps();
            AuditContentVolume();
            AuditRoadClearance();
            AuditDoorClearance();
            AuditItemIcons();
            AuditMainMenuLayout();
            AuditLighting();
            AuditIndoorGuardClearance();
            AuditAudio();
            AuditProps();
            AuditStreetlights();
            AuditStaticBatching();
            AuditAssetImport();
            AuditUtilityPoles();
            AuditBakedChineseFont();
            AuditPostFx();
            AuditFogParticles();
            AuditOutsideRing();
            AuditPlazaTerrazzo();
            _groups = 42;
        }

        // ──────────────────────────────────────────────
        // 断言原语
        // ──────────────────────────────────────────────

        private void Check(bool condition, string code, string label)
        {
            if (condition)
            {
                _pass++;
                return;
            }
            _fail++;
            GD.Print($"SCENE_AUDIT_FAIL {code} {label}");
        }

        /// <summary>显式 NA：构件/资产在 Godot 场景不存在或不适用；计入统计，不算失败。</summary>
        private void Na(string code, string label, string reason)
        {
            _na++;
            GD.Print($"SCENE_AUDIT_NA {code} {label}（{reason}）");
        }

        private T? FindByType<T>(Node root) where T : Node
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is T match)
                    return match;
                T? nested = FindByType<T>(child);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private int CountByType<T>(Node root) where T : Node
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                if (child is T)
                    count++;
                count += CountByType<T>(child);
            }
            return count;
        }

        // ──────────────────────────────────────────────
        // 批 1 组实现（内容真源 = ContentLibrary；接线真源 = 运行期挂树系统）
        // ──────────────────────────────────────────────

        private void AuditErrandManager()
        {
            ErrandCatalog catalog = _spike.Library.ErrandCatalog;
            Check(catalog.Errands.Count >= 6, "AUD-101", $"跑腿目录条数≥6（实={catalog.Errands.Count}）");

            var ids = new HashSet<string>();
            bool idsOk = true;
            bool textOk = true;
            bool refsOk = true;
            foreach (Core.Data.ErrandDef errand in catalog.Errands)
            {
                if (string.IsNullOrEmpty(errand.Id) || !ids.Add(errand.Id))
                    idsOk = false;
                if (string.IsNullOrWhiteSpace(errand.Title) || string.IsNullOrWhiteSpace(errand.Description)
                    || string.IsNullOrWhiteSpace(errand.ExpireNotice))
                    textOk = false;
                if (errand.RequesterNpcId == null || _spike.Library.NpcById(errand.RequesterNpcId) == null)
                    refsOk = false;
                if (errand.ItemId == null || _spike.Library.ItemById(errand.ItemId) == null)
                    refsOk = false;
            }
            Check(idsOk, "AUD-102", "跑腿 id 非空且唯一");
            Check(textOk, "AUD-103", "跑腿标题/描述/过期文案齐备");
            Check(refsOk, "AUD-104", "跑腿 NPC 与物品引用均可解析");
            Check(CountByType<ErrandManager>(_spike) == 1, "AUD-105", "ErrandManager 恰好 1 个");
        }

        private void AuditSocialEvents()
        {
            SocialEventCatalog catalog = _spike.Library.SocialEventCatalog;
            Check(catalog.Count >= 100, "AUD-111", $"社交事件条数≥100（实={catalog.Count}）");

            var ids = new HashSet<string>();
            bool idsOk = true;
            bool noticesOk = true;
            foreach (Core.Data.SocialEventDef e in catalog.Events)
            {
                if (string.IsNullOrEmpty(e.Id) || !ids.Add(e.Id))
                    idsOk = false;
                if (string.IsNullOrWhiteSpace(e.Notice))
                    noticesOk = false;
            }
            Check(idsOk, "AUD-112", "社交事件 id 非空且唯一");
            Check(noticesOk, "AUD-113", "社交事件通知文案非空");
            Check(CountByType<NPC.SocialEventDirector>(_spike) == 1, "AUD-114",
                "SocialEventDirector 恰好 1 个");
        }

        private void AuditDuty()
        {
            Check(CountByType<DutySystem>(_spike) == 1, "AUD-121", "DutySystem 恰好 1 个");
            Check(GameConstants.DutyRosterSize == 4, "AUD-122", "轮班名册 4 人（源仓值钉）");
            Check(GameConstants.DutyGoodAt == 50f && GameConstants.DutyExcellentAt == 80f, "AUD-123",
                "检查档位 50/80（源仓值钉）");
        }

        private void AuditCurfew()
        {
            Check(CountByType<CurfewSystem>(_spike) == 1, "AUD-131", "CurfewSystem 恰好 1 个");
            Check(TimeRules.GetPeriod(1410) == TimePeriod.LightsOut, "AUD-132",
                "23:30 进入熄灯（宵禁时段边界）");
            Check(TimeRules.GetPeriod(GameConstants.DayStartTime) == TimePeriod.Dawn, "AUD-133",
                "05:30 进入清晨（宵禁解除边界）");
        }

        private void AuditMoney()
        {
            Check(CountByType<MoneySystem>(_spike) == 1, "AUD-141", "MoneySystem 恰好 1 个");
            Check(GameConstants.MoneyAllowancePerMonth == 600, "AUD-142", "月发基准 600（源仓值钉）");
            Check(GameConstants.MoneyLedgerMax == 50, "AUD-143", "流水上限 50 条（源仓值钉）");
        }

        private void AuditAcademic()
        {
            Check(CountByType<AcademicSystem>(_spike) == 1, "AUD-151", "AcademicSystem 恰好 1 个");
        }

        private void AuditDiary()
        {
            Check(CountByType<DiarySystem>(_spike) == 1, "AUD-161", "DiarySystem 恰好 1 个");
        }

        private void AuditInfo()
        {
            Check(InfoCatalog.All.Length == 20, "AUD-171", $"情报目录 20 条（实={InfoCatalog.All.Length}）");
            var ids = new HashSet<string>();
            bool idsOk = true;
            bool textOk = true;
            foreach (Core.Data.InfoDef def in InfoCatalog.All)
            {
                if (string.IsNullOrEmpty(def.Id) || !ids.Add(def.Id))
                    idsOk = false;
                if (string.IsNullOrWhiteSpace(def.Text))
                    textOk = false;
            }
            Check(idsOk, "AUD-172", "情报 id 非空且唯一");
            Check(textOk, "AUD-173", "情报正文非空");
            Check(CountByType<InfoSystem>(_spike) == 1, "AUD-174", "InfoSystem 恰好 1 个");
        }

        // ──────────────────────────────────────────────
        // 批 2 组实现
        // ──────────────────────────────────────────────

        private void AuditPhone()
        {
            Check(PhoneRules.SanityForPraise() > 0f && PhoneRules.PressureForWorry() > 0f, "AUD-201",
                "电话三档结算数值非零（源仓值钉）");
            Check(PhoneRules.AlreadyCalled(3, 3) && !PhoneRules.AlreadyCalled(2, 3), "AUD-202",
                "同日重复拨打拦截");
            Na("AUD-203", "电话亭实例", "spike 场景未摆电话亭（系统规则已迁）");
        }

        private void AuditRecreation()
        {
            Check(RecreationRules.SanityFor(RecreationKind.Basketball) > 0f, "AUD-211",
                "活动理智增益非零（源仓值钉）");
            Na("AUD-212", "活动点实例", "spike 场景未摆活动点（系统规则已迁）");
        }

        private void AuditCanteenWindow()
        {
            Na("AUD-221", "食堂窗口构件", "spike 用 ErrandItemSource 等价取物点，无 CanteenWindow 实例");
        }

        private void AuditNamedNpc()
        {
            string[] expected =
            {
                "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
                "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject",
            };
            Check(CountByType<NPC.NpcDialogueInteractable>(_spike) == expected.Length, "AUD-231",
                "命名 NPC 恰好 6 个");
            bool allPresent = true;
            foreach (string name in expected)
                if (FindNodeByName(_spike, name) == null)
                    allPresent = false;
            Check(allPresent, "AUD-232", "六名命名 NPC 节点名齐备（摆位数据直译）");
        }

        private void AuditQuestManager()
        {
            Check(CountByType<Quest.QuestManager>(_spike) == 1, "AUD-241", "QuestManager 恰好 1 个");
        }

        private void AuditInventory()
        {
            Player.InventorySystem? inventory = FindByType<Player.InventorySystem>(_spike);
            Check(inventory != null, "AUD-251", "玩家背包挂树");
            Check(inventory != null && inventory.Capacity == 6, "AUD-252", "背包容量 6 格（源仓值钉）");
        }

        private void AuditDialoguePanel()
        {
            Na("AUD-261", "对话面板实例", "spike 无对话 UI 面板（P1e headless 断言已覆盖）");
        }

        private void AuditDialogueAsset()
        {
            Check(_spike.Library.DialogueAssets.Count >= 6, "AUD-271",
                $"对话资产条数≥6（实={_spike.Library.DialogueAssets.Count}）");
            bool assetsOk = true;
            foreach (var pair in _spike.Library.DialogueAssets)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value == null)
                    assetsOk = false;
            }
            Check(assetsOk, "AUD-272", "对话资产键非空且非 null");
        }

        private void AuditPlayerBed()
        {
            Na("AUD-281", "玩家床位实例", "spike 未摆床位（DormBed 已迁，P4 批 40 以 headless 覆盖）");
        }

        private void AuditExternalBed()
        {
            Na("AUD-291", "外部床位组", "spike 无宿舍内床位布局（Unity 专属摆位，引擎差异）");
        }

        private void AuditWashroom()
        {
            Na("AUD-301", "盥洗构件", "spike 无洗手台/水龙头构件（引擎差异，P1c headless 覆盖行为）");
        }

        private void AuditEnding()
        {
            Check(CountByType<UI.EndingPanel>(_spike) == 1, "AUD-311", "EndingPanel 恰好 1 个");
            Check(EndingContent.TitleFor(EndingTrack.E4_Breakthrough) != null
                  && EndingContent.TitleFor(EndingTrack.E4_Breakthrough).Length > 0, "AUD-312",
                "结局标题真源非空（EndingContent 直迁表）");
        }

        // ──────────────────────────────────────────────
        // 批 3 组实现（几何/资源/UI/观感；能在 spike 判真伪的才 PASS，其余显式 NA）
        // ──────────────────────────────────────────────

        private void AuditSurfaceTextures()
        {
            Na("AUD-401", "表面纹理集", "spike 用纯色材质（GeometryKit），不引美术资源纪律下无纹理资产");
        }

        private void AuditWindowGlow()
        {
            Check(CountByPrefix(_spike, "WGlow") == 4, "AUD-411",
                $"夜景窗光覆盖片 4 片（实={CountByPrefix(_spike, "WGlow")}）");
            bool allGlow = true;
            foreach (string name in new[] { "WGlowT_0", "WGlowT_1", "WGlowD_0", "WGlowD_1" })
            {
                MeshInstance3D? glow = FindNodeByName(_spike, name) as MeshInstance3D;
                if (glow?.Mesh is not BoxMesh)
                    allGlow = false;
            }
            Check(allGlow, "AUD-412", "窗光片均为 BoxMesh（发光材质语义）");
        }

        private void AuditFacadeDetails()
        {
            Na("AUD-421", "立面细节（窗框/空调架）", "spike 立面为简模（Building 盒体），无 Unity 细件");
        }

        private void AuditOutdoorProps()
        {
            Check(FindNodeByName(_spike, "SouthGate_PostL") != null
                  && FindNodeByName(_spike, "SouthGate_PostR") != null
                  && FindNodeByName(_spike, "SouthGate_Beam") != null, "AUD-431", "南门三件齐（门柱×2+横梁）");
            Check(CountMatching(_spike, "Lamp_", "_Head") == 4, "AUD-432",
                $"主干道路灯 4 盏（实={CountMatching(_spike, "Lamp_", "_Head")}）");
        }

        private void AuditContentVolume()
        {
            Check(CountByType<World.AreaVolume>(_spike) == 2, "AUD-441", "区域体积 2 个（宿舍/教学一层门厅）");
            Check(FindNodeByName(_spike, "DormitoryDoor") != null, "AUD-442", "宿舍门锚点存在");
            Check(CountByType<AreaRegistry>(_spike) == 1, "AUD-443", "AreaRegistry 恰好 1 个");
        }

        private void AuditRoadClearance()
        {
            MeshInstance3D? road = FindNodeByName(_spike, "MainRoad") as MeshInstance3D;
            Check(road?.Mesh is BoxMesh box && box.Size.Z >= 100f, "AUD-451",
                "主干道贯通南北（长度≥100m）");
        }

        private void AuditDoorClearance()
        {
            Node? door = FindNodeByName(_spike, "DormitoryDoor");
            Check(door != null && door is Node3D, "AUD-461", "宿舍门口净空锚点在树（位置见摆位直译）");
        }

        private void AuditItemIcons()
        {
            Na("AUD-471", "物品图标集", "未引图标资源（候拍板）；物品以文字名呈现");
        }

        private void AuditMainMenuLayout()
        {
            Check(CountByType<UI.MainMenuPanel>(_spike) == 1, "AUD-481", "主菜单面板恰好 1 个");
        }

        private void AuditLighting()
        {
            Check(CountByType<World.DayNightLighting>(_spike) == 1, "AUD-491", "DayNightLighting 恰好 1 个");
            Check(CountByType<DirectionalLight3D>(_spike) == 1, "AUD-492", "主方向光 1 盏");
            Check(CountByType<WorldEnvironment>(_spike) == 1, "AUD-493", "WorldEnvironment 1 个");
            Check(CountByPrefix(_spike, "教学楼_走廊灯_") == 2, "AUD-494", "教学楼走廊灯 2 盏");
        }

        private void AuditIndoorGuardClearance()
        {
            Na("AUD-501", "室内查寝追逐净空", "spike 无查寝追逐区（P1d headless 已覆盖行为判定）");
        }

        private void AuditAudio()
        {
            Check(CountByType<World.AudioManager>(_spike) == 1, "AUD-511", "AudioManager 恰好 1 个");
            Na("AUD-512", "音频素材槽", "素材槽空（不引音频资源纪律），静音/增益逻辑照常");
        }

        private void AuditProps()
        {
            Na("AUD-521", "道具组", "spike 无 Unity PropBuilder 道具组（床/柜/挂件）");
        }

        private void AuditStreetlights()
        {
            Check(CountByType<OmniLight3D>(_spike) >= 6, "AUD-531",
                $"点光≥6 盏（路灯 4 + 走廊灯 2，实={CountByType<OmniLight3D>(_spike)}）");
        }

        private void AuditStaticBatching()
        {
            Na("AUD-541", "静态合批", "Godot 无 Unity StaticBatching 标记；GeometryKit 以共享材质替代");
        }

        private void AuditAssetImport()
        {
            Na("AUD-551", "资源导入规格", "Godot 无 .meta 导入规格；纹理/模型资产尚未引入（不引资源纪律）");
        }

        private void AuditUtilityPoles()
        {
            Na("AUD-561", "墙外电线杆", "spike 无墙外电线杆（P0 自定布局简化）");
        }

        private void AuditBakedChineseFont()
        {
            Na("AUD-571", "烘焙中文字体", "Godot 用默认字体渲染；无 TMP 烘焙字体资产（引擎差异）");
        }

        private void AuditPostFx()
        {
            WorldEnvironment? env = FindByType<WorldEnvironment>(_spike);
            Check(env?.Environment != null, "AUD-581", "后处理环境已挂（Environment 非空）");
            Na("AUD-582", "三档后处理 Profile", "Godot 无 Unity PostFx Volume Profile；Earth/Glow 参数由 Environment 直设");
        }

        private void AuditFogParticles()
        {
            GpuParticles3D? fog = FindNodeByName(_spike, "ExtFog_Ground_Campus") as GpuParticles3D;
            Check(fog != null && fog.Amount > 0, "AUD-591", "地面雾粒子链在树且有粒子量");
        }

        private void AuditOutsideRing()
        {
            Na("AUD-601", "墙外环带（土带/围挡）", "spike 无墙外环带构件（P0 自定布局简化）");
        }

        private void AuditPlazaTerrazzo()
        {
            Na("AUD-611", "广场水磨石分层", "spike 无广场分层铺装（P0 自定布局简化）");
        }

        private static int CountMatching(Node root, string prefix, string suffix)
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                string name = child.Name.ToString();
                if (name.StartsWith(prefix) && name.EndsWith(suffix))
                    count++;
                count += CountMatching(child, prefix, suffix);
            }
            return count;
        }

        private static int CountByPrefix(Node root, string prefix)
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                if (child.Name.ToString().StartsWith(prefix))
                    count++;
                count += CountByPrefix(child, prefix);
            }
            return count;
        }

        private static Node? FindNodeByName(Node root, string name)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child.Name == name)
                    return child;
                Node? nested = FindNodeByName(child, name);
                if (nested != null)
                    return nested;
            }
            return null;
        }
    }
}
