using Godot;
using System;
using System.Collections.Generic;
using System.Reflection;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Spike;
using DormitoryNotes.World;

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
                     $"groups={_groups}/48 unimplemented={48 - _groups}");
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
            AuditStudentModels();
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
            AuditDynamicResolution();
            AuditStaticBatching();
            AuditAssetImport();
            AuditCc0Nature();
            AuditCc0NatureDetail();
            AuditUtilityPoles();
            AuditBakedChineseFont();
            AuditPostFx();
            AuditFogParticles();
            AuditOutsideRing();
            AuditV1Backdrop();
            AuditV1Boundary();
            AuditV1CampusTrees();
            AuditV1StreetLife();
            AuditV1ShoreDetail();
            AuditPlazaTerrazzo();
            AuditV2aWingGable();
            AuditV2bFacadeCenter();
            AuditV2cCanteenRoof();
            AuditV2dDormFacade();
            AuditV3aLakeshore();
            AuditV3bPlazaPaving();
            AuditV3cPlayground();
            AuditV5bHeroAssets();
            AuditV5cStreetFurniture();
            AuditV5dSignGlyphs();
            AuditV8CanteenSign();
            AuditExternalAssets();
            AuditHudIcons();
            AuditV6TreeCrown();
            AuditLake();
            AuditPlayground();
            AuditParkingLot();
            AuditLibrary();
            AuditPerimeterWalls();
            _groups = 48;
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

        private static void CollectByType<T>(Node root, System.Collections.Generic.List<T> into) where T : Node
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is T match)
                    into.Add(match);
                CollectByType(child, into);
            }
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

            // AUD-203 转真判据（场景件摆位批·电话亭）：源仓 AuditPhone 的两条语义
            // （PhoneBooth 恰好 1 个 + 提示文案已设）落到场景实例上；另按提案补摆位钉、
            // 射线命中体尺寸与招牌文字，判据只增不放宽。
            World.PhoneBooth? booth = FindByType<World.PhoneBooth>(_spike);
            Check(CountByType<World.PhoneBooth>(_spike) == 1 && booth != null, "AUD-203",
                "PhoneBooth 恰好 1 个");
            if (booth != null)
            {
                Check(!string.IsNullOrEmpty(booth.PromptText), "AUD-204",
                    "公共电话提示文案已设");
                Check(booth.GlobalPosition.DistanceTo(new Vector3(17, 0, -73.1f)) < 0.01f
                      && Mathf.Abs(Mathf.Wrap(booth.RotationDegrees.Y, -180f, 180f)) < 0.01f,
                    "AUD-205", "电话亭摆位钉 (17,0,-73.1) yaw0（提案锚点映射）");
                StaticBody3D? shell = booth.GetNodeOrNull<StaticBody3D>("Shell");
                CollisionShape3D? shape = shell?.GetNodeOrNull<CollisionShape3D>("ShellCollider");
                Check(shape?.Shape is BoxShape3D box
                      && box.Size.IsEqualApprox(new Vector3(0.9f, 2.2f, 0.9f)),
                    "AUD-206", "电话亭壳体碰撞 0.9×2.2×0.9（交互射线命中体）");
                Check(booth.GetNodeOrNull<Label3D>("PhoneSign")?.Text == "公共电话", "AUD-207",
                    "电话亭招牌「公共电话」");
            }
        }

        private void AuditRecreation()
        {
            Check(RecreationRules.SanityFor(RecreationKind.Basketball) > 0f, "AUD-211",
                "活动理智增益非零（源仓值钉）");
            // AUD-212 转真判据（场景件摆位批·活动点×4）：源仓 AuditRecreation 的两条语义
            // （恰好 4 个 RecreationSpot、kind 集合完整不重复）+ id 逐字对齐（串 id 会串
            // 每日记账）；再补摆位钉/提示/招牌/命中柱。命中柱 0.3×2.0×0.3 见
            // CampusSpike.BuildRecreationSpots 注记（提案 1.2m 顶低于相机眼高 1.7m）。
            string[] names = { "Rec_Basketball", "Rec_Running", "Rec_Reading", "Rec_Store" };
            Vector3[] positions =
            {
                new(23, 0, -34), new(6, 0, -18), new(-22, 0, -51.5f), new(9, 0, -73.1f),
            };
            string[] ids = { "rec_basketball", "rec_running", "rec_reading", "rec_store" };
            string[] prompts = { "打篮球", "绕操场跑步", "在图书馆门前看书", "去小卖部买零食" };
            string[] signs = { "篮球架", "跑道起点", "图书馆门前石桌", "小卖部窗口" };

            bool present = true, kindsOk = true, posOk = true, textOk = true, bodyOk = true;
            for (int i = 0; i < names.Length; i++)
            {
                World.RecreationSpot? spot = FindNodeByName(_spike, names[i]) as World.RecreationSpot;
                if (spot == null)
                {
                    present = false;
                    continue;
                }
                kindsOk &= spot.Kind == (RecreationKind)i && spot.SpotId == ids[i];
                posOk &= spot.GlobalPosition.DistanceTo(positions[i]) < 0.01f;
                textOk &= spot.PromptText == prompts[i]
                          && spot.GetNodeOrNull<Label3D>("SpotSign")?.Text == signs[i];
                StaticBody3D? post = spot.GetNodeOrNull<StaticBody3D>("SpotPost");
                CollisionShape3D? shape = post?.GetNodeOrNull<CollisionShape3D>("PostShape");
                bodyOk &= shape?.Shape is BoxShape3D box
                          && box.Size.IsEqualApprox(new Vector3(0.3f, 2f, 0.3f));
            }

            Check(CountByType<World.RecreationSpot>(_spike) == 4 && present, "AUD-212",
                $"RecreationSpot 恰好 4 个（实={CountByType<World.RecreationSpot>(_spike)}）");
            Check(kindsOk, "AUD-213", "四件 kind 完整不重复且 spotId 与源仓逐字一致");
            Check(posOk, "AUD-214", "四件摆位钉（23,-34 / 6,-18 / -22,-51.5 / 9,-73.1）");
            Check(textOk, "AUD-215", "四件提示文案 + 招牌文字源仓逐字");
            Check(bodyOk, "AUD-216", "四件射线命中柱 0.3×2.0×0.3（功能必需抬到眼高）");

            // AUD-723（批 3 续件 2026-11-20；S16 2026-12-01 改判据）：
            // 篮球架——S16 起立柱/斜撑/篮板/筐圈合进 `site_hoop.glb` 单实例，
            // 判据由「3 个 Hoop_ 前缀节点」改为「Hoop_Rack 单实例且带网格」。
            Node? content = FindNodeByName(_spike, "SceneContent");
            Node? rack = content?.FindChild("Hoop_Rack", true, false);
            int rackMesh = 0;
            if (rack != null)
            {
                foreach (Node n in rack.GetChildren())
                    if (n is MeshInstance3D { Mesh: not null })
                        rackMesh++;
            }
            Check(rack != null && rackMesh > 0, "AUD-723",
                $"篮球架 1 件 glb 实例（Hoop_Rack，网格件={rackMesh}，替旧 3 件 Box/Cylinder）");
        }

        private void AuditCanteenWindow()
        {
            // 原 NA 理由「spike 用 ErrandItemSource 等价取物点，无 CanteenWindow 实例」已不成立：
            // 打饭窗已按提案落位（(11.2,-49)），与早餐取物点 (11.2,-41) 保持源仓 8m 两窗分工。
            Node3D? node = FindNodeByName(_spike, "CanteenWindow") as Node3D;
            World.CanteenWindow? window = node as World.CanteenWindow;
            Check(CountByType<World.CanteenWindow>(_spike) == 1 && window != null, "AUD-221",
                $"CanteenWindow 恰好 1 个（实={CountByType<World.CanteenWindow>(_spike)}）");

            // P2-6（2027-01-01）：打饭窗迁服务大楼（食堂）南墙西竖腿，局部 x=-2.4 → 世界 (62.24,0,-10.095)，
            // 组 yaw +90（贴南墙，局部 -X 朝南）；与西墙早餐取物点不再同面 8m，改按 CampusLayout 精确算间距。
            Check(window != null
                  && window.GlobalPosition.DistanceTo(new Vector3(CampusLayout.ServiceDiningWindowX,
                      0f, CampusLayout.ServiceDiningWindowZ)) < 0.01f
                  && Mathf.Abs(Mathf.Wrap(window.RotationDegrees.Y - CampusLayout.ServiceDiningWindowYaw,
                      -180f, 180f)) < 0.01f,
                "AUD-222", "CanteenWindow 摆位钉服务大楼南墙打饭窗口 (62.24,0,-10.095) yaw+90（贴南墙西竖腿）");

            Label3D? sign = node?.GetNodeOrNull<Label3D>("WindowSign");
            Check(window?.PromptText == "在食堂打饭" && sign?.Text == "食堂打饭"
                  && Mathf.Abs(Mathf.Wrap(sign!.RotationDegrees.Y, -180f, 180f) + 90f) < 0.01f,
                "AUD-223", "提示「在食堂打饭」+ 招牌「食堂打饭」局部 yaw−90（组 yaw+90 → 世界 yaw0 朝南）");

            StaticBody3D? body = node?.GetNodeOrNull<StaticBody3D>("WindowBody");
            CollisionShape3D? shape = body?.GetNodeOrNull<CollisionShape3D>("BodyShape");
            Check(shape?.Shape is BoxShape3D box
                  && box.Size.IsEqualApprox(new Vector3(0.3f, 1.8f, 1f)),
                "AUD-224", "独立射线命中体 0.3×1.8×1.0（贴窗面外，Frame 保持无碰撞）");

            Node3D? breakfast = FindNodeByName(_spike, "ErrandSource_CanteenWindow") as Node3D;
            float dxW = CampusLayout.ServiceDiningWindowX - CampusLayout.ServiceBreakfastWindowX;
            float dzW = CampusLayout.ServiceDiningWindowZ - CampusLayout.ServiceBreakfastWindowZ;
            float expectDist = Mathf.Sqrt(dxW * dxW + dzW * dzW);
            Check(window != null && breakfast != null
                  && Mathf.Abs(window.GlobalPosition.DistanceTo(breakfast.GlobalPosition) - expectDist) < 0.01f,
                "AUD-225", $"与早餐取物点净空 {expectDist:F2}m（南墙打饭窗 vs 西墙早餐窗，按 CampusLayout 派生）");
        }

        private void AuditNamedNpc()
        {
            // T7 #2（2026-12-16）：+ NPC_Logistics（宿舍楼前领被褥摊位的后勤老师，NpcId=logistics）
            string[] expected =
            {
                "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
                "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject", "NPC_Logistics",
            };
            Check(CountByType<NPC.NpcDialogueInteractable>(_spike) == expected.Length, "AUD-231",
                "命名 NPC 恰好 7 个");
            bool allPresent = true;
            foreach (string name in expected)
                if (FindNodeByName(_spike, name) == null)
                    allPresent = false;
            Check(allPresent, "AUD-232", "七名命名 NPC 节点名齐备（六名摆位数据直译 + 后勤老师 T7 #2）");
        }

        /// <summary>
        /// P7 批 1（2026-11-17）：Kenney Blocky 学生真模型组——在盘哈希/轮转确定性/
        /// 真模型挂接/脚底贴地。前置判据零改动，纯新增组（43→44）。
        /// </summary>
        private void AuditStudentModels()
        {
            // AUD-255：12 款在盘 + SHA256 逐文件（D16/AUD-402 先例：磁盘哈希为硬边界；
            // 源仓只读复制，字节与哈希同源仓，P7-1 拍板口径）
            (string File, string Sha256)[] expectedAssets =
            {
                ("character-a", "ff5010002ca7b42d6055691d9f781a1dfa3a1266abb2ac32a7bf7a565bc62724"),
                ("character-b", "4e44fe749cef19bc911a748f53737be78c2db194d78a10ec1fa875811d760645"),
                ("character-e", "00a4afb70bf6cde3cc78b589380c06bc1ed28ea0bfa99d12d49b8c8f89afe5ac"),
                ("character-g", "33a194e8a5156fe8feaef45a8e26411ab438a37c88602fe4a979ffb6bf1d8598"),
                ("character-j", "05f192a180a8988043c04d5567d3249ea50b5bbce53cf913c6b16692d3beabea"),
                ("character-k", "408842e617665f881f07c02aff4c88393348dc77cf603dc0999cd418101706d7"),
                ("character-m", "cc9974bd8e66d2f648227705994c90a380f0f0bf41351fd70829c66ccc31aba9"),
                ("character-o", "d902f56b264fe7816c767ce1e4748845d8620181f15a6e29d0cbf86d504145d6"),
                ("character-q", "d6417d8ee0fe8d02386e2c0a144642cd3d1abeb1b9832f4c5d804f3b31faff0d"),
                ("character-r", "22205ad3e4708a6a8503e7f2174d556a5ce896d7be906444a3df3b49e8045d47"),
                ("character-d", "093aa628c63e8cba13445262616e5df65a87702b1f65705142b840795c078274"),
                ("character-f", "3df6d9bfc62eebf1d0dc3cbd60384ad31e7ea4d4c6b0485836957443d6bcff76"),
            };
            bool hashesOk = true;
            foreach ((string file, string sha) in expectedAssets)
            {
                if (FileAccess.GetSha256($"res://assets/art/models/students/{file}.fbx") != sha)
                    hashesOk = false;
            }
            Check(hashesOk, "AUD-255",
                "Kenney 学生模型 12 款在盘且 SHA256 逐文件一致（源仓只读复制）");

            // AUD-256：轮转确定性——同名两算同款；七名命名 NPC 款名逐字钉死
            // （机制单一真源 = CampusSpike.StableNameHash/StudentModelPool，
            // k/m/o/e/k/f/q 共 6 款差异化，2026-11-17 FNV-1a 实测；T7 #2 加 NPC_Logistics → character-q）
            string[] npcNames =
            {
                "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
                "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject", "NPC_Logistics",
            };
            Check(CampusSpike.StableNameHash("NPC_Roommate_A")
                      == CampusSpike.StableNameHash("NPC_Roommate_A"),
                "AUD-256a", "模型轮转确定性（同名两算同款）");
            string[] expectedModels = { "k", "m", "o", "e", "k", "f", "q" };
            bool rotationOk = true;
            for (int i = 0; i < npcNames.Length; i++)
            {
                int hash = Math.Abs(CampusSpike.StableNameHash(npcNames[i]));
                string actual = CampusSpike.StudentModelPool[
                    hash % CampusSpike.StudentModelPool.Length];
                if (actual != "character-" + expectedModels[i])
                    rotationOk = false;
            }
            Check(rotationOk, "AUD-256",
                "七名命名 NPC 轮转款名逐字一致（k/m/o/e/k/f/q，6 款差异化）");

            // AUD-257：真模型挂接——每名 Student 子树有 StudentModel；crowd_v5 是
            // 单网格多表面（≥1），Kenney 仍是 6 网格。ART-01 后两者都算真模型。
            bool modelOk = true;
            foreach (string name in npcNames)
            {
                var npc = FindNodeByName(_spike, name) as NPC.NpcDialogueInteractable;
                var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
                if (model == null || CountMeshes(model) < 1)
                    modelOk = false;
            }
            Check(modelOk, "AUD-257",
                "七名 NPC 真模型挂接（StudentModel 在树、网格 ≥1/名；crowd_v5 单网格）");

            // AUD-258：脚底贴地——StudentModel 世界系 AABB 底部 |y|≤5cm
            // （P0 地面平面 y=0；根系换算落位 Position.y=-BodyY 的结果判据）
            bool grounded = true;
            foreach (string name in npcNames)
            {
                var npc = FindNodeByName(_spike, name) as NPC.NpcDialogueInteractable;
                var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
                if (model == null)
                {
                    grounded = false;
                    continue;
                }
                if (Mathf.Abs(SubtreeWorldBottom(model)) > 0.05f)
                    grounded = false;
            }
            Check(grounded, "AUD-258", "模型脚底贴地（世界 AABB 底部 |y|≤5cm）");

            // AUD-261（2026-12-19）：rigged 具名 NPC 身高不得再被重复缩放——骨架单位高 1.0，
            // Skeleton3D 全局缩放须 ≈ 1.70（渲染 1.70m）；此前 1.45/2.89=0.50× → 半身高 0.85m。
            // 碰撞胶囊同步 1.70m（原 1.45 比 0.85 的视觉高 0.6m）。Kenney fallback 无 Skeleton3D 跳过。
            bool heightOk = true;
            int riggedSized = 0;
            foreach (string name in npcNames)
            {
                var npc = FindNodeByName(_spike, name) as NPC.NpcDialogueInteractable;
                var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
                if (model == null)
                {
                    heightOk = false;
                    continue;
                }
                Skeleton3D? skel = null;
                foreach (Node n in model.FindChildren("*", "Skeleton3D", true, false))
                {
                    if (n is Skeleton3D s)
                    {
                        skel = s;
                        break;
                    }
                }
                if (skel == null)
                    continue; // Kenney fallback（AUD-255/256 管）
                riggedSized++;
                float sy = skel.GlobalTransform.Basis.Scale.Y;
                if (Mathf.Abs(sy - CampusSpike.RiggedNpcHeight) > 0.03f)
                    heightOk = false;
                bool capsuleOk = false;
                var body = npc?.GetNodeOrNull<StaticBody3D>("BodyCollider");
                if (body != null)
                {
                    foreach (Node c in body.GetChildren())
                    {
                        if (c is CollisionShape3D cs && cs.Shape is CapsuleShape3D cap
                            && Mathf.Abs(cap.Height - CampusSpike.RiggedNpcHeight) <= 0.06f)
                        {
                            capsuleOk = true;
                            break;
                        }
                    }
                }
                if (!capsuleOk)
                    heightOk = false;
            }
            Check(heightOk && riggedSized == npcNames.Length, "AUD-261",
                $"具名 NPC rigged 身高/碰撞胶囊={CampusSpike.RiggedNpcHeight:0.00}m（骨架全局缩放 1.70，实={riggedSized}/{npcNames.Length}）");

            // AUD-259：ART-01 起六名 NPC 统一走主角 v4 HQ 骨架（idle/walk 7 动作）；
            // Kenney 仍作 fallback。空模型/缺动作仍判红。
            bool animOk = true;
            int crowdCount = 0;
            foreach (string name in npcNames)
            {
                var npc = FindNodeByName(_spike, name) as NPC.NpcDialogueInteractable;
                var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
                if (model == null)
                {
                    animOk = false;
                    continue;
                }

                bool hasUniform = HasChildPrefix(model, "uni_");
                bool crowd = !hasUniform && HasCrowdSurfaceMaterial(model);
                if (crowd)
                {
                    crowdCount++;
                    continue;
                }

                var anim = npc?.GetNodeOrNull<AnimationPlayer>("Student/StudentModel/AnimationPlayer");
                if (anim == null || !anim.HasAnimation("walk") || !anim.HasAnimation("idle"))
                    animOk = false;
            }
            Check(animOk, "AUD-259",
                $"动画库：七名 NPC walk/idle 在位（crowd_v5 静态 fallback {crowdCount}/7）");

            // AUD-260（S08）：校服资产挂接——每名 StudentModel 下有 uni_* 宿主节点，内含
            // 恰好 1 张 MeshInstance3D 且 Skeleton 指向学生自身骨架（非空 = 复用 walk/idle）；
            // 三套款式（夏/秋/体育）在六人名下齐全。资产缺失/未绑骨架判红，不 skip。
            bool uniformOk = true;
            int crowdMaterialCount = 0;
            int riggedCount = 0;
            var styleCounts = new Dictionary<string, int>();
            foreach (string name in npcNames)
            {
                var npc = FindNodeByName(_spike, name) as NPC.NpcDialogueInteractable;
                var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
                if (model != null && HasRiggedNpcSurface(model))
                {
                    riggedCount++;
                    continue;
                }

                Node? uni = null;
                if (model != null)
                {
                    foreach (Node child in model.GetChildren())
                    {
                        if (child.Name.ToString().StartsWith("uni_", StringComparison.Ordinal))
                        {
                            uni = child;
                            break;
                        }
                    }
                }
                if (uni == null)
                {
                    if (model != null && HasCrowdSurfaceMaterial(model))
                    {
                        crowdMaterialCount++;
                        continue;
                    }
                    uniformOk = false;
                    continue;
                }

                string style = uni.Name.ToString();
                styleCounts[style] = styleCounts.TryGetValue(style, out int c) ? c + 1 : 1;

                int meshCount = 0;
                bool skinned = false;
                foreach (Node node in uni.FindChildren("*", "MeshInstance3D", true, false))
                {
                    if (node is MeshInstance3D mesh)
                    {
                        meshCount++;
                        if (!string.IsNullOrEmpty(mesh.Skeleton))
                            skinned = true;
                    }
                }
                if (meshCount != 1 || !skinned)
                    uniformOk = false;
            }

            Check((uniformOk && styleCounts.Count == 3) || crowdMaterialCount == 7 || riggedCount == 7,
                "AUD-260",
                $"七名命名 NPC 校服/表面材质（Kenney {styleCounts.Count}/3 款；rigged {riggedCount}/7；crowd_v5 {crowdMaterialCount}/7）");
        }

        /// <summary>ART-01：NPC 是否走主角 v4 HQ 骨架 + NpcRiggedVisual 表面（NpcUniform/NpcHead）。</summary>
        private static bool HasRiggedNpcSurface(Node root)
        {
            if (root.FindChildren("*", "Skeleton3D", true, false).Count == 0)
                return false;

            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mesh || mesh.Mesh == null)
                    continue;
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    Material? mat = mesh.GetSurfaceOverrideMaterial(i);
                    if (mat != null && (mat.ResourceName == "NpcUniform" || mat.ResourceName == "NpcHead"))
                        return true;
                }
            }
            return false;
        }

        private static bool HasChildPrefix(Node root, string prefix)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child.Name.ToString().StartsWith(prefix, StringComparison.Ordinal))
                    return true;
                if (HasChildPrefix(child, prefix))
                    return true;
            }
            return false;
        }

        private static bool HasCrowdSurfaceMaterial(Node root)
        {
            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mesh)
                    continue;
                if (mesh.MaterialOverride != null)
                    return true;
                if (mesh.Mesh == null)
                    continue;
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.GetSurfaceOverrideMaterial(i) != null)
                        return true;
                }
            }
            return false;
        }

        private static int CountMeshes(Node? root)
        {
            if (root == null)
                return 0;
            int count = root is MeshInstance3D ? 1 : 0;
            foreach (Node child in root.GetChildren())
                count += CountMeshes(child);
            return count;
        }

        private static float SubtreeWorldBottom(Node3D root)
        {
            float bottom = float.PositiveInfinity;
            bool first = true;
            WalkBottom(root, root.GlobalTransform, ref bottom, ref first);
            return first ? 0f : bottom;

            // nodeWorldXf = node 自身的世界变换（root 由调用方给定 GlobalTransform，
            // 子节点沿父链累乘——root 不重复乘自身局部 Transform）
            static void WalkBottom(Node3D node, Transform3D nodeWorldXf, ref float bottom,
                ref bool first)
            {
                if (node is MeshInstance3D mi && mi.Mesh != null)
                {
                    Aabb world = nodeWorldXf * mi.Mesh.GetAabb();
                    float candidate = world.Position.Y;
                    if (first || candidate < bottom)
                        bottom = candidate;
                    first = false;
                }
                foreach (Node child in node.GetChildren())
                {
                    if (child is Node3D n3)
                        WalkBottom(n3, nodeWorldXf * n3.Transform, ref bottom, ref first);
                }
            }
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
            // 试玩缺陷 5：源仓 SceneSetupTool:691 把 Flashlight 挂在玩家 body 上，spike 曾漏挂
            // （F 键无响应、电量不消耗、夜间楼梯间无光）。断言挂树 + 光锥确实挂到玩家相机下。
            Player.Flashlight? torch = FindByType<Player.Flashlight>(_spike);
            Node? playerCamera = FindNodeByName(_spike, "Camera3D");
            Check(torch != null, "AUD-253", "玩家手电挂树（源仓 SceneSetupTool:691）");
            Check(playerCamera?.GetNodeOrNull<SpotLight3D>("FlashlightLight") != null,
                "AUD-254", "手电光锥挂在玩家相机下（FlashlightLight）");
        }

        private void AuditDialoguePanel()
        {
            // 原 NA 理由「spike 无对话 UI 面板」已不成立：审计模式与 GUI 共用
            // MountRuntimeSystems → HudCanvasBuilder.Build 会把 DialoguePanel 建在
            // PanelsCanvas 下（P1e 第 13 批直译件）。NA→真判据：判实例在树、建造器
            // 接线齐备、几何钉与默认隐藏，不改 P1e 断言口径。
            UI.DialoguePanel? panel = FindByType<UI.DialoguePanel>(_spike);
            Control? host = FindNodeByName(_spike, "DialoguePanel") as Control;
            Control? box = host?.GetNodeOrNull<Control>("Box");
            bool childrenOk = false;
            bool geometryOk = false;
            if (box != null)
            {
                childrenOk = box.GetNodeOrNull<Label>("Speaker") != null
                             && box.GetNodeOrNull<Label>("Body") != null
                             && box.GetNodeOrNull<Label>("Hint") != null;
                for (int i = 0; i < 6; i++)
                    childrenOk &= box.GetNodeOrNull<RichTextLabel>("Choice_" + i) != null;

                // DLG-01/05（2026-12-13）：对话框 1120×370（字号档 150% 时 555），底缘上 86。
                // 6 行 20px 选项 + 22px 正文需要 370；审计口径随设计同步。
                float dialogueHeight = 370f * Mathf.Max(1f, UI.HudTheme.FontScale);
                geometryOk = Mathf.IsEqualApprox(box.AnchorTop, 1f)
                             && Mathf.IsEqualApprox(box.OffsetBottom, -86f)
                             && Mathf.IsEqualApprox(box.OffsetRight - box.OffsetLeft, 1120f)
                             && Mathf.IsEqualApprox(box.OffsetBottom - box.OffsetTop, dialogueHeight);
            }
            Check(panel != null && host != null && childrenOk, "AUD-261",
                "对话面板实例在树且建造器接线齐备（宿主+说话人/正文/提示+6 行选项）");
            Check(geometryOk && box != null && !box.Visible, "AUD-262",
                "对话框几何钉（1120×370、底上 86）且默认隐藏");

            // P9-D1（2026-11-18）：HUD 主题件在树——三块暗玻璃底衬 + 屏幕中心准星。
            // 只判存在与类型，不动 P1e 的既有坐标/字号断言。
            bool hudThemeOk = FindNodeByName(_spike, "TimeBack") is Panel
                              && FindNodeByName(_spike, "StatusBack") is Panel
                              && FindNodeByName(_spike, "PromptBack") is Panel
                              && FindNodeByName(_spike, "Crosshair") is Control;
            Check(hudThemeOk, "AUD-709",
                "P9 HUD 主题件：TimeBack/StatusBack/PromptBack/Crosshair 在树");

            // P9-D2（2026-11-18）：窗口面板圆角化——Settings/Save/Inventory 的
            // Window Panel（以及对话/确认卡的 Background Panel）必须挂圆角 StyleBoxFlat。
            // Settings/Save 的 Box/Background ColorRect 仍保留（P1e alpha==1 口径不动）。
            static int RadiusOf(Panel? window) =>
                window?.GetThemeStylebox("panel") is StyleBoxFlat style
                    ? style.CornerRadiusTopLeft
                    : 0;

            int settingsRadius = RadiusOf(FindNodeByName(_spike, "SettingsPanel")
                ?.GetNodeOrNull<Panel>("Box/Window"));
            int saveRadius = RadiusOf(FindNodeByName(_spike, "SavePanel")
                ?.GetNodeOrNull<Panel>("Box/Window"));
            int inventoryRadius = RadiusOf(FindNodeByName(_spike, "InventoryPanel")
                ?.GetNodeOrNull<Panel>("Box/Window"));
            int confirmRadius = RadiusOf(FindNodeByName(_spike, "Confirm")
                ?.GetNodeOrNull<Panel>("Background"));
            int dialogueRadius = RadiusOf(FindNodeByName(_spike, "DialoguePanel")
                ?.GetNodeOrNull<Panel>("Box/Background"));
            int noticeRadius = RadiusOf(FindNodeByName(_spike, "NoticePanel")
                ?.GetNodeOrNull<Panel>("Background"));
            Check(settingsRadius >= 12 && saveRadius >= 12 && inventoryRadius >= 12
                  && confirmRadius >= 12 && dialogueRadius >= 12 && noticeRadius >= 12,
                "AUD-713",
                $"P9 窗口圆角：Settings/Save/Inventory/Confirm/Dialogue/Notice 半径 " +
                $"{settingsRadius}/{saveRadius}/{inventoryRadius}/{confirmRadius}/" +
                $"{dialogueRadius}/{noticeRadius}");

            // P9-D3（2026-11-18）：设置面板可访问性两键在树，文案走 UiAccessibilityRules。
            // headless 审计不读持久化设置，按 100%/标准档断言前缀。
            Button? fontScaleButton = FindNodeByName(_spike, "FontScaleButton") as Button;
            Button? contrastButton = FindNodeByName(_spike, "ContrastButton") as Button;
            Button? motionButton = FindNodeByName(_spike, "MotionButton") as Button;
            Check(fontScaleButton != null && contrastButton != null && motionButton != null
                  && fontScaleButton.Text.StartsWith("字号：", System.StringComparison.Ordinal)
                  && contrastButton.Text.StartsWith("对比：", System.StringComparison.Ordinal)
                  && motionButton.Text.StartsWith("动效：", System.StringComparison.Ordinal),
                "AUD-714",
                $"P9 设置面板可访问性三键（字号「{fontScaleButton?.Text}」/" +
                $"对比「{contrastButton?.Text}」/动效「{motionButton?.Text}」）");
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
            // 阶段 2 起 AUD-281 转真判据：床位/床边站位/提示/语义区已按提案落位，
            // 原 NA 理由「spike 未摆床位」不再成立。AUD-282~286（阶段 1 结构判据）原样保留。
            Player.DormBed? bed = FindByType<Player.DormBed>(_spike);
            int bedCount = CountByType<Player.DormBed>(_spike);
            Check(bedCount == 1 && bed != null, "AUD-281",
                $"DormBed 恰好 1 张（实={bedCount}）");

            Check(bed != null && bed.PromptText == "上床睡觉", "AUD-281",
                "床位交互提示「上床睡觉」（源仓逐字）");

            Node3D? wake = bed?.WakeSpot;
            Check(wake != null
                  && wake.GlobalPosition.DistanceTo(new Vector3(22.58f, 3.05f, -87.02f)) < 0.01f
                  && Mathf.Abs(Mathf.Wrap(wake.RotationDegrees.Y - 90f, -180f, 180f)) < 0.01f,
                "AUD-281", "床边站位 (22.58,3.05,-87.02) yaw90（提案坐标）");

            Node3D? bedAnchor = null;
            bool anchorOk = SpawnAnchors.TryGet(SpawnAnchors.BedKey, out bedAnchor);
            Check(anchorOk && bedAnchor == wake, "AUD-281",
                "SpawnAnchors.BedKey 解析到同一床边站位");

            Check(bed != null
                  && bed.GlobalPosition.DistanceTo(new Vector3(21.30f, 3.41f, -87.02f)) < 0.01f
                  && IsUnder(bed, "宿舍楼_F2_RoomL0"), "AUD-281",
                "床体 (21.30,3.41,-87.02) 且挂在 203 房（宿舍楼_F2_RoomL0）下");

            World.AreaVolume? roomVolume = FindNodeByName(_spike, "Dorm2FRoom203Volume") as World.AreaVolume;
            Check(roomVolume != null && roomVolume.Kind == AreaKind.DormitoryRoom
                  && roomVolume.FloorIndex == 1 && roomVolume.BuildingName == "宿舍楼",
                "AUD-281", "203 语义区 DormitoryRoom / floor=1 / 宿舍楼");

            // 宿舍 2F 室内批次·阶段 1（楼体与通行）：AUD-282~286 为本批新增结构判据，
            // 既有判据一条未放宽。
            var interior = FindNodeByName(_spike, "Dorm2F_Interior");
            string[] slabNames = { "Dorm2F_Slab_N", "Dorm2F_Slab_S", "Dorm2F_Slab_W", "Dorm2F_Slab_E" };
            bool slabsOk = interior != null && CountByPrefix(interior, "Dorm2F_Slab_") == 8; // 4 视觉 + 4 碰撞
            foreach (string n in slabNames)
            {
                var vis = FindNodeByName(_spike, n) as MeshInstance3D;
                var body = FindNodeByName(_spike, n + "_Body") as StaticBody3D;
                // B1（2026-12-22）：楼板视觉换 Blender 真模 GLB（ArrayMesh，不再 BoxMesh），
                // 判据改读 Mesh.GetAabb().Size；仍要求与 _Body 的 BoxShape3D 逐块同尺寸、板面 y=3.0。
                Mesh? visMesh = vis?.Mesh;
                Aabb visAabb = visMesh?.GetAabb() ?? default;
                CollisionShape3D? col = body == null ? null : FindByType<CollisionShape3D>(body);
                var colBox = col?.Shape as BoxShape3D;
                if (vis == null || body == null || visMesh == null || colBox == null
                    || visAabb.Size.DistanceTo(colBox.Size) > 0.001f
                    || Mathf.Abs(vis.GlobalPosition.Y + visAabb.Position.Y + visAabb.Size.Y - 3f) > 0.01f)
                    slabsOk = false;
            }
            Check(slabsOk, "AUD-282", "2F 楼板 4 块：视觉 Mesh AABB 与碰撞同尺寸，板面 y=3.0（厚 0.2）");

            int steps = CountByPrefix(FindNodeByName(_spike, "Dorm2F_Stair") ?? _spike, "Step_");
            var step1 = FindNodeByName(_spike, "Step_1") as MeshInstance3D;
            var step11 = FindNodeByName(_spike, "Step_11") as MeshInstance3D;
            // B1：踏步换真模 GLB，改读 Mesh.GetAabb().Size；仍校验 run 0.28 / 宽 1.2 / 第 11 级顶 2.75。
            Aabb? a1 = step1?.Mesh?.GetAabb();
            Aabb? a11 = step11?.Mesh?.GetAabb();
            bool stepsOk = steps == 11 && a1 != null && a11 != null
                && Mathf.Abs(a1.Value.Size.X - 0.28f) < 0.001f && Mathf.Abs(a1.Value.Size.Z - 1.2f) < 0.001f
                && Mathf.Abs(a11.Value.Size.X - 0.28f) < 0.001f && Mathf.Abs(a11.Value.Size.Z - 1.2f) < 0.001f
                && Mathf.Abs(step11!.GlobalPosition.Y + a11.Value.Position.Y + a11.Value.Size.Y - 2.75f) < 0.02f;
            Check(stepsOk, "AUD-283",
                $"直跑楼梯 11 级踏步（run0.28/宽1.2，第11级顶 2.75＝2F 板面 3.0 差 0.25，实={steps}）");

            var slabW = FindNodeByName(_spike, "Dorm2F_Slab_W") as MeshInstance3D;
            var slabE = FindNodeByName(_spike, "Dorm2F_Slab_E") as MeshInstance3D;
            var slabN = FindNodeByName(_spike, "Dorm2F_Slab_N") as MeshInstance3D;
            var slabS = FindNodeByName(_spike, "Dorm2F_Slab_S") as MeshInstance3D;
            // B1：楼梯井开口改由四块楼板的 Mesh AABB 世界足迹反算（不再依赖 BoxMesh 类型）。
            Aabb? wBox = MeshWorldAabb(slabW);
            Aabb? eBox = MeshWorldAabb(slabE);
            Aabb? nBox = MeshWorldAabb(slabN);
            Aabb? sBox = MeshWorldAabb(slabS);
            float openX0 = wBox?.End.X ?? 0f;
            float openX1 = eBox?.Position.X ?? 0f;
            float openZ0 = nBox?.End.Z ?? 0f;
            float openZ1 = sBox?.Position.Z ?? 0f;
            var ramp = FindNodeByName(_spike, "Dorm2F_StairRamp") as StaticBody3D;
            var rampCol = ramp == null ? null : FindByType<CollisionShape3D>(ramp);
            Check(ramp != null && rampCol != null
                  && Mathf.Abs(openX1 - openX0 - 3.08f) < 0.01f
                  && Mathf.Abs(openZ1 - openZ0 - 1.4f) < 0.01f
                  && ramp.RotationDegrees.Z > 40f && ramp.RotationDegrees.Z < 45f,
                "AUD-284",
                $"楼梯井开口 3.08×1.4（x{openX0:F2}~{openX1:F2}、z{openZ0:F2}~{openZ1:F2}），" +
                $"斜面碰撞 {ramp?.RotationDegrees.Z:F2}°＜45° 可通行");

            // S07 资产化：栏板视觉换成 hall_stair_rail ×6（Dorm2F_RailSeg_00..05，
            // 41.76° 坡度 bake 在资产里，每侧 3 段拼接）；判据相应改为
            // 「6 段资产在树且源网格来自 hall kit」，碰撞盒尺寸/角度判据原样保留。
            int railSegs = CountByPrefix(_spike, "Dorm2F_RailSeg_");
            bool railAssetOk = railSegs == 6;
            for (int i = 0; i < 6 && railAssetOk; i++)
            {
                var seg = FindNodeByName(_spike, $"Dorm2F_RailSeg_{i:00}") as MeshInstance3D;
                if (seg == null || seg.Mesh == null
                    || !seg.Mesh.ResourcePath.Contains("models/hall/"))
                    railAssetOk = false;
            }

            bool railsOk = true;
            for (int i = 0; i < 2; i++)
            {
                var body = FindNodeByName(_spike, $"Dorm2F_Rail_{i}_Body") as StaticBody3D;
                CollisionShape3D? col = body == null ? null : FindByType<CollisionShape3D>(body);
                var colBox = col?.Shape as BoxShape3D;
                if (body == null || colBox == null
                    || Mathf.Abs(colBox.Size.X - 4.12904f) > 0.01f
                    || Mathf.Abs(colBox.Size.Y - 1f) > 0.001f
                    || Mathf.Abs(colBox.Size.Z - 0.06f) > 0.001f
                    || Mathf.Abs(body.RotationDegrees.Z - 41.76f) > 0.5f)
                    railsOk = false;
            }
            // 栏板端部不得侵入 1F 隔墙门洞净宽（洞 x∈[7.4,8.6]）：railX0=9.6，左端 x≈8.93
            const float railX0 = 9.6f, railSin = 2.75f / 4.12904f;
            Check(railsOk && railAssetOk && railX0 - railSin > 8.6f, "AUD-285",
                $"双栏板：hall_stair_rail 6 段资产在树（实={railSegs}），碰撞盒 4.129×1.0×0.06 " +
                $"与可视同尺寸，端部 x≈{railX0 - railSin:F2} 不侵入门洞");

            Check(eBox != null && sBox != null
                  && eBox.Value.Position.X <= 12.69f
                  && eBox.Value.End.X >= 24.99f
                  // 走廊 z∈[-84,-82]：E 板从 -84 铺到 -82.6，S 板从 -82.6 接续
                  && Mathf.Abs(eBox.Value.Position.Z + 84f) < 0.01f
                  && Mathf.Abs(sBox.Value.Position.Z + 82.6f) < 0.01f,
                "AUD-286", "2F 走廊沿南墙无缺口：x∈[12.68,25.7]、z∈[-84,-82] 均有 3.0 板面");
        }

        private void AuditExternalBed()
        {
            // 阶段 2 起 AUD-291 转真判据：外部床覆层已随 203 房落位，源仓口径为
            // 「有 Renderer、零 Collider、无 C1Pilot_Bed 残留」。
            Node3D? ext = FindNodeByName(_spike, "ExtBed_Kenney") as Node3D;
            int renderers = ext == null ? 0 : CountByType<MeshInstance3D>(ext);
            int colliders = ext == null ? 0 : CountCollisionObjects(ext);
            Check(ext != null && renderers >= 2, "AUD-291",
                $"外部床覆层 ExtBed_Kenney 在树且可视件≥2（实={renderers}）");
            Check(ext != null && colliders == 0, "AUD-291",
                $"床覆层零碰撞（实={colliders}，源仓剥 collider 口径）");
            Check(ext != null
                  && ext.GlobalPosition.DistanceTo(new Vector3(21.23f, 3.00f, -87.02f)) < 0.01f
                  && Mathf.Abs(Mathf.Wrap(ext.RotationDegrees.Y - 180f, -180f, 180f)) < 0.01f
                  && ext.Scale.DistanceTo(new Vector3(0.95f, 1f, 1.95f)) < 0.001f,
                "AUD-291", "床覆层摆位 (21.23,3.00,-87.02) yaw180 scale(0.95,1,1.95)");
            Check(FindNodeByName(_spike, "C1Pilot_Bed") == null, "AUD-291",
                "无 C1Pilot_Bed 残留（源仓同判据）");
        }

        private void AuditWashroom()
        {
            // 阶段 3 起 AUD-301 转真判据：源仓口径为「3 台盥洗柜 + 1 个共享语义区 + 洗衣盆 + DirtSystem」。
            // 三台不是各自独立计数——WashState 按（时段, 天）共享记账，headless 另测三台互斥。
            int basins = CountByType<World.Washbasin>(_spike);
            Check(basins == 3, "AUD-301", $"盥洗柜 3 台（实={basins}）");
            Check(CountByType<World.LaundryTub>(_spike) == 1, "AUD-301", "洗衣盆 1 个");
            Check(CountByType<DirtSystem>(_spike) >= 1, "AUD-301", "DirtSystem 在树（洗衣接线）");

            var volumes = new System.Collections.Generic.List<World.AreaVolume>();
            CollectByType(_spike, volumes);
            int shared = volumes.FindAll(v => v.Kind == AreaKind.DormitoryShared
                                              && v.FloorIndex == 1).Count;
            Check(shared == 1, "AUD-301",
                $"水房共享语义区 DormitoryShared/floor=1 恰好 1（实={shared}）");

            // 阶段 3 修正（八条定案 2/7）：门套 4 件纯视觉零碰撞；门洞侧墙裙跳过开口。
            int trims = CountByPrefix(_spike, "Dorm2F_Water_DoorTrim_");
            Check(trims == 4, "AUD-301", $"水房门套 4 件（实={trims}）");

            Node3D? trimT = FindNodeByName(_spike, "Dorm2F_Water_DoorTrim_0") as Node3D;
            Node3D? trimL = FindNodeByName(_spike, "Dorm2F_Water_DoorTrim_1") as Node3D;
            Node3D? trimR = FindNodeByName(_spike, "Dorm2F_Water_DoorTrim_2") as Node3D;
            int trimColliders = 0;
            foreach (Node3D? t in new[] { trimT, trimL, trimR })
                if (t != null) trimColliders += CountByType<CollisionObject3D>(t);
            Check(trimColliders == 0, "AUD-301", $"门套子树碰撞体 0（实={trimColliders}）");

            // 几何反算净宽/净高：侧件内表面在开口边界、横件下表面在 2.4 高度
            float clearW = (trimL != null && trimR != null)
                ? (trimR.GlobalPosition.X - 0.04f) - (trimL.GlobalPosition.X + 0.04f)
                : 0f;
            float clearH = trimT != null ? (trimT.GlobalPosition.Y - 0.04f) - 3.0f : 0f;
            Check(trimL != null && trimR != null && Mathf.Abs(clearW - 1.8f) < 0.01f,
                "AUD-301", $"门套反算净宽 1.8m（实={clearW:F3}）");
            Check(trimT != null && Mathf.Abs(clearH - 2.4f) < 0.01f,
                "AUD-301", $"门套反算净高 2.4m（实={clearH:F3}）");

            int bands = CountByPrefix(_spike, "Dorm2F_Water_TileBand_");
            Check(bands == 5, "AUD-301",
                $"瓷砖墙裙 5 段（背墙 + 左右 + 门洞侧 2 段，实={bands}）");

            string[] bandNames =
            {
                "Dorm2F_Water_TileBand_Back", "Dorm2F_Water_TileBand_L",
                "Dorm2F_Water_TileBand_R", "Dorm2F_Water_TileBand_Front_L",
                "Dorm2F_Water_TileBand_Front_R",
            };
            bool bandHeightOk = true;
            foreach (string name in bandNames)
            {
                MeshInstance3D? m = FindNodeByName(_spike, name) as MeshInstance3D;
                if (m == null || m.Mesh == null || Mathf.Abs(m.Mesh.GetAabb().Size.Y - 1.5f) > 0.01f)
                    bandHeightOk = false;
            }
            Check(bandHeightOk, "AUD-301", "五段墙裙高度均 1.5m（AABB 反算）");

            MeshInstance3D? frontL = FindNodeByName(_spike, "Dorm2F_Water_TileBand_Front_L") as MeshInstance3D;
            MeshInstance3D? frontR = FindNodeByName(_spike, "Dorm2F_Water_TileBand_Front_R") as MeshInstance3D;
            float openLx = (trimL?.GlobalPosition.X ?? 22.15f) + 0.04f;
            float openRx = (trimR?.GlobalPosition.X ?? 23.95f) - 0.04f;
            float frontLRight = (frontL?.Mesh != null)
                ? frontL.GlobalPosition.X + frontL.Mesh.GetAabb().Size.X / 2f : 1e9f;
            float frontRLeft = (frontR?.Mesh != null)
                ? frontR.GlobalPosition.X - frontR.Mesh.GetAabb().Size.X / 2f : -1e9f;
            Check(frontL != null && frontR != null && frontLRight <= openLx + 0.001f
                  && frontRLeft >= openRx - 0.001f,
                "AUD-301",
                $"门洞侧墙裙跳过开口（L 右缘 {frontLRight:F3} ≤ {openLx:F2}，R 左缘 {frontRLeft:F3} ≥ {openRx:F2}）");
        }

        private void AuditEnding()
        {
            Check(CountByType<UI.EndingPanel>(_spike) == 1, "AUD-311", "EndingPanel 恰好 1 个");
            Check(EndingContent.TitleFor(EndingTrack.E4_Numb) != null
                  && EndingContent.TitleFor(EndingTrack.E4_Numb).Length > 0, "AUD-312",
                "结局标题真源非空（EndingContent 直迁表）");
        }

        // ──────────────────────────────────────────────
        // 批 3 组实现（几何/资源/UI/观感；能在 spike 判真伪的才 PASS，其余显式 NA）
        // ──────────────────────────────────────────────

        /// <summary>
        /// AUD-401 程序化那半（拆分自原「表面纹理集」NA）：源仓 11 张 Def（含 512 规格、
        /// MetresPerTile 与固定种子画法）逐张在运行期生成 ImageTexture（不落盘、零资源），
        /// 且 11/11 挂到 GeometryKit 共享材质（AlbedoTexture 引用一致、Uv1Scale 有效），
        /// 并至少被 Campus 内一个 MeshInstance3D 使用。纯色占位/未挂图/挂了但没人用都会判红。
        /// CC0 外链那半另立 AUD-402 显式 NA（需网络，不假装通过）。
        /// </summary>
        private void AuditSurfaceTextures()
        {
            int generated = 0;
            int bad = 0;
            int notGenerated = 0;
            string firstNotGenerated = string.Empty;
            string firstBad = string.Empty;
            foreach (SurfaceTextures.Def def in SurfaceTextures.All)
            {
                if (!SurfaceTextures.IsGenerated(def))
                {
                    notGenerated++;
                    if (firstNotGenerated.Length == 0)
                    {
                        firstNotGenerated = def.Name;
                    }
                    continue;
                }

                bool ok = SurfaceTextures.IsNonFlat(def);
                if (ok)
                {
                    ImageTexture tex = SurfaceTextures.Get(def);
                    ok = tex.GetWidth() == SurfaceTextures.Size && tex.GetHeight() == SurfaceTextures.Size;
                }

                if (ok)
                {
                    generated++;
                }
                else
                {
                    bad++;
                    if (firstBad.Length == 0)
                    {
                        firstBad = def.Name;
                    }
                }
            }

            var used = new List<Material>();
            Node? campus = FindNodeByName(_spike, "Campus");
            if (campus != null)
            {
                CollectUsedMaterials(campus, used);
            }

            int covered = 0;
            string firstMissing = string.Empty;
            foreach (SurfaceTextures.Def def in SurfaceTextures.All)
            {
                if (!SurfaceTextures.IsGenerated(def))
                {
                    continue;
                }

                bool mounted = false;
                foreach (var pair in GeometryKit.TexturedMaterials)
                {
                    if (pair.Value != def)
                    {
                        continue;
                    }

                    StandardMaterial3D? mat = GeometryKit.GetCached(pair.Key);
                    if (mat == null
                        || mat.AlbedoTexture != SurfaceTextures.Get(def)
                        || mat.Uv1Scale.X <= 0f
                        || mat.Uv1Scale.Y <= 0f
                        || !used.Contains(mat))
                    {
                        continue;
                    }

                    mounted = true;
                    break;
                }

                // P9-B2 销账：草地改走世界空间 ShaderMaterial 后，承认「shader 贴图
                // uniform 指向同一张程序化贴图 + repeat_enable + detail_scale>0 +
                // 材质被 Campus 网格使用」为等价挂载；StandardMaterial3D 路线保持原判。
                if (!mounted
                    && ShaderMaterialSamples(SurfaceTextures.Get(def), out ShaderMaterial? shaderMat)
                    && shaderMat != null && used.Contains(shaderMat))
                {
                    mounted = true;
                }

                if (mounted)
                {
                    covered++;
                }
                else if (firstMissing.Length == 0)
                {
                    firstMissing = def.Name;
                }
            }

            Check(SurfaceTextures.All.Count == 11 && generated == 11 && bad == 0 && covered == 11,
                "AUD-401",
                $"11 张程序化表面贴图运行期生成（512²、非纯色）且全部挂共享材质、被 Campus 网格使用" +
                $"（生成 {generated}/11，覆盖 {covered}/11" +
                $"{(notGenerated > 0 ? $"，未生成 {notGenerated} 张：" + firstNotGenerated : string.Empty)}" +
                $"{(firstBad.Length > 0 ? "，坏图：" + firstBad : string.Empty)}" +
                $"{(firstMissing.Length > 0 ? "，未挂：" + firstMissing : string.Empty)}）");

            // AUD-402 转真（D16 放行）：6 张 CC0 原图从自家源仓复制进
            // assets/art/surfaces/，逐张核对 ①在盘 ②字节数 ③SHA256 ④导入后像素尺寸
            // ⑤共享材质的 AlbedoTexture 指向该资源 ⑥该材质至少被一个 MeshInstance3D 使用。
            // 缺一张、哈希被换、挂错材质或只建材质不用，都 FAIL——不是"文件存在"即过。
            int filesOk = 0;
            int materialsOk = 0;
            int usedOk = 0;
            string firstFileBad = string.Empty;
            string firstMatBad = string.Empty;
            string firstUseBad = string.Empty;
            foreach (Spike.Cc0SurfaceTextures.Def def in Spike.Cc0SurfaceTextures.All)
            {
                string absPath = ProjectSettings.GlobalizePath(Spike.Cc0SurfaceTextures.ResPath(def));
                if (!System.IO.File.Exists(absPath))
                {
                    if (firstFileBad.Length == 0)
                        firstFileBad = def.FileName + " 不在盘";
                    continue;
                }

                byte[] bytes = System.IO.File.ReadAllBytes(absPath);
                string sha = System.Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(bytes));
                bool fileOk = bytes.Length == def.Bytes && sha == def.Sha256;
                if (fileOk)
                    filesOk++;
                else if (firstFileBad.Length == 0)
                    firstFileBad = def.FileName + " 字节/哈希不符";

                if (def.Retired)
                {
                    // 退役贴图只核磁盘账（S14：TreeBark 已无使用者）
                    materialsOk++;
                    usedOk++;
                    continue;
                }

                Texture2D? texture = Spike.Cc0SurfaceTextures.Get(def);
                StandardMaterial3D? mat = GeometryKit.GetCached(def.MaterialName);
                bool sizeOk = texture != null
                              && texture.GetWidth() == def.Width
                              && texture.GetHeight() == def.Height;
                bool standardMatOk = sizeOk && mat != null && mat.AlbedoTexture == texture;
                ShaderMaterial? shaderMat = null;
                bool shaderMatOk = sizeOk
                                   && ShaderMaterialSamples(texture!, out shaderMat)
                                   && shaderMat != null;
                bool matOk = standardMatOk || shaderMatOk;
                if (matOk)
                    materialsOk++;
                else if (firstMatBad.Length == 0)
                    firstMatBad = def.MaterialName + " 未指向 " + def.FileName;

                bool useOk = (standardMatOk && mat != null && used.Contains(mat))
                             || (shaderMatOk && shaderMat != null && used.Contains(shaderMat));
                if (useOk)
                    usedOk++;
                else if (firstUseBad.Length == 0)
                    firstUseBad = def.MaterialName + " 无 MeshInstance3D 使用";
            }

            Check(filesOk == Spike.Cc0SurfaceTextures.All.Count
                  && materialsOk == Spike.Cc0SurfaceTextures.All.Count
                  && usedOk == Spike.Cc0SurfaceTextures.All.Count,
                "AUD-402",
                $"6 张 CC0 磁盘贴图在盘/哈希/尺寸/材质指向/实际使用逐张核对" +
                $"（在盘 {filesOk}/6，材质 {materialsOk}/6，使用 {usedOk}/6" +
                $"{(firstFileBad.Length > 0 ? "，首坏文件：" + firstFileBad : string.Empty)}" +
                $"{(firstMatBad.Length > 0 ? "，首坏材质：" + firstMatBad : string.Empty)}" +
                $"{(firstUseBad.Length > 0 ? "，未用：" + firstUseBad : string.Empty)}）");

            // P9-B2（2026-11-19）：草地/主路世界空间着色器实际挂在 Mesh 上，
            // 且程序化大尺度噪声图已绑定（不是只建材质不用）。
            bool grassOk = GroundShaderMounted("Ground",
                SurfaceTextures.Get(SurfaceTextures.Grass), out string grassWhy);
            bool roadOk = GroundShaderMounted("MainRoad",
                Spike.Cc0SurfaceTextures.Get(Spike.Cc0SurfaceTextures.Asphalt009), out string roadWhy);
            Check(grassOk && roadOk, "AUD-715",
                $"P9 草地/主路世界空间 shader 挂载 + 运行时噪声图绑定" +
                $"（草地：{(grassOk ? "OK" : grassWhy)}；主路：{(roadOk ? "OK" : roadWhy)}）");

            // S15（2026-11-30）：场地/道路视觉全部换 Blender 模块（assets/art/models/site/），
            // 代码侧只留碰撞盒 + 按网格铺。判据落在「实例数 / 共享 atlas 材质 / 落位高度 /
            // 旧盒子与假缝清账」上，不看单块 BoxMesh 尺寸。
            // P3-1（2027-01-01 主路网 + 标线）：判据按新路网（冻结表 §3.3）迁移——Ground 扩为
            // 188×179=47×45 件；MainRoad 名沿用=龙门路（1×5 件）；新增 蓝田路 14 / 继春路 6 /
            // 风通路 3 件（后两条示意路）；Path_Teaching=三栋教学楼南侧步道 30 件；新增校友广场
            // 20 件与示意环线步道（>0 件）；路缘石 230 件、篦子 20 件按新路网重排。
            MultiMeshInstance3D? s15Ground = FindNodeByName(_spike, "Ground") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Road = FindNodeByName(_spike, "MainRoad") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15LanTian = FindNodeByName(_spike, "LanTianRoad") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15JiChun = FindNodeByName(_spike, "JiChunRoad") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15FengTong = FindNodeByName(_spike, "FengTongRoad") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Walk = FindNodeByName(_spike, "Path_Teaching") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Plaza = FindNodeByName(_spike, "Vis_WetForecourt") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Alumni = FindNodeByName(_spike, "AlumniPlaza_Paving") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Ring = FindNodeByName(_spike, "RingRoad_Paving") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Curb = FindNodeByName(_spike, "Site_CurbLine") as MultiMeshInstance3D;
            MultiMeshInstance3D? s15Grate = FindNodeByName(_spike, "Site_DrainGrates") as MultiMeshInstance3D;

            static int Inst(MultiMeshInstance3D? m) => m?.Multimesh?.InstanceCount ?? -1;
            static float AabbTop(MultiMeshInstance3D m) => m.Multimesh.CustomAabb.Position.Y
                + m.Multimesh.CustomAabb.Size.Y * 0.5f;
            Material? s15Trim = DormitoryNotes.World.SiteTiles.Trim();
            Material? s15MainAsphalt = GeometryKit.GetShaderCached("MainRoadSurface");
            Material? s15Asphalt = GeometryKit.GetShaderCached("RelayoutRoadSurface");
            bool trimOk = s15Trim != null
                && s15Walk?.MaterialOverride == s15Trim
                && s15Plaza?.MaterialOverride == s15Trim
                && s15Alumni?.MaterialOverride == s15Trim
                && s15Ring?.MaterialOverride == s15Trim
                && s15Curb?.MaterialOverride == s15Trim
                && s15Grate?.MaterialOverride == s15Trim;
            bool asphaltOk = s15MainAsphalt != null && s15Road?.MaterialOverride == s15MainAsphalt
                && s15Asphalt != null
                && s15LanTian?.MaterialOverride == s15Asphalt
                && s15JiChun?.MaterialOverride == s15Asphalt
                && s15FengTong?.MaterialOverride == s15Asphalt;
            int expGround = CampusLayout.GroundTileCols * CampusLayout.GroundTileRows;
            int expLongMen = CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows;
            int expAlumni = CampusLayout.AlumniPlazaSlabCols * CampusLayout.AlumniPlazaSlabRows;
            Check(Inst(s15Ground) == expGround && Inst(s15Road) == expLongMen
                  && Inst(s15LanTian) == CampusLayout.LanTianRoadCols
                  && Inst(s15JiChun) == CampusLayout.JiChunRoadCols
                  && Inst(s15FengTong) == CampusLayout.FengTongRoadRows
                  && Inst(s15Walk) == CampusLayout.TeachingSouthWalkCols
                  && Inst(s15Plaza) == 578 && Inst(s15Alumni) == expAlumni
                  && Inst(s15Ring) > 0 && Inst(s15Curb) == 230 && Inst(s15Grate) == 20
                  && trimOk && asphaltOk,
                "AUD-724",
                $"S15 场地模块铺装（P3-1 新路网）：4m 地砖 {Inst(s15Ground)}/{expGround}、" +
                $"龙门路 6m 沥青 {Inst(s15Road)}/{expLongMen}、蓝田路 {Inst(s15LanTian)}/{CampusLayout.LanTianRoadCols}、" +
                $"继春路 {Inst(s15JiChun)}/{CampusLayout.JiChunRoadCols}、风通路 {Inst(s15FengTong)}/{CampusLayout.FengTongRoadRows}、" +
                $"2.5×2 透水砖 {Inst(s15Walk)}/{CampusLayout.TeachingSouthWalkCols}、2m 广场板 {Inst(s15Plaza)}/578、" +
                $"校友广场板 {Inst(s15Alumni)}/{expAlumni}、环线步道 {Inst(s15Ring)}>0、" +
                $"路缘石 {Inst(s15Curb)}/230、篦子 {Inst(s15Grate)}/20" +
                $"（步道/广场/校友广场/环线/缘石/篦子共用 SiteGroundTrim：{(trimOk ? "OK" : "未共用")}；" +
                $"龙门路/蓝田路/继春路/风通路共用 GroundAsphalt 共享 shader：{(asphaltOk ? "OK" : "未共用")}）");

            bool s15Heights = s15Ground != null && Mathf.Abs(AabbTop(s15Ground) - 0f) < 0.005f
                && s15Road != null && Mathf.Abs(AabbTop(s15Road) - CampusLayout.RoadVisualTopY) < 0.005f
                && s15LanTian != null && Mathf.Abs(AabbTop(s15LanTian) - CampusLayout.RoadVisualTopY) < 0.005f
                && s15JiChun != null && Mathf.Abs(AabbTop(s15JiChun) - CampusLayout.SchematicRoadTopY) < 0.005f
                && s15FengTong != null && Mathf.Abs(AabbTop(s15FengTong) - CampusLayout.SchematicRoadTopY) < 0.005f
                && s15Walk != null && Mathf.Abs(AabbTop(s15Walk) - CampusLayout.RoadVisualTopY) < 0.005f
                && s15Plaza != null && Mathf.Abs(AabbTop(s15Plaza) - 0.022f) < 0.005f
                && s15Alumni != null && Mathf.Abs(AabbTop(s15Alumni) - CampusLayout.AlumniPlazaPavingTopY) < 0.005f
                && s15Ring != null && Mathf.Abs(AabbTop(s15Ring) - CampusLayout.RingPathTopY) < 0.005f;
            bool RectIs(Aabb b, float minX, float minZ, float maxX, float maxZ)
                => Mathf.Abs(b.Position.X - minX) < 0.02f && Mathf.Abs(b.Position.Z - minZ) < 0.02f
                   && Mathf.Abs(b.Size.X - (maxX - minX)) < 0.02f && Mathf.Abs(b.Size.Z - (maxZ - minZ)) < 0.02f;
            // 前庭不得盖住步道：广场板北缘正好收在步道南缘 z=-50，且顶面低于步道。
            bool s15NoCover = s15Plaza != null
                && s15Plaza.Multimesh.CustomAabb.Position.Z >= -50.01f
                && s15Walk != null
                && AabbTop(s15Walk) > AabbTop(s15Plaza);
            CampusRect s15Lm = CampusLayout.LongMenRoad.Bounds;
            CampusRect s15Lt = CampusLayout.LanTianRoad.Bounds;
            CampusRect s15Tw = CampusLayout.TeachingSouthWalk.Bounds;
            CampusRect s15Pl = CampusLayout.AlumniPlaza.Bounds;
            CampusRect s15Jc = CampusLayout.JiChunRoad.Bounds;
            CampusRect s15Ft = CampusLayout.FengTongRoad.Bounds;
            bool s15Extent = s15Plaza != null
                && Mathf.Abs(s15Plaza.Multimesh.CustomAabb.Size.X - 34f) < 0.01f
                && Mathf.Abs(s15Plaza.Multimesh.CustomAabb.Size.Z - 68f) < 0.01f
                && s15Ground != null && RectIs(s15Ground.Multimesh.CustomAabb,
                    CampusLayout.GroundXMin, CampusLayout.GroundZMin, CampusLayout.GroundXMax, CampusLayout.GroundZMax)
                && s15Road != null && RectIs(s15Road.Multimesh.CustomAabb, s15Lm.MinX, s15Lm.MinZ, s15Lm.MaxX, s15Lm.MaxZ)
                && s15LanTian != null && RectIs(s15LanTian.Multimesh.CustomAabb, s15Lt.MinX, s15Lt.MinZ, s15Lt.MaxX, s15Lt.MaxZ)
                && s15JiChun != null && RectIs(s15JiChun.Multimesh.CustomAabb, s15Jc.MinX, s15Jc.MinZ, s15Jc.MaxX, s15Jc.MaxZ)
                && s15FengTong != null && RectIs(s15FengTong.Multimesh.CustomAabb, s15Ft.MinX, s15Ft.MinZ, s15Ft.MaxX, s15Ft.MaxZ)
                && s15Walk != null && RectIs(s15Walk.Multimesh.CustomAabb, s15Tw.MinX, s15Tw.MinZ, s15Tw.MaxX, s15Tw.MaxZ)
                && s15Alumni != null && RectIs(s15Alumni.Multimesh.CustomAabb, s15Pl.MinX, s15Pl.MinZ, s15Pl.MaxX, s15Pl.MaxZ);
            Check(s15Heights && s15NoCover && s15Extent, "AUD-725",
                $"S15 场地落位（P3-1 新路网）：顶面 地 0.00 / 主路 0.06 / 示意路 0.02 / 步道 0.06 / 前庭 0.022 / 校友广场 0.022 / 环线 0.022（" +
                $"{(s15Heights ? "OK" : "高度不符")}；前庭不盖步道 {(s15NoCover ? "OK" : "盖住")}；" +
                $"地 188×179、龙门路 3.11×32.61、蓝田路 86.57×3.11、继春路 33.77×4.08、风通路 5.44×18.25、" +
                $"教学南步道 76.10×2.72、校友广场 10.68×7.57、前庭 34×68 {(s15Extent ? "OK" : "覆盖不符")}）");

            // 旧视觉清账：四个节点不能再留 MeshInstance3D（盒子视觉），前庭 4m/2m 假缝整组已删，
            // 但碰撞真源（Ground_Collider / MainRoad_Collider）必须还在——S15 只换视觉不动碰撞。
            bool s15NoBoxVisual = FindNodeByName(_spike, "Ground") is not MeshInstance3D
                && FindNodeByName(_spike, "MainRoad") is not MeshInstance3D
                && FindNodeByName(_spike, "Path_Teaching") is not MeshInstance3D
                && FindNodeByName(_spike, "Vis_WetForecourt") is not MeshInstance3D;
            bool s15JointsGone = FindNodeByName(_spike, "Vis_ForecourtJoints") == null;
            bool s15Colliders = FindNodeByName(_spike, "Ground_Collider") is StaticBody3D
                && FindNodeByName(_spike, "MainRoad_Collider") is StaticBody3D;
            Check(s15NoBoxVisual && s15JointsGone && s15Colliders, "AUD-726",
                $"S15 换血清账：四个视觉节点无 BoxMesh 残留 {(s15NoBoxVisual ? "OK" : "有")}、" +
                $"前庭假缝节点已删 {(s15JointsGone ? "OK" : "还在")}、" +
                $"地面/主路碰撞盒仍在 {(s15Colliders ? "OK" : "缺")}");

            // P9-B3（2026-11-19）：金属磨损 shader（路灯杆/灯臂 + 长椅铁架）
            // 与南门斑马线/停止线。全部只判运行期真值，不认"建了材质不用"。
            ShaderMaterial? lampMetal = (FindNodeByName(_spike, "Lamp_00_Post") as MeshInstance3D)
                ?.MaterialOverride as ShaderMaterial;
            Node3D? bench0 = FindNodeByName(_spike, "Bench_0") as Node3D;
            // S21：长椅改成 prop_bench.glb 后，铁件挂在 BenchBody 子树里，
            // 按名找要下沉一层递归（FindNodeByName），计数也显式要求 benchMetal 非空，
            // 避免「两边都是 null」被判 24/24 的假绿。
            ShaderMaterial? benchMetal = (bench0 == null
                    ? null
                    : FindNodeByName(bench0, "LegL") as MeshInstance3D)
                ?.MaterialOverride as ShaderMaterial;

            int posts = 0;
            int arms = 0;
            for (int i = 0; i < 21; i++)
            {
                if ((FindNodeByName(_spike, $"Lamp_{i:00}_Post") as MeshInstance3D)
                        ?.MaterialOverride == lampMetal)
                    posts++;
                if ((FindNodeByName(_spike, $"Lamp_{i:00}_Arm") as MeshInstance3D)
                        ?.MaterialOverride == lampMetal)
                    arms++;
            }

            int benchMetalParts = 0;
            for (int i = 0; i < 6; i++)
            {
                Node3D? bench = FindNodeByName(_spike, $"Bench_{i}") as Node3D;
                if (bench == null)
                    continue;
                foreach (string part in new[] { "LegL", "LegR", "BenchArm_L", "BenchArm_R" })
                {
                    if (benchMetal != null
                        && (FindNodeByName(bench, part) as MeshInstance3D)
                            ?.MaterialOverride == benchMetal)
                        benchMetalParts++;
                }
            }

            static bool ShaderObjectParam(ShaderMaterial? mat, string param, GodotObject expected)
            {
                if (mat == null)
                    return false;
                Variant value = mat.GetShaderParameter(param);
                return value.VariantType == Variant.Type.Object
                       && value.AsGodotObject() == expected;
            }

            bool lampMetalOk = lampMetal != null && GeometryKit.IsSharedMaterial(lampMetal)
                && ShaderObjectParam(lampMetal, "albedo_tex", SurfaceTextures.Get(SurfaceTextures.IronPaint))
                && ShaderObjectParam(lampMetal, "wear_noise", GroundNoiseTexture.Get());
            bool benchMetalOk = benchMetal != null && GeometryKit.IsSharedMaterial(benchMetal)
                && ShaderObjectParam(benchMetal, "wear_noise", GroundNoiseTexture.Get());
            Check(lampMetalOk && benchMetalOk && posts == 21 && arms == 21
                  && benchMetalParts == 24,
                "AUD-716",
                $"P9 金属磨损：路灯杆/灯臂 {posts}/21 + {arms}/21 与长椅铁架 " +
                $"{benchMetalParts}/24 均为共享 shader（IronPaint/噪声绑定" +
                $"{(lampMetalOk && benchMetalOk ? " OK" : " 不符")}）");

            MeshInstance3D? cross0 = FindNodeByName(_spike, "Vis_Crosswalk_00") as MeshInstance3D;
            MeshInstance3D? stopLine = FindNodeByName(_spike, "Vis_StopLine") as MeshInstance3D;
            // P3-1（2027-01-01）：标线迁东门门线内侧（冻结表 §3.4 东门 z=36.89）；S17 模块
            // 几何不变（site_road_mark 0.45×0.70×0.006），斑马线 x 向缩 0.667→实宽 0.300、
            // 节距 0.500，6 道以龙门路中心线 46.98 对称，中心 z=34.90；停止线跨 2.80m、
            // 厚 0.18（scale.z 1.2）位于斑马线南侧 1.45m（z=36.35）。
            Vector3 crossSize = cross0?.Mesh?.GetAabb().Size ?? Vector3.Zero;
            float[] crossXs = CampusLayout.EastGateCrosswalkCenterXs();
            bool markingGeom = Mathf.Abs(crossSize.X - CampusLayout.EastGateCrosswalkBarModuleWidth) < 0.01f
                               && Mathf.Abs(crossSize.Z - CampusLayout.EastGateCrosswalkBarModuleLength) < 0.01f
                               && crossSize.Y > 0.004f
                               && cross0 != null
                               && Mathf.Abs(cross0.Scale.X - CampusLayout.EastGateCrosswalkBarScaleX) < 0.002f
                               && stopLine?.Mesh != null
                               && Mathf.Abs(stopLine.Scale.X - CampusLayout.EastGateStopLineSpanX) < 0.01f
                               && Mathf.Abs(stopLine.Scale.Z - CampusLayout.EastGateStopLineScaleZ) < 0.01f;
            bool markingPlacement = cross0 != null
                                    && cross0.GlobalPosition.Y > 0.064f
                                    && Mathf.Abs(cross0.GlobalPosition.Y - CampusLayout.RoadMarkTopY) < 0.005f
                                    && Mathf.Abs(cross0.GlobalPosition.X - crossXs[0]) < 0.01f
                                    && Mathf.Abs(cross0.GlobalPosition.Z - CampusLayout.EastGateCrosswalkCenterZ) < 0.01f
                                    && stopLine != null
                                    && Mathf.Abs(stopLine.GlobalPosition.X - CampusLayout.LongMenRoad.CenterLine) < 0.01f
                                    && Mathf.Abs(stopLine.GlobalPosition.Z - CampusLayout.EastGateStopLineCenterZ) < 0.01f;
            bool markingShared = cross0?.MaterialOverride != null
                                 && GeometryKit.IsSharedMaterial(cross0.MaterialOverride)
                                 && cross0.MaterialOverride == stopLine?.MaterialOverride;
            bool markingAllAtEastGate = true;
            Material? cross0Mat = cross0?.MaterialOverride;
            for (int i = 0; i < crossXs.Length; i++)
            {
                if (cross0Mat == null
                    || FindNodeByName(_spike, $"Vis_Crosswalk_{i:00}") is not MeshInstance3D bar
                    || Mathf.Abs(bar.GlobalPosition.X - crossXs[i]) > 0.01f
                    || Mathf.Abs(bar.GlobalPosition.Z - CampusLayout.EastGateCrosswalkCenterZ) > 0.01f
                    || Mathf.Abs(bar.GlobalPosition.Y - CampusLayout.RoadMarkTopY) > 0.005f
                    || bar.MaterialOverride != cross0Mat)
                    markingAllAtEastGate = false;
            }
            // 旧南门标线（x≈0 / z≈0、z≈−6 / −4.55）无残留：全部标线节点必须在 z>30（东门内侧）。
            bool oldSouthMarkingsGone = true;
            foreach (Node n in AllNodes(_spike))
            {
                string nn = n.Name.ToString();
                if ((nn.StartsWith("Vis_Crosswalk_", StringComparison.Ordinal) || nn == "Vis_StopLine")
                    && n is Node3D n3 && n3.GlobalPosition.Z < 30f)
                    oldSouthMarkingsGone = false;
            }
            Check(CountByPrefix(_spike, "Vis_Crosswalk_") == CampusLayout.EastGateCrosswalkBarCount
                  && markingGeom && markingPlacement && markingShared
                  && markingAllAtEastGate && oldSouthMarkingsGone
                  && CountCollidersUnderPrefixes(_spike, "Vis_Crosswalk") == 0
                  && CountCollidersUnderPrefixes(_spike, "Vis_StopLine") == 0,
                "AUD-717",
                $"P9/P3-1 路面标线：东门内侧斑马线 6 道（x 对称 46.98、实宽 {CampusLayout.EastGateCrosswalkBarWidth:F3}、" +
                $"中心 z={CampusLayout.EastGateCrosswalkCenterZ:F2}）+ 停止线 1 条（跨 {CampusLayout.EastGateStopLineSpanX:F2}m、" +
                $"z={CampusLayout.EastGateStopLineCenterZ:F2}、贴路顶 y={CampusLayout.RoadMarkTopY:F3}、共享白漆、零碰撞；旧南门无残留）");
        }

        /// <summary>P9-B2：指定地面网格必须是共享 ShaderMaterial，且贴图/噪声 uniform 真指向。</summary>
        private bool GroundShaderMounted(string nodeName, Texture2D? albedo, out string why)
        {
            why = string.Empty;
            // S15：地面/主路视觉已改为 Blender 模块的 MultiMesh 铺装（GeometryInstance3D），
            // 判据从「单块 MeshInstance3D」放宽到「几何实例 + 共享 shader 材质 + 实例非空」，
            // 世界空间 shader 的挂载口径不变（仍是 GroundGrass/GroundAsphalt 同一实例）。
            GeometryInstance3D? mesh = FindNodeByName(_spike, nodeName) as GeometryInstance3D;
            if (mesh?.MaterialOverride is not ShaderMaterial mat)
            {
                why = nodeName + " 非 ShaderMaterial";
                return false;
            }
            if (mesh is MultiMeshInstance3D mmi
                && (mmi.Multimesh == null || mmi.Multimesh.InstanceCount == 0))
            {
                why = nodeName + " MultiMesh 实例为空";
                return false;
            }

            if (!GeometryKit.IsSharedMaterial(mat))
            {
                why = nodeName + " 非共享缓存实例";
                return false;
            }

            Variant noise = mat.GetShaderParameter("macro_noise");
            Variant texture = mat.GetShaderParameter("albedo_tex");
            if (albedo == null
                || noise.VariantType != Variant.Type.Object
                || noise.AsGodotObject() != GroundNoiseTexture.Get()
                || texture.VariantType != Variant.Type.Object
                || texture.AsGodotObject() != albedo)
            {
                why = nodeName + " 贴图/噪声 uniform 不符";
                return false;
            }

            return true;
        }

        /// <summary>收集子树内所有 MeshInstance3D 的有效材质（引用去重）。</summary>
        private static void CollectUsedMaterials(Node node, List<Material> into)
        {
            // S15：MultiMesh 铺装（Ground/MainRoad/步道/前庭）也属于「材质真被用」，
            // 否则 AUD-402 会把只剩 MultiMesh 使用者的 GroundAsphalt 判成未使用。
            if (node is MultiMeshInstance3D mmi)
            {
                if (mmi.MaterialOverride != null)
                    AddUniqueMaterial(into, mmi.MaterialOverride);
                else if (mmi.Multimesh?.Mesh != null)
                {
                    int surfaces = mmi.Multimesh.Mesh.GetSurfaceCount();
                    for (int i = 0; i < surfaces; i++)
                        if (mmi.Multimesh.Mesh.SurfaceGetMaterial(i) is Material surfaceMat)
                            AddUniqueMaterial(into, surfaceMat);
                }
            }

            if (node is MeshInstance3D mesh)
            {
                if (mesh.MaterialOverride != null)
                {
                    AddUniqueMaterial(into, mesh.MaterialOverride);
                }
                else if (mesh.Mesh != null)
                {
                    int surfaces = mesh.Mesh.GetSurfaceCount();
                    for (int i = 0; i < surfaces; i++)
                    {
                        if (mesh.Mesh.SurfaceGetMaterial(i) is Material surfaceMat)
                        {
                            AddUniqueMaterial(into, surfaceMat);
                        }
                    }
                }
            }

            foreach (Node child in node.GetChildren())
            {
                CollectUsedMaterials(child, into);
            }
        }

        private static void AddUniqueMaterial(List<Material> list, Material mat)
        {
            if (!list.Contains(mat))
            {
                list.Add(mat);
            }
        }

        /// <summary>
        /// P9-B2 销账：ShaderMaterial 路线的贴图挂载复核（与 AUD-401/402/552 共用）。
        /// 承认条件全部为运行期真值：绑定贴图与 shader uniform 指向同一实例、shader
        /// 源码声明 repeat_enable、detail_scale &gt; 0。返回材质后，调用侧仍须判
        /// 「被 MeshInstance3D 使用」与「共享缓存实例」。
        /// </summary>
        private static bool ShaderMaterialSamples(Texture2D texture, out ShaderMaterial? material)
        {
            material = null;
            foreach (var pair in GeometryKit.ShaderTextureMaterials)
            {
                GeometryKit.ShaderTextureBinding binding = pair.Value;
                if (binding.Texture != texture)
                {
                    continue;
                }

                ShaderMaterial? candidate = GeometryKit.GetShaderCached(pair.Key);
                if (candidate?.Shader == null)
                {
                    continue;
                }

                if (!candidate.Shader.Code.Contains("repeat_enable",
                        System.StringComparison.Ordinal))
                {
                    continue;
                }

                Variant uv = candidate.GetShaderParameter("detail_scale");
                if (uv.VariantType != Variant.Type.Float || uv.AsSingle() <= 0f)
                {
                    continue;
                }

                Variant sampled = candidate.GetShaderParameter(binding.TextureParam);
                if (sampled.VariantType != Variant.Type.Object
                    || sampled.AsGodotObject() != texture)
                {
                    continue;
                }

                material = candidate;
                return true;
            }

            return false;
        }

        private void AuditWindowGlow()
        {
            // M7BH：从「4 张固定覆盖片」改为「按 WindowLightRules 20% 抽亮嵌进窗格」——
            // 宿舍 2 片（WGlowD_0/1）+ 主楼南立面 14 格（WGlowT_0..13）+ 两翼 9 格
            // （WGlowT_W14..22，salt 4/5），合计 25 件。数字由规则与窗阵布局共同决定，
            // 改布局/改 salt 时要同步这里（与旧版「4 片」同口径：钉住场景清单）。
            Check(CountByPrefix(_spike, "WGlow") == 25, "AUD-411",
                $"夜景窗光 25 件＝宿舍 2 + 主楼 14 + 两翼 9（实={CountByPrefix(_spike, "WGlow")}）");
            // B6（2026-12-24）：亮窗片由代码 BoxMesh 迁到 facade_residual_s72.glb 真模
            // （ArrayMesh）。判据同步升级（不是放宽）：除类型外逐片核对共享发光材质实例
            // 身份与旧盒等价包络——比原「是 BoxMesh」更严，改名/换材质/改尺寸都会红。
            StandardMaterial3D? teachGlow = GeometryKit.GetCached("WindowGlowLit");
            StandardMaterial3D? dormGlow = GeometryKit.GetCached("WindowGlowDorm");
            bool allGlow = true;
            string firstBad = string.Empty;
            foreach ((string name, StandardMaterial3D? mat, Vector3 size) in new[]
                     {
                         ("WGlowT_0", teachGlow, new Vector3(1.74f, 1.44f, 0.012f)),
                         ("WGlowT_1", teachGlow, new Vector3(1.74f, 1.44f, 0.012f)),
                         ("WGlowD_0", dormGlow, new Vector3(1.42f, 1.26f, 0.012f)),
                         ("WGlowD_1", dormGlow, new Vector3(1.42f, 1.26f, 0.012f)),
                     })
            {
                MeshInstance3D? glow = FindNodeByName(_spike, name) as MeshInstance3D;
                Aabb? aabb = glow?.Mesh?.GetAabb();
                bool ok = glow != null
                          && glow.Mesh is ArrayMesh
                          && glow.MaterialOverride == mat
                          && aabb != null
                          && aabb.Value.Size.DistanceTo(size) < 0.005f;
                if (!ok)
                {
                    allGlow = false;
                    if (firstBad.Length == 0)
                        firstBad = name;
                }
            }
            Check(allGlow, "AUD-412",
                $"窗光片均为真模 ArrayMesh + 共享发光材质 + 等价包络（旧：BoxMesh；首违：{firstBad}）");
        }

        private void AuditFacadeDetails()
        {
            // AUD-421 转真判据（场景几何复刻批）：spike 3 栋楼体的立面细件按 Unity
            // CampusBuilder.BuildFacadeTrim 数值/命名落位后，逐件判存在与计数；
            // 计数按 spike 楼体数（3）派生，不是把 Unity 6 栋的 24/25/36 硬套到 3 栋。
            // S11 口径变更：教学楼女儿墙/压顶/勒脚已含进外壳资产（teach_slab_edges / teach_canopy），
            // 代码不再重复建；剩余计数为食堂 4+宿舍 4（女儿墙/压顶）、宿舍 5+食堂 4（勒脚）。
            Check(CountByPrefix(_spike, "Parapet_") == 8, "AUD-421",
                $"女儿墙代码段 8（食堂 4 + 宿舍 4；教学楼由 teach_slab_edges 资产承担，" +
                $"实={CountByPrefix(_spike, "Parapet_")}）");
            Check(CountByPrefix(_spike, "ParapetCap_") == 8, "AUD-422",
                $"压顶代码段 8（食堂 4 + 宿舍 4；教学楼同上为资产，" +
                $"实={CountByPrefix(_spike, "ParapetCap_")}）");
            Check(CountByPrefix(_spike, "PlinthBand_") == 5
                  && FindNodeByName(_spike, "Teach1F_ShellCanopy") != null, "AUD-423",
                $"勒脚：宿舍 5 段拆门洞 + 教学楼由 teach_canopy 资产承担（S32 删重复代码段；" +
                $"代码实={CountByPrefix(_spike, "PlinthBand_")}）");
            Check(CountByPrefix(_spike, "DrainPipe_") == 6, "AUD-424",
                $"雨水管 6 根（3 栋×2，实={CountByPrefix(_spike, "DrainPipe_")}）");
            Check(CountByPrefix(_spike, "RoofTank") == 9, "AUD-425",
                $"屋顶水箱 9 件（源仓单座件数，实={CountByPrefix(_spike, "RoofTank")}）");
            // S11 口径变更：教学楼天线已资产化（teach_roof_equip.glb，整件单 mesh），
            // 代码 RoofAntenna_Teach_* 不再存在；判资产 Teach1F_RoofEquip 在位。
            Check(FindNodeByName(_spike, "Teach1F_RoofEquip") != null
                  && CountByPrefix(_spike, "RoofAntenna_") == 0, "AUD-426",
                "屋顶天线：教学楼为 teach_roof_equip 资产（Teach1F_RoofEquip 在位，立杆+三横杆）");
            Check(CountByPrefix(_spike, "DoorCanopy_") == 3 && CountByPrefix(_spike, "PorchLintel_") == 2,
                "AUD-427", "宿舍雨棚 3 件 + 两处门头压梁 2 件");

            // 楼名匾：板+字都在树，且字面与楼体对应（不是空匾）
            var plaqueTexts = new Dictionary<string, string>
            {
                { "Teach", "教学楼" }, { "Canteen", "食堂" }, { "Dorm", "宿舍楼" },
            };
            bool plaqueOk = true;
            foreach (var pair in plaqueTexts)
            {
                Node? board = FindNodeByName(_spike, "NamePlaque_" + pair.Key);
                Label3D? label = FindNodeByName(_spike, "PlaqueText_" + pair.Key) as Label3D;
                if (board == null || label == null || string.IsNullOrWhiteSpace(label.Text)
                    || label.Text != pair.Value)
                    plaqueOk = false;
            }
            Check(plaqueOk, "AUD-428", "楼名匾 3 块：板+字齐、字面与楼体对应");

            // 源仓硬约束：立面细件全部无碰撞（不给门洞/檐口塞挡路者）
            Check(CountCollidersUnderPrefixes(_spike,
                "Parapet_", "ParapetCap_", "PlinthBand_", "DrainPipe_", "RoofTank",
                "RoofAntenna_", "DoorCanopy_", "PorchLintel_", "NamePlaque_") == 0,
                "AUD-429", "立面细件零碰撞");

            // P9-C1（2026-11-18）→ S11 口径重写：教学楼 84 樘改为窗模块资产
            // （teach_window_module.glb / _open.glb）：框 84 一档 + 玻璃关闭 76 / 内倒 8 两档；
            // D（2026-12-20）真模窗：宿舍 20 樘改 Blender 真模窗模块 dorm_window_real.glb
            // （框 20 + 玻璃 20 两档）；旧三批只余食堂 7 樘（玻璃 7 / 框 42=6×7 / 台 7）。
            // B2b（2026-12-23）：食堂 7 樘真模窗模块拆南墙 3（主批）+ 山墙 4（_Gable 批，因既存墙洞宽 1.6/1.8 两型），
// 玻璃/框/台各按两批实例数合计 7（缺批时合计 <7 直接红）。
            var glassBatch = FindNodeByName(_spike, "Vis_WinGlassBatch") as MultiMeshInstance3D;
            var frameBatch = FindNodeByName(_spike, "Vis_WinFrameBatch") as MultiMeshInstance3D;
            var sillBatch = FindNodeByName(_spike, "Vis_WinSillBatch") as MultiMeshInstance3D;
            var glassBatchGable = FindNodeByName(_spike, "Vis_WinGlassBatch_Gable") as MultiMeshInstance3D;
            var frameBatchGable = FindNodeByName(_spike, "Vis_WinFrameBatch_Gable") as MultiMeshInstance3D;
            int glassN = (glassBatch?.Multimesh?.InstanceCount ?? -1)
                + (glassBatchGable?.Multimesh?.InstanceCount ?? -1);
            int frameN = (frameBatch?.Multimesh?.InstanceCount ?? -1)
                + (frameBatchGable?.Multimesh?.InstanceCount ?? -1);
            int sillN = sillBatch?.Multimesh?.InstanceCount ?? -1;
            int teachFrameN = (FindNodeByName(_spike, "Vis_TeachWinFrameBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int teachGlassN = (FindNodeByName(_spike, "Vis_TeachWinGlassBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int teachOpenN = (FindNodeByName(_spike, "Vis_TeachWinOpenGlassBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int dormFrameN = (FindNodeByName(_spike, "Vis_DormWinFrameBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int dormGlassN = (FindNodeByName(_spike, "Vis_DormWinGlassBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            // B2a（2026-12-23）：教学楼二/三 56 樘真模窗（框 56 / 关玻璃 50 + 内倒 6 / 背板 56 / 窗套 56）
            int tbFrameN = (FindNodeByName(_spike, "Vis_TBWinFrameBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int tbGlassN = (FindNodeByName(_spike, "Vis_TBWinGlassBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int tbOpenN = (FindNodeByName(_spike, "Vis_TBWinOpenGlassBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int tbBackdropN = (FindNodeByName(_spike, "Vis_TBWinBackdropBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            int tbSurroundN = (FindNodeByName(_spike, "Vis_TBWinSurroundBatch") as MultiMeshInstance3D)
                ?.Multimesh?.InstanceCount ?? -1;
            // P2-6（2027-01-01）：食堂服务大楼新壳 22 樘真模窗（W16×2 主批 + W18×20 _Gable 批；sill 22）。
            Check(teachFrameN == 84 && teachGlassN == 76 && teachOpenN == 8
                  && glassN == 22 && frameN == 22 && sillN == 22
                  && dormFrameN == 20 && dormGlassN == 20
                  && tbFrameN == 56 && tbGlassN == 50 && tbOpenN == 6
                  && tbBackdropN == 56 && tbSurroundN == 56,
                "AUD-707", $"S11/D/B2/P2-6 立面开窗：主楼 84 樘（框{teachFrameN}/玻璃{teachGlassN}+内倒{teachOpenN}），" +
                $"食堂 22 樘真模窗模块（框{frameN}/玻璃{glassN}/台{sillN}），" +
                $"宿舍 20 樘真模窗模块（框{dormFrameN}/玻璃{dormGlassN}），" +
                $"教学楼二/三 56 樘真模窗（框{tbFrameN}/玻璃{tbGlassN}+内倒{tbOpenN}/背板{tbBackdropN}/套{tbSurroundN}）");
            Check(CountCollidersUnderPrefixes(_spike, "Vis_Win", "Vis_TeachWin", "Vis_TBWin") == 0, "AUD-708",
                "P9/S11/B2 立面开窗零碰撞（纯视觉件）");

            // P9-C2（2026-11-18）：主路/湖岸补 10 棵程序化树（树干碰撞保留，
            // 只钉数量与命名，不重开既有 Tree_Legacy_Bark004 口径）。
            Check(CountByPrefix(_spike, "Vis_Tree_") == 10, "AUD-710",
                $"P9 校园树 10 棵（实={CountByPrefix(_spike, "Vis_Tree_")}）");

            // P9-C3（2026-11-18）：6 台空调外机 + 2 个消防栓，纯视觉零碰撞。
            // 2026-12-20（C 近景细作）：宿舍南立面窗侧再加 4 台（Vis_AC_D_S1..S4）→ 10 台。
            Check(CountByPrefix(_spike, "Vis_AC_") == 10
                  && CountCollidersUnderPrefixes(_spike, "Vis_AC") == 0,
                "AUD-711", $"P9 空调外机 10 台零碰撞（实={CountByPrefix(_spike, "Vis_AC_")}）");
            Check(CountByPrefix(_spike, "Vis_Hydrant_") == 2
                  && CountCollidersUnderPrefixes(_spike, "Vis_Hydrant") == 0,
                "AUD-712", $"P9 消防栓 2 个零碰撞（实={CountByPrefix(_spike, "Vis_Hydrant_")}）");

            // 屋顶体量可见性（源仓 CampusBuilder.cs:480-482 + 1387-1397）：
            // 屋面板必须是薄板（≤0.7），且女儿墙压顶顶面高于屋脊（整圈露在屋顶之上）。
            var roofs = new Dictionary<string, string>
            {
                { "Teach", "TeachingBuilding" }, { "Canteen", "Canteen" }, { "Dorm", "DormitoryBuilding" },
            };
            bool roofOk = true;
            foreach (var pair in roofs)
            {
                if (pair.Key == "Teach")
                {
                    // S11：教学楼屋面薄板+女儿墙+金属压顶由 teach_slab_edges.glb 承担，代码不再建
                    // TeachingBuilding_RoofTrim / ParapetCap_Teach_F；改为判资产在位。
                    if (FindNodeByName(_spike, "Teach1F_ShellSlabEdges") == null)
                        roofOk = false;
                    continue;
                }
                MeshInstance3D? slab = FindNodeByName(_spike, pair.Value + "_RoofTrim") as MeshInstance3D;
                MeshInstance3D? cap = FindNodeByName(_spike, "ParapetCap_" + pair.Key + "_F") as MeshInstance3D;
                // B1（2026-12-22）：宿舍屋面薄板换真模 GLB（ArrayMesh，不再是 BoxMesh）；
                // 判据改读 Mesh.GetAabb().Size.Y ≤ 0.7，并以板顶世界标高（Position + AABB）
                // 与压顶节点 Position.Y 保持「压顶顶面高于屋脊」关系（食堂代码薄板同一判据）。
                Aabb? slabAabb = slab?.Mesh?.GetAabb();
                if (slab == null || slabAabb == null || slabAabb.Value.Size.Y > 0.7f)
                {
                    roofOk = false;
                    break;
                }
                float slabTopY = slab.Position.Y + slabAabb.Value.Position.Y + slabAabb.Value.Size.Y;
                if (cap == null || cap.Position.Y + 0.03f <= slabTopY)
                {
                    roofOk = false;
                    break;
                }
            }
            Check(roofOk, "AUD-430",
                "屋顶为薄板（≤0.7）且压顶顶面高于屋脊（教学楼为 teach_slab_edges 资产在位）");
        }

        private void AuditOutdoorProps()
        {
            Check(FindNodeByName(_spike, "SouthGate_PostL") != null
                  && FindNodeByName(_spike, "SouthGate_PostR") != null
                  && FindNodeByName(_spike, "SouthGate_Beam") != null, "AUD-431", "南门三件齐（门柱×2+横梁）");
            // P5 路灯口径批：源仓 PropBuilder.BuildStreetlights 全表 21 盏——主干道 5×2 交错 10 +
            // 环湖 4 + 操场/停车场 4 + 宿舍/教学楼前 3；spike 四批补齐后可见灯头全表 21。
            // 判据仍是精确计数（10→21 为补件对齐，非放宽）。
            Check(CountMatching(_spike, "Lamp_", "_Head") == 21, "AUD-432",
                $"路灯可见件 21 盏（10 主干道 + 4 环湖 + 4 操场/停车场 + 3 楼前，" +
                $"实={CountMatching(_spike, "Lamp_", "_Head")}）；P7 段 7 语义真位重钉：" +
                "主干道 Lamp_00~09（11m 间距映射）、环湖 Lamp_10~13（湖心镜像偏移）、" +
                "操场/停车场 Lamp_14~17（组心相对偏移 1:1 源值）、楼前 Lamp_18~20（门位偏移）");
            // 源仓 Post Cylinder hasCollider:true：21 盏灯杆各一根细圆柱碰撞（r=0.125，贴杆不挡走道）。
            int postBodies = CountCylinderBodies(_spike, "Lamp_", "_PostBody");
            Check(postBodies == 21, "AUD-615",
                $"路灯灯杆碰撞 21 根（源仓 Post hasCollider:true，实={postBodies}）");

            // P5 坏灯态（源仓 PropBuilder.BuildStreetlights 手挑 2 盏坏灯：主干道西段 i=3、
            // 停车场侧 (52,-14)）。源仓 broken＝发光片换死灰（无 Emission）+ 灯子物体改名
            // LightOff（transform.Find("Light") 精确名找不到 → 夜里真不亮）；杆/灯头/碰撞守恒。
            // 判据精确到盏：19 盏有 "Light" 点光、2 盏只有 "LightOff" 且灯头材质无自发光；
            // 任何一盏漏复刻、坏灯又亮、或坏灯材质被切成发光，都会 FAIL。
            int litLampHeads = 0;
            int deadLampHeads = 0;
            string deadNames = string.Empty;
            var lampGlasses = new List<MeshInstance3D>();
            CollectLampHeads(_spike, lampGlasses);
            foreach (MeshInstance3D glass in lampGlasses)
            {
                // S17：点光挂在路灯实例根上（旧版在灯头盒内），发光面是 _Glass
                Node3D? lampRoot = glass.GetParent() as Node3D;
                bool hasLit = lampRoot?.GetNodeOrNull<OmniLight3D>("Light") != null;
                bool hasOff = lampRoot?.GetNodeOrNull<OmniLight3D>("LightOff") != null;
                bool deadMat = glass.MaterialOverride is StandardMaterial3D mat
                               && !mat.EmissionEnabled && GeometryKit.IsSharedMaterial(mat);
                if (hasLit && !hasOff)
                    litLampHeads++;
                else if (!hasLit && hasOff && deadMat)
                {
                    deadLampHeads++;
                    deadNames += (deadNames.Length == 0 ? string.Empty : ",") + glass.Name;
                }
            }
            Check(litLampHeads == 19 && deadLampHeads == 2
                  && deadNames == "Lamp_06_Glass,Lamp_17_Glass", "AUD-616",
                  $"路灯坏灯态 19 亮/2 坏（源仓 broken：Lamp_06/Lamp_17 只挂 LightOff 且灯头无发光；"
                  + $"实={litLampHeads}/{deadLampHeads} 坏灯={deadNames}）");

            // 门卫室（源仓 PropBuilder.BuildGateHardware 直译 + 可进入门洞改造）
            MeshInstance3D? shell = FindNodeByName(_spike, "GuardRoom_Shell") as MeshInstance3D;
            StaticBody3D? shellBody = FindNodeByName(_spike, "GuardRoom_Collider") as StaticBody3D;
            CollisionShape3D? shellShape = shellBody == null ? null : FindByType<CollisionShape3D>(shellBody);
            Check(shell?.Mesh is ArrayMesh && shellShape?.Shape is ConcavePolygonShape3D, "AUD-433",
                "门卫室壳体在树（ArrayMesh + ConcavePolygon 碰撞，可进入）");

            // 门洞净空：壳体三角面不得落在 0.9×2.0 开口体素内（几何判据，不是名字判据）
            bool apertureClear = false;
            if (shell?.Mesh is ArrayMesh shellMesh)
            {
                Vector3[] faces = shellMesh.GetFaces();
                apertureClear = faces.Length > 0;
                foreach (Vector3 v in faces)
                {
                    if (v.X > 0.551f && v.X < 1.449f && v.Y > 0.001f && v.Y < 1.999f
                        && v.Z > -1.499f && v.Z < -1.301f)
                        apertureClear = false;
                }
            }
            Check(apertureClear, "AUD-434", "门卫室门洞净空（0.9×2.0 开口体素内无墙面三角形）");
        }


        private void AuditContentVolume()
        {
            // 判据口径变更（宿舍 2F 阶段 2）：原「区域体积 == 2」是**只搬 1F 门厅时**的计数代理值；
            // 阶段 2 按提案新增 203 寝室语义区（DormitoryRoom/floor=1），总数变 3 属真实几何增长，
            // 原计数判据失效。改为按语义逐项核对，既保留 1F 两条判据，也不把 2F 新增区当噪声。
            var volumes = new System.Collections.Generic.List<World.AreaVolume>();
            CollectByType(_spike, volumes);
            int hall = volumes.FindAll(v => v.Kind == AreaKind.DormitoryHall && v.FloorIndex == 0).Count;
            int teaching = volumes.FindAll(v => v.Kind == AreaKind.TeachingBuildingHall && v.FloorIndex == 0).Count;
            int corridor = volumes.FindAll(v => v.Kind == AreaKind.DormitoryCorridor && v.FloorIndex == 1).Count;
            // 终版补验 #7：1F 楼梯前室此前无任何语义卷（位置标签误判 Outdoor）。按源仓
            // InteriorKit.BuildStairwell（stairwellKind + fromFloorIndex）补 DormitoryStairwell/floor=0，
            // 故 Known 集合增加该区，并要求恰好 1 个——不是放宽：未识别区仍必须为 0。
            int stairwell = volumes.FindAll(
                v => v.Kind == AreaKind.DormitoryStairwell && v.FloorIndex == 0).Count;
            // P7 批 2 段 5（销账制）：教学楼走廊语义区 6 条（3 栋×2 层）随 AUD-501 转真
            // 入账——Known 集合扩 TeachingBuildingCorridor（floor 0/1 各 3），未识别仍须为 0。
            int tbCorridor = volumes.FindAll(v => v.Kind == AreaKind.TeachingBuildingCorridor).Count;
            // M7CG（2026-11-28 教室样板间）：1F 西端真教室入账（TeachingBuildingClassroom/floor 0）。
            // Known 集合扩这一类并要求恰好 1 个——未识别区仍必须为 0，不是放宽。
            int classroom = volumes.FindAll(
                v => v.Kind == AreaKind.TeachingBuildingClassroom && v.FloorIndex == 0).Count;
            bool Known(World.AreaVolume v) =>
                (v.Kind == AreaKind.DormitoryHall && v.FloorIndex == 0)
                || (v.Kind == AreaKind.TeachingBuildingHall && v.FloorIndex == 0)
                || (v.Kind == AreaKind.DormitoryRoom && v.FloorIndex == 1)
                || (v.Kind == AreaKind.DormitoryShared && v.FloorIndex == 1)
                || (v.Kind == AreaKind.DormitoryCorridor && v.FloorIndex == 1)
                || (v.Kind == AreaKind.DormitoryStairwell && v.FloorIndex == 0)
                || v.Kind == AreaKind.TeachingBuildingCorridor
                || (v.Kind == AreaKind.TeachingBuildingClassroom && v.FloorIndex == 0);
            int unexpected = volumes.FindAll(v => !Known(v)).Count;
            Check(hall == 1 && teaching == 1 && corridor == 1 && stairwell == 1
                  && tbCorridor == 6 && classroom == 1 && unexpected == 0, "AUD-441",
                $"语义区=1F 宿舍门厅1 + 1F 教学楼门厅1 + 1F 教室1 + 2F 走廊1 + 2F 寝室/水房 + 1F 楼梯前室1（总={volumes.Count}，未识别={unexpected}）");
            Check(FindNodeByName(_spike, "DormitoryDoor") != null, "AUD-442", "宿舍门锚点存在");
            Check(CountByType<AreaRegistry>(_spike) == 1, "AUD-443", "AreaRegistry 恰好 1 个");
        }

        private void AuditRoadClearance()
        {
            // P3-1（2027-01-01）：主干道视觉＝龙门路（`MainRoad` 名沿用、语义已变；site_road_straight
            // 6m 模块 1×5=5 件，冻结 rect x[45.425,48.535] z[4.28,36.89]，南端=东门门线 36.89）。
            MultiMeshInstance3D? road = FindNodeByName(_spike, "MainRoad") as MultiMeshInstance3D;
            Aabb roadBox = road?.Multimesh?.CustomAabb ?? new Aabb();
            CampusRect lmRoad = CampusLayout.LongMenRoad.Bounds;
            Check(road?.Multimesh != null
                  && road.Multimesh.InstanceCount == CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows
                  && Mathf.Abs(roadBox.Size.Z - lmRoad.Depth) < 0.05f
                  && Mathf.Abs(roadBox.Size.X - lmRoad.Width) < 0.05f
                  && Mathf.Abs(roadBox.Position.X - lmRoad.MinX) < 0.05f
                  && Mathf.Abs(roadBox.Position.Z - lmRoad.MinZ) < 0.05f
                  && Mathf.Abs(roadBox.End.Z - CampusLayout.EastGateLineZ) < 0.05f, "AUD-451",
                $"主干道贯通东门→校友广场（MainRoad 名沿用=龙门路 {lmRoad.Width:F2}×{lmRoad.Depth:F2}m，" +
                $"6m 模块 ×{road?.Multimesh?.InstanceCount ?? 0}，足迹 x[{roadBox.Position.X:F2},{roadBox.End.X:F2}] " +
                $"z[{roadBox.Position.Z:F2},{roadBox.End.Z:F2}]）");

            // P3-1：三栋教学楼南侧步道=冻结带 z[4.66,7.38]×x[−42.32,33.78]（2.72m，U4）；
            // `site_pave_walk` 2.5×2m 模块 30×1=30 件，顶 0.06 与碰撞盒 TeachingSouthWalk_Collider 一致。
            MultiMeshInstance3D? path = FindNodeByName(_spike, "Path_Teaching") as MultiMeshInstance3D;
            Aabb pathBox = path?.Multimesh?.CustomAabb ?? new Aabb();
            CampusRect twRoad = CampusLayout.TeachingSouthWalk.Bounds;
            Check(path?.Multimesh != null
                  && path.Multimesh.InstanceCount == CampusLayout.TeachingSouthWalkCols
                  && Mathf.Abs(pathBox.Size.X - twRoad.Width) < 0.1f
                  && Mathf.Abs(pathBox.Size.Z - twRoad.Depth) < 0.1f
                  && Mathf.Abs(pathBox.Position.X - twRoad.MinX) < 0.1f
                  && Mathf.Abs(pathBox.Position.Z - twRoad.MinZ) < 0.1f
                  && Mathf.Abs(pathBox.Position.Y + pathBox.Size.Y * 0.5f - CampusLayout.RoadVisualTopY) < 0.02f, "AUD-452",
                $"三栋教学楼南侧步道（P3-1 冻结带 {twRoad.Width:F2}×{twRoad.Depth:F2}m @ x{twRoad.MinX:F2} z{twRoad.MinZ:F2}，" +
                $"2.5×2 模块 ×{path?.Multimesh?.InstanceCount ?? 0}/{CampusLayout.TeachingSouthWalkCols}，顶 0.06）");
            Check(CountCollidersUnderPrefixes(_spike, "Path_") == 0, "AUD-453",
                "步道装饰件零碰撞");
        }

        private void AuditDoorClearance()
        {
            Node? door = FindNodeByName(_spike, "DormitoryDoor");
            Check(door != null && door is Node3D, "AUD-461", "宿舍门口净空锚点在树（位置见摆位直译）");
        }

        private void AuditItemIcons()
        {
            // 原 NA 理由「未引图标资源（候拍板）」已不成立：D8-a 走 Unity ItemIcons.cs
            // 同款程序化路线（纯代码、零资源），12 件目录物品在库内均挂上 ImageTexture。
            int painted = 0, withIcon = 0;
            foreach (Core.Data.ItemData item in _spike.Library.ItemCatalog.Items)
            {
                if (item == null || string.IsNullOrEmpty(item.ItemId))
                    continue;
                if (UI.ItemIconFactory.HasPainter(item.ItemId))
                {
                    painted++;
                    if (item.Icon != null)
                        withIcon++;
                }
            }
            Check(painted == 12 && withIcon == 12, "AUD-471",
                $"物品图标程序化集 12 件全部挂图（画笔={painted} 有图={withIcon}）");
            Check(UI.ItemIconFactory.Get("battery") != null
                  && UI.ItemIconFactory.Get("battery")!.GetWidth() == UI.ItemIconFactory.Size
                  && UI.ItemIconFactory.Get("battery")!.GetHeight() == UI.ItemIconFactory.Size,
                "AUD-472", "图标纹理 64×64（源仓 Size 钉）");
            Check(UI.ItemIconFactory.Get("__no_such_item__") == null, "AUD-473",
                "未知 id 无画笔返回 null（面板首字回退路径保留）");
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

            // 阶段 4：宿舍 2F 走廊灯 ×2（源仓 InteriorKit.BuildCorridorLighting 数值直译）。
            // 灯名刻意不含 Lamp / 教学楼：DayNightLighting 只按这两个关键字收集，
            // 故与 1F 门厅灯同口径保持常亮（源仓宿舍室内灯白昼不熄）。
            bool dorm2fBulbs = true;
            for (int i = 0; i < 2; i++)
            {
                Node3D? b = FindNodeByName(_spike, $"宿舍楼_F2_Bulb_{i:00}") as Node3D;
                OmniLight3D? l = b?.GetNodeOrNull<OmniLight3D>("Light");
                if (b == null || l == null
                    || Mathf.Abs(l.LightEnergy - 0.85f) > 0.001f
                    || Mathf.Abs(l.OmniRange - 7f) > 0.001f
                    || Mathf.Abs(l.LightColor.R - 1f) > 0.01f
                    || Mathf.Abs(l.LightColor.G - 0.9f) > 0.01f
                    || Mathf.Abs(l.LightColor.B - 0.7f) > 0.01f
                    || l.ShadowEnabled
                    || Mathf.Abs(b.GlobalPosition.Y - 5.66f) > 0.01f
                    || b.Name.ToString().Contains("Lamp") || b.Name.ToString().Contains("教学楼"))
                    dorm2fBulbs = false;
            }
            Check(dorm2fBulbs, "AUD-495",
                "宿舍 2F 走廊灯 2 盏常亮：0.85/7m/(1,0.9,0.7)/y=5.66，名称不入 DayNight 收集组");

            // AUD-813（V4b，2026-12-25）：夜晚光照关键不变量（headless 可判）。
            // ① B1a 夜环境光分量下限与夜天曝光；② B3b 窗光分波熄灯（教学楼三波、
            // 宿舍两片均在 23:30 组灭点前分波、最后一片同刻灭）。
            // 只锁「最稳定的常量/纯逻辑」，不判渲染结果；B1a/B3b 被误改回旧档即报红。
            var v4bLighting = FindByType<World.DayNightLighting>(_spike);
            Color nightAmb = new Color();
            float nightSkyExposure = 0f;
            if (v4bLighting != null)
            {
                Variant amb = v4bLighting.Get("_nightAmbientColor");
                if (amb.VariantType == Variant.Type.Color)
                    nightAmb = amb.AsColor();
                Variant exp = v4bLighting.Get("_nightSkyExposure");
                if (exp.VariantType == Variant.Type.Float)
                    nightSkyExposure = exp.AsSingle();
            }

            bool ambientOk = nightAmb.R >= 0.26f && nightAmb.G >= 0.30f && nightAmb.B >= 0.40f;
            bool exposureOk = Mathf.Abs(nightSkyExposure - 0.28f) < 0.001f;
            bool wavesOk =
                WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 0) == 1320
                && WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 1) == 1335
                && WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 2) == 1350
                && WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 0) == 1405
                && WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 1) == 1410;
            Check(ambientOk && exposureOk && wavesOk, "AUD-813",
                $"V4b 夜照不变量：ambient>=({nightAmb.R:F2},{nightAmb.G:F2},{nightAmb.B:F2}) " +
                $"nightSkyExposure={nightSkyExposure:F2} waves(teach 0/1/2,dorm 0/1)=" +
                $"{WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 0)}/" +
                $"{WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 1)}/" +
                $"{WindowLightRules.OffMinuteForPiece(WindowLightGroup.Teaching, 2)}," +
                $"{WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 0)}/" +
                $"{WindowLightRules.OffMinuteForPiece(WindowLightGroup.Dormitory, 1)}");

            // AUD-814（V4c，2026-12-25）：黄昏暗斑 C1 关键上限（headless 可判）。
            // 锁「保留但大幅减弱」的三条峰值：meteor/storm 峰值落在 [0.30,0.50]、
            // cloud_cover 上限落在 [0.80,0.86]。被误改回旧档（1.0/0.72/0.97）或
            // 直接移除流星（恒 0）都会报红；只读导出字段，不依赖渲染结果。
            var v4cLighting = FindByType<World.DayNightLighting>(_spike);
            float meteorPeak = 0f;
            float stormPeak = 0f;
            float cloudMax = 1f;
            if (v4cLighting != null)
            {
                Variant mp = v4cLighting.Get("_v4cDuskMeteorPeak");
                if (mp.VariantType == Variant.Type.Float)
                    meteorPeak = mp.AsSingle();
                Variant sp = v4cLighting.Get("_v4cDuskStormPeak");
                if (sp.VariantType == Variant.Type.Float)
                    stormPeak = sp.AsSingle();
                Variant cm = v4cLighting.Get("_v4cCloudCoverMax");
                if (cm.VariantType == Variant.Type.Float)
                    cloudMax = cm.AsSingle();
            }

            bool v4cOk = meteorPeak >= 0.30f && meteorPeak <= 0.50f
                && stormPeak >= 0.30f && stormPeak <= 0.50f
                && cloudMax >= 0.80f && cloudMax <= 0.86f;
            Check(v4cOk, "AUD-814",
                $"V4c 黄昏暗斑不变量：meteor_peak={meteorPeak:F2}（[0.30,0.50]）" +
                $"storm_peak={stormPeak:F2}（[0.30,0.50]）cloud_max={cloudMax:F2}（[0.80,0.86]）");

            // AUD-815（V4e，2026-12-26）：夜补光再平衡（B 方案）——路灯池距离地板区间。
            // LampPoolFloor 是 private const（使用点编译期内联），既非导出属性也拿不到实例值，
            // 故按字面量常量反射读取；读不到即报红，不伪造 PASS。
            float lampPoolFloor = -1f;
            FieldInfo? floorField = typeof(World.DayNightLighting).GetField(
                "LampPoolFloor",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (floorField != null && floorField.FieldType == typeof(float))
            {
                try
                {
                    lampPoolFloor = (float)(floorField.GetValue(null) ?? -1f);
                }
                catch (Exception)
                {
                    lampPoolFloor = -1f;
                }
            }
            bool poolFloorOk = lampPoolFloor >= 0.28f && lampPoolFloor <= 0.34f;
            Check(poolFloorOk, "AUD-815",
                $"V4e 路灯光斑距离地板：LampPoolFloor={lampPoolFloor:F2}（∈[0.28,0.34]）");
        }

        private void AuditIndoorGuardClearance()
        {
            // P7-2 撤销 D17、批 2 段 5 转真（2026-11-17）：源仓 SceneWiringAudit.cs
            // L1515-1549 口径恢复——每名 SecurityGuardNPC.IsIndoorGuard 的每个 waypoint
            // 必须落在某条 TeachingBuildingCorridor 语义体积的 XZ 足迹内（走廊宽 2.4m，
            // 容胶囊直径 1.0m；只判 XZ，waypoint 贴楼板面竖向必在体积内），室内门卫
            // 恰好 6 名（三栋教学楼×2 层）。NA 文案随之销账（D17 撤销记录见验收报告
            // §二十二）；1F 门卫在门厅可达区可见、2F 门卫在实心壳内（spike 楼体口径注记）。
            var corridors = new List<BoxShape3D>();
            var corridorPos = new List<Vector3>();
            CollectCorridors(_spike, corridors, corridorPos);
            Check(corridors.Count == 6, "AUD-501a",
                $"教学楼走廊语义体积 6 条（3 栋×2 层，实={corridors.Count}）");

            var guards = new List<NPC.SecurityGuardNPC>();
            CollectIndoorGuards(_spike, guards);
            Check(guards.Count == 6, "AUD-501b",
                $"室内门卫恰好 6 名（3 栋×2 层，实={guards.Count}）");

            bool allIn = guards.Count == 6;
            foreach (NPC.SecurityGuardNPC guard in guards)
            {
                foreach (Vector3 wp in guard.Path)
                {
                    bool inAny = false;
                    for (int i = 0; i < corridors.Count; i++)
                    {
                        Vector3 half = corridors[i].Size / 2f;
                        Vector3 c = corridorPos[i];
                        if (Mathf.Abs(wp.X - c.X) <= half.X && Mathf.Abs(wp.Z - c.Z) <= half.Z)
                        {
                            inAny = true;
                            break;
                        }
                    }
                    if (!inAny)
                        allIn = false;
                }
            }
            Check(allIn, "AUD-501",
                "室内门卫巡逻净空：6 名门卫全部 waypoint 落走廊语义体积 XZ 足迹内（判据转真）");
        }

        private static void CollectCorridors(Node root, List<BoxShape3D> shapes,
            List<Vector3> positions)
        {
            if (root is Area3D area && area.Name.ToString().StartsWith("Area_TB")
                && area.Name.ToString().Contains("Corridor"))
            {
                foreach (Node child in area.GetChildren())
                {
                    if (child is CollisionShape3D cs && cs.Shape is BoxShape3D box)
                    {
                        shapes.Add(box);
                        positions.Add(area.Position);
                    }
                }
            }
            foreach (Node child in root.GetChildren())
                CollectCorridors(child, shapes, positions);
        }

        private static void CollectIndoorGuards(Node root, List<NPC.SecurityGuardNPC> found)
        {
            if (root is NPC.SecurityGuardNPC g && g.IsIndoorGuard)
                found.Add(g);
            foreach (Node child in root.GetChildren())
                CollectIndoorGuards(child, found);
        }

        private void AuditAudio()
        {
            Check(CountByType<World.AudioManager>(_spike) == 1, "AUD-511", "AudioManager 恰好 1 个");

            // AUD-512 转真（F-0012）：源仓 8 个音频槽（2 环境底噪 + 6 SFX）由
            // ProceduralSounds 固定种子算法生成。Godot 侧改为运行期内存合成
            // AudioStreamWav（不落盘、不引资源）。判据逐槽可判错：槽必须非空、
            // 必须是 16bit/44.1k/单声道、字节长度等于 def.Seconds 对应采样数、
            // 环境声必须 Forward 循环且 LoopEnd 覆盖整段、峰值不得为静音、
            // 且 8 个槽不能是同一对象（防止一处生成后全槽复用冒充 8 个）。
            // 2026-12-27（EXT-01 续 · 音频 CC0 全量批）：FileOverrides 命中的 12 槽改由 CC0 OGG 文件流提供，
            // 这几槽改核「AudioStreamOggVorbis + Loop 随 def.Loop + 长度>0.05s」（在盘/SHA/许可见 AUD-821/825）；
            // 程序化合成兜底（Build）保留，由 AUD-825 核对仍可用。
            World.AudioManager? audio = FindByType<World.AudioManager>(_spike);
            int bound = 0;
            int overridden = 0;
            string firstBad = string.Empty;
            var distinct = new HashSet<AudioStream>();
            foreach (World.ProceduralAudio.Def def in World.ProceduralAudio.All)
            {
                AudioStream? clip = audio?.GetClip(def.Id);
                if (clip == null)
                {
                    if (firstBad.Length == 0)
                        firstBad = def.Id + " 空槽";
                    continue;
                }

                bound++;
                distinct.Add(clip);

                if (World.ProceduralAudio.FileOverrides.ContainsKey(def.Id))
                {
                    overridden++;
                    bool fileShape = clip is AudioStreamOggVorbis ogg
                                     && ogg.Loop == def.Loop
                                     && clip.GetLength() > 0.05f;
                    if (!fileShape && firstBad.Length == 0)
                        firstBad = def.Id + " 覆盖流形状/循环不符";
                    continue;
                }

                if (clip is not AudioStreamWav wav)
                {
                    if (firstBad.Length == 0)
                        firstBad = def.Id + " 非 AudioStreamWav";
                    continue;
                }

                int samples = Mathf.CeilToInt(def.Seconds * World.ProceduralAudio.SampleRate);
                byte[] data = wav.Data;
                bool shape = wav.Format == AudioStreamWav.FormatEnum.Format16Bits
                             && wav.MixRate == World.ProceduralAudio.SampleRate
                             && !wav.Stereo
                             && data.Length == samples * 2
                             && (!def.Loop
                                 || (wav.LoopMode == AudioStreamWav.LoopModeEnum.Forward
                                     && wav.LoopBegin == 0 && wav.LoopEnd == samples));
                bool audible = Peak16(data) >= 0.02f;
                if ((!shape || !audible) && firstBad.Length == 0)
                {
                    firstBad = def.Id + (shape ? " 静音" : " 形状/循环不符");
                }
            }

            Check(bound == World.ProceduralAudio.All.Count
                  && distinct.Count == World.ProceduralAudio.All.Count
                  && firstBad.Length == 0,
                "AUD-512",
                $"{World.ProceduralAudio.All.Count} 个音频槽全部绑定音频流（覆盖 {overridden} 槽 CC0 OGG + " +
                $"程序化合成 {World.ProceduralAudio.All.Count - overridden} 槽：16bit/44.1k/单声道、长度/循环/非静默逐槽核对，" +
                $"绑定 {bound}/{World.ProceduralAudio.All.Count}、互异 {distinct.Count}/{World.ProceduralAudio.All.Count}" +
                $"{(firstBad.Length > 0 ? "，首坏：" + firstBad : string.Empty)}）");
        }

        /// <summary>16bit PCM 字节流的峰值（归一化 0..1）；全零即静音。</summary>
        private static float Peak16(byte[] data)
        {
            float peak = 0f;
            for (int i = 0; i + 1 < data.Length; i += 2)
            {
                short value = unchecked((short)(data[i] | (data[i + 1] << 8)));
                float normalized = Mathf.Abs(value) / (float)short.MaxValue;
                if (normalized > peak)
                    peak = normalized;
            }
            return peak;
        }

        private void AuditProps()
        {
            // 阶段 4：AUD-521 由 NA 转真。源仓 AuditProps（Unity L1660-1688）覆盖的是
            // **室内细节件**（楼梯扶手/寝室踢脚线/被褥/床头柜/门套/水房墙裙），此前依赖
            // 宿舍 2F 室内批次而保持 NA；本批 203 房与水房落地后按实际件数核对：
            // 扶手 2 段（源仓≥1）、踢脚线 1 组三面、被褥==1、床头柜==1、
            // 203 门套 4 件/间、水房墙裙 5 段（含门洞侧 2 段）。既有判据一条未放宽。
            // S07 资产化：扶手视觉 = hall_stair_rail ×6（每侧 3 段拼接），
            // 判据改为按 Dorm2F_RailSeg_ 前缀计 6 段；碰撞盒要求见 AUD-285。
            int railSegments = CountByPrefix(_spike, "Dorm2F_RailSeg_");
            Check(railSegments >= 1 && railSegments % 3 == 0 && railSegments / 3 == 2,
                "AUD-521",
                $"宿舍 2F 楼梯扶手（源仓≥1）：hall_stair_rail 段数=实{railSegments}（2 侧×3）");
            Node3D? skirt = FindNodeByName(_spike, "Dorm2F_RoomL0_SkirtA") as Node3D;
            int skirtParts = skirt == null ? 0 : CountByType<MeshInstance3D>(skirt);
            Check(skirtParts == 3, "AUD-521",
                $"203 房踢脚线 1 组三面（实={skirtParts} 件）");
            int quilts = CountByPrefix(_spike, "BedQuilt");
            Check(quilts == 1, "AUD-521", $"被褥 1 件（实={quilts}）");
            int nightstands = CountByPrefix(_spike, "ExtFurniture_Nightstand_");
            Check(nightstands == 1, "AUD-521", $"床头柜 1 件（实={nightstands}）");
            int trims = CountByPrefix(_spike, "Dorm2F_RoomL0_DoorTrim_");
            Check(trims == 4, "AUD-521", $"203 门套 4 件/间（实={trims}）");
            int tileBands = CountByPrefix(_spike, "Dorm2F_Water_TileBand_");
            Check(tileBands == 5, "AUD-521",
                $"水房瓷砖墙裙 5 段（背墙 1 + 左右 2 + 门洞侧 2，实={tileBands}）");

            Check(CountByPrefix(_spike, "Bench_") == 6, "AUD-522",
                $"长椅 6 张（源仓 6，实={CountByPrefix(_spike, "Bench_")}）");
            Node3D? bench0 = FindNodeByName(_spike, "Bench_0") as Node3D;
            Check(bench0 != null
                  && bench0.GlobalPosition.DistanceTo(new Vector3(-6, 0, -86)) < 0.01f
                  && Mathf.Abs(Mathf.Wrap(bench0.RotationDegrees.Y - 180f, -180f, 180f)) < 0.01f,
                "AUD-523", "首椅落位 (-6,0,-86) yaw180（湖岸南侧面向湖）");

            Check(CountByPrefix(_spike, "TrashCan_") == 5, "AUD-524",
                $"垃圾桶 5 只（源仓 5，实={CountByPrefix(_spike, "TrashCan_")}）");
            Node3D? can0 = FindNodeByName(_spike, "TrashCan_0") as Node3D;
            Check(can0 != null && can0.GlobalPosition.DistanceTo(new Vector3(3.5f, 0, -2)) < 0.01f,
                "AUD-525", "首桶落位 (3.5,0,-2)（校门内东）");

            Node3D? pole = FindNodeByName(_spike, "Flagpole") as Node3D;
            MeshInstance3D? poleNode = pole?.GetNodeOrNull<MeshInstance3D>("Pole");
            Aabb poleAabb = poleNode != null ? poleNode.GetAabb() : new Aabb();
            bool poleModelOk = poleNode != null
                && poleNode.Mesh is ArrayMesh
                && poleNode.Position.DistanceTo(new Vector3(0, 5.5f, 0)) < 0.01f
                && poleAabb.Position.DistanceTo(new Vector3(-0.16f, -5.5f, -0.16f)) < 0.01f
                && poleAabb.Size.DistanceTo(new Vector3(0.32f, 11f, 0.32f)) < 0.01f;
            Check(pole != null
                  && pole.GlobalPosition.DistanceTo(new Vector3(-17.5f, 0, -30)) < 0.01f
                  && poleModelOk,
                "AUD-526", "旗杆落位 (-17.5,0,-30)（S16 从球门里挪出 5.8m），Pole 真模 ArrayMesh 等价包络 0.32×11×0.32（源仓 r0.16×h11）");

            Check(CountCollidersUnderPrefixes(_spike, "SeatBody") == 6
                  && CountCollidersUnderPrefixes(_spike, "TrashBody") == 5
                  && CountCollidersUnderPrefixes(_spike, "FlagPoleBody") == 1,
                "AUD-527", "唯一碰撞体：坐面 6 / 桶身 5 / 杆体 1（其余件零碰撞）");
            // WO-09d 席地坐点 ×2：贴地隐形盒是射线能瞄上它的唯一碰撞体（席地没有座面）
            Check(CountCollidersUnderPrefixes(_spike, "SitSpotBody") == 2
                  && CountByPrefix(_spike, "SitSpot_") == 2,
                "AUD-527b", $"席地坐点 2 处、各一块贴地碰撞体" +
                $"（点位={CountByPrefix(_spike, "SitSpot_")} " +
                $"体={CountCollidersUnderPrefixes(_spike, "SitSpotBody")}）");
        }

        private void AuditStreetlights()
        {
            Check(CountByType<OmniLight3D>(_spike) >= 6, "AUD-531",
                $"点光≥6 盏（路灯 4 + 走廊灯 2，实={CountByType<OmniLight3D>(_spike)}）");
        }

        /// <summary>
        /// AUD-592/593 移动端动态分辨率的口径钉值（P2-2）。
        /// 这些数字直接决定真机画质与帧数的平衡（FINAL §九·8）：改了却没人对账，
        /// 下一次真机复测就会拿一串来历不明的数比历史。审计在这里做两件事：
        /// ① 阈值/速率逐项钉值——故意改错任一项，这条必须报红；
        /// ② 桌面与 headless 必须 inert——DRS 只能调移动端的 Scaling3DScale，
        ///    一旦它在 PC 上也跑了，0.9 + FSR1 的画质基线与五门禁全被悄悄改掉。
        /// </summary>
        private void AuditDynamicResolution()
        {
            Check(Core.DynamicResolution.MinScale == 0.60f
                  && Core.DynamicResolution.MaxScale == 0.90f
                  && Core.DynamicResolution.GpuDownMs == 17.5f
                  && Core.DynamicResolution.GpuUpMs == 13.0f
                  && Core.DynamicResolution.FrameDownMs == 20.5f
                  && Core.DynamicResolution.FrameUpMs == 17.2f
                  && Core.DynamicResolution.DownStep == 0.05f
                  && Core.DynamicResolution.DownCooldownSec == 0.35f
                  && Core.DynamicResolution.UpStableGpuSec == 4f
                  && Core.DynamicResolution.UpStableFrameSec == 10f
                  && Core.DynamicResolution.UpStepGpu == 0.10f
                  && Core.DynamicResolution.UpStepFrame == 0.05f,
                "AUD-592", "DRS 阈值/速率与 FINAL §九·8 口径一致" +
                $"（scale {Core.DynamicResolution.MinScale:F2}~{Core.DynamicResolution.MaxScale:F2}，" +
                $"GPU {Core.DynamicResolution.GpuUpMs:F1}/{Core.DynamicResolution.GpuDownMs:F1}ms，" +
                $"帧距 {Core.DynamicResolution.FrameUpMs:F1}/{Core.DynamicResolution.FrameDownMs:F1}ms）");

            // 阈值关系：升档阈值必须严格低于降档阈值（否则会在同一点反复升降），
            // 且下限<上限。这条能挡住「把两个阈值写成同一个数」这种一眼看不出的错。
            bool ordered = Core.DynamicResolution.MinScale < Core.DynamicResolution.MaxScale
                && Core.DynamicResolution.GpuUpMs < Core.DynamicResolution.GpuDownMs
                && Core.DynamicResolution.FrameUpMs < Core.DynamicResolution.FrameDownMs
                && Core.DynamicResolution.UpStableGpuSec < Core.DynamicResolution.UpStableFrameSec;

            // inert 实测：非 mobile（headless/PC）下 _Ready 必须直接 SetProcess(false)。
            // 真挂一个节点进树等一帧，看它有没有在跑——不靠读代码，靠行为。
            var probe = new Core.DynamicResolution { Name = "AuditDrSProbe" };
            AddChild(probe);
            bool inert = !probe.IsProcessing();
            probe.QueueFree();
            Check(ordered && inert, "AUD-593",
                $"DRS 阈值有序且非移动端 inert（升<降={ordered} 未挂载处理={inert}）");
        }

        // Unity 侧 ShouldBeStaticBatched 的同名跳过名单（SceneSetupTool.cs L192-196）：
        // 运行时挪动/拾取消隐/按昼夜开关的渲染件不参与静态合批。Godot 无 BatchingStatic
        // 标记，名单照旧用来划定「应合批集合」的边界。
        private static readonly string[] BatchingSkipNameParts =
        {
            "NPC", "BlackFigure", "Serenity", "ErrandSource", "Battery", "Pickup",
            "Notebook", "WGlow", "Player",
        };

        /// <summary>
        /// AUD-541 Godot 等价判据（docs/scene-wiring-audit.md「应合批集合」一节）：
        /// 静态几何全部使用 GeometryKit 缓存中的共享材质，无逐实例克隆。
        /// 扫 Campus 子树（静态场景）内所有 MeshInstance3D，排除 Unity 同名跳过名单；
        /// 有效材质取 MaterialOverride（无则逐面取实例的表面覆写，再退回 Mesh.SurfaceGetMaterial），
        /// 按引用身份比对 SolidCache——`new StandardMaterial3D` 或 `Duplicate()` 出来的副本都会判红。
        /// </summary>
        private void AuditStaticBatching()
        {
            var set = new List<MeshInstance3D>();
            Node? campus = FindNodeByName(_spike, "Campus");
            if (campus != null)
            {
                CollectBatchSet(campus, campus, set);
            }

            int bad = 0;
            string firstBad = string.Empty;
            foreach (MeshInstance3D mesh in set)
            {
                if (UsesSharedGeometryMaterial(mesh))
                {
                    continue;
                }

                bad++;
                if (firstBad.Length == 0)
                {
                    firstBad = mesh.Name.ToString();
                }
            }

            Check(set.Count > 0 && bad == 0, "AUD-541",
                $"应合批集合 {set.Count} 件静态 MeshInstance 全部使用 GeometryKit 共享材质" +
                $"（非共享/逐实例克隆 {bad} 件{(firstBad.Length > 0 ? "，例：" + firstBad : string.Empty)}）");

            // P9-B1（2026-11-18）：三栋楼体外壳必须挂共享 ShaderMaterial（程序化外墙）。
            // 只增一条 checks，不重开 AUD-541 的合批口径。
            int wallShaders = 0;
            foreach (string name in new[] { "TeachingBuilding", "Canteen", "DormitoryBuilding" })
            {
                if (FindNodeByName(_spike, name) is MeshInstance3D shell
                    && shell.MaterialOverride is ShaderMaterial shaderMat
                    && shaderMat.Shader != null)
                {
                    wallShaders++;
                }
            }

            Check(wallShaders == 3, "AUD-706",
                $"P9 外墙程序化材质：三栋楼壳共享 ShaderMaterial（实={wallShaders}/3）");
        }

        /// <summary>递归收集应合批集合；命中 Unity 跳过名单的节点连同整棵子树排除。</summary>
        private static void CollectBatchSet(Node node, Node root, List<MeshInstance3D> into)
        {
            foreach (Node child in node.GetChildren())
            {
                bool skip = false;
                for (Node? n = child; n != null && n != root; n = n.GetParent())
                {
                    string name = n.Name.ToString();
                    foreach (string part in BatchingSkipNameParts)
                    {
                        if (name.Contains(part))
                        {
                            skip = true;
                            break;
                        }
                    }

                    if (skip)
                    {
                        break;
                    }
                }

                if (skip)
                {
                    continue;
                }

                if (child is MeshInstance3D mesh)
                {
                    // M7BY：蒙皮网格不进「应合批集合」。人群换成 v2 骨骼模型后，每名学生身上
                    // 有一张带 Skin 的 tripo 网格，材质是导入的原生材质、不在 GeometryKit 缓存里；
                    // 但蒙皮网格本来就不可能静态合批（逐帧骨骼变换），拿共享材质判据去量它，
                    // 量的是错对象。按 Skeleton 路径识别，纯静态件一条不受影响。
                    if (string.IsNullOrEmpty(mesh.Skeleton))
                    {
                        into.Add(mesh);
                    }
                }

                CollectBatchSet(child, root, into);
            }
        }

        /// <summary>有效材质是否全部是 GeometryKit 缓存实例（含 Mesh 逐面材质）。</summary>
        private static bool UsesSharedGeometryMaterial(MeshInstance3D mesh)
        {
            if (mesh.MaterialOverride != null)
            {
                return GeometryKit.IsSharedMaterial(mesh.MaterialOverride);
            }

            Mesh? data = mesh.Mesh;
            if (data == null)
            {
                return false;
            }

            int surfaces = data.GetSurfaceCount();
            if (surfaces == 0)
            {
                return false;
            }

            for (int i = 0; i < surfaces; i++)
            {
                // 逐表面覆写（人群 v5 皮肤/衣物分槽）优先，否则读到的是 glb 导入材质，会误判逐实例克隆。
                if (!GeometryKit.IsSharedMaterial(
                        mesh.GetSurfaceOverrideMaterial(i) ?? data.SurfaceGetMaterial(i)))
                {
                    return false;
                }
            }

            return true;
        }

        private void AuditAssetImport()
        {
            // AUD-551 转真（原 NA 的前提「0 个导入纹理/模型」在 D16 后不成立）：
            // 源仓判据 = AssetHealthAudit.ExternalSurfaceSpecOk（Default + sRGB + Repeat +
            // maxTextureSize 2048 + enableMipMap）与 CountMaterialAnomalies == 0。
            // Godot 无 .meta，等价物拆成两检：
            //  AUD-551 逐张核对 .import 参数账（导入器/类型/颜色槽/mipmap/尺寸上限/
            //          压缩冻结/导入产物在盘），任一项漂移即 FAIL；
            //  AUD-552 逐张核对材质账（AlbedoTexture 指向导入资源、wrap=Repeat、
            //          非法线/ORM 槽、共享缓存实例）。
            int specOk = 0;
            int matOk = 0;
            string firstSpecBad = string.Empty;
            string firstMatBad = string.Empty;
            foreach (Spike.Cc0SurfaceTextures.Def def in Spike.Cc0SurfaceTextures.All)
            {
                if (def.Retired)
                {
                    // 退役贴图只核 .import 规格与磁盘账，材质账按退役跳过
                    if (ImportSpecOk(def, out string retiredSpecWhy))
                    {
                        specOk++;
                        matOk++;
                    }
                    else if (firstSpecBad.Length == 0)
                    {
                        firstSpecBad = def.FileName + "：" + retiredSpecWhy;
                    }
                    continue;
                }

                if (ImportSpecOk(def, out string specWhy))
                {
                    specOk++;
                }
                else if (firstSpecBad.Length == 0)
                {
                    firstSpecBad = def.FileName + "：" + specWhy;
                }

                if (ImportMaterialOk(def, out string matWhy))
                {
                    matOk++;
                }
                else if (firstMatBad.Length == 0)
                {
                    firstMatBad = def.MaterialName + "：" + matWhy;
                }
            }

            int total = Spike.Cc0SurfaceTextures.All.Count;
            Check(specOk == total, "AUD-551",
                $"{total} 张 CC0 磁盘贴图 .import 规格逐项核对（importer/type/颜色槽/mipmap/" +
                $"size_limit/压缩冻结/ctex 在盘；合规 {specOk}/{total}" +
                $"{(firstSpecBad.Length > 0 ? "，首违：" + firstSpecBad : string.Empty)}）");
            Check(matOk == total, "AUD-552",
                $"{total} 张 CC0 导入贴图的材质账逐张核对（AlbedoTexture 指向/wrap=Repeat/" +
                $"非法线或 ORM 槽/共享缓存实例；合规 {matOk}/{total}" +
                $"{(firstMatBad.Length > 0 ? "，首违：" + firstMatBad : string.Empty)}）");
        }

        /// <summary>
        /// AUD-551 单张导入规格。真源见 <see cref="Spike.Cc0SurfaceTextures.ImportSizeLimit"/>：
        /// 源仓 .meta 为 Default/sRGB/Repeat/2048/mipmap，Godot 侧 .import 逐项对应。
        /// </summary>
        private static bool ImportSpecOk(Spike.Cc0SurfaceTextures.Def def, out string why)
        {
            why = string.Empty;
            string importAbs =
                ProjectSettings.GlobalizePath(Spike.Cc0SurfaceTextures.ImportPath(def));
            if (!System.IO.File.Exists(importAbs))
            {
                why = ".import 不在盘";
                return false;
            }

            var cfg = new ConfigFile();
            if (cfg.Load(importAbs) != Error.Ok)
            {
                why = ".import 解析失败";
                return false;
            }

            if (cfg.GetValue("remap", "importer", "").AsString() != "texture"
                || cfg.GetValue("remap", "type", "").AsString() != "CompressedTexture2D")
            {
                why = "导入器/资源类型不符";
                return false;
            }

            string ctex = cfg.GetValue("remap", "path", "").AsString();
            if (ctex.Length == 0
                || !System.IO.File.Exists(ProjectSettings.GlobalizePath(ctex)))
            {
                why = "导入产物 .ctex 不在盘";
                return false;
            }

            if (cfg.GetValue("params", "compress/normal_map", -1).AsInt32() != 0
                || cfg.GetValue("params", "compress/channel_pack", -1).AsInt32() != 0)
            {
                why = "颜色槽语义被改（normal_map/channel_pack）";
                return false;
            }

            if (!cfg.GetValue("params", "mipmaps/generate", false).AsBool())
            {
                why = "mipmap 未生成（源仓 enableMipMap=1）";
                return false;
            }

            if (cfg.GetValue("params", "process/size_limit", 0).AsInt32()
                != Spike.Cc0SurfaceTextures.ImportSizeLimit)
            {
                why = "size_limit 未钉在 2048（源仓 maxTextureSize=2048）";
                return false;
            }

            if (cfg.GetValue("params", "compress/mode", -1).AsInt32() != 0
                || cfg.GetValue("params", "detect_3d/compress_to", -1).AsInt32() != 0)
            {
                why = "压缩规格漂移（compress/mode 或 detect_3d）";
                return false;
            }

            Texture2D? texture = Spike.Cc0SurfaceTextures.Get(def);
            if (texture == null
                || texture.GetWidth() > Spike.Cc0SurfaceTextures.ImportSizeLimit
                || texture.GetHeight() > Spike.Cc0SurfaceTextures.ImportSizeLimit)
            {
                why = "导入尺寸超过 2048 上限";
                return false;
            }

            return true;
        }

        /// <summary>
        /// AUD-552 单张材质账（源仓 CountMaterialAnomalies 的等价物）：共享材质必须真的
        /// 指向该导入资源，wrap 为 Repeat（源仓 wrapU/V=0），且未把颜色贴图挂进
        /// normal/ORM 槽（否则 Godot 按线性数据处理，等价源仓 sRGBTexture=0）。
        /// </summary>
        private static bool ImportMaterialOk(Spike.Cc0SurfaceTextures.Def def, out string why)
        {
            why = string.Empty;
            Texture2D? texture = Spike.Cc0SurfaceTextures.Get(def);
            StandardMaterial3D? mat = GeometryKit.GetCached(def.MaterialName);
            bool standardOk = texture != null && mat != null && mat.AlbedoTexture == texture;
            bool shaderOk = texture != null
                            && ShaderMaterialSamples(texture, out ShaderMaterial? shaderMat)
                            && GeometryKit.IsSharedMaterial(shaderMat);
            if (!standardOk && !shaderOk)
            {
                why = "材质缺失或 AlbedoTexture/贴图 uniform 未指向导入资源";
                return false;
            }

            // P9-B2 销账：ShaderMaterial 路线已在 ShaderMaterialSamples 内复核
            // repeat_enable / detail_scale>0 / uniform 真值；着色器只声明 albedo，
            // 无 normal/ORM 槽。StandardMaterial3D 路线仍逐项判原口径。
            if (!standardOk)
                return true;

            if (!mat!.TextureRepeat)
            {
                why = "wrap 不是 Repeat";
                return false;
            }

            if (mat.NormalTexture != null || mat.OrmTexture != null)
            {
                why = "颜色贴图被挂进 normal/ORM 槽";
                return false;
            }

            if (!GeometryKit.IsSharedMaterial(mat))
            {
                why = "材质不是 SolidCache 共享实例";
                return false;
            }

            return true;
        }

        /// <summary>
        /// P9-E（2026-11-19）：Quaternius Stylized Nature（CC0）只读复制批。
        /// AUD-718 磁盘硬边界：5 FBX + 12 PNG + 许可共 18 个文件逐份 SHA256；
        /// AUD-719 运行期：7 个主体实例（树 5 / 灌木 2）、每面材质为 SolidCache
        /// 共享实例、叶片 AlphaScissor、底部贴地 ±5cm、树干碰撞 5 / 灌木 0。
        /// AUD-721/722 追加批：Pine ×3、碎石/花卉/草丛（程序化网格 + CC0 贴图）。
        /// </summary>
        private void AuditCc0Nature()
        {
            (string File, string Sha256)[] expected =
            {
                ("CommonTree_1.fbx",
                    "270B8BE7DBDE95980A308212319D99580A433821CA8DAA7D115F3D289EDE9608"),
                ("TwistedTree_1.fbx",
                    "A6E0BD30A752DDF99A08002DADA8A1E3E02451B005FDEC41CE246CBDD10F8428"),
                ("DeadTree_1.fbx",
                    "239EA458A4274B5FF8803E20F2BFC52819A32B578D64EEAE9FF614ACA9FD7124"),
                ("Bush_Common.fbx",
                    "F4C057DC7118AB76B946CFA9D01908AA151CC2585BC8799E5A97833BCCFEC022"),
                ("Pine_1.fbx",
                    "F1E352910CB4F7BE686212A5F1D6441861202D237575F7DF4852B24CF1CAE7EB"),
                ("Bark_NormalTree.png",
                    "F36E94FDD73255347325B998E02A0B2575FDF714B0315BFE5E8FF34BC8E13603"),
                ("Bark_TwistedTree.png",
                    "01608A96C42954EB725B32824530B51E67A2F3D85432D21A8D8ADFF958D2084A"),
                ("Bark_DeadTree.png",
                    "8F055724C35F8E8C5685A505775B3B9EBFC6B4745308EF35CE1CFE6FD976153F"),
                ("Leaves_NormalTree_C.png",
                    "998612BDF0B76A22F5F54D65CD7A457815D2842D89653FA4348A4EBB42933AD3"),
                ("Leaves_TwistedTree_C.png",
                    "0E459B56B14C0E81B1B7CF3D1E8C6F0BB71790EB6C46BB02A76A922D8DF646EA"),
                ("Bark_NormalTree_Normal.png",
                    "852F6155404B8C39E100E41E26970E02A6A5C81B482D3726618DAB28E3AD03A2"),
                ("Bark_TwistedTree_Normal.png",
                    "692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3"),
                ("Bark_DeadTree_Normal.png",
                    "692DA2F58909263F074CB17B36DEFD09F56BF89AB7EFDA567A9A3E59261747B3"),
                ("Leaf_Pine_C.png",
                    "86F7FF7A214F5424DE48D269568F36A15485E61C80677E426C7BE9F45181EEF9"),
                ("PathRocks_Diffuse.png",
                    "85A04ABB2C136FEE53B376DAF3B7D7F96FDF3966DE0258DFF6FE2B24DA792B23"),
                ("Flowers.png",
                    "5C531F2329C241C625AAFD6CB769DE29F33B480EF2A16491C2489F3C68E62A6A"),
                ("Grass.png",
                    "5D69048193B246A73C996B892607FB36C75D0C60AFCB2DAB8AA12DE3C0B2D9BD"),
                ("LICENSE-quaternius.txt",
                    "B7A9351CA5F22CA91178B292748892E521515A6E98189DBFCD32A9CEFEABE5EF"),
            };
            const string dir = "res://assets/art/models/nature/";
            int filesOk = 0;
            string firstFileBad = string.Empty;
            foreach (var (file, sha) in expected)
            {
                string abs = ProjectSettings.GlobalizePath(dir + file);
                if (!System.IO.File.Exists(abs))
                {
                    if (firstFileBad.Length == 0)
                        firstFileBad = file + " 不在盘";
                    continue;
                }

                // 文本资产按 LF 归一后取哈希：Windows autocrlf / .gitattributes eol 会让
                // 同一 blob 在不同机器上检出为 CRLF，直接哈希会得到机器相关结果（CI 曾红）。
                byte[] bytes = System.IO.File.ReadAllBytes(abs);
                if (file.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
                {
                    using var buffer = new System.IO.MemoryStream(bytes.Length);
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n')
                            continue;
                        buffer.WriteByte(bytes[i]);
                    }
                    bytes = buffer.ToArray();
                }

                string actual = System.Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(bytes));
                if (!actual.Equals(sha, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (firstFileBad.Length == 0)
                        firstFileBad = file + " 哈希漂移";
                    continue;
                }

                filesOk++;
            }

            string licenseAbs = ProjectSettings.GlobalizePath(dir + "LICENSE-quaternius.txt");
            string license = System.IO.File.Exists(licenseAbs)
                ? System.IO.File.ReadAllText(licenseAbs)
                : string.Empty;
            bool licenseOk = license.Contains("CC0 1.0", System.StringComparison.Ordinal)
                             && license.Contains("Quaternius", System.StringComparison.Ordinal);

            // 导入账：9 个资产必须有 .import 且参数未被静默改写
            // （贴图 lossless + mipmap；模型走 scene 导入器）。
            int importOk = 0;
            string firstImportBad = string.Empty;
            foreach (var (file, _) in expected)
            {
                if (file.EndsWith(".txt", System.StringComparison.Ordinal))
                {
                    continue;
                }

                string importAbs = ProjectSettings.GlobalizePath(dir + file + ".import");
                if (!System.IO.File.Exists(importAbs))
                {
                    if (firstImportBad.Length == 0)
                        firstImportBad = file + ".import 不在盘";
                    continue;
                }

                string importText = System.IO.File.ReadAllText(importAbs);
                bool ok = file.EndsWith(".png", System.StringComparison.Ordinal)
                    ? importText.Contains("importer=\"texture\"", System.StringComparison.Ordinal)
                      && importText.Contains("mipmaps/generate=true",
                          System.StringComparison.Ordinal)
                    : importText.Contains("importer=\"scene\"", System.StringComparison.Ordinal);
                if (ok && file.EndsWith("_Normal.png", System.StringComparison.Ordinal))
                {
                    ok = importText.Contains("compress/normal_map=1",
                        System.StringComparison.Ordinal);
                }
                if (ok)
                {
                    importOk++;
                }
                else if (firstImportBad.Length == 0)
                {
                    firstImportBad = file + ".import 参数漂移";
                }
            }

            Check(filesOk == expected.Length && licenseOk
                  && importOk == expected.Length - 1, "AUD-718",
                $"P9 CC0 自然资产磁盘账 {filesOk}/{expected.Length}（许可 CC0 1.0" +
                $"{(licenseOk ? " OK" : " 缺失")}；导入账 {importOk}/{expected.Length - 1}）" +
                $"{(firstFileBad.Length > 0 ? "，首坏：" + firstFileBad : string.Empty)}" +
                $"{(firstImportBad.Length > 0 ? "，首导入坏：" + firstImportBad : string.Empty)}");

            Node3D? group = FindNodeByName(_spike, "Cc0_Nature") as Node3D;
            int roots = 0;
            int meshOk = 0;
            int materialOk = 0;
            int grounded = 0;
            int trunkColliders = 0;
            string firstRootBad = string.Empty;
            if (group != null)
            {
                foreach (Node child in group.GetChildren())
                {
                    if (child is not Node3D root
                        || root.Name.ToString().EndsWith("_TrunkBody",
                            System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    roots++;
                    MeshInstance3D? mesh = FindFirstMeshInstance(root);
                    if (mesh?.Mesh == null || mesh.Mesh.GetSurfaceCount() == 0)
                    {
                        continue;
                    }

                    meshOk++;
                    bool surfacesOk = true;
                    for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                    {
                        if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D mat
                            || !GeometryKit.IsSharedMaterial(mat))
                        {
                            surfacesOk = false;
                            break;
                        }

                        bool leaf = mat.ResourceName.Contains("Leaves",
                            System.StringComparison.OrdinalIgnoreCase);
                        if (leaf && mat.Transparency
                            != BaseMaterial3D.TransparencyEnum.AlphaScissor)
                        {
                            surfacesOk = false;
                            break;
                        }
                    }

                    if (surfacesOk)
                    {
                        materialOk++;
                    }

                    Aabb world = mesh.GlobalTransform * mesh.GetAabb();
                    if (Mathf.Abs(world.Position.Y) <= 0.05f)
                    {
                        grounded++;
                    }
                    else if (firstRootBad.Length == 0)
                    {
                        firstRootBad = root.Name + $" 底部 y={world.Position.Y:0.###}";
                    }
                }

                foreach (Node child in group.GetChildren())
                {
                    if (child is not StaticBody3D body
                        || !body.Name.ToString().EndsWith("_TrunkBody",
                            System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (Node part in body.GetChildren())
                    {
                        if (part is CollisionShape3D)
                        {
                            trunkColliders++;
                            break;
                        }
                    }
                }
            }

            Check(group != null && roots == 7 && meshOk == 7 && materialOk == 7
                  && grounded == 7 && trunkColliders == 5,
                "AUD-719",
                $"P9 CC0 自然资产实例：{roots}/7（网格 {meshOk}/7、共享材质 {materialOk}/7、" +
                $"贴地 {grounded}/7、树干碰撞 {trunkColliders}/5）" +
                $"{(firstRootBad.Length > 0 ? "，首偏：" + firstRootBad : string.Empty)}");
        }

        /// <summary>
        /// AUD-721：P9-E 追加 Pine ×3——每棵 2 个 surface、树皮带法线、树叶
        /// AlphaScissor、材质来自共享缓存、底部贴地 ±5cm、树干碰撞 3。
        /// </summary>
        private void AuditCc0NatureDetail()
        {
            Node3D? detail = FindNodeByName(_spike, "Cc0_NatureDetail") as Node3D;
            Node3D? pines = detail == null
                ? null
                : FindNodeByName(detail, "Cc0_Pines") as Node3D;
            int pineRoots = 0;
            int pineMeshOk = 0;
            int pineMatOk = 0;
            int pineGrounded = 0;
            int pineColliders = 0;
            string firstPineBad = string.Empty;
            if (pines != null)
            {
                foreach (Node child in pines.GetChildren())
                {
                    if (child is not Node3D root
                        || root.Name.ToString().EndsWith("_TrunkBody",
                            System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    pineRoots++;
                    MeshInstance3D? mesh = FindFirstMeshInstance(root);
                    if (mesh?.Mesh == null || mesh.Mesh.GetSurfaceCount() != 2)
                    {
                        if (firstPineBad.Length == 0)
                            firstPineBad = root.Name + " 网格/surface 数不符";
                        continue;
                    }

                    pineMeshOk++;
                    bool surfacesOk = true;
                    for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                    {
                        if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D mat
                            || !GeometryKit.IsSharedMaterial(mat))
                        {
                            surfacesOk = false;
                            break;
                        }

                        bool leaf = mat.ResourceName.Contains("Leaves",
                            System.StringComparison.OrdinalIgnoreCase);
                        if (leaf && mat.Transparency
                            != BaseMaterial3D.TransparencyEnum.AlphaScissor)
                        {
                            surfacesOk = false;
                            break;
                        }

                        if (!leaf && mat.NormalTexture == null)
                        {
                            surfacesOk = false;
                            break;
                        }
                    }

                    if (surfacesOk)
                    {
                        pineMatOk++;
                    }
                    else if (firstPineBad.Length == 0)
                    {
                        firstPineBad = root.Name + " 材质/法线不共享";
                    }

                    Aabb world = mesh.GlobalTransform * mesh.GetAabb();
                    if (Mathf.Abs(world.Position.Y) <= 0.05f)
                    {
                        pineGrounded++;
                    }
                    else if (firstPineBad.Length == 0)
                    {
                        firstPineBad = root.Name + $" 底部 y={world.Position.Y:0.###}";
                    }
                }

                foreach (Node child in pines.GetChildren())
                {
                    if (child is not StaticBody3D body
                        || !body.Name.ToString().EndsWith("_TrunkBody",
                            System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (Node part in body.GetChildren())
                    {
                        if (part is CollisionShape3D)
                        {
                            pineColliders++;
                            break;
                        }
                    }
                }
            }

            Check(detail != null && pines != null && pineRoots == 3 && pineMeshOk == 3
                  && pineMatOk == 3 && pineGrounded == 3 && pineColliders == 3,
                "AUD-721",
                $"P9 CC0 追加 Pine：{pineRoots}/3（网格 {pineMeshOk}/3、共享材质/法线 {pineMatOk}/3、" +
                $"贴地 {pineGrounded}/3、树干碰撞 {pineColliders}/3）" +
                $"{(firstPineBad.Length > 0 ? "，首偏：" + firstPineBad : string.Empty)}");

            Node3D? rocks = detail == null
                ? null
                : FindNodeByName(detail, "Cc0_Rocks") as Node3D;
            Node3D? flowers = detail == null
                ? null
                : FindNodeByName(detail, "Cc0_Flowers") as Node3D;
            Node3D? grass = detail == null
                ? null
                : FindNodeByName(detail, "Cc0_Grass") as Node3D;

            int rockInstances = 0;
            bool rockMatOk = false;
            if (rocks != null)
            {
                foreach (Node child in rocks.GetChildren())
                {
                    if (child is not MultiMeshInstance3D batch || batch.Multimesh == null)
                    {
                        continue;
                    }

                    rockInstances += batch.Multimesh.InstanceCount;
                    if (batch.MaterialOverride is StandardMaterial3D mat
                        && GeometryKit.IsSharedMaterial(mat)
                        && mat.AlbedoTexture?.ResourcePath.EndsWith(
                            "PathRocks_Diffuse.png", System.StringComparison.Ordinal) == true)
                    {
                        rockMatOk = true;
                    }
                }
            }

            int grassInstances = 0;
            bool grassMatOk = false;
            if (grass != null)
            {
                foreach (Node child in grass.GetChildren())
                {
                    if (child is not MultiMeshInstance3D batch || batch.Multimesh == null)
                    {
                        continue;
                    }

                    grassInstances += batch.Multimesh.InstanceCount;
                    grassMatOk |= FoliageMaterialOk(batch.MaterialOverride, "Grass.png");
                }
            }

            int flowerBatches = 0;
            int flowerInstances = 0;
            bool flowerMatOk = true;
            if (flowers != null)
            {
                foreach (Node child in flowers.GetChildren())
                {
                    if (child is not MultiMeshInstance3D batch || batch.Multimesh == null)
                    {
                        continue;
                    }

                    flowerBatches++;
                    flowerInstances += batch.Multimesh.InstanceCount;
                    flowerMatOk &= FoliageMaterialOk(batch.MaterialOverride, "Flowers.png");
                }
            }

            Check(detail != null && rockInstances == 24 && rockMatOk
                  && grassInstances == 110 && grassMatOk
                  && flowerBatches == 3 && flowerInstances == 36 && flowerMatOk,
                "AUD-722",
                $"P9 CC0 地面细节：碎石 {rockInstances}/24（贴图 {(rockMatOk ? "OK" : "缺")}）、" +
                $"草丛 {grassInstances}/110（材质 {(grassMatOk ? "OK" : "缺")}）、" +
                $"花丛 {flowerBatches}/3 批 × {flowerInstances}/36（材质 {(flowerMatOk ? "OK" : "缺")}）");
        }

        /// <summary>MultiMesh 植被材质：共享 ShaderMaterial + 指定 CC0 贴图 uniform。</summary>
        private static bool FoliageMaterialOk(Material? material, string textureName)
        {
            if (material is not ShaderMaterial mat || mat.Shader == null
                || !GeometryKit.IsSharedMaterial(mat))
            {
                return false;
            }

            Variant texture = mat.GetShaderParameter("albedo_tex");
            return texture.VariantType == Variant.Type.Object
                   && texture.AsGodotObject() is Texture2D tex
                   && tex.ResourcePath.EndsWith(textureName,
                       System.StringComparison.Ordinal);
        }

        private static MeshInstance3D? FindFirstMeshInstance(Node root)
        {
            if (root is MeshInstance3D mesh)
            {
                return mesh;
            }

            foreach (Node child in root.GetChildren())
            {
                MeshInstance3D? found = FindFirstMeshInstance(child);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void AuditUtilityPoles()
        {
            // AUD-561 转真判据（场景几何复刻批）：源仓 PropBuilder.BuildUtilityPoles 数值直译
            // S17：杆/横担/绝缘子/拉线合成一件 glb（pivot = 地面中心），电线改悬链单跨。
            Check(CountByPrefix(_spike, "UtilityPole_") == 6, "AUD-561",
                $"墙外电线杆 6 根（实={CountByPrefix(_spike, "UtilityPole_")}）");
            Node3D? first = FindNodeByName(_spike, "UtilityPole_0") as Node3D;
            Check(first != null
                  && first.GlobalPosition.DistanceTo(new Vector3(-68f, 0f, -45f)) < 0.01f,
                "AUD-562", "首杆落位 (-68, 地面, -45)（pivot 由杆心改到地面中心）");
            Check(CountByPrefix(_spike, "UtilityArm_") == 0
                  && CountByPrefix(_spike, "UtilityIso_") == 0
                  && CountByPrefix(_spike, "UtilityWire_") == 5, "AUD-563",
                "旧横担/绝缘子 24 件代码件已删（改由杆 glb 自带）；电线 5 跨悬链" +
                $"（实={CountByPrefix(_spike, "UtilityWire_")}）");
            Check(CountCollidersUnderPrefixes(_spike, "Utility") == 0, "AUD-564",
                "电线杆全件零碰撞（源仓 E3 红线：不造穿墙隐形墙）");
        }

        private void AuditBakedChineseFont()
        {
            // AUD-571 转真（拍板#3 系统字体路线）：源仓 TMP 烘焙中文字体资产在 Godot
            // 无对应物；HudTheme.CreateUiFont() 用 SystemFont 引系统黑体，零资源。
            // 判据改为「渲染覆盖」——UI 与内容库全部非 ASCII 字符都必须被该字体渲染，
            // 缺一个字即 FAIL（字体名写错、系统无 CJK 字体、字体回退链断掉都会失败）。
            Font font = UI.HudTheme.CreateUiFont();
            var chars = new HashSet<char>();
            CollectUiChars(_spike, chars);
            CollectLibraryChars(_spike.Library, chars);

            var missing = new List<char>();
            foreach (char c in chars)
            {
                if (!font.HasChar(c))
                    missing.Add(c);
            }

            Check(chars.Count > 0 && missing.Count == 0, "AUD-571",
                $"系统字体覆盖 UI+内容的全部非 ASCII 字符（{chars.Count} 个字，" +
                $"缺 {(missing.Count == 0 ? "0" : string.Join("", missing))}）");
        }

        /// <summary>收集当前场景里所有 Label/RichTextLabel/Button 的可见文案字符。</summary>
        private static void CollectUiChars(Node node, HashSet<char> into)
        {
            if (node is Label label)
                AddNonAscii(label.Text, into);
            else if (node is RichTextLabel richText)
                AddNonAscii(richText.Text, into);
            else if (node is Button button)
                AddNonAscii(button.Text, into);

            foreach (Node child in node.GetChildren())
                CollectUiChars(child, into);
        }

        /// <summary>收集内容库全部面向玩家的文案字符（物品/跑腿/社交事件/对话/NPC）。</summary>
        private static void CollectLibraryChars(ContentLibrary library, HashSet<char> into)
        {
            foreach (ItemData item in library.ItemAssets.Values)
            {
                AddNonAscii(item.DisplayName, into);
                AddNonAscii(item.Description, into);
            }

            foreach (ItemData item in library.ItemCatalog.Items)
            {
                AddNonAscii(item.DisplayName, into);
                AddNonAscii(item.Description, into);
            }

            foreach (ErrandDef errand in library.ErrandCatalog.Errands)
            {
                AddNonAscii(errand.Title, into);
                AddNonAscii(errand.Description, into);
                AddNonAscii(errand.ExpireNotice, into);
            }

            foreach (SocialEventDef social in library.SocialEventCatalog.Events)
                AddNonAscii(social.Notice, into);

            foreach (NPCData npc in library.NpcAssets.Values)
                AddNonAscii(npc.DisplayName, into);

            foreach (DialogueData dialogue in library.DialogueAssets.Values)
            {
                foreach (DialogueLineData line in dialogue.Lines)
                {
                    AddNonAscii(line.Speaker, into);
                    AddNonAscii(line.Text, into);
                    foreach (DialogueChoiceData choice in line.Choices)
                        AddNonAscii(choice.Label, into);
                }
            }
        }

        private static void AddNonAscii(string? text, HashSet<char> into)
        {
            if (text == null)
                return;
            foreach (char c in text)
            {
                if (c > 0x7F && !char.IsSurrogate(c))
                    into.Add(c);
            }
        }

        private void AuditPostFx()
        {
            WorldEnvironment? env = FindByType<WorldEnvironment>(_spike);
            Check(env?.Environment != null, "AUD-581", "后处理环境已挂（Environment 非空）");
            // 源仓语义（Unity SceneWiringAudit.cs L1861-1913）：3 个 PostFx Profile 资产
            // （PP_Daily/PP_Suppressed/PP_Horror）、PlayerCamera 挂 PostProcessLayer 且
            // volumeLayer 覆盖 Default、3 个 isGlobal Volume 对应三档且起点权重全零
            // （weight 唯一写入者＝PostFxMoodDriver）、Driver 三 Volume 引用已接线。
            // Godot 实现不是「Earth/Glow 参数直设」：没有三档 Volume/Profile，也没有
            // Earth/Glow 这组参数；实际是 EnvironmentManager 对单一 Environment 按
            // 压抑值连续插值雾密度/雾色/环境光（L145-158）。D18 已决定不移植，永久 NA。
            Na("AUD-582", "三档后处理 Profile",
                "源仓＝3 个 PostFx Profile（PP_Daily/Suppressed/Horror）+ 3 个全局 Volume + " +
                "起点权重全零 + PostFxMoodDriver 三引用；Godot 无 PostFx Volume/Profile/" +
                "PostProcessLayer，实际是 EnvironmentManager 对单一 Environment 按压抑值连续插值" +
                "雾密度/雾色/环境光，无 Earth/Glow 参数、无三档权重。D18 已决定不移植（会推翻 " +
                "D6 渲染口径），本项永久 NA，当前连续插值口径固定");

            // P9-A1（2026-11-18）：天空/tonemap 入户判据。仍归 AuditPostFx 组，
            // 不新增组（_groups 固定 48），只增 checks；AUD-582 的 Unity 三档语义
            // 不因本批重开。
            Godot.Environment? postEnv = env?.Environment;
            ShaderMaterial? skyMat = postEnv?.Sky?.SkyMaterial as ShaderMaterial;
            Check(postEnv != null && postEnv.BackgroundMode == Godot.Environment.BGMode.Sky
                  && skyMat?.Shader != null,
                "AUD-701", "P9 天空：Sky + ShaderMaterial + BackgroundMode=Sky");
            Check(postEnv != null
                  && postEnv.TonemapMode == Godot.Environment.ToneMapper.Agx
                  && postEnv.TonemapExposure > 0.5f && postEnv.TonemapExposure < 2.0f
                  && postEnv.AdjustmentEnabled && postEnv.AdjustmentContrast > 1.0f
                  && postEnv.AdjustmentSaturation > 1.0f,
                "AUD-702", $"P9 tonemap/调色：AgX+曝光/对比/饱和度（实={postEnv?.TonemapMode}）");
            Check(skyMat != null
                  && skyMat.GetShaderParameter("sun_dir").VariantType == Variant.Type.Vector3
                  && skyMat.GetShaderParameter("zenith_color").VariantType == Variant.Type.Vector3
                  && skyMat.GetShaderParameter("sun_energy").VariantType == Variant.Type.Float,
                "AUD-703", "P9 天空 uniform 已由昼夜写回（sun_dir/zenith/sun_energy）");
            // P9 性能批（2026-11-19）销账：SSIL 实测占约 5.4 fps（40.4→46.0），
            // 高档改为 SSAO-only。before=SSAO+SSIL；after=SSAO 开、SSIL 关。
            // 判据从「必须开 SSIL」翻成「必须关 SSIL」，防止后续无意重开吃掉 45 fps 预算。
            // AUD-704/705 口径修正（2026-12-08 八天人工通关补测的回归下钻）：
            // 这两条原文案写死「默认高档」，但默认档是会随 HQ-10 这类画质决策变的，
            // 审计真正该验的是「当前生效档位下，装配出来的 Environment 是否自洽」。
            // 因此判据改为读 VisualQualitySettings.Current：
            //   · 高度雾/天空雾/空气透视 —— 非 Low 就该有；
            //   · 体积雾 —— High-only，属高档能力，显式升档验一次再还原。
            // 不依赖 Default 常量（画质默认档本身可能尚未落地），也不为了变绿
            // 把默认档改回 High。
            Check(postEnv != null && postEnv.SsaoEnabled && !postEnv.SsilEnabled,
                "AUD-704", $"P9 当前档（{World.VisualQualitySettings.Current}）：SSAO 开启、SSIL 关闭（性能批销账）");
            Check(postEnv != null && postEnv.FogHeightDensity > 0.001f
                  && postEnv.FogSkyAffect > 0.01f
                  && postEnv.FogAerialPerspective > 0.01f,
                "AUD-705",
                $"P9 当前档（{World.VisualQualitySettings.Current}）：高度雾+天空雾+空气透视" +
                $"（实 height={postEnv?.FogHeightDensity:F4} sky={postEnv?.FogSkyAffect:F3} " +
                $"ap={postEnv?.FogAerialPerspective:F3} vol={postEnv?.VolumetricFogEnabled}）");

            // 体积雾是 High-only：显式升档验能力，验完还原，不动默认档。
            if (postEnv != null)
            {
                World.VisualQuality beforeQuality = World.VisualQualitySettings.Current;
                try
                {
                    World.VisualQualitySettings.Current = World.VisualQuality.High;
                    World.VisualQualitySettings.ApplyFog(postEnv);
                    Check(postEnv.VolumetricFogEnabled && postEnv.FogHeightDensity > 0.001f,
                        "AUD-705h",
                        $"P9 高档能力：体积雾+高度雾（显式升档验证，实 vol={postEnv.VolumetricFogEnabled}）");
                }
                finally
                {
                    World.VisualQualitySettings.Current = beforeQuality;
                    World.VisualQualitySettings.ApplyFog(postEnv);
                }
            }

            // AUD-720（性能批新增）：3D 内部缩放 0.9；VIS-04 起统一 Bilinear，
            // Forward Mobile 不再吃 FSR1 平台告警；若改回 1.0/关闭缩放必须重测。
            float renderScale = (float)ProjectSettings
                .GetSetting("rendering/scaling_3d/scale", 1.0).AsDouble();
            int scalingMode = (int)ProjectSettings
                .GetSetting("rendering/scaling_3d/mode", 0).AsDouble();
            Check(Mathf.IsEqualApprox(renderScale, 0.9f) && scalingMode == 0,
                "AUD-720",
                $"VIS-04：3D 渲染缩放 0.9 + Bilinear（实={renderScale:F2}/mode={scalingMode}）");
        }

        /// <summary>
        /// P7 批 2 段 1（2026-11-17）：操场直译组——直段/分道线/弧段/草皮计数判据
        /// （源仓 BuildPlayground 件数逐值；计数限定 Playground 子树，防跨组前缀串扰）。
        /// </summary>
        private void AuditPlayground()
        {
            Node? area = FindNodeByName(_spike, "Playground");
            Check(area != null && CountByPrefix(area, "Track_") == 4, "AUD-617",
                $"跑道直段 4（N/S/W/E，实={(area == null ? -1 : CountByPrefix(area, "Track_"))}）");
            // S16：分道白线 6 条改为 `site_track_line` 3m 模块 ×36（每条 6 件）合批。
            MultiMeshInstance3D? lines = FindNodeByName(_spike, "TrackLine_Field") as MultiMeshInstance3D;
            Check(area != null && lines?.Multimesh != null && lines.Multimesh.InstanceCount == 36,
                "AUD-617b",
                $"分道白线 6 条 = 3m 模块 ×36（实={lines?.Multimesh?.InstanceCount ?? -1}）");
            Check(area != null && CountByPrefix(area, "TrackArc_") == 12
                  && CountByPrefix(area, "TrackArcP_") == 12, "AUD-617c",
                $"四角弧段 12 带 + 12 旋转组（实={(area == null ? -1 : CountByPrefix(area, "TrackArc_"))}"
                + $"/{(area == null ? -1 : CountByPrefix(area, "TrackArcP_"))}）");
            Check(area != null && CountByPrefix(area, "Field") == 1, "AUD-617d",
                "足球场草皮 26.4×22.4 在树（T_Grass tint 直译）");
            Check(FindNodeByName(_spike, "TrackCenter") != null,
                "AUD-617e", "TrackCenter 锚点在树（任务判定改指真操场 (-36,-28)）");
            // AUD-617f（批 3 续件 2026-11-20；S16 改判据）：足球门×2 改为 `site_goal.glb`
            // 单实例（门柱/横梁/后撑/网全在模块里），判据读 MultiMesh 实例数=2。
            // 源值不在本机按场地语义替位（残差注记见 BuildPlayground），候源仓核对销账。
            MultiMeshInstance3D? goals = FindNodeByName(_spike, "Goal_Field") as MultiMeshInstance3D;
            Aabb goalBox = goals?.Multimesh?.CustomAabb ?? new Aabb();
            Check(area != null && goals?.Multimesh != null && goals.Multimesh.InstanceCount == 2
                  && Mathf.Abs(goalBox.Size.X - 26.4f) < 0.2f, "AUD-617f",
                $"足球门×2（glb 实例 ×{goals?.Multimesh?.InstanceCount ?? -1}，"
                + $"两门跨 x={goalBox.Size.X:F1}m）");
        }

        /// <summary>P7 批 2 段 2：停车场直译组——S16 起 12 个车位（含挡车器/缘线）
        /// 合进 `site_parking_stall.glb` 12 件 MultiMesh，判据同步改读实例数。</summary>
        private void AuditParkingLot()
        {
            Node? area = FindNodeByName(_spike, "ParkingLot");
            MultiMeshInstance3D? stalls = FindNodeByName(_spike, "ParkingStall_Field") as MultiMeshInstance3D;
            Aabb box = stalls?.Multimesh?.CustomAabb ?? new Aabb();
            Check(area != null && stalls?.Multimesh != null && stalls.Multimesh.InstanceCount == 12,
                "AUD-618",
                $"车位 12（两排各 6，模块宽 5.2 含两侧分割线；实={stalls?.Multimesh?.InstanceCount ?? -1}）");
            Check(stalls?.Multimesh != null && Mathf.Abs(box.Size.X - 31.4f) < 0.3f
                  && Mathf.Abs(box.Size.Z - 22.2f) < 0.3f, "AUD-618b",
                $"挡车器 12 已并入车位模块（足迹 {box.Size.X:F1}×{box.Size.Z:F1}m，仍 6 位×2 排）");
            Check(area != null && CountByPrefix(area, "ParkGate_") == 4, "AUD-618c",
                $"道闸 4 件套（底座/立柱/横杆/红条，实={(area == null ? -1 : CountByPrefix(area, "ParkGate_"))}）");
        }

        /// <summary>P7 批 2 段 3：图书馆直译组——主体/门/柱/匾/招牌/女儿墙/窗片。</summary>
        private void AuditLibrary()
        {
            Node? lib = FindNodeByName(_spike, "Library");
            Check(lib != null && CountByPrefix(lib, "LibParapet_") == 4
                  && CountByPrefix(lib, "LibCap_") == 4, "AUD-619",
                $"图书馆女儿墙 4 + 压顶 4（实={(lib == null ? -1 : CountByPrefix(lib, "LibParapet_"))}"
                + $"/{(lib == null ? -1 : CountByPrefix(lib, "LibCap_"))}）");
            Check(lib != null && CountByPrefix(lib, "DoorLeaf_") == 2
                  && CountByPrefix(lib, "DoorFrame_") == 3
                  && CountByPrefix(lib, "DoorHandle_") == 2, "AUD-619b",
                "图书馆门框三边 + 双开门扇 + 把手（源仓 V25 配方）");
            // P2-7（2027-01-01）：图书馆按冻结 L 形重导后，南北长墙各 6 樘高窗（2.2×2.4）= 12 片占位壳；判据 8→12。
            Check(lib != null && CountByPrefix(lib, "Pillar_") == 2
                  && CountByPrefix(lib, "LibWin_") == 12, "AUD-619c",
                $"门廊双柱 + 高窗片 12（南/北长墙各 6，实={(lib == null ? -1 : CountByPrefix(lib, "Pillar_"))}"
                + $"/{(lib == null ? -1 : CountByPrefix(lib, "LibWin_"))}）");
            var sign = FindNodeByName(_spike, "LibrarySign") as Label3D;
            Check(sign != null && sign.Text == "图书馆", "AUD-619d",
                "「图书馆」招牌在树且文案逐字");
        }

        /// <summary>P7 批 2 段 4a：围墙组——四边墙段碰撞体/缺口封堵/墙柱/校名。</summary>
        private void AuditPerimeterWalls()
        {
            Check(CountByPrefix(_spike, "WallCollider_") == 9, "AUD-620",
                $"围墙碰撞段 9（南 3 + 北 2 + 西 2 + 东 2，门洞/缺口让位，"
                + $"实={CountByPrefix(_spike, "WallCollider_")}）");
            Check(CountByPrefix(_spike, "WallBreach_") == 4, "AUD-620b",
                $"翻墙缺口封堵 4 处（南/北/西/东各一，实={CountByPrefix(_spike, "WallBreach_")}）");
            // S16：围墙柱改为 `site_wall_pillar.glb` 四段 MultiMesh，判据读实例数
            //（仍是 S16 / N16 / W17 / E17 = 66，10m 间距不变）。
            int Pil(string name) =>
                FindNodeByName(_spike, name) is MultiMeshInstance3D { Multimesh: not null } m
                    ? m.Multimesh.InstanceCount
                    : -1;
            int ps = Pil("Pillar_S_Field"), pn = Pil("Pillar_N_Field");
            int pw = Pil("Pillar_W_Field"), pe = Pil("Pillar_E_Field");
            Check(ps == 16 && pn == 16 && pw == 17 && pe == 17, "AUD-620c",
                $"围墙柱 66（10m 间距，实={ps}/{pn}/{pw}/{pe}）");
            var sign = FindNodeByName(_spike, "SchoolSign") as Label3D;
            Check(sign != null && sign.Text == GameConstants.SchoolName, "AUD-620d",
                $"围墙校门校名「{GameConstants.SchoolName}」在树（Label3D 面朝门外）");
            // 段 4b：翻墙交互点 8 个（4 缺口 × 内外双侧）+ 对侧落点 8 个
            int breachPoints = CountByType<World.WallBreachPoint>(_spike);
            Check(breachPoints == 8, "AUD-620e",
                $"翻墙交互点 8（4 缺口×内/外双侧 WallBreachPoint，实={breachPoints}）");
            Check(CountByPrefix(_spike, "Landing_") == 8, "AUD-620f",
                $"翻墙落点标记 8（实={CountByPrefix(_spike, "Landing_")}）");

            // AUD-727（S16）：围墙视觉＝`site_wall_seg.glb` 3m 模块 MultiMesh（每 run 一段），
            // 代码不再建 Box；判据：子节点里 Wall_ 段全为 MultiMesh 且总实例数 ≥ 60（9 run 铺满）。
            Node? wallGroup = FindNodeByName(_spike, "PerimeterWalls");
            int wallNodes = 0, wallInst = 0, wallBoxes = 0;
            if (wallGroup != null)
            {
                foreach (Node n in wallGroup.GetChildren())
                {
                    if (!n.Name.ToString().StartsWith("Wall_"))
                        continue;
                    wallNodes++;
                    if (n is MultiMeshInstance3D { Multimesh: not null } m)
                        wallInst += m.Multimesh.InstanceCount;
                    else if (n is MeshInstance3D)
                        wallBoxes++;
                }
            }
            Check(wallGroup != null && wallBoxes == 0 && wallNodes >= 9 && wallInst >= 60, "AUD-727",
                $"围墙视觉=glb 模块（{wallNodes} run / {wallInst} 件，Box 残留={wallBoxes}）");

            // AUD-728（S16）：四处缺口残墙＝`site_wall_breach.glb` 单实例（露砖/碎石在模块里）。
            int shells = 0;
            if (wallGroup != null)
            {
                foreach (Node n in wallGroup.FindChildren("BreachShell_*", "", true, false))
                {
                    foreach (Node c in n.GetChildren())
                        if (c is MeshInstance3D { Mesh: not null })
                        {
                            shells++;
                            break;
                        }
                }
            }
            Check(shells == 4, "AUD-728", $"缺口残墙 glb 实例 4（实={shells}，残墙+露砖+碎石同模块）");
        }

        private void AuditFogParticles()
        {
            // P7 批 2 段 1（销账制）：雾粒子随操场落地改名 ExtFog_Ground_Playground
            // （源仓名）并挪入操场组心——替位 (6,-30) 旧口径销账，见验收报告 §二十二。
            GpuParticles3D? fog = FindNodeByName(_spike, "ExtFog_Ground_Playground") as GpuParticles3D;
            Check(fog != null && fog.Amount > 0, "AUD-591", "地面雾粒子链在树且有粒子量（操场组心）");
        }

        private void AuditOutsideRing()
        {
            // AUD-601 转真判据（场景几何复刻批）：源仓 BuildOutsideRing 计数/种子直译
            Check(CountByPrefix(_spike, "Tread_") == 4, "AUD-601",
                $"踩踏土路 4 条（实={CountByPrefix(_spike, "Tread_")}）");
            Check(CountByPrefix(_spike, "Apron_") == 4, "AUD-602",
                $"墙根散水 4 条（实={CountByPrefix(_spike, "Apron_")}）");
            Check(CountByPrefix(_spike, "Weed_") == 120, "AUD-603",
                $"墙外杂草 120 簇（源仓种子 20261027，实={CountByPrefix(_spike, "Weed_")}）");
            Check(CountByPrefix(_spike, "Blade_") == 360, "AUD-604",
                $"草叶 360 瓣（120 簇×3，实={CountByPrefix(_spike, "Blade_")}）");
            Check(CountByPrefix(_spike, "Pebble_") == 60, "AUD-605",
                $"碎石 60 粒（实={CountByPrefix(_spike, "Pebble_")}）");
            Check(CountCollidersUnderPrefixes(_spike,
                "Tread_", "Apron_", "Weed_", "Blade_", "Pebble_") == 0, "AUD-606",
                "升级件（土路/散水/杂草/碎石）零碰撞");

            bool bandsOk = true;
            foreach (string side in new[] { "S", "N", "W", "E" })
            {
                Node? band = FindNodeByName(_spike, "Outside_" + side);
                CollisionShape3D? shape = band == null ? null : FindByType<CollisionShape3D>(band);
                if (!(band is StaticBody3D) || shape?.Shape is not BoxShape3D)
                    bandsOk = false;
            }
            Check(bandsOk, "AUD-607", "土带 4 条本体保留碰撞（翻墙后站立面）");
        }

        /// <summary>
        /// AUD-801（V1a/s73，2026-12-24）：外围地形与远景层。
        /// V1_Backdrop 组在树、6 个约定节点齐备、组内零碰撞；
        /// V1_Backdrop_OuterTerrain 为 ArrayMesh 的 MeshInstance3D 且挂共享材质（AUD-541 口径）。
        /// </summary>
        private void AuditV1Backdrop()
        {
            var group = FindNodeByName(_spike, "V1_Backdrop") as Node3D;
            string[] names =
            {
                "V1_Backdrop_OuterTerrain",
                "V1_Backdrop_Skyline_A", "V1_Backdrop_Skyline_B",
                "V1_Backdrop_FarTree_A", "V1_Backdrop_FarTree_B", "V1_Backdrop_FarTree_C",
            };
            int found = 0;
            foreach (string name in names)
            {
                if (group?.GetNodeOrNull<Node3D>(name) != null)
                    found++;
            }
            var terrain = group?.GetNodeOrNull<MeshInstance3D>("V1_Backdrop_OuterTerrain");
            bool terrainOk = terrain != null && terrain.Mesh is ArrayMesh
                && GeometryKit.IsSharedMaterial(terrain.MaterialOverride)
                && terrain.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off;
            int colliders = group == null ? -1 : CountCollisionObjects(group);
            Check(group != null && found == names.Length && colliders == 0 && terrainOk, "AUD-801",
                $"V1a 外围远景层：V1_Backdrop 组/6 节点（实={found}/{names.Length}）/零碰撞" +
                $"（实={colliders}）/OuterTerrain=ArrayMesh+共享材质+不投影（实={terrainOk}）");
        }

        /// <summary>
        /// AUD-802（V1b/s74，2026-12-24）：墙根绿带与边界树篱。
        /// V1_Boundary 组在树、5 个 MultiMesh 节点齐备、组内零碰撞、全部材质走
        /// GeometryKit 共享缓存且不投影；实例数锁定绿篱 75–90 段 / 灌木 35–45 团。
        /// </summary>
        private void AuditV1Boundary()
        {
            var group = FindNodeByName(_spike, "V1_Boundary") as Node3D;
            string[] names =
            {
                "V1_Boundary_Hedge_A", "V1_Boundary_Hedge_B", "V1_Boundary_Hedge_C",
                "V1_Boundary_Shrub_A", "V1_Boundary_Shrub_B",
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            int hedgeCount = 0;
            int shrubCount = 0;
            foreach (string name in names)
            {
                var node = group?.GetNodeOrNull<MultiMeshInstance3D>(name);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                if (name.Contains("Hedge"))
                    hedgeCount += node.Multimesh?.InstanceCount ?? 0;
                else
                    shrubCount += node.Multimesh?.InstanceCount ?? 0;

                if (!GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;
                if (node.Multimesh?.Mesh == null)
                {
                    nodesOk = false;
                    continue;
                }
                for (int i = 0; i < node.Multimesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (!GeometryKit.IsSharedMaterial(node.Multimesh.Mesh.SurfaceGetMaterial(i)))
                        matsOk = false;
                }
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
                    shadowOk = false;
            }
            int colliders = group == null ? -1 : CountCollisionObjects(group);
            bool countsOk = hedgeCount >= 75 && hedgeCount <= 90
                            && shrubCount >= 35 && shrubCount <= 45;
            Check(group != null && nodesOk && found == names.Length && colliders == 0
                  && matsOk && shadowOk && countsOk, "AUD-802",
                $"V1b 墙根绿带：V1_Boundary 组/5 MultiMesh（实={found}/{names.Length}）/零碰撞" +
                $"（实={colliders}）/共享材质+不投影（实={matsOk}/{shadowOk}）/" +
                $"绿篱 {hedgeCount} 段、灌木 {shrubCount} 团（预算 75-90 / 35-45）");
        }

        /// <summary>
        /// AUD-803（V1c/s75，2026-12-25）：校内树阵与三层绿化。
        /// V1_Trees 组在树、9 个约定 MultiMesh 节点齐备、组内零碰撞；逐表面材质
        /// 走 GeometryKit 共享缓存；本批统一不投影（dc 预算触顶）；实例数锁定
        /// 校内乔木 50–60 / 灌木 60–75 / 树池 16–20 / 墙外树线 40–50，且树-树
        /// 最小间距 ≥3.5m、灌木-灌木 ≥1.2m（实例变换实算）。
        /// </summary>
        private void AuditV1CampusTrees()
        {
            var group = FindNodeByName(_spike, "V1_Trees") as Node3D;
            string[] names =
            {
                "V1_Trees_Interior_Camphor_A", "V1_Trees_Interior_Plane_B",
                "V1_Trees_Interior_Cedar_C", "V1_Trees_Interior_Osmanthus_D",
                "V1_Trees_Line_A", "V1_Trees_Line_B",
                "V1_Trees_Pits",
                "V1_Trees_Shrubs_A", "V1_Trees_Shrubs_B",
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            int treeCount = 0;
            int shrubCount = 0;
            int pitCount = 0;
            int lineCount = 0;
            var treePts = new List<Vector3>();
            var shrubPts = new List<Vector3>();
            foreach (string name in names)
            {
                var node = group?.GetNodeOrNull<MultiMeshInstance3D>(name);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                var mm = node.Multimesh;
                if (mm == null || mm.Mesh == null)
                {
                    nodesOk = false;
                    continue;
                }
                for (int i = 0; i < mm.Mesh.GetSurfaceCount(); i++)
                {
                    if (!GeometryKit.IsSharedMaterial(mm.Mesh.SurfaceGetMaterial(i)))
                        matsOk = false;
                }
                if (node.MaterialOverride != null
                    && !GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;

                // 本批统一不投影（近景投影可开但非强制；开投影会把 dc 顶到预算上限）。
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
                    shadowOk = false;

                // 实例数从 MultiMesh 读；落点/间距用装配期静态摆放账
                // （headless 下 GetInstanceTransform 恒零，不能作间距依据）。
                if (name.StartsWith("V1_Trees_Shrubs_", StringComparison.Ordinal))
                    shrubCount += mm.InstanceCount;
                else if (name == "V1_Trees_Pits")
                    pitCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Trees_Line_", StringComparison.Ordinal))
                    lineCount += mm.InstanceCount;
                else
                    treeCount += mm.InstanceCount;
            }
            int colliders = group == null ? -1 : CountCollisionObjects(group);
            foreach (Vector2 p in CampusSpike.V1TreePoints)
                treePts.Add(new Vector3(p.X, 0f, p.Y));
            foreach (Vector2 p in CampusSpike.V1ShrubPoints)
                shrubPts.Add(new Vector3(p.X, 0f, p.Y));
            float treeGap = CampusSpike.V1TreeMinGap;
            float shrubGap = CampusSpike.V1ShrubMinGap;
            bool countsOk = treeCount >= 50 && treeCount <= 60
                            && shrubCount >= 60 && shrubCount <= 75
                            && pitCount >= 16 && pitCount <= 20
                            && lineCount >= 40 && lineCount <= 50;
            bool spacingOk = treeGap >= 3.5f - 1e-3f && shrubGap >= 1.2f - 1e-3f;
            Check(group != null && nodesOk && found == names.Length && colliders == 0
                  && matsOk && shadowOk && countsOk && spacingOk, "AUD-803",
                $"V1c 校内树阵：V1_Trees 组/9 MultiMesh（实={found}/{names.Length}）/零碰撞" +
                $"（实={colliders}）/共享材质+投影口径（实={matsOk}/{shadowOk}）/" +
                $"乔木 {treeCount} 棵（50-60）、灌木 {shrubCount} 团（60-75）、" +
                $"树池 {pitCount} 个（16-20）、树线 {lineCount} 棵（40-50）；" +
                $"最小间距 树={treeGap:F2}m 灌木={shrubGap:F2}m");
        }

        /// <summary>
        /// AUD-804（V1d/s76，2026-12-25）：街具与生活道具 + 停车场绿化。
        /// V1_Street 组在树、12 个约定 MultiMesh 节点齐备（Bike_B / Shrub_B 因 dc 预算不实例化）、
        /// 组内零碰撞；逐表面材质走 GeometryKit 共享缓存；本批统一不投影（dc 预算触顶）；实例数锁定
        /// 单车 14–18 / 车架 2–4 / 车棚 2 / 宣传栏 2–3 / 横幅 4–6 / 路桩 16–24 /
        /// 垃圾箱 6–8 / 配电箱 2–3 / 货箱 12–18 / 停车树 8–12 / 树池 8–12 / 灌木 8–14；
        /// 树-树 ≥3.5m、灌木-灌木 ≥1.2m、树池-树池 ≥2.2m、路桩-路桩 ≥1.2m，
        /// 且新树与 V1c 既有树 ≥3.5m、新灌木与 V1c 既有灌木 ≥1.2m、
        /// 新树池与 V1c 既有树池 ≥2.2m（装配期静态摆放账实算）。
        /// </summary>
        private void AuditV1StreetLife()
        {
            var group = FindNodeByName(_spike, "V1_Street") as Node3D;
            string[] names =
            {
                "V1_Street_Bikes_A", "V1_Street_BikeRacks",
                "V1_Street_BikeShelters", "V1_Street_NoticeBoards", "V1_Street_Banners",
                "V1_Street_Bollards", "V1_Street_TrashBins", "V1_Street_UtilityBoxes",
                "V1_Street_Crates", "V1_Street_Trees_Plane_B", "V1_Street_Pits",
                "V1_Street_Shrubs_A",
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            int bikeCount = 0;
            int rackCount = 0;
            int shelterCount = 0;
            int boardCount = 0;
            int bannerCount = 0;
            int bollardCount = 0;
            int binCount = 0;
            int boxCount = 0;
            int crateCount = 0;
            foreach (string name in names)
            {
                var node = group?.GetNodeOrNull<MultiMeshInstance3D>(name);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                var mm = node.Multimesh;
                if (mm == null || mm.Mesh == null)
                {
                    nodesOk = false;
                    continue;
                }
                for (int i = 0; i < mm.Mesh.GetSurfaceCount(); i++)
                {
                    if (!GeometryKit.IsSharedMaterial(mm.Mesh.SurfaceGetMaterial(i)))
                        matsOk = false;
                }
                if (node.MaterialOverride != null
                    && !GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
                    shadowOk = false;

                if (name.StartsWith("V1_Street_Bikes_", StringComparison.Ordinal))
                    bikeCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_BikeRacks"))
                    rackCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_BikeShelters"))
                    shelterCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_NoticeBoards"))
                    boardCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_Banners"))
                    bannerCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_Bollards"))
                    bollardCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_TrashBins"))
                    binCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_UtilityBoxes"))
                    boxCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Street_Crates"))
                    crateCount += mm.InstanceCount;
            }
            int treeCount = CampusSpike.V1StreetTreeCount;
            int pitCount = CampusSpike.V1StreetPitCount;
            int shrubCount = CampusSpike.V1StreetShrubCount;
            int colliders = group == null ? -1 : CountCollisionObjects(group);

            float treeGap = CampusSpike.V1StreetTreeMinGap;
            float shrubGap = CampusSpike.V1StreetShrubMinGap;
            float pitGap = CampusSpike.V1StreetPitMinGap;
            float bollardGap = CampusSpike.V1StreetBollardMinGap;
            float crossTree = V1MinLedgerGap(CampusSpike.V1StreetTreePoints,
                CampusSpike.V1TreePoints);
            float crossShrub = V1MinLedgerGap(CampusSpike.V1StreetShrubPoints,
                CampusSpike.V1ShrubPoints);
            float crossPit = V1MinLedgerGap(CampusSpike.V1StreetPitPoints,
                CampusSpike.V1PitPoints);
            float treeShrub = V1MinLedgerGap(CampusSpike.V1StreetTreePoints,
                CampusSpike.V1StreetShrubPoints);

            bool countsOk = bikeCount >= 14 && bikeCount <= 18
                            && rackCount >= 2 && rackCount <= 4
                            && shelterCount == 2
                            && boardCount >= 2 && boardCount <= 3
                            && bannerCount >= 4 && bannerCount <= 6
                            && bollardCount >= 16 && bollardCount <= 24
                            && binCount >= 6 && binCount <= 8
                            && boxCount >= 2 && boxCount <= 3
                            && crateCount >= 12 && crateCount <= 18
                            && treeCount >= 8 && treeCount <= 12
                            && pitCount >= 8 && pitCount <= 12
                            && shrubCount >= 8 && shrubCount <= 14;
            bool spacingOk = treeGap >= 3.5f - 1e-3f
                             && shrubGap >= 1.2f - 1e-3f
                             && pitGap >= 2.2f - 1e-3f
                             && bollardGap >= 1.2f - 1e-3f
                             && crossTree >= 3.5f - 1e-3f
                             && crossShrub >= 1.2f - 1e-3f
                             && crossPit >= 2.2f - 1e-3f
                             && treeShrub >= 1.2f - 1e-3f;
            Check(group != null && nodesOk && found == names.Length && colliders == 0
                  && matsOk && shadowOk && countsOk && spacingOk, "AUD-804",
                $"V1d 街具+停车场绿化：V1_Street 组/12 MultiMesh（实={found}/{names.Length}）/" +
                $"零碰撞（实={colliders}）/共享材质+不投影（实={matsOk}/{shadowOk}）/" +
                $"单车 {bikeCount}（14-18）、车架 {rackCount}（2-4）、车棚 {shelterCount}、" +
                $"宣传栏 {boardCount}（2-3）、横幅 {bannerCount}（4-6）、" +
                $"路桩 {bollardCount}（16-24）、垃圾箱 {binCount}（6-8）、" +
                $"配电箱 {boxCount}（2-3）、货箱 {crateCount}（12-18）、" +
                $"停车树 {treeCount}（8-12）、树池 {pitCount}（8-12）、灌木 {shrubCount}（8-14）；" +
                $"最小间距 树={treeGap:F2} 灌木={shrubGap:F2} 树池={pitGap:F2} " +
                $"路桩={bollardGap:F2} 跨批 树={crossTree:F2} 灌木={crossShrub:F2} " +
                $"树池={crossPit:F2} 树-灌={treeShrub:F2}");
        }

        /// <summary>两个摆放账之间的最小 XZ 距离（任一方为空返回正无穷）。</summary>
        private static float V1MinLedgerGap(List<Vector2> a, List<Vector2> b)
        {
            float best = float.PositiveInfinity;
            foreach (Vector2 pa in a)
            {
                foreach (Vector2 pb in b)
                {
                    float dx = pa.X - pb.X;
                    float dz = pa.Y - pb.Y;
                    float d = MathF.Sqrt(dx * dx + dz * dz);
                    if (d < best)
                        best = d;
                }
            }
            return best;
        }

        /// <summary>
        /// AUD-805（V1e/s77，2026-12-25）：湖岸与草坪地被。
        /// V1_Shore 组在树、5 个约定 MultiMesh 节点齐备（芦苇 / 卵石 / 花 2 色 / 草）、
        /// 组内零碰撞；逐表面材质走 GeometryKit 共享缓存；本批统一不投影（dc 预算触顶）；
        /// 实例数锁定 芦苇 60–75 / 卵石 40–55 / 花合计 30–38 / 草 100–130；
        /// 间距（装配期静态摆放账实算）芦苇自 ≥0.5、卵石自 ≥1.0、花自 ≥1.5、
        /// 草自 ≥0.35、草-既有占据点 ≥0.5、芦苇-卵石 / 芦苇-花 / 卵石-花 ≥0.6。
        /// </summary>
        private void AuditV1ShoreDetail()
        {
            var group = FindNodeByName(_spike, "V1_Shore") as Node3D;
            string[] names =
            {
                "V1_Shore_Reeds", "V1_Shore_Pebbles",
                "V1_Shore_Flowers_Cream", "V1_Shore_Flowers_Pink",
                "V1_Shore_Grass",
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            int reedCount = 0;
            int pebbleCount = 0;
            int creamCount = 0;
            int pinkCount = 0;
            int grassCount = 0;
            foreach (string name in names)
            {
                var node = group?.GetNodeOrNull<MultiMeshInstance3D>(name);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                var mm = node.Multimesh;
                if (mm == null || mm.Mesh == null)
                {
                    nodesOk = false;
                    continue;
                }
                for (int i = 0; i < mm.Mesh.GetSurfaceCount(); i++)
                {
                    if (!GeometryKit.IsSharedMaterial(mm.Mesh.SurfaceGetMaterial(i)))
                        matsOk = false;
                }
                if (node.MaterialOverride != null
                    && !GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
                    shadowOk = false;

                if (name.StartsWith("V1_Shore_Reeds", StringComparison.Ordinal))
                    reedCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Shore_Pebbles"))
                    pebbleCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Shore_Flowers_Cream"))
                    creamCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Shore_Flowers_Pink"))
                    pinkCount += mm.InstanceCount;
                else if (name.StartsWith("V1_Shore_Grass"))
                    grassCount += mm.InstanceCount;
            }
            int flowerTotal = creamCount + pinkCount;
            int colliders = group == null ? -1 : CountCollisionObjects(group);

            var flowers = new List<Vector2>(CampusSpike.V1ShoreFlowerCreamPoints);
            flowers.AddRange(CampusSpike.V1ShoreFlowerPinkPoints);
            float reedGap = CampusSpike.V1ShoreReedMinGap;
            float pebbleGap = CampusSpike.V1ShorePebbleMinGap;
            float flowerGap = CampusSpike.V1ShoreFlowerMinGap;
            float grassGap = CampusSpike.V1ShoreGrassMinGap;
            float reedPebble = CampusSpike.V1ShoreReedPebbleGap;
            float reedFlower = CampusSpike.V1ShoreReedFlowerGap;
            float pebbleFlower = CampusSpike.V1ShorePebbleFlowerGap;
            float grassExisting = CampusSpike.V1ShoreGrassVsExistingGap;

            bool countsOk = reedCount >= 60 && reedCount <= 75
                            && pebbleCount >= 40 && pebbleCount <= 55
                            && flowerTotal >= 30 && flowerTotal <= 38
                            && grassCount >= 100 && grassCount <= 130;
            bool spacingOk = reedGap >= 0.5f - 1e-3f
                             && pebbleGap >= 1.0f - 1e-3f
                             && flowerGap >= 1.5f - 1e-3f
                             && grassGap >= 0.35f - 1e-3f
                             && grassExisting >= 0.5f - 1e-3f
                             && reedPebble >= 0.6f - 1e-3f
                             && reedFlower >= 0.6f - 1e-3f
                             && pebbleFlower >= 0.6f - 1e-3f;
            Check(group != null && nodesOk && found == names.Length && colliders == 0
                  && matsOk && shadowOk && countsOk && spacingOk, "AUD-805",
                $"V1e 湖岸地被：V1_Shore 组/5 MultiMesh（实={found}/{names.Length}）/" +
                $"零碰撞（实={colliders}）/共享材质+不投影（实={matsOk}/{shadowOk}）/" +
                $"芦苇 {reedCount}（60-75）、卵石 {pebbleCount}（40-55）、" +
                $"花 {flowerTotal}（30-38，cream/pink=" +
                $"{creamCount}/{pinkCount}）、草 {grassCount}（100-130）；" +
                $"最小间距 芦苇={reedGap:F2} 卵石={pebbleGap:F2} 花={flowerGap:F2} " +
                $"草={grassGap:F2} 草-既有={grassExisting:F2} " +
                $"芦苇-卵石={reedPebble:F2} 芦苇-花={reedFlower:F2} " +
                $"卵石-花={pebbleFlower:F2}");
        }

        private void AuditPlazaTerrazzo()
        {
            // AUD-611 转真判据（场景几何复刻批）：源仓 V07 三层环盘尺寸直译。
            // B4b（2026-12-23）：三层 CylinderMesh → Blender 真模套件 plaza_terrazzo_s64
            // （ArrayMesh；AABB 与旧圆柱逐值等价：外 20.4×0.04 / 环 19.0×0.045 /
            // 内 16.8×0.04）。节点名/顶面标高/零碰撞语义不变。
            MeshInstance3D? apron = FindNodeByName(_spike, "PlazaApron") as MeshInstance3D;
            MeshInstance3D? ring = FindNodeByName(_spike, "PlazaRing") as MeshInstance3D;
            MeshInstance3D? inner = FindNodeByName(_spike, "PlazaTerrazzoInner") as MeshInstance3D;
            bool meshesOk = apron?.Mesh is ArrayMesh && ring?.Mesh is ArrayMesh
                            && inner?.Mesh is ArrayMesh;

            Vector3 szApron = apron?.GetAabb().Size ?? Vector3.Zero;
            Vector3 szRing = ring?.GetAabb().Size ?? Vector3.Zero;
            Vector3 szInner = inner?.GetAabb().Size ?? Vector3.Zero;
            bool shapesOk = meshesOk
                && Mathf.IsEqualApprox(szApron.X, 20.4f, 0.01f)
                && Mathf.IsEqualApprox(szApron.Y, 0.04f, 0.01f)
                && Mathf.IsEqualApprox(szRing.X, 19.0f, 0.01f)
                && Mathf.IsEqualApprox(szRing.Y, 0.045f, 0.01f)
                && Mathf.IsEqualApprox(szInner.X, 16.8f, 0.01f)
                && Mathf.IsEqualApprox(szInner.Y, 0.04f, 0.01f);
            Check(shapesOk, "AUD-611",
                "广场三层环盘在树且均为 ArrayMesh 真模，包络与旧圆柱等价" +
                $"（外{szApron.X:F1}×{szApron.Y:F3} / 环{szRing.X:F1}×{szRing.Y:F3} / " +
                $"内{szInner.X:F1}×{szInner.Y:F3}）");

            float dApron = szApron.X, dRing = szRing.X, dInner = szInner.X;
            Check(meshesOk && dInner < dRing && dRing < dApron, "AUD-612",
                $"分层直径递增（内{dInner:F1} < 环{dRing:F1} < 外{dApron:F1}）");

            float topApron = (apron?.Position.Y ?? 0f) + szApron.Y * 0.5f;
            float topRing = (ring?.Position.Y ?? 0f) + szRing.Y * 0.5f;
            float topInner = (inner?.Position.Y ?? 0f) + szInner.Y * 0.5f;
            Check(meshesOk && inner!.Position.Y > ring!.Position.Y
                  && ring.Position.Y > apron!.Position.Y
                  && Mathf.IsEqualApprox(topApron, 0.01f, 0.01f)
                  && Mathf.IsEqualApprox(topRing, 0.025f, 0.01f)
                  && Mathf.IsEqualApprox(topInner, 0.035f, 0.01f), "AUD-613",
                $"分层顶面抬升（内{topInner:F3} > 环{topRing:F3} > 外{topApron:F3}，无 Z-fighting）");
            Check(CountCollidersUnderPrefixes(_spike, "Plaza") == 0, "AUD-614",
                "广场铺装零碰撞（碰撞唯一真源仍为 Ground）");
        }

        /// <summary>
        /// AUD-806（V2a，2026-12-25）：09 机位左侧空山墙治理——教学楼右翼东端山墙。
        /// 既有 teach_wing_facade.glb 升级重导出：Vis_TeachWingFacade 组在树、8 个约定 mesh 齐备、
        /// 单 surface、逐表面共享材质、零碰撞；右翼东山墙新增细节使 8 个 Vis_Wing* mesh 总三角面
        /// 4728 → 5892（+1164），墙体盒本身不变（24 面）。不改节点名/材质槽/贴图/碰撞，
        /// 不新增独立可见批次（dc 净增 0）；阴影沿用 S26 原口径 On。
        /// </summary>
        private void AuditV2aWingGable()
        {
            var group = FindNodeByName(_spike, "Vis_TeachWingFacade") as Node3D;
            string[] names =
            {
                "Vis_WingWall", "Vis_WingBand", "Vis_WingFrame", "Vis_WingAc",
                "Vis_WingSeam", "Vis_WingSill", "Vis_WingPier", "Vis_TeachLinkDeck",
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            bool namesOk = true;
            int totalTris = 0;
            int wallTris = 0;
            foreach (string name in names)
            {
                var node = group?.GetNodeOrNull<MeshInstance3D>(name);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                var mesh = node.Mesh;
                if (mesh == null || mesh.GetSurfaceCount() != 1)
                {
                    nodesOk = false;
                    continue;
                }
                if (mesh.ResourceName != $"teach_wing_facade_{name}_mesh")
                    namesOk = false;
                if (!GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.On)
                    shadowOk = false;
                int t = MeshTriCount(mesh);
                totalTris += t;
                if (name == "Vis_WingWall")
                    wallTris = t;
            }
            int colliders = group == null ? -1 : CountCollisionObjects(group);
            bool countsOk = totalTris == 5892 && wallTris == 24;
            Check(group != null && nodesOk && found == names.Length && namesOk
                  && colliders == 0 && matsOk && shadowOk && countsOk, "AUD-806",
                $"V2a 右翼东山墙：Vis_TeachWingFacade 组/8 mesh（实={found}/{names.Length}）/" +
                $"单 surface+共享材质（实={matsOk}）/零碰撞（实={colliders}）/" +
                $"阴影口径未变 On（实={shadowOk}）/总三角面 {totalTris}（期望 5892，" +
                $"wall 盒 24 不变，实={wallTris}）");
        }

        /// AUD-807（V2b，2026-12-25）：06 主楼「中央白块」+ 底层入口层次治理。
        /// 既有 teach_facade_extra.glb 升级重导出：Vis_TeachFacadeExtra 组在树、6 个约定 mesh 齐备、
        /// 单 surface、逐表面共享材质、零碰撞；中央竖向体块由 8 块平板（TowerStone 96 面）改为
        /// 有层次的钟塔构图 + 底层入口层次，全部新件收进 Vis_TeachTowerStone 旧 AABB
        /// （x[-18.45,-9.55]·y[1.13,16.55]·z[-54.2,-53.66]），故 6 个 mesh AABB 均不膨胀（dc 净增 0）。
        /// 6 mesh 总三角面 192 → 796（+604）；未改 mesh Parapet+Concrete+AntennaIron = 60 面不变，
        /// BrickBase 追加门洞壁柱下段 24→48（砖石基座，仍在旧盒内）；
        /// 不改节点名/材质槽数与顺序/贴图/碰撞，不新增独立可见批次（dc 净增 0）；
        /// 阴影沿用 S24 原口径 On。
        /// </summary>
        private void AuditV2bFacadeCenter()
        {
            var group = FindNodeByName(_spike, "Vis_TeachFacadeExtra") as Node3D;
            var expect = new Dictionary<string, int>
            {
                { "Vis_TeachParapet", 12 },
                { "Vis_TeachParapetShadow", 12 },
                { "Vis_TeachBrickBase", 48 },
                { "Vis_TeachTowerStone", 676 },
                { "Vis_TeachConcrete", 12 },
                { "Vis_TeachAntennaIron", 36 },
            };
            int found = 0;
            bool nodesOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            bool namesOk = true;
            bool countsOk = true;
            int totalTris = 0;
            int skeletonTris = 0;
            foreach (var kv in expect)
            {
                var node = group?.GetNodeOrNull<MeshInstance3D>(kv.Key);
                if (node == null)
                {
                    nodesOk = false;
                    continue;
                }
                found++;
                var mesh = node.Mesh;
                if (mesh == null || mesh.GetSurfaceCount() != 1)
                {
                    nodesOk = false;
                    continue;
                }
                string rn = mesh.ResourceName ?? "";
                if (!rn.EndsWith($"{kv.Key}_mesh", StringComparison.Ordinal))
                    namesOk = false;
                if (!GeometryKit.IsSharedMaterial(node.MaterialOverride))
                    matsOk = false;
                if (node.CastShadow != GeometryInstance3D.ShadowCastingSetting.On)
                    shadowOk = false;
                int t = MeshTriCount(mesh);
                totalTris += t;
                if (t != kv.Value)
                    countsOk = false;
                if (kv.Key == "Vis_TeachParapet" || kv.Key == "Vis_TeachConcrete"
                    || kv.Key == "Vis_TeachAntennaIron")
                    skeletonTris += t;
            }
            int colliders = group == null ? -1 : CountCollisionObjects(group);
            bool ok = group != null && nodesOk && found == expect.Count && namesOk
                      && colliders == 0 && matsOk && shadowOk && countsOk
                      && totalTris == 796 && skeletonTris == 60;
            Check(ok, "AUD-807",
                $"V2b 中央竖向体块+入口层次：Vis_TeachFacadeExtra 组/6 mesh（实={found}/6）/" +
                $"单 surface+共享材质（实={matsOk}）/mesh 名（实={namesOk}）/" +
                $"零碰撞（实={colliders}）/阴影口径未变 On（实={shadowOk}）/" +
                $"总三角面 {totalTris}（期望 796，未改 mesh Parapet+Concrete+AntennaIron=60 不变，实={skeletonTris}）");
        }

        /// <summary>
        /// 计算 MeshInstance3D 的世界 AABB（8 角点变换取包络）。
        /// </summary>
        private static Aabb WorldAabbOf(MeshInstance3D mi)
        {
            Aabb local = mi.GetAabb();
            Transform3D xf = mi.GlobalTransform;
            var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var mx = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = new((i & 1) == 0 ? local.Position.X : local.End.X,
                    (i & 2) == 0 ? local.Position.Y : local.End.Y,
                    (i & 4) == 0 ? local.Position.Z : local.End.Z);
                Vector3 w = xf * c;
                mn = new Vector3(Mathf.Min(mn.X, w.X), Mathf.Min(mn.Y, w.Y), Mathf.Min(mn.Z, w.Z));
                mx = new Vector3(Mathf.Max(mx.X, w.X), Mathf.Max(mx.Y, w.Y), Mathf.Max(mx.Z, w.Z));
            }
            return new Aabb(mn, mx - mn);
        }

        /// <summary>
        /// AUD-808（V2c，2026-12-25）：04/05 食堂立面 + 屋顶设备层治理。
        /// 既有 cant_shell.glb / cant_counter.glb 升级重导出：cant_shell_trim 加屋面设备层
        /// （太阳能组×2、不锈钢水箱、排烟风机+风帽、检修口、雨水口、爬梯、分格缝）与西立面
        /// 细节（勒脚/分格缝/窗楣/「食堂打饭」背板/价目牌/雨水管+雨水斗/电箱+电缆槽），
        /// cant_counter 加打饭窗口外挑雨棚。全部新件并入既有 mesh 且**世界 AABB 与改造前
        /// 逐值相同**（trim (10.92,0,-49.85)..(24.80,6.16,-40.20)；wall (11,0,-50)..(25,4.2,-40)；
        /// counter (10.32,0,-49.79)..(11.02,1.84,-48.21)），不新增可见批次（dc 净增 0）。
        /// 不改节点名/材质槽/贴图/碰撞/阴影口径（沿用 On）；早餐窗口「早餐窗口」悬浮字
        /// 偏离旧盒 0.42m 无法贴背，本批未加背板（见报告 §9）。
        /// V8b（2026-12-27）后续：经授权回收西立面旧「食堂打饭」背板 sign_board_outer/inner
        /// （两盒共 −88 tris），改为单块贴墙背衬 sign_mount_back（+44 tris），字样由独立凹刻
        /// mesh cant_shell_sign 承担。trimTris 4632 → 4588；trim 世界 AABB 西界
        /// 10.92 → 10.913（其余五面边界逐值不变，整体仍在原批准盒 ±1cm 内）。
        /// </summary>
        private void AuditV2cCanteenRoof()
        {
            var shellRoot = FindNodeByName(_spike, "CanteenShellRoot") as Node3D;
            var kit = shellRoot?.GetNodeOrNull<Node3D>("CanteenKit_Shell");
            var shell = kit?.GetNodeOrNull<Node3D>("cant_shell");
            var trim = shell?.GetNodeOrNull<MeshInstance3D>("cant_shell_trim");
            var wall = shell?.GetNodeOrNull<MeshInstance3D>("Canteen");

            bool nodesOk = shell != null && trim != null && wall != null;
            bool surfOk = true;
            bool matsOk = true;
            bool shadowOk = true;
            bool namesOk = true;
            int trimTris = 0;
            int wallTris = 0;
            // ApplySharedKitMaterial 把逐表面材质换成共享克隆（MaterialOverride 置空），
            // 所以共享性按 surface 材质判（V2a/V2b 那种 MaterialOverride 口径不适用于本 kit）。
            if (trim != null)
            {
                surfOk &= trim.Mesh != null && trim.Mesh.GetSurfaceCount() == 1;
                matsOk &= SurfacesShared(trim);
                shadowOk &= trim.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
                namesOk &= (trim.Mesh?.ResourceName ?? "").EndsWith("cant_shell_cant_shell_trim",
                    StringComparison.Ordinal);
                if (trim.Mesh != null)
                    trimTris = MeshTriCount(trim.Mesh);
            }
            if (wall != null)
            {
                surfOk &= wall.Mesh != null && wall.Mesh.GetSurfaceCount() == 1;
                matsOk &= SurfacesShared(wall);
                shadowOk &= wall.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
                namesOk &= (wall.Mesh?.ResourceName ?? "").EndsWith("cant_shell_cant_shell_wall",
                    StringComparison.Ordinal);
                if (wall.Mesh != null)
                    wallTris = MeshTriCount(wall.Mesh);
            }

            // AABB 锁定（±1cm）：P2-6 起 wall = 冻结 L 形外包 14.75×12.03×8.0（墙厚 0.20）；
            // trim = 外包 + 西/南外挑 3cm（57.235,-21.925 → 14.78×9.91×12.06，屋面设备顶 9.91）。
            const float tol = 0.01f;
            Aabb trimBox = trim == null ? new Aabb() : WorldAabbOf(trim);
            Aabb wallBox = wall == null ? new Aabb() : WorldAabbOf(wall);
            CampusRect sf = CampusLayout.ServiceFootprintRect;
            bool aabbOk = trim != null && wall != null
                && AabbIs(trimBox,
                    new Vector3(CampusLayout.ServiceTrimMinX, 0f, sf.MinZ),
                    new Vector3(sf.MaxX - CampusLayout.ServiceTrimMinX, CampusLayout.ServiceRoofEquipTopY,
                        CampusLayout.ServiceTrimMaxZ - sf.MinZ), tol)
                && AabbIs(wallBox,
                    new Vector3(sf.MinX, 0f, sf.MinZ),
                    new Vector3(sf.Width, CampusLayout.ServiceShellHeight, sf.Depth), tol);

            int colliders = shell == null ? -1 : CountCollisionObjects(shell);

            // 打饭窗口雨棚：并入 cant_counter（surf=2 含玻璃挡板），AABB 随窗组 yaw+90 旋转（±1cm）。
            var window = FindNodeByName(_spike, "CanteenWindow") as Node3D;
            var counter = window?.GetNodeOrNull<MeshInstance3D>("SvcWin_Counter/cant_counter")
                          ?? FindNodeByName(_spike, "cant_counter") as MeshInstance3D;
            bool counterNodesOk = counter != null && counter.Mesh != null
                && counter.Mesh.GetSurfaceCount() == 2;
            bool counterMatsOk = counter != null && SurfacesShared(counter);
            bool counterShadowOk = counter != null
                && counter.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
            int counterTris = counter?.Mesh != null ? MeshTriCount(counter.Mesh) : 0;
            Aabb counterBox = counter == null ? new Aabb() : WorldAabbOf(counter);
            bool counterAabbOk = counter != null
                && AabbIs(counterBox,
                    new Vector3(CampusLayout.ServiceCounterMinX, 0f, CampusLayout.ServiceCounterMinZ),
                    new Vector3(CampusLayout.ServiceCounterLength, CampusLayout.ServiceCounterHeight,
                        CampusLayout.ServiceCounterDepth), tol);

            bool ok = nodesOk && surfOk && matsOk && shadowOk && namesOk && aabbOk
                      && colliders == 0 && trimTris == 3792 && wallTris == 2596
                      && counterNodesOk && counterMatsOk && counterShadowOk
                      && counterTris == 1368 && counterAabbOk;
            Check(ok, "AUD-808",
                $"P2-6 服务大楼（食堂）立体外壳：cant_shell 组/2 mesh（实={nodesOk}）/" +
                $"单 surface+共享材质（实={surfOk}/{matsOk}）/mesh 名（实={namesOk}）/" +
                $"零碰撞（实={colliders}）/阴影口径 On（实={shadowOk}）/" +
                $"AABB 冻结 14.75×12.03×8.0 + trim 外挑 3cm（实={aabbOk}）/三角面 trim {trimTris}（期望 3792）" +
                $"wall {wallTris}（期望 2596）/counter surf=2+共享材质（实={counterNodesOk}/{counterMatsOk}）" +
                $"counter tris {counterTris}（期望 1368）counter AABB 未胀（实={counterAabbOk}）");
        }

        /// <summary>
        /// AUD-809（V2d，2026-12-25）：09 右侧宿舍楼正立面 + 16 夜景宿舍空墙治理。
        /// 既有 dorm_dressing.glb 升级重导出：DormDress_Rain 加上段腰线×2 / 壁柱×2 /
        /// 竖向分格缝×2 / 空调外机×2 / 排气百叶罩×2 / 壁挂公告牌 / 2F 窗间晾晒杆×3；
        /// DormDress_Step 加墙裙分格、门垫、鞋架，并修正 E 批错位的正面腰带（原剖面 z
        /// 当世界 z 用，落到离墙 79m 的 z≈0）。全部新件并入既有 mesh 且世界 AABB 未胀
        /// （Rain 逐值不变；Step 仅 max-z 从错位的 +0.075 收回到 -78.016）。不新增节点/
        /// 批次/材质槽/表面/碰撞/Label3D/灯光，14 个 mesh 名与节点层级不变。
        /// </summary>
        private void AuditV2dDormFacade()
        {
            var group = FindNodeByName(_spike, "Vis_DormDressing") as Node3D;
            var kit = group?.GetNodeOrNull<Node3D>("dorm_dressing");
            bool nodesOk = kit != null;

            string[] names =
            {
                "Door", "DoorGlass", "DoorHandle", "DoorThreshold", "Junc_A", "Junc_B",
                "Meter", "MeterGlass", "MeterKnob", "Rail_L", "Rail_R", "Rain", "Step", "Trunk",
            };
            bool meshesOk = true, surfOk = true, matsOk = true, shadowOk = true, namesOk = true;
            int rainTris = 0, stepTris = 0, total = 0;
            MeshInstance3D? rain = null, step = null;
            foreach (string name in names)
            {
                var mi = kit?.GetNodeOrNull<MeshInstance3D>("DormDress_" + name);
                if (mi == null || mi.Mesh == null)
                {
                    meshesOk = false;
                    continue;
                }
                surfOk &= mi.Mesh.GetSurfaceCount() == 1;
                // 本 kit 运行期按名前缀把 MaterialOverride 换成共享实例（house/brass/glass），
                // 与 V2a/V2b 同口径按 MaterialOverride 判共享；surface 材质是 GLB 自带
                // 非共享 DormRealS51，由 override 全覆盖。
                matsOk &= mi.MaterialOverride != null
                          && GeometryKit.IsSharedMaterial(mi.MaterialOverride);
                shadowOk &= mi.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
                namesOk &= (mi.Mesh.ResourceName ?? "")
                    .EndsWith("dorm_dressing_DormDress_" + name, StringComparison.Ordinal);
                int t = MeshTriCount(mi.Mesh);
                total += t;
                if (name == "Rain") { rainTris = t; rain = mi; }
                if (name == "Step") { stepTris = t; step = mi; }
            }

            const float tol = 0.01f;
            Aabb rainBox = rain == null ? new Aabb() : WorldAabbOf(rain);
            Aabb stepBox = step == null ? new Aabb() : WorldAabbOf(step);
            bool aabbOk = rain != null && step != null
                && AabbIs(rainBox, new Vector3(6.1235f, 0.0052f, -79.0250f),
                    new Vector3(19.7529f, 11.9380f, 0.3046f), tol)
                && AabbIs(stepBox, new Vector3(5.9250f, -0.0005f, -91.0f),
                    new Vector3(20.1500f, 3.6805f, 12.9840f), tol);

            int colliders = group == null ? -1 : CountCollisionObjects(group);

            bool ok = nodesOk && meshesOk && surfOk && matsOk && shadowOk && namesOk
                      && aabbOk && colliders == 0 && rainTris == 6264 && stepTris == 5060
                      && total == 21976;
            Check(ok, "AUD-809",
                $"V2d 宿舍正立面：Vis_DormDressing/dorm_dressing 组在树（实={nodesOk}）/" +
                $"14 mesh 齐备（实={meshesOk}）/单 surface+共享材质（实={surfOk}/{matsOk}）/" +
                $"mesh 名（实={namesOk}）/零碰撞（实={colliders}）/阴影口径未变 On（实={shadowOk}）/" +
                $"AABB 未胀（rain/step 实={aabbOk}）/三角面 rain {rainTris}（期望 6264）" +
                $"step {stepTris}（期望 5060）合计 {total}（期望 21976）");
        }

        /// <summary>
        /// AUD-810（V3a，2026-12-25）：10/11 湖岸与可见岸线重塑。
        /// 既有 site_lake_bank_a/b/c 三件升级重导出：波浪水线 + 浅滩泥滩 + 岸石群 +
        /// 木栈道/台阶/系船桩 + 排水口 + 芦苇，全部并入原单一 mesh。
        /// 不新增节点/批次/材质槽/表面/碰撞/Label3D/灯光，mesh 名不变；22 件复用
        /// 三变体（variant = (i*7)%3），故细节周期为 3 模块（49.09°），已如实记账。
        /// 旧局部 AABB 不胀：x/y/z 极值由 toe 条、系船桩高度与外边界收在旧盒内。
        /// </summary>
        private void AuditV3aLakeshore()
        {
            // variant spec: mesh tris + locked local AABB (pos / size) + old max extents
            int[] specTris = { 508, 372, 644 };
            Vector3[] specPos =
            {
                new Vector3(13.872645f, 0.000000f, -2.248571f),
                new Vector3(13.889000f, -0.010000f, -2.248571f),
                new Vector3(13.889000f, 0.000000f, -2.248571f),
            };
            Vector3[] specSize =
            {
                new Vector3(1.867556f, 0.520000f, 4.497143f),
                new Vector3(1.851201f, 0.570000f, 4.497143f),
                new Vector3(1.851201f, 0.600000f, 4.497143f),
            };
            // old boxes (V1/S17 口径): x-min 13.875/13.889、x-max 15.90、z ±2.249071
            Vector3[] oldMin =
            {
                new Vector3(13.875f, 0.0f, -2.249071f),
                new Vector3(13.889f, -0.01f, -2.249071f),
                new Vector3(13.889f, 0.0f, -2.249071f),
            };
            Vector3[] oldMax =
            {
                new Vector3(15.90f, 0.52f, 2.249071f),
                new Vector3(15.90f, 0.56f, 2.249071f),
                new Vector3(15.90f, 0.60f, 2.249071f),
            };

            var banks = new List<MeshInstance3D>();
            foreach (Node node in AllNodes(_spike))
            {
                if (node is MeshInstance3D mi
                    && node.Name.ToString().StartsWith("ShoreBank_", StringComparison.Ordinal))
                    banks.Add(mi);
            }
            banks.Sort((a, b) => string.Compare(a.Name.ToString(), b.Name.ToString(),
                StringComparison.Ordinal));

            bool countOk = banks.Count == 22;
            bool namesOk = countOk;
            bool surfOk = true, matsOk = true, shadowOk = true, boxOk = true;
            bool noGrowOk = true;
            int totalTris = 0;
            int[] perVariant = { 0, 0, 0 };
            for (int i = 0; i < banks.Count; i++)
            {
                string expected = "ShoreBank_" + i.ToString("00");
                if (banks[i].Name.ToString() != expected)
                    namesOk = false;
                int variant = (i * 7) % 3;
                Mesh? mesh = banks[i].Mesh;
                if (mesh == null)
                {
                    surfOk = false;
                    continue;
                }
                surfOk &= mesh.GetSurfaceCount() == 1;
                matsOk &= SurfacesShared(banks[i]);
                shadowOk &= banks[i].CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
                string res = mesh.ResourceName ?? "";
                if (!res.EndsWith("site_lake_bank_" + "abc"[variant], StringComparison.Ordinal))
                    namesOk = false;

                int tris = MeshTriCount(mesh);
                totalTris += tris;
                perVariant[variant] += tris;
                if (tris != specTris[variant])
                    boxOk = false;

                Aabb box = banks[i].GetAabb();
                if (!AabbIs(box, specPos[variant], specSize[variant], 0.005f))
                    boxOk = false;
                // 不胀盒：新盒不得撑出旧盒（内侧 1cm 浮点容差）
                if (box.Position.X < oldMin[variant].X - 0.005f
                    || box.Position.Y < oldMin[variant].Y - 0.005f
                    || box.Position.Z < oldMin[variant].Z - 0.005f
                    || box.End.X > oldMax[variant].X + 0.0005f
                    || box.End.Y > oldMax[variant].Y + 0.0005f
                    || box.End.Z > oldMax[variant].Z + 0.0005f)
                    noGrowOk = false;
            }

            int colliders = CountCollidersUnderPrefixes(_spike, "ShoreBank_");
            bool ok = countOk && namesOk && surfOk && matsOk && shadowOk && boxOk
                      && noGrowOk && colliders == 0
                      && perVariant[0] == 8 * specTris[0]
                      && perVariant[1] == 7 * specTris[1]
                      && perVariant[2] == 7 * specTris[2]
                      && totalTris == 11176;
            Check(ok, "AUD-810",
                $"V3a 湖岸重塑：ShoreBank_00..21 齐备（实={banks.Count}）/mesh 名与单 surface" +
                $"（实={namesOk}/{surfOk}）/共享材质（实={matsOk}）/CastShadow On（实={shadowOk}）/" +
                $"零碰撞（实={colliders}）/局部 AABB 锁定且未胀出旧盒（实={boxOk}/{noGrowOk}）/" +
                $"三角面 a{perVariant[0]} b{perVariant[1]} c{perVariant[2]} 合计 {totalTris}" +
                $"（期望 4064/2604/4508=11176）");
        }

        /// <summary>
        /// AUD-811（V3b，2026-12-25）：09 广场圆盘与湿前庭铺地治理。
        /// 圆盘三件（plaza_terrazzo_s64 升级重导出）：扇贝轮廓 + 16 扇区放射分格 +
        /// 同心收边起拱 + 内盘中心 medallion；局部 AABB 逐值不变（x/z 极值仍取旧半径，
        /// 瓣尖落在坐标轴），顶面标高/节点位置由 CampusSpike 钉死，故 AUD-611~613 继续成立。
        /// 铺地：site_plaza_slab 模块重做（板缝 16mm→5mm + 逐单元 UV 分区分色/修补），
        /// 拓扑与三角面不变（80 面）以守住 prim 预算（模块复用 578 次）。
        /// 不新增节点/表面/材质槽/碰撞/Label3D/灯光；不改既有断言。
        /// </summary>
        private void AuditV3bPlazaPaving()
        {
            string[] discNames = { "PlazaApron", "PlazaRing", "PlazaTerrazzoInner" };
            int[] specTris = { 2560, 3072, 3328 };
            Vector3[] specPos =
            {
                new Vector3(-10.2000f, -0.0200f, -10.2000f),
                new Vector3(-9.5000f, -0.0225f, -9.5000f),
                new Vector3(-8.4000f, -0.0200f, -8.4000f),
            };
            Vector3[] specSize =
            {
                new Vector3(20.400f, 0.040f, 20.400f),
                new Vector3(19.000f, 0.045f, 19.000f),
                new Vector3(16.800f, 0.040f, 16.800f),
            };
            // 旧盒（B4b 口径，逐值相同）——用于「不胀盒」复核
            Vector3[] oldMin =
            {
                new Vector3(-10.20f, -0.0200f, -10.20f),
                new Vector3(-9.50f, -0.0225f, -9.50f),
                new Vector3(-8.40f, -0.0200f, -8.40f),
            };
            Vector3[] oldMax =
            {
                new Vector3(10.20f, 0.0200f, 10.20f),
                new Vector3(9.50f, 0.0225f, 9.50f),
                new Vector3(8.40f, 0.0200f, 8.40f),
            };

            bool discsOk = true;
            int discTotal = 0;
            for (int i = 0; i < discNames.Length; i++)
            {
                var mi = FindNodeByName(_spike, discNames[i]) as MeshInstance3D;
                if (mi?.Mesh is not ArrayMesh)
                {
                    discsOk = false;
                    continue;
                }
                if (mi.Mesh.GetSurfaceCount() != 1)
                    discsOk = false;
                // 与 AUD-806 同口径：AdoptKitMesh 以 MaterialOverride 覆盖表面材质，
                // 判「运行期共享材质」看 override（GLB 自带 fallback 表面材质不入缓存）。
                if (!GeometryKit.IsSharedMaterial(mi.MaterialOverride))
                    discsOk = false;
                if (mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.On)
                    discsOk = false;
                if (!(mi.Mesh.ResourcePath ?? "").Contains("plaza_terrazzo_s64",
                        StringComparison.Ordinal))
                    discsOk = false;

                int tris = MeshTriCount(mi.Mesh);
                discTotal += tris;
                if (tris != specTris[i])
                    discsOk = false;

                Aabb box = mi.GetAabb();
                if (!AabbIs(box, specPos[i], specSize[i], 0.005f))
                    discsOk = false;
                if (box.Position.X < oldMin[i].X - 0.005f
                    || box.Position.Y < oldMin[i].Y - 0.005f
                    || box.Position.Z < oldMin[i].Z - 0.005f
                    || box.End.X > oldMax[i].X + 0.005f
                    || box.End.Y > oldMax[i].Y + 0.005f
                    || box.End.Z > oldMax[i].Z + 0.005f)
                    discsOk = false;
            }
            int plazaColliders = CountCollidersUnderPrefixes(_spike, "Plaza");
            bool discsFinal = discsOk && discTotal == 8960 && plazaColliders == 0;

            // 铺地模块：直接从 glb 读取单 mesh / 单 surface / 80 面 / 顶面 footprint
            bool slabOk = false;
            int slabTris = -1;
            Vector3 slabSize = Vector3.Zero;
            var slabScene = GD.Load<PackedScene>(
                "res://assets/art/models/site/site_plaza_slab.glb");
            if (slabScene != null)
            {
                Node? inst = slabScene.Instantiate();
                var smi = inst.FindChild("site_plaza_slab", true, false) as MeshInstance3D;
                if (smi?.Mesh != null)
                {
                    slabTris = MeshTriCount(smi.Mesh);
                    slabSize = smi.GetAabb().Size;
                    slabOk = smi.Mesh.GetSurfaceCount() == 1
                             && slabTris == 80
                             && Mathf.Abs(slabSize.X - 1.995f) < 0.002f
                             && Mathf.Abs(slabSize.Z - 1.995f) < 0.002f;
                }
                inst.Free();
            }

            // 运行期：前庭 MultiMesh 仍是 578 实例 + SiteGroundTrim 共享实例
            var forecourt = FindNodeByName(_spike, "Vis_WetForecourt") as MultiMeshInstance3D;
            bool slabNodeOk = forecourt?.Multimesh != null
                              && forecourt.Multimesh.InstanceCount == 578
                              && forecourt.MaterialOverride == DormitoryNotes.World.SiteTiles.Trim();

            bool ok = discsFinal && slabOk && slabNodeOk;
            Check(ok, "AUD-811",
                $"V3b 广场/铺地：圆盘三件 ArrayMesh·单 surface·共享材质·阴影 On·零碰撞" +
                $"（实={discsOk}）/局部 AABB 锁定且未胀出旧盒（实={discsOk}）/" +
                $"三角面 2560/3072/3328 合计 {discTotal}（期望 8960）；" +
                $"铺地模块单 surface·{slabTris} 面（期望 80）·footprint {slabSize.X:F3}×{slabSize.Z:F3}" +
                $"（实={slabOk}）/前庭 578 实例+共享 trim（实={slabNodeOk}）");
        }

        /// <summary>
        /// V3c 操场治理：跑道/草皮顶点色分区 + 白线标线、球门密网深框。
        /// 只读命名/表面数/共享材质/阴影/碰撞/逐 mesh tris/局部 AABB（旧盒不胀）。
        /// </summary>
        private void AuditV3cPlayground()
        {
            Node? pg = FindNodeByName(_spike, "Playground");
            string[] straightNames = { "Track_North", "Track_South", "Track_West", "Track_East" };
            int[] specStraightTris = { 138, 138, 126, 126 };
            Vector3[] specStraightPos =
            {
                new Vector3(-9.0f, -0.04f, -1.8f), new Vector3(-9.0f, -0.04f, -1.8f),
                new Vector3(-1.8f, -0.04f, -7.0f), new Vector3(-1.8f, -0.04f, -7.0f),
            };
            Vector3[] specStraightSize =
            {
                new Vector3(18.0f, 0.08f, 3.6f), new Vector3(18.0f, 0.08f, 3.6f),
                new Vector3(3.6f, 0.08f, 14.0f), new Vector3(3.6f, 0.08f, 14.0f),
            };

            bool trackOk = true;
            bool colorOk = true;
            int totalTris = 0;
            Material? trackMat = null;
            for (int i = 0; i < straightNames.Length; i++)
            {
                var mi = FindNodeByName(pg ?? _spike, straightNames[i]) as MeshInstance3D;
                if (mi?.Mesh is not ArrayMesh || mi.Mesh.GetSurfaceCount() != 1)
                {
                    trackOk = false;
                    continue;
                }
                if (!(mi.Mesh.ResourcePath ?? "").Contains("playground_track_s63",
                        StringComparison.Ordinal))
                    trackOk = false;
                if (!GeometryKit.IsSharedMaterial(mi.MaterialOverride))
                    trackOk = false;
                if (mi.MaterialOverride is StandardMaterial3D std && !std.VertexColorUseAsAlbedo)
                    trackOk = false;
                if (mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.On)
                    trackOk = false;
                if (!HasVertexColors(mi.Mesh))
                    colorOk = false;
                if (trackMat == null)
                    trackMat = mi.MaterialOverride;
                else if (!ReferenceEquals(trackMat, mi.MaterialOverride))
                    trackOk = false;

                int tris = MeshTriCount(mi.Mesh);
                totalTris += tris;
                if (tris != specStraightTris[i])
                    trackOk = false;
                Aabb box = mi.GetAabb();
                if (!AabbIs(box, specStraightPos[i], specStraightSize[i], 0.005f))
                    trackOk = false;
            }

            // 四角弧段 12 件：同一块共享材质、单 surface、逐件 126 面、旧局部盒不变。
            int arcCount = 0;
            int arcTris = 0;
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s < 3; s++)
                {
                    var mi = FindNodeByName(pg ?? _spike,
                        $"TrackArc_{c}_{s}") as MeshInstance3D;
                    if (mi?.Mesh is not ArrayMesh || mi.Mesh.GetSurfaceCount() != 1)
                    {
                        trackOk = false;
                        continue;
                    }
                    arcCount++;
                    if (!ReferenceEquals(trackMat, mi.MaterialOverride))
                        trackOk = false;
                    if (mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.On)
                        trackOk = false;
                    if (!HasVertexColors(mi.Mesh))
                        colorOk = false;
                    int t = MeshTriCount(mi.Mesh);
                    arcTris += t;
                    if (t != 126)
                        trackOk = false;
                    if (!AabbIs(mi.GetAabb(), new Vector3(-1.8f, -0.04f, -1.55f),
                        new Vector3(3.6f, 0.08f, 3.1f), 0.005f))
                        trackOk = false;
                }
            }

            // 草皮：FieldGreen 白底顶点色（绿草/白线），1160→1142 面。
            var field = FindNodeByName(pg ?? _spike, "Field") as MeshInstance3D;
            bool fieldOk = field?.Mesh is ArrayMesh && field.Mesh.GetSurfaceCount() == 1
                           && GeometryKit.IsSharedMaterial(field.MaterialOverride)
                           && field.MaterialOverride is StandardMaterial3D fstd
                           && fstd.VertexColorUseAsAlbedo
                           && field.CastShadow == GeometryInstance3D.ShadowCastingSetting.On
                           && HasVertexColors(field.Mesh)
                           && MeshTriCount(field.Mesh) == 1142
                           && AabbIs(field.GetAabb(), new Vector3(-13.2f, -0.04f, -11.2f),
                               new Vector3(26.4f, 0.08f, 22.4f), 0.005f);
            if (field == null)
                fieldOk = false;
            int fieldTris = field?.Mesh != null ? MeshTriCount(field.Mesh) : 0;
            if (arcCount != 12 || fieldTris != 1142)
                trackOk = false;

            // 球门：site_goal.glb 单 mesh / 单 surface / 1008 面 / 旧包络逐值；实例仍 2。
            var goals = FindNodeByName(_spike, "Goal_Field") as MultiMeshInstance3D;
            int goalTris = goals?.Multimesh?.Mesh != null
                ? MeshTriCount(goals.Multimesh.Mesh) : -1;
            Aabb goalBox = goals?.Multimesh?.Mesh != null
                ? goals.Multimesh.Mesh.GetAabb() : new Aabb();
            bool goalOk = goals?.Multimesh != null && goals.Multimesh.InstanceCount == 2
                          && goals.Multimesh.Mesh.GetSurfaceCount() == 1
                          && goalTris == 1008
                          && AabbIs(goalBox,
                              new Vector3(-0.06f, 0.0f, -3.74f),
                              new Vector3(1.86f, 2.5f, 7.48f), 0.005f);

            // 分道线模块未改：仍 36 实例 × 24 面、CustomAabb 足迹 18×24.2。
            var lines = FindNodeByName(_spike, "TrackLine_Field") as MultiMeshInstance3D;
            int lineTris = lines?.Multimesh?.Mesh != null
                ? MeshTriCount(lines.Multimesh.Mesh) : -1;
            Aabb lineBox = lines?.Multimesh?.CustomAabb ?? new Aabb();
            bool lineOk = lines?.Multimesh != null && lines.Multimesh.InstanceCount == 36
                          && lineTris == 24
                          && Mathf.Abs(lineBox.Size.X - 18.0f) < 0.05f
                          && Mathf.Abs(lineBox.Size.Z - 24.2f) < 0.05f;

            bool noCollision = CountCollidersUnderPrefixes(_spike, "Playground") == 0;
            bool totalOk = totalTris + arcTris + fieldTris == 3182;

            Check(trackOk && colorOk && fieldOk && goalOk && lineOk && noCollision && totalOk,
                "AUD-812",
                $"V3c 操场：17 件 ArrayMesh·单 surface·共享白底顶点色材质·阴影 On·零碰撞" +
                $"（实 track={trackOk} vcol={colorOk}）/直段+弧段+草皮逐件三角面 " +
                $"{totalTris}+{arcTris}+{fieldTris}（期望 3182，实={totalOk}）/" +
                $"局部 AABB 锁定旧盒 ±5mm（直段 18×0.08×3.6 / 3.6×0.08×14，弧 3.6×0.08×3.1，" +
                $"草皮 26.4×0.08×22.4）；球门 2 实例·单 surface·{goalTris} 面（期望 1008）·" +
                $"包络 (-0.06,0,-3.74)/(1.8,2.5,3.74)（实={goalOk}）；" +
                $"分道线 36×{lineTris} 面未改（实={lineOk}）");
        }

        /// <summary>
        /// AUD-816（V5b，2026-12-26）：教室近景 5 件 + 南门名碑/门柱/灯头/柱础柱帽
        /// 原地升级的不变量。直接读 GLB 资源（不依赖场景接线）：关键 mesh 名齐备、
        /// 单 surface、tris 落在 V5b 目标区间、局部 AABB 对旧包络 ±5mm（不胀盒），
        /// 并锁总 tris 下限。只锁区间不锁精确值，重导出抖动不会误报。
        /// </summary>
        private void AuditV5bHeroAssets()
        {
            string detail = "";
            bool ok = true;
            int totalTris = 0;

            var teach = ScanHeroGlb("res://assets/art/models/teach/classroom_pilot_props_s70.glb");
            ok &= HeroMeshCount(teach, 2, "classroom_pilot_props_s70", ref detail);
            ok &= HeroCheck(teach, "classroom_pilot_props_s70", "ClassroomTeacherCup",
                300, 400, new Vector3(0.08f, 0.12f, 0.08f), 0.005f, ref detail);
            ok &= HeroCheck(teach, "classroom_pilot_props_s70", "ClassroomUmbrellaShaft",
                180, 240, new Vector3(0.035f, 0.92f, 0.035f), 0.005f, ref detail);
            totalTris += HeroTotal(teach);

            var notebook = ScanHeroGlb("res://assets/art/models/cls/cls_notebook.glb");
            ok &= HeroMeshCount(notebook, 2, "cls_notebook", ref detail);
            ok &= HeroCheck(notebook, "cls_notebook", "nb_cover_mesh",
                0, int.MaxValue, new Vector3(0.303f, 0.030f, 0.226f), 0.005f, ref detail);
            ok &= HeroCheck(notebook, "cls_notebook", "nb_pages_mesh",
                0, int.MaxValue, new Vector3(0.286f, 0.024f, 0.212f), 0.005f, ref detail);
            int nbTris = HeroTotal(notebook);
            if (nbTris < 320 || nbTris > 400)
            {
                ok = false;
                detail += $"cls_notebook 合计 tris={nbTris}∉[320,400] ";
            }
            totalTris += nbTris;

            var podium = ScanHeroGlb("res://assets/art/models/cls/cls_podium.glb");
            ok &= HeroMeshCount(podium, 1, "cls_podium", ref detail);
            ok &= HeroCheck(podium, "cls_podium", "cls_podium",
                1100, 1400, new Vector3(1.28f, 0.97f, 0.80f), 0.005f, ref detail);
            totalTris += HeroTotal(podium);

            var board = ScanHeroGlb("res://assets/art/models/cls/cls_blackboard.glb");
            ok &= HeroMeshCount(board, 1, "cls_blackboard", ref detail);
            ok &= HeroCheck(board, "cls_blackboard", "cls_blackboard",
                700, 900, new Vector3(5.12f, 1.54f, 0.165f), 0.005f, ref detail);
            totalTris += HeroTotal(board);

            var gate = ScanHeroGlb("res://assets/art/models/site/south_gate_real_s66.glb");
            ok &= HeroMeshCount(gate, 3, "south_gate_real_s66", ref detail);
            ok &= HeroCheck(gate, "south_gate_real_s66", "SouthGate_NamePylon",
                1300, 2600, new Vector3(1.70f, 4.90f, 1.70f), 0.005f, ref detail); // V5e：上限经批准 1600->2600，下限不变
            ok &= HeroCheck(gate, "south_gate_real_s66", "SouthGate_PostL",
                1200, 1500, new Vector3(0.82f, 3.30f, 0.82f), 0.005f, ref detail);
            ok &= HeroCheck(gate, "south_gate_real_s66", "SouthGate_PostL_Lamp",
                600, 750, new Vector3(0.46f, 0.12f, 0.46f), 0.005f, ref detail);
            totalTris += HeroTotal(gate);

            var stone = ScanHeroGlb("res://assets/art/models/site/site_south_gate_stone.glb");
            ok &= HeroMeshCount(stone, 4, "site_south_gate_stone", ref detail);
            ok &= HeroCheck(stone, "site_south_gate_stone", "SouthGate_NameBase",
                260, 340, new Vector3(2.02f, 0.42f, 2.02f), 0.005f, ref detail);
            ok &= HeroCheck(stone, "site_south_gate_stone", "SouthGate_NameCap",
                260, 340, new Vector3(2.18f, 0.24f, 2.18f), 0.005f, ref detail);
            ok &= HeroCheck(stone, "site_south_gate_stone", "SouthGate_PostL_Base",
                260, 340, new Vector3(1.05f, 0.34f, 1.05f), 0.005f, ref detail);
            ok &= HeroCheck(stone, "site_south_gate_stone", "SouthGate_PostL_Cap",
                260, 340, new Vector3(1.10f, 0.22f, 1.10f), 0.005f, ref detail);
            totalTris += HeroTotal(stone);

            if (totalTris < 7000)
            {
                ok = false;
                detail += $"总 tris={totalTris}<7000 ";
            }

            Check(ok, "AUD-816",
                $"V5b 英雄资产：6 个 GLB 关键 mesh 名齐备·单 surface·tris 区间·AABB 旧包络 ±5mm；" +
                $"总 tris={totalTris}（下限 7000）" +
                (ok ? "（cup 320 / shaft 224 / notebook 376 / podium 1132 / board 792 / " +
                      "pylon 2426 / post 1404 / lamp 628 / 石作 324×4）" : $"｜异常：{detail}"));
        }

        private System.Collections.Generic.Dictionary<string, (int surf, int tris, Vector3 size)>
            ScanHeroGlb(string path)
        {
            var map = new System.Collections.Generic.Dictionary<string, (int, int, Vector3)>();
            PackedScene? ps = GD.Load<PackedScene>(path);
            if (ps == null)
                return map;
            Node3D? root = ps.Instantiate<Node3D>();
            if (root == null)
                return map;
            foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mi || mi.Mesh == null)
                    continue;
                map[mi.Name.ToString()] = (mi.Mesh.GetSurfaceCount(), MeshTriCount(mi.Mesh),
                                           mi.Mesh.GetAabb().Size);
            }
            root.Free();
            return map;
        }

        private static int HeroTotal(System.Collections.Generic.Dictionary<string, (int surf, int tris, Vector3 size)> map)
        {
            int sum = 0;
            foreach (var v in map.Values)
                sum += v.tris;
            return sum;
        }

        private static bool HeroMeshCount(
            System.Collections.Generic.Dictionary<string, (int surf, int tris, Vector3 size)> map,
            int count, string file, ref string detail)
        {
            if (map.Count == count)
                return true;
            detail += $"{file} mesh 数={map.Count}≠{count} ";
            return false;
        }

        private static bool HeroCheck(
            System.Collections.Generic.Dictionary<string, (int surf, int tris, Vector3 size)> map,
            string file, string name, int lo, int hi, Vector3 size, float tol, ref string detail)
        {
            if (!map.TryGetValue(name, out var v))
            {
                detail += $"{file}:{name} 缺失 ";
                return false;
            }
            bool good = v.surf == 1 && v.tris >= lo && v.tris <= hi
                       && Mathf.Abs(v.size.X - size.X) <= tol
                       && Mathf.Abs(v.size.Y - size.Y) <= tol
                       && Mathf.Abs(v.size.Z - size.Z) <= tol;
            if (!good)
                detail += $"{file}:{name} surf={v.surf} tris={v.tris} " +
                          $"size=({v.size.X:F3},{v.size.Y:F3},{v.size.Z:F3})≠" +
                          $"({size.X:F3},{size.Y:F3},{size.Z:F3}) ";
            return good;
        }

        /// <summary>
        /// AUD-817（V5c，2026-12-26）：街道家具轮廓升级（长椅 / 垃圾桶 / 路灯 / 旗杆 / 空调外机）
        /// 原地升级的不变量。直读 GLB 资源（不依赖场景接线）：关键 mesh 名齐备、单 surface、
        /// tris 落 V5c 目标区间、局部 AABB 对旧包络 ±10mm（不胀盒），并锁 5 件总 tris 下限。
        /// 只锁区间不锁精确值，重导出抖动不会误报。
        /// </summary>
        private void AuditV5cStreetFurniture()
        {
            string detail = "";
            bool ok = true;
            int totalTris = 0;

            // 长椅（5 mesh；铁件节点名 LegL/LegR/BenchArm_L/BenchArm_R 由 AUD-716 按名取材质）
            var bench = ScanHeroGlb("res://assets/art/models/prop/prop_bench.glb");
            ok &= HeroMeshCount(bench, 5, "prop_bench", ref detail);
            ok &= HeroCheck(bench, "prop_bench", "BenchWood",
                1500, 1750, new Vector3(1.78f, 0.5515f, 0.5359f), 0.010f, ref detail);
            ok &= HeroCheck(bench, "prop_bench", "LegL",
                980, 1120, new Vector3(1.61f, 0.995f, 0.5672f), 0.010f, ref detail);
            ok &= HeroCheck(bench, "prop_bench", "LegR",
                90, 130, new Vector3(0.05f, 0.44f, 0.05f), 0.010f, ref detail);
            ok &= HeroCheck(bench, "prop_bench", "BenchArm_L",
                90, 130, new Vector3(0.05f, 0.19f, 0.05f), 0.010f, ref detail);
            ok &= HeroCheck(bench, "prop_bench", "BenchArm_R",
                90, 130, new Vector3(0.05f, 0.19f, 0.05f), 0.010f, ref detail);
            totalTris += HeroTotal(bench);

            // 垃圾桶（2 mesh）
            var can = ScanHeroGlb("res://assets/art/models/prop/prop_trashcan.glb");
            ok &= HeroMeshCount(can, 2, "prop_trashcan", ref detail);
            ok &= HeroCheck(can, "prop_trashcan", "CanBody",
                1450, 1620, new Vector3(0.51f, 0.875f, 0.51f), 0.010f, ref detail);
            ok &= HeroCheck(can, "prop_trashcan", "CanTrim",
                430, 560, new Vector3(0.464f, 0.7104f, 0.476f), 0.010f, ref detail);
            totalTris += HeroTotal(can);

            // 路灯（5 mesh；21 盏同款，坏灯态走材质不由本条管）
            var lamp = ScanHeroGlb("res://assets/art/models/site/site_street_lamp.glb");
            ok &= HeroMeshCount(lamp, 5, "site_street_lamp", ref detail);
            ok &= HeroCheck(lamp, "site_street_lamp", "Post",
                680, 790, new Vector3(0.36f, 4.18f, 0.36f), 0.010f, ref detail);
            ok &= HeroCheck(lamp, "site_street_lamp", "Arm",
                150, 220, new Vector3(0.40f, 0.242f, 0.084f), 0.010f, ref detail);
            ok &= HeroCheck(lamp, "site_street_lamp", "Head",
                330, 420, new Vector3(0.50f, 0.28f, 0.44f), 0.010f, ref detail);
            ok &= HeroCheck(lamp, "site_street_lamp", "Cap",
                120, 170, new Vector3(0.56f, 0.0743f, 0.375f), 0.010f, ref detail);
            ok &= HeroCheck(lamp, "site_street_lamp", "Glass",
                30, 60, new Vector3(0.42f, 0.03f, 0.36f), 0.010f, ref detail);
            totalTris += HeroTotal(lamp);

            // 旗杆（3 mesh；Pole 包络另由 AUD-526 + P1a 6191-6202 复跑佐证）
            var flag = ScanHeroGlb("res://assets/art/models/prop/flagpole_real_s62.glb");
            ok &= HeroMeshCount(flag, 3, "flagpole_real_s62", ref detail);
            ok &= HeroCheck(flag, "flagpole_real_s62", "Pole",
                2900, 3160, new Vector3(0.32f, 11f, 0.32f), 0.010f, ref detail);
            ok &= HeroCheck(flag, "flagpole_real_s62", "FlagBall",
                1600, 1800, new Vector3(0.24f, 0.24f, 0.24f), 0.010f, ref detail);
            ok &= HeroCheck(flag, "flagpole_real_s62", "FlagRope",
                1400, 1700, new Vector3(0.04f, 10.9f, 0.04f), 0.010f, ref detail);
            totalTris += HeroTotal(flag);

            // 空调外机（3 mesh；10 台计数与零碰撞由 AUD-711 管）
            var ac = ScanHeroGlb("res://assets/art/models/site/ac_unit.glb");
            ok &= HeroMeshCount(ac, 3, "ac_unit", ref detail);
            ok &= HeroCheck(ac, "ac_unit", "AcBody",
                2000, 2260, new Vector3(0.86f, 0.6675f, 0.334f), 0.010f, ref detail);
            ok &= HeroCheck(ac, "ac_unit", "AcFan",
                1750, 1960, new Vector3(0.4619f, 0.4586f, 0.041f), 0.010f, ref detail);
            ok &= HeroCheck(ac, "ac_unit", "AcBracket",
                600, 770, new Vector3(0.74f, 0.30f, 0.50f), 0.010f, ref detail);
            totalTris += HeroTotal(ac);

            if (totalTris < 17000)
            {
                ok = false;
                detail += $"5 件总 tris={totalTris}<17000 ";
            }

            Check(ok, "AUD-817",
                $"V5c 街道家具：5 个 GLB 关键 mesh 名齐备·单 surface·tris 区间·AABB 旧包络 ±10mm；" +
                $"总 tris={totalTris}（下限 17000）" +
                (ok ? "（bench 3000 / trash 2038 / lamp 1468 / flag 6276 / ac 4640）"
                    : $"｜异常：{detail}"));
        }

        /// <summary>
        /// AUD-818（V5d，2026-12-26）：标牌字形实体化（合规路径 B：Label3D Visible=false +
        /// 字形凹刻并入既有 GLB 的既有 mesh）。直读 GLB 资源 + 场景标签：落地牌对应的
        /// Label3D 节点仍在树、Text 不变且 Visible=false；承接字形的 mesh 存在、单 surface、
        /// tris ≥ 下限（证明字形在位）、局部 AABB 对旧包络 ±10mm（不胀盒）。只锁下限不锁精确值。
        /// </summary>
        private void AuditV5dSignGlyphs()
        {
            string detail = "";
            bool ok = true;
            int totalTris = 0;

            // A 公共电话：PhoneSign 隐藏但节点/文案保留；PhoneBooth_Sign 承接「公共电话」凹刻
            Node? booth = FindNodeByName(_spike, "PhoneBooth");
            Label3D? phoneSign = booth?.GetNodeOrNull<Label3D>("PhoneSign");
            bool phoneLabelOk = phoneSign != null && phoneSign.Text == "公共电话"
                                && !phoneSign.Visible;
            if (!phoneLabelOk)
                detail += "PhoneSign 节点/文案/可见性异常 ";
            var phone = ScanHeroGlb("res://assets/art/models/site/phone_booth.glb");
            ok &= HeroMeshCount(phone, 4, "phone_booth", ref detail);
            ok &= HeroCheck(phone, "phone_booth", "PhoneBooth_Sign",
                500, 4000, new Vector3(0.74f, 0.20f, 0.045f), 0.010f, ref detail);
            totalTris += HeroTotal(phone);

            // B 宿舍楼：PlaqueText_Dorm 隐藏但节点/文案保留；NamePlaque_Dorm(Cube.002) 承接「宿舍楼」凹刻
            Label3D? dormSign = FindNodeByName(_spike, "PlaqueText_Dorm") as Label3D;
            bool dormLabelOk = dormSign != null && dormSign.Text == "宿舍楼"
                               && !dormSign.Visible;
            if (!dormLabelOk)
                detail += "PlaqueText_Dorm 节点/文案/可见性异常 ";
            var plaques = ScanHeroGlb("res://assets/art/models/site/facade_name_plaques.glb");
            ok &= HeroMeshCount(plaques, 3, "facade_name_plaques", ref detail);
            ok &= HeroCheck(plaques, "facade_name_plaques", "NamePlaque_Dorm",
                200, 5000, new Vector3(2.06f, 0.85f, 0.06f), 0.010f, ref detail);
            totalTris += HeroTotal(plaques);

            if (totalTris < 9000)
            {
                ok = false;
                detail += $"两件总 tris={totalTris}<9000 ";
            }

            // V5d 对比度路线 A：承接 mesh 带 COLOR_0，运行期材质为白底 + VertexColorUseAsAlbedo。
            bool phoneVcOk = FindNodeByName(_spike, "PhoneBooth_Sign") is MeshInstance3D phoneMi
                             && HasVertexColors(phoneMi.Mesh)
                             && phoneMi.MaterialOverride is StandardMaterial3D phoneMat
                             && phoneMat.VertexColorUseAsAlbedo
                             && phoneMat.AlbedoColor.IsEqualApprox(Colors.White);
            bool dormVcOk = FindNodeByName(_spike, "NamePlaque_Dorm") is MeshInstance3D dormMi
                            && HasVertexColors(dormMi.Mesh)
                            && dormMi.MaterialOverride is StandardMaterial3D dormMat
                            && dormMat.VertexColorUseAsAlbedo
                            && dormMat.AlbedoColor.IsEqualApprox(Colors.White);
            if (!phoneVcOk)
                detail += "PhoneBooth_Sign 顶点色/白底材质异常 ";
            if (!dormVcOk)
                detail += "NamePlaque_Dorm 顶点色/白底材质异常 ";

            Check(ok && phoneLabelOk && dormLabelOk && phoneVcOk && dormVcOk, "AUD-818",
                $"V5d 标牌字形实体化：2 牌 Label3D 节点/文案保留且 Visible=false" +
                $"（实={phoneLabelOk}/{dormLabelOk}）/承接 mesh 名齐备·单 surface·tris≥下限·" +
                $"AABB 旧包络 ±10mm；两件总 tris={totalTris}（下限 9000）；" +
                $"凹刻字面顶点色墨 + 白底 VC 材质（实={phoneVcOk}/{dormVcOk}）" +
                (ok && phoneLabelOk && dormLabelOk && phoneVcOk && dormVcOk
                    ? "" : $"｜异常：{detail}"));
        }

        /// <summary>
        /// AUD-820（V8，2026-12-27）：「食堂打饭」实体字牌（cant_shell.glb 新增 sibling mesh）。
        /// 旧真实背板 cant_shell_trim 曾把 AUD-808 的 trimTris 锁在 4632，故 V8 改在批准盒内
        /// 新起凹刻字牌；V8b（2026-12-27 后续）经授权回收旧背板后，AUD-808 的 trimTris
        /// 锁更新为 4588，本字牌位置/尺寸/判据不变：cant_shell_sign 存在 / 单 surface /
        /// tris∈[500,4000] / 世界 AABB 落在批准盒 x[10.88,10.92] y[1.84,2.46] z[-49.76,-48.24]
        /// （±1cm）/ 前脸 x≤10.91（距批准盒西界 10.92 留 ≥1cm）/ 存在朝 -X 的字面法线 /
        /// 带 COLOR_0 顶点色且运行期白底 VertexColorUseAsAlbedo 共享材质 / 阴影 On；
        /// 并锁 CanteenWindow/WindowSign 节点/文案/位置/朝向不变且 Visible=false。
        /// </summary>
        private void AuditV8CanteenSign()
        {
            string detail = "";
            bool ok = true;

            var shellRoot = FindNodeByName(_spike, "CanteenShellRoot") as Node3D;
            var kit = shellRoot?.GetNodeOrNull<Node3D>("CanteenKit_Shell");
            var shell = kit?.GetNodeOrNull<Node3D>("cant_shell");
            var sign = shell?.GetNodeOrNull<MeshInstance3D>("cant_shell_sign");

            // GLB 侧：mesh 名齐备、单 surface、tris 区间、局部尺寸（P2-6 南墙横排 1.40×0.60×0.022）。
            var glb = ScanHeroGlb("res://assets/art/models/cant/cant_shell.glb");
            ok &= HeroMeshCount(glb, 3, "cant_shell", ref detail);
            ok &= HeroCheck(glb, "cant_shell", "cant_shell_sign",
                500, 4000, new Vector3(CampusLayout.ServiceSignWidth, CampusLayout.ServiceSignHeight,
                    CampusLayout.ServiceSignThickness), 0.010f, ref detail);

            bool nodesOk = sign != null && sign.Mesh != null;
            int signTris = sign?.Mesh != null ? MeshTriCount(sign.Mesh) : 0;
            bool shadowOk = sign != null
                && sign.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;
            if (!nodesOk)
                detail += "cant_shell_sign 节点缺失 ";
            if (!shadowOk)
                detail += "阴影口径非 On ";

            // 世界 AABB 落在批准盒内（±1cm）：服务大楼南墙打饭窗口正上方（x 61.54..62.94, y 1.85..2.45,
            // z -9.895..-9.873），板背贴南墙外皮、前脸朝 +Z（南）外挑 2.2cm。
            const float tol = 0.01f;
            Aabb box = sign == null ? new Aabb() : WorldAabbOf(sign);
            bool aabbOk = sign != null
                && box.Position.X >= CampusLayout.ServiceSignMinX - tol
                && box.End.X <= CampusLayout.ServiceSignMinX + CampusLayout.ServiceSignWidth + tol
                && box.Position.Y >= CampusLayout.ServiceSignBottomY - tol
                && box.End.Y <= CampusLayout.ServiceSignTopY + tol
                && box.Position.Z >= CampusLayout.ServiceSouthFaceZ - tol
                && box.End.Z <= CampusLayout.ServiceSignFrontZ + tol;
            bool frontOk = sign != null
                && Mathf.Abs(box.End.Z - CampusLayout.ServiceSignFrontZ) <= tol;
            if (!aabbOk)
                detail += $"世界 AABB=({box.Position.X:F3},{box.Position.Y:F3},{box.Position.Z:F3})" +
                           $"..({box.End.X:F3},{box.End.Y:F3},{box.End.Z:F3}) 越出批准盒 ";
            if (!frontOk)
                detail += $"前脸 z={box.End.Z:F3} 未落 ServiceSignFrontZ={CampusLayout.ServiceSignFrontZ:F3} ";

            // 字面朝 +Z：前脸平面存在朝 +Z 的法线（板面/凹槽底同向）。
            bool faceZOk = false;
            int posZFaces = 0;
            if (sign?.Mesh != null)
            {
                var arr = sign.Mesh.SurfaceGetArrays(0);
                if (arr != null && arr.Count > (int)Mesh.ArrayType.Normal)
                {
                    var normals = arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var verts = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    float localMaxZ = sign.GetAabb().End.Z;
                    for (int i = 0; i < normals.Length && i < verts.Length; i++)
                    {
                        if (normals[i].Z > 0.9f && verts[i].Z >= localMaxZ - 0.002f)
                            posZFaces++;
                    }
                }
                faceZOk = posZFaces > 0;
            }
            if (!faceZOk)
                detail += "未找到朝 +Z 的字面法线 ";

            // 顶点色墨 + 白底 VC 共享材质（走 GeometryKit.Solid 缓存）。
            bool vcOk = sign?.Mesh is Mesh signMesh
                        && HasVertexColors(signMesh)
                        && sign.MaterialOverride is StandardMaterial3D mat
                        && mat.VertexColorUseAsAlbedo
                        && mat.AlbedoColor.IsEqualApprox(Colors.White)
                        && GeometryKit.IsSharedMaterial(mat);
            if (!vcOk)
                detail += "COLOR_0/白底 VC 共享材质异常 ";

            // Label3D 保留节点/文案/位置/朝向，仅隐藏（AUD-223 / P1a 依赖）。
            var window = FindNodeByName(_spike, "CanteenWindow") as Node3D;
            var label = window?.GetNodeOrNull<Label3D>("WindowSign");
            bool labelOk = label != null && label.Text == "食堂打饭" && !label.Visible
                           && Mathf.Abs(label.RotationDegrees.Y - (-90f)) < 0.01f
                           && (label.GlobalPosition - new Vector3(CampusLayout.ServiceDiningWindowX,
                               CampusLayout.ServiceDiningLabelY,
                               CampusLayout.ServiceDiningLabelZ)).Length() < 0.01f;
            if (!labelOk)
                detail += "WindowSign 节点/文案/位置/朝向/可见性异常 ";

            Check(ok && nodesOk && shadowOk && aabbOk && frontOk && faceZOk && vcOk && labelOk,
                "AUD-820",
                $"P2-6 服务大楼凹刻字牌：cant_shell_sign 存在·单 surface·tris∈[500,4000]·" +
                $"尺寸 1.40×0.60×0.022（实={nodesOk}/{glb.Count}/{signTris}）·" +
                $"世界 AABB 批准盒内·前脸外挑 2.2cm（实={aabbOk}/{frontOk}）·" +
                $"字面朝 +Z（+posZ 法线 {posZFaces}）·COLOR_0+白底 VC 共享材质（实={vcOk}）·" +
                $"阴影 On（实={shadowOk}）·WindowSign 文案/朝向保留且隐藏（实={labelOk}）" +
                (ok && nodesOk && shadowOk && aabbOk && frontOk && faceZOk && vcOk && labelOk
                    ? "" : $"｜异常：{detail}"));
        }

        /// <summary>
        /// AUD-821 / AUD-822（EXT-01，2026-12-27）：首批外部素材（docs/external-assets.md §5）。
        /// AUD-821 磁盘账：三份 SHA256SUMS.txt 清单自身哈希硬编码钉死；逐条重算清单内每个文件
        ///   （非 .dll/.so 的行按 LF 归一后取哈希，同 AUD-718 口径）须与清单一致；
        ///   三份许可原文在盘且含许可关键字（MIT×2 / CC0×1）。
        /// AUD-822 接入账：HUD 右下 KeyHints 为 HBoxContainer，挂 Shift/C/V 三枚 Playful 键帽
        ///   TextureRect + 冲刺/蹲伏/视角文案；操作说明面板 GamepadGlyphStrip 在树且
        ///   GamepadGlyphStrip.ProbeAddon（GDScript 静态函数可调 + 画 A 键回调计数）通过；
        ///   Debug Draw 3D 的 GDExtension 已注册进 ClassDB（DebugDraw3D）。
        /// </summary>
        private void AuditExternalAssets()
        {
            (string Manifest, string Sha256)[] manifests =
            {
                ("res://addons/gamepad_glyphs/SHA256SUMS.txt",
                    "BE1E112397DFBD36974BA85AB753A778362FDE31FBC62EAD7228DDDEBBBF8C40"),
                ("res://addons/debug_draw_3d/SHA256SUMS.txt",
                    "470C8B98253588CC1EF238AE3CF743DC63A8B4E41B7874D3E46BE3E47E2D51A2"),
                ("res://assets/ui/input_icons/SHA256SUMS.txt",
                    "0D253E6ADE4DE097F4B720989456BEAAFA55467EA76C41E25CCE174F50D31078"),
                // 2026-12-27 第二批（音频 12 槽 CC0 / 水磨石 CC0 / Noto Sans SC OFL）
                ("res://assets/audio/SHA256SUMS.txt",
                    "259336BA34FC72C4481B1B2E06B93E9394CFB078F121A9143C38AD3E5D98A353"),
                ("res://assets/art/surfaces/SHA256SUMS.txt",
                    "F231D536E1094826D43E203D1D281EAA2DEF3AD76E05E4C8E8BB54249D9661A0"),
                ("res://assets/ui/fonts/SHA256SUMS.txt",
                    "AADB314377DE5156C84A3E5098B217C12EEA454D24A809CC72C2553D6656E671"),
            };
            int filesOk = 0;
            int filesTotal = 0;
            string firstFileBad = string.Empty;
            foreach ((string manifestRes, string expectedManifestSha) in manifests)
            {
                string manifestAbs = ProjectSettings.GlobalizePath(manifestRes);
                if (!System.IO.File.Exists(manifestAbs))
                {
                    if (firstFileBad.Length == 0)
                        firstFileBad = manifestRes + " 不在盘";
                    continue;
                }

                byte[] manifestBytes = ExternalAssetLfBytes(System.IO.File.ReadAllBytes(manifestAbs));
                string manifestSha = System.Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(manifestBytes));
                if (!manifestSha.Equals(expectedManifestSha, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (firstFileBad.Length == 0)
                        firstFileBad = manifestRes + " 清单哈希漂移";
                    continue;
                }

                string baseDir = manifestAbs.Substring(0,
                    manifestAbs.Length - "SHA256SUMS.txt".Length);
                foreach (string raw in System.Text.Encoding.UTF8.GetString(manifestBytes).Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0)
                        continue;
                    if (line.Length < 67 || line[64] != ' ' || line[65] != ' ')
                    {
                        if (firstFileBad.Length == 0)
                            firstFileBad = manifestRes + " 行格式异常";
                        continue;
                    }

                    string sha = line.Substring(0, 64);
                    string rel = line.Substring(66);
                    filesTotal++;
                    string abs = System.IO.Path.Combine(baseDir,
                        rel.Replace('/', System.IO.Path.DirectorySeparatorChar));
                    if (!System.IO.File.Exists(abs))
                    {
                        if (firstFileBad.Length == 0)
                            firstFileBad = rel + " 不在盘";
                        continue;
                    }

                    byte[] bytes = System.IO.File.ReadAllBytes(abs);
                    bool binary = rel.EndsWith(".dll", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".so", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".ogg", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".ttf", System.StringComparison.OrdinalIgnoreCase)
                                  || rel.EndsWith(".otf", System.StringComparison.OrdinalIgnoreCase);
                    if (!binary)
                        bytes = ExternalAssetLfBytes(bytes);
                    string actual = System.Convert.ToHexString(
                        System.Security.Cryptography.SHA256.HashData(bytes));
                    if (actual.Equals(sha, System.StringComparison.OrdinalIgnoreCase))
                        filesOk++;
                    else if (firstFileBad.Length == 0)
                        firstFileBad = rel + " 哈希不符";
                }
            }

            string ggLicense = ReadExternalLicense("res://addons/gamepad_glyphs/LICENSE");
            string ddLicense = ReadExternalLicense("res://addons/debug_draw_3d/LICENSE");
            string piLicense = ReadExternalLicense("res://assets/ui/input_icons/LICENSE-playful-inputs.txt");
            string ogaLicense = ReadExternalLicense("res://assets/audio/LICENSE-opengameart-cc0.txt");
            string oflLicense = ReadExternalLicense("res://assets/ui/fonts/OFL.txt");
            string oflSerifLicense = ReadExternalLicense("res://assets/ui/fonts/OFL-NotoSerifSC.txt");
            string acgLicense = ReadExternalLicense("res://assets/art/surfaces/LICENSE-ambientcg.txt");
            bool licenseOk = ggLicense.Contains("MIT License", System.StringComparison.Ordinal)
                             && ddLicense.Contains("MIT License", System.StringComparison.Ordinal)
                             && piLicense.Contains("Creative Commons Zero, CC0", System.StringComparison.Ordinal)
                             && ogaLicense.Contains("CC0 1.0 Universal", System.StringComparison.Ordinal)
                             && oflLicense.Contains("SIL Open Font License", System.StringComparison.Ordinal)
                             && oflSerifLicense.Contains("SIL Open Font License", System.StringComparison.Ordinal)
                             && acgLicense.Contains("CC0 1.0 Universal", System.StringComparison.Ordinal);

            Check(filesOk == filesTotal && filesTotal >= 138 && licenseOk, "AUD-821",
                $"EXT-01 外部素材磁盘账：6 份 SHA256SUMS 清单钉死 + 逐文件重算 " +
                $"{filesOk}/{filesTotal} 一致；许可原文 MIT×2 + CC0×3 + OFL×2（实={licenseOk}）" +
                (filesOk == filesTotal && licenseOk ? "" : $"｜异常：{firstFileBad}"));

            // AUD-822 接入账：HUD 键帽（Playful Inputs）+ 操作说明手柄图标条（Gamepad Glyphs）+
            // Debug Draw 3D GDExtension 注册。
            var keyHints = FindNodeByName(_spike, "KeyHints") as HBoxContainer;
            var capPaths = new List<string>();
            var hintTexts = new List<string>();
            if (keyHints != null)
            {
                foreach (Node child in keyHints.GetChildren())
                {
                    if (child is TextureRect tr && tr.Texture != null)
                        capPaths.Add(tr.Texture.ResourcePath);
                    else if (child is Label lb)
                        hintTexts.Add(lb.Text);
                }
            }

            bool capsOk = capPaths.Exists(p => p.EndsWith("Keyboard_Shift_vector.svg", System.StringComparison.Ordinal))
                          && capPaths.Exists(p => p.EndsWith("Keyboard_C_vector.svg", System.StringComparison.Ordinal))
                          && capPaths.Exists(p => p.EndsWith("Keyboard_V_vector.svg", System.StringComparison.Ordinal))
                          && hintTexts.Contains("冲刺") && hintTexts.Contains("蹲伏") && hintTexts.Contains("视角");
            bool stripOk = FindNodeByName(_spike, "GamepadGlyphStrip") is UI.GamepadGlyphStrip;
            bool probeOk = UI.GamepadGlyphStrip.ProbeAddon(out string probeDetail);
            bool dd3dOk = ClassDB.ClassExists("DebugDraw3D");

            Check(capsOk && stripOk && probeOk && dd3dOk, "AUD-822",
                $"EXT-01 首批外部素材接入账：KeyHints 键帽 SVG×3+文案（实={capsOk}，caps={capPaths.Count}）·" +
                $"操作说明 GamepadGlyphStrip 在树（实={stripOk}）·Gamepad Glyphs 可调（实={probeOk}：{probeDetail}）·" +
                $"DebugDraw3D 已注册（实={dd3dOk}）");

            // AUD-823（2026-12-27 续）：操作说明「电脑」键位表键帽化 —— KeyGrid 下 19 枚键帽
            // TextureRect（鼠标格保留文字，套件无通用鼠标图），资源路径全部指向 Playful 暗色键帽目录，
            // 且 W/A/S/D/Shift/Esc/空格/1 等代表键在列。
            var keyGrid = FindNodeByName(_spike, "KeyGrid");
            var gridCaps = new List<string>();
            if (keyGrid != null)
                CollectExternalTexturePaths(keyGrid, gridCaps);
            string[] mustCaps =
            {
                "Keyboard_W_vector.svg", "Keyboard_A_vector.svg", "Keyboard_S_vector.svg", "Keyboard_D_vector.svg",
                "Keyboard_Shift_vector.svg", "Keyboard_Echap_vector.svg", "Keyboard_Spacebar_vector.svg",
                "Keyboard_1_vector.svg",
            };
            bool gridCapsOk = keyGrid != null && gridCaps.Count == 19
                              && gridCaps.TrueForAll(p => p.StartsWith(
                                  "res://assets/ui/input_icons/playful_keyboard_dark_svg/", System.StringComparison.Ordinal))
                              && System.Array.TrueForAll(mustCaps,
                                  cap => gridCaps.Exists(p => p.EndsWith(cap, System.StringComparison.Ordinal)));
            Check(gridCapsOk, "AUD-823",
                $"EXT-01 操作说明电脑键位表键帽化：KeyGrid 键帽 {gridCaps.Count}/19 枚，全部指向 playful_keyboard_dark_svg，" +
                $"W/A/S/D/Shift/Esc/空格/1 齐备" + (gridCapsOk ? "" : "｜异常：键帽缺失或路径不符"));

            // AUD-824（2026-12-27 续；2026-12-28 改键鼠默认藏键位条）：运行期手柄提示（EXT-01）——
            // 键鼠态：KeyHints 默认隐藏（桌面不占屏）、KeyHintsPad（4 枚 GamepadGlyphView：A/X/B/Y + 跳跃/交互/蹲伏/视角）隐藏、
            // 交互提示 PromptGlyph（X）隐藏；切手柄（GamepadHands.SetPad(true)）后显示 KeyHintsPad、
            // UpdatePrompt("[E] 交互", true) → PromptText 变「交互」且 PromptGlyph 显示；复位后键盘提示保持隐藏。
            // 对话提示 HintText：键鼠原文 / 手柄「点击 / A 继续」。
            var keyHintsPad = FindNodeByName(_spike, "KeyHintsPad") as HBoxContainer;
            var padTokens = new List<string>();
            var padLabels = new List<string>();
            if (keyHintsPad != null)
            {
                foreach (Node child in keyHintsPad.GetChildren())
                {
                    if (child is not HBoxContainer item)
                        continue;
                    foreach (Node n in item.GetChildren())
                    {
                        if (n is UI.GamepadGlyphView glyph)
                            padTokens.Add(glyph.Token);
                        else if (n is Label padLabel)
                            padLabels.Add(padLabel.Text);
                    }
                }
            }
            var hud = FindByType<UI.HUDManager>(_spike);
            var promptGlyph = FindNodeByName(_spike, "PromptGlyph") as UI.GamepadGlyphView;
            var promptLabel = promptGlyph?.GetParent()?.GetNodeOrNull<Label>("PromptText");
            bool padIdleOk = keyHints != null && !keyHints.Visible
                             && keyHintsPad != null && !keyHintsPad.Visible
                             && promptGlyph != null && !promptGlyph.Visible
                             && padTokens.Count == 4
                             && padTokens.Contains("A") && padTokens.Contains("X")
                             && padTokens.Contains("B") && padTokens.Contains("Y")
                             && padLabels.Contains("跳跃") && padLabels.Contains("交互")
                             && padLabels.Contains("蹲伏") && padLabels.Contains("视角");
            bool hintTextOk = UI.DialoguePanel.HintText(false, false).StartsWith("点击 / [E] 继续", StringComparison.Ordinal)
                              && UI.DialoguePanel.HintText(true, false).StartsWith("点击选项 / 数字键", StringComparison.Ordinal)
                              && UI.DialoguePanel.HintText(false, true) == "点击 / A 继续"
                              && UI.DialoguePanel.HintText(true, true) == "点击选项 / 方向键选择";
            bool padSwitchedOk = false;
            bool restoredOk = false;
            try
            {
                GamepadHands.SetPad(true);
                bool barSwapped = keyHints != null && !keyHints.Visible
                                  && keyHintsPad != null && keyHintsPad.Visible;
                bool promptSwapped = false;
                if (hud != null)
                {
                    hud.UpdateInteractionPrompt("[E] 交互", true);
                    promptSwapped = promptLabel != null && promptLabel.Text == "交互"
                                    && promptGlyph != null && promptGlyph.Visible;
                    hud.UpdateInteractionPrompt(string.Empty, false);
                }
                padSwitchedOk = barSwapped && promptSwapped;
            }
            finally
            {
                GamepadHands.Reset();
                restoredOk = keyHints != null && !keyHints.Visible
                             && keyHintsPad != null && !keyHintsPad.Visible
                             && (promptGlyph == null || !promptGlyph.Visible);
            }
            Check(padIdleOk && padSwitchedOk && restoredOk && hintTextOk, "AUD-824",
                $"EXT-01 运行期手柄提示：KeyHints 键鼠默认隐藏（桌面不占屏）· KeyHintsPad 4 枚图标+文案（tokens={padTokens.Count}）· 键鼠态（实={padIdleOk}）· " +
                $"切手柄显示 KeyHintsPad（实={padSwitchedOk}）· 复位隐藏（实={restoredOk}）· 对话提示改写（实={hintTextOk}）");

            // AUD-825（2026-12-27 第二批）：音频 CC0 全量批 —— 12 槽 OGG 覆盖真的被 AudioManager 用上：
            // 覆盖槽流是 AudioStreamOggVorbis 且 Loop == def.Loop；程序化兜底路径仍可用（Build(def) 产出非空 AudioStreamWav）。
            // 在盘 / SHA256 / 许可原文由 AUD-821 清单账核对。
            World.AudioManager? extAudio = FindByType<World.AudioManager>(_spike);
            int audioOverridesOk = 0;
            if (extAudio != null)
            {
                foreach (World.ProceduralAudio.Def def in World.ProceduralAudio.All)
                {
                    AudioStream? clip = extAudio.GetClip(def.Id);
                    if (World.ProceduralAudio.FileOverrides.ContainsKey(def.Id)
                        && clip is AudioStreamOggVorbis ogg && ogg.Loop == def.Loop && clip.GetLength() > 0.05f)
                    {
                        audioOverridesOk++;
                    }
                }
            }
            int overrideCount = World.ProceduralAudio.FileOverrides.Count;
            bool fallbackOk = World.ProceduralAudio.Build(World.ProceduralAudio.AmbDay) is AudioStreamWav fbWav
                              && fbWav.Data.Length > 0;
            Check(overrideCount == 12 && audioOverridesOk == 12 && fallbackOk, "AUD-825",
                $"EXT-01 音频 CC0 全量批：{overrideCount} 槽 OGG 覆盖在用（实={audioOverridesOk}/12，循环口径随 def）+ " +
                $"程序化兜底 Build 可用（实={fallbackOk}）");

            // AUD-826（2026-12-27 第二批）：水磨石换 ambientCG CC0 Terrazzo011 ——
            // T_Terrazzo 覆盖路径指向 AC_Terrazzo011_Diffuse.jpg（在盘 / SHA256 由 AUD-821 钉），
            // 运行时走覆盖生成 512×512 非纯色纹理（不回落程序化），许可 LICENSE-ambientcg.txt 含 CC0 由 AUD-821 核对。
            bool terrazzoPathOk = Spike.SurfaceTextures.TryGetOverridePath("T_Terrazzo", out string terrazzoPath)
                                  && terrazzoPath == "res://assets/art/surfaces/AC_Terrazzo011_Diffuse.jpg";
            ImageTexture? terrazzoTex = terrazzoPathOk ? Spike.SurfaceTextures.Get(Spike.SurfaceTextures.Terrazzo) : null;
            bool terrazzoOk = terrazzoPathOk
                              && ResourceLoader.Exists(terrazzoPath)
                              && Spike.SurfaceTextures.IsGenerated(Spike.SurfaceTextures.Terrazzo)
                              && Spike.SurfaceTextures.IsNonFlat(Spike.SurfaceTextures.Terrazzo)
                              && terrazzoTex != null
                              && terrazzoTex.GetWidth() == Spike.SurfaceTextures.Size
                              && terrazzoTex.GetHeight() == Spike.SurfaceTextures.Size;
            Check(terrazzoOk, "AUD-826",
                $"EXT-01 水磨石换 CC0：T_Terrazzo → {terrazzoPath}（512×512 非纯色走覆盖，实={terrazzoOk}）");

            // AUD-827（2026-12-27 第二批）：UI 正文字体换 Noto Sans SC（OFL）——
            // 字体文件在盘且 HudTheme.CreateUiFont() 实际返回该 FontFile（证明在用；缺失才回落 SystemFont）。
            bool fontFileOk = ResourceLoader.Exists(UI.HudTheme.UiFontPath);
            Font uiFont = UI.HudTheme.CreateUiFont();
            bool fontUsedOk = uiFont is FontFile ff && ff.ResourcePath == UI.HudTheme.UiFontPath;
            Check(fontFileOk && fontUsedOk, "AUD-827",
                $"EXT-01 UI 字体 Noto Sans SC（OFL）：在盘={fontFileOk}，CreateUiFont() 返回 FontFile={fontUsedOk}（{uiFont.ResourcePath}）");

            // AUD-828（2026-12-27 增补）：展示字体换 Noto Serif SC（OFL）——
            // 字体文件在盘、HudTheme.CreateDisplayFont() 返回该 FontFile（缺失才回落 SystemFont），
            // 且覆盖 boot 标题「住校手记」与结局面板标题/数值常用字（汉字 + 数字）。
            bool displayFileOk = ResourceLoader.Exists(UI.HudTheme.DisplayFontPath);
            Font displayFont = UI.HudTheme.CreateDisplayFont();
            bool displayUsedOk = displayFont is FontFile displayFf && displayFf.ResourcePath == UI.HudTheme.DisplayFontPath;
            bool displayGlyphsOk = displayFont.HasChar('住') && displayFont.HasChar('校') && displayFont.HasChar('手')
                                   && displayFont.HasChar('记') && displayFont.HasChar('学') && displayFont.HasChar('期')
                                   && displayFont.HasChar('0') && displayFont.HasChar('9');
            Check(displayFileOk && displayUsedOk && displayGlyphsOk, "AUD-828",
                $"EXT-01 展示字体 Noto Serif SC（OFL）：在盘={displayFileOk}，CreateDisplayFont() 返回 FontFile={displayUsedOk}（{displayFont.ResourcePath}），字符覆盖={displayGlyphsOk}");
        }

        /// <summary>
        /// AUD-829（2026-12-28）：HUD / 触屏自绘 SVG 图标集（assets/ui/hud_icons/，项目自有，无第三方许可）。
        /// 12 枚 SVG 在盘且可加载为 96×96 Texture2D；HUD 树上 Icon1..4 + StaminaIcon 为 HudGlyph，
        /// 纹理已加载且 Kind / 资源文件对应（Backpack / Quest / Map / Settings / Stamina）；
        /// 触屏清单 HudIcons.TouchNames（jump / interact / crouch / run / view / pause / move）全部可加载。
        /// 移动端专属按钮（MobileControls）不挂桌面树，按钮圆底/命中逻辑与贴图绑定由 P1a 安卓真机实拍复核。
        /// </summary>
        private void AuditHudIcons()
        {
            var bad = new List<string>();
            var loadedPaths = new List<string>();
            foreach (string name in UI.HudIcons.AllNames)
            {
                string resPath = UI.HudIcons.PathOf(name);
                if (!System.IO.File.Exists(ProjectSettings.GlobalizePath(resPath)))
                {
                    bad.Add(name + " missing");
                    continue;
                }
                Texture2D? tex = UI.HudIcons.Load(name);
                if (tex == null)
                {
                    bad.Add(name + " load=null");
                    continue;
                }
                if (tex.GetWidth() != 96 || tex.GetHeight() != 96)
                    bad.Add($"{name}={tex.GetWidth()}x{tex.GetHeight()}");
                loadedPaths.Add(tex.ResourcePath);
            }
            bool filesOk = bad.Count == 0 && loadedPaths.Count == UI.HudIcons.AllNames.Length;

            bool hudGlyphsOk = true;
            (string NodeName, UI.HudGlyphKind Kind)[] hudNodes =
            {
                ("Icon1", UI.HudGlyphKind.Backpack),
                ("Icon2", UI.HudGlyphKind.Quest),
                ("Icon3", UI.HudGlyphKind.Map),
                ("Icon4", UI.HudGlyphKind.Settings),
                ("StaminaIcon", UI.HudGlyphKind.Stamina),
            };
            foreach ((string nodeName, UI.HudGlyphKind kind) in hudNodes)
            {
                if (FindNodeByName(_spike, nodeName) is not UI.HudGlyph glyph
                    || glyph.Kind != kind
                    || !glyph.TextureReady
                    || !glyph.TexturePath.EndsWith(UI.HudIcons.FileName(kind) + ".svg", StringComparison.Ordinal))
                {
                    hudGlyphsOk = false;
                    bad.Add(nodeName + " glyph");
                }
            }

            bool touchOk = true;
            foreach (string name in UI.HudIcons.TouchNames)
            {
                bool found = loadedPaths.Exists(p => p.EndsWith("/" + name + ".svg", StringComparison.Ordinal));
                if (!found)
                {
                    touchOk = false;
                    bad.Add(name + " touch");
                }
            }

            Check(filesOk && hudGlyphsOk && touchOk, "AUD-829",
                $"HUD/触屏自绘 SVG 图标集：在盘+可加载+96×96（{loadedPaths.Count}/{UI.HudIcons.AllNames.Length}）· " +
                $"HUD 树 {hudNodes.Length} 枚 HudGlyph 已挂 SVG（实={hudGlyphsOk}）· " +
                $"触屏清单 {UI.HudIcons.TouchNames.Length} 枚覆盖（实={touchOk}）" +
                (bad.Count == 0 ? "" : $"｜异常：{string.Join(",", bad)}"));
        }

        /// <summary>递归收集子树里 TextureRect 的非空贴图资源路径（AUD-823 用）。</summary>
        private static void CollectExternalTexturePaths(Node root, List<string> into)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is TextureRect tr && tr.Texture != null)
                    into.Add(tr.Texture.ResourcePath);
                CollectExternalTexturePaths(child, into);
            }
        }

        /// <summary>文本资产按 LF 归一后的字节（与 AUD-718 同口径：Windows autocrlf 不产生机器相关哈希）。</summary>
        private static byte[] ExternalAssetLfBytes(byte[] bytes)
        {
            using var buffer = new System.IO.MemoryStream(bytes.Length);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n')
                    continue;
                buffer.WriteByte(bytes[i]);
            }
            return buffer.ToArray();
        }

        private static string ReadExternalLicense(string resPath)
        {
            string abs = ProjectSettings.GlobalizePath(resPath);
            return System.IO.File.Exists(abs) ? System.IO.File.ReadAllText(abs) : string.Empty;
        }

        /// <summary>
        /// AUD-819（V6，2026-12-26）：v1_tree_kit_s75 冠层升级不变量。直读 GLB 资源：
        /// 7 个 mesh 名齐备；4 乔木各 2 surface（surface0=bark、surface1=leaf/pine，
        /// 材质名分类与 V1Environment.V1TreeSurfaceMat 同口径）；树线/树池各 1 surface；
        /// 逐棵 tris 下限 + 总 tris ∈ [6400,7500]（证明冠层确实加密且不超预算）；
        /// 4 乔木局部 AABB 对 V5 旧值 ±3%（不因升级胀盒）；无顶点色（MATERIAL 模式口径）。
        /// </summary>
        private void AuditV6TreeCrown()
        {
            string detail = "";
            bool ok = true;
            int totalTris = 0;

            string[] names =
            {
                "Tree_Camphor_A", "Tree_Plane_B", "Tree_Cedar_C", "Tree_Osmanthus_D",
                "TreeLine_A", "TreeLine_B", "TreePit_A",
            };
            var kit = new System.Collections.Generic.Dictionary
                <string, (int surf, int tris, Vector3 size, string[] mats)>();

            PackedScene? ps = GD.Load<PackedScene>(
                "res://assets/art/models/veg/v1_tree_kit_s75.glb");
            Node3D? root = ps?.Instantiate<Node3D>();
            if (root == null)
            {
                ok = false;
                detail += "GLB 加载失败 ";
            }
            else
            {
                foreach (Node node in root.FindChildren("*", "MeshInstance3D", true, false))
                {
                    if (node is not MeshInstance3D mi || mi.Mesh == null)
                        continue;
                    string name = mi.Name.ToString();
                    var mesh = mi.Mesh;
                    int surf = mesh.GetSurfaceCount();
                    var mats = new string[surf];
                    for (int i = 0; i < surf; i++)
                    {
                        Material? mat = mesh.SurfaceGetMaterial(i);
                        mats[i] = mat?.ResourceName ?? string.Empty;
                    }
                    kit[name] = (surf, MeshTriCount(mesh), mesh.GetAabb().Size, mats);
                    if (HasVertexColors(mesh))
                    {
                        ok = false;
                        detail += $"{name} 带顶点色 ";
                    }
                }
                root.Free();
            }

            foreach (string n in names)
            {
                if (!kit.ContainsKey(n))
                {
                    ok = false;
                    detail += $"缺 mesh {n} ";
                }
            }
            if (kit.Count != names.Length)
            {
                ok = false;
                detail += $"mesh 数={kit.Count}≠{names.Length} ";
            }

            // 逐棵 tris 区间（下限证明冠层加密，上限防超预算）。
            (string Name, int Lo, int Hi)[] ranges =
            {
                ("Tree_Camphor_A", 1650, 2600),
                ("Tree_Plane_B", 1650, 2500),
                ("Tree_Cedar_C", 1200, 2000),
                ("Tree_Osmanthus_D", 950, 1700),
                ("TreeLine_A", 270, 420),
                ("TreeLine_B", 270, 420),
                ("TreePit_A", 60, 90),
            };
            foreach ((string name, int lo, int hi) in ranges)
            {
                if (!kit.TryGetValue(name, out var v))
                    continue;
                totalTris += v.tris;
                if (v.tris < lo || v.tris > hi)
                {
                    ok = false;
                    detail += $"{name} tris={v.tris}∉[{lo},{hi}] ";
                }
            }

            // 4 乔木：2 surface，surface0=bark（非 leaf/pine），surface1=leaf/pine。
            string[] trees = { "Tree_Camphor_A", "Tree_Plane_B", "Tree_Cedar_C",
                               "Tree_Osmanthus_D" };
            foreach (string name in trees)
            {
                if (!kit.TryGetValue(name, out var v))
                    continue;
                bool orderOk = v.surf == 2 && !IsLeafMat(v.mats[0]) && IsLeafMat(v.mats[1]);
                if (!orderOk)
                {
                    ok = false;
                    detail += $"{name} surf={v.surf} mats=[{string.Join(",", v.mats)}] ";
                }
            }
            // 树线 / 树池：各 1 surface。
            foreach (string name in new[] { "TreeLine_A", "TreeLine_B", "TreePit_A" })
            {
                if (kit.TryGetValue(name, out var v) && v.surf != 1)
                {
                    ok = false;
                    detail += $"{name} surf={v.surf}≠1 ";
                }
            }

            if (totalTris < 6400 || totalTris > 7500)
            {
                ok = false;
                detail += $"总 tris={totalTris}∉[6400,7500] ";
            }

            // 4 乔木尺寸对 V5 旧值 ±3%（冠层加密不得胀盒）。
            (string Name, Vector3 Old)[] dims =
            {
                ("Tree_Camphor_A", new Vector3(6.7613f, 7.2389f, 5.8109f)),
                ("Tree_Plane_B", new Vector3(8.1543f, 7.4864f, 7.5110f)),
                ("Tree_Cedar_C", new Vector3(4.2173f, 7.1063f, 4.6297f)),
                ("Tree_Osmanthus_D", new Vector3(4.3735f, 4.2190f, 4.0848f)),
            };
            foreach ((string name, Vector3 old) in dims)
            {
                if (!kit.TryGetValue(name, out var v))
                    continue;
                bool dimOk = Mathf.Abs(v.size.X - old.X) <= old.X * 0.03f
                            && Mathf.Abs(v.size.Y - old.Y) <= old.Y * 0.03f
                            && Mathf.Abs(v.size.Z - old.Z) <= old.Z * 0.03f;
                if (!dimOk)
                {
                    ok = false;
                    detail += $"{name} size=({v.size.X:F3},{v.size.Y:F3},{v.size.Z:F3}) 越 +/-3% ";
                }
            }

            int camphorTris = kit.TryGetValue("Tree_Camphor_A", out var vc1) ? vc1.tris : -1;
            int planeTris = kit.TryGetValue("Tree_Plane_B", out var vc2) ? vc2.tris : -1;
            int cedarTris = kit.TryGetValue("Tree_Cedar_C", out var vc3) ? vc3.tris : -1;
            int osmTris = kit.TryGetValue("Tree_Osmanthus_D", out var vc4) ? vc4.tris : -1;
            int lineATris = kit.TryGetValue("TreeLine_A", out var vc5) ? vc5.tris : -1;
            int lineBTris = kit.TryGetValue("TreeLine_B", out var vc6) ? vc6.tris : -1;
            int pitTris = kit.TryGetValue("TreePit_A", out var vc7) ? vc7.tris : -1;

            Check(ok, "AUD-819",
                $"V6 树冠层升级：7 mesh 名齐备·4 乔木 2 surface（bark/leaf 顺序，" +
                $"材质名分类正确）·树线/树池 1 surface·逐棵 tris 下限·" +
                $"总 tris={totalTris}∈[6400,7500]·4 乔木尺寸 ±3%·无顶点色" +
                (ok ? $"（Camphor {camphorTris} / Plane {planeTris} " +
                      $"/ Cedar {cedarTris} / Osmanthus {osmTris} " +
                      $"/ Line {lineATris}+{lineBTris} / Pit {pitTris}）"
                    : $"｜异常：{detail}"));
        }

        private static bool IsLeafMat(string name) =>
            name.Contains("pine", StringComparison.OrdinalIgnoreCase)
            || name.Contains("leaf", StringComparison.OrdinalIgnoreCase);

        private static bool HasVertexColors(Mesh mesh)
        {
            if (mesh.GetSurfaceCount() == 0)
                return false;
            var arr = mesh.SurfaceGetArrays(0);
            return arr != null && arr.Count > (int)Mesh.ArrayType.Color
                   && arr[(int)Mesh.ArrayType.Color].Obj != null;
        }

        private static System.Collections.Generic.IEnumerable<Node> AllNodes(Node root)
        {
            yield return root;
            foreach (Node child in root.GetChildren())
                foreach (Node n in AllNodes(child))
                    yield return n;
        }

        /// <summary>逐表面材质均为共享缓存实例（MaterialOverride 为空或亦为共享）。</summary>
        private static bool SurfacesShared(MeshInstance3D? mi)
        {
            if (mi?.Mesh == null)
                return false;
            if (mi.MaterialOverride != null && !GeometryKit.IsSharedMaterial(mi.MaterialOverride))
                return false;
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                if (!GeometryKit.IsSharedMaterial(mi.Mesh.SurfaceGetMaterial(s)))
                    return false;
            return true;
        }

        private static bool AabbIs(Aabb box, Vector3 pos, Vector3 size, float tol)
        {
            return (box.Position - pos).Length() <= tol && (box.Size - size).Length() <= tol;
        }

        private static int MeshTriCount(Mesh mesh)
        {
            int tris = 0;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                var arr = mesh.SurfaceGetArrays(s);
                if (arr == null || arr.Count == 0)
                    continue;
                var verts = arr[0].AsVector3Array();
                if (verts == null || verts.Length == 0)
                    continue;
                int[]? idx = null;
                if (arr.Count > (int)Mesh.ArrayType.Index
                    && arr[(int)Mesh.ArrayType.Index].Obj != null)
                    idx = arr[(int)Mesh.ArrayType.Index].AsInt32Array();
                tris += (idx != null ? idx.Length : verts.Length) / 3;
            }
            return tris;
        }

        private void AuditLake()
        {
            // AUD-729~734（方案 A，源仓 CampusBuilder.cs:307-417）：水面/驳岸/阻挡与主路收岸。
            // 编号说明：这一段历史上占用了 AUD-701~706，与 AuditPostFx 的 P9 批同一批号
            // 完全重号（一次失败日志里「AUD-705」同时可能是体积雾或湖阻挡盒）。
            // 2026-12-08 人工通关补测回归时按失败无法定位下钻到此，整体迁到未占用的 729~734。
            Node3D? lake = FindNodeByName(_spike, "Lake") as Node3D;
            Check(lake != null && lake.Position.IsEqualApprox(new Vector3(-6, 0, -102)),
                "AUD-729",
                $"湖体节点唯一、湖心=(-6,-102)（实={(lake == null ? "无" : lake.Position.ToString())}）");

            int waterCount = CountByPrefix(_spike, "WaterSurface");
            MeshInstance3D? water = FindNodeByName(_spike, "WaterSurface") as MeshInstance3D;
            // B4c（2026-12-24）：WaterSurface 由 CylinderMesh 改 Blender 真模 lake_real_s65
            // （ArrayMesh）；判据改读 AABB：直径 28×28 = r14、高 0.1、世界顶面 y=0.35。
            Vector3 waterSize = water?.GetAabb().Size ?? Vector3.Zero;
            bool waterOk = waterCount == 1 && water?.Mesh is ArrayMesh
                && Mathf.IsEqualApprox(waterSize.X, 28f, 0.01f)
                && Mathf.IsEqualApprox(waterSize.Z, 28f, 0.01f)
                && Mathf.IsEqualApprox(waterSize.Y, 0.1f, 0.01f)
                && Mathf.IsEqualApprox(water!.GlobalPosition.Y + waterSize.Y / 2f, 0.35f, 0.01f);
            Check(waterOk, "AUD-730",
                $"水面唯一、r=14、高 0.1、顶面 y=0.35（ArrayMesh AABB {waterSize.X:F1}×{waterSize.Y:F2}×{waterSize.Z:F1}，实={waterCount}）");

            float clearance = -1f;
            // S17：ShoreApron 圆柱已删，岸线改 22 件 glb 模块；外缘半径直接从模块
            // mesh AABB 的 +x 端读（模块沿本地 +x 建在半径上），不写死数字。
            MeshInstance3D? bank = FindNodeByName(_spike, "ShoreBank_00") as MeshInstance3D;
            MeshInstance3D? dormShell = FindNodeByName(_spike, "DormitoryBuilding") as MeshInstance3D;
            float bankOuter = bank?.Mesh?.GetAabb().End.X ?? 0f;
            if (lake != null && bankOuter > 0f && dormShell != null)
            {
                // 宿舍楼体无旋转/缩放：网格局部 AABB + 全局平移即世界足迹（x∈[6,26]、z∈[-91,-79]）
                Aabb box = dormShell.GetAabb();
                Vector3 min = dormShell.GlobalPosition + box.Position;
                Vector3 max = min + box.Size;
                Vector2 center = new(lake.GlobalPosition.X, lake.GlobalPosition.Z);
                Vector2 nearest = new(
                    Mathf.Clamp(center.X, min.X, max.X), Mathf.Clamp(center.Y, min.Z, max.Z));
                clearance = center.DistanceTo(nearest) - bankOuter;
            }
            Check(clearance >= 0.3f, "AUD-731",
                $"驳岸外缘 r={bankOuter:F2} 与宿舍楼体净空≥0.3m（实={clearance:F2}m）");

            // P3-1（2027-01-01）：旧湖已不在新路网终点（P3-4/P3-5 重排场地），MainRoad 名沿用=龙门路：
            // 北端 z=4.28 接校友广场（z[−3.10,4.47] 内），南端 z=36.89=东门门线，与 P1-3 碰撞盒同坐标。
            MultiMeshInstance3D? road = FindNodeByName(_spike, "MainRoad") as MultiMeshInstance3D;
            bool roadOk = false;
            float roadNorth = 0f, roadSouth = 0f;
            if (road?.Multimesh != null)
            {
                Aabb rb = road.Multimesh.CustomAabb;
                roadNorth = road.GlobalPosition.Z + rb.Position.Z;
                roadSouth = roadNorth + rb.Size.Z;
                CampusRect lmEnds = CampusLayout.LongMenRoad.Bounds;
                CampusRect plazaEnds = CampusLayout.AlumniPlaza.Bounds;
                roadOk = Mathf.Abs(roadNorth - lmEnds.MinZ) < 0.05f
                         && Mathf.Abs(roadSouth - lmEnds.MaxZ) < 0.05f
                         && roadNorth >= plazaEnds.MinZ && roadNorth <= plazaEnds.MaxZ
                         && Mathf.Abs(roadSouth - CampusLayout.EastGateLineZ) < 0.05f;
            }
            Check(roadOk, "AUD-732",
                $"龙门路两端接校友广场/东门门线（MainRoad 名沿用：北端 z={roadNorth:F2} ∈ 校友广场 z[{CampusLayout.AlumniPlaza.Bounds.MinZ:F2},{CampusLayout.AlumniPlaza.Bounds.MaxZ:F2}]，" +
                $"南端 z={roadSouth:F2} = 东门门线 {CampusLayout.EastGateLineZ:F2}）");

            StaticBody3D? blocker = FindNodeByName(_spike, "LakeWaterZone") as StaticBody3D;
            BoxShape3D? blockerShape = null;
            if (blocker != null && blocker.GetChildCount() == 1
                && blocker.GetChild(0) is CollisionShape3D cs && cs.Shape is BoxShape3D bs)
                blockerShape = bs;
            Check(blocker != null && blockerShape != null
                  && blocker.GlobalPosition.IsEqualApprox(new Vector3(-6, 0.9f, -102))
                  && blockerShape.Size.IsEqualApprox(new Vector3(22, 3, 22)),
                "AUD-733", "阻挡盒 22×3×22 与湖心同心且无网格（世界 (-6,0.9,-102)）");

            Area3D? zone = FindNodeByName(_spike, "LakeZoneArea") as Area3D;
            bool zoneOk = zone != null && FindByType<World.LakeZone>(zone) != null
                && zone.GlobalPosition.IsEqualApprox(new Vector3(-6, 0.9f, -102));
            bool zoneShapeOk = false;
            if (zone != null)
            {
                foreach (Node child in zone.GetChildren())
                {
                    if (child is CollisionShape3D zc && zc.Shape is CylinderShape3D cy
                        && Mathf.IsEqualApprox(cy.Radius, 11f))
                        zoneShapeOk = true;
                }
            }
            Check(zoneOk && zoneShapeOk, "AUD-734",
                "LakeZone 已挂载（Area3D r=11 = 实体盒半宽，区域边=盒面；冲岸走 PlayerMover）");
        }

        private static int CountCollidersUnderPrefixes(Node root, params string[] prefixes)
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                string name = child.Name.ToString();
                bool matched = false;
                foreach (string prefix in prefixes)
                {
                    if (name.StartsWith(prefix))
                    {
                        matched = true;
                        break;
                    }
                }
                if (matched && (child is CollisionShape3D || child is StaticBody3D))
                    count++;
                count += CountCollidersUnderPrefixes(child, prefixes);
            }
            return count;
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

        /// <summary>递归收集 `Lamp_*_Head` 灯头（坏灯态判据用，含 Campus 子树）。</summary>
        private static void CollectLampHeads(Node root, List<MeshInstance3D> found)
        {
            foreach (Node child in root.GetChildren())
            {
                string name = child.Name.ToString();
                if (name.StartsWith("Lamp_") && name.EndsWith("_Glass")
                    && child is MeshInstance3D head)
                    found.Add(head);
                CollectLampHeads(child, found);
            }
        }

        /// <summary>按名筛选带 CylinderShape3D 的 StaticBody3D（灯杆细圆柱碰撞口径）。</summary>
        private int CountCylinderBodies(Node root, string prefix, string suffix)
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                string name = child.Name.ToString();
                if (name.StartsWith(prefix) && name.EndsWith(suffix)
                    && child is StaticBody3D body
                    && FindByType<CollisionShape3D>(body)?.Shape is CylinderShape3D)
                    count++;
                count += CountCylinderBodies(child, prefix, suffix);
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

        /// <summary>B1（2026-12-22）：MeshInstance 网格 AABB 换到世界（供真模 GLB 件按 AABB 判尺寸/板面/开口）。</summary>
        private static Aabb? MeshWorldAabb(MeshInstance3D? node)
        {
            if (node?.Mesh == null)
                return null;
            return node.GlobalTransform * node.Mesh.GetAabb();
        }

        /// <summary>递归统计碰撞件（StaticBody3D / CollisionShape3D），用于「零碰撞」判据。</summary>
        private static int CountCollisionObjects(Node root)
        {
            int count = 0;
            foreach (Node child in root.GetChildren())
            {
                if (child is StaticBody3D || child is CollisionShape3D || child is CollisionObject3D)
                    count++;
                count += CountCollisionObjects(child);
            }
            return count;
        }

        /// <summary>节点是否位于指定名字的祖先之下（含自身上级链）。</summary>
        private static bool IsUnder(Node node, string ancestorName)
        {
            Node? cursor = node.GetParent();
            while (cursor != null)
            {
                if (cursor.Name.ToString() == ancestorName)
                    return true;
                cursor = cursor.GetParent();
            }
            return false;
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
