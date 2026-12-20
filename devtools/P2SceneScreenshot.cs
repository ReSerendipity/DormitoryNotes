using System.Threading.Tasks;
using Godot;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P2 场景接线实拍验收：窗口模式跑真实渲染，逐组拍摄六名命名 NPC 的落位
    /// （宿舍楼前三室友 / 教学楼前课代表 / 食堂东侧班主任+科任）。
    /// 触发：`godot --path <repo> -- --p2w-shot`（--p1e-shot/--p1f-shot 同款门控先例）。
    /// 后续块（跑腿/社交接线）追加 HUD 任务槽实拍——见 Run 尾部的扩展注记。
    /// </summary>
    public partial class P2SceneScreenshot : Node
    {
        private static string DormFrontShotPath => ReportPaths.ShotFile("p2w-npc-dormfront-screenshot.png");
        private static string DormEntryShotPath => ReportPaths.ShotFile("p2w-dorm-entry-closeup-screenshot.png");
        private static string TeachingFrontShotPath => ReportPaths.ShotFile("p2w-npc-teachingfront-screenshot.png");
        private static string HomeroomShotPath => ReportPaths.ShotFile("p2w-npc-homeroom-screenshot.png");
        private static string SubjectShotPath => ReportPaths.ShotFile("p2w-npc-subject-screenshot.png");
        private static string DialogueErrandShotPath => ReportPaths.ShotFile("p2w-dialogue-errandchoice-screenshot.png");
        private static string QuestPanelShotPath => ReportPaths.ShotFile("p2w-questpanel-realerand-screenshot.png");
        private static string WindowPickupShotPath => ReportPaths.ShotFile("p2w-itemsource-window-pickup-screenshot.png");
        private static string PillarRowShotPath => ReportPaths.ShotFile("p2w-itemsource-pillarrow-screenshot.png");
        private static string InfoNoticeShotPath => ReportPaths.ShotFile("info-learn-notice-screenshot.png");
        private static string PorchTrimShotPath => ReportPaths.ShotFile("p2w-teach-porch-trim-closeup-screenshot.png");
        private static string SiteClinicShotPath => ReportPaths.ShotFile("p2w-site-clinic-screenshot.png");
        private static string SiteBroadcastShotPath => ReportPaths.ShotFile("p2w-site-broadcast-screenshot.png");
        private static string SiteOfficeShotPath => ReportPaths.ShotFile("p2w-site-office-screenshot.png");
        private static string TrashcanShotPath => ReportPaths.ShotFile("p2w-prop-trashcan-closeup.png");
        private static string LampShotPath => ReportPaths.ShotFile("p2w-site-lamp-closeup.png");
        private static string BoardShotPath => ReportPaths.ShotFile("p2w-site-board-closeup.png");
        private static string BarsShotPath => ReportPaths.ShotFile("p2w-site-bars-closeup.png");
        private static string FlagBaseShotPath => ReportPaths.ShotFile("p2w-prop-flagbase-closeup.png");
        private static string CarShotPath => ReportPaths.ShotFile("p2w-site-car-closeup.png");
        private static string TubShotPath => ReportPaths.ShotFile("p2w-prop-tub-closeup.png");
        private static string ClotheslineShotPath => ReportPaths.ShotFile("p2w-prop-clothesline-closeup.png");

        // S56（2026-12-20）宿舍室内真模近景机位：楼梯间 / 2F 走廊 / 203 房 / 水房 /
        // 门厅隔墙 / 供应站长桌 / 4F 404 门 / 4F 走廊杂物。
        // P2-1：8 张统一加 `-closeup` 后缀，与 site/prop 近景（p2w-site-*-closeup /
        // p2w-prop-*-closeup）同一命名口径。
        private static string DormStairShotPath => ReportPaths.ShotFile("p2w-dorm-stair-flight-closeup.png");
        private static string DormCorridorShotPath => ReportPaths.ShotFile("p2w-dorm-2f-corridor-closeup.png");
        private static string DormRoom203ShotPath => ReportPaths.ShotFile("p2w-dorm-room203-closeup.png");
        private static string DormWaterShotPath => ReportPaths.ShotFile("p2w-dorm-water-room-closeup.png");
        private static string DormVestibuleShotPath => ReportPaths.ShotFile("p2w-dorm-vestibule-closeup.png");
        private static string DormSuppliesShotPath => ReportPaths.ShotFile("p2w-dorm-supplies-station-closeup.png");
        private static string Dorm404ShotPath => ReportPaths.ShotFile("p2w-dorm-404-door-closeup.png");
        private static string Dorm4FDetailShotPath => ReportPaths.ShotFile("p2w-dorm-4f-details-closeup.png");

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p2w-shot")
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            _ = Run();
        }

        private async Task Run()
        {
            // 独立取景相机（压过 spike 玩家相机的 Current 位；眼高约 1.7m）
            var camera = new Camera3D { Name = "P2wShotCamera", Current = true };
            AddChild(camera);

            // 宿舍楼前小广场：三室友（A/B/C 位于 z∈[-77.7,-75.5]，宿舍门 (16,-78.5)）
            camera.Position = new Vector3(16, 1.7f, -68);
            camera.LookAt(new Vector3(16, 1.2f, -78));
            await Wait(0.5f);
            SaveShot(DormFrontShotPath);

            // D（2026-12-20）宿舍真模近景：入口门套（中心 x=16）/台阶/圆管扶手 + 真模窗（x=19）+ 外露圆管线槽；
            // 电话亭在 (17,-73.1)，机位从西南斜拍避开遮挡。
            camera.Position = new Vector3(18.9f, 1.6f, -75.6f);
            camera.LookAt(new Vector3(16.1f, 1.45f, -79.0f));
            await Wait(0.5f);
            SaveShot(DormEntryShotPath);

            // 教学楼门前：课代表（(-14,-44.5)，朝东=面向主干道；教学楼在其北侧背景）
            camera.Position = new Vector3(-21.5f, 1.7f, -41.5f);
            camera.LookAt(new Vector3(-13.5f, 1.1f, -45));
            await Wait(0.5f);
            SaveShot(TeachingFrontShotPath);

            // F（2026-12-20）教学楼真模近景：1F 门廊立柱/雨棚边 + 真模窗模块/石质窗套 + 2F 真模空调外机
            camera.Position = new Vector3(-18.2f, 1.7f, -48.6f);
            camera.LookAt(new Vector3(-15.6f, 3.1f, -54.0f));
            await Wait(0.5f);
            SaveShot(ReportPaths.ShotFile("p2w-teach-window-closeup-screenshot.png"));

            // S53（2026-12-20）二/三号教学楼门廊真模近景：柱础/柱帽/门廊檐口线脚/匾额边框。
            // 门廊正面被一号楼体量挡住（与 S29 探针同法），本帧临时隐藏 TeachingBuilding* 楼体，
            // Vis_TeachPorchTrim 门廊饰件为独立兄弟节点，隐藏楼体不影响其可见性；拍后恢复。
            var hiddenBuildings = new System.Collections.Generic.List<Node3D>();
            foreach (Node n in GetTree().Root.FindChildren("TeachingBuilding", "Node3D", true, false))
            {
                if (n is Node3D t)
                {
                    hiddenBuildings.Add(t);
                    t.Visible = false;
                }
            }
            camera.Position = new Vector3(-14.0f, 1.5f, -49.0f);
            camera.LookAt(new Vector3(-14.0f, 3.0f, -67.1f));
            await Wait(0.5f);
            SaveShot(PorchTrimShotPath);
            foreach (Node3D t in hiddenBuildings)
                t.Visible = true;

            // 食堂东侧同线一对（同线错开 16m，各拍近景一张）：班主任 (20,-31.5)
            // 2026-12-19：旧机位 (20,1.7,-25) 正对高三办公室（x[17.5,22.5]·z[-29.3,-25.7]）
            // 的北墙，镜头被墙糊死（只拍到墙）。改从西南侧 4.3m 斜拍：班主任居中、
            // 身后是办公室南墙 + 西墙门牌「高三办公室」。
            camera.Position = new Vector3(16.2f, 1.7f, -34.9f);
            camera.LookAt(new Vector3(20.0f, 1.15f, -31.3f));
            await Wait(0.5f);
            SaveShot(HomeroomShotPath);

            // 科任 (4,-31.5)
            camera.Position = new Vector3(4, 1.7f, -25);
            camera.LookAt(new Vector3(4, 1.1f, -31.5f));
            await Wait(0.5f);
            SaveShot(SubjectShotPath);

            // S54（2026-12-20）P0-18 三间小平房真模近景。
            // 诊所：E 墙对教学楼（4m 缝，门朝楼），西/南/北均被教学长翼贴死——唯一能完整
            // 看到本体的机位在东侧缝内，朝西拍 E 墙：门扇 + 山墙抹灰 + 勒脚石面 + 挑檐/屋面。
            camera.Position = new Vector3(-27.0f, 1.7f, -62.0f);
            camera.LookAt(new Vector3(-30.8f, 1.3f, -62.0f));
            await Wait(0.5f);
            SaveShot(SiteClinicShotPath);

            // 广播室：门朝 W、窗朝 E，南/东南有树（9.5,-20）遮挡；取西北侧 3/4，
            // 露西门 + 北山墙 + 屋面，避开树冠。
            camera.Position = new Vector3(4.3f, 1.8f, -21.2f);
            camera.LookAt(new Vector3(7.2f, 1.25f, -24.0f));
            await Wait(0.5f);
            SaveShot(SiteBroadcastShotPath);

            camera.Position = new Vector3(15.2f, 1.8f, -23.9f);
            camera.LookAt(new Vector3(20.0f, 1.2f, -27.5f));
            await Wait(0.5f);
            SaveShot(SiteOfficeShotPath);

            // S55（2026-12-20）室外道具组 8 件真模近景：垃圾桶 / 路灯 / 宣传栏 / 单杠 /
            // 旗台底座 / 小汽车 / 洗衣盆 / 晾衣绳。机位参考既有 p2w 取景，避开楼体与树冠遮挡。
            // 垃圾桶 TrashCan_0 @ (3.5,0,-2)（投口/踏杆在 -z 侧，机位取北侧）
            camera.Position = new Vector3(4.6f, 1.15f, -3.2f);
            camera.LookAt(new Vector3(3.5f, 0.45f, -2.0f));
            await Wait(0.5f);
            SaveShot(TrashcanShotPath);

            // 路灯 Lamp_18 @ (6,0,-76.5)：杆身收分/柱础/装饰环/弯臂/灯头壳/灯帽/灯罩
            camera.Position = new Vector3(8.6f, 2.1f, -73.8f);
            camera.LookAt(new Vector3(6.0f, 2.2f, -76.5f));
            await Wait(0.5f);
            SaveShot(LampShotPath);

            // 宣传栏 AnnouncementBoard @ (9,0,-46)：纸面朝 +z（南），机位取西南侧墙外空地
            camera.Position = new Vector3(5.0f, 1.8f, -42.8f);
            camera.LookAt(new Vector3(9.0f, 1.7f, -46.0f));
            await Wait(0.5f);
            SaveShot(BoardShotPath);

            // 单杠 Bars_Rack @ (-25,0,-36.5)：横杆沿 x，机位取西南侧斜拍避开队列 NPC
            camera.Position = new Vector3(-28.2f, 1.8f, -39.3f);
            camera.LookAt(new Vector3(-25.0f, 1.1f, -36.5f));
            await Wait(0.5f);
            SaveShot(BarsShotPath);

            // 旗台底座 @ (-17.5,0,-30)（旗杆本体为代码圆柱，不在本件）
            camera.Position = new Vector3(-14.2f, 1.9f, -26.8f);
            camera.LookAt(new Vector3(-17.5f, 0.5f, -30.0f));
            await Wait(0.5f);
            SaveShot(FlagBaseShotPath);

            // 小汽车 Car_0 @ (25.6,0,-15.5)（停车场北排首位，车头朝 +z）
            camera.Position = new Vector3(27.8f, 1.75f, -12.6f);
            camera.LookAt(new Vector3(25.6f, 0.9f, -15.5f));
            await Wait(0.5f);
            SaveShot(CarShotPath);

            // 洗衣盆 Dorm2F_Water_LaundryTub @ (25.15,3.0,-80.65)（2F 水房内）
            camera.Position = new Vector3(24.4f, 4.35f, -82.0f);
            camera.LookAt(new Vector3(25.15f, 3.3f, -80.65f));
            await Wait(0.5f);
            SaveShot(TubShotPath);

            // 晾衣绳 Dorm2F_Water_LineRig @ (20.95,3.0,-80.45)（2F 水房内；绳架沿 z，机位取东北侧斜拍避开立柱）
            camera.Position = new Vector3(22.6f, 3.9f, -82.0f);
            camera.LookAt(new Vector3(20.95f, 3.75f, -80.45f));
            await Wait(0.5f);
            SaveShot(ClotheslineShotPath);

            // —— 块 3 实拍：真系统栈驱动（对话跑腿选项门控 + 任务槽真跑腿）——
            // 与 CampusSpike.MountRuntimeSystems 同一套接线（GUI 分支的 headless 等价物）
            var spike = GetParent<CampusSpike>();
            var game = new DormitoryNotes.Core.GameManager { Name = "P2wShotGameManager" };
            AddChild(game);
            AddChild(new DormitoryNotes.Core.TimeManager { Name = "P2wShotClock" });
            var dialogue = new DormitoryNotes.NPC.DialogueSystem { Name = "P2wShotDialogue" };
            AddChild(dialogue);
            AddChild(new DormitoryNotes.Quest.QuestManager { Name = "P2wShotQuest" });
            var board = new DormitoryNotes.Core.ErrandManager { Name = "P2wShotErrand" };
            board.BindCatalog(spike.Library.ErrandCatalog);
            AddChild(board);
            var inventory = new DormitoryNotes.Player.InventorySystem { Name = "P2wShotInventory" };
            AddChild(inventory);
            inventory.BindCatalog(spike.Library.ItemCatalog);
            // 情报批：情报账本进实拍栈（学到瞬间的通知走 NoticePanel 展示位）
            var info = new DormitoryNotes.Core.InfoSystem { Name = "P2wShotInfo" };
            AddChild(info);
            UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
            game.StartNewGame();
            await Wait(0.3f); // HUD 可见性门（Playing）与首帧渲染

            // 对话：周晚 start 行——Dawn 窗口只早餐可接（真实门控），选项条在第 1 格
            var npcA = spike.GetNode<DormitoryNotes.NPC.NpcDialogueInteractable>(
                "Campus/NamedStudents/NPC_Roommate_A");
            camera.Position = new Vector3(12, 1.7f, -72);
            camera.LookAt(new Vector3(12, 1.1f, -75.5f)); // 取景对准周晚（对话条为屏幕空间件）
            npcA.Interact(this);
            await Wait(0.3f);
            SaveShot(DialogueErrandShotPath);

            // 接单：任务槽被真跑腿占用（HUD 左上 QuestPanel）
            dialogue.DebugSelectChoice(0);
            await Wait(0.3f);
            SaveShot(QuestPanelShotPath);
            dialogue.DebugAdvance(); // l3 收尾 → 结束对话（后续镜头不再被对话面板遮挡）
            await Wait(0.3f);

            // —— 取物点块实拍：教学侧三柱一排（沿主干道西缘南望）——
            camera.Position = new Vector3(-4.5f, 1.7f, -17);
            camera.LookAt(new Vector3(-4.5f, 1.2f, -36));
            await Wait(0.3f);
            SaveShot(PillarRowShotPath);

            // —— 取物点块实拍：早餐窗口取物入包（推到 Breakfast 开窗 → 交互 → 背包面板）——
            var shotClock = GetNode<DormitoryNotes.Core.TimeManager>("P2wShotClock");
            shotClock.AdvanceMinutes(105); // 05:30 → 07:15（Breakfast 窗口中段；+80 只到 06:50 MorningStudy——关窗）
            var window = spike.GetNode<DormitoryNotes.Player.ErrandItemSource>(
                "Campus/ErrandSources/ErrandSource_CanteenWindow");
            camera.Position = new Vector3(6.5f, 1.7f, -41);
            camera.LookAt(new Vector3(11, 1.2f, -41));
            window.Interact(this);
            var panelsLayer = GetNode<Godot.CanvasLayer>("PanelsCanvas");
            var invPanel = UI.HudCanvasBuilder.BuildInventoryPanel(panelsLayer);
            invPanel.DebugOpen();
            await Wait(0.3f);
            SaveShot(WindowPickupShotPath);

            // —— 情报批实拍：学到瞬间以通知展示（D2 口耳相传的 UI 展示位 = NoticePanel）——
            // 通知条队列逐条显示（单条 ~4s）；轮询等"记下了一件事"真正上屏再拍，
            // 否则前一格"已拾取"还在停留期，拍到的仍是旧条
            invPanel.DebugClose();
            info.Learn("info_history_bell");
            await WaitForNoticeText("记下了一件事：主楼前那口铜钟", 15f);
            await Wait(0.4f); // 淡入完成
            SaveShot(InfoNoticeShotPath);

            // ── S56 宿舍室内真模近景（机位贴楼层标高：2F 楼板 y=3.0，4F 楼板 y=9.0）──
            // 游戏栈启动后玩家相机抢占 Current；室内机位需重新抢回取景相机，否则整组拍到玩家出生位。
            camera.Current = true;
            // 楼梯间：2F 平台上望上 3F 梯段（踏步圆鼻/防滑条/栏板扶手圆管）
            camera.Position = new Vector3(8.8f, 3.9f, -83.3f);
            camera.LookAt(new Vector3(11.6f, 5.4f, -83.3f));
            await Wait(0.5f);
            SaveShot(DormStairShotPath);

            // 2F 走廊：南墙踢脚叠级 + 水房/203 门洞门套线
            camera.Position = new Vector3(13.2f, 3.9f, -82.5f);
            camera.LookAt(new Vector3(23.5f, 3.5f, -83.3f));
            await Wait(0.5f);
            SaveShot(DormCorridorShotPath);

            // 203 房内：北/西/东墙裙 + 南墙壳与门洞线脚（机位在房内靠门）
            camera.Position = new Vector3(23.2f, 3.9f, -85.3f);
            camera.LookAt(new Vector3(23.2f, 3.5f, -87.9f));
            await Wait(0.5f);
            SaveShot(DormRoom203ShotPath);

            // 水房内：瓷砖带压顶/下脚线 + 门套叠级线与执手
            camera.Position = new Vector3(23.0f, 3.9f, -80.3f);
            camera.LookAt(new Vector3(23.0f, 3.5f, -82.5f));
            await Wait(0.5f);
            SaveShot(DormWaterShotPath);

            // 门厅（1F 楼梯前室）：北墙（Dorm1F_Vestibule_N，x 6.3..13.2 / 墙脚到顶压条）+
        // 直跑楼梯（踏步/栏板扶手）+ 隔墙门洞（x 7.4..8.6）三件同框。
        // P2-1：旧机位 (12.7,1.7,-83.25)→(13.3,1.3,-83.25) 贴在隔墙 E 墙面上仅 0.6m，
        // 整帧只剩一片墙面（E 墙的墙脚/压条做在东面 x=13.38，室内侧看不到）。
        // 改站前室西北角（x≈6.7）朝东南看：左北墙、中梯段、右隔墙与门洞（通往门厅）。
        camera.Position = new Vector3(6.75f, 1.5f, -83.55f);
        camera.LookAt(new Vector3(10.9f, 1.2f, -82.85f));
        await Wait(0.5f);
        SaveShot(DormVestibuleShotPath);

            // 供应站：长桌面板厚/裙板/桌腿 + 签字本
            camera.Position = new Vector3(22.0f, 1.6f, -74.7f);
            camera.LookAt(new Vector3(22.0f, 0.8f, -75.6f));
            await Wait(0.5f);
            SaveShot(DormSuppliesShotPath);

            // 4F 走廊东端：404 门板格心/门框/旧毛巾（机位略偏南，包住门扇南挂毛巾）
            camera.Position = new Vector3(24.3f, 10.0f, -82.6f);
            camera.LookAt(new Vector3(25.62f, 10.0f, -83.0f));
            await Wait(0.5f);
            SaveShot(Dorm404ShotPath);

            // 4F 走廊杂物：告示框/纸、消火栓箱、纸箱、脸盆、水桶、拖把（贴南墙 z≈-82.6，
            // 机位站走廊北侧 z=-83.8 朝南拍，避免被墙糊死）
            camera.Position = new Vector3(18.5f, 10.0f, -83.8f);
            camera.LookAt(new Vector3(18.5f, 9.6f, -82.6f));
            await Wait(0.5f);
            SaveShot(Dorm4FDetailShotPath);

            camera.QueueFree();
            GetTree().Quit(0);
        }

        /// <summary>轮询底部通知条文字，等指定消息真正上屏（队列积压时前一格会先停留数秒）。</summary>
        private async Task WaitForNoticeText(string expected, float timeoutSeconds)
        {
            Label? notice = GetNodeOrNull<Label>("PanelsCanvas/NoticePanel/NoticeText");
            float waited = 0f;
            while (waited < timeoutSeconds)
            {
                if (notice != null && notice.Text.Contains(expected))
                    return;
                await Wait(0.1f);
                waited += 0.1f;
            }
            GD.Print($"P2W_NOTICE_TIMEOUT 未等到「{expected}」");
        }

        private async Task Wait(float seconds)
        {
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        }

        private void SaveShot(string path)
        {
            var image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P2W_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P2W_SHOT_FAILED {err}");
        }
    }
}
