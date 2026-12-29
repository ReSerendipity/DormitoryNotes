using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P1e HUD 渲染验证（第 12 批）：以窗口模式跑一次真实渲染并截图存 reports/。
    /// 触发：`godot --path <repo> -- --p1e-shot`（`--` 后的用户参数，P1c 盘点口径的
    /// 既有 GUI 截图手段；headless 无渲染表面不适用本工具）。
    ///
    /// 鼠标注记：窗口模式下 spike 的 FirstPersonController 会捕获鼠标（P0 老问题，
    /// ui_cancel 可释放）——截图取的是视口纹理，不受捕获影响；进程退出即释放，
    /// 全程无需人工干预。HUD 数据源：构造 GameManager+TimeManager 进入 Playing
    /// （HUDManager 的可见性门禁），并对全部六件发布一轮演示事件让 QuestPanel/
    /// DistanceIndicator/NoticePanel/InteractionPrompt 都可见，验证「文本非方块、
    /// 控件未出屏、无重叠」。
    /// </summary>
    public partial class P1eHudScreenshot : Node
    {
        private static string ShotPath => ReportPaths.ShotFile("p1e-hud-screenshot.png");

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p1e-shot")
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
            // 数据源：进 Playing 才开 HUD 可见性门
            var game = new GameManager { Name = "P1eShotGameManager" };
            var clock = new TimeManager { Name = "P1eShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);

            // 演示事件：让常驻隐藏的三件（alpha 初始 0）在截图里可见
            EventBus.Publish(new QuestStartedEvent("早自习",
                "进教学楼，到一楼教室门口", "教室门口", isFake: false));
            EventBus.Publish(new QuestProgressedEvent("教学楼入口", 13f, withinDisplayRange: true,
                hasBearing: true, bearingDegrees: 344.2f)); // 出生点→教室门口：北偏西约 16°
            EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
            EventBus.Publish(new NoticeEvent("巡考老师从前门进来了，别东张西望。"));
            EventBus.Publish(new StaminaChangedEvent(86f, 62f));
            EventBus.Publish(new BatteryChangedEvent(70f, 55f, true));
            // P1-2：时段行演示「(禁足)」警戒标色（主题 token HudTheme.DangerText 的 BBCode）
            EventBus.Publish(new ConfinementStateChangedEvent(true, "禁足"));

            // 等布局/字体/Tween 首帧稳定
            await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);

            var image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(ShotPath);
            GD.Print(err == Error.Ok
                ? $"P1E_SHOT_SAVED {ShotPath} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P1E_SHOT_FAILED {err}");

            await CaptureDialogue(dialogueShot =>
            {
                // 对话演示 1：三普通选项全显示
                var npcA = MakeNpc("roommate_a", "周晚", makeErrandChoice: false);
                dialogueShot.StartDialogue(npcA);
                dialogueShot.DebugAdvance(); // 到选项句
            }, DialogueShotPath);

            await CaptureDialogue(dialogueShot =>
            {
                // 对话演示 2：跑腿选项被过滤（DialogueSystem.IsChoiceAvailable 端到端）
                var npcB = MakeNpc("roommate_b", "李文博", makeErrandChoice: true);
                dialogueShot.StartDialogue(npcB);
                dialogueShot.DebugAdvance();
            }, DialogueFilteredShotPath);

            // DLG-04：历史面板开态（50 条上限；此处展示本进程已发生的两句）
            await CaptureDialogue(dialogueShot =>
            {
                dialogueShot.StartDialogue(MakeNpc("roommate_a", "周晚", makeErrandChoice: false));
                dialogueShot.DebugAdvance();
                GetNode<Button>("PanelsCanvas/DialoguePanel/Box/HistoryButton")
                    .EmitSignal(Button.SignalName.Pressed);
            }, DialogueHistoryShotPath);

            // 设置面板开态 + 存读面板开态（含覆盖确认卡弹出态）
            var saveSys = new SaveSystem { Name = "P1eShotSaveSystem" };
            AddChild(saveSys);
            var panelsLayer = GetNodeOrNull<Godot.CanvasLayer>("PanelsCanvas");
            UI.SettingsPanel settings = UI.HudCanvasBuilder.BuildSettingsPanel(panelsLayer!);
            UI.SavePanel savePanelUi = UI.HudCanvasBuilder.BuildSavePanel(panelsLayer!);

            settings.Open();
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), SettingsShotPath);

            // CTL-04：改键面板开态（10 行动作 + 恢复默认/关闭）
            GetNode<Button>("PanelsCanvas/SettingsPanel/Box/KeyBindButton")
                .EmitSignal(Button.SignalName.Pressed);
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), KeyBindShotPath);
            GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/CloseButton")
                .EmitSignal(Button.SignalName.Pressed);

            // P9-D3：同机位 150% + 高对比（只改本进程内存态，不写 user:// 配置）
            // 2026-12-29：补 125% 中间档实拍（三张），验证 125% 也不叠字。
            UI.HudTheme.SetFontScale(GetTree().Root, 1.25f);
            UI.HudTheme.SetHighContrast(GetTree().Root, true);
            settings.Close();
            settings.Open();
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11yGameplay125Path);

            UI.HudTheme.SetFontScale(GetTree().Root, 1.5f);
            settings.Close();
            settings.Open(); // Refresh 两键文案到 150%/高
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11yGameplayShotPath);
            // 2026-12-29：150% 字号下的对话面板实拍（6 行选项行距/右上四键/旁白条的布局验证）。
            settings.Close();
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            await CaptureDialogue(dialogueShot =>
            {
                dialogueShot.StartDialogue(MakeNpc("roommate_a", "周晚", makeErrandChoice: false));
                dialogueShot.DebugAdvance();
            }, DialogueA11y150Path);
            UI.HudTheme.SetFontScale(GetTree().Root, 1f);
            UI.HudTheme.SetHighContrast(GetTree().Root, false);
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            settings.Close();

            // 存读面板：预置一个手动档让「存入」走覆盖确认卡路径
            savePanelUi.Open(allowSave: true);
            // Confirm 卡根节点是 Control（非 Button）——泛型取型须匹配，否则抛类型错
            GetNode<Godot.Control>("PanelsCanvas/SavePanel/Box/Confirm").Visible = true;
            GetNode<Godot.Label>("PanelsCanvas/SavePanel/Box/Confirm/ConfirmText").Text =
                "手动 1 号槽已有存档，确定覆盖吗？";
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), SavePanelShotPath);

            // —— 4b 四面板实拍（第 18 批；锚点已按 Godot 口径复核：0=顶/1=底，
            // 中心/顶中/左上/左下/右下五形态统一走 HudTheme.UnityY 单一真源换算）——
            // 建造序照源仓语义（Inventory→MainMenu→Pause→…→Ending 后建画在上）；
            // Save/Settings 复用早段实例（单例守卫），Ending/MainMenu/Pause/Inventory 新建
            UI.InventoryPanel invShot = UI.HudCanvasBuilder.BuildInventoryPanel(panelsLayer!);
            UI.EndingPanel endingShot = UI.HudCanvasBuilder.BuildEndingPanel(panelsLayer!);
            UI.MainMenuPanel mainMenuShot = UI.HudCanvasBuilder.BuildMainMenuPanel(panelsLayer!,
                savePanelUi, settings, endingShot);
            UI.PausePanel pauseShot = UI.HudCanvasBuilder.BuildPausePanel(panelsLayer!,
                savePanelUi, settings);

            // 背包态：挂真实 InventorySystem 放两件演示物品（格位渲染名字/数量/首字回退）
            var invSys = new DormitoryNotes.Player.InventorySystem { Name = "P1eShotInventorySystem" };
            AddChild(invSys);
            invSys.Add(new Core.Data.ItemData
            {
                ItemId = "battery", DisplayName = "电池",
                Description = "给手电筒补充 50% 电量。",
                Effect = Core.Data.ItemUseEffect.Battery, EffectAmount = 50f, MaxStack = 4,
                // 2026-12-29：与真实内容库一致挂程序化图标（旧夹具没挂 Icon，截图里是 44pt 首字回退）。
                Icon = UI.ItemIconFactory.Get("battery"),
            }, 3);
            invSys.Add(new Core.Data.ItemData
            {
                ItemId = "notebook", DisplayName = "笔记本",
                Description = "封面写着\"值日记录\"。",
                Effect = Core.Data.ItemUseEffect.None, MaxStack = 1,
                Icon = UI.ItemIconFactory.Get("notebook"),
            }, 1);
            invShot.DebugOpen(); // Tab 语义：Playing→Paused
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), InventoryShotPath);
            invShot.DebugClose();

            // 暂停态：Playing→Paused
            game.ChangeState(GameState.Paused);
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), PauseShotPath);
            game.ChangeState(GameState.Playing);

            // 结局态：出分展示（E4 判据真实数值：压抑 40≤40/名次前 30%/社交 61≥60）
            endingShot.ShowEnding(Core.EndingTrack.E4_Numb, 40f, 55f, 3, 61);
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), EndingShotPath);

            // M7AM 真实 GUI 点击回归：从按钮中心注入一次左键按下+抬起，而不是直接调方法。
            var endingButton = endingShot.GetNode<Button>("../Box/ContinueButton");
            ClickViewport(endingButton.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (endingShot.IsOpen)
            {
                GD.PrintErr("P1E_ENDING_CLICK_FAILED panel_still_open");
                endingShot.ContinueToMainMenu(); // 仅保截图序列继续，失败已显式打印
            }
            else
            {
                GD.Print($"P1E_ENDING_CLICK_OK state={game.CurrentState}");
            }
            UI.EndingPanel.ClearEndingState(); // 不留脏标记（截图轮的演示结局）

            // 主菜单初始态（ContinueToMainMenu 已切 MainMenu：GameStateChangedEvent → Show）
            // 1.6s 让 PlayIntro 的按钮淡入（0.55s 起 0.45s）真正结束，否则截图只有封面/标题，
            // 不能用来看按钮对比度与底衬。
            await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), MainMenuShotPath);

            // M7AM 追加：结局 host 收起后，主菜单的鼠标不能被残留全屏 Stop 层吞掉。
            var settingsButton = mainMenuShot.GetNode<Button>("../Box/SettingsButton");
            ClickViewport(settingsButton.GetGlobalRect().GetCenter());
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            if (!settings.IsOpen)
            {
                GD.PrintErr("P1E_MAINMENU_CLICK_FAILED settings_still_closed");
                settings.Open();
            }
            else
            {
                GD.Print("P1E_MAINMENU_CLICK_OK");
            }
            settings.Close();
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);

            // P9-D3 可访问性实拍：150% + 高对比（只改本进程内存态，不写 user:// 配置）
            // 2026-12-29：先拍 125% 档结局/设置/主菜单，再拍 150% 档。
            UI.HudTheme.SetFontScale(GetTree().Root, 1.25f);
            UI.HudTheme.SetHighContrast(GetTree().Root, true);
            endingShot.ShowEnding(Core.EndingTrack.E4_Numb, 40f, 55f, 3, 61);
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), EndingA11y125ShotPath);
            endingShot.ContinueToMainMenu();
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            settings.Open();
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11ySettings125ShotPath);
            settings.Close();
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11yMainMenu125ShotPath);

            UI.HudTheme.SetFontScale(GetTree().Root, 1.5f);
            endingShot.ShowEnding(Core.EndingTrack.E4_Numb, 40f, 55f, 3, 61);
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), EndingA11yShotPath);
            endingShot.ContinueToMainMenu();
            await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
            settings.Open();
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11ySettingsShotPath);
            settings.Close();
            await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
            SaveShot(GetViewport().GetTexture().GetImage(), A11yMainMenuShotPath);

            GetTree().Quit(0);
        }

        private static string MainMenuShotPath => ReportPaths.ShotFile("p1e-mainmenu-screenshot.png");
        private static string PauseShotPath => ReportPaths.ShotFile("p1e-pause-screenshot.png");
        private static string EndingShotPath => ReportPaths.ShotFile("p1e-ending-screenshot.png");
        private static string InventoryShotPath => ReportPaths.ShotFile("p1e-inventory-screenshot.png");

        private static string SettingsShotPath => ReportPaths.ShotFile("p1e-settings-screenshot.png");
        private static string SavePanelShotPath => ReportPaths.ShotFile("p1e-savepanel-screenshot.png");

        // P9-D3：150% 字号 + 高对比的固定实拍（报告引用，不入库）；2026-12-29 补 125% 中间档
        private static string A11yGameplayShotPath => ReportPaths.ShotFile("p1e-a11y-hud-150.png");
        private static string A11ySettingsShotPath => ReportPaths.ShotFile("p1e-a11y-settings-150.png");
        private static string A11yMainMenuShotPath => ReportPaths.ShotFile("p1e-a11y-mainmenu-150.png");
        private static string EndingA11yShotPath => ReportPaths.ShotFile("p1e-a11y-ending-150.png");
        private static string A11yGameplay125Path => ReportPaths.ShotFile("p1e-a11y-hud-125.png");
        private static string A11ySettings125ShotPath => ReportPaths.ShotFile("p1e-a11y-settings-125.png");
        private static string A11yMainMenu125ShotPath => ReportPaths.ShotFile("p1e-a11y-mainmenu-125.png");
        private static string EndingA11y125ShotPath => ReportPaths.ShotFile("p1e-a11y-ending-125.png");

        private static void SaveShot(Godot.Image image, string path)
        {
            Godot.Error err = image.SavePng(path);
            GD.Print(err == Godot.Error.Ok
                ? $"P1E_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P1E_SHOT_FAILED {err}");
        }

        private static string DialogueA11y150Path => ReportPaths.ShotFile("p1e-a11y-dialogue-150.png");

        /// <summary>按控件当前屏幕矩形中心投递一次真实左键按下+抬起（M7AM 按钮回归）。</summary>
        private void ClickViewport(Vector2 position)
        {
            var down = new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = true,
                Position = position, GlobalPosition = position,
            };
            GetViewport().PushInput(down, true);
            var up = new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = false,
                Position = position, GlobalPosition = position,
            };
            GetViewport().PushInput(up, true);
        }

        private static string DialogueShotPath => ReportPaths.ShotFile("p1e-dialogue-screenshot.png");
        private static string DialogueFilteredShotPath => ReportPaths.ShotFile("p1e-dialogue-filtered-screenshot.png");
        private static string DialogueHistoryShotPath => ReportPaths.ShotFile("p1e-dialogue-history.png");
        private static string KeyBindShotPath => ReportPaths.ShotFile("p1e-keybind-panel.png");

        /// <summary>挂 DialogueSystem → 驱动到目标态 → 稳定一拍 → 存图（沿用 --p1e-shot 门控）。
        /// 存图后自动收尾本次对话——StartDialogue 守卫 GameState==Playing，
        /// 不收尾会让下一段的驱动被状态门拦下（首轮实测教训）。</summary>
        private async Task CaptureDialogue(System.Action<NPC.DialogueSystem> drive, string path)
        {
            // 复用同一个实例：DialogueSystem._Ready 有单例守卫，每次 new 会让后建者自毁，
            // 面板里的 NPC.DialogueSystem.Instance 仍指向旧实例（历史/跳过按钮会误判不在对话中）。
            NPC.DialogueSystem dialogue = NPC.DialogueSystem.Instance
                ?? new NPC.DialogueSystem { Name = "P1eShotDialogue" };
            if (dialogue.GetParent() == null)
                AddChild(dialogue);
            drive(dialogue);

            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            var img = GetViewport().GetTexture().GetImage();
            Error err = img.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P1E_SHOT_SAVED {path} size={img.GetWidth()}x{img.GetHeight()}"
                : $"P1E_SHOT_FAILED {err}");

            // 收尾：选第一个可见选项（跳 l3）再推一句到结束，把 GameState 还回 Playing。
            // 注意只推进一次——对话结束后 _currentLine 已置 null，多余推进会 NRE
            // 且 async void 吞异常中断后续截图（本轮实测教训）
            if (dialogue.IsActive)
            {
                dialogue.DebugSelectChoice(0); // l2 → l3
                dialogue.DebugAdvance();       // l3 → 结束 → 回 Playing
            }
        }

        /// <summary>P1d 对话数据结构的演示版：l1（线性）→ l2（选项）→ l3（收尾）。</summary>
        private static Core.Data.NPCData MakeNpc(string npcId, string displayName, bool makeErrandChoice)
        {
            var npc = new Core.Data.NPCData { NpcId = npcId, DisplayName = displayName };
            var script = new Core.Data.DialogueData { DialogueId = "dlg_shot_" + npcId };
            script.Lines.Add(Core.Data.ContentDrafts.Line("l1", displayName,
                makeErrandChoice ? "文博欲言又止：「帮我带样东西成不？」" : "吃了没？今早的粥又稀得能照见人影。",
                "l2"));
            var line2 = Core.Data.ContentDrafts.Line("l2", displayName,
                // DLG-01：故意用 100+ 字长句，截图用于验证正文自动换行（不参与 P1A 断言）。
                makeErrandChoice
                    ? "就是去小卖部捎包烟——跑腿的事，回头谢你。"
                    : "他把名单折回袖子里，声音压得很低：「今晚熄灯以后别急着睡。走廊尽头那扇门要是响了三下，你先别应声，等我把手电递给你，我们再一起过去看。要是听见有人叫你的名字，也别回头，先看我的手势。」");
            line2.Choices.Add(new Core.Data.DialogueChoiceData
            {
                Label = "没什么事", NextLineId = "l3", TrustDelta = 5,
            });
            line2.Choices.Add(new Core.Data.DialogueChoiceData
            {
                Label = makeErrandChoice ? "答应跑腿" : "借我点钱",
                NextLineId = "l3",
                TrustDelta = makeErrandChoice ? 8 : -3,
                // 跑腿选项（ErrandManager 候任务批接入）——DialogueSystem 过滤：不可见
                Action = makeErrandChoice
                    ? Core.Data.ErrandChoiceAction.Accept
                    : Core.Data.ErrandChoiceAction.None,
            });
            if (!makeErrandChoice)
            {
                line2.Choices.Add(new Core.Data.DialogueChoiceData
                {
                    Label = "回头再说", NextLineId = "l3", TrustDelta = 0,
                });
            }
            script.Lines.Add(line2);
            script.Lines.Add(Core.Data.ContentDrafts.Line("l3", displayName, "那先这样。"));
            npc.DefaultDialogue = script;
            return npc;
        }
    }
}
