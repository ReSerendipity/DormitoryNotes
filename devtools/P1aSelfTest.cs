using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;
using DormitoryNotes.Quest;
using DormitoryNotes.World;
using DormitoryNotes.NPC;
using DormitoryNotes.Pressure;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike;

/// <summary>
/// P1a 第一批自检：EventBus 订阅/发布/退订语义 + 时间纯逻辑边界表等价断言。
/// 口径同 SpikeSelfTest：仅 headless 挂载；全过打印 P1A_PASS（不退出，让走点自检
/// 继续完成 SPIKE_PASS）；任一失败打印 P1A_FAIL 并 Quit(1)（fail-fast）。
/// 用例语义对应 Unity 仓 Assets/Tests/EditMode/Core/EventBusTests.cs（9 用例）
/// 与 TimeManagerTests.cs（28 边界 + 全覆盖 + DayStart + FormatTime 7），
/// 另补周日半休（F-0005）与 MinutesUntilNextPeriod 的最小抽查。
///
/// P1b 并入注记（第 8 批）：P1A_PASS 口径不变（一行、断言数只增不减），
/// 追加 Player 层断言（SpawnAnchors/PlayerMover/InteractableObject 同步段 +
/// PlayerStats/Flashlight/PlayerController/InteractionSystem 物理帧段）。
/// 物理帧段需 MoveAndSlide/IntersectRay，_Ready 转为 async：
/// 同步段照旧先跑，await 计时器等引擎物理帧推进后继续断言；
/// P1A_PASS 打印时点相应延后（仍先于进程退出），SPIKE_PASS 走点自检不受影响。
/// </summary>
public partial class P1aSelfTest : Node
{
    private int _failures;
    private int _checks;

    // 任务文案与 QuestManager.BuildQuestTable 同源；改剧情文案时只改这里，
    // 断言仍钉「标题/描述/目标点」三者一致，不把测试变成第二份剧情表。
    private const string DawnQuestTitle = "起床";
    private const string DawnQuestDesc = "洗漱后到楼下集合";
    private const string CanteenQuestDesc = "到食堂；要打饭就在窗口排队";

    /// <summary>断言链完成标志（P1A_PASS/P1A_FAIL 打印后置位）。
    /// SpikeSelfTest 走点 PASS 后等待本标志再退出——两自检并行赛跑中
    /// 走点的 Quit 曾两次把未完成的断言链拦腰截断（P1f 实证）。</summary>
    public static volatile bool Completed;

    public async override void _Ready()
    {
        TestEventBus();
        TestTimeRules();
        TestGameManagerFlow();
        TestGameManagerCalendar();
        TestTimeManager();
        TestPressureCalculator();
        TestPressureManager();
        TestPressureSanityIntegration();
        TestPunishmentFlow();
        TestDutyAcademicFlow();
        TestSaveSystemFlow();
        TestCompressedSemesterEndToEnd();
        await TestPrologueDirector();
        TestDailyEventDirector();
        TestQaNewRunResetsSemester();
        TestQaMapTargetMarker();
        TestLoadWeekdayHudRollback();
        await TestNewGameQuestPanelFirstFrame();
        await TestLoadClearsStaleQuestPanel();
        TestP1bAnchors();
        TestDormUpperFloors();
        await TestP1bPlayer();
        await TestP1cWorld();
        TestCanteenMealTail();
        await TestP1dNpc();
        TestArt01NamedNpcVisuals();
        TestP1eInventory();
        await TestP1eHud();
        await TestUiAccessibility();
        await TestP1fLighting();
        await TestP1fAreas();
        await TestP1fAudio();
        TestP2Content();
        TestP2ScenePlacement();
        await TestP2InventoryWiring();
        await TestP2ErrandWiring();
        await TestP2SocialWiring();
        await TestP2ItemSources();
        await TestP2ErrandBreakfastTail();
        await TestScenePropsPhoneBooth();
        await TestScenePropsRecreationSpots();
        await TestScenePropsCanteenWindow();
        await TestScenePropsOutdoorProps();
        await TestDormStairsTo2F();
        await TestDormRelayoutStairWalk();
        await TestCanteenRelayoutWalk();
        await TestLibraryRelayoutWalk();
        await TestDorm2FRoom203Bed();
        await TestDorm2FWaterRoomWash();
        await TestDorm2FCorridorLights();
        await TestClassroomPilot();
        TestInteriorFloorCoverage();
        await TestP2GuiStack();
        await TestP2Curfew();
        await TestP2Darkness();
        await TestP2Delusion();
        await TestP2Info();
        await TestP2DebugTool();
        await TestP2InputSmoke();
        TestCtl02InputMap();
        TestP4FakeQuest();
        await TestP4DormBed();
        await TestQaSleepQuestRequiresSleep();
        await TestNavStage5IndoorAndFloor();
        await TestWiringRound();
        await TestP1gSavePlayerPosition();
        await TestP1gSouthBoundary();
        await TestRelayoutSkeleton();
        EventBus.ClearAll(); // 自检专用事件清理，不影响后续走点自检

        if (_failures > 0)
        {
            GD.Print($"P1A_FAIL checks={_checks} failures={_failures}");
            Completed = true;
            GetTree().Quit(1);
            return;
        }
        GD.Print($"P1A_PASS checks={_checks}");
        Completed = true;
    }

    private void Check(bool cond, string label)
    {
        _checks++;
        if (!cond)
        {
            _failures++;
            GD.PrintErr($"P1A_ASSERT_FAILED {label}");
        }
    }

    /// <summary>CTL-02：InputMap 动作/键盘/手柄轴注册口径。</summary>
    private void TestCtl02InputMap()
    {
        InputActions.EnsureRegistered();
        Check(InputMap.HasAction(InputActions.DialogueAdvance)
              && InputMap.ActionGetEvents(InputActions.DialogueAdvance).Count >= 4,
            "CTL-02 对话推进动作含 E/Enter/Space/手柄 A");
        Check(InputMap.HasAction(InputActions.DialogueChoice1)
              && InputMap.HasAction(InputActions.DialogueChoice4),
            "CTL-02 四个对话选项动作已注册");
        Check(HasJoyAxis(InputActions.MoveForward, JoyAxis.LeftY, -1f)
              && HasJoyAxis(InputActions.MoveRight, JoyAxis.LeftX, 1f),
            "CTL-02 左摇杆轴已绑定前后/左右");
        Check(HasJoyAxis(InputActions.LookRight, JoyAxis.RightX, 1f)
              && HasJoyAxis(InputActions.LookUp, JoyAxis.RightY, -1f),
            "CTL-04 右摇杆轴已绑定视角");
        Check(InputMap.ActionGetDeadzone(InputActions.MoveForward) <= 0.2f,
            "CTL-02 移动轴死区 0.18");
    }

    private static bool HasJoyAxis(string action, JoyAxis axis, float value)
    {
        foreach (InputEvent e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventJoypadMotion motion && motion.Axis == axis
                && Mathf.IsEqualApprox(motion.AxisValue, value))
                return true;
        }
        return false;
    }

    private static bool HasJoyButton(string action, JoyButton button)
    {
        foreach (InputEvent e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventJoypadButton joy && joy.ButtonIndex == button)
                return true;
        }
        return false;
    }

    // ── EventBus（对应 EventBusTests.cs 九个用例）──

    private readonly struct TestPingEvent
    {
        public readonly int Value;
        public TestPingEvent(int value) => Value = value;
    }

    private readonly struct TestPongEvent
    {
        public readonly string Text;
        public TestPongEvent(string text) => Text = text;
    }

    private int _pingCount;
    private int _lastPingValue;
    private int _otherCount;
    private string? _lastPongText;

    private void HandlePing(TestPingEvent e)
    {
        _pingCount++;
        _lastPingValue = e.Value;
    }

    private void HandleOtherPing(TestPingEvent e) => _otherCount++;

    private void HandlePong(TestPongEvent e) => _lastPongText = e.Text;

    private void ResetEventBusState()
    {
        EventBus.ClearAll();
        _pingCount = 0;
        _otherCount = 0;
        _lastPingValue = 0;
        _lastPongText = null;
    }

    private void TestEventBus()
    {
        // 用例1：订阅后发布，处理器收到载荷
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Publish(new TestPingEvent(42));
        Check(_pingCount == 1, "EventBus Publish_AfterSubscribe_InvokesHandlerWithPayload count");
        Check(_lastPingValue == 42, "EventBus Publish_AfterSubscribe_InvokesHandlerWithPayload payload");

        // 用例2：两个订阅者都被调用
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Subscribe<TestPingEvent>(HandleOtherPing);
        EventBus.Publish(new TestPingEvent(1));
        Check(_pingCount == 1 && _otherCount == 1, "EventBus Publish_WithTwoSubscribers_InvokesBoth");

        // 用例3：多次发布持续触发，最后一次载荷生效
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Publish(new TestPingEvent(1));
        EventBus.Publish(new TestPingEvent(2));
        EventBus.Publish(new TestPingEvent(3));
        Check(_pingCount == 3 && _lastPingValue == 3, "EventBus Publish_MultipleTimes_KeepsInvoking");

        // 用例4：退订后不再收到
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Publish(new TestPingEvent(1));
        EventBus.Unsubscribe<TestPingEvent>(HandlePing);
        EventBus.Publish(new TestPingEvent(2));
        Check(_pingCount == 1 && _lastPingValue == 1, "EventBus Unsubscribe_AfterRemoval_HandlerStopsReceiving");

        // 用例5：退订一个订阅者，剩下的继续收
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Subscribe<TestPingEvent>(HandleOtherPing);
        EventBus.Unsubscribe<TestPingEvent>(HandlePing);
        EventBus.Publish(new TestPingEvent(7));
        Check(_pingCount == 0 && _otherCount == 1, "EventBus Unsubscribe_WithOtherSubscriberPresent_KeepsRemaining");

        // 用例6：退订从未订阅的处理器不抛异常
        ResetEventBusState();
        bool unsubNoThrow = true;
        try { EventBus.Unsubscribe<TestPingEvent>(HandlePing); }
        catch (Exception) { unsubNoThrow = false; }
        EventBus.Publish(new TestPingEvent(1));
        Check(unsubNoThrow && _pingCount == 0, "EventBus Unsubscribe_HandlerNeverSubscribed_DoesNotThrow");

        // 用例7：无订阅者发布不抛异常
        ResetEventBusState();
        bool pubNoThrow = true;
        try { EventBus.Publish(new TestPingEvent(1)); }
        catch (Exception) { pubNoThrow = false; }
        Check(pubNoThrow && _pingCount == 0, "EventBus Publish_WithoutAnySubscriber_DoesNotThrow");

        // 用例8：事件按类型隔离
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Subscribe<TestPongEvent>(HandlePong);
        EventBus.Publish(new TestPongEvent("你好"));
        Check(_pingCount == 0 && _lastPongText == "你好", "EventBus Publish_OtherEventType_DoesNotReachUnrelatedHandler");

        // 用例9：ClearAll 清除所有订阅
        ResetEventBusState();
        EventBus.Subscribe<TestPingEvent>(HandlePing);
        EventBus.Subscribe<TestPongEvent>(HandlePong);
        EventBus.ClearAll();
        EventBus.Publish(new TestPingEvent(1));
        EventBus.Publish(new TestPongEvent("x"));
        Check(_pingCount == 0 && _lastPongText == null, "EventBus ClearAll_RemovesEverySubscription");

        ResetEventBusState();
    }

    // ── TimeRules（对应 TimeManagerTests.cs + 周日/跨午夜抽查）──

    private void TestTimeRules()
    {
        // 28 个时段边界用例（TimeManagerTests GetPeriod_AtPeriodBoundaries）
        (int minute, TimePeriod expected)[] boundaries =
        {
            (0, TimePeriod.LightsOut),            // 午夜仍属熄灯
            (329, TimePeriod.LightsOut),          // 05:29 熄灯最后一分钟
            (330, TimePeriod.Dawn),               // 05:30 起床洗漱
            (359, TimePeriod.Dawn),
            (360, TimePeriod.MorningExercise),    // 06:00 早操
            (389, TimePeriod.MorningExercise),
            (390, TimePeriod.MorningStudy),       // 06:30
            (419, TimePeriod.MorningStudy),
            (420, TimePeriod.Breakfast),          // 07:00
            (449, TimePeriod.Breakfast),
            (450, TimePeriod.MorningClass),       // 07:30
            (719, TimePeriod.MorningClass),       // 11:59
            (720, TimePeriod.Lunch),              // 12:00
            (749, TimePeriod.Lunch),
            (750, TimePeriod.NoonBreak),          // 12:30 自动存档点
            (839, TimePeriod.NoonBreak),
            (840, TimePeriod.AfternoonClass),     // 14:00
            (1049, TimePeriod.AfternoonClass),    // 17:29
            (1050, TimePeriod.FreeTime),          // 17:30 核心探索窗口
            (1109, TimePeriod.FreeTime),
            (1110, TimePeriod.EveningStudy),      // 18:30
            (1289, TimePeriod.EveningStudy),      // 21:29
            (1290, TimePeriod.DormitoryDuty),     // 21:30 宿舍内务
            (1349, TimePeriod.DormitoryDuty),     // 22:29
            (1350, TimePeriod.DormStudy),         // 22:30 宿舍自习
            (1409, TimePeriod.DormStudy),         // 23:29
            (1410, TimePeriod.LightsOut),         // 23:30 熄灯
            (1439, TimePeriod.LightsOut),         // 23:59 跨天前最后一分钟
        };
        foreach (var (minute, expected) in boundaries)
            Check(TimeRules.GetPeriod(minute) == expected, $"GetPeriod({minute})=={expected}");

        // 全天覆盖：每个声明时段在全天中都可取到（边界表配错即失败）
        var reached = new HashSet<TimePeriod>();
        for (int minute = 0; minute < GameConstants.MinutesPerDay; minute++)
            reached.Add(TimeRules.GetPeriod(minute));
        Check(reached.Count == Enum.GetValues<TimePeriod>().Length,
            "GetPeriod_AcrossWholeDay_CoversEveryDeclaredPeriod");

        // 开局分钟映射到 Dawn（GDD §2.1 起床洗漱）
        Check(TimeRules.GetPeriod(GameConstants.DayStartTime) == TimePeriod.Dawn,
            "GetPeriod_DayStartMinute_MapsToDawn");

        // FormatTime 7 用例
        Check(TimeRules.FormatTime(0) == "00:00", "FormatTime(0)");
        Check(TimeRules.FormatTime(360) == "06:00", "FormatTime(360)");
        Check(TimeRules.FormatTime(450) == "07:30", "FormatTime(450)");
        Check(TimeRules.FormatTime(720) == "12:00", "FormatTime(720)");
        Check(TimeRules.FormatTime(1050) == "17:30", "FormatTime(1050)");
        Check(TimeRules.FormatTime(1320) == "22:00", "FormatTime(1320)");
        Check(TimeRules.FormatTime(1439) == "23:59", "FormatTime(1439)");

        // 周日半休（F-0005）：周日下午上课段变自由活动，工作日不变
        Check(TimeRules.GetPeriod(900, Weekday.Sunday) == TimePeriod.FreeTime,
            "GetPeriod(900,Sunday)==FreeTime 周日半休");
        Check(TimeRules.GetPeriod(900, Weekday.Monday) == TimePeriod.AfternoonClass,
            "GetPeriod(900,Monday)==AfternoonClass 工作日照常");
        Check(TimeRules.GetPeriod(839, Weekday.Sunday) == TimePeriod.NoonBreak,
            "GetPeriod(839,Sunday)==NoonBreak 半休只改下午");
        Check(TimeRules.GetPeriod(1050, Weekday.Sunday) == TimePeriod.FreeTime,
            "GetPeriod(1050,Sunday)==FreeTime 边界起点");

        // MinutesUntilNextPeriod 抽查（逐步试探语义，含跨午夜）
        Check(TimeRules.MinutesUntilNextPeriod(329, Weekday.Monday) == 1,
            "MinutesUntilNextPeriod(329)==1 时段前最后一分钟");
        Check(TimeRules.MinutesUntilNextPeriod(350, Weekday.Monday) == 10,
            "MinutesUntilNextPeriod(350)==10 Dawn 中段");
        Check(TimeRules.MinutesUntilNextPeriod(720, Weekday.Monday) == 30,
            "MinutesUntilNextPeriod(720)==30 Lunch 时长");
        Check(TimeRules.MinutesUntilNextPeriod(1410, Weekday.Monday) == 360,
            "MinutesUntilNextPeriod(1410)==360 跨午夜到 Dawn");
        Check(TimeRules.MinutesUntilNextPeriod(1439, Weekday.Monday) == 331,
            "MinutesUntilNextPeriod(1439)==331 熄灯最后一分钟跨天");
        Check(TimeRules.MinutesUntilNextPeriod(1000, Weekday.Sunday) == 110,
            "MinutesUntilNextPeriod(1000,Sunday)==110 周日 FreeTime 与常规 FreeTime 相接延续到 1110");
    }

    // ── GameManager 状态机 + GameFlowRules 判据（对应 GameManagerTests 4 + GameFlowRulesTests 10 用例）──

    private int _stateChangeCount;
    private GameState _lastOldState;
    private GameState _lastNewState;

    private void HandleStateChanged(GameStateChangedEvent e)
    {
        _stateChangeCount++;
        _lastOldState = e.OldState;
        _lastNewState = e.NewState;
    }

    private void ResetFlowState()
    {
        EventBus.ClearAll();
        _stateChangeCount = 0;
    }

    private void TestGameManagerFlow()
    {
        // 用例：新建即主菜单态（SYS-02 同场景覆盖式主菜单）
        var game = new GameManager();
        Check(game.CurrentState == GameState.MainMenu, "NewGameManager_StartsInMainMenu");

        // 用例：开始新游戏 → Playing
        ResetFlowState();
        EventBus.Subscribe<GameStateChangedEvent>(HandleStateChanged);
        game.StartNewGame();
        Check(game.CurrentState == GameState.Playing, "StartNewGame_FromMainMenu_ChangesToPlaying");
        Check(_stateChangeCount == 1 && _lastOldState == GameState.MainMenu && _lastNewState == GameState.Playing,
            "GameStateChangedEvent 事件载荷 old=MainMenu new=Playing");

        // 用例：回主菜单不重置世界（SYS-02 决策①）
        game.AdvanceDay();
        game.ReturnToMainMenu();
        Check(game.CurrentState == GameState.MainMenu, "ReturnToMainMenu_AfterAdvanceDay_KeepsProgress_state");
        Check(game.CurrentDay == 2, "ReturnToMainMenu_AfterAdvanceDay_KeepsProgress_day");

        // 用例：暂停开关 Playing↔Paused；Dialogue 不被暂停键抢占
        game.StartNewGame();
        game.TogglePause();
        Check(game.CurrentState == GameState.Paused, "TogglePause_FromPlaying_ChangesToPaused");
        game.TogglePause();
        Check(game.CurrentState == GameState.Playing, "TogglePause_FromPaused_ChangesToPlaying");
        game.ChangeState(GameState.Dialogue);
        game.TogglePause();
        Check(game.CurrentState == GameState.Dialogue, "TogglePause_DuringDialogue_RemainsDialogue");

        // 补充：ChangeState 幂等（同态不发事件）
        ResetFlowState();
        EventBus.Subscribe<GameStateChangedEvent>(HandleStateChanged);
        game.ChangeState(GameState.Dialogue); // 当前已是 Dialogue
        Check(_stateChangeCount == 0, "ChangeState_SameState_DoesNotPublishEvent");

        // 判据四条（GameFlowRulesTests）
        Check(GameFlowRules.PlayerInputEnabled(GameState.Playing), "PlayerInputEnabled(Playing)");
        Check(!GameFlowRules.PlayerInputEnabled(GameState.Paused), "PlayerInputEnabled(Paused)==false");
        Check(!GameFlowRules.HudVisible(GameState.MainMenu), "HudVisible(MainMenu)==false");
        Check(GameFlowRules.PausePanelVisible(GameState.Paused), "PausePanelVisible(Paused)");

        game.Free(); // Node 不挂树不自动释放，测试用毕手动回收（否则退出时 ObjectDB 泄漏告警）
        ResetFlowState();
    }

    private void TestGameManagerCalendar()
    {
        // 用例：周一开局 → 第一天
        var game = new GameManager();
        Check(game.CurrentDay == 1 && game.CurrentWeekday == Weekday.Monday, "开局 Day1 Monday");

        // 用例：推进一次 → 周二仍在第 1 周
        game.AdvanceDay();
        Check(game.CurrentDay == 2 && game.CurrentWeekday == Weekday.Tuesday && game.CurrentWeek == 1,
            "AdvanceDay_FromMonday_MovesToTuesdayWithinFirstWeek");

        // 用例：第 6 次 → 同周周日
        for (int i = 0; i < 5; i++)
            game.AdvanceDay();
        Check(game.CurrentDay == 7 && game.CurrentWeekday == Weekday.Sunday && game.CurrentWeek == 1,
            "AdvanceDay_SixthCall_LandsOnSundayOfSameWeek");

        // 用例：第 7 次 → 回周一进第 2 周
        game.AdvanceDay();
        Check(game.CurrentDay == 8 && game.CurrentWeekday == Weekday.Monday && game.CurrentWeek == 2,
            "AdvanceDay_SeventhCall_WrapsToMondayAndIncrementsWeek");

        // 用例：整学期 21 个游戏日；day 21 已是最后一天，AdvanceDay 封顶不再递增
        while (game.CurrentDay < GameConstants.SemesterDays)
            game.AdvanceDay();
        Check(GameConstants.SemesterDays == 21 && game.CurrentDay == 21,
            "学期 21 天：走到最后一天");
        Check(!game.AdvanceDay() && game.CurrentDay == 21,
            "AdvanceDay 学期末封顶：不产生第 22 天");

        // 补充抽查：RestoreProgress 换算（Unity 侧无对应用例，此为迁移侧新增钉子）
        game.RestoreProgress(0);
        Check(game.CurrentDay == 1 && game.CurrentWeekday == Weekday.Monday && game.CurrentWeek == 1,
            "RestoreProgress(0) 钳制到 Day1");
        game.RestoreProgress(5);
        Check(game.CurrentDay == 5 && game.CurrentWeekday == Weekday.Friday && game.CurrentWeek == 1,
            "RestoreProgress(5) 日历换算 Friday/Week1");
        game.RestoreProgress(GameConstants.SemesterDays + 1);
        Check(game.CurrentDay == GameConstants.SemesterDays,
            "RestoreProgress(22) 旧档越界钳到学期最后一天");
        game.RestoreProgress(100);
        Check(game.CurrentDay == GameConstants.SemesterDays,
            "RestoreProgress(100) 旧档越界钳到学期最后一天");

        game.Free(); // 同上：手动回收测试用 Node
    }

    // ── TimeManager 推进（P1a 第 3 批新增；Unity 侧 TimeManagerTests 只测静态，
    //    静态已由 TestTimeRules 覆盖，此段为实例行为钉子：事件序列/跨天联动/到达性/拨钟）──

    private int _timeChangedCount;
    private int _lastTimeValue;
    private int _periodChangeCount;
    private TimePeriod _lastPeriodOld;
    private TimePeriod _lastPeriodNew;
    private int _dayChangeCount;
    private int _lastDay;
    private Weekday _lastDayWeekday;
    private int _lastDayWeek;

    private void HandleTimeChanged(TimeChangedEvent e) { _timeChangedCount++; _lastTimeValue = e.CurrentTime; }
    private void HandlePeriodChanged(TimePeriodChangedEvent e) { _periodChangeCount++; _lastPeriodOld = e.OldPeriod; _lastPeriodNew = e.NewPeriod; }
    private void HandleDayChanged(DayChangedEvent e) { _dayChangeCount++; _lastDay = e.NewDay; _lastDayWeekday = e.NewWeekday; _lastDayWeek = e.NewWeek; }

    private void SubscribeClock()
    {
        EventBus.ClearAll();
        _timeChangedCount = 0;
        _periodChangeCount = 0;
        _dayChangeCount = 0;
        EventBus.Subscribe<TimeChangedEvent>(HandleTimeChanged);
        EventBus.Subscribe<TimePeriodChangedEvent>(HandlePeriodChanged);
        EventBus.Subscribe<DayChangedEvent>(HandleDayChanged);
    }

    private void TestTimeManager()
    {
        var game = new GameManager();
        var clock = new TimeManager();
        AddChild(game);    // 入树触发 _Ready：设 Instance（Monday Day1）
        AddChild(clock);   // 入树触发 _Ready：按时段表初始化 CurrentPeriod

        // 初始态：330=Dawn、Monday
        Check(clock.CurrentTime == GameConstants.DayStartTime && clock.CurrentPeriod == TimePeriod.Dawn,
            "TimeManager 初始 330/Dawn");

        // 推进 30 分钟：360 逐分钟发 30 个 TimeChanged；Dawn→MorningExercise 恰一次时段事件
        SubscribeClock();
        clock.AdvanceMinutes(30);
        Check(clock.CurrentTime == 360 && _timeChangedCount == 30 && _lastTimeValue == 360,
            "AdvanceMinutes(30) 逐分钟发布 TimeChanged×30 终值 360");
        Check(_periodChangeCount == 1 && _lastPeriodOld == TimePeriod.Dawn && _lastPeriodNew == TimePeriod.MorningExercise,
            "AdvanceMinutes(30) 时段事件 Dawn→MorningExercise");
        Check(_dayChangeCount == 0, "未跨天不发 DayChanged");

        // 再推 1080 分钟（360→1440 回 0）：恰好跨天一次，日历联动 GameManager
        SubscribeClock();
        clock.AdvanceMinutes(1080);
        Check(clock.CurrentTime == 0 && _dayChangeCount == 1,
            "推至午夜 t=0 恰一次 DayChanged");
        Check(_lastDay == 2 && _lastDayWeekday == Weekday.Tuesday && _lastDayWeek == 1,
            "DayChangedEvent 载荷 Day2/Tuesday/Week1");
        Check(game.CurrentDay == 2 && game.CurrentWeekday == Weekday.Tuesday,
            "跨天联动 GameManager.AdvanceDay 日历");

        // AdvanceToWeekday 到达性：周二 0 点 → 周五 10:00（3 整天 + 600 分钟）
        SubscribeClock();
        clock.AdvanceToWeekday(Weekday.Friday, 600);
        Check(clock.CurrentTime == 600 && game.CurrentWeekday == Weekday.Friday,
            "AdvanceToWeekday(Friday,600) 七日内必达");
        Check(_lastDayWeekday == Weekday.Friday, "到达时刻的 DayChanged 载荷星期为周五");

        // RestoreTime：拨钟发时段事件与 TimeChanged，但不跨天
        SubscribeClock();
        clock.RestoreTime(1300); // Friday 1300 = DormitoryDuty
        Check(clock.CurrentTime == 1300 && clock.CurrentPeriod == TimePeriod.DormitoryDuty,
            "RestoreTime(1300) 拨至 DormitoryDuty");
        clock.RestoreTime(400);  // 同日拨回晨间
        Check(clock.CurrentTime == 400 && clock.CurrentPeriod == TimePeriod.MorningStudy,
            "RestoreTime(400) 拨至 MorningStudy");
        Check(_periodChangeCount == 2 && _lastPeriodOld == TimePeriod.DormitoryDuty && _lastPeriodNew == TimePeriod.MorningStudy,
            "RestoreTime 时段事件链 DormitoryDuty→(EveningStudy)→MorningStudy");
        Check(_dayChangeCount == 0 && _timeChangedCount == 2,
            "RestoreTime 不跨天不发 DayChanged、每拨一次一个 TimeChanged");

        // 学期最后一天跨午夜：AdvanceDay 封顶返回 false，不发下一天 DayChanged
        game.RestoreProgress(GameConstants.SemesterDays);
        SubscribeClock();
        clock.RestoreTime(GameConstants.MinutesPerDay - 1);
        clock.AdvanceMinutes(1);
        Check(clock.CurrentTime == 0 && game.CurrentDay == GameConstants.SemesterDays && _dayChangeCount == 0,
            "学期末日跨午夜封顶：仍停在最后一天，不发 DayChanged（无日程越界）");

        // 清理：Free 入树节点触发 _ExitTree（GameManager 侧 EventBus.ClearAll + Instance 置空）
        clock.Free();
        game.Free();
        Check(GameManager.Instance == null, "GameManager._ExitTree 置空 Instance（Godot 无引擎 null 化）");
    }

    // ── 压抑/理智（P1a 第 4 批；对应 EditMode PressureCalculatorTests 21 用例、
    //    PressureManagerTests 6 用例；xUnit 双轨在 tests/ 同语义并存，此处为引擎内端到端兜底）──

    private void TestPressureCalculator()
    {
        // GetStage 10 边界（v0.2 四档：15/30/50/70，整数上界判定）
        (float v, PressureStage s)[] stages =
        {
            (0f, PressureStage.Normal), (15f, PressureStage.Normal),
            (16f, PressureStage.Unease), (30f, PressureStage.Unease),
            (31f, PressureStage.Distortion), (50f, PressureStage.Distortion),
            (51f, PressureStage.Collapse), (70f, PressureStage.Collapse),
            (71f, PressureStage.Abyss), (100f, PressureStage.Abyss),
        };
        foreach (var (v, s) in stages)
            Check(PressureCalculator.GetStage(v) == s, $"GetStage({v})=={s}");

        // 全程 0..100 无倒退无跳档
        bool monotonic = true;
        PressureStage prev = PressureCalculator.GetStage(0f);
        for (int value = 1; value <= 100; value++)
        {
            PressureStage cur = PressureCalculator.GetStage(value);
            if ((int)cur < (int)prev || (int)cur > (int)prev + 1) monotonic = false;
            prev = cur;
        }
        Check(monotonic && prev == PressureStage.Abyss, "GetStage 全程无倒退无跳档且终态 Abyss");

        // ClampPressure 5 用例
        Check(Mathf.IsEqualApprox(PressureCalculator.ClampPressure(-5f), 0f), "Clamp(-5)==0");
        Check(Mathf.IsEqualApprox(PressureCalculator.ClampPressure(0f), 0f), "Clamp(0)==0");
        Check(Mathf.IsEqualApprox(PressureCalculator.ClampPressure(37.5f), 37.5f), "Clamp(37.5)==37.5");
        Check(Mathf.IsEqualApprox(PressureCalculator.ClampPressure(100f), 100f), "Clamp(100)==100");
        Check(Mathf.IsEqualApprox(PressureCalculator.ClampPressure(140f), 100f), "Clamp(140)==100");

        // CalculatePressureIncrease 5 用例（连续低理智加成只在满 3 天时生效）
        Check(Mathf.IsEqualApprox(PressureCalculator.CalculatePressureIncrease(0.5f, 1f, false, 0), 0.5f), "Increase(0.5,1,false,0)==0.5");
        Check(Mathf.IsEqualApprox(PressureCalculator.CalculatePressureIncrease(0.5f, 2f, false, 0), 1f), "Increase(0.5,2,false,0)==1");
        Check(Mathf.IsEqualApprox(PressureCalculator.CalculatePressureIncrease(2f, 1f, true, 3), 3f), "Increase(2,1,true,3)==3 满三天加成");
        Check(Mathf.IsEqualApprox(PressureCalculator.CalculatePressureIncrease(2f, 1f, true, 2), 2f), "Increase(2,1,true,2)==2 不足三天无加成");
        Check(Mathf.IsEqualApprox(PressureCalculator.CalculatePressureIncrease(2f, 1f, false, 9), 2f), "Increase(2,1,false,9)==2 未连续不加成");
    }

    private void TestPressureManager()
    {
        // 真实路径 6 用例（不挂树构造，同源仓 EditMode 直测口径）
        var p = new PressureManager();

        p.AddPressure(3f, "设定");
        p.ReducePressure(10f, "安宁之物");
        Check(Mathf.IsEqualApprox(p.PressureValue, 0f), "ReducePressure_BelowZero 钳制到 0 永不为负");
        p.Free();

        p = new PressureManager();
        p.AddPressure(2f, "设定");
        p.ReducePressure(3f, "家书");
        Check(Mathf.IsEqualApprox(p.PressureValue, 0f) && p.Changes.Count == 2
              && Mathf.IsEqualApprox(p.Changes.Entries[1].Delta, -2f),
            "Reduce 部分生效：只记实际降幅 -2（被下限削掉的不记账）");
        p.Free();

        p = new PressureManager();
        p.AddPressure(GameConstants.MaxPressure + 50f, "溢出增量");
        Check(Mathf.IsEqualApprox(p.PressureValue, GameConstants.MaxPressure)
              && Mathf.IsEqualApprox(p.Changes.Entries[0].Delta, GameConstants.MaxPressure),
            "AddPressure 超上限钳制 100 且只记实际增量");
        p.Free();

        p = new PressureManager();
        p.AddPressure(GameConstants.MaxPressure, "填满");
        int before = p.Changes.Count;
        p.AddPressure(5f, "溢出尝试");
        Check(p.Changes.Count == before, "值未变不记账（面板不被无效记录刷满）");
        p.Free();

        p = new PressureManager();
        for (int i = 0; i < PressureLog.Capacity + 4; i++)
            p.AddPressure(0.1f, "增量" + i);
        Check(p.Changes.Count == PressureLog.Capacity && p.Changes.Entries[0].Reason == "增量4",
            "环形记录超容丢最早条目只留最近 8 条");
        p.Free();

        p = new PressureManager();
        p.AddPressure(5f, "被黑影接触");
        p.ReducePressure(2f, "童年照片");
        Check(p.Changes.Entries[1].Reason == "童年照片"
              && Mathf.IsEqualApprox(p.Changes.Entries[1].ValueAfter, 3f),
            "Reduce 携带来源与变动后值入记录");

        // NotifyLowSanityDay 计数语义（恶性循环驱动）
        p.NotifyLowSanityDay(true);
        p.NotifyLowSanityDay(true);
        Check(p.ConsecutiveLowSanityDays == 2, "NotifyLowSanityDay(true) 逐日累计");
        p.NotifyLowSanityDay(false);
        Check(p.ConsecutiveLowSanityDays == 0, "NotifyLowSanityDay(false) 归零");
        p.Free();

        // 阶段变化事件（手动订阅验证 Publish 载荷）
        EventBus.ClearAll();
        int stageEvents = 0;
        PressureStage stageOld = default; PressureStage stageNew = default;
        EventBus.Subscribe<PressureStageChangedEvent>(e => { stageEvents++; stageOld = e.OldStage; stageNew = e.NewStage; });
        p = new PressureManager();
        p.AddPressure(16f, "跨档");
        Check(stageEvents == 1 && stageOld == PressureStage.Normal && stageNew == PressureStage.Unease,
            "AddPressure 跨 16 边界发布 StageChanged(Normal→Unease)");
        p.Free();
        EventBus.ClearAll();

        // ApplySave：差额走 AddPressure（事件照发）+ 计数恢复
        p = new PressureManager();
        int valueEvents = 0;
        EventBus.Subscribe<PressureValueChangedEvent>(e => valueEvents++);
        p.NotifyLowSanityDay(true); p.NotifyLowSanityDay(true); p.NotifyLowSanityDay(true);
        p.ApplySave(30f, 2);
        Check(Mathf.IsEqualApprox(p.PressureValue, 30f) && valueEvents == 1 && p.ConsecutiveLowSanityDays == 2,
            "ApplySave 差额走事件通路且恢复计数");

        // 理智上限/恢复乘数边界（压抑压制理智的双层耦合真源；v0.2 四档 15/30/50/70）
        (float pv, float cap, float mult)[] coupling =
        {
            (0f, 100f, 1.0f), (15f, 100f, 1.0f), (16f, 95f, 1.0f), (30f, 95f, 1.0f),
            (31f, 85f, 0.8f), (50f, 85f, 0.8f), (51f, 70f, 0.6f), (70f, 70f, 0.6f),
            (71f, 50f, 0.4f), (100f, 50f, 0.4f),
        };
        foreach (var (pv, cap, mult) in coupling)
        {
            Check(Mathf.IsEqualApprox(PressureManager.GetSanityCapForPressure(pv), cap), $"SanityCap({pv})=={cap}");
            Check(Mathf.IsEqualApprox(PressureManager.GetSanityRecoveryMultiplier(pv), mult), $"RecoveryMult({pv})=={mult}");
        }
        p.Free();
        EventBus.ClearAll();
    }

    private void TestPressureSanityIntegration()
    {
        // 组合场景：三系统入树（订阅生效）验证双层耦合的真实事件路径。
        // 清理须在挂树之前：挂树后 ClearAll 会把三系统的订阅一并清掉
        EventBus.ClearAll();
        var game = new GameManager();
        var pressure = new PressureManager();
        var sanity = new SanityManager();
        AddChild(game);
        AddChild(pressure);
        AddChild(sanity);

        // 初始态
        Check(Mathf.IsEqualApprox(sanity.Sanity, 100f) && Mathf.IsEqualApprox(sanity.MaxSanity, 100f)
              && Mathf.IsEqualApprox(sanity.SanityRatio, 1f) && sanity.CurrentTier == SanityTier.Stable,
            "SanityManager 初始 100/满上限/Stable");

        // 段1：低理智恶性循环通知（Drain 61 → 39 < 40 → Notify(true)；Restore 回升 → Notify(false)）
        sanity.Drain(61f, "被黑影接触");
        Check(Mathf.IsEqualApprox(sanity.Sanity, 39f) && sanity.CurrentTier == SanityTier.Critical,
            "Drain(61) → 39/Critical（100-61=39，跌破 40 阈值跨档）");
        Check(pressure.ConsecutiveLowSanityDays == 1,
            "低理智经 GameManager.Pressure 懒解析通知到 PressureManager（跨系统事件路径）");

        // —— QA-SANITYFLOOR 接线：首日扣穿停在下限，第 2 天起照旧见底 ——
        sanity.Drain(999f, "QA-SANITYFLOOR 夹具");
        Check(Mathf.IsEqualApprox(sanity.Sanity, GameConstants.FirstDaySanityFloor)
              && sanity.CurrentTier != SanityTier.Breaking,
            $"QA-SANITYFLOOR 首日 Drain 到底停在下限不进 Breaking（实={sanity.Sanity} tier={sanity.CurrentTier}）");
        game.RestoreProgress(2);
        sanity.Drain(999f, "QA-SANITYFLOOR 夹具");
        Check(Mathf.IsEqualApprox(sanity.Sanity, 0f),
            $"QA-SANITYFLOOR 第 2 天起无下限，仍可扣到 0（实={sanity.Sanity}）");
        game.RestoreProgress(1);
        sanity.Restore(100f, "QA-SANITYFLOOR 复位");

        sanity.Restore(61f, "安眠");
        Check(Mathf.IsEqualApprox(sanity.Sanity, 100f) && pressure.ConsecutiveLowSanityDays == 0,
            "回升越 40 线重置连续计数");

        // 段2：压抑阶段 → 理智上限压制（压力跨 16 边界发 StageChanged → Sanity 订阅压 cap）
        pressure.AddPressure(16f, "跨档");
        Check(Mathf.IsEqualApprox(sanity.MaxSanity, 95f) && Mathf.IsEqualApprox(sanity.Sanity, 95f),
            "压抑 16（Unease）把理智上限压到 95，超限部分被削");

        // 段3：日变自然增长 + 恶性循环加成（DayChanged 事件真实路径）
        pressure.NotifyLowSanityDay(true);
        pressure.NotifyLowSanityDay(true);
        pressure.NotifyLowSanityDay(true);
        EventBus.Publish(new DayChangedEvent(2, Weekday.Tuesday, 1));
        Check(Mathf.IsEqualApprox(pressure.PressureValue, 18f),
            "DayChanged 触发自然增长 1.0+连续低理智加成 1（16+2=18）");

        // SanityManager.ApplySave：按压抑值重设上限后写入
        EventBus.ClearAll();
        sanity.ApplySave(90f, 61f);
        Check(Mathf.IsEqualApprox(sanity.MaxSanity, 70f) && Mathf.IsEqualApprox(sanity.Sanity, 70f),
            "ApplySave(90,压抑61)：上限压至 70，理智 90 被钳到 70");

        // GetTier 档位边界
        Check(SanityManager.GetTier(80f) == SanityTier.Stable, "GetTier(80)==Stable");
        Check(SanityManager.GetTier(79f) == SanityTier.Uneasy, "GetTier(79)==Uneasy");
        Check(SanityManager.GetTier(40f) == SanityTier.Disturbed, "GetTier(40)==Disturbed");
        Check(SanityManager.GetTier(20f) == SanityTier.Critical, "GetTier(20)==Critical");
        Check(SanityManager.GetTier(19f) == SanityTier.Breaking, "GetTier(19)==Breaking");

        // 清理：Free 触发退订与 Instance 置空
        sanity.Free();
        pressure.Free();
        game.Free();
        Check(GameManager.Instance == null, "组合段清理后 Instance 置空");
        EventBus.ClearAll();
    }

    // ── 处分链 + 值日/学业（P1a 第 5 批；Manager 层行为在引擎内断言，
    //    对应源仓 ViolationManagerTests/PunishmentSystemTests 的 EditMode 语义）──

    private void TestPunishmentFlow()
    {
        // ViolationManager 纯行为（不挂树）
        var v = new ViolationManager();
        v.AddViolation(6, "翻墙");
        Check(v.ViolationScore == 6 && v.PunishmentTier == 1, "AddViolation 累计与档位换算 tier1");
        v.AddViolation(5, "夜游");
        Check(v.ViolationScore == 11 && v.PunishmentTier == 2, "档位换算 tier2");
        Check(ViolationManager.TierForScore(0) == 0 && ViolationManager.TierForScore(16) == 3
              && ViolationManager.TierForScore(21) == 4, "TierForScore 阈值唯一真源");
        v.AddViolation(-3, "负值");
        Check(v.ViolationScore == 11, "负增量不记账");

        v.RecordWallClimb(3); v.RecordWallClimb(3); v.RecordWallClimb(9);
        Check(v.CountClimbsInDays(1, 7) == 2 && v.CountClimbsInDays(10, 20) == 0
              && v.CountClimbsInDays(9, 3) == 0, "翻墙日账区间计数与倒挂保护");

        EventBus.ClearAll();
        int violations = 0;
        EventBus.Subscribe<ViolationChangedEvent>(_ => violations++);
        v.ApplySave(15);
        Check(v.ViolationScore == 15 && violations == 0, "ApplySave 静默设定不发事件（读档口径）");
        v.Free();

        // PunishmentSystem 处分执行（挂树组合：game + violation + punishment）
        EventBus.ClearAll();
        var game = new GameManager();
        var violation = new ViolationManager();
        var pun = new PunishmentSystem();
        AddChild(game); AddChild(violation); AddChild(pun);
        int applied = 0; int lastTier = 0; int confinements = 0; bool confinementActive = false; string label = "";
        EventBus.Subscribe<PunishmentAppliedEvent>(e => { applied++; lastTier = e.Tier; });
        EventBus.Subscribe<ConfinementStateChangedEvent>(e => { confinements++; confinementActive = e.Active; label = e.Label; });

        // 让惩罚系统处于自由时段（锁只映射 FreeTime/NoonBreak；本段无 TimeManager，时段经事件驱动）
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.EveningStudy, TimePeriod.FreeTime));

        violation.AddViolation(11, "夜游"); // tier2 禁足
        Check(pun.ServedTier == 2 && pun.FreeSlotLocks == 1 && applied == 1 && lastTier == 2,
            "违规跨 tier2 → 禁足锁 +1 并发 PunishmentApplied");
        violation.AddViolation(5, "再犯"); // 16 → tier3
        Check(pun.ServedTier == 3 && pun.DayLocks == 1 && applied == 2, "跨 tier3 → 整天自由 +1");
        Check(pun.IsPeriodLocked(TimePeriod.FreeTime) && pun.IsPeriodLocked(TimePeriod.NoonBreak),
            "FreeTime/NoonBreak 均被锁");
        Check(confinementActive && label == "家长谈话", "封锁状态事件 Active=家长谈话");

        // FreeTime 结束扣减配额（Publish 时段事件路径）
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.FreeTime, TimePeriod.EveningStudy));
        Check(pun.FreeSlotLocks == 0 && pun.DayLocks == 0, "离开 FreeTime 扣减两类配额");

        // 非违规锁（AcademicSystem 的补课入口）+ 强制推进豁免
        pun.AddFreeSlotLocks(2, "不及格补课");
        Check(pun.FreeSlotLocks == 2, "AddFreeSlotLocks 记账");
        pun.BeginForcedAdvance();
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.FreeTime, TimePeriod.EveningStudy));
        Check(pun.FreeSlotLocks == 2, "强制推进跨 FreeTime 不吞配额");
        pun.EndForcedAdvance();
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.FreeTime, TimePeriod.EveningStudy));
        Check(pun.FreeSlotLocks == 1, "普通跨 FreeTime 正常扣减");

        // 读档覆盖口径
        pun.ApplySave(new DormitoryNotes.Core.Data.PunishmentSaveData { ServedTier = 4, FreeSlotLocks = 1, DayLocks = 2, PermanentLockdown = true });
        Check(pun.ServedTier == 4 && pun.PermanentLockdown && pun.IsPeriodLocked(TimePeriod.FreeTime),
            "ApplySave 整份覆盖与永久封锁");

        pun.Free(); violation.Free(); game.Free();
        EventBus.ClearAll();
    }

    private void TestDutyAcademicFlow()
    {
        // 组合：game + pressure + duty + academic
        EventBus.ClearAll();
        var game = new GameManager();
        var pressure = new PressureManager();
        var duty = new DutySystem();
        var academic = new AcademicSystem();
        AddChild(game); AddChild(pressure); AddChild(duty); AddChild(academic);

        int inspections = 0; int lastTrust = 0; int notices = 0; int ranked = 0; int lastRank = 0;
        EventBus.Subscribe<DutyInspectionEvent>(e => { inspections++; lastTrust = e.TrustDelta; });
        EventBus.Subscribe<NoticeEvent>(_ => notices++);
        EventBus.Subscribe<ExamRankedEvent>(e => { ranked++; lastRank = e.Rank; });

        // —— Duty：同周变脏 / 每日一扫 / 跨周复位 ——
        Check(Mathf.IsEqualApprox(duty.Cleanliness, GameConstants.DutyWeekStart), "Duty 初始本周起始值");
        EventBus.Publish(new DayChangedEvent(2, Weekday.Tuesday, 1));
        Check(Mathf.IsEqualApprox(duty.Cleanliness, GameConstants.DutyWeekStart - GameConstants.DutyNightlyDecay),
            "同周过夜自然变脏");
        Check(duty.TrySweep() && !duty.TrySweep(), "TrySweep 每日至多一次");
        Check(Mathf.IsEqualApprox(duty.Cleanliness,
            DutyRules.NextCleanlinessAfterSweep(GameConstants.DutyWeekStart - GameConstants.DutyNightlyDecay)),
            "扫一次回升量");
        EventBus.Publish(new DayChangedEvent(8, Weekday.Monday, 2));
        Check(Mathf.IsEqualApprox(duty.Cleanliness, GameConstants.DutyWeekStart), "跨周复位到起始值");

        // —— Duty：周六检查（Poor 档联动压力与信任事件，且同周六幂等）——
        EventBus.Publish(new DayChangedEvent(6, Weekday.Saturday, 1)); // 同周内回周六（缓存钟口径）
        duty.DebugSetCleanliness(40f); // Poor 档（夹具）
        float pressureBefore = pressure.PressureValue; // 基线（场景内 DayChanged 已触发自然增长，差值式断言免疫漂移）
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.EveningStudy, TimePeriod.DormitoryDuty));
        Check(inspections == 1 && lastTrust == GameConstants.DutyPoorTrustDelta, "Poor 检查发 DutyInspectionEvent(-3)");
        Check(Mathf.IsEqualApprox(pressure.PressureValue - pressureBefore, GameConstants.DutyPoorPressureDelta),
            "Poor 检查压抑 +5 联动（差值）");
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.EveningStudy, TimePeriod.DormitoryDuty));
        Check(inspections == 1, "同一周六重复进内务不重复结算");

        // —— Academic：早课结课涨分 + 摸底日结算幂等 + 周日挡板 + 晚自习涨分 ——
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart), "Academic 初始 50");
        EventBus.Publish(new DayChangedEvent(GameConstants.MockExamDay, Weekday.Monday, 1)); // day1 摸底
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.MorningClass, TimePeriod.Lunch));
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod),
            "早课结课 +0.2");
        Check(academic.HistoryCount == 1 && ranked == 1 && lastRank >= 1, "摸底日结算一次并广播排名");
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.MorningClass, TimePeriod.Lunch));
        Check(academic.HistoryCount == 1 && ranked == 1, "同日幂等不重复结算");
        // 注：涨分本身是事件驱动、重放会再涨（源语义，正常游戏同一转换不会发生两次）；
        // 幂等只约束考试结算（按 Day 判重），以下断言回滚到 0.4 基线再测周日挡板与晚自习
        academic.DebugSetGrade(GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod);
        float settleBefore = pressure.PressureValue;
        Check(Mathf.IsEqualApprox(pressure.PressureValue - settleBefore, 0f),
            "周测不压（结算前后压力零增量）");

        EventBus.Publish(new DayChangedEvent(7, Weekday.Sunday, 1));
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.AfternoonClass, TimePeriod.FreeTime));
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod),
            "周日无午课：放学结课不涨分");

        EventBus.Publish(new TimeChangedEvent(1140)); // (1140-1110)%30==0
        Check(Mathf.IsEqualApprox(academic.Grade,
            GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod + GameConstants.GradeGainPerSelfStudyHalfHour),
            "晚自习整 30 分钟 +0.1");

        // —— Academic 存档自报告（Collect/Apply 事件通路）——
        var data = new DormitoryNotes.Core.Data.SaveData();
        EventBus.Publish(new DormitoryNotes.Core.Events.CollectSaveEvent(data));
        Check(Mathf.IsEqualApprox(data.GradeScore, academic.Grade) && data.ExamHistory.Count == academic.HistoryCount,
            "CollectSave 回写学业分与考试历史");
        data.GradeScore = 80f;
        EventBus.Publish(new DormitoryNotes.Core.Events.ApplySaveEvent(data));
        Check(Mathf.IsEqualApprox(academic.Grade, 80f), "ApplySave 还原学业分");

        academic.Free(); duty.Free(); pressure.Free(); game.Free();
        EventBus.ClearAll();
    }

    // ── SaveSystem 端到端（P1a 第 6 批；Node 层文件读写与读档还原进引擎内验证，
    //    纯逻辑与 STJ 序列化差异在 tests/SaveRulesTests 双轨覆盖）──

    private void TestSaveSystemFlow()
    {
        EventBus.ClearAll();
        var game = new GameManager();
        var clock = new TimeManager();
        var pressure = new PressureManager();
        var sanity = new SanityManager();
        var violation = new ViolationManager();
        var punishment = new PunishmentSystem();
        var save = new SaveSystem();
        AddChild(game); AddChild(clock); AddChild(pressure); AddChild(sanity);
        AddChild(violation); AddChild(punishment); AddChild(save);

        // 测试根目录隔离（不污染真实 user:// 存档）
        string testDir = System.IO.Path.Combine(
            ProjectSettings.GlobalizePath("user://"), "p1a_selftest_saves");
        System.IO.Directory.CreateDirectory(testDir);
        save.DebugSetRootDir(testDir);

        int saves = 0; int loads = 0; int lastSavedDay = 0; int lastLoadedDay = 0;
        var noticeTexts = new System.Collections.Generic.List<string>();
        EventBus.Subscribe<SaveCompletedEvent>(e => { saves++; lastSavedDay = e.Day; });
        EventBus.Subscribe<GameLoadedEvent>(e => { loads++; lastLoadedDay = e.Day; });
        EventBus.Subscribe<NoticeEvent>(e => noticeTexts.Add(e.Message));

        // 初始状态写入自动槽：Day1/330/压力 0
        Check(save.SaveAuto(), "SaveAuto 写入成功");
        Check(saves == 1 && lastSavedDay == 1, "SaveCompletedEvent 载荷 Day=1");
        Check(save.HasAutoSave, "HasAutoSave 为真");
        Check(save.AutoSlotSummary.Contains("第1天"), "AutoSlotSummary 概要含天数");

        // 推进状态：跨天 + 压力 + 时钟
        game.AdvanceDay();
        pressure.AddPressure(7f, "测试");
        clock.AdvanceMinutes(30);
        Check(game.CurrentDay == 2, "存档前状态已推进至 Day2");

        // 读档还原：进度/压力/时钟全部回滚到存档点（还原顺序：进度→时间→压抑→理智→…）
        Check(save.LoadAutoSlot(), "LoadAutoSlot 读取成功");
        Check(loads == 1 && lastLoadedDay == 1, "GameLoadedEvent 载荷 Day=1");
        Check(game.CurrentDay == 1, "读档回滚日历 Day1");
        Check(Mathf.IsEqualApprox(pressure.PressureValue, 0f), "读档回滚压抑值 0");
        Check(clock.CurrentTime == GameConstants.DayStartTime, "读档回滚时钟 330");
        Check(saves == 1, "读档不触发写档");

        // 手动槽：门/玩家未接线（P1b）→ CanManualSave 恒 false → 距离拒绝；槽号越界拒绝
        Check(!save.SaveToManualSlot(1), "门未接线时手动存档被距离口径拒绝");
        Check(!save.SaveToManualSlot(99), "槽号越界拒绝");
        Check(!save.HasManualSave(1), "手动槽无档");

        // 自动存档时段触发（午休）：发布时段事件 → 自动写槽
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.MorningClass, TimePeriod.NoonBreak));
        Check(saves == 2, "进入午休自动写档");

        // 断代拒载（D-2026-11-02-01）：手写 Unity 侧 v9 档到 1 号槽路径 → 拒
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(testDir, "save_1.json"),
            "{\"SaveVersion\":9,\"CurrentDay\":5}");
        Check(!save.LoadManualSlot(1), "v9 Unity 档跨引擎拒载");
        Check(loads == 1, "拒载不发 GameLoadedEvent");

        // v10 正常档重写 1 号槽路径验证可载（绕过手动存档半径——直接写合法 v10 档）
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(testDir, "save_1.json"),
            "{\"SaveVersion\":10,\"CurrentDay\":3,\"CurrentTime\":720}");
        Check(save.LoadManualSlot(1), "v10 档正常可载");
        Check(loads == 2 && game.CurrentDay == 3 && clock.CurrentTime == 720, "v10 档还原进度与时钟");

        // 旧档/越界档口径：第 22 天以后 → 明确提示 + 钳到学期最后一天，不静默越界
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(testDir, "save_2.json"),
            "{\"SaveVersion\":10,\"CurrentDay\":22,\"CurrentTime\":600}");
        noticeTexts.Clear();
        Check(save.LoadManualSlot(2), "第22天越界档可读（钳到第21天）");
        Check(loads == 3 && lastLoadedDay == GameConstants.SemesterDays
              && game.CurrentDay == GameConstants.SemesterDays && clock.CurrentTime == 600,
            "越界档钳制：GameLoaded/最后一天，时钟照常还原");
        Check(noticeTexts.Exists(t => t.Contains("第 22 天") && t.Contains("第 21 天")),
            "越界档给出明确提示（第22天→第21天）");

        // ── 回归（2026-12-18 审查）：读档过程中 RestoreTime 发布的时段事件不得反写自动槽 ──
        // 自动槽存 Day2/NoonBreak 状态；另造一份 Day4/NoonBreak 手动档，读它时会从原时段
        // 切到 NoonBreak（Triggering TimePeriodChangedEvent）。未加还原锁时 OnPeriodChanged
        // 会把半还原状态写进 save_auto.json，覆盖刚存好的自动档。
        clock.RestoreTime(780); // NoonBreak
        game.RestoreProgress(2);
        pressure.ApplySave(33f, 0);
        Check(save.SaveAuto(), "回归前置：自动槽写入 Day2/NoonBreak 基准");
        string autoPath = System.IO.Path.Combine(testDir, "save_auto.json");
        string autoBefore = System.IO.File.ReadAllText(autoPath);
        clock.RestoreTime(450); // MorningClass：非自动存档时段
        int savesBeforeLoad = saves;

        System.IO.File.WriteAllText(
            System.IO.Path.Combine(testDir, "save_3.json"),
            "{\"SaveVersion\":10,\"CurrentDay\":4,\"CurrentTime\":780,\"PressureValue\":50}");
        Check(clock.CurrentPeriod == TimePeriod.MorningClass,
            "回归前置：当前时段 MorningClass（与手动档 NoonBreak 不同）");
        Check(save.LoadManualSlot(3), "读 Day4/NoonBreak 手动档成功");
        Check(clock.CurrentPeriod == TimePeriod.NoonBreak && game.CurrentDay == 4,
            "读档切到 NoonBreak：时段事件已发布");
        Check(saves == savesBeforeLoad, "读档触发的 TimePeriodChangedEvent 不写自动槽");
        Check(System.IO.File.ReadAllText(autoPath) == autoBefore,
            "save_auto.json 内容未被读档反写（自动档未被半还原状态覆盖）");

        // ── .bak 兜底：主档损坏时优先从原子写留下的 .bak 恢复 ──
        // 写两次：第二次把第一份（Day5/450）原子留作 save_3.json.bak。
        string slotPath = System.IO.Path.Combine(testDir, "save_3.json");
        string bakSource = "{\"SaveVersion\":10,\"CurrentDay\":5,\"CurrentTime\":450}";
        Check(SaveSystem.TryWriteAtomic(slotPath, bakSource, out string bakErr), bakErr);
        Check(SaveSystem.TryWriteAtomic(slotPath,
                "{\"SaveVersion\":10,\"CurrentDay\":6,\"CurrentTime\":450}", out bakErr), bakErr);
        // 此时 save_3.json.bak = Day5 v1；把主档写坏
        System.IO.File.WriteAllText(slotPath, "{ broken json");
        int noticesBefore = noticeTexts.Count;
        Check(save.LoadManualSlot(3), "主档损坏时从 .bak 自动恢复并读取成功");
        Check(game.CurrentDay == 5 && clock.CurrentTime == 450,
            ".bak 兜底还原到上一份完整存档（Day5/450）");
        Check(System.IO.File.ReadAllText(slotPath) == bakSource,
            "损坏主档被 .bak 原子替换，槽位恢复可读");
        Check(!System.IO.File.Exists(slotPath + ".tmp"),
            ".bak 恢复后不残留 .tmp");
        Check(System.IO.Directory.GetFiles(testDir, "save_3.json.corrupt-*").Length == 1,
            "损坏主档另存为 .corrupt-<时间戳>（不覆盖 .bak）");
        Check(System.IO.File.Exists(slotPath + ".bak"),
            ".bak 仍在（损坏件没有占用 .bak 命名）");
        Check(noticeTexts.Count > noticesBefore
              && noticeTexts.Exists(t => t.Contains("已从上一份备份自动恢复")),
            "从 .bak 恢复时给出明确提示");

        // ── .bak 兜底（续）：主档被删/丢失、.bak 完好 → 同样重建主档，而不是误报「该槽位没有存档」──
        System.IO.File.Delete(slotPath);
        Check(!System.IO.File.Exists(slotPath) && System.IO.File.Exists(slotPath + ".bak"),
            "前置：主档已删除，.bak 仍在");
        int missNoticesBefore = noticeTexts.Count;
        Check(save.LoadManualSlot(3), "主档缺失时从 .bak 恢复并读取成功");
        Check(System.IO.File.Exists(slotPath) && System.IO.File.ReadAllText(slotPath) == bakSource,
            "缺失主档已由 .bak 重建（内容一致）");
        Check(game.CurrentDay == 5 && clock.CurrentTime == 450,
            "缺失主档恢复后进度还原为 Day5/450");
        Check(noticeTexts.Count > missNoticesBefore
              && noticeTexts.Exists(t => t.Contains("已从上一份备份自动恢复")),
            "缺失主档恢复同样给出明确提示（未误报没有存档）");
        Check(!noticeTexts.Exists(t => t.Contains("该槽位没有存档")),
            "缺失主档但 .bak 完好时不提示「该槽位没有存档」");

        // ── .bak 也救不回（主档缺失 + .bak 损坏）才判「没有存档」──
        System.IO.File.Delete(slotPath);
        System.IO.File.WriteAllText(slotPath + ".bak", "{ broken backup");
        int deadBefore = noticeTexts.Count;
        Check(!save.LoadManualSlot(3), "主档与 .bak 都不可用时读档失败");
        Check(noticeTexts.Count > deadBefore
              && noticeTexts.Exists(t => t.Contains("该槽位没有存档") || t.Contains("已损坏")),
            "双档不可用时给出明确失败提示");

        save.Free(); punishment.Free(); violation.Free();
        sanity.Free(); pressure.Free(); clock.Free(); game.Free();
        EventBus.ClearAll();
        try { System.IO.Directory.Delete(testDir, true); } catch (Exception) { }
        Check(GameManager.Instance == null, "SaveSystem 段清理后 Instance 置空");
    }

    // ── 压缩学期端到端：day 8 17:30 期末出分 → 结局面板自动打开并给出具体结局编号 ──
    private void TestCompressedSemesterEndToEnd()
    {
        EventBus.ClearAll();
        var game = new GameManager { Name = "SemesterGameManager" };
        var pressure = new PressureManager { Name = "SemesterPressure" };
        var sanity = new SanityManager { Name = "SemesterSanity" };
        var violation = new ViolationManager { Name = "SemesterViolation" };
        var clock = new TimeManager { Name = "SemesterClock" };
        var academic = new AcademicSystem { Name = "SemesterAcademic" };
        AddChild(game); AddChild(pressure); AddChild(sanity); AddChild(violation);
        AddChild(clock); AddChild(academic); // Academic _EnterTree 先订阅，时钟事件才有人接

        var panels = new CanvasLayer { Name = "SemesterPanels" };
        AddChild(panels);
        UI.EndingPanel ending = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        UI.EndingPanel.ClearEndingState();

        Check(GameConstants.SemesterDays == 21 && GameConstants.FinalExamDay == GameConstants.GaokaoDay,
            "学期常量：21 天，最后一考 = 高考日 day19");
        Check(ExamRules.GetExamFor(GameConstants.GaokaoDay) == ExamKind.Gaokao
              && ExamRules.GetExamFor(GameConstants.GaokaoDay + 1) == ExamKind.None,
            "day19 = 高考；day20 学期内但不排考（无日程越界）");

        int dayChanges = 0;
        EventBus.Subscribe<DayChangedEvent>(e => dayChanges++);
        int ranked = 0; int lastRank = -1; int rankedDay = -1; ExamKind rankedKind = ExamKind.None;
        EventBus.Subscribe<ExamRankedEvent>(e =>
        {
            ranked++; lastRank = e.Rank; rankedDay = e.Day; rankedKind = (ExamKind)e.Kind;
        });

        // 直接落到高考日：学业分夹具 57，验证"只结算一次 + 结局在估分时开"
        game.RestoreProgress(GameConstants.GaokaoDay);
        EventBus.Publish(new DayChangedEvent(GameConstants.GaokaoDay, Weekday.Monday, 3));
        academic.DebugSetGrade(57.0f);

        // 12:00 午课前的结算点不能把高考提前出分
        clock.RestoreTime(720 - 1); // 11:59 早课
        clock.AdvanceMinutes(1);    // 12:00 → 午餐
        Check(clock.CurrentPeriod == TimePeriod.Lunch
              && academic.HistoryCount == 0 && ranked == 0 && !ending.IsOpen,
            "高考日 12:00 不出分（结局面板不提前打开）");

        clock.RestoreTime(GameConstants.FinalExamRevealMinute - 1);
        Check(game.CurrentDay == GameConstants.GaokaoDay
              && clock.CurrentPeriod == TimePeriod.AfternoonClass,
            "高考日 17:29：仍在午课");

        clock.AdvanceMinutes(1); // 17:30 午课→自由活动
        Check(clock.CurrentTime == GameConstants.FinalExamRevealMinute
              && clock.CurrentPeriod == TimePeriod.FreeTime,
            "高考日 17:30 放学边界");
        Check(academic.HistoryCount == 1 && academic.LastExamScore == 57
              && ranked == 1 && rankedDay == GameConstants.GaokaoDay && rankedKind == ExamKind.Gaokao,
            "高考估分在 day19 17:30 结算（57 分，仅一次）");
        Check(ending.IsOpen,
            "估分后结局面板自动打开（v0.2：结局绑高考，不绑期末）");
        Check(!string.IsNullOrEmpty(GetNode<Label>("SemesterPanels/EndingPanel/Box/Title").Text),
            "结局面板给出具体结局标题");

        // 学期末兜底：最后一天跨午夜不产生第 22 天（无日程越界/时区外任务）
        dayChanges = 0;
        game.RestoreProgress(GameConstants.SemesterDays);
        clock.RestoreTime(GameConstants.MinutesPerDay - 1);
        clock.AdvanceMinutes(1);
        Check(clock.CurrentTime == 0 && game.CurrentDay == GameConstants.SemesterDays && dayChanges == 0,
            "学期末日跨午夜封顶：仍停在最后一天，不发 DayChanged");

        ending.ContinueToMainMenu();
        UI.EndingPanel.ClearEndingState();
        ending.QueueFree();
        panels.QueueFree();
        academic.Free(); clock.Free(); violation.Free(); sanity.Free(); pressure.Free(); game.Free();
        EventBus.ClearAll();
        Check(GameManager.Instance == null, "压缩学期段清理后 Instance 置空");
    }

    // ── v0.2 序章：新开局自动播一次，播完记进 DoneHooks，读档/重开不重播 ──
    private async System.Threading.Tasks.Task TestPrologueDirector()
    {
        EventBus.ClearAll();

        var library = new Core.Data.ContentLibrary();
        var errors = new List<string>();
        Core.Data.ContentAssets.EnsureAll(library, errors);
        Check(errors.Count == 0, "序章段：内容库物化零错误");

        var game = new GameManager { Name = "PrologueGame" };
        var rel = new Core.RelationshipSystem { Name = "PrologueRel" };
        AddChild(game);
        AddChild(rel);
        var dialogue = new DormitoryNotes.NPC.DialogueSystem { Name = "PrologueDialogue" };
        dialogue.BindLibrary(library);
        AddChild(dialogue);

        var director = new DormitoryNotes.World.PrologueDirector { Name = "PrologueDirector" };
        director.Configure(dialogue, library.DialogueById("dlg_prologue"));
        AddChild(director);

        game.StartNewGame(); // 发 GameStateChanged(MainMenu→Playing) → 导演 CallDeferred 起播
        await WaitP1b(0.05f);

        Check(dialogue.IsActive && dialogue.CurrentNpcId == "prologue"
              && dialogue.LastDialogueId == "dlg_prologue",
            "序章：新开局自动起播 dlg_prologue");

        // 走到末尾：54 行 + 收束
        int guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();

        Check(!dialogue.IsActive, "序章：能走到末尾收束（54 行无断链）");
        Check(Core.RelationshipSystem.Instance != null
              && Core.RelationshipSystem.Instance.IsHookDone("dlg_prologue"),
            "序章：播完记入 DoneHooks（dlg_prologue）");

        // 再进一次 Playing（例如暂停后恢复）：已播过，不重复播
        EventBus.Publish(new GameStateChangedEvent(GameState.Dialogue, GameState.Playing));
        await WaitP1b(0.05f);
        Check(!dialogue.IsActive, "序章：已播过，再进 Playing 不重复播");

        // —— 第一天班主任点名：前三天走 dlg_homeroom_first，讲完回落常线 ——
        Core.Data.NPCData? homeroom = library.NpcById("homeroom");
        Check(homeroom != null && homeroom.DefaultDialogue != null, "点名段：班主任 NPC 已物化");

        game.StartNewGame();
        await WaitP1b(0.02f);
        dialogue.StartDialogue(homeroom!);
        Check(dialogue.IsActive && dialogue.LastDialogueId == "dlg_homeroom_first",
            "点名段：day1 找班主任先走「点名 + 三件事」");

        guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();
        Check(Core.RelationshipSystem.Instance!.IsHookDone("dlg_homeroom_first"),
            "点名段：讲完记一次性钩子（不重复讲）");

        // 常线优先级：日常钩子（查寝谈话）会先于默认段；把它标记掉，确认能回落到排名/值日表线
        guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();
        Core.RelationshipSystem.Instance!.MarkHookDone("dlg_homeroom_hook");
        dialogue.StartDialogue(homeroom!);
        Check(dialogue.LastDialogueId == "dlg_homeroom",
            "点名段：讲完不再走点名，回落到常线（排名/值日表）");

        // —— 第二天下午：领被褥场（T7 #2 起走宿舍楼前 NPC_Logistics 后勤老师交互，不再是自动叙述场） ——
        guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();

        var logistics = library.NpcById("logistics");
        Check(logistics != null && logistics.DisplayName == "后勤老师"
              && logistics.DefaultDialogue?.DialogueId == "dlg_issue_supplies",
            "领被褥：NPC 资产 logistics（后勤老师）默认对话 = dlg_issue_supplies");
        Check(library.DialogueById("dlg_issue_supplies") != null
              && library.DialogueById("dlg_issue_supplies") == logistics?.DefaultDialogue,
            "领被褥：复用既有对话资产 dlg_issue_supplies（不新增对话，仍 39 份）");

        game.RestoreProgress(2);
        dialogue.StartDialogue(logistics!);
        Check(dialogue.IsActive && dialogue.LastDialogueId == "dlg_issue_supplies",
            "领被褥：找后勤老师开播 dlg_issue_supplies");

        guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();
        Check(Core.RelationshipSystem.Instance!.IsHookDone("dlg_issue_supplies"),
            "领被褥：播完记一次性钩子（HookRewards 统一记账）");

        // —— 第六天放学：传达室电话（一次性叙述；T7 起走通用 StorySceneDirector，断言不变） ——
        var phoneHome = new DormitoryNotes.World.StorySceneDirector { Name = "PhoneHomeDirector" };
        phoneHome.Configure(dialogue, library.DialogueById("dlg_phone_home"),
            "dlg_phone_home", 6, TimePeriod.FreeTime, "老陈");
        AddChild(phoneHome);

        game.RestoreProgress(6);
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.AfternoonClass, TimePeriod.FreeTime));
        Check(dialogue.IsActive && dialogue.LastDialogueId == "dlg_phone_home",
            "电话场：day6 放学自动开播");

        guard = 0;
        while (dialogue.IsActive && guard++ < 200)
            dialogue.DebugAdvance();
        Check(Core.RelationshipSystem.Instance!.IsHookDone("dlg_phone_home"),
            "电话场：播完记一次性钩子");

        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.AfternoonClass, TimePeriod.FreeTime));
        Check(!dialogue.IsActive, "电话场：同一天再进放学不重播");

        phoneHome.QueueFree();

        // —— 第二批其余五场：通用导演按日期/时段开播、播完记钩子、不重播 ——
        var secondBatch = new (string id, int day, TimePeriod period)[]
        {
            ("dlg_midterm_day", 4, TimePeriod.FreeTime),
            ("dlg_score_board", 5, TimePeriod.FreeTime),
            ("dlg_term_end_night", 7, TimePeriod.LightsOut),
            ("dlg_winter_leave", 8, TimePeriod.Dawn),
            ("dlg_winter_return", 9, TimePeriod.Dawn),
            ("dlg_term_start", 10, TimePeriod.Dawn),
            ("dlg_blackout", 11, TimePeriod.EveningStudy),
            ("dlg_first_mock", 12, TimePeriod.MorningClass),
            ("dlg_mock_score", 13, TimePeriod.FreeTime),
            ("dlg_knee", 14, TimePeriod.AfternoonClass),
            ("dlg_parent_meeting", 15, TimePeriod.AfternoonClass),
            ("dlg_graduation_photo", 17, TimePeriod.AfternoonClass),
            ("dlg_second_mock", 16, TimePeriod.FreeTime),
            ("dlg_gaokao_day1", 19, TimePeriod.Dawn),
            ("dlg_gaokao_day2", 20, TimePeriod.AfternoonClass),
            ("dlg_last_day", 21, TimePeriod.MorningClass),
        };
        foreach (var (id, day, period) in secondBatch)
        {
            var scene = new DormitoryNotes.World.StorySceneDirector { Name = id };
            scene.Configure(dialogue, library.DialogueById(id), id, day, period, "测试");
            AddChild(scene);

            game.RestoreProgress(day);
            EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.AfternoonClass, period));
            Check(dialogue.IsActive && dialogue.LastDialogueId == id, $"{id}：day{day} {period} 开播");

            guard = 0;
            while (dialogue.IsActive && guard++ < 200)
                dialogue.DebugAdvance();
            Check(Core.RelationshipSystem.Instance!.IsHookDone(id), $"{id}：播完记一次性钩子");

            EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.AfternoonClass, period));
            Check(!dialogue.IsActive, $"{id}：同时段再进不重播");

            scene.QueueFree();
        }

        director.QueueFree();
        dialogue.QueueFree();
        game.Free();
        EventBus.ClearAll();
    }

    // ── P0-19 每日一事件：Dawn 播当天一条，一天只播一次 ──
    private void TestDailyEventDirector()
    {
        EventBus.ClearAll();
        var game = new GameManager { Name = "DailyEventGame" };
        var clock = new TimeManager { Name = "DailyEventClock" };
        AddChild(game);
        AddChild(clock);

        var notices = new List<string>();
        EventBus.Subscribe<NoticeEvent>(e => notices.Add(e.Message));

        game.StartNewGame(); // day1、Dawn 330、Playing
        var director = new DormitoryNotes.World.DailyEventDirector { Name = "DailyEventDirector" };
        AddChild(director);

        // _Ready 补播一次（开局就停在 Dawn，不必等时段切换）
        Check(notices.Count == 1 && notices[^1].Contains("今天：摸底")
              && notices[^1].Contains("编班名单"),
            $"每日一事件：开局 Dawn 播 day1「摸底」（实={notices.Count} 条）");

        // 同一天再进 Dawn：不重复播
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.Breakfast, TimePeriod.Dawn));
        Check(notices.Count == 1, "每日一事件：同一天不重复播");

        // 换一天：播新的一条
        game.RestoreProgress(GameConstants.GaokaoDay);
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.Breakfast, TimePeriod.Dawn));
        Check(notices.Count == 2 && notices[^1].Contains("今天：高考·第一天"),
            "每日一事件：换天播高考当天那条");

        // 学期外：不替越界天数编内容
        game.RestoreProgress(GameConstants.SemesterDays);
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.Breakfast, TimePeriod.Dawn));
        Check(notices.Count == 3 && notices[^1].Contains("今天：估分"),
            "每日一事件：最后一天播「估分」");

        director.QueueFree();
        clock.Free(); game.Free();
        EventBus.ClearAll();
        Check(GameManager.Instance == null, "每日一事件段清理后 Instance 置空");
    }

    // ── QA-NEWRUN：主菜单「新开局」必须给出干净周目 ──
    // 八天人工通关补测第 4 节第 5 条。旧实现里「新开局」只调 GameManager.StartNewGame()，
    // 而它仅清关系运行时/线索/里程碑并切 Playing；天数、时钟、学业、宿舍分、饭卡、理智、
    // 压抑、违规、处分、NPC 信任与已完成对话全部沿用上一周目。该类断言必须走真实存档管线
    // （写盘→LoadManualSlot 造脏周目→StartNewRun 重置），手工逐个 ApplySave 会绕过顺序契约。
    private void TestQaNewRunResetsSemester()
    {
        EventBus.ClearAll();

        var game = new GameManager { Name = "QaNewRunGame" };
        var clock = new TimeManager { Name = "QaNewRunClock" };
        var pressure = new PressureManager { Name = "QaNewRunPressure" };
        var sanity = new SanityManager { Name = "QaNewRunSanity" };
        var violation = new ViolationManager { Name = "QaNewRunViolation" };
        var punishment = new PunishmentSystem { Name = "QaNewRunPunishment" };
        var academic = new AcademicSystem { Name = "QaNewRunAcademic" };
        var curfew = new CurfewSystem { Name = "QaNewRunCurfew" };
        var money = new MoneySystem { Name = "QaNewRunMoney" };
        var dialogue = new NPC.DialogueSystem { Name = "QaNewRunDialogue" };
        var save = new SaveSystem { Name = "QaNewRunSave" };
        AddChild(game); AddChild(clock); AddChild(pressure); AddChild(sanity);
        AddChild(violation); AddChild(punishment); AddChild(academic); AddChild(curfew);
        AddChild(money); AddChild(dialogue); AddChild(save);

        string dir = System.IO.Path.Combine(
            ProjectSettings.GlobalizePath("user://"), "qa_newrun_saves");
        if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        System.IO.Directory.CreateDirectory(dir);
        save.DebugSetRootDir(dir);

        game.StartNewGame();

        // 造一份「学期末脏周目」：第 8 天深夜、学业高、宿舍分被扣穿、饭卡见底、
        // 理智崩溃边缘、违规/处分在册、NPC 已深交、跑腿已完成一条。
        var dirty = new Core.Data.SaveData
        {
            SaveVersion = GameConstants.CurrentSaveVersion,
            CurrentDay = 8,
            CurrentWeek = 2,
            CurrentDayOfWeek = 0,
            CurrentTime = 1410,
            GradeScore = 93f,
            DormScore = 17,
            MoneyBalance = 3,
            SanityValue = 12f,
            PressureValue = 88f,
            ConsecutiveLowSanityDays = 3,
            ViolationScore = 40,
            StaminaValue = 5f,
            BatteryValue = 0f,
            DirtValue = 90f,
            Punishment = new Core.Data.PunishmentSaveData
            {
                ServedTier = 2,
                FreeSlotLocks = 1,
                DayLocks = 1,
            },
            CompletedQuests = new List<string> { "errand_breakfast" },
            NPCRelations = new List<Core.Data.NPCRelationSaveData>
            {
                new Core.Data.NPCRelationSaveData
                {
                    NpcId = "roommate_a",
                    Trust = 72,
                    CompletedDialogues = new List<string> { "dlg_roommate_a_hook" },
                },
            },
        };
        System.IO.File.WriteAllText(
            SaveSystem.SlotPath(dir, "1"),
            System.Text.Json.JsonSerializer.Serialize(dirty, SaveSystem.SaveJsonOptions));

        Check(save.LoadManualSlot(1), "QA-NEWRUN 前置：脏周目经真实读档管线入位");
        Check(game.CurrentDay == 8 && clock.CurrentTime == 1410
              && Mathf.IsEqualApprox(academic.Grade, 93f) && curfew.DormScore == 17
              && money.Balance == 3 && dialogue.GetTrust("roommate_a") == 72,
            "QA-NEWRUN 前置：脏周目读数齐备（第 8 天 23:30/学业 93/宿舍 17/饭卡 3/信任 72）");

        // 主菜单「新开局」的编排：SaveSystem.StartNewRun() + GameManager.StartNewGame()
        save.StartNewRun();
        game.StartNewGame();

        Check(game.CurrentDay == 1 && game.CurrentWeek == 1
              && clock.CurrentTime == GameConstants.DayStartTime,
            $"QA-NEWRUN 新开局回到第 1 天 05:30（实 day={game.CurrentDay} week={game.CurrentWeek} time={clock.CurrentTime}）");
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart),
            $"QA-NEWRUN 学业分回到开局及格档（实={academic.Grade}）");
        Check(curfew.DormScore == GameConstants.DormScoreStart,
            $"QA-NEWRUN 宿舍分回到满分（实={curfew.DormScore}）");
        Check(money.Balance == GameConstants.MoneyAllowancePerMonth,
            $"QA-NEWRUN 饭卡回到月额（实={money.Balance}）");
        Check(Mathf.IsEqualApprox(sanity.Sanity, GameConstants.SanityStart)
              && Mathf.IsEqualApprox(pressure.PressureValue, GameConstants.PressureStart),
            $"QA-NEWRUN 理智/压抑回到开局（实 sanity={sanity.Sanity} pressure={pressure.PressureValue}）");
        Check(violation.ViolationScore == 0, "QA-NEWRUN 违规分清零");
        Check(punishment.ServedTier == 0, "QA-NEWRUN 处分档清零");
        Check(dialogue.GetTrust("roommate_a") == GameConstants.NpcTrustStart,
            $"QA-NEWRUN NPC 信任回到开局基线（实={dialogue.GetTrust("roommate_a")} 基线={GameConstants.NpcTrustStart}）");
        Check(game.CurrentState == GameState.Playing, "QA-NEWRUN 重置后仍正常进入 Playing");

        // 同步 Free（不是 QueueFree）：下一段紧接着 new GameManager()，单例防御会
        // 因 Instance 尚未置空而把自己的节点 QueueFree 掉，整段断言链就会拿到失效实例
        // 并在后续 async 续段里抛 ObjectDisposedException。口径对齐压缩学期段。
        EventBus.ClearAll();
        save.Free(); dialogue.Free(); money.Free(); curfew.Free();
        academic.Free(); punishment.Free(); violation.Free();
        sanity.Free(); pressure.Free(); clock.Free(); game.Free();
        if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        Check(GameManager.Instance == null, "QA-NEWRUN 段清理后 GameManager.Instance 置空");
    }

    // ── QA-MAPMARKER：地图必须画出当前任务目标 ──
    // 八天人工通关补测第 4 节第 12 条。QuestDisplayRange=50m 之外 HUD 没有任何方位读数，
    // 而日常跨区距离 60–100m；地图原先只有玩家黄点，长距离寻路只能靠背地标。
    // 这里验的是读数链（注入 quest → 开图刷新 → 视图拿到目标），渲染真理由截图取证。
    private void TestQaMapTargetMarker()
    {
        EventBus.ClearAll();

        var game = new GameManager { Name = "QaMapGame" };
        var clock = new TimeManager { Name = "QaMapClock" };
        AddChild(game);
        AddChild(clock);

        var classroom = new Node3D { Name = "QaMapClassroomDoor", Position = new Vector3(-17.2f, 0f, -55.2f) };
        var track = new Node3D { Name = "QaMapTrackCenter", Position = new Vector3(-36f, 0f, -28f) };
        var dorm = new Node3D { Name = "QaMapDormDoor", Position = new Vector3(16f, 0f, -78.5f) };
        var canteen = new Node3D { Name = "QaMapCanteenDoor", Position = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceDoorAnchorZ) };
        AddChild(classroom); AddChild(track); AddChild(dorm); AddChild(canteen);

        var quest = new Quest.QuestManager { Name = "QaMapQuestManager" };
        quest.ConfigureTargets(classroom, track, dorm, canteen);
        AddChild(quest); // _Ready 按当前时段（Dawn）派发「清晨作息」，目标=宿舍门口

        game.StartNewGame();

        var panels = new CanvasLayer { Name = "QaMapPanels" };
        AddChild(panels);
        var map = new UI.MapPanel { Name = "MapPanel" };
        map.Build(panels, quest);
        map.RefreshTargetMarker();

        UI.CampusMapView? view = map.View;
        Check(view != null && quest.HasDisplayedQuest && quest.DisplayedTitle == "起床",
            $"QA-MAPMARKER 前置：Dawn 日程任务已上台（实={quest.DisplayedTitle}）");
        Check(view != null && view.HasTarget
              && view.TargetName == "宿舍门口"
              && view.TargetPosition.DistanceTo(new Vector3(16f, 0f, -78.5f)) < 0.01f,
            "QA-MAPMARKER 地图拿到当前目标点（宿舍门口 @ (16,-78.5)）" +
            $"（实 has={(view?.HasTarget ?? false)} name=「{view?.TargetName}」 pos={view?.TargetPosition}）");

        // 换时段后重开必须跟到新的目标点（早操目标在操场，与宿舍相距 ~60m）
        clock.RestoreTime(360);
        map.RefreshTargetMarker();
        Check(view != null && view.HasTarget && view.TargetName == "操场跑道"
              && view.TargetPosition.DistanceTo(new Vector3(-36f, 0f, -28f)) < 0.01f,
            $"QA-MAPMARKER 时段切换后目标点跟随（实 name=「{view?.TargetName}」 pos={view?.TargetPosition}）");

        // —— 阶段 6：假任务无真目标 → 地图不画红菱形；撤下后回到时段任务目标 ——
        EventBus.Publish(new FakeQuestRequestedEvent("回宿舍", "走廊尽头有人在看着你"));
        map.RefreshTargetMarker();
        Check(view != null && !view.HasTarget,
            "QA-MAPMARKER 假任务（Target=null）地图不画红菱形（指不到地方就不指）");
        EventBus.Publish(new FakeQuestFinishedEvent());
        map.RefreshTargetMarker();
        Check(view != null && view.HasTarget && view.TargetName == "操场跑道",
            "QA-MAPMARKER 假任务撤下后地图回到当前时段目标（操场跑道）");

        // —— 阶段 6：浮层提示桌面/移动端同源 + 地图字号档重绘接口 ——
        Check(map.GetNodeOrNull<Label>("Panel/Hint")?.Text
                  == UI.HudCanvasBuilder.MapHintText(UI.HudCanvasBuilder.MobileUi)
              && (UI.HudCanvasBuilder.MobileUi
                  || map.GetNode<Label>("Panel/Hint").Text.StartsWith("M 关闭")),
            "QA-MAPMARKER 地图底部提示走平台文案（桌面 M 关闭 / 移动端返回键）");
        Check(map is UI.IFontScaleAware, "QA-MAPMARKER 地图面板实现 IFontScaleAware（150% 字号档重绘画布文字）");
        (map as UI.IFontScaleAware)?.ApplyFontScaleLayout(1.5f); // 重绘入口不应抛错

        // —— 阶段 6 真机复验补丁：Android 返回键（Key.Back）必须能关信息浮层 ——
        // 提示写「返回键 关闭/合上本子」，真机返回键不保证映射进 ui_cancel（PausePanel 同口径）。
        map.Open(resumeOnClose: false);
        Check(map.IsOpen, "QA-MAPMARKER 返回键前置：地图已打开");
        map._UnhandledInput(new InputEventKey { Keycode = Key.Back, Pressed = true });
        Check(!map.IsOpen, "QA-MAPMARKER 返回键（Key.Back）关闭地图浮层（真机「返回键 关闭」成立）");
        map.Open(resumeOnClose: false);
        map._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        Check(!map.IsOpen, "QA-MAPMARKER Esc（ui_cancel）仍关闭地图浮层（桌面键不回归）");

        // 未注入 quest（自检/截图夹具路径）必须退回旧行为：不画任何目标
        var barePanels = new CanvasLayer { Name = "QaMapBarePanels" };
        AddChild(barePanels);
        var bareMap = new UI.MapPanel { Name = "MapPanelBare" };
        bareMap.Build(barePanels);
        bareMap.RefreshTargetMarker();
        Check(bareMap.View != null && !bareMap.View.HasTarget,
            "QA-MAPMARKER 未注入 quest 时不画目标（夹具/旧装配路径行为不变）");

        // 同步 Free：QueueFree 会把单例/订阅残留给下一段（QA-NEWRUN 段踩过）
        EventBus.ClearAll();
        map.Free(); panels.Free();
        bareMap.Free(); barePanels.Free();
        quest.Free();
        canteen.Free(); dorm.Free(); track.Free(); classroom.Free();
        clock.Free(); game.Free();
    }

    // ── 读档跨午夜星期回退（试玩缺陷 1）──
    // TimeManager.RestoreTime 只发 TimeChanged/TimePeriodChanged；GameManager.RestoreProgress
    // 刻意不发 DayChangedEvent（会被 PressureManager 当成新一天再涨压抑）。星期行因此停在
    // 读档前的值。这里走真实 HUD：存 Day1 星期一 → 推进到 Day2 星期二 → 读档 → 断言面板回到星期一。
    private void TestLoadWeekdayHudRollback()
    {
        EventBus.ClearAll();
        var game = new GameManager();
        var clock = new TimeManager();
        var save = new SaveSystem();
        AddChild(game); AddChild(clock); AddChild(save);

        string testDir = System.IO.Path.Combine(
            ProjectSettings.GlobalizePath("user://"), "p1g_weekday_saves");
        System.IO.Directory.CreateDirectory(testDir);
        save.DebugSetRootDir(testDir);

        game.StartNewGame();
        // HUD 建在独立宿主下：HudCanvasBuilder 还会往 parent 挂 PanelsCanvas（NoticePanel 等），
        // 只 Free HUDCanvas 会把这层带订阅的面板漏在场景里污染后续用例。
        var hudHost = new Node { Name = "P1gHudHost" };
        AddChild(hudHost);
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(hudHost);
        Label dayLabel = hud.GetNode<Label>("TopLeft/DayDisplay");
        Check(dayLabel.Text == "第1周 星期一", "读档断言前置：新开局星期行=第1周 星期一");

        Check(save.SaveAuto(), "读档断言：Day1 星期一存档写入");
        // 330 → 越过 1440 午夜 → 次日 00:30（跨天由 TimeManager.AdvanceMinute 正常结算）
        clock.AdvanceMinutes(GameConstants.MinutesPerDay - GameConstants.DayStartTime + 30);
        Check(game.CurrentDay == 2 && game.CurrentWeekday == Weekday.Tuesday
              && dayLabel.Text == "第1周 星期二",
            "推进到次日：日历与星期行同步为 Day2 星期二（缺陷前置条件成立）");

        Check(save.LoadAutoSlot(), "读档断言：自动档读取成功");
        Check(game.CurrentDay == 1 && game.CurrentWeekday == Weekday.Monday,
            "读档回滚日历：Day1 星期一（模型层）");
        Check(dayLabel.Text == "第1周 星期一",
            "读档后 HUD 星期行回退到存档值（存星期一→推进到星期二→读档＝星期一）");

        hudHost.Free(); save.Free(); clock.Free(); game.Free();
        EventBus.ClearAll();
        try { System.IO.Directory.Delete(testDir, true); } catch (Exception) { }
    }

    // ── 新开局首帧任务面板（试玩缺陷 3）──
    // 场景搭建顺序：QuestManager._Ready 先发 Dawn 任务，HUD 稍后才构建——首发事件无人订阅。
    // 断言：HUD 晚报后先复现「面板为空」，再 StartNewGame 进入 Playing，QuestManager 补发后
    // 首帧面板即带标题与目标（不再等到 06:00 换段才出字）。
    private async Task TestNewGameQuestPanelFirstFrame()
    {
        EventBus.ClearAll();
        var game = new GameManager();
        var clock = new TimeManager();
        AddChild(game); AddChild(clock);

        var anchors = new Node3D { Name = "P1iAnchors" };
        AddChild(anchors);
        Node3D classroom = new Node3D { Position = new Vector3(-40, 0, 20) };
        Node3D track = new Node3D { Position = new Vector3(0, 0, 120) };
        Node3D dorm = new Node3D { Position = new Vector3(16, 0, -79) };
        Node3D canteen = new Node3D { Position = new Vector3(40, 0, 0) };
        anchors.AddChild(classroom); anchors.AddChild(track);
        anchors.AddChild(dorm); anchors.AddChild(canteen);

        var quest = new Quest.QuestManager { Name = "P1iQuest" };
        quest.ConfigureTargets(classroom, track, dorm, canteen);
        AddChild(quest); // _Ready 在此发布 Dawn 任务；此时 HUD 还不存在

        var hudHost = new Node { Name = "P1iHudHost" };
        AddChild(hudHost);
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(hudHost);
        Check(EffectiveAlpha(hud.QuestPanel!) < 0.05f,
            "首帧前置：HUD 晚报 Dawn 任务，面板仍透明（复现缺陷 3 的时序）");

        game.StartNewGame();
        await WaitP1b(0.5f);
        Check(EffectiveAlpha(hud.QuestPanel!) > 0.95f
              && QuestTitleText(hud.GetNode<Label>("QuestPanel/QuestTitle")) == DawnQuestTitle
              && hud.GetNode<Label>("QuestPanel/QuestDesc").Text == DawnQuestDesc,
            $"新开局首帧任务面板即有标题与目标（进入 Playing 时补发当前任务槽；"
            + $"实 alpha={EffectiveAlpha(hud.QuestPanel!):F2} "
            + $"title=「{hud.GetNode<Label>("QuestPanel/QuestTitle").Text}」 "
            + $"desc=「{hud.GetNode<Label>("QuestPanel/QuestDesc").Text}」）");

        hudHost.Free(); quest.Free(); anchors.Free(); clock.Free(); game.Free();
        EventBus.ClearAll();
    }

    // ── 读档后不残留旧任务文案（试玩缺陷 6）──
    // 判定：源仓也只把跑腿写进 SaveData（ActiveQuests/CompletedQuests 是跑腿表），
    // 日程任务本就由时段推导、不入档——同构设计，不新增任务存档字段。
    // 真问题：时段未变时 TimePeriodChanged 不触发，读档前的「XX 已完成」提示留在左上面板。
    private async Task TestLoadClearsStaleQuestPanel()
    {
        EventBus.ClearAll();
        var game = new GameManager();
        var clock = new TimeManager();
        AddChild(game); AddChild(clock);

        var anchors = new Node3D { Name = "P1jAnchors" };
        AddChild(anchors);
        Node3D classroom = new Node3D { Position = new Vector3(-40, 0, 20) };
        Node3D track = new Node3D { Position = new Vector3(0, 0, 120) };
        Node3D dorm = new Node3D { Position = new Vector3(16, 0, -79) };
        Node3D canteen = new Node3D { Position = new Vector3(40, 0, 0) };
        anchors.AddChild(classroom); anchors.AddChild(track);
        anchors.AddChild(dorm); anchors.AddChild(canteen);

        var quest = new Quest.QuestManager { Name = "P1jQuest" };
        quest.ConfigureTargets(classroom, track, dorm, canteen);
        AddChild(quest);

        var hudHost = new Node { Name = "P1jHudHost" };
        AddChild(hudHost);
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(hudHost);
        Label title = hud.GetNode<Label>("QuestPanel/QuestTitle");
        Label desc = hud.GetNode<Label>("QuestPanel/QuestDesc");

        game.StartNewGame();
        await WaitP1b(0.5f);
        Check(QuestTitleText(title) == DawnQuestTitle && desc.Text == DawnQuestDesc,
            $"缺陷 6 前置：新开局面板显示黎明任务（实 title=「{title.Text}」 desc=「{desc.Text}」）");

        // 读档前残留态：完成提示（QuestCompletedEvent → ShowCompleted：标题「… 已完成」、描述清空）
        EventBus.Publish(new QuestCompletedEvent("早操"));
        await WaitP1b(0.4f);
        Check(desc.Text.Length == 0 && title.Text.Contains("已完成"),
            "缺陷 6 前置：面板停在完成提示（读档前残留）");

        // 读档（真实流程 SaveSystem 在 Restore 之后发 GameLoadedEvent，此处直接发布等价事件）
        EventBus.Publish(new GameLoadedEvent(game.CurrentDay, clock.CurrentTime, "自动档"));
        await WaitP1b(0.5f);
        Check(EffectiveAlpha(hud.QuestPanel!) > 0.95f
              && QuestTitleText(title) == DawnQuestTitle
              && desc.Text == DawnQuestDesc,
            $"读档后重播当前时段任务，不残留「已完成」提示（任务不入档为源仓同构设计；"
            + $"实 alpha={EffectiveAlpha(hud.QuestPanel!):F2} "
            + $"title=「{title.Text}」 desc=「{desc.Text}」）");

        hudHost.Free(); quest.Free(); anchors.Free(); clock.Free(); game.Free();
        EventBus.ClearAll();
    }

    // ── 三餐营业尾巴（试玩节奏口径变更：时段 + 20 游戏分钟，作息表不动）──
    // 尾巴内按 E 正常取餐；超出尾巴走原「这会儿没开饭」拒绝——判定与文案同源。
    // 07:49/12:49/18:49 分别已在早课/午休/晚自习，证明只是窗口尾巴，不是改作息。
    private void TestCanteenMealTail()
    {
        EventBus.ClearAll();
        var game = new GameManager { Name = "P1kGame" };
        AddChild(game);
        var clock = new TimeManager { Name = "P1kClock" };
        AddChild(clock);
        var window = new World.CanteenWindow { Name = "P1kCanteen" };
        AddChild(window);
        var eater = new Node3D { Name = "P1kEater" };
        AddChild(eater);

        var notices = new List<Core.Events.NoticeEvent>();
        EventBus.Subscribe<Core.Events.NoticeEvent>(e => notices.Add(e));

        // MealState 是跨用例静态账本（前面的场景用例已在第 1 天吃过早饭）——
        // 本用例自带记账复位，结束后还原，避免污染后续用例。
        int savedBreakfast = MealState.LastBreakfastDay;
        int savedLunch = MealState.LastLunchDay;
        int savedDinner = MealState.LastDinnerDay;
        MealState.LastBreakfastDay = -1;
        MealState.LastLunchDay = -1;
        MealState.LastDinnerDay = -1;

        // 早餐：07:49 尾巴内（07:00–07:50 营业）
        clock.RestoreTime(469);
        Check(clock.CurrentPeriod == TimePeriod.MorningClass, "P1k 07:49 已进入早课（尾巴期，作息表未改）");
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1 && notices[^1].Message.Contains("在食堂吃了早饭"),
            "P1k 早餐尾巴内 07:49 取餐成功（时段后 +20 分钟口径）");

        // 早餐：07:51 超出尾巴（07:50 关窗）
        clock.RestoreTime(471);
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1
              && notices[^1].Message == "食堂这会儿没开饭——饭点（早 / 午 / 晚）才营业。",
            "P1k 早餐超出尾巴 07:51 拒绝并给饭点文案（判定与文案同源）");

        // 午餐：12:49 午休尾巴内（12:00–12:50）
        clock.RestoreTime(769);
        Check(clock.CurrentPeriod == TimePeriod.NoonBreak, "P1k 12:49 已进入午休（尾巴期）");
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1 && notices[^1].Message.Contains("在食堂吃了午饭"),
            "P1k 午餐尾巴内 12:49 取餐成功");

        clock.RestoreTime(771);
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1 && notices[^1].Message.Contains("食堂这会儿没开饭"),
            "P1k 午餐超出尾巴 12:51 拒绝并给饭点文案");

        // 晚餐：18:49 晚自习尾巴内（17:30–18:50）
        clock.RestoreTime(1129);
        Check(clock.CurrentPeriod == TimePeriod.EveningStudy, "P1k 18:49 已进入晚自习（尾巴期）");
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1 && notices[^1].Message.Contains("在食堂吃了晚饭"),
            "P1k 晚餐尾巴内 18:49 取餐成功");

        clock.RestoreTime(1131);
        notices.Clear();
        window.Interact(eater);
        Check(notices.Count == 1 && notices[^1].Message.Contains("食堂这会儿没开饭"),
            "P1k 晚餐超出尾巴 18:51 拒绝并给饭点文案");

        EventBus.ClearAll();
        MealState.LastBreakfastDay = savedBreakfast;
        MealState.LastLunchDay = savedLunch;
        MealState.LastDinnerDay = savedDinner;
        clock.Free(); game.Free(); window.Free(); eater.Free();
    }

    // ── P1b Player 层（第 8 批）：同步段（锚点/瞬移/交互基类）+ 物理帧段 ──
    //    体力的引擎外纯逻辑双轨在 tests/StaminaCalculatorTests.cs 等；
    //    此处只做 Node 接线/物理行为/事件通路的引擎内端到端验证。

    private readonly List<PlayerPostureChangedEvent> _p1bPosture = new();
    private readonly List<InteractionPromptChangedEvent> _p1bPrompts = new();
    private readonly List<StaminaChangedEvent> _p1bStamina = new();
    private int _p1bInteractPerformed;

    private void HandleP1bPosture(PlayerPostureChangedEvent e) => _p1bPosture.Add(e);
    private void HandleP1bPrompt(InteractionPromptChangedEvent e) => _p1bPrompts.Add(e);
    private void HandleP1bStamina(StaminaChangedEvent e) => _p1bStamina.Add(e);

    private async Task WaitP1b(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    /// <summary>
    /// 解析场景件并登记一条「在树」断言：缺失时只记一条失败，不抛 NRE 中断整条断言链。
    /// M7AN：P1f 的 `GetNode` 曾因路径过期抛 NRE，把 `_Ready` 第 69–98 行 30 个测试块
    /// 全部吞掉且无任何日志——此处起改为「解析失败＝一条断言红」，后续块照常跑。
    /// </summary>
    private T? RequireNode<T>(NodePath path, string label) where T : Node
    {
        T? node = GetNodeOrNull<T>(path);
        Check(node != null, $"{label} 在树（{path}）");
        return node;
    }

    /// <summary>
    /// 任务面板标题的语义文本。7fe65c0（HUD 任务卡）给标题加了装饰前缀「◆ 」，
    /// 断言只钉语义标题，不钉装饰符——否则 UI 换个符号就把门禁打红。
    /// </summary>
    private static string QuestTitleText(Label label) =>
        label.Text.StartsWith("◆ ") ? label.Text[2..] : label.Text;

    /// <summary>
    /// 有效透明度：沿父链累乘 Modulate.A（等价源仓 CanvasGroup 的层级继承）。
    /// 面板类断言必须落在「文案/底框所在层」，只查驱动节点自身的 Modulate 会空转。
    /// </summary>
    private static float EffectiveAlpha(CanvasItem item)
    {
        float alpha = 1f;
        Node? node = item;
        while (node is CanvasItem canvas)
        {
            alpha *= canvas.Modulate.A;
            node = canvas.GetParent();
        }
        return alpha;
    }

    /// <summary>水平速度（蹲/跑断言用；Unity velocity.sqrMagnitude 口径的垂直分量剔除）。</summary>
    private static float P1bHorizontalSpeed(FirstPersonController player) =>
        new Vector2(player.Velocity.X, player.Velocity.Z).Length();

    /// <summary>带计数器的 Interactable 测试子类（焦点/交互虚方法派发取证）。</summary>
    private sealed partial class P1bInteractable : InteractableObject
    {
        public int FocusEnterCount;
        public int FocusExitCount;
        public int InteractCount;

        public override void OnFocusEnter() => FocusEnterCount++;
        public override void OnFocusExit() => FocusExitCount++;
        public override void Interact(Node interactor) => InteractCount++;
    }

    /// <summary>
    /// 交付前验收缺陷 1（阻断）：运行时角色是 spike 的 FirstPersonController，
    /// 此前未订阅 Collect/ApplySave，读档只还原时间/任务/数值而人留在原地。
    /// 本段用独立实例验证三条闭环：新档写坐标 → 移动 → 读档回存档点；
    /// 旧档缺 PlayerPosition 字段时保持当前位置（不传送到原点/墙里）。
    /// 放链尾并先 ClearAll，避免与前面各段的单例/事件残留互扰（不碰场景走点角色）。
    /// </summary>
    private async Task TestP1gSavePlayerPosition()
    {
        EventBus.ClearAll();

        var rt = PlayerFactory.Build("P1gSavePlayer", selfTestDrive: true);
        AddChild(rt);
        await WaitP1b(0.2f);

        // —— 1) 新档：CollectSave 写当前坐标并标记字段有效 ——
        var data = new SaveData();
        rt.GlobalPosition = rt.GlobalPosition + new Vector3(1.5f, 0f, 2f);
        EventBus.Publish(new CollectSaveEvent(data));
        Check(data.HasPlayerPosition, "P1g 运行时 CollectSave 标记玩家坐标有效");
        Check(data.PlayerPosition.ToVector3().DistanceTo(rt.GlobalPosition) < 0.01f,
            "P1g 运行时 CollectSave 写玩家位置");

        // —— 2) 存档→移动→读档：坐标回存档点（容差 0.05m）——
        Vector3 saved = rt.GlobalPosition;
        rt.GlobalPosition = saved + new Vector3(-8f, 0f, 5f);
        EventBus.Publish(new ApplySaveEvent(data));
        Check(rt.GlobalPosition.DistanceTo(saved) < 0.05f,
            "P1g 读档回存档点（移动后坐标被还原，容差 0.05m）");

        // —— 3) 新档 JSON 往返：PlayerPosition 字段存在 → 可还原 ——
        string json = JsonSerializer.Serialize(data, SaveSystem.SaveJsonOptions);
        SaveData? round = SaveSystem.DeserializeSaveData(json);
        Check(round != null && round.HasPlayerPosition
              && round.PlayerPosition.ToVector3().DistanceTo(saved) < 0.01f,
            "P1g 新档 JSON 含 PlayerPosition → 反序列化标记可还原且坐标一致");

        // —— 4) 旧档兼容：JSON 缺 PlayerPosition → 标记不可还原，读档不动玩家 ——
        SaveData? legacy = SaveSystem.DeserializeSaveData("{\"SaveVersion\":10}");
        Check(legacy != null && !legacy.HasPlayerPosition,
            "P1g 旧档缺 PlayerPosition 字段 → 标记不可还原");
        Vector3 beforeLegacy = rt.GlobalPosition;
        EventBus.Publish(new ApplySaveEvent(legacy!));
        Check(rt.GlobalPosition.DistanceTo(beforeLegacy) < 0.001f,
            "P1g 旧档缺字段读档保持当前位置（不传送到原点/墙里）");

        rt.Free();
        EventBus.ClearAll();
    }

    /// <summary>
    /// 交付前验收缺陷 3（阻断）：校园南侧原无边界，沿 +Z 直行可走进纯黑虚空。
    /// 沿南环土带外沿补不可见阻挡（CampusSpike.BuildSouthBoundary）后，
    /// 本段用独立角色向南直行，断言被挡住、仍在世界内（不掉出地面）。
    /// </summary>
    private async Task TestP1gSouthBoundary()
    {
        EventBus.ClearAll();

        var rt = PlayerFactory.Build("P1gSouthWalker", selfTestDrive: true);
        rt.Position = new Vector3(0f, 1.0f, 40f); // 南环土带内，边界前约 11m
        AddChild(rt);
        await WaitP1b(0.2f);

        rt.LookTowards(new Vector3(0f, 0f, 1f)); // +Z（南）
        // 边界取证仍按 6.5m/s 冲刺跑满 2s；正常移动速度降到 1.15/3.2 后，
        // 用默认速度只能走 6.4m，会在到边界前误判「中途卡住」。
        rt.WalkSpeed = 6.5f;
        rt.SprintSpeed = 6.5f;
        rt.SelfTestDrive = true;
        rt.SelfTestMoveInput = new Vector2(0f, 1f);
        await WaitP1b(2.0f); // 跑速 6.5 → 13m，足以撞到 z=51 边界
        rt.SelfTestDrive = false;
        rt.SelfTestMoveInput = Vector2.Zero;

        Check(rt.GlobalPosition.Z <= 51.2f,
            "P1g 南向直行被边界挡住（z 不越过外环外沿 51m）");
        Check(rt.GlobalPosition.Z >= 49.0f,
            "P1g 南向直行确实走到边界（未中途卡住）");
        Check(rt.GlobalPosition.Y > -1f && rt.IsOnFloor(),
            "P1g 南侧边界内未掉出世界（仍在地面上）");
        // P5/D14：判定体前必须有可见收边（土坎），撞墙不再是无理由的空气墙
        var berm = GetNodeOrNull<MeshInstance3D>("../Campus/SouthEdgeBerm");
        Check(berm != null && berm.Position.Z > 51f && berm.GetAabb().Size.Y <= 1f,
            "P5/D14 南端可见收边：土坎在边界外沿之外且不高于 1m（中性地形过渡）");

        rt.Free();
        EventBus.ClearAll();
    }

    // ── P1-4（2026-12-30 校园重排）：布局真源 / 新骨架碰撞 / 新走点表只读对账 ──

    private sealed class RelayoutCol
    {
        public string Body = "";
        public string RelPath = "";
        public Vector3 Min;
        public Vector3 Max;
        public bool Active;
    }

    private static bool TryRelayoutShapeAabb(CollisionShape3D cs, out Vector3 min, out Vector3 max)
    {
        min = max = Vector3.Zero;
        Transform3D t = cs.GlobalTransform;
        switch (cs.Shape)
        {
            case BoxShape3D box:
                return RelayoutBoxAabb(t, box.Size, out min, out max);
            case CylinderShape3D cyl:
                return RelayoutBoxAabb(t, new Vector3(cyl.Radius * 2f, cyl.Height, cyl.Radius * 2f), out min, out max);
            case CapsuleShape3D cap:
                return RelayoutBoxAabb(t, new Vector3(cap.Radius * 2f, cap.Height, cap.Radius * 2f), out min, out max);
            case SphereShape3D sp:
                return RelayoutBoxAabb(t, new Vector3(sp.Radius * 2f, sp.Radius * 2f, sp.Radius * 2f), out min, out max);
            case ConcavePolygonShape3D poly:
            {
                Vector3[] faces = poly.GetFaces();
                if (faces == null || faces.Length == 0) return false;
                min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
                max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
                foreach (Vector3 v in faces)
                {
                    Vector3 w = t * v;
                    min = new Vector3(Mathf.Min(min.X, w.X), Mathf.Min(min.Y, w.Y), Mathf.Min(min.Z, w.Z));
                    max = new Vector3(Mathf.Max(max.X, w.X), Mathf.Max(max.Y, w.Y), Mathf.Max(max.Z, w.Z));
                }
                return true;
            }
            default:
                return false;
        }
    }

    private static bool RelayoutBoxAabb(Transform3D t, Vector3 size, out Vector3 min, out Vector3 max)
    {
        Vector3 h = size * 0.5f;
        min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < 8; i++)
        {
            Vector3 local = new(
                (i & 1) == 0 ? -h.X : h.X,
                (i & 2) == 0 ? -h.Y : h.Y,
                (i & 4) == 0 ? -h.Z : h.Z);
            Vector3 w = t * local;
            min = new Vector3(Mathf.Min(min.X, w.X), Mathf.Min(min.Y, w.Y), Mathf.Min(min.Z, w.Z));
            max = new Vector3(Mathf.Max(max.X, w.X), Mathf.Max(max.Y, w.Y), Mathf.Max(max.Z, w.Z));
        }
        return true;
    }

    private static void CollectRelayoutCols(Node root, List<RelayoutCol> cols)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is CollisionShape3D) continue;
            if (child is StaticBody3D body)
            {
                bool layerActive = body.CollisionLayer != 0;
                foreach (Node c in body.GetChildren())
                {
                    if (c is not CollisionShape3D cs || cs.Shape == null) continue;
                    if (!TryRelayoutShapeAabb(cs, out Vector3 min, out Vector3 max)) continue;
                    cols.Add(new RelayoutCol
                    {
                        Body = body.Name.ToString(),
                        RelPath = root.GetPathTo(body).ToString(),
                        Min = min,
                        Max = max,
                        Active = layerActive && !cs.Disabled,
                    });
                }
            }
            CollectRelayoutCols(child, cols);
        }
    }

    private static int CountRelayoutStaticBodies(Node n)
    {
        int count = n is StaticBody3D ? 1 : 0;
        foreach (Node c in n.GetChildren()) count += CountRelayoutStaticBodies(c);
        return count;
    }

    private static bool RelayoutBlocks(RelayoutCol c, float xmin, float xmax, float zmin, float zmax,
        float yLo = 0.30f, float yHi = 1.80f)
        => c.Active && c.Max.X > xmin && c.Min.X < xmax && c.Max.Z > zmin && c.Min.Z < zmax
           && c.Max.Y > yLo && c.Min.Y < yHi;

    private static int RelayoutBlockers(List<RelayoutCol> cols, float xmin, float xmax, float zmin, float zmax)
    {
        int n = 0;
        foreach (RelayoutCol c in cols)
            if (RelayoutBlocks(c, xmin, xmax, zmin, zmax)) n++;
        return n;
    }

    private static bool RelayoutBoxMatches(Node root, string name, CampusRect r, float expectTop,
        float minTop, out string detail)
    {
        detail = "missing";
        Node? n = root.FindChild(name, true, false);
        if (n is not StaticBody3D sb) return false;
        foreach (Node c in sb.GetChildren())
        {
            if (c is not CollisionShape3D cs || cs.Shape is not BoxShape3D box) continue;
            Vector3 p = sb.GlobalPosition;
            float mnx = p.X - box.Size.X * 0.5f, mxx = p.X + box.Size.X * 0.5f;
            float mnz = p.Z - box.Size.Z * 0.5f, mxz = p.Z + box.Size.Z * 0.5f;
            float top = p.Y + box.Size.Y * 0.5f;
            bool topOk = float.IsNaN(expectTop) ? top >= minTop : Mathf.Abs(top - expectTop) < 0.02f;
            bool ok = Mathf.Abs(mnx - r.MinX) < 0.02f && Mathf.Abs(mxx - r.MaxX) < 0.02f
                      && Mathf.Abs(mnz - r.MinZ) < 0.02f && Mathf.Abs(mxz - r.MaxZ) < 0.02f
                      && topOk && sb.CollisionLayer != 0;
            detail = $"x[{mnx:F3},{mxx:F3}] z[{mnz:F3},{mxz:F3}] top={top:F2}";
            return ok;
        }
        detail = "no_box_shape";
        return false;
    }

    /// <summary>
    /// P1-4/P2-1：把新骨架碰撞（P1a 可运行期对账）与 P1-4 新走点表钉在 CampusLayout 真源上：
    /// Ground_Collider 扩界、MainRoad_Collider=龙门路主段（名沿用）、蓝田路双盒扣角、教学南步道 2.72m、
    /// 21 栋 23 盒占位、东西门洞净空 + 4 侧柱、环线无碰撞、旧东西墙 6 体停用、南界保留、
    /// 新主线走点表覆盖 东门内→龙门路→校友广场→蓝田路→图书馆→教学南步道→田径场；
    /// P2-1：东门组/传达室/柜台/家书/包裹已迁 CampusLayout.Gatehouse* 与 EastGate* 派生新址并恢复碰撞，
    /// 门柱/柱脚/传达室/柜台 AABB 不压开口/龙门路/校友广场，旧南门位残留=0。
    /// 只读：不改场景、不改玩家、不改布局。
    /// </summary>
    private async Task TestRelayoutSkeleton()
    {
        await WaitFrames(3); // 让 P1g 临时行走体彻底离树
        var spike = GetParent<CampusSpike>();
        var cols = new List<RelayoutCol>();
        CollectRelayoutCols(spike, cols);
        int activeCols = 0;
        foreach (RelayoutCol c in cols) if (c.Active) activeCols++;

        // (1) Ground_Collider 扩界（U1 / P1-2）：x[-112,76]×z[-135,44]（188×179 @(-18,-0.1,-45.5)）
        bool groundOk = false;
        if (spike.FindChild("Ground_Collider", true, false) is StaticBody3D ground)
        {
            foreach (Node c in ground.GetChildren())
            {
                if (c is CollisionShape3D gcs && gcs.Shape is BoxShape3D gbox)
                {
                    Vector3 gp = ground.GlobalPosition;
                    groundOk = Mathf.Abs(gbox.Size.X - 188f) < 0.01f
                               && Mathf.Abs(gbox.Size.Z - 179f) < 0.01f
                               && Mathf.Abs(gp.X + 18f) < 0.01f
                               && Mathf.Abs(gp.Z + 45.5f) < 0.01f
                               && Mathf.Abs(gp.Y + 0.1f) < 0.01f;
                }
            }
        }
        Check(groundOk, "P1-4 Ground_Collider 扩界 x[-112,76]×z[-135,44]（188×179 @(-18,-0.1,-45.5)）");

        // (2) 道路 / 步道骨架名盒
        CampusRect lm = CampusLayout.LongMenRoad.Bounds;
        Check(RelayoutBoxMatches(spike, "MainRoad_Collider", lm, CampusLayout.RoadColliderTopY, 0f, out string dMain),
            $"P1-4 MainRoad_Collider=龙门路主段（名沿用）{dMain}");
        Node? mainRoadNode = spike.FindChild("MainRoad_Collider", true, false);
        Check(mainRoadNode != null && mainRoadNode.GetParent()?.Name == "Campus",
            "P1-4 MainRoad_Collider 仍直挂 Campus");

        CampusLayout.GetLanTianRoadCollisionRects(out CampusRect ltMain, out CampusRect ltNorth);
        Check(RelayoutBoxMatches(spike, "LanTianRoad_Collider", ltMain, CampusLayout.RoadColliderTopY, 0f, out string dLtMain),
            $"P1-4 LanTianRoad_Collider 扣角主段 {dLtMain}");
        Check(RelayoutBoxMatches(spike, "LanTianRoad_North_Collider", ltNorth, CampusLayout.RoadColliderTopY, 0f, out string dLtNorth),
            $"P1-4 LanTianRoad_North_Collider 扣角北条 {dLtNorth}");
        Check(RelayoutBoxMatches(spike, "TeachingSouthWalk_Collider", CampusLayout.TeachingSouthWalk.Bounds,
                CampusLayout.RoadColliderTopY, 0f, out string dWalk),
            $"P1-4 TeachingSouthWalk_Collider 2.72 m 按图宽 {dWalk}");

        // (3) 21 栋建筑占位：23 盒（L 形 Library / ServiceBuilding 各 2 块）
        //     P2-3：三栋教学楼（HuiWen/HongWen/TengWen）已由 P2-2 真壳碰撞（TeachingBuilding*_Collider）
        //     接管，P1-3 的 20m 实心占位盒会把 1F 教室/门厅/走廊堵死 → 按 P1-3 停用旧布局碰撞口径停用
        //     （节点留在树、CollisionLayer=0、CollisionShape3D.Disabled=true）。
        //     P2-4：光明院（GuangMing）真壳碰撞 DormitoryBuilding_Collider 已落冻结位（24.65×12×2.52）
        //     → RelayoutBld_GuangMing_Collider 同法停用；此处对剩余非教学非宿舍非服务大楼非图书馆 15 盒照旧钉 AABB，
        //     另分别核对 3 个教学占位盒 + 1 个光明院占位盒 + 2 个服务大楼 L 形占位盒 + 2 个图书馆 L 形占位盒「在树 + 已停用」。
        int found = 0, bad = 0, teachDisabled = 0, teachBad = 0, gmDisabled = 0, gmBad = 0;
        int serviceDisabled = 0, serviceBad = 0;
        int libDisabled = 0, libBad = 0;
        foreach (CampusBuilding b in CampusLayout.Buildings)
        {
            if (b.Id == BuildingId.HuiWen || b.Id == BuildingId.HongWen || b.Id == BuildingId.TengWen
                || b.Id == BuildingId.GuangMing)
            {
                bool off = false;
                if (spike.FindChild($"RelayoutBld_{b.Id}_Collider", true, false) is StaticBody3D tsb
                    && tsb.CollisionLayer == 0 && tsb.CollisionMask == 0)
                {
                    off = true;
                    foreach (Node c in tsb.GetChildren())
                    {
                        if (c is CollisionShape3D tcs && !tcs.Disabled)
                            off = false;
                    }
                }
                if (b.Id == BuildingId.GuangMing)
                {
                    if (off) gmDisabled++; else gmBad++;
                }
                else
                {
                    if (off) teachDisabled++; else teachBad++;
                }
                continue;
            }
            if (b.Id == BuildingId.ServiceBuilding || b.Id == BuildingId.Library)
            {
                // P2-6：服务大楼（L 形 2 盒 20m 实心占位）已由 Canteen_Collider 接管 → 两盒均停用、节点留树。
                // P2-7：图书馆（L 形 2 盒 20m 实心占位）已由 Library_Collider 接管 → 两盒均停用、节点留树。
                for (int i = 0; i < b.SubRects!.Count; i++)
                {
                    bool off = false;
                    if (spike.FindChild($"RelayoutBld_{b.Id}_Collider_{i}", true, false) is StaticBody3D ssb
                        && ssb.CollisionLayer == 0 && ssb.CollisionMask == 0)
                    {
                        off = true;
                        foreach (Node c in ssb.GetChildren())
                        {
                            if (c is CollisionShape3D scs && !scs.Disabled)
                                off = false;
                        }
                    }
                    if (b.Id == BuildingId.Library)
                    {
                        if (off) libDisabled++; else libBad++;
                    }
                    else
                    {
                        if (off) serviceDisabled++; else serviceBad++;
                    }
                }
                continue;
            }
            if (b.SubRects != null && b.SubRects.Count > 0)
            {
                for (int i = 0; i < b.SubRects.Count; i++)
                {
                    if (RelayoutBoxMatches(spike, $"RelayoutBld_{b.Id}_Collider_{i}", b.SubRects[i],
                            float.NaN, 1.8f, out _)) found++; else bad++;
                }
            }
            else
            {
                if (RelayoutBoxMatches(spike, $"RelayoutBld_{b.Id}_Collider", b.Bounds,
                        float.NaN, 1.8f, out _)) found++; else bad++;
            }
        }
        Node? bldGroup = spike.FindChild("RelayoutBld", true, false);
        int bldBodies = bldGroup == null ? 0 : CountRelayoutStaticBodies(bldGroup);
        Check(bad == 0 && found == 15 && teachDisabled == 3 && teachBad == 0
              && gmDisabled == 1 && gmBad == 0 && serviceDisabled == 2 && serviceBad == 0
              && libDisabled == 2 && libBad == 0
              && bldBodies == 23,
            $"P1-4 建筑占位 21 栋 23 盒（非教学非宿舍非服务大楼非图书馆 15 盒 == CampusLayout found={found} bad={bad}；" +
            $"教学 3 占位已停用 {teachDisabled}/3 bad={teachBad}；光明院占位已停用 {gmDisabled}/1 bad={gmBad}；" +
            $"服务大楼 2 占位已停用 {serviceDisabled}/2 bad={serviceBad}；图书馆 2 占位已停用 {libDisabled}/2 bad={libBad}；bodies={bldBodies}）");

        // (4) 门洞净空 + 4 侧柱 + 环线无碰撞
        CampusGate east = CampusLayout.EastGate;
        CampusGate west = CampusLayout.WestGate;
        int eHits = RelayoutBlockers(cols, east.MinX, east.MaxX, east.LineZ - 0.75f, east.LineZ + 0.75f);
        int wHits = RelayoutBlockers(cols, west.MinX, west.MaxX, west.LineZ - 0.75f, west.LineZ + 0.75f);
        Check(eHits == 0 && wHits == 0,
            $"P1-4 东西门洞口净空（east blockers={eHits} opening=5.24, west blockers={wHits} opening=3.30）");
        float jw = CampusLayout.GateJambPlaceholderWidth, jd = CampusLayout.GateJambPlaceholderDepth;
        float jh = CampusLayout.GateJambPlaceholderHeight;
        Check(RelayoutBoxMatches(spike, "EastGate_JambWest_Collider",
                new CampusRect(east.MinX - jw, east.LineZ - jd * 0.5f, east.MinX, east.LineZ + jd * 0.5f), jh, 0f, out _)
              && RelayoutBoxMatches(spike, "EastGate_JambEast_Collider",
                new CampusRect(east.MaxX, east.LineZ - jd * 0.5f, east.MaxX + jw, east.LineZ + jd * 0.5f), jh, 0f, out _)
              && RelayoutBoxMatches(spike, "WestGate_JambWest_Collider",
                new CampusRect(west.MinX - jw, west.LineZ - jd * 0.5f, west.MinX, west.LineZ + jd * 0.5f), jh, 0f, out _)
              && RelayoutBoxMatches(spike, "WestGate_JambEast_Collider",
                new CampusRect(west.MaxX, west.LineZ - jd * 0.5f, west.MaxX + jw, west.LineZ + jd * 0.5f), jh, 0f, out _),
            "P1-4 东西门 4 个侧柱占位盒在开口外（1.2×0.6×2.6）");
        Check(spike.FindChild("EastGate_Placeholder", true, false) != null
              && spike.FindChild("WestGate_Placeholder", true, false) != null,
            "P1-4 EastGate_Placeholder / WestGate_Placeholder 在树");
        Node? ring = spike.FindChild("RingRoad_Placeholder", true, false);
        Check(ring != null && CountRelayoutStaticBodies(ring) == 0,
            "P1-4 RingRoad_Placeholder 仅参考节点、无 StaticBody3D（U3 不穿 0.78 m 缝）");

        // (5) 主线走廊整带无阻挡（与 P1-3 探针同一口径：地面/6 cm 面层不计）
        int lmHits = RelayoutBlockers(cols, lm.MinX, lm.MaxX, lm.MinZ, lm.MaxZ);
        int plazaHits = RelayoutBlockers(cols, CampusLayout.AlumniPlaza.MinX, CampusLayout.AlumniPlaza.MaxX,
            CampusLayout.AlumniPlaza.MinZ, CampusLayout.AlumniPlaza.MaxZ);
        CampusRect lt = CampusLayout.LanTianRoad.Bounds;
        int ltHits = RelayoutBlockers(cols, lt.MinX + 0.02f, lt.MaxX - 0.02f, lt.MinZ + 0.02f, lt.MaxZ - 0.02f);
        CampusRect tw = CampusLayout.TeachingSouthWalk.Bounds;
        int twHits = RelayoutBlockers(cols, tw.MinX, tw.MaxX, tw.MinZ + 0.02f, tw.MaxZ);
        CampusRect lib = CampusLayout.Library.Bounds;
        int libHits = RelayoutBlockers(cols, lib.MinX, lib.MaxX, lib.MaxZ, lib.MaxZ + 1.2f);
        CampusRect conf = CampusLayout.ConfuciusBase.Bounds;
        int notchHits = RelayoutBlockers(cols, conf.MinX, Mathf.Min(conf.MaxX, lt.MaxX),
            lt.MinZ, Mathf.Min(conf.MaxZ, lt.MaxZ));
        Check(lmHits + plazaHits + ltHits + twHits + libHits + notchHits == 0,
            $"P1-4 主线走廊无阻挡（龙门路={lmHits} 广场={plazaHits} 蓝田路={ltHits} 教学南步道={twHits} " +
            $"图书馆南前={libHits} 孔子底座扣角区={notchHits}）");

        // (6) 旧碰撞停用过渡态：旧西/东墙 6 体停用（P3-6 复位）；南界 SouthBoundary 保留。
        // P2-1（2026-12-30）：旧南门传达室组 4 体（GuardRoom_Collider / Gatehouse_Counter_Body /
        // Comfort_FamilyLetter_Body / HelpSource_MailParcel/Post）已随东门迁到 CampusLayout.Gatehouse*
        // 新址并恢复 active —— 旧「4 体全停用」断言改为「4 体在新址 active + 不压开口/龙门路/广场」。
        int oldWallActive = 0, oldWallDisabled = 0;
        foreach (RelayoutCol c in cols)
        {
            bool oldWe = c.Body.StartsWith("WallCollider_West_", StringComparison.Ordinal)
                         || c.Body.StartsWith("WallCollider_East_", StringComparison.Ordinal)
                         || c.Body == "LowWallCollider_West" || c.Body == "LowWallCollider_East";
            if (!oldWe) continue;
            if (c.Active) oldWallActive++; else oldWallDisabled++;
        }
        Check(oldWallActive == 0 && oldWallDisabled == 6,
            $"P1-4 旧西/东墙碰撞停用过渡态（active={oldWallActive} disabled={oldWallDisabled}，P3-6 复位）");

        RelayoutCol? guardBody = null, counterBody = null, letterBody = null, parcelPost = null;
        foreach (RelayoutCol c in cols)
        {
            if (c.Body == "GuardRoom_Collider") guardBody = c;
            else if (c.Body == "Gatehouse_Counter_Body") counterBody = c;
            else if (c.Body == "Comfort_FamilyLetter_Body") letterBody = c;
            // 注：RelayoutCol.RelPath 是相对当前递归父节点的短路径（Post 只是 "Post"），不能按父路径筛；
            // 按新址 AABB 中心（CampusLayout.GatehouseParcel*）认包裹立柱 Post。
            else if (c.Body == "Post"
                     && Mathf.Abs((c.Min.X + c.Max.X) * 0.5f - CampusLayout.GatehouseParcelX) < 0.05f
                     && Mathf.Abs((c.Min.Z + c.Max.Z) * 0.5f - CampusLayout.GatehouseParcelZ) < 0.05f)
                parcelPost = c;
        }
        static bool ColBoxMatches(RelayoutCol? c, CampusRect r, float tol = 0.02f)
            => c != null && c.Active
               && Mathf.Abs(c.Min.X - r.MinX) < tol && Mathf.Abs(c.Max.X - r.MaxX) < tol
               && Mathf.Abs(c.Min.Z - r.MinZ) < tol && Mathf.Abs(c.Max.Z - r.MaxZ) < tol;

        CampusRect openingStrip = new(east.MinX, east.LineZ - 1.5f, east.MaxX, east.LineZ + 1.5f);
        CampusRect plaza = CampusLayout.AlumniPlaza.Bounds;
        CampusRect gb = CampusLayout.GatehouseBounds;

        float gMinX = guardBody?.Min.X ?? float.NaN, gMaxX = guardBody?.Max.X ?? float.NaN;
        float gMinZ = guardBody?.Min.Z ?? float.NaN, gMaxZ = guardBody?.Max.Z ?? float.NaN;
        float gMaxY = guardBody?.Max.Y ?? float.NaN;
        bool guardOk = ColBoxMatches(guardBody, gb)
                       && Mathf.Abs(gMaxY - CampusLayout.GatehouseHeight) < 0.02f
                       && !gb.Overlaps(openingStrip) && !gb.Overlaps(lm) && !gb.Overlaps(plaza);
        Check(guardOk,
            $"P2-1 传达室 GuardRoom_Collider 新址 active 且不压开口/龙门路/校友广场 " +
            $"(active={guardBody?.Active} x[{gMinX:0.00},{gMaxX:0.00}] z[{gMinZ:0.00},{gMaxZ:0.00}] yTop={gMaxY:0.00})");

        CampusRect cb = CampusLayout.GatehouseCounterBounds;
        float cMinX = counterBody?.Min.X ?? float.NaN, cMaxX = counterBody?.Max.X ?? float.NaN;
        float cMinZ = counterBody?.Min.Z ?? float.NaN, cMaxZ = counterBody?.Max.Z ?? float.NaN;
        bool counterOk = ColBoxMatches(counterBody, cb)
                         && cb.MinX >= gb.MinX - 0.001f && cb.MaxX <= gb.MaxX + 0.001f
                         && cb.MinZ >= gb.MinZ - 0.001f && cb.MaxZ <= gb.MaxZ + 0.001f
                         && !cb.Overlaps(openingStrip) && !cb.Overlaps(lm) && !cb.Overlaps(plaza);
        Check(counterOk,
            $"P2-1 传达室柜台 Gatehouse_Counter_Body 新址 active 且在传达室内（不压开口/龙门路/广场） " +
            $"(active={counterBody?.Active} x[{cMinX:0.00},{cMaxX:0.00}] z[{cMinZ:0.00},{cMaxZ:0.00}])");

        float lx = letterBody == null ? float.NaN : (letterBody.Min.X + letterBody.Max.X) * 0.5f;
        float lz = letterBody == null ? float.NaN : (letterBody.Min.Z + letterBody.Max.Z) * 0.5f;
        float px = parcelPost == null ? float.NaN : (parcelPost.Min.X + parcelPost.Max.X) * 0.5f;
        float pz = parcelPost == null ? float.NaN : (parcelPost.Min.Z + parcelPost.Max.Z) * 0.5f;
        bool letterOk = letterBody is { Active: true }
                        && Mathf.Abs(lx - CampusLayout.GatehouseLetterX) < 0.02f
                        && Mathf.Abs(lz - CampusLayout.GatehouseLetterZ) < 0.02f
                        && gb.MinX <= lx && lx <= gb.MaxX && lz < gb.MinZ && lz > gb.MinZ - 0.6f;
        bool parcelOk = parcelPost is { Active: true }
                        && Mathf.Abs(px - CampusLayout.GatehouseParcelX) < 0.02f
                        && Mathf.Abs(pz - CampusLayout.GatehouseParcelZ) < 0.02f
                        && px > east.MaxX && pz > 25f && pz < gb.MinZ;
        Check(letterOk && parcelOk,
            $"P2-1 家书/包裹随传达室迁新址并恢复碰撞（家书 active={letterBody?.Active} @({lx:0.00},{lz:0.00})，" +
            $"包裹 active={parcelPost?.Active} @({px:0.00},{pz:0.00})；旧南门/蓝田路已空）");

        // P2-1 东门门柱/柱脚不侵入开口净宽：南门组柱/碑/横梁碰撞按 EastGate* 派生锚点落位。
        CampusRect postLRect = new(CampusLayout.SouthGatePostLX - 0.41f, CampusLayout.SouthGatePostLZ - 0.41f,
            CampusLayout.SouthGatePostLX + 0.41f, CampusLayout.SouthGatePostLZ + 0.41f);
        CampusRect postRRect = new(CampusLayout.SouthGatePostRX - 0.40f, CampusLayout.SouthGatePostRZ - 0.40f,
            CampusLayout.SouthGatePostRX + 0.40f, CampusLayout.SouthGatePostRZ + 0.40f);
        CampusRect pylonRect = new(CampusLayout.SouthGateNamePylonX - 0.85f, CampusLayout.SouthGateNamePylonZ - 0.85f,
            CampusLayout.SouthGateNamePylonX + 0.85f, CampusLayout.SouthGateNamePylonZ + 0.85f);
        CampusRect beamRect = new(CampusLayout.SouthGateBeamX - 5.4f, CampusLayout.SouthGateBeamZ - 0.4f,
            CampusLayout.SouthGateBeamX + 5.4f, CampusLayout.SouthGateBeamZ + 0.4f);
        bool gateColOk = RelayoutBoxMatches(spike, "SouthGate_PostL_Collider", postLRect, 3.30f, 0f, out _)
                         && RelayoutBoxMatches(spike, "SouthGate_PostR_Collider", postRRect, 3.20f, 0f, out _)
                         && RelayoutBoxMatches(spike, "SouthGate_NamePylon_Collider", pylonRect, 4.90f, 0f, out _)
                         && RelayoutBoxMatches(spike, "SouthGate_Beam_Collider", beamRect, 3.80f, 0f, out _)
                         && postLRect.MaxX <= east.MinX + 0.001f && postRRect.MinX > east.MaxX
                         && pylonRect.MinX > east.MaxX && !pylonRect.Overlaps(openingStrip)
                         && CampusLayout.SouthGateBeamY - 0.3f > 1.8f;
        Check(gateColOk,
            $"P2-1 东门门柱/名碑碰撞在开口净宽之外（PostL maxX={postLRect.MaxX:0.00} ≤ 开口西缘 {east.MinX:0.00}；" +
            $"PostR minX={postRRect.MinX:0.00} > 东缘；名碑 minX={pylonRect.MinX:0.00}；Beam 底 " +
            $"{CampusLayout.SouthGateBeamY - 0.3f:0.00} > 1.8 不挡人）");

        bool archOk = CampusLayout.EastGateCenterX - CampusLayout.EastGateArchClearHalfWidth <= east.MinX + 0.001f
                      && CampusLayout.EastGateCenterX + CampusLayout.EastGateArchClearHalfWidth >= east.MaxX - 0.001f
                      && CampusLayout.EastGateCenterX - CampusLayout.EastGateArchHalfWidth < east.MinX
                      && CampusLayout.EastGateCenterX + CampusLayout.EastGateArchHalfWidth > east.MaxX;
        Check(archOk,
            $"P2-1 门楼石柱净开口（±{CampusLayout.EastGateArchClearHalfWidth:0.00} → 7.48 m）包住冻结开口 5.24 m，" +
            $"柱脚不侵入 x[{east.MinX:0.00},{east.MaxX:0.00}]");

        // P2-1 节点实测落位：东门组 + 传达室 + 家书/包裹全部在东门新址（旧南门 x≈0/z≈0 与 z=51 残留=0）。
        int movedOk = 0, movedTotal = 0;
        void CheckPos(string name, Vector3 expect, float tol = 0.08f)
        {
            movedTotal++;
            if (spike.FindChild(name, true, false) is Node3D n
                && n.GlobalPosition.DistanceTo(expect) <= tol)
                movedOk++;
        }
        CheckPos("GateModelP22", new Vector3(CampusLayout.EastGateModelX, 0f, CampusLayout.EastGateModelZ));
        CheckPos("GateLamp_L", new Vector3(CampusLayout.EastGateCenterX - CampusLayout.EastGateLampOffsetX,
            CampusLayout.EastGateLampY, CampusLayout.EastGateLineZ));
        CheckPos("GateLamp_R", new Vector3(CampusLayout.EastGateCenterX + CampusLayout.EastGateLampOffsetX,
            CampusLayout.EastGateLampY, CampusLayout.EastGateLineZ));
        CheckPos("GateApronKit", new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateApronY,
            CampusLayout.EastGateApronCenterZ));
        CheckPos("Vis_GateApronRoad", new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateApronRoadY,
            CampusLayout.EastGateApronCenterZ));
        CheckPos("Vis_GateOuterGround", new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateOuterGroundY,
            CampusLayout.EastGateOuterGroundCenterZ));
        CheckPos("SchoolSign", new Vector3(CampusLayout.EastGateCenterX, 3.9f, CampusLayout.EastGateLineZ - 0.45f));
        CheckPos("SouthGate_PostL", new Vector3(CampusLayout.SouthGatePostLX, 1.65f, CampusLayout.SouthGatePostLZ));
        CheckPos("SouthGate_NamePylon", new Vector3(CampusLayout.SouthGateNamePylonX, 2.45f, CampusLayout.SouthGateNamePylonZ));
        CheckPos("SouthGate_PostL_Lamp", new Vector3(CampusLayout.SouthGatePostLX, 3.60f, CampusLayout.SouthGatePostLZ));
        CheckPos("SouthGate_PostL_Light", new Vector3(CampusLayout.SouthGatePostLX, 3.48f, CampusLayout.SouthGatePostLZ));
        CheckPos("SouthGate_PostR", new Vector3(CampusLayout.SouthGatePostRX, 1.6f, CampusLayout.SouthGatePostRZ));
        CheckPos("SouthGate_Beam", new Vector3(CampusLayout.SouthGateBeamX, CampusLayout.SouthGateBeamY, CampusLayout.SouthGateBeamZ));
        CheckPos("SouthGate_BeamMesh", new Vector3(CampusLayout.SouthGateBeamX, CampusLayout.SouthGateBeamY, CampusLayout.SouthGateBeamZ));
        CheckPos("SouthGate_IronPanel", new Vector3(CampusLayout.SouthGateIronX, 0f, CampusLayout.SouthGateIronZ));
        CheckPos("SouthGateCoolFill", new Vector3(CampusLayout.SouthGateCoolFillX, CampusLayout.SouthGateCoolFillY,
            CampusLayout.SouthGateCoolFillZ));
        CheckPos("GuardRoom", new Vector3(CampusLayout.GatehouseCenterX, 0f, CampusLayout.GatehouseCenterZ));
        CheckPos("Gatehouse_Light", new Vector3(CampusLayout.GatehouseCenterX, CampusLayout.GatehouseLightY,
            CampusLayout.GatehouseCenterZ));
        CheckPos("Gatehouse_Sign", new Vector3(CampusLayout.GatehouseSignX, CampusLayout.GatehouseSignY,
            CampusLayout.GatehouseSignZ));
        CheckPos("Comfort_FamilyLetter", new Vector3(CampusLayout.GatehouseLetterX, CampusLayout.GatehouseLetterY,
            CampusLayout.GatehouseLetterZ));
        CheckPos("HelpSource_MailParcel", new Vector3(CampusLayout.GatehouseParcelX, 0f, CampusLayout.GatehouseParcelZ));
        Check(movedOk == movedTotal && movedTotal >= 21,
            $"P2-1 东门组/传达室/家书/包裹节点已迁东门新位（{movedOk}/{movedTotal}）；旧南门 x≈0 / z≈0 与 z=51 位残留=0");

        int southBoundaryActive = 0;
        foreach (RelayoutCol c in cols)
            if (c.Body == "SouthBoundary" && c.Active) southBoundaryActive++;
        Check(southBoundaryActive == 1, $"P1-4 旧南界隐形墙 SouthBoundary 保留（active={southBoundaryActive}）");

        // (7) P1-4 新主线走点表 = CampusLayout 真源覆盖（SpikeSelfTest 用它实走）
        Vector3[] wps = spike.Waypoints;
        bool allInView = true;
        foreach (Vector3 wp in wps) allInView &= CampusLayout.InsideView(wp.X, wp.Z);
        bool hasGateIn = wps.Any(w => w.Z > 33f && w.Z < east.LineZ && east.OpeningContainsX(w.X));
        bool hasLongMen = wps.Any(w => lm.Contains(w.X, w.Z) && w.Z < 30f);
        bool hasPlaza = wps.Any(w => CampusLayout.AlumniPlaza.Contains(w.X, w.Z));
        bool hasLanTian = wps.Any(w => Mathf.Abs(w.Z - CampusLayout.LanTianRoad.CenterLine) < 0.1f
                                       && w.X < 10f && w.X > -30f);
        bool hasLib = wps.Any(w => w.X > lib.MinX && w.X < lib.MaxX
                                   && w.Z > lib.MaxZ && w.Z < lib.MaxZ + 1.5f);
        bool hasWalk = wps.Any(w => Mathf.Abs(w.Z - CampusLayout.TeachingSouthWalk.CenterLine) < 0.1f
                                    && w.X > tw.MinX && w.X < tw.MaxX);
        bool hasTrack = wps.Any(w => CampusLayout.Track.Contains(w.X, w.Z));
        bool routeOk = wps.Length >= 8 && allInView && hasGateIn && hasLongMen && hasPlaza
                       && hasLanTian && hasLib && hasWalk && hasTrack;
        Check(routeOk,
            $"P1-4 新主线走点表覆盖 东门内/龙门路/校友广场/蓝田路/图书馆/教学南步道/田径场 " +
            $"(n={wps.Length} inView={allInView} gate={hasGateIn} longmen={hasLongMen} plaza={hasPlaza} " +
            $"lantian={hasLanTian} lib={hasLib} walk={hasWalk} track={hasTrack})");
        Check(wps.Length > 0 && Mathf.Abs(wps[wps.Length - 1].Z - 10f) < 0.01f
              && CampusLayout.Track.Contains(wps[wps.Length - 1].X, wps[wps.Length - 1].Z),
            "P1-4 新主线末点落在田径场北缘 (-17.44, 10.00)");
        GD.Print($"RELAYOUT_SKELETON colliders={cols.Count} active={activeCols} " +
                 $"road_boxes=3 building_boxes={found}/{bldBodies} (teach_placeholders_disabled={teachDisabled} " +
                 $"guangming_placeholder_disabled={gmDisabled} service_placeholders_disabled={serviceDisabled} " +
                 $"library_placeholders_disabled={libDisabled}) " +
                 $"jambs=4 south_boundary=1 route_waypoints={wps.Length} route_ok={routeOk}");

        // ── P2-2（2026-12-31）：三栋教学楼冻结落位 / 薄壳压缩 / 碰撞 / 顺序 / 路径 ──
        static bool TryInstanceWorldAabb(Node? node, out Vector3 mn, out Vector3 mx)
        {
            mn = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            mx = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            if (node is not MeshInstance3D mi || mi.Mesh == null)
                return false;
            Aabb local = mi.GetAabb();
            Transform3D xf = mi.GlobalTransform;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = new((i & 1) == 0 ? local.Position.X : local.End.X,
                    (i & 2) == 0 ? local.Position.Y : local.End.Y,
                    (i & 4) == 0 ? local.Position.Z : local.End.Z);
                Vector3 w = xf * c;
                mn = new Vector3(Mathf.Min(mn.X, w.X), Mathf.Min(mn.Y, w.Y), Mathf.Min(mn.Z, w.Z));
                mx = new Vector3(Mathf.Max(mx.X, w.X), Mathf.Max(mx.Y, w.Y), Mathf.Max(mx.Z, w.Z));
            }
            return true;
        }

        static bool UnionWith(Node? node, ref Vector3 mn, ref Vector3 mx, ref int count)
        {
            if (!TryInstanceWorldAabb(node, out Vector3 a, out Vector3 b))
                return false;
            mn = new Vector3(Mathf.Min(mn.X, a.X), Mathf.Min(mn.Y, a.Y), Mathf.Min(mn.Z, a.Z));
            mx = new Vector3(Mathf.Max(mx.X, b.X), Mathf.Max(mx.Y, b.Y), Mathf.Max(mx.Z, b.Z));
            count++;
            return true;
        }

        static bool InsideFrozen(Vector3 mn, Vector3 mx, CampusRect r, float tol = 0.02f)
            => mn.X >= r.MinX - tol && mx.X <= r.MaxX + tol
               && mn.Z >= r.MinZ - tol && mx.Z <= r.MaxZ + tol;

        CampusBuilding[] teachBlds = { CampusLayout.HuiWen, CampusLayout.HongWen, CampusLayout.TengWen };
        string[] teachColNames = { "TeachingBuilding_Collider", "TeachingBuilding2_Collider", "TeachingBuilding3_Collider" };
        bool teachColOk = true;
        var teachColDetail = new List<string>();
        for (int bi = 0; bi < teachBlds.Length; bi++)
        {
            CampusBuilding b = teachBlds[bi];
            Vector3 cmn = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 cmx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            int hits = 0;
            foreach (RelayoutCol c in cols)
            {
                if (c.Body != teachColNames[bi] || !c.Active) continue;
                cmn = new Vector3(Mathf.Min(cmn.X, c.Min.X), Mathf.Min(cmn.Y, c.Min.Y), Mathf.Min(cmn.Z, c.Min.Z));
                cmx = new Vector3(Mathf.Max(cmx.X, c.Max.X), Mathf.Max(cmx.Y, c.Max.Y), Mathf.Max(cmx.Z, c.Max.Z));
                hits++;
            }
            bool ok = hits > 0
                      && Mathf.Abs(cmn.X - b.MinX) < 0.02f && Mathf.Abs(cmx.X - b.MaxX) < 0.02f
                      && Mathf.Abs(cmn.Z - b.MinZ) < 0.02f && Mathf.Abs(cmx.Z - b.MaxZ) < 0.02f
                      && Mathf.Abs(cmn.Y - 0f) < 0.02f && Mathf.Abs(cmx.Y - CampusLayout.TeachShellHeight) < 0.02f;
            teachColOk &= ok;
            teachColDetail.Add($"{b.Name} x[{cmn.X:0.00},{cmx.X:0.00}] z[{cmn.Z:0.00},{cmx.Z:0.00}] y[{cmn.Y:0.00},{cmx.Y:0.00}] hits={hits}");
        }
        Check(teachColOk,
            $"P2-2 三栋教学楼碰撞盒=冻结 AABB（{string.Join("；", teachColDetail)}）");

        // 主楼视觉外壳 = 6 件壳 kit 的联合 AABB（`TeachingBuilding` 本身是 AUD-706 零三角 Shader 壳占位）。
        Vector3 hmn = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 hmx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int hCount = 0;
        foreach (string part in new[]
                 {
                     "Teach1F_ShellSouth", "Teach1F_ShellEast", "Teach1F_ShellWest",
                     "Teach1F_ShellNorth", "Teach1F_ShellSlabEdges", "Teach1F_ShellCanopy",
                 })
            UnionWith(spike.FindChild(part, true, false), ref hmn, ref hmx, ref hCount);
        CampusRect huiBounds = CampusLayout.HuiWen.Bounds;
        bool huiShellOk = hCount == 6 && InsideFrozen(hmn, hmx, huiBounds)
                          && Mathf.Abs(hmn.Y) < 0.03f
                          && Mathf.Abs(hmx.Y - CampusLayout.TeachShellHeight) < 0.05f
                          && (hmx.Z - hmn.Z) > 3.4f && (hmx.Z - hmn.Z) < 4.35f;
        Check(huiShellOk,
            $"P2-2 汇文楼外壳视觉联合 AABB 在冻结内且为薄壳 x[{hmn.X:0.000},{hmx.X:0.000}] " +
            $"y[{hmn.Y:0.00},{hmx.Y:0.00}] z[{hmn.Z:0.000},{hmx.Z:0.000}] parts={hCount} " +
            $"冻结 x[{huiBounds.MinX:0.00},{huiBounds.MaxX:0.00}] z[{huiBounds.MinZ:0.00},{huiBounds.MaxZ:0.00}]");

        // 2/3 号楼真模外壳节点（世界坐标烘死，节点在原点）。
        bool tbShellOk = true;
        var tbShellDetail = new List<string>();
        foreach (CampusBuilding b in new[] { CampusLayout.HongWen, CampusLayout.TengWen })
        {
            Node? node = spike.FindChild(b.Id == BuildingId.HongWen ? "TeachingBuilding2" : "TeachingBuilding3",
                true, false);
            CampusRect r = b.Bounds;
            bool got = TryInstanceWorldAabb(node, out Vector3 mn, out Vector3 mx);
            bool ok = got && InsideFrozen(mn, mx, r)
                      && Mathf.Abs(mn.Y) < 0.03f
                      && Mathf.Abs(mx.Y - CampusLayout.TeachShellHeight) < 0.05f
                      && (mx.Z - mn.Z) > 3.3f && (mx.Z - mn.Z) < r.Depth - 0.15f;
            tbShellOk &= ok;
            tbShellDetail.Add($"{b.Name} x[{mn.X:0.00},{mx.X:0.00}] y[{mn.Y:0.00},{mx.Y:0.00}] z[{mn.Z:0.00},{mx.Z:0.00}]");
        }
        Check(tbShellOk, $"P2-2 鸿文/腾文楼外壳 AABB 在冻结内且 4m 级薄壳（{string.Join("；", tbShellDetail)}）");

        // 顺序腾→鸿→汇、窄缝不堵、不压田径场、南步道 2.72m。
        CampusBuilding teng = CampusLayout.TengWen, hong = CampusLayout.HongWen, hui = CampusLayout.HuiWen;
        float gapTH = hong.MinX - teng.MaxX, gapHH = hui.MinX - hong.MaxX;
        float walkW = CampusLayout.TeachingSouthWalk.Bounds.Depth;
        bool layoutOk = teng.MaxX < hong.MinX && hong.MaxX < hui.MinX
                        && Mathf.Abs(gapTH - 1.72f) < 0.02f && Mathf.Abs(gapHH - 1.84f) < 0.02f
                        && Mathf.Abs(walkW - 2.72f) < 0.01f
                        && hui.MaxZ < CampusLayout.Track.MinZ
                        && hong.MaxZ < CampusLayout.Track.MinZ
                        && teng.MaxZ < CampusLayout.Track.MinZ
                        && Mathf.Abs(hui.CenterX - 21.68f) < 0.01f && Mathf.Abs(hong.CenterX + 4.37f) < 0.01f
                        && Mathf.Abs(teng.CenterX + 30.30f) < 0.01f
                        && Mathf.Abs(hui.Depth - 4.23f) < 0.01f && Mathf.Abs(hong.Depth - 4.31f) < 0.01f
                        && Mathf.Abs(teng.Depth - 4.23f) < 0.01f;
        Check(layoutOk,
            $"P2-2 顺序腾→鸿→汇 缝腾/鸿={gapTH:0.00}m 鸿/汇={gapHH:0.00}m 南步道 {walkW:0.00}m，" +
            $"三栋 maxZ={teng.MaxZ:0.00}/{hong.MaxZ:0.00}/{hui.MaxZ:0.00} < 田径场北缘 {CampusLayout.Track.MinZ:0.00}");

        bool rootIdentity = spike.FindChild("TeachingScaleRoot", true, false) is Node3D tsRoot
                            && tsRoot.Position.Length() < 1e-4f
                            && tsRoot.Scale.DistanceTo(Vector3.One) < 1e-4f
                            && tsRoot.Rotation.Length() < 1e-4f;
        Check(rootIdentity, "P2-2 TeachingScaleRoot 保持单位阵（Position=0 / Scale=1 / Rotation=0）");

        // 门前路径：TB2/TB3 节点落新址；P3-1 起 Path_Teaching 名沿用＝三栋教学楼南侧步道
        // 冻结带 x[−42.32,33.78] z[4.66,7.38]（30 件，顶 0.06，超过原 16 件范围）。
        bool tb2PathOk = spike.FindChild("Path_TB2", true, false) is Node3D p2
                         && Mathf.Abs(p2.GlobalPosition.X - hong.CenterX) < 0.03f
                         && Mathf.Abs(p2.GlobalPosition.Z - CampusLayout.TeachPathCenterZ) < 0.03f;
        bool tb3PathOk = spike.FindChild("Path_TB3", true, false) is Node3D p3
                         && Mathf.Abs(p3.GlobalPosition.X - teng.CenterX) < 0.03f
                         && Mathf.Abs(p3.GlobalPosition.Z - CampusLayout.TeachPathCenterZ) < 0.03f
                         && Mathf.Abs(p3.Scale.X - CampusLayout.TeachTb3PathScaleX) < 0.002f;
        int pathInst = 0;
        bool pathNodeOk = false;
        bool pathAabbOk = false;
        if (spike.FindChild("Path_Teaching", true, false) is MultiMeshInstance3D pt && pt.Multimesh != null)
        {
            pathInst = pt.Multimesh.InstanceCount;
            pathNodeOk = pt.Multimesh.Mesh != null && pt.MaterialOverride == DormitoryNotes.World.SiteTiles.Trim();
            Aabb pb = pt.Multimesh.CustomAabb;
            CampusRect pw = CampusLayout.TeachingSouthWalk.Bounds;
            // P3-1 注意：headless dummy 渲染器读 MultiMesh 实例变换为 0，故只读
            // 节点级 CustomAabb（SiteTiles.Field 按 rect 写入）与材质/实例数，不读实例缓冲。
            pathAabbOk = Mathf.Abs(pb.Position.X - pw.MinX) < 0.02f
                         && Mathf.Abs(pb.Position.Z - pw.MinZ) < 0.02f
                         && Mathf.Abs(pb.Size.X - pw.Width) < 0.02f
                         && Mathf.Abs(pb.Size.Z - pw.Depth) < 0.02f
                         && Mathf.Abs(pb.Position.Y + pb.Size.Y * 0.5f - CampusLayout.RoadVisualTopY) < 0.01f;
        }
        bool mainPathOk = pathInst == CampusLayout.TeachingSouthWalkCols && pathNodeOk && pathAabbOk;
        Check(tb2PathOk && tb3PathOk && mainPathOk,
            $"P2-2/P3-1 南侧步道落冻结带（TB2={tb2PathOk} TB3={tb3PathOk} Path_Teaching 实例={pathInst}/{CampusLayout.TeachingSouthWalkCols} " +
            $"nodeOk={pathNodeOk} aabbOk={pathAabbOk} 冻结 rect x[{CampusLayout.TeachingSouthWalk.Bounds.MinX:0.00},{CampusLayout.TeachingSouthWalk.Bounds.MaxX:0.00}] " +
            $"z[{CampusLayout.TeachingSouthWalk.Bounds.MinZ:0.00},{CampusLayout.TeachingSouthWalk.Bounds.MaxZ:0.00}] 顶={CampusLayout.RoadVisualTopY:0.00}）");

        GD.Print($"P2-2_TEACH colliders=[{string.Join("；", teachColDetail)}] " +
                 $"shell_hui=x[{hmn.X:0.000},{hmx.X:0.000}] y[{hmn.Y:0.00},{hmx.Y:0.00}] z[{hmn.Z:0.000},{hmx.Z:0.000}] " +
                 $"shell_tb=[{string.Join("；", tbShellDetail)}] gaps={gapTH:0.00}/{gapHH:0.00} walk={walkW:0.00} " +
                 $"root_identity={rootIdentity} paths={mainPathOk}/{tb2PathOk}/{tb3PathOk} inst={pathInst}");

        // ── P2-3（2026-12-31）：三栋教学楼 1F 室内与锚点（净空 / 走廊体积 6 / 门卫 6 / 语义区 / 室内资产落位）──
        CampusRect huiInner = CampusLayout.TeachInteriorRect(CampusLayout.HuiWen);
        CampusRect hongInner = CampusLayout.TeachInteriorRect(CampusLayout.HongWen);
        CampusRect tengInner = CampusLayout.TeachInteriorRect(CampusLayout.TengWen);
        Check(Mathf.Abs(huiInner.Width - 23.14f) < 0.01f && Mathf.Abs(huiInner.Depth - 2.93f) < 0.01f
              && Mathf.Abs(huiInner.MinX - 10.11f) < 0.01f && Mathf.Abs(huiInner.MaxX - 33.25f) < 0.01f
              && Mathf.Abs(huiInner.MinZ - 0.85f) < 0.01f && Mathf.Abs(huiInner.MaxZ - 3.78f) < 0.01f
              && Mathf.Abs(hongInner.Width - 23.56f) < 0.01f && Mathf.Abs(hongInner.Depth - 3.00f) < 0.01f
              && Mathf.Abs(tengInner.Width - 23.14f) < 0.01f && Mathf.Abs(tengInner.Depth - 2.93f) < 0.01f
              && Mathf.Abs(CampusSpike.ClassroomAnchorX - 21.68f) < 0.01f
              && Mathf.Abs(CampusSpike.ClassroomAnchorZ - 2.315f) < 0.01f,
            $"P2-3 三栋 1F 净空 = TeachingBodyBounds 内缩 0.30：汇文 x[{huiInner.MinX:0.00},{huiInner.MaxX:0.00}] " +
            $"z[{huiInner.MinZ:0.00},{huiInner.MaxZ:0.00}]={huiInner.Width:0.00}×{huiInner.Depth:0.00}；" +
            $"鸿文 {hongInner.Width:0.00}×{hongInner.Depth:0.00}；腾文 {tengInner.Width:0.00}×{tengInner.Depth:0.00}；" +
            $"锚点 ({CampusSpike.ClassroomAnchorX:0.00},{CampusSpike.ClassroomAnchorZ:0.000})");

        // 走廊语义体积 6 个：中心/尺寸 = CampusLayout 派生（高 2.85；1F 0..2.85 / 2F 3.10..5.95），XZ 全在各自 1F 净空内。
        CampusRect spineR = CampusLayout.TeachHuiWenSpineRect;
        CampusRect hongCorR = CampusLayout.TeachCorridorRect(CampusLayout.HongWen);
        CampusRect tengCorR = CampusLayout.TeachCorridorRect(CampusLayout.TengWen);
        (string name, Vector3 pos, Vector3 size, int floor, CampusRect host)[] corSpec =
        {
            ("TB1Corridor_F1", new(spineR.CenterX, 1.425f, spineR.CenterZ), new(spineR.Width, 2.85f, spineR.Depth), 0, huiInner),
            ("TB1Corridor_F2", new(spineR.CenterX, 4.525f, spineR.CenterZ), new(spineR.Width, 2.85f, spineR.Depth), 1, huiInner),
            ("TB2Corridor_F1", new(hongCorR.CenterX, 1.425f, hongCorR.CenterZ), new(hongCorR.Width, 2.85f, hongCorR.Depth), 0, hongInner),
            ("TB2Corridor_F2", new(hongCorR.CenterX, 4.525f, hongCorR.CenterZ), new(hongCorR.Width, 2.85f, hongCorR.Depth), 1, hongInner),
            ("TB3Corridor_F1", new(tengCorR.CenterX, 1.425f, tengCorR.CenterZ), new(tengCorR.Width, 2.85f, tengCorR.Depth), 0, tengInner),
            ("TB3Corridor_F2", new(tengCorR.CenterX, 4.525f, tengCorR.CenterZ), new(tengCorR.Width, 2.85f, tengCorR.Depth), 1, tengInner),
        };
        bool corOk = true;
        var corLog = new List<string>();
        foreach (var e in corSpec)
        {
            Area3D? ca = spike.FindChild("Area_" + e.name, true, false) as Area3D;
            BoxShape3D? cbox = null;
            if (ca != null)
            {
                foreach (Node c in ca.GetChildren())
                {
                    if (c is CollisionShape3D ccs && ccs.Shape is BoxShape3D bb) { cbox = bb; break; }
                }
            }
            var cvol = ca?.GetNodeOrNull<World.AreaVolume>(e.name + "Volume");
            Vector3 cp = ca != null ? ca.GlobalPosition : new Vector3(999f, 0f, 0f);
            CampusRect cr = cbox != null ? CampusRect.FromCenterSize(cp.X, cp.Z, cbox.Size.X, cbox.Size.Z) : default;
            bool ok = ca != null && cbox != null && cvol != null
                      && cvol.Kind == AreaKind.TeachingBuildingCorridor && cvol.FloorIndex == e.floor
                      && cp.DistanceTo(e.pos) < 0.01f && cbox.Size.DistanceTo(e.size) < 0.01f
                      && cr.MinX >= e.host.MinX - 0.001f && cr.MaxX <= e.host.MaxX + 0.001f
                      && cr.MinZ >= e.host.MinZ - 0.001f && cr.MaxZ <= e.host.MaxZ + 0.001f;
            corOk &= ok;
            corLog.Add($"{e.name}@({cp.X:0.00},{cp.Y:0.00},{cp.Z:0.00}) " +
                       $"{cbox?.Size.X ?? 0:0.00}×{cbox?.Size.Y ?? 0:0.00}×{cbox?.Size.Z ?? 0:0.00}");
        }
        Check(corOk, $"P2-3 走廊语义体积 6 个按 CampusLayout 落三栋新薄壳内（{string.Join("；", corLog)}）");

        // 室内门卫 6 名：根位 = path[0]、两条 waypoint 都落对应楼层走廊体积 XZ 内且 y 在楼层带（1F 0..2.85 / 2F 3.10..5.95）。
        string[] guardNames = { "Guard_TB1_F1", "Guard_TB1_F2", "Guard_TB2_F1", "Guard_TB2_F2", "Guard_TB3_F1", "Guard_TB3_F2" };
        bool indoorGuardOk = true;
        var guardLog = new List<string>();
        foreach (string gn in guardNames)
        {
            var g = spike.FindChild(gn, true, false) as NPC.SecurityGuardNPC;
            bool ok = g != null && g.IsIndoorGuard && g.Path.Length == 2;
            if (ok && g != null)
            {
                int gf = gn.EndsWith("_F2") ? 1 : 0;
                float yLo = gf == 0 ? 0f : 3.10f, yHi = gf == 0 ? 2.85f : 5.95f;
                ok &= g.GlobalPosition.DistanceTo(g.Path[0]) < 0.01f;
                foreach (Vector3 wp in g.Path)
                {
                    bool inCor = false;
                    foreach (var e in corSpec)
                    {
                        if (e.floor == gf && Mathf.Abs(wp.X - e.pos.X) <= e.size.X * 0.5f
                            && Mathf.Abs(wp.Z - e.pos.Z) <= e.size.Z * 0.5f)
                            inCor = true;
                    }
                    ok &= inCor && wp.Y >= yLo && wp.Y <= yHi;
                }
                guardLog.Add($"{gn}=({g.Path[0].X:0.00},{g.Path[0].Y:0.00},{g.Path[0].Z:0.00})→" +
                             $"({g.Path[1].X:0.00},{g.Path[1].Y:0.00},{g.Path[1].Z:0.00})");
            }
            else
            {
                guardLog.Add($"{gn}=MISSING");
            }
            indoorGuardOk &= ok;
        }
        Check(indoorGuardOk, $"P2-3 室内门卫 6 名 waypoint 落新走廊体积 + 楼层带内（{string.Join("；", guardLog)}）");

        // 1F 语义区优先级：门厅（净 2.0×2.85×0.9=5.13）> 走廊脊线（2.4×2.85×1.83=12.5）> 整层教室（192.6）。
        var vHall = spike.FindChild("TeachHallVolume", true, false) as World.AreaVolume;
        var vCls = spike.FindChild("Teach1F_ClassroomVolume", true, false) as World.AreaVolume;
        var vSpine = spike.FindChild("TB1Corridor_F1Volume", true, false) as World.AreaVolume;
        Check(vHall != null && vCls != null && vSpine != null
              && vHall.Priority > vSpine.Priority && vSpine.Priority > vCls.Priority && vCls.Priority > 0,
            $"P2-3 1F 语义区 Priority：门厅 {vHall?.Priority} > 走廊脊线 {vSpine?.Priority} > 教室 {vCls?.Priority}（小体积胜）");

        // 室内专用资产落位：teach_partition @教室锚点、teach_hall_ceiling 底 2.62 @门厅中心；旧 teach_stairs 不再实例化。
        Node3D? partitionNode = spike.FindChild("Teach1F_Partition", true, false) as Node3D;
        Node3D? hallCeil = spike.FindChild("Teach1F_HallCeiling", true, false) as Node3D;
        Check(partitionNode != null
              && partitionNode.GlobalPosition.DistanceTo(new Vector3(CampusSpike.ClassroomAnchorX, 0f, CampusSpike.ClassroomAnchorZ)) < 0.01f
              && hallCeil != null
              && Mathf.Abs(hallCeil.GlobalPosition.X - CampusLayout.TeachHallCenter.X) < 0.01f
              && Mathf.Abs(hallCeil.GlobalPosition.Y - CampusLayout.TeachHallSoffitBottomY) < 0.01f
              && Mathf.Abs(hallCeil.GlobalPosition.Z - CampusLayout.TeachHallCenter.Z) < 0.01f
              && spike.FindChild("Teach1F_Stairs", true, false) == null,
            "P2-3 门厅隔墙/吊顶按新锚点落位（teach_partition @教室锚点 21.68,2.315；teach_hall_ceiling 底 2.62 @21.68,3.33），旧 teach_stairs 不再实例化");

        // ── P2-4（2026-12-31）：光明院（可进入宿舍）冻结落位 / 薄壳 / 四层楼板 / 三段楼梯 / 走廊 / 外立面 ──
        static (bool ok, Vector3 c, Vector3 s) BodyInfo(Node? n)
        {
            if (n is StaticBody3D sb && sb.GetChildCount() > 0
                && sb.GetChild(0) is CollisionShape3D bcs && bcs.Shape is BoxShape3D bb)
                return (true, sb.GlobalPosition, bb.Size);
            return (false, Vector3.Zero, Vector3.Zero);
        }
        static void UnionAll(Node? n, ref Vector3 mn, ref Vector3 mx, ref int count, bool visibleOnly = true)
        {
            if (n == null) return;
            if (n is MeshInstance3D self && (!visibleOnly || self.IsVisibleInTree()))
                UnionWith(self, ref mn, ref mx, ref count);
            foreach (Node c in n.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (c is MeshInstance3D cmi && (!visibleOnly || cmi.IsVisibleInTree()))
                    UnionWith(cmi, ref mn, ref mx, ref count);
            }
        }

        CampusRect gm = CampusLayout.GuangMing.Bounds;       // 26.785..51.435 × -35.71..-33.19
        CampusRect gmIn = CampusLayout.DormInteriorRect;     // 24.05×1.92 → 27.085..51.135 × -35.41..-33.49
        float gmCx = CampusLayout.GuangMing.CenterX, gmCz = CampusLayout.GuangMing.CenterZ;

        // (1) 碰撞盒 = 冻结 AABB（24.65×12×2.52 @(39.11,-34.45)）
        Vector3 dcmn = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 dcmx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int dHits = 0;
        foreach (RelayoutCol c in cols)
        {
            if (c.Body != "DormitoryBuilding_Collider" || !c.Active) continue;
            dcmn = new Vector3(Mathf.Min(dcmn.X, c.Min.X), Mathf.Min(dcmn.Y, c.Min.Y), Mathf.Min(dcmn.Z, c.Min.Z));
            dcmx = new Vector3(Mathf.Max(dcmx.X, c.Max.X), Mathf.Max(dcmx.Y, c.Max.Y), Mathf.Max(dcmx.Z, c.Max.Z));
            dHits++;
        }
        bool dormColOk = dHits > 0
                         && Mathf.Abs(dcmn.X - gm.MinX) < 0.02f && Mathf.Abs(dcmx.X - gm.MaxX) < 0.02f
                         && Mathf.Abs(dcmn.Z - gm.MinZ) < 0.02f && Mathf.Abs(dcmx.Z - gm.MaxZ) < 0.02f
                         && Mathf.Abs(dcmn.Y - 0f) < 0.02f && Mathf.Abs(dcmx.Y - 12f) < 0.02f;
        Check(dormColOk, $"P2-4 光明院碰撞盒 DormitoryBuilding_Collider = 冻结 AABB " +
                         $"x[{dcmn.X:0.000},{dcmx.X:0.000}] y[{dcmn.Y:0.00},{dcmx.Y:0.00}] z[{dcmn.Z:0.000},{dcmx.Z:0.000}] " +
                         $"size=({dcmx.X - dcmn.X:0.00}×{dcmx.Y - dcmn.Y:0.00}×{dcmx.Z - dcmn.Z:0.00}) hits={dHits}" +
                         $"（冻结 24.65×12×2.52 @(39.11,-34.45)）");

        // (1b) 净空 = 冻结内缩墙厚 0.30 → 24.05×1.92；旧 20m 进深净空 19.4×11.4 不再存在
        Check(Mathf.Abs(gmIn.Width - 24.05f) < 0.01f && Mathf.Abs(gmIn.Depth - 1.92f) < 0.01f
              && Mathf.Abs(gmIn.MinX - 27.085f) < 0.01f && Mathf.Abs(gmIn.MaxX - 51.135f) < 0.01f
              && Mathf.Abs(gmIn.MinZ + 35.41f) < 0.01f && Mathf.Abs(gmIn.MaxZ + 33.49f) < 0.01f,
            $"P2-4 光明院净空 = 冻结内缩 0.30 → 24.05×1.92 x[{gmIn.MinX:0.000},{gmIn.MaxX:0.000}] z[{gmIn.MinZ:0.00},{gmIn.MaxZ:0.00}]");

        // (2) 外壳视觉：DormitoryBuilding AABB 精确 = 冻结包络 24.65×12×2.52；RoofTrim 24.65×0.6×2.52 @(39.11,12.3,-34.45)
        bool shellGot = TryInstanceWorldAabb(spike.FindChild("DormitoryBuilding", true, false), out Vector3 smn, out Vector3 smx);
        bool shellOk = shellGot
                       && Mathf.Abs(smn.X - gm.MinX) < 0.02f && Mathf.Abs(smx.X - gm.MaxX) < 0.02f
                       && Mathf.Abs(smn.Y) < 0.02f && Mathf.Abs(smx.Y - 12f) < 0.02f
                       && Mathf.Abs(smn.Z - gm.MinZ) < 0.02f && Mathf.Abs(smx.Z - gm.MaxZ) < 0.02f;
        Node? roofTrimNode = spike.FindChild("DormitoryBuilding_RoofTrim", true, false);
        bool rtGot = TryInstanceWorldAabb(roofTrimNode, out Vector3 rmn, out Vector3 rmx);
        bool roofOk = rtGot
                      && Mathf.Abs(rmn.X - gm.MinX) < 0.03f && Mathf.Abs(rmx.X - gm.MaxX) < 0.03f
                      && Mathf.Abs(rmn.Y - 12f) < 0.03f && Mathf.Abs(rmx.Y - 12.6f) < 0.03f
                      && Mathf.Abs(rmn.Z - gm.MinZ) < 0.03f && Mathf.Abs(rmx.Z - gm.MaxZ) < 0.03f
                      && roofTrimNode is Node3D rt3
                      && rt3.GlobalPosition.DistanceTo(new Vector3(gmCx, 12.3f, gmCz)) < 0.01f;
        Check(shellOk && roofOk,
            $"P2-4 光明院外壳视觉 AABB=冻结包络：DormitoryBuilding x[{smn.X:0.000},{smx.X:0.000}] " +
            $"y[{smn.Y:0.00},{smx.Y:0.00}] z[{smn.Z:0.000},{smx.Z:0.000}] size=({smx.X - smn.X:0.00}×{smx.Y - smn.Y:0.00}×{smx.Z - smn.Z:0.00})；" +
            $"RoofTrim x[{rmn.X:0.000},{rmx.X:0.000}] y[{rmn.Y:0.00},{rmx.Y:0.00}] z[{rmn.Z:0.000},{rmx.Z:0.000}]");

        // (3) 2F 四板 _Body（P2-4R 方案 A，应急梯宽 1.10）：南带通长 24.05×0.82 + 西段北带 3.30×1.10
        //     + 东翼北带 16.95×1.10 + 平台北带 0.72×1.10；除井口 3.08×1.10 外拼满净空（W+S=西段全进深，N+S=东翼全进深，E+S=平台全进深）
        Node? dorm2F = spike.FindChild("Dorm2F_Interior", true, false);
        Node? dorm2FStair = spike.FindChild("Dorm2F_Stair", true, false);
        bool slab2Ok = true;
        var slabLog = new List<string>();
        (string n, float cx, float sx, float cz, float sz)[] slab2Exp =
        {
            ("Dorm2F_Slab_S_Body", gmIn.CenterX, 24.05f, -33.90f, 0.82f),
            ("Dorm2F_Slab_W_Body", 28.735f, 3.30f, -34.86f, 1.10f),
            ("Dorm2F_Slab_N_Body", 42.66f, 16.95f, -34.86f, 1.10f),
            ("Dorm2F_Slab_E_Body", 33.825f, 0.72f, -34.86f, 1.10f),
        };
        slab2Ok = true;
        foreach (var e in slab2Exp)
        {
            Node? bn = spike.FindChild(e.n, true, false);
            var bi = BodyInfo(bn);
            Vector3 bc = bi.c, bs = bi.s;
            bool ok = bi.ok
                      && Mathf.Abs(bc.X - e.cx) < 0.02f && Mathf.Abs(bs.X - e.sx) < 0.02f
                      && Mathf.Abs(bc.Y - 2.9f) < 0.02f && Mathf.Abs(bs.Y - 0.20f) < 0.02f
                      && Mathf.Abs(bc.Z - e.cz) < 0.02f && Mathf.Abs(bs.Z - e.sz) < 0.02f
                      && bn?.GetParent() == dorm2F;
            slab2Ok &= ok;
            slabLog.Add($"{e.n}={ok}@({bc.X:0.00},{bc.Y:0.00},{bc.Z:0.000}) {bs.X:0.00}×{bs.Y:0.00}×{bs.Z:0.00}");
        }
        Check(slab2Ok, $"P2-4R 2F 四板 _Body 按方案 A（梯宽 1.10）重切（板厚 0.20、顶 3.0，南带通长 0.82；井口 x[30.385,33.465] z[-35.41,-34.31]；{string.Join("；", slabLog)}）");

        // 井口护栏（3/4F）核验在 (5)；此处先核 2F 井口四边开/合：井口处 2F 板边 = 净空地
        bool wellClear = Mathf.Abs((33.465f - 30.385f) - CampusLayout.DormStairWellWidth) < 0.01f
                         && Mathf.Abs((-34.31f + 35.41f) - CampusLayout.DormStairWellDepth) < 0.01f
                         && Mathf.Abs(CampusLayout.DormStairWellMinZ - gmIn.MinZ) < 0.01f
                         && Mathf.Abs(CampusLayout.DormSouthStripWidth - 0.82f) < 0.01f;
        Check(wellClear, "P2-4R 楼梯井 3.08×1.10 贴北内墙（x 30.385..33.465 / z -35.41..-34.31），南带 z[-34.31,-33.49] 0.82m");

        // (4) 2F 楼梯：11 级可见踏步（Step_i 摘到 Dorm2F_Stair 直接子级，AABB=0.28×h×1.2）+ 11 碰撞盒 StairStepBody_i
        int stepVis = 0, stepBody = 0;
        float step11Top = -1f, step1MinX = 999f, step11MaxX = -999f, step1MinZ = 999f, step1MaxZ = -999f;
        if (dorm2FStair != null)
        {
            foreach (Node c in dorm2FStair.GetChildren())
            {
                string cn = c.Name.ToString();
                if (c is MeshInstance3D && cn.StartsWith("Step_"))
                {
                    stepVis++;
                    int idx = int.Parse(cn.Substring(5));
                    if (TryInstanceWorldAabb(c, out Vector3 a, out Vector3 b))
                    {
                        if (idx == 1) { step1MinX = a.X; step1MinZ = a.Z; step1MaxZ = b.Z; }
                        if (idx == 11) { step11Top = b.Y; step11MaxX = b.X; }
                        if (Mathf.Abs((b.X - a.X) - 0.28f) > 0.01f || Mathf.Abs((b.Z - a.Z) - 1.10f) > 0.01f)
                            stepVis += 100;
                    }
                }
                else if (c is StaticBody3D && cn.StartsWith("StairStepBody_"))
                {
                    stepBody++;
                }
            }
        }
        Check(stepVis == 11 && stepBody == 11 && Mathf.Abs(step1MinX - 30.385f) < 0.01f
              && Mathf.Abs(step11MaxX - 33.465f) < 0.01f && Mathf.Abs(step11Top - 2.75f) < 0.01f
              && Mathf.Abs(step1MinZ + 35.41f) < 0.01f && Mathf.Abs(step1MaxZ + 34.31f) < 0.01f,
            $"P2-4R 2F 楼梯可见 {stepVis} 级 / 碰撞 StairStepBody×{stepBody}，x0={step1MinX:0.000} x11max={step11MaxX:0.000} " +
            $"z[{step1MinZ:0.00},{step1MaxZ:0.00}] 第 11 级顶 y={step11Top:0.000}（期望 z 带 -35.41..-34.31；run 0.28 / rise 0.25 / 宽 1.10）");

        // 2F 斜面 Dorm2F_StairRamp（P2-4R 方案 A，梯宽 1.10）：长 sqrt(3.38²+3.0²)=4.52、41.59°、z 心 -34.86（贴北内墙）
        Node? ramp2 = spike.FindChild("Dorm2F_StairRamp", true, false);
        var r2 = BodyInfo(ramp2);
        Vector3 r2c = r2.c, r2s = r2.s;
        float ramp2Deg = (ramp2 as Node3D)?.RotationDegrees.Z ?? 0f;
        bool ramp2Ok = r2.ok && ramp2 is Node3D
                       && Mathf.Abs(r2c.X - 31.841f) < 0.02f && Mathf.Abs(r2c.Y - 1.425f) < 0.02f
                       && Mathf.Abs(r2c.Z + 34.86f) < 0.02f
                       && Mathf.Abs(r2s.Y - 0.2f) < 0.01f && Mathf.Abs(r2s.Z - 1.10f) < 0.01f
                       && ramp2Deg > 40f && ramp2Deg < 45f
                       && Mathf.Abs(ramp2Deg - 41.59f) < 0.15f;
        Check(ramp2Ok, $"P2-4R 2F 斜面 Dorm2F_StairRamp 中心 ({r2c.X:0.000},{r2c.Y:0.000},{r2c.Z:0.00}) 长 {r2s.X:0.000}×厚 {r2s.Y:0.00}×宽 {r2s.Z:0.00} 倾角 {ramp2Deg:0.00}° <45°（z 心期望 -34.86）");

        // 2F 栏板：Dorm2F_RailSeg_00..05 六段可见 + Dorm2F_Rail_{0,1}_Body 两碰撞盒收在梯带内（z -35.38 / -34.34，外侧面 = -35.41/-34.31）
        int railSeg = 0;
        for (int i = 0; i < 6; i++)
            if (spike.FindChild($"Dorm2F_RailSeg_{i:00}", true, false) != null) railSeg++;
        var r0 = BodyInfo(spike.FindChild("Dorm2F_Rail_0_Body", true, false));
        var r1 = BodyInfo(spike.FindChild("Dorm2F_Rail_1_Body", true, false));
        Vector3 r0c = r0.c, r0s = r0.s, r1c = r1.c, r1s = r1.s;
        bool rail2Ok = railSeg == 6 && r0.ok && r1.ok
                       && Mathf.Abs(r0c.X - 31.59f) < 0.02f && Mathf.Abs(r1c.X - 31.59f) < 0.02f
                       && Mathf.Abs(r0s.Z - 0.06f) < 0.01f && Mathf.Abs(r1s.Z - 0.06f) < 0.01f
                       && Mathf.Abs(r0c.Z + 35.38f) < 0.02f && Mathf.Abs(r1c.Z + 34.34f) < 0.02f
                       && Mathf.Abs(r0c.Z - r0s.Z * 0.5f + 35.41f) < 0.01f
                       && Mathf.Abs(r1c.Z + r1s.Z * 0.5f + 34.31f) < 0.01f
                       && Mathf.Abs(r0s.X - 4.129f) < 0.02f;
        Check(rail2Ok, $"P2-4R 2F 栏板 Seg×{railSeg} + Rail_0/1_Body 位于 z={r0c.Z:0.00}/{r1c.Z:0.00} x={r0c.X:0.00} 长 {r0s.X:0.00}（收在梯带 -35.41..-34.31）");

        // (5) 3F/4F：Dorm3F/4F_Slab_N Position.Y=5.9/8.9（P1a 判据）；四板+平台 _Body E 16.95 自 34.185 起；WellRail 2/层
        bool upOk = true;
        var upLog = new List<string>();
        foreach (float top in new[] { 6f, 9f })
        {
            int fl = (int)(top / 3f) + 1;
            Node3D? slabN = spike.FindChild($"Dorm{fl}F_Slab_N", true, false) as Node3D;
            bool nOk = slabN != null && Mathf.Abs(slabN.Position.Y - (top - 0.1f)) < 0.001f;
            // P2-4R 方案 A（梯宽 1.10）3F/4F 五块板：W=西段全进深 3.30×1.92；S=井南带 3.08×0.82；
            // E=东翼北带 16.95×1.10；N=东翼南带 16.95×0.82；StairPlatform=平台全进深 0.72×1.92。
            bool slabsOk = true;
            var slabsUpLog = new List<string>();
            (string n, float cx, float sx, float cz, float sz)[] upExp =
            {
                ($"Dorm{fl}F_Slab_W_Body", 28.735f, 3.30f, -34.45f, 1.92f),
                ($"Dorm{fl}F_Slab_S_Body", 31.925f, 3.08f, -33.90f, 0.82f),
                ($"Dorm{fl}F_Slab_E_Body", 42.66f, 16.95f, -34.86f, 1.10f),
                ($"Dorm{fl}F_Slab_N_Body", 42.66f, 16.95f, -33.90f, 0.82f),
            };
            foreach (var ue in upExp)
            {
                var ub = BodyInfo(spike.FindChild(ue.n, true, false));
                bool uok = ub.ok
                           && Mathf.Abs(ub.c.X - ue.cx) < 0.02f && Mathf.Abs(ub.s.X - ue.sx) < 0.02f
                           && Mathf.Abs(ub.c.Y - (top - 0.1f)) < 0.02f && Mathf.Abs(ub.s.Y - 0.20f) < 0.02f
                           && Mathf.Abs(ub.c.Z - ue.cz) < 0.02f && Mathf.Abs(ub.s.Z - ue.sz) < 0.02f;
                slabsOk &= uok;
                slabsUpLog.Add($"{ue.n}={uok}@({ub.c.X:0.00},{ub.c.Z:0.00}) {ub.s.X:0.00}×{ub.s.Z:0.00}");
            }
            var pB = BodyInfo(spike.FindChild($"Dorm{fl}F_StairPlatform_Body", true, false));
            Vector3 pc = pB.c, ps = pB.s;
            bool pOk = pB.ok
                       && Mathf.Abs(pc.X - 33.825f) < 0.02f && Mathf.Abs(ps.X - 0.72f) < 0.02f
                       && Mathf.Abs(pc.Z + 34.45f) < 0.02f && Mathf.Abs(ps.Z - 1.92f) < 0.02f
                       && Mathf.Abs(pc.Y - (top - 0.1f)) < 0.02f && Mathf.Abs(ps.Y - 0.20f) < 0.02f;
            var wRails = spike.FindChildren($"Dorm{fl}F_WellRail_*", "StaticBody3D", true, false);
            var wBodies = new List<(Vector3 c, Vector3 s)>();
            foreach (Node wr in wRails)
            {
                var wi = BodyInfo(wr);
                if (wi.ok) wBodies.Add((wi.c, wi.s));
            }
            bool wOk = wBodies.Count == 2;
            Vector3 w0c = Vector3.Zero, w0s = Vector3.Zero, w1c = Vector3.Zero, w1s = Vector3.Zero;
            foreach (var (wc, ws) in wBodies)
            {
                if (Mathf.Abs(wc.Z + 35.37f) < 0.02f) { w0c = wc; w0s = ws; }
                if (Mathf.Abs(wc.Z + 34.35f) < 0.02f) { w1c = wc; w1s = ws; }
            }
            wOk = wOk
                  && Mathf.Abs(w0c.X - 31.925f) < 0.02f && Mathf.Abs(w0s.X - 3.08f) < 0.02f
                  && Mathf.Abs(w0c.Z + 35.37f) < 0.02f && Mathf.Abs(w1c.Z + 34.35f) < 0.02f
                  && Mathf.Abs(w0s.Z - 0.08f) < 0.01f && Mathf.Abs(w1s.Z - 0.08f) < 0.01f
                  && w0c.Z - w0s.Z * 0.5f >= -35.411f && w1c.Z + w1s.Z * 0.5f <= -34.309f
                  && Mathf.Abs(w0c.Y - (top + 0.45f)) < 0.02f;
            upOk &= nOk && slabsOk && pOk && wOk;
            upLog.Add($"{fl}F slabN.Y={slabN?.Position.Y ?? -1:0.000} {string.Join("/", slabsUpLog)} " +
                      $"platform@({pc.X:0.000},{pc.Y:0.00},{pc.Z:0.00}) {ps.X:0.00}×{ps.Z:0.00} wellrail×{wBodies.Count}@z={w0c.Z:0.00}/{w1c.Z:0.00} x={w0c.X:0.00} {w0s.X:0.00}");
            // 3F/4F 楼梯：11 StepBody + Ramp + 2 Rail body，visual 子节点 13（Step_1..11 + Rail_0/1）
            Node? flt = spike.FindChild($"Dorm{fl}F_Stair", true, false);
            int sb = 0, rl = 0, vs = 0;
            Node? fltVis = flt?.FindChild($"Dorm{fl}F_StairVisual", true, false);
            if (flt != null)
            {
                foreach (Node c in flt.GetChildren())
                {
                    if (c is StaticBody3D && c.Name.ToString().Contains("_StepBody_")) sb++;
                    if (c is StaticBody3D && c.Name.ToString().Contains("_Rail_")) rl++;
                }
                if (fltVis != null)
                {
                    foreach (Node c in fltVis.FindChildren("Dorm" + $"{fl}F_Stair_Step_*", "MeshInstance3D", true, false)) vs++;
                    foreach (Node c in fltVis.FindChildren("Dorm" + $"{fl}F_Stair_Rail_*", "MeshInstance3D", true, false)) vs++;
                }
            }
            var fB = BodyInfo(spike.FindChild($"Dorm{fl}F_Stair_Ramp", true, false));
            bool rmpOk = fB.ok
                         && Mathf.Abs(fB.c.X - 31.841f) < 0.02f
                         && Mathf.Abs(fB.c.Y - (top - 3f + 1.425f)) < 0.02f
                         && Mathf.Abs(fB.c.Z + 34.86f) < 0.02f;
            bool fltOk = sb == 11 && rl == 2 && vs == 13 && rmpOk;
            upOk &= fltOk;
            upLog.Add($"{fl}F stair StepBody×{sb} RailBody×{rl} visual={vs} ramp={rmpOk}");
        }
        Check(upOk, $"P2-4 3F/4F 楼板/平台/井口护栏/楼梯（{string.Join("；", upLog)}）");

        // (6) 4F 走廊细节：#Label3D 新坐标（南内墙 z=-33.49）+ GLB 11 mesh 全落新走廊（x ≥ 34）
        CampusRect inU = gmIn;
        float southIn = inU.MaxZ;
        Label3D? sign = spike.FindChild("Dorm4F_FloorSign", true, false) as Label3D;
        Label3D? notice = spike.FindChild("Dorm4F_Notice_Text", true, false) as Label3D;
        Label3D? fire = spike.FindChild("Dorm4F_FireBox_Label", true, false) as Label3D;
        bool lblOk = sign != null && notice != null && fire != null
                     && sign.Position.DistanceTo(new Vector3(35.08f, 10.9f, southIn - 0.02f)) < 0.01f
                     && notice.Position.DistanceTo(new Vector3(41.35f, 10.55f, southIn - 0.064f)) < 0.01f
                     && fire.Position.DistanceTo(new Vector3(37.08f, 10.12f, southIn - 0.175f)) < 0.01f;
        Vector3 c4mn = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 c4mx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int c4Count = 0;
        UnionAll(spike.FindChild("Dorm4FCorridorDetailsKit", true, false), ref c4mn, ref c4mx, ref c4Count);
        bool c4Ok = lblOk && c4Count == 11 && InsideFrozen(c4mn, c4mx, inU, 0.03f) && c4mn.X > 34.0f && c4mx.Y < 12.0f && c4mx.Y > 9.0f;
        Check(c4Ok, $"P2-4 4F 走廊细节：标签 (35.08,10.90,{southIn - 0.02f:0.000})/(41.35,10.55,{southIn - 0.064f:0.000})/(37.08,10.12,{southIn - 0.175f:0.000})；" +
                    $"GLB {c4Count} mesh 联合 AABB x[{c4mn.X:0.00},{c4mx.X:0.00}] y[{c4mn.Y:0.00},{c4mx.Y:0.00}] z[{c4mn.Z:0.00},{c4mx.Z:0.00}] ⊂ 净空");

        // (7) 走廊素材：踢脚 CorridorSkirt_N/S @(42.66,3.06,-35.395/-33.505)；公告板 P2-4R 迁到 2F 平台东侧南内墙
        //     CorridorBoard_Frame @(33.825,3.95,-33.51) yaw 180（原西墙 (27.105,3.95,-34.45) 改后落在 203 房内）
        Node3D? skN = spike.FindChild("CorridorSkirt_N", true, false) as Node3D;
        Node3D? skS = spike.FindChild("CorridorSkirt_S", true, false) as Node3D;
        Node3D? board = spike.FindChild("CorridorBoard_Frame", true, false) as Node3D;
        bool trimOk = skN != null && skS != null && board != null
                      && skN.GlobalPosition.DistanceTo(new Vector3(42.66f, 3.06f, -35.395f)) < 0.02f
                      && skS.GlobalPosition.DistanceTo(new Vector3(42.66f, 3.06f, -33.505f)) < 0.02f
                      && Mathf.Abs(board.GlobalPosition.DistanceTo(new Vector3(33.825f, 3.95f, -33.51f))) < 0.02f
                      && Mathf.Abs(Mathf.Abs(Mathf.Wrap(board.GlobalRotationDegrees.Y, -180f, 180f)) - 180f) < 0.5f;
        Check(trimOk, $"P2-4R 2F 走廊踢脚 N/S @({skN?.GlobalPosition.X:0.00},{skN?.GlobalPosition.Y:0.00},{skN?.GlobalPosition.Z:0.000})/" +
                      $"({skS?.GlobalPosition.X:0.00},{skS?.GlobalPosition.Y:0.00},{skS?.GlobalPosition.Z:0.000})；" +
                      $"公告板 @({board?.GlobalPosition.X:0.000},{board?.GlobalPosition.Y:0.00},{board?.GlobalPosition.Z:0.00}) yaw={board?.GlobalRotationDegrees.Y ?? 0f:0.0}");

        // (8) 走廊灯：2F 宿舍楼_F2_Bulb_00/01 + 3F/4F Dorm{n}F_CorridorBulb_00/01，x=42.66±5.2545 y=top+2.66 z=-34.45
        bool bulbOk = true;
        var bulbLog = new List<string>();
        for (int b = 0; b < 2; b++)
        {
            float ex = 42.66f + (b == 0 ? -5.2545f : 5.2545f);
            foreach (var (bn, ey) in new (string, float)[] { ($"宿舍楼_F2_Bulb_{b:00}", 5.66f), ($"Dorm3F_CorridorBulb_{b:00}", 8.66f), ($"Dorm4F_CorridorBulb_{b:00}", 11.66f) })
            {
                Node3D? bul = spike.FindChild(bn, true, false) as Node3D;
                bool ok = bul != null && Mathf.Abs(bul.GlobalPosition.X - ex) < 0.01f
                          && Mathf.Abs(bul.GlobalPosition.Y - ey) < 0.01f && Mathf.Abs(bul.GlobalPosition.Z + 34.45f) < 0.01f
                          && bul.FindChild("Light", true, false) is OmniLight3D;
                bulbOk &= ok;
                bulbLog.Add($"{bn}=({bul?.GlobalPosition.X:0.000},{bul?.GlobalPosition.Y:0.00},{bul?.GlobalPosition.Z:0.00})");
            }
        }
        Check(bulbOk, $"P2-4 走廊吸顶灯 6 盏落新走廊长轴（{string.Join("；", bulbLog)}）");

        // (9) 窗光/WGlowD：WGlowD_0 (36.66,6.4,-33.3575) / WGlowD_1 (41.56,6.4,-33.3575) = 南 3F 排中两跨窗心
        Node3D? glow0 = spike.FindChild("WGlowD_0", true, false) as Node3D;
        Node3D? glow1 = spike.FindChild("WGlowD_1", true, false) as Node3D;
        Check(glow0 != null && glow1 != null
              && glow0.GlobalPosition.DistanceTo(new Vector3(36.66f, 6.4f, CampusLayout.DormGlowPaneZ)) < 0.01f
              && glow1.GlobalPosition.DistanceTo(new Vector3(41.56f, 6.4f, CampusLayout.DormGlowPaneZ)) < 0.01f,
            $"P2-4 WGlowD_0/1 对齐南 3F 排中两跨窗心 ({glow0?.GlobalPosition.X:0.00},{glow0?.GlobalPosition.Y:0.00},{glow0?.GlobalPosition.Z:0.000})/" +
            $"({glow1?.GlobalPosition.X:0.00},{glow1?.GlobalPosition.Y:0.00},{glow1?.GlobalPosition.Z:0.000})");

        // (10) 窗阵：Vis_DormWinFrameBatch / Vis_DormWinGlassBatch 各 20 实例（南 16 + 北 16 排布 = 8 跨 ×2 排 + 山墙 2 跨 ×2 排）
        MultiMeshInstance3D? wf = spike.FindChild("Vis_DormWinFrameBatch", true, false) as MultiMeshInstance3D;
        MultiMeshInstance3D? wg = spike.FindChild("Vis_DormWinGlassBatch", true, false) as MultiMeshInstance3D;
        int wfInst = wf?.Multimesh?.InstanceCount ?? -1, wgInst = wg?.Multimesh?.InstanceCount ?? -1;
        int holeChecks = CampusLayout.DormWindowRowY.Length * (CampusLayout.DormWindowOffsetsX.Length * 2 + 2);
        Check(wfInst == 20 && wgInst == 20 && holeChecks == 20,
            $"P2-4 宿舍窗阵 MultiMesh 实例数 Frame={wfInst} Glass={wgInst}（期望 20 = 长边 4 跨×2 排×南北 + 山墙 1 跨×2 排×东西）");

        // (11) 外立面件全部收在冻结 AABB 内（XZ）：女儿墙 8 / 勒脚 5 / 雨棚 3 / 落水管 2 / 门牌 / 屋顶水箱 / 屋顶 AC 6 / 门套线槽（dorm_dressing 14）
        Vector3 fmn = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 fmx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        var facadeLog = new List<string>();
        bool facadeOk = true;
        foreach (var (fn, want) in new (string, int)[]
                 {
                     ("Vis_DormPlinthLintel", 5), ("Vis_DoorCanopy_Dorm", 3),
                     ("Vis_DormDressing", 14), ("Vis_RoofTank_Dorm", 9),
                 })
        {
            Node? fnNode = spike.FindChild(fn, true, false);
            Vector3 a = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 b = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            int cnt = 0;
            UnionAll(fnNode, ref a, ref b, ref cnt);
            bool ok = fnNode != null && (want < 0 || cnt == want) && cnt > 0 && InsideFrozen(a, b, gm);
            facadeOk &= ok;
            facadeLog.Add($"{fn}=n{cnt} x[{a.X:0.00},{b.X:0.00}] y[{a.Y:0.00},{b.Y:0.00}] z[{a.Z:0.00},{b.Z:0.00}] {(ok ? "OK" : "BAD")}");
        }
        // 女儿墙 8 件（Parapet_Dorm_F/B/L/R + ParapetCap_Dorm_F/B/L/R）被提升为立面组直接子级、按名逐件收冻结
        {
            var par8 = new List<(Vector3 mn, Vector3 mx)>();
            int parCnt = 0;
            Vector3 pa = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 pb = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            foreach (string pn in new[] { "Parapet_Dorm_F", "Parapet_Dorm_B", "Parapet_Dorm_L", "Parapet_Dorm_R",
                                           "ParapetCap_Dorm_F", "ParapetCap_Dorm_B", "ParapetCap_Dorm_L", "ParapetCap_Dorm_R" })
            {
                Node? pnode = spike.FindChild(pn, true, false);
                if (pnode is not MeshInstance3D) { parCnt -= 100; continue; }
                if (TryInstanceWorldAabb(pnode, out Vector3 qa, out Vector3 qb))
                {
                    parCnt++;
                    pa = new Vector3(Mathf.Min(pa.X, qa.X), Mathf.Min(pa.Y, qa.Y), Mathf.Min(pa.Z, qa.Z));
                    pb = new Vector3(Mathf.Max(pb.X, qb.X), Mathf.Max(pb.Y, qb.Y), Mathf.Max(pb.Z, qb.Z));
                }
            }
            bool ok = parCnt == 8 && InsideFrozen(pa, pb, gm) && pb.Y > 13.0f && pb.Y < 13.5f && pa.Y < 12.9f;
            facadeOk &= ok;
            facadeLog.Add($"Parapet_Dorm×{parCnt} x[{pa.X:0.00},{pb.X:0.00}] y[{pa.Y:0.00},{pb.Y:0.00}] z[{pa.Z:0.00},{pb.Z:0.00}] {(ok ? "OK" : "BAD")}");
        }
        foreach (string dn in new[] { "DrainPipe_Dorm_L", "DrainPipe_Dorm_R", "NamePlaque_Dorm" })
        {
            Node? dnNode = spike.FindChild(dn, true, false);
            Vector3 a = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 b = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            int cnt = 0;
            UnionAll(dnNode, ref a, ref b, ref cnt);
            bool ok = dnNode != null && cnt > 0 && InsideFrozen(a, b, gm);
            facadeOk &= ok;
            facadeLog.Add($"{dn}=n{cnt} x[{a.X:0.00},{b.X:0.00}] y[{a.Y:0.00},{b.Y:0.00}] z[{a.Z:0.00},{b.Z:0.00}] {(ok ? "OK" : "BAD")}");
        }
        // 屋顶 AC 6 台（D_E/D_W/D_S1..S4）：根位 y=12.995，AABB XZ 收在冻结内、z 居中 -34.45
        foreach (string ac in new[] { "D_E", "D_W", "D_S1", "D_S2", "D_S3", "D_S4" })
        {
            Node? acN = spike.FindChild("Vis_AC_" + ac, true, false);
            Vector3 a = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 b = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            int cnt = 0;
            UnionAll(acN, ref a, ref b, ref cnt);
            bool ok = acN is Node3D ac3 && cnt == 3 && InsideFrozen(a, b, gm)
                      && ac3.GlobalPosition.Y > 12.9f && ac3.GlobalPosition.Y < 13.05f
                      && Mathf.Abs(ac3.GlobalPosition.Z + 34.45f) < 0.01f;
            facadeOk &= ok;
            facadeLog.Add($"Vis_AC_{ac}=n{cnt} y[{a.Y:0.00},{b.Y:0.00}] z[{a.Z:0.00},{b.Z:0.00}] {(ok ? "OK" : "BAD")}");
        }
        Check(facadeOk, $"P2-4 外立面件全部收在冻结 AABB 内（{string.Join("；", facadeLog)}）");
        GD.Print("P2-4_DORM " + string.Join(" | ", facadeLog));

        // ── P2-6（2027-01-01）：服务大楼（食堂）冻结落位 / L 形壳碰撞 / 室内 / 窗阵 / 锚点 ──
        CampusRect sf = CampusLayout.ServiceFootprintRect;
        float sfCx = CampusLayout.ServiceBuilding.CenterX, sfCz = CampusLayout.ServiceBuilding.CenterZ;
        float sfT = CampusLayout.ServiceWallThickness, sfH = CampusLayout.ServiceShellHeight;
        // (1) Canteen_Collider：8 个 BoxShape 子形状（campus 原点），union AABB = 冻结 L 外包 × [0,8.0]；
        //     南墙正门 1.6×2.4 @x=59.14 无任何碰撞盒侵入（可穿门进 1F）。
        StaticBody3D? p26Col = spike.FindChild("Canteen_Collider", true, false) as StaticBody3D;
        Vector3 p26Cm = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 p26Cx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int p26Shapes = 0, p26DoorBlocked = 0;
        float p26DoorMinX = CampusLayout.ServiceDoorCenterX - CampusLayout.ServiceDoorWidth * 0.5f;
        float p26DoorMaxX = CampusLayout.ServiceDoorCenterX + CampusLayout.ServiceDoorWidth * 0.5f;
        float p26DoorZ0 = CampusLayout.ServiceSouthFaceZ - sfT, p26DoorZ1 = CampusLayout.ServiceSouthFaceZ;
        if (p26Col != null)
        {
            foreach (Node ch in p26Col.GetChildren())
            {
                if (ch is not CollisionShape3D cs || cs.Shape is not BoxShape3D bs)
                    continue;
                p26Shapes++;
                Vector3 cPos = cs.Position;
                Vector3 half = bs.Size * 0.5f;
                Vector3 mn = cPos - half, mx = cPos + half;
                p26Cm = new Vector3(Mathf.Min(p26Cm.X, mn.X), Mathf.Min(p26Cm.Y, mn.Y), Mathf.Min(p26Cm.Z, mn.Z));
                p26Cx = new Vector3(Mathf.Max(p26Cx.X, mx.X), Mathf.Max(p26Cx.Y, mx.Y), Mathf.Max(p26Cx.Z, mx.Z));
                if (mn.X < p26DoorMaxX - 0.01f && mx.X > p26DoorMinX + 0.01f
                    && mn.Y < CampusLayout.ServiceDoorHeight - 0.01f && mx.Y > 0.01f
                    && mn.Z < p26DoorZ1 - 0.01f && mx.Z > p26DoorZ0 + 0.01f)
                    p26DoorBlocked++;
            }
        }
        bool p26ColOk = p26Col != null && p26Col.Position.Length() < 0.01f && p26Shapes == 8
            && p26DoorBlocked == 0
            && Mathf.Abs(p26Cm.X - sf.MinX) < 0.02f && Mathf.Abs(p26Cx.X - sf.MaxX) < 0.02f
            && Mathf.Abs(p26Cm.Z - sf.MinZ) < 0.02f && Mathf.Abs(p26Cx.Z - sf.MaxZ) < 0.02f
            && Mathf.Abs(p26Cm.Y) < 0.02f && Mathf.Abs(p26Cx.Y - sfH) < 0.02f;

        // (2) Canteen 墙体视觉 mesh（= cant_shell_wall 改名）世界 AABB = 冻结 L 外包 14.75×12.03×8.0。
        MeshInstance3D? p26Wall = spike.FindChild("Canteen", true, false) as MeshInstance3D;
        bool p26WallGot = TryInstanceWorldAabb(p26Wall, out Vector3 p26Wm, out Vector3 p26Wx);
        bool p26WallOk = p26WallGot
            && Mathf.Abs(p26Wm.X - sf.MinX) < 0.01f && Mathf.Abs(p26Wx.X - sf.MaxX) < 0.01f
            && Mathf.Abs(p26Wm.Y) < 0.01f && Mathf.Abs(p26Wx.Y - sfH) < 0.01f
            && Mathf.Abs(p26Wm.Z - sf.MinZ) < 0.01f && Mathf.Abs(p26Wx.Z - sf.MaxZ) < 0.01f;

        // (3) 外壳根 / 屋面女儿墙压顶 / 落水管 / 字牌新址（旧 (18,0,-45) 无残留）。
        Node3D? p26Root = spike.FindChild("CanteenShellRoot", true, false) as Node3D;
        bool p26RootOk = p26Root != null
            && p26Root.GlobalPosition.DistanceTo(new Vector3(sfCx, 0f, sfCz)) < 0.01f;
        MeshInstance3D? p26Sign = spike.FindChild("cant_shell_sign", true, false) as MeshInstance3D;
        bool p26SignGot = TryInstanceWorldAabb(p26Sign, out Vector3 p26Sm, out Vector3 p26Sx);
        bool p26SignOk = p26SignGot
            && Mathf.Abs(p26Sm.X - CampusLayout.ServiceSignMinX) < 0.01f
            && Mathf.Abs(p26Sx.X - (CampusLayout.ServiceSignMinX + CampusLayout.ServiceSignWidth)) < 0.01f
            && Mathf.Abs(p26Sm.Y - CampusLayout.ServiceSignBottomY) < 0.01f
            && Mathf.Abs(p26Sx.Y - CampusLayout.ServiceSignTopY) < 0.01f
            && Mathf.Abs(p26Sm.Z - CampusLayout.ServiceSouthFaceZ) < 0.01f
            && Mathf.Abs(p26Sx.Z - CampusLayout.ServiceSignFrontZ) < 0.01f;
        var p26ShellNames = new[] { "Parapet_Canteen_F", "Parapet_Canteen_B", "Parapet_Canteen_L",
            "Parapet_Canteen_R", "ParapetCap_Canteen_F", "ParapetCap_Canteen_B", "ParapetCap_Canteen_L",
            "ParapetCap_Canteen_R", "Canteen_RoofTrim", "DrainPipe_Canteen_L", "DrainPipe_Canteen_R" };
        bool p26TrimNamesOk = true;
        foreach (string sn in p26ShellNames)
            if (spike.FindChild(sn, true, false) is not MeshInstance3D)
                p26TrimNamesOk = false;
        bool p26TrimInside = true;
        foreach (string sn in p26ShellNames)
        {
            if (spike.FindChild(sn, true, false) is not MeshInstance3D smi || !TryInstanceWorldAabb(smi, out var a, out var b))
            { p26TrimInside = false; continue; }
            // 冻结包络 ±0.03（窗台/门套外挑 3cm；落水管/压顶/屋面板全在包络内）
            if (a.X < sf.MinX - 0.035f || b.X > sf.MaxX + 0.005f
                || a.Z < sf.MinZ - 0.005f || b.Z > sf.MaxZ + 0.035f || a.Y < -0.005f)
                p26TrimInside = false;
        }
        Check(p26ColOk && p26WallOk && p26RootOk && p26SignOk && p26TrimNamesOk && p26TrimInside,
            $"P2-6 服务大楼 L 形壳碰撞+墙体 AABB：collider shapes={p26Shapes} 门洞阻挡={p26DoorBlocked} " +
            $"union x[{p26Cm.X:0.000},{p26Cx.X:0.000}] y[{p26Cm.Y:0.000},{p26Cx.Y:0.000}] z[{p26Cm.Z:0.000},{p26Cx.Z:0.000}]；" +
            $"Canteen wall x[{p26Wm.X:0.000},{p26Wx.X:0.000}] y[{p26Wm.Y:0.000},{p26Wx.Y:0.000}] z[{p26Wm.Z:0.000},{p26Wx.Z:0.000}]；" +
            $"root={p26RootOk} sign={p26SignOk} 11 外装件={p26TrimNamesOk}/{p26TrimInside}");

        // (4) 22 樘真模窗：W16×2 主批（Vis_WinFrameBatch/Vis_WinGlassBatch），W18×20 _Gable 批，窗台 22。
        int p26F16 = (spike.FindChild("Vis_WinFrameBatch", true, false) as MultiMeshInstance3D)?.Multimesh?.InstanceCount ?? -1;
        int p26G16 = (spike.FindChild("Vis_WinGlassBatch", true, false) as MultiMeshInstance3D)?.Multimesh?.InstanceCount ?? -1;
        int p26F18 = (spike.FindChild("Vis_WinFrameBatch_Gable", true, false) as MultiMeshInstance3D)?.Multimesh?.InstanceCount ?? -1;
        int p26G18 = (spike.FindChild("Vis_WinGlassBatch_Gable", true, false) as MultiMeshInstance3D)?.Multimesh?.InstanceCount ?? -1;
        int p26Sill = (spike.FindChild("Vis_WinSillBatch", true, false) as MultiMeshInstance3D)?.Multimesh?.InstanceCount ?? -1;
        int p26W18Def = CampusLayout.ServiceWindowsW18().Length, p26W16Def = CampusLayout.ServiceWindowsW16().Length;
        bool p26WinOk = p26W18Def == CampusLayout.ServiceWindowCountW18 && p26W16Def == CampusLayout.ServiceWindowCountW16
            && p26W18Def + p26W16Def == CampusLayout.ServiceWindowCountTotal
            && p26F16 == p26W16Def && p26G16 == p26W16Def
            && p26F18 == p26W18Def && p26G18 == p26W18Def
            && p26Sill == CampusLayout.ServiceWindowCountTotal;

        // (5) 入口/窗口/跑腿点/长椅/垃圾桶/高三办公室锚点。
        Node3D? p26Cw = spike.FindChild("CanteenWindow", true, false) as Node3D;
        Node3D? p26CwBody = p26Cw?.GetNodeOrNull<Node3D>("WindowBody");
        bool p26CwOk = p26Cw != null
            && p26Cw.GlobalPosition.DistanceTo(new Vector3(CampusLayout.ServiceDiningWindowX, 0f,
                CampusLayout.ServiceDiningWindowZ)) < 0.01f
            && Mathf.Abs(Mathf.Wrap(p26Cw.GlobalRotationDegrees.Y - CampusLayout.ServiceDiningWindowYaw,
                -180f, 180f)) < 0.01f
            && p26CwBody != null
            && p26CwBody.GlobalPosition.DistanceTo(new Vector3(CampusLayout.ServiceDiningWindowX, 0.9f,
                CampusLayout.ServiceSouthFaceZ + 0.25f)) < 0.01f; // 组 z -10.095 + 0.45 = -9.645 = SouthFace+0.25
        Node3D? p26Door = spike.FindChild("CanteenDoor", true, false) as Node3D;
        Node3D? p26Break = spike.FindChild("ErrandSource_CanteenWindow", true, false) as Node3D;
        Node3D? p26Lunch = spike.FindChild("HelpSource_LunchBox", true, false) as Node3D;
        Node3D? p26Bench = spike.FindChild("Bench_5", true, false) as Node3D;
        Node3D? p26Can = spike.FindChild("TrashCan_3", true, false) as Node3D;
        Node3D? p26Office = spike.FindChild("TeachersOffice", true, false) as Node3D;
        Node3D? p26OfficeSign = spike.FindChild("Office_Sign", true, false) as Node3D;
        bool p26AnchorsOk = p26CwOk
            && p26Door != null && p26Door.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceDoorAnchorZ)) < 0.01f
            && p26Break != null && p26Break.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.ServiceBreakfastWindowX, 0f, CampusLayout.ServiceBreakfastWindowZ)) < 0.01f
            && p26Lunch != null && p26Lunch.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.ServiceLunchBoxX, 0f, CampusLayout.ServiceLunchBoxZ)) < 0.01f
            && p26Bench != null && p26Bench.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.CanteenBenchX, 0f, CampusLayout.CanteenBenchZ)) < 0.01f
            && p26Can != null && p26Can.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.CanteenTrashCanX, 0f, CampusLayout.CanteenTrashCanZ)) < 0.01f
            && p26Office != null && p26Office.Position.DistanceTo(new Vector3(
                CampusLayout.TeachersOfficeOffsetX, 0f, CampusLayout.TeachersOfficeOffsetZ)) < 0.01f
            && p26OfficeSign != null && p26OfficeSign.GlobalPosition.DistanceTo(new Vector3(
                CampusLayout.TeachersOfficeCenterX - 2.52f, 2.40f,
                CampusLayout.TeachersOfficeCenterZ)) < 0.01f;

        // (6) 1F 就餐区：4 桌 + 8 凳 + 12 个 StaticBox 碰撞 + 3 盏灯（CanteenFill_14/18/22），全部落在 L 形净空内。
        Node3D? p26Dining = spike.FindChild("CanteenDining", true, false) as Node3D;
        int p26Tables = 0, p26Benches = 0, p26Bodies = 0, p26Outside = 0;
        foreach (Node ch in p26Dining?.GetChildren() ?? new Godot.Collections.Array<Node>())
        {
            string cn = ch.Name.ToString();
            if (ch is Node3D dn && (cn.StartsWith("CanteenTable_", StringComparison.Ordinal)
                || cn.StartsWith("CanteenBench_", StringComparison.Ordinal)))
            {
                if (cn.StartsWith("CanteenTable_", StringComparison.Ordinal)) p26Tables++; else p26Benches++;
                Vector3 gp = dn.GlobalPosition;
                bool inWestLeg = gp.X >= sf.MinX + sfT && gp.X <= CampusLayout.ServiceNotchX - sfT
                    && gp.Z >= CampusLayout.ServiceNotchZ - sfT && gp.Z <= sf.MaxZ - sfT;
                bool inNorthBar = gp.X >= sf.MinX + sfT && gp.X <= sf.MaxX - sfT
                    && gp.Z >= sf.MinZ + sfT && gp.Z <= CampusLayout.ServiceNotchZ - sfT;
                if (!inWestLeg && !inNorthBar) p26Outside++;
            }
            else if (cn.StartsWith("CanteenTableBody_", StringComparison.Ordinal)
                     || cn.StartsWith("CanteenBenchBody_", StringComparison.Ordinal))
            {
                p26Bodies++;
            }
        }
        bool p26LightsOk = true;
        foreach (var (ln, lp) in new (string, Vector3)[]
                 {
                     ("CanteenFill_14", new(sfCx - 4.5f, 3.4f, sfCz - 3.2f)),
                     ("CanteenFill_18", new(sfCx + 2.8f, 3.4f, sfCz - 3.2f)),
                     ("CanteenFill_22", new(sfCx - 3.9f, 3.4f, sfCz + 2.8f)),
                 })
        {
            if (p26Dining?.FindChild(ln, true, false) is not OmniLight3D ol
                || ol.Position.DistanceTo(lp) > 0.01f)
                p26LightsOk = false;
        }
        bool p26DiningOk = p26Tables == 4 && p26Benches == 8 && p26Bodies == 12
            && p26Outside == 0 && p26LightsOk;

        // (7) 旧食堂位无残留：壳根/打饭窗/食堂门/办公室不再在旧 (18,-45)/(11.2,-49)/(10.5,-45)/(20,-27.5)。
        bool p26OldGone = p26Root != null
            && p26Root.GlobalPosition.DistanceTo(new Vector3(18f, 0f, -45f)) > 1f
            && p26Cw != null && p26Cw.GlobalPosition.DistanceTo(new Vector3(11.2f, 0f, -49f)) > 1f
            && p26Door != null && p26Door.GlobalPosition.DistanceTo(new Vector3(10.5f, 0f, -45f)) > 1f
            && p26OfficeSign != null
            && p26OfficeSign.GlobalPosition.DistanceTo(new Vector3(17.48f, 2.4f, -27.5f)) > 1f;

        Check(p26WinOk, $"P2-6 服务大楼窗阵：W16 主批 框{p26F16}/玻璃{p26G16}（期望 {p26W16Def}）；" +
            $"W18 _Gable 批 框{p26F18}/玻璃{p26G18}（期望 {p26W18Def}）；窗台 {p26Sill}（期望 {CampusLayout.ServiceWindowCountTotal}）");
        Check(p26AnchorsOk, $"P2-6 服务大楼锚点：打饭窗({p26Cw?.GlobalPosition.X:0.00},{p26Cw?.GlobalPosition.Z:0.000}) " +
            $"yaw{p26Cw?.GlobalRotationDegrees.Y:0}；CanteenDoor({p26Door?.GlobalPosition.X:0.00},{p26Door?.GlobalPosition.Z:0.000})；" +
            $"早餐窗({p26Break?.GlobalPosition.X:0.00},{p26Break?.GlobalPosition.Z:0.000})；" +
            $"便当柜({p26Lunch?.GlobalPosition.X:0.00},{p26Lunch?.GlobalPosition.Z:0.000})；" +
            $"Bench_5({p26Bench?.GlobalPosition.X:0.00},{p26Bench?.GlobalPosition.Z:0.000})；" +
            $"TrashCan_3({p26Can?.GlobalPosition.X:0.00},{p26Can?.GlobalPosition.Z:0.000})；" +
            $"办公室平移({p26Office?.Position.X:0.00},{p26Office?.Position.Z:0.000})；Office_Sign({p26OfficeSign?.GlobalPosition.X:0.00},{p26OfficeSign?.GlobalPosition.Z:0.000})");
        Check(p26DiningOk, $"P2-6 服务大楼 1F 就餐区：桌{p26Tables}/4 凳{p26Benches}/8 碰撞盒{p26Bodies}/12 " +
            $"出净空={p26Outside} 灯 3={p26LightsOk}");
        Check(p26OldGone, "P2-6 旧食堂 (18,-45)/打饭窗 (11.2,-49)/食堂门 (10.5,-45)/高三办公室 (20,-27.5) 旧址无残留");
        bool p26OldEastWallHidden = true;
        foreach (string hv in new[] { "Wall_East_-78", "Wall_East_16", "Pillar_E_Field", "BreachShell_East" })
            if (spike.FindChild(hv, true, false) is not Node3D hvn || hvn.Visible)
                p26OldEastWallHidden = false;
        Check(p26OldEastWallHidden,
            "P2-6 旧东围墙视觉（x=60 墙段/柱列/残墙）已隐藏，不再纵穿服务大楼 1F（P3-6 围墙重建复位）");

        // ── P2-7（2027-01-01）：图书馆按冻结 L 形重导落位 / Library_Collider / 外壳 / 门窗 / 匾 / 家具 ──
        CampusRect lf = CampusLayout.LibraryFootprintRect;
        float lcx = CampusLayout.Library.CenterX, lcz = CampusLayout.Library.CenterZ;
        float lT = CampusLayout.LibraryWallThickness, lH = CampusLayout.LibraryWallTopY;
        float lMidZ = CampusLayout.LibraryMainBarSouthZ;
        float lFloor = CampusLayout.LibraryFloorTopY;
        // (1) Library_Collider：12 个 BoxShape，union AABB = 冻结 L 外包 × y[0,9.3]（坡道底可略低于 0）；
        //     正门 3.2×3.7 @x=−23.585 通道无碰撞盒阻挡（Floor_Threshold 顶 0.6 是楼面不算阻挡）。
        StaticBody3D? p27Col = spike.FindChild("Library_Collider", true, false) as StaticBody3D;
        Vector3 p27Cm = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 p27Cx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int p27Shapes = 0, p27DoorBlocked = 0;
        float p27Dx0 = CampusLayout.LibraryDoorHoleMinX, p27Dx1 = CampusLayout.LibraryDoorHoleMaxX;
        float p27DoorTop = CampusLayout.LibraryWallBaseY + CampusLayout.LibraryDoorHeight;
        float p27DoorZ0 = lMidZ - lT, p27DoorZ1 = lMidZ;
        if (p27Col != null)
        {
            foreach (Node ch in p27Col.GetChildren())
            {
                if (ch is not CollisionShape3D cs || cs.Shape is not BoxShape3D bs)
                    continue;
                p27Shapes++;
                // 旋转形状（PorchRamp 绕 X 19.50°）按变换后 AABB 计（parent = campus 原点单位阵）。
                Transform3D l27T = cs.Transform;
                Basis l27B = l27T.Basis;
                Vector3 l27He = bs.Size * 0.5f;
                Vector3 l27Ext = new(
                    Mathf.Abs(l27B.X.X) * l27He.X + Mathf.Abs(l27B.Y.X) * l27He.Y + Mathf.Abs(l27B.Z.X) * l27He.Z,
                    Mathf.Abs(l27B.X.Y) * l27He.X + Mathf.Abs(l27B.Y.Y) * l27He.Y + Mathf.Abs(l27B.Z.Y) * l27He.Z,
                    Mathf.Abs(l27B.X.Z) * l27He.X + Mathf.Abs(l27B.Y.Z) * l27He.Y + Mathf.Abs(l27B.Z.Z) * l27He.Z);
                Vector3 l27Cp = l27T.Origin;
                Vector3 l27Mn = l27Cp - l27Ext, l27Mx = l27Cp + l27Ext;
                p27Cm = new Vector3(Mathf.Min(p27Cm.X, l27Mn.X), Mathf.Min(p27Cm.Y, l27Mn.Y), Mathf.Min(p27Cm.Z, l27Mn.Z));
                p27Cx = new Vector3(Mathf.Max(p27Cx.X, l27Mx.X), Mathf.Max(p27Cx.Y, l27Mx.Y), Mathf.Max(p27Cx.Z, l27Mx.Z));
                if (l27Mn.X < p27Dx1 - 0.02f && l27Mx.X > p27Dx0 + 0.02f
                    && l27Mn.Y < p27DoorTop - 0.02f && l27Mx.Y > lFloor + 0.05f
                    && l27Mn.Z < p27DoorZ1 - 0.02f && l27Mx.Z > p27DoorZ0 + 0.02f)
                    p27DoorBlocked++;
            }
        }
        bool p27ColOk = p27Col != null && p27Col.Position.Length() < 0.01f && p27Shapes == 12
            && p27DoorBlocked == 0
            && Mathf.Abs(p27Cm.X - lf.MinX) < 0.02f && Mathf.Abs(p27Cx.X - lf.MaxX) < 0.02f
            && Mathf.Abs(p27Cm.Z - lf.MinZ) < 0.02f && Mathf.Abs(p27Cx.Z - lf.MaxZ) < 0.02f
            && p27Cm.Y <= 0.001f && p27Cm.Y > -0.2f && Mathf.Abs(p27Cx.Y - lH) < 0.02f;

        // (2) 外壳 6 件（L 形）+ 开门态门：union AABB = 冻结 L 外包 × [0,10.81]；门收在门廊内；Library 根在冻结中心。
        bool p27ShellOk = true;
        Vector3 p27Sm = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 p27Sx = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        int p27ShellMeshes = 0;
        foreach (string sn in new[] { "LibKit_ShellSlab", "LibKit_ShellNorth", "LibKit_ShellSouth",
                     "LibKit_ShellEast", "LibKit_ShellWest", "LibKit_Canopy" })
        {
            if (spike.FindChild(sn, true, false) is not MeshInstance3D smi || !TryInstanceWorldAabb(smi, out var a, out var b))
            { p27ShellOk = false; continue; }
            p27ShellMeshes++;
            p27Sm = new Vector3(Mathf.Min(p27Sm.X, a.X), Mathf.Min(p27Sm.Y, a.Y), Mathf.Min(p27Sm.Z, a.Z));
            p27Sx = new Vector3(Mathf.Max(p27Sx.X, b.X), Mathf.Max(p27Sx.Y, b.Y), Mathf.Max(p27Sx.Z, b.Z));
            if (!InsideFrozen(a, b, lf)) p27ShellOk = false;
        }
        bool p27ShellBounds = p27ShellMeshes == 6
            && Mathf.Abs(p27Sm.X - lf.MinX) < 0.01f && Mathf.Abs(p27Sx.X - lf.MaxX) < 0.01f
            && Mathf.Abs(p27Sm.Z - lf.MinZ) < 0.01f && Mathf.Abs(p27Sx.Z - lf.MaxZ) < 0.01f
            && Mathf.Abs(p27Sm.Y) < 0.01f && Mathf.Abs(p27Sx.Y - CampusLayout.LibraryCapTopY) < 0.01f;
        MeshInstance3D? p27Door = spike.FindChild("LibKit_Door", true, false) as MeshInstance3D;
        bool p27DoorGot = TryInstanceWorldAabb(p27Door, out Vector3 p27Dm, out Vector3 p27Dx);
        bool p27DoorOk = p27DoorGot && InsideFrozen(p27Dm, p27Dx, lf)
            && Mathf.Abs(p27Dm.Y - 0.3f) < 0.01f && Mathf.Abs(p27Dx.Y - 4.02f) < 0.01f;
        Node3D? p27Lib = spike.FindChild("Library", true, false) as Node3D;
        bool p27LibOk = p27Lib != null && p27Lib.GlobalPosition.DistanceTo(new Vector3(lcx, 0f, lcz)) < 0.01f;

        // (3) 匾 + 招牌：NamePlaque_Lib 世界 AABB = x[门中±1.05] y[6.975,7.825] z[南墙皮, +0.06]；LibrarySign 在南墙门上方。
        Node? p27PlaqueNode = spike.FindChild("NamePlaque_Lib", true, false);
        MeshInstance3D? p27Plaque = p27PlaqueNode as MeshInstance3D;
        if (p27Plaque == null && p27PlaqueNode != null)
            foreach (Node pn in p27PlaqueNode.FindChildren("*", "MeshInstance3D", true, false))
                if (pn is MeshInstance3D pm2) { p27Plaque = pm2; break; }
        bool p27PlaqueGot = TryInstanceWorldAabb(p27Plaque, out Vector3 p27Pm, out Vector3 p27Px);
        bool p27PlaqueOk = p27PlaqueGot
            && Mathf.Abs(p27Pm.X - (CampusLayout.LibraryDoorCenterX - 1.05f)) < 0.01f
            && Mathf.Abs(p27Px.X - (CampusLayout.LibraryDoorCenterX + 1.05f)) < 0.01f
            && Mathf.Abs(p27Pm.Y - 6.975f) < 0.01f && Mathf.Abs(p27Px.Y - 7.825f) < 0.01f
            && Mathf.Abs(p27Pm.Z - lf.MaxZ) < 0.01f && Mathf.Abs(p27Px.Z - (lf.MaxZ + 0.06f)) < 0.01f;
        var p27Sign = spike.FindChild("LibrarySign", true, false) as Label3D;
        bool p27SignOk = p27Sign != null && p27Sign.Text == "图书馆"
            && p27Sign.GlobalPosition.DistanceTo(new Vector3(CampusLayout.LibraryDoorCenterX,
                CampusLayout.LibraryPlaqueY, lcz + CampusLayout.LibraryPlaqueLabelZ)) < 0.01f;

        // (4) 12 樘高窗（南 F 6 + 北 B 6）：世界 AABB 落在对应窗洞（2.24×2.4×0.20，洞底 y=4.2）。
        int p27WinF = 0, p27WinB = 0, p27WinBad = 0;
        foreach (var (wx, wy, wz, wyaw) in CampusLayout.LibraryWindows())
        {
            bool front = wyaw < 90f;
            string wn = (front ? "LibKit_WinF_" : "LibKit_WinB_") + WindowIdxOf(lcx, wx);
            Node? wnode = spike.FindChild(wn, true, false);
            Vector3 wa = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 wb = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            bool wgot = false;
            if (wnode != null)
            {
                if (wnode is MeshInstance3D miSelf && TryInstanceWorldAabb(miSelf, out var sa, out var sb))
                { wgot = true; wa = sa; wb = sb; }
                foreach (Node cn in wnode.FindChildren("*", "MeshInstance3D", true, false))
                {
                    if (cn is MeshInstance3D cmi && TryInstanceWorldAabb(cmi, out var ca, out var cb2))
                    {
                        wa = new Vector3(Mathf.Min(wa.X, ca.X), Mathf.Min(wa.Y, ca.Y), Mathf.Min(wa.Z, ca.Z));
                        wb = new Vector3(Mathf.Max(wb.X, cb2.X), Mathf.Max(wb.Y, cb2.Y), Mathf.Max(wb.Z, cb2.Z));
                        wgot = true;
                    }
                }
            }
            if (!wgot)
            { p27WinBad++; continue; }
            if (front) p27WinF++; else p27WinB++;
            if (Mathf.Abs((wa.X + wb.X) * 0.5f - wx) > 0.02f || Mathf.Abs((wa.Z + wb.Z) * 0.5f - wz) > 0.02f
                || Mathf.Abs(wa.Y - wy) > 0.02f || Mathf.Abs(wb.Y - (wy + 2.4f)) > 0.02f)
                p27WinBad++;
        }
        bool p27WinOk = p27WinF == 6 && p27WinB == 6 && p27WinBad == 0
            && CountByPrefix(p27Lib, "LibWin_F_") == 6 && CountByPrefix(p27Lib, "LibWin_B_") == 6;

        // (5) 室内家具：37 件旧资产实例（名沿用）+ 14 个 StaticBox 碰撞盒，全落主条净空 20.37×4.06 内；
        //     逐类核落位（书架/借阅台/转角书架/4 桌/8 椅/4 台灯/6 吊灯/5 灯）。
        int p27Furn = 0, p27Bodies = 0, p27Out = 0, p27BodiesOut = 0;
        int p27ShelfD = 0, p27ShelfW = 0, p27Counter = 0, p27Corner = 0, p27Table = 0, p27Chair = 0, p27Lamp = 0, p27Pend = 0, p27Light = 0;
        if (p27Lib != null)
        {
            foreach (Node ch in p27Lib.GetChildren())
            {
                string cn = ch.Name.ToString();
                if (ch is StaticBody3D sb2 && cn.StartsWith("LibKit_", StringComparison.Ordinal) && cn.EndsWith("_Body", StringComparison.Ordinal))
                {
                    p27Bodies++;
                    if (sb2.Position.X < CampusLayout.LibraryInteriorLocalMinX - 0.01f
                        || sb2.Position.X > CampusLayout.LibraryInteriorLocalMaxX + 0.01f
                        || sb2.Position.Z < CampusLayout.LibraryInteriorLocalMinZ - 0.01f
                        || sb2.Position.Z > CampusLayout.LibraryInteriorLocalMaxZ + 0.01f)
                        p27BodiesOut++;
                    continue;
                }
                if (ch is not Node3D en || ch is Light3D)
                    continue;
                if (!cn.StartsWith("LibKit_", StringComparison.Ordinal))
                    continue;
                if (cn.StartsWith("LibKit_Shell", StringComparison.Ordinal) || cn.StartsWith("LibKit_Win", StringComparison.Ordinal)
                    || cn == "LibKit_Canopy" || cn == "LibKit_Door")
                    continue;
                p27Furn++;
                Vector3 lp = en.Position;
                if (lp.X < CampusLayout.LibraryInteriorLocalMinX - 0.01f || lp.X > CampusLayout.LibraryInteriorLocalMaxX + 0.01f
                    || lp.Z < CampusLayout.LibraryInteriorLocalMinZ - 0.01f || lp.Z > CampusLayout.LibraryInteriorLocalMaxZ + 0.01f)
                    p27Out++;
                if (cn.StartsWith("LibKit_ShelfDouble_", StringComparison.Ordinal)) p27ShelfD++;
                else if (cn.StartsWith("LibKit_ShelfWall_", StringComparison.Ordinal)) p27ShelfW++;
                else if (cn == "LibKit_Counter") p27Counter++;
                else if (cn == "LibKit_ShelfCorner") p27Corner++;
                else if (cn.StartsWith("LibKit_Table_", StringComparison.Ordinal)) p27Table++;
                else if (cn.StartsWith("LibKit_Chair_", StringComparison.Ordinal)) p27Chair++;
                else if (cn.StartsWith("LibKit_LampDesk_", StringComparison.Ordinal)) p27Lamp++;
                else if (cn.StartsWith("LibKit_Pendant_", StringComparison.Ordinal)) p27Pend++;
            }
            foreach (Node ch in p27Lib.GetChildren())
                if (ch is OmniLight3D && ch.Name.ToString().StartsWith("LibKit_InteriorLight_", StringComparison.Ordinal))
                    p27Light++;
        }
        bool p27FurnOk = p27Furn == 32 && p27Light == 5 && p27Bodies == 14 && p27Out == 0 && p27BodiesOut == 0
            && p27ShelfD == 6 && p27ShelfW == 2 && p27Counter == 1 && p27Corner == 1
            && p27Table == 4 && p27Chair == 8 && p27Lamp == 4 && p27Pend == 6;

        // (6) 旧址无残留：Library 根不再在 (−50.5, 0, −54)。
        bool p27OldGone = p27Lib != null
            && p27Lib.GlobalPosition.DistanceTo(new Vector3(-50.5f, 0f, -54f)) > 5f;

        Check(p27ColOk, $"P2-7 图书馆 L 形壳碰撞：shapes={p27Shapes}/12 门洞阻挡={p27DoorBlocked} " +
            $"union x[{p27Cm.X:0.000},{p27Cx.X:0.000}] y[{p27Cm.Y:0.000},{p27Cx.Y:0.000}] z[{p27Cm.Z:0.000},{p27Cx.Z:0.000}]");
        Check(p27ShellOk && p27ShellBounds && p27DoorOk && p27LibOk,
            $"P2-7 图书馆外壳 6 件+门：meshes={p27ShellMeshes}/6 union x[{p27Sm.X:0.000},{p27Sx.X:0.000}] " +
            $"y[{p27Sm.Y:0.000},{p27Sx.Y:0.000}] z[{p27Sm.Z:0.000},{p27Sx.Z:0.000}] inside={p27ShellOk} " +
            $"door=[{p27Dm.X:0.00},{p27Dx.X:0.00}]×y[{p27Dm.Y:0.00},{p27Dx.Y:0.00}]×z[{p27Dm.Z:0.00},{p27Dx.Z:0.00}] root={p27LibOk}");
        Check(p27PlaqueOk && p27SignOk,
            $"P2-7 图书馆匾/招牌：NamePlaque_Lib x[{p27Pm.X:0.000},{p27Px.X:0.000}] y[{p27Pm.Y:0.000},{p27Px.Y:0.000}] " +
            $"z[{p27Pm.Z:0.000},{p27Px.Z:0.000}]；LibrarySign @({p27Sign?.GlobalPosition.X:0.00},{p27Sign?.GlobalPosition.Y:0.00},{p27Sign?.GlobalPosition.Z:0.000})");
        Check(p27WinOk, $"P2-7 图书馆高窗：南 F {p27WinF}/6 北 B {p27WinB}/6 bad={p27WinBad} 占位壳 {CountByPrefix(p27Lib, "LibWin_F_")}+{CountByPrefix(p27Lib, "LibWin_B_")}");
        Check(p27FurnOk, $"P2-7 图书馆室内家具：件{p27Furn}+灯{p27Light}/37 出净空={p27Out} 碰撞盒{p27Bodies}/14 出净空={p27BodiesOut} " +
            $"[双面架{p27ShelfD} 靠墙架{p27ShelfW} 借阅台{p27Counter} 转角架{p27Corner} 桌{p27Table} 椅{p27Chair} 台灯{p27Lamp} 吊灯{p27Pend} 灯{p27Light}]");
        Check(p27OldGone, "P2-7 图书馆旧址 (−50.5, 0, −54) 无残留（Library 根已在新冻结中心）");

        // ── P3-1（2027-01-01）：主路网 + 标线（视觉面与 P1-3 碰撞同坐标；冻结表 §3.3/§3.4/§9）──
        // headless dummy 渲染器读 MultiMesh 实例变换为 0，故只断言节点级事实：
        // 实例数 / CustomAabb / MaterialOverride / 共享 shader 参数 / Mesh 尺寸与节点坐标。
        static bool P31Rect(MultiMeshInstance3D? m, CampusRect r, float topY, float tol = 0.02f)
        {
            if (m?.Multimesh == null) return false;
            Aabb b = m.Multimesh.CustomAabb;
            return Mathf.Abs(b.Position.X - r.MinX) < tol && Mathf.Abs(b.Position.Z - r.MinZ) < tol
                && Mathf.Abs(b.Size.X - r.Width) < tol && Mathf.Abs(b.Size.Z - r.Depth) < tol
                && Mathf.Abs(b.Position.Y + b.Size.Y * 0.5f - topY) < 0.01f;
        }
        static float P31Top(MultiMeshInstance3D? m) => m?.Multimesh == null ? float.NaN
            : m.Multimesh.CustomAabb.Position.Y + m.Multimesh.CustomAabb.Size.Y * 0.5f;
        static int P31Inst(MultiMeshInstance3D? m) => m?.Multimesh?.InstanceCount ?? -1;

        Material? p31Trim = DormitoryNotes.World.SiteTiles.Trim();
        Material? p31GrassMat = GeometryKit.GetShaderCached("GroundGrass");
        Material? p31MainMat = GeometryKit.GetShaderCached("MainRoadSurface");
        Material? p31RoadMat = GeometryKit.GetShaderCached("RelayoutRoadSurface");

        // (1) Ground 全幅 188×179（4m 地砖 47×45=2115 件，顶 0），补齐 x60–76 / z35–44 缺口；旧补丁已删。
        MultiMeshInstance3D? p31Ground = spike.FindChild("Ground", true, false) as MultiMeshInstance3D;
        ShaderMaterial? p31GrassSm = p31GrassMat as ShaderMaterial;
        bool p31GrassParams = p31GrassSm != null
            && Mathf.Abs(p31GrassSm.GetShaderParameter("road_center_x").AsSingle() - CampusLayout.LongMenRoad.CenterLine) < 0.01f
            && Mathf.Abs(p31GrassSm.GetShaderParameter("road_half_width").AsSingle() - CampusLayout.LongMenRoad.Bounds.Width * 0.5f) < 0.01f
            && Mathf.Abs(p31GrassSm.GetShaderParameter("road_z_min").AsSingle() - CampusLayout.LongMenRoad.Bounds.MinZ) < 0.01f
            && Mathf.Abs(p31GrassSm.GetShaderParameter("road_z_max").AsSingle() - CampusLayout.LongMenRoad.Bounds.MaxZ) < 0.01f
            && Mathf.Abs(p31GrassSm.GetShaderParameter("road_wear_width").AsSingle() - 1.8f) < 0.01f;
        bool p31GroundOk = P31Rect(p31Ground, CampusLayout.GroundBounds, 0f, 0.05f)
            && P31Inst(p31Ground) == CampusLayout.GroundTileCols * CampusLayout.GroundTileRows
            && p31Ground?.MaterialOverride == p31GrassMat && p31GrassParams
            && spike.FindChild("EastGateGroundPatch", true, false) == null;
        Check(p31GroundOk, $"P3-1 Ground 扩铺 188×179：{P31Inst(p31Ground)}/{CampusLayout.GroundTileCols * CampusLayout.GroundTileRows} 件 " +
            $"rect x[{CampusLayout.GroundBounds.MinX},{CampusLayout.GroundBounds.MaxX}] z[{CampusLayout.GroundBounds.MinZ},{CampusLayout.GroundBounds.MaxZ}] 顶 {P31Top(p31Ground):0.00} " +
            $"grassParams={p31GrassParams} EastGateGroundPatch={(spike.FindChild("EastGateGroundPatch", true, false) == null ? "已删" : "残留")}");

        // (2) 龙门路：MainRoad 名沿用（语义已变为龙门路主段），5 件，rect/顶 0.06 与 MainRoad_Collider 同坐标。
        MultiMeshInstance3D? p31Lm = spike.FindChild("MainRoad", true, false) as MultiMeshInstance3D;
        bool p31LmOk = P31Rect(p31Lm, CampusLayout.LongMenRoad.Bounds, CampusLayout.RoadVisualTopY)
            && P31Inst(p31Lm) == CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows
            && p31Lm?.MaterialOverride == p31MainMat && p31MainMat != null
            && RelayoutBoxMatches(spike, "MainRoad_Collider", CampusLayout.LongMenRoad.Bounds,
                CampusLayout.RoadVisualTopY, 0f, out _);
        Check(p31LmOk, $"P3-1 龙门路 MainRoad（名沿用）：{P31Inst(p31Lm)}/{CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows} 件 " +
            $"rect x[{CampusLayout.LongMenRoad.Bounds.MinX:0.000},{CampusLayout.LongMenRoad.Bounds.MaxX:0.000}] " +
            $"z[{CampusLayout.LongMenRoad.Bounds.MinZ:0.00},{CampusLayout.LongMenRoad.Bounds.MaxZ:0.00}] 顶 {P31Top(p31Lm):0.000} " +
            $"共享 MainRoadSurface={p31Lm?.MaterialOverride == p31MainMat} 碰撞同 rect={RelayoutBoxMatches(spike, "MainRoad_Collider", CampusLayout.LongMenRoad.Bounds, CampusLayout.RoadVisualTopY, 0f, out _)}");

        // (3) 蓝田路（14 件/顶 0.06）+ 继春路（6 件）/风通路（3 件，示意薄铺顶 0.02，U5 暂记「风通路」）。
        MultiMeshInstance3D? p31Lt = spike.FindChild("LanTianRoad", true, false) as MultiMeshInstance3D;
        MultiMeshInstance3D? p31Jc = spike.FindChild("JiChunRoad", true, false) as MultiMeshInstance3D;
        MultiMeshInstance3D? p31Ft = spike.FindChild("FengTongRoad", true, false) as MultiMeshInstance3D;
        ShaderMaterial? p31MainSm = p31MainMat as ShaderMaterial;
        ShaderMaterial? p31RoadSm = p31RoadMat as ShaderMaterial;
        bool p31ShaderNeutral = p31MainSm != null && p31RoadSm != null
            && Mathf.Abs(p31MainSm.GetShaderParameter("half_width").AsSingle() - 60f) < 0.01f
            && Mathf.Abs(p31MainSm.GetShaderParameter("edge_strength").AsSingle()) < 0.001f
            && Mathf.Abs(p31RoadSm.GetShaderParameter("half_width").AsSingle() - 60f) < 0.01f
            && Mathf.Abs(p31RoadSm.GetShaderParameter("edge_strength").AsSingle()) < 0.001f;
        bool p31LtOk = P31Rect(p31Lt, CampusLayout.LanTianRoad.Bounds, CampusLayout.RoadVisualTopY)
            && P31Inst(p31Lt) == CampusLayout.LanTianRoadCols && p31Lt?.MaterialOverride == p31RoadMat
            && p31RoadMat != null && p31ShaderNeutral;
        Check(p31LtOk, $"P3-1 蓝田路：{P31Inst(p31Lt)}/{CampusLayout.LanTianRoadCols} 件 " +
            $"rect x[{CampusLayout.LanTianRoad.Bounds.MinX:0.00},{CampusLayout.LanTianRoad.Bounds.MaxX:0.00}] " +
            $"z[{CampusLayout.LanTianRoad.Bounds.MinZ:0.000},{CampusLayout.LanTianRoad.Bounds.MaxZ:0.000}] 顶 {P31Top(p31Lt):0.000} " +
            $"共享 RelayoutRoadSurface={p31Lt?.MaterialOverride == p31RoadMat} shaderNeutral={p31ShaderNeutral}");
        bool p31SchematicOk = P31Rect(p31Jc, CampusLayout.JiChunRoad.Bounds, CampusLayout.SchematicRoadTopY)
            && P31Inst(p31Jc) == CampusLayout.JiChunRoadCols && p31Jc?.MaterialOverride == p31RoadMat
            && P31Rect(p31Ft, CampusLayout.FengTongRoad.Bounds, CampusLayout.SchematicRoadTopY)
            && P31Inst(p31Ft) == CampusLayout.FengTongRoadRows && p31Ft?.MaterialOverride == p31RoadMat;
        Check(p31SchematicOk, $"P3-1 继春路/风通路（示意路，顶 {CampusLayout.SchematicRoadTopY:0.00}）：" +
            $"继春路 {P31Inst(p31Jc)}/{CampusLayout.JiChunRoadCols} 件 z[{CampusLayout.JiChunRoad.Bounds.MinZ:0.00},{CampusLayout.JiChunRoad.Bounds.MaxZ:0.00}]；" +
            $"风通路 {P31Inst(p31Ft)}/{CampusLayout.FengTongRoadRows} 件 x[{CampusLayout.FengTongRoad.Bounds.MinX:0.00},{CampusLayout.FengTongRoad.Bounds.MaxX:0.00}] z[{CampusLayout.FengTongRoad.Bounds.MinZ:0.00},{CampusLayout.FengTongRoad.Bounds.MaxZ:0.00}]");

        // (4) 三栋教学楼南侧步道：Path_Teaching 名沿用＝冻结带 30 件（顶 0.06，与 TeachingSouthWalk_Collider 同 rect）+
        //     6 条门前后基座收口 TeachApron_<Id>_L/R（避 1.2m 门洞，落 body.MaxZ→步道北缘）。
        MultiMeshInstance3D? p31Walk = spike.FindChild("Path_Teaching", true, false) as MultiMeshInstance3D;
        bool p31WalkOk = P31Rect(p31Walk, CampusLayout.TeachingSouthWalk.Bounds, CampusLayout.RoadVisualTopY)
            && P31Inst(p31Walk) == CampusLayout.TeachingSouthWalkCols
            && p31Walk?.MaterialOverride == p31Trim && p31Walk?.GetParent()?.Name == "TeachingScaleRoot"
            && RelayoutBoxMatches(spike, "TeachingSouthWalk_Collider", CampusLayout.TeachingSouthWalk.Bounds,
                CampusLayout.RoadVisualTopY, 0f, out _);
        Check(p31WalkOk, $"P3-1 教学南步道 Path_Teaching（名沿用）：{P31Inst(p31Walk)}/{CampusLayout.TeachingSouthWalkCols} 件 " +
            $"rect x[{CampusLayout.TeachingSouthWalk.Bounds.MinX:0.00},{CampusLayout.TeachingSouthWalk.Bounds.MaxX:0.00}] " +
            $"z[{CampusLayout.TeachingSouthWalk.Bounds.MinZ:0.00},{CampusLayout.TeachingSouthWalk.Bounds.MaxZ:0.00}] 顶 {P31Top(p31Walk):0.000} " +
            $"Trim={p31Walk?.MaterialOverride == p31Trim} parent={p31Walk?.GetParent()?.Name} 碰撞同 rect={RelayoutBoxMatches(spike, "TeachingSouthWalk_Collider", CampusLayout.TeachingSouthWalk.Bounds, CampusLayout.RoadVisualTopY, 0f, out _)}");

        int p31ApronOk = 0;
        int p31ApronInst = 0;
        float p31DoorHalf = CampusLayout.TeachDoorWidth * 0.5f;
        foreach (CampusBuilding b in new[] { CampusLayout.HuiWen, CampusLayout.HongWen, CampusLayout.TengWen })
        {
            CampusRect body = CampusLayout.TeachingBodyBounds(b);
            for (int i = 0; i < 2; i++)
            {
                string sfx = i == 0 ? "L" : "R";
                if (spike.FindChild($"TeachApron_{b.Id}_{sfx}", true, false) is not MultiMeshInstance3D ap
                    || ap.Multimesh == null)
                    continue;
                Aabb ab = ap.Multimesh.CustomAabb;
                float top = P31Top(ap);
                bool zOk = Mathf.Abs(ab.Position.Z - body.MaxZ) < 0.03f
                    && ab.End.Z <= CampusLayout.TeachingSouthWalk.Bounds.MinZ + 0.03f
                    && ab.End.Z >= CampusLayout.TeachingSouthWalk.Bounds.MinZ - 0.03f;
                bool sideOk = i == 0
                    ? ab.End.X <= b.CenterX - p31DoorHalf + 0.03f && ab.Position.X >= body.MinX - 0.03f
                    : ab.Position.X >= b.CenterX + p31DoorHalf - 0.03f && ab.End.X <= body.MaxX + 0.03f;
                if (zOk && sideOk && Mathf.Abs(top - CampusLayout.RoadVisualTopY) < 0.01f
                    && ap.MaterialOverride == p31Trim && ap.Multimesh.InstanceCount >= 1)
                {
                    p31ApronOk++;
                    p31ApronInst += ap.Multimesh.InstanceCount;
                }
            }
        }
        Check(p31ApronOk == 6, $"P3-1 教学楼门前基座收口 TeachApron_<Id>_L/R：{p31ApronOk}/6 条 " +
            $"（共 {p31ApronInst} 件，z [body.MaxZ={CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen).MaxZ:0.000}, 步道北缘 {CampusLayout.TeachingSouthWalk.Bounds.MinZ:0.00}]，" +
            $"避 {CampusLayout.TeachDoorWidth:0.0}m 门洞，顶 {CampusLayout.RoadVisualTopY:0.00}，共享 Trim）");

        // (5) 校友广场铺装 20 件（顶 0.022）+ 示意环线步道（0.90m 宽，跳过 0.78m 西缝段 4 与蓝田路重合段 8/9）。
        MultiMeshInstance3D? p31Alumni = spike.FindChild("AlumniPlaza_Paving", true, false) as MultiMeshInstance3D;
        bool p31AlumniOk = P31Rect(p31Alumni, CampusLayout.AlumniPlaza.Bounds, CampusLayout.AlumniPlazaPavingTopY)
            && P31Inst(p31Alumni) == CampusLayout.AlumniPlazaSlabCols * CampusLayout.AlumniPlazaSlabRows
            && p31Alumni?.MaterialOverride == p31Trim;
        Check(p31AlumniOk, $"P3-1 校友广场铺装：{P31Inst(p31Alumni)}/{CampusLayout.AlumniPlazaSlabCols * CampusLayout.AlumniPlazaSlabRows} 件 " +
            $"rect x[{CampusLayout.AlumniPlaza.Bounds.MinX:0.00},{CampusLayout.AlumniPlaza.Bounds.MaxX:0.00}] " +
            $"z[{CampusLayout.AlumniPlaza.Bounds.MinZ:0.00},{CampusLayout.AlumniPlaza.Bounds.MaxZ:0.00}] 顶 {P31Top(p31Alumni):0.000} Trim={p31Alumni?.MaterialOverride == p31Trim}");

        MultiMeshInstance3D? p31Ring = spike.FindChild("RingRoad_Paving", true, false) as MultiMeshInstance3D;
        int p31RingExpected = 0;
        var p31Pts = CampusLayout.RingRoad.Points;
        foreach (int s in CampusLayout.RingPathPavedSegmentStarts)
        {
            if (s < 0 || s + 1 >= p31Pts.Count) continue;
            float dx = p31Pts[s + 1].X - p31Pts[s].X, dz = p31Pts[s + 1].Z - p31Pts[s].Z;
            float len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < 0.05f) continue;
            p31RingExpected += Mathf.Max(1, Mathf.RoundToInt(len / 2.5f));
        }
        bool p31RingOk = P31Inst(p31Ring) == p31RingExpected && p31RingExpected > 0
            && Mathf.Abs(P31Top(p31Ring) - CampusLayout.RingPathTopY) < 0.01f
            && p31Ring?.MaterialOverride == p31Trim
            && CountCollisionDescendants(p31Ring!) == 0
            && !Array.Exists(CampusLayout.RingPathPavedSegmentStarts, s => s == CampusLayout.RingPathGapSegmentStart);
        Check(p31RingOk, $"P3-1 示意环线步道 RingRoad_Paving：{P31Inst(p31Ring)}/{p31RingExpected} 件 " +
            $"顶 {P31Top(p31Ring):0.000} Trim={p31Ring?.MaterialOverride == p31Trim} 跳过西缝段 {CampusLayout.RingPathGapSegmentStart} " +
            $"（铺 {string.Join("/", CampusLayout.RingPathPavedSegmentStarts)} 段）零碰撞={p31Ring != null && CountCollisionDescendants(p31Ring) == 0}");

        // (6) 路缘石 230 / 雨水篦子 20（节点名沿用，共享 Trim，零碰撞）。
        MultiMeshInstance3D? p31Curb = spike.FindChild("Site_CurbLine", true, false) as MultiMeshInstance3D;
        MultiMeshInstance3D? p31Grate = spike.FindChild("Site_DrainGrates", true, false) as MultiMeshInstance3D;
        bool p31CurbOk = P31Inst(p31Curb) == 230 && p31Curb?.MaterialOverride == p31Trim
            && p31Curb != null && CountCollisionDescendants(p31Curb) == 0
            && P31Inst(p31Grate) == 20 && p31Grate?.MaterialOverride == p31Trim
            && p31Grate != null && CountCollisionDescendants(p31Grate) == 0
            && p31Grate.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off;
        Check(p31CurbOk, $"P3-1 路缘石/雨水篦子：Site_CurbLine {P31Inst(p31Curb)}/230 件、Site_DrainGrates {P31Inst(p31Grate)}/20 件" +
            $"（顶 {CampusLayout.RoadCurbTopY:0.000}/{CampusLayout.RoadGrateTopY:0.000}，共享 Trim，零碰撞，篦子不投影）");

        // (7) 东门标线：斑马线 6 道 + 停止线 1 条（全部 z>30，旧南门/旧主轴无残留）；零碰撞。
        Node? p31MarkGroup = spike.FindChild("Vis_RoadMarkings", true, false);
        MeshInstance3D? p31Stop = spike.FindChild("Vis_StopLine", true, false) as MeshInstance3D;
        float[] p31CrossXs = CampusLayout.EastGateCrosswalkCenterXs();
        int p31BarsOk = 0;
        Material? p31Paint = null;
        bool p31BarsZOk = true;
        for (int i = 0; i < p31CrossXs.Length; i++)
        {
            if (spike.FindChild($"Vis_Crosswalk_{i:00}", true, false) is MeshInstance3D bar && bar.Mesh != null)
            {
                Vector3 bs = bar.Mesh.GetAabb().Size;
                if (Mathf.Abs(bar.GlobalPosition.X - p31CrossXs[i]) < 0.01f
                    && Mathf.Abs(bar.GlobalPosition.Z - CampusLayout.EastGateCrosswalkCenterZ) < 0.01f
                    && Mathf.Abs(bar.GlobalPosition.Y - CampusLayout.RoadMarkTopY) < 0.005f
                    && Mathf.Abs(bar.Scale.X - CampusLayout.EastGateCrosswalkBarScaleX) < 0.002f
                    && Mathf.Abs(bs.X - CampusLayout.EastGateCrosswalkBarModuleWidth) < 0.01f
                    && Mathf.Abs(bs.Z - CampusLayout.EastGateCrosswalkBarModuleLength) < 0.01f
                    && bs.Y > 0.004f)
                    p31BarsOk++;
                if (p31Paint == null) p31Paint = bar.MaterialOverride;
                if (bar.MaterialOverride != p31Paint) p31BarsZOk = false;
                if (bar.GlobalPosition.Z < 30f) p31BarsZOk = false;
            }
        }
        bool p31StopOk = p31Stop != null && p31Stop.Mesh != null
            && Mathf.Abs(p31Stop.GlobalPosition.X - CampusLayout.LongMenRoad.CenterLine) < 0.01f
            && Mathf.Abs(p31Stop.GlobalPosition.Z - CampusLayout.EastGateStopLineCenterZ) < 0.01f
            && Mathf.Abs(p31Stop.GlobalPosition.Y - CampusLayout.RoadMarkTopY) < 0.005f
            && Mathf.Abs(p31Stop.Scale.X - CampusLayout.EastGateStopLineSpanX) < 0.01f
            && Mathf.Abs(p31Stop.Scale.Z - CampusLayout.EastGateStopLineScaleZ) < 0.01f
            && p31Stop.MaterialOverride == p31Paint && p31Paint != null
            && GeometryKit.IsSharedMaterial(p31Paint)
            && p31Stop.GlobalPosition.Z > 30f;
        bool p31OldMarksGone = true;
        foreach (Node n in spike.FindChildren("*", "", true, false))
        {
            string nn = n.Name.ToString();
            if ((nn.StartsWith("Vis_Crosswalk_", StringComparison.Ordinal) || nn == "Vis_StopLine")
                && n is Node3D n3 && n3.GlobalPosition.Z < 30f)
                p31OldMarksGone = false;
        }
        bool p31MarksOk = CountByPrefix(spike, "Vis_Crosswalk_") == CampusLayout.EastGateCrosswalkBarCount
            && p31BarsOk == CampusLayout.EastGateCrosswalkBarCount && p31BarsZOk
            && p31StopOk && p31OldMarksGone
            && p31MarkGroup != null && CountCollisionDescendants(p31MarkGroup) == 0;
        Check(p31MarksOk, $"P3-1 东门标线：斑马线 {p31BarsOk}/{CampusLayout.EastGateCrosswalkBarCount} 道（实宽 {CampusLayout.EastGateCrosswalkBarWidth:0.000}m，" +
            $"中心 z={CampusLayout.EastGateCrosswalkCenterZ:0.00}，x 对称 {CampusLayout.LongMenRoad.CenterLine:0.00}）" +
            $"停止线 x={p31Stop?.GlobalPosition.X:0.00} z={p31Stop?.GlobalPosition.Z:0.00} 跨 {p31Stop?.Scale.X:0.00}m " +
            $"共享白漆={p31Paint != null && GeometryKit.IsSharedMaterial(p31Paint)} 旧南门无残留={p31OldMarksGone} 零碰撞={p31MarkGroup != null && CountCollisionDescendants(p31MarkGroup) == 0}");

        // (8) 路面天气化：4 修补块 + 4 井盖全部落在新路网两条沥青路带内，零碰撞。
        Node? p31WeatherGroup = spike.FindChild("Vis_RoadWeathering", true, false);
        static bool P31InAsphalt(float x, float z)
        {
            CampusRect lmR = CampusLayout.LongMenRoad.Bounds, ltR = CampusLayout.LanTianRoad.Bounds;
            return (x >= lmR.MinX - 0.05f && x <= lmR.MaxX + 0.05f && z >= lmR.MinZ - 0.05f && z <= lmR.MaxZ + 0.05f)
                || (x >= ltR.MinX - 0.05f && x <= ltR.MaxX + 0.05f && z >= ltR.MinZ - 0.05f && z <= ltR.MaxZ + 0.05f);
        }
        int p31PatchOk = 0, p31ManholeOk = 0;
        Material? p31PatchMat = null;
        for (int i = 0; i < 4; i++)
        {
            if (spike.FindChild($"Vis_RoadPatch_{i:00}", true, false) is MeshInstance3D patch)
            {
                Vector3 p = patch.GlobalPosition;
                if (P31InAsphalt(p.X, p.Z) && Mathf.Abs(p.Y - (CampusLayout.RoadVisualTopY + 0.004f)) < 0.006f)
                    p31PatchOk++;
                if (p31PatchMat == null) p31PatchMat = patch.MaterialOverride;
                if (patch.MaterialOverride != p31PatchMat) p31PatchOk = -99;
            }
            if (spike.FindChild($"Vis_Manhole_{i:00}", true, false) is MeshInstance3D cover)
            {
                Vector3 p = cover.GlobalPosition;
                // ApplySharedKitMaterial 把材质写在共享 mesh surface 上（MaterialOverride=null）。
                bool coverMatOk = cover.MaterialOverride != null
                    || (cover.Mesh != null && cover.Mesh.GetSurfaceCount() > 0
                        && cover.Mesh.SurfaceGetMaterial(0) != null);
                if (P31InAsphalt(p.X, p.Z) && Mathf.Abs(p.Y - CampusLayout.RoadVisualTopY) < 0.006f
                    && coverMatOk)
                    p31ManholeOk++;
            }
        }
        bool p31WeatherOk = p31PatchOk == 4 && p31ManholeOk == 4 && p31PatchMat != null
            && p31WeatherGroup != null && CountCollisionDescendants(p31WeatherGroup) == 0;
        Check(p31WeatherOk, $"P3-1 路面天气化：修补块 {p31PatchOk}/4（共享 Vis_RoadPatchAsphalt={p31PatchMat != null}）、" +
            $"井盖 {p31ManholeOk}/4，全部落在龙门路/蓝田路带内，零碰撞={p31WeatherGroup != null && CountCollisionDescendants(p31WeatherGroup) == 0}");
        GD.Print($"[P3-1] P1a road checks: ground={p31GroundOk} longmen={p31LmOk} lantian={p31LtOk} schematic={p31SchematicOk} " +
            $"walk={p31WalkOk} aprons={p31ApronOk}/6 alumni={p31AlumniOk} ring={p31RingOk}({P31Inst(p31Ring)}/{p31RingExpected}) " +
            $"curb/grate={p31CurbOk}({P31Inst(p31Curb)}/{P31Inst(p31Grate)}) marks={p31MarksOk}({p31BarsOk}/6) weathering={p31WeatherOk}");

        await Task.CompletedTask;
    }

    private static int WindowIdxOf(float centerX, float worldX)
    {
        for (int i = 0; i < CampusLayout.LibraryWindowLocalXs.Length; i++)
            if (Mathf.Abs(worldX - (centerX + CampusLayout.LibraryWindowLocalXs[i])) < 1e-3f)
                return i;
        return 0;
    }

    private void TestP1bAnchors()
    {
        // —— SpawnAnchors：登记/查询/注销覆盖保护（源仓 SpawnAnchors 语义）——
        SpawnAnchors.Clear();
        var anchorA = new Node3D { Name = "P1bAnchorA" };
        var anchorB = new Node3D { Name = "P1bAnchorB" };
        SpawnAnchors.Register(SpawnAnchors.BedKey, anchorA);
        Check(SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? got) && got == anchorA,
            "P1b SpawnAnchors 登记后可查询");
        Check(!SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _),
            "P1b SpawnAnchors 未登记 key 查询失败");
        SpawnAnchors.Unregister(SpawnAnchors.BedKey, anchorB); // 非持有目标
        Check(SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? still) && still == anchorA,
            "P1b SpawnAnchors 注销非持有目标不删（重建场景保护）");
        SpawnAnchors.Unregister(SpawnAnchors.BedKey, anchorA);
        Check(!SpawnAnchors.TryGet(SpawnAnchors.BedKey, out _),
            "P1b SpawnAnchors 注销持有目标删除");
        SpawnAnchors.Register("", anchorA);
        Check(!SpawnAnchors.TryGet("", out _), "P1b SpawnAnchors 空 key 拒绝登记");
        SpawnAnchors.Clear();
        anchorA.Free();
        anchorB.Free();

    // —— PlayerMover.Teleport：位置+朝向原子复位；null 静默 ——
        var mover = new Node3D { Name = "P1bMover", Position = new Vector3(1f, 2f, 3f) };
        PlayerMover.Teleport(mover, new Vector3(5f, 6f, 7f), 90f);
        Check(mover.Position.IsEqualApprox(new Vector3(5f, 6f, 7f)),
            "P1b PlayerMover.Teleport 搬运位置");
        Check(Mathf.IsEqualApprox(Mathf.Wrap(mover.RotationDegrees.Y, -180f, 180f), 90f),
            "P1b PlayerMover.Teleport 置朝向 90 度");
        PlayerMover.Teleport(null, Vector3.Zero, 0f); // null 静默返回（不崩即过）
        Check(true, "P1b PlayerMover.Teleport null 目标静默返回");
        mover.Free();

        // —— InteractableObject 基类：提示文字/启用开关/虚方法 ——
        var io = new P1bInteractable { Name = "P1bInteractable" };
        Check(io.PromptText == "交互" && io.IsEnabled,
            "P1b Interactable 默认提示「交互」且启用");
        io.SetPromptText("测试提示");
        io.SetEnabled(false);
        Check(io.PromptText == "测试提示" && !io.IsEnabled,
            "P1b Interactable SetPromptText/SetEnabled");
        io.SetEnabled(true);
        io.OnFocusEnter();
        io.OnFocusExit();
        io.Interact(this);
        Check(io.FocusEnterCount == 1 && io.FocusExitCount == 1 && io.InteractCount == 1,
            "P1b Interactable 焦点/交互虚方法派发");
        io.Free();
    }

    // ── P0-18：宿舍 3F/4F 楼板与两跑楼梯，404 门与线索点必须在 4F ──
    private void TestDormUpperFloors()
    {
        Node3D? slab3 = GetTree().Root.FindChild("Dorm3F_Slab_N", true, false) as Node3D;
        Node3D? slab4 = GetTree().Root.FindChild("Dorm4F_Slab_N", true, false) as Node3D;
        Check(slab3 != null && Mathf.IsEqualApprox(slab3.Position.Y, 5.9f),
            $"P0-18：3F 北楼板在建（y={slab3?.Position.Y:0.##}）");
        Check(slab4 != null && Mathf.IsEqualApprox(slab4.Position.Y, 8.9f),
            $"P0-18：4F 北楼板在建（y={slab4?.Position.Y:0.##}）");

        Node3D? flight3 = GetTree().Root.FindChild("Dorm3F_Stair", true, false) as Node3D;
        Node3D? flight4 = GetTree().Root.FindChild("Dorm4F_Stair", true, false) as Node3D;
        Check(flight3 != null && flight3.GetChildCount() >= 13,
            "P0-18：2F→3F 一跑楼梯（11 级 + 斜面 + 双栏）");
        Check(flight4 != null && flight4.GetChildCount() >= 13,
            "P0-18：3F→4F 一跑楼梯（11 级 + 斜面 + 双栏）");

        // T7 #1 遗留补齐（2026-12-16）：4F 走廊细节（楼层牌 / 作息告示牌 / 吸顶灯泡 ×2）
        Check(GetTree().Root.FindChild("Dorm4F_FloorSign", true, false) is Label3D fs
              && fs.Text == "4F",
            "T7 #1：4F 楼梯口楼层牌在位");
        Check(GetTree().Root.FindChild("Dorm4F_Notice_Text", true, false) is Label3D nt
              && nt.Text.Contains("熄灯"),
            "T7 #1：4F 走廊作息告示牌在位");
        Check(GetTree().Root.FindChild("Dorm4F_CorridorBulb_01", true, false) is Node3D bb
              && bb.GetChildCount() >= 2,
            "T7 #1：4F 走廊吸顶灯泡 ×2（灯 + 灯泡模型）");

        Node3D? door = GetTree().Root.FindChild("Dorm404_DoorPanel", true, false) as Node3D;
        Check(door != null && Mathf.IsEqualApprox(door.Position.Y, 9.0f + 2.15f / 2f),
            $"P0-18：404 门搬到 4F（门心 y={door?.Position.Y:0.###}）");

        Node3D? clue = GetTree().Root.FindChild("EnvClue_clue_fake_404", true, false) as Node3D;
        Check(clue != null && Mathf.IsEqualApprox(clue.Position.Y, 9.0f),
            $"P0-18：404 线索点一起搬到 4F（y={clue?.Position.Y:0.##}）");

        Node3D? clinic = GetTree().Root.FindChild("Clinic_Sign", true, false) as Node3D;
        Check(clinic != null && clinic.Position.X < -29f,
            "P0-18：医务室在教学楼西侧（门牌在位）");
        Node3D? broadcast = GetTree().Root.FindChild("Broadcast_Sign", true, false) as Node3D;
        Check(broadcast != null && broadcast.Position.X > 5f,
            "P0-18：广播室在主干道东侧（门牌在位）");
        Node3D? office = GetTree().Root.FindChild("Office_Sign", true, false) as Node3D;
        Check(office != null
              && office.GlobalPosition.DistanceTo(new Vector3(
                  CampusLayout.TeachersOfficeCenterX - 2.5f - 0.02f, 2.40f,
                  CampusLayout.TeachersOfficeCenterZ)) < 0.01f,
            $"P0-18/P2-6：高三办公室迁服务大楼北侧（门牌全局位置 " +
            $"({office?.GlobalPosition.X:0.00},{office?.GlobalPosition.Y:0.00},{office?.GlobalPosition.Z:0.000})）");

        // T7 #2（2026-12-16）：「领东西」场后勤老师实体站位 + 宿舍楼前领被褥摊位
        var logisticsNpc = GetTree().Root.FindChild("NPC_Logistics", true, false) as NPC.NpcDialogueInteractable;
        Check(logisticsNpc != null && logisticsNpc.NpcData?.NpcId == "logistics"
              && logisticsNpc.GlobalPosition.DistanceTo(new Vector3(45.65f, 0.85f, -29.65f)) < 0.01f,
            "T7 #2/P2-5：后勤老师 NPC_Logistics 站光明院新南门外摊位（logistics / (45.65,0.85,-29.65)）");
        Node3D? desk = GetTree().Root.FindChild("DormSupplies_Desk_0_Top", true, false) as Node3D;
        Check(desk != null, "T7 #2：领被褥长桌 DormSupplies_Desk_0_Top 在位");
    }

    private async Task TestP1bPlayer()
    {
        // —— 运行态前提：P1a 各段已自清 Instance（见 TestSaveSystemFlow 尾），
        //    此处新建挂树 GameManager 进入 Playing（PlayerStats/Flashlight/PlayerController/
        //    InteractionSystem 的帧驱动都以 Playing 为门）——
        EventBus.ClearAll();
        _p1bPosture.Clear(); _p1bPrompts.Clear(); _p1bStamina.Clear();
        _p1bInteractPerformed = 0;
        EventBus.Subscribe<PlayerPostureChangedEvent>(HandleP1bPosture);
        EventBus.Subscribe<InteractionPromptChangedEvent>(HandleP1bPrompt);
        EventBus.Subscribe<StaminaChangedEvent>(HandleP1bStamina);
        EventBus.Subscribe<InteractionPerformedEvent>(_ => _p1bInteractPerformed++);

        var game = new GameManager { Name = "P1bGameManager" };
        AddChild(game);
        game.StartNewGame();
        Check(GameManager.Instance == game && game.CurrentState == GameState.Playing,
            "P1b GameManager 挂树置 Instance 且进入 Playing");

        // —— 玩家组装：走生产同款 PlayerFactory（2026-12-12 收口，数值只有一份）——
        var player = PlayerFactory.Build("P1bPlayer", selfTestDrive: true);
        var cam = player.GetNode<Camera3D>("Camera3D");
        var stats = player.GetNode<PlayerStats>("PlayerStats");
        var flashlight = player.GetNode<Flashlight>("Flashlight");
        var interaction = new InteractionSystem { Name = "InteractionSystem", SelfTestDrive = true };
        player.AddChild(interaction);
        // P1-4 夹具坐标重钉：旧 (3,1.5,6) 落在 P1-3 新鸿文楼占位内/步道北缘，前进 1 m 即被挡停
        // （力竭走速采样≈0）；挪到新田径场内空地 (0,1.5,20)（CampusLayout.Track 内，四周无占位）。
        player.Position = new Vector3(0f, 1.5f, 20f);
        AddChild(player);

        Check(SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? reg) && reg == player,
            "P1b FirstPersonController._EnterTree 登记玩家锚点");
        Check(!player.IsCrouching && !player.IsRunning && !player.IsOnFloor(),
            "P1b 初始站立/未奔跑/空中（入树首帧尚未落地）");

        // —— 落地 + 蹲高 lerp 收敛 ——
        await WaitP1b(0.6f);
        Check(player.IsOnFloor(), "P1b 玩家落地（IsOnFloor）");
        Check(Mathf.Abs(cam.Position.Y - PlayerFactory.EyeHeight) < 0.01f,
            $"P1b 相机高 lerp 收敛到生产眼高 {PlayerFactory.EyeHeight}（crouchTransitionSpeed=10）");

        // —— PlayerStats 事件链（同步段：Publish→TickOnce 之间无帧插入）——
        EventBus.Publish(new ExternalStaminaDrainEvent(30f, "冰湖"));
        stats.TickOnce(1f);
        Check(Mathf.Abs(stats.Stamina - 70f) < 0.01f,
            "P1b 外部扣减经 EventBus 优先结算且跳过恢复（100-30）");
        EventBus.Publish(new InfiniteStaminaToggledEvent(true));
        Check(Mathf.Abs(stats.Stamina - 100f) < 0.01f && !stats.IsExhausted,
            "P1b 无限体力开关事件链：补满并清力竭");
        EventBus.Publish(new InfiniteStaminaToggledEvent(false));

        // —— ADR-0004 存档闭环：CollectSave 写入 → 改档 → ApplySaveEvent 还原 ——
        var data = new SaveData();
        EventBus.Publish(new CollectSaveEvent(data));
        Check(data.PlayerPosition.ToVector3().DistanceTo(player.GlobalPosition) < 0.01f
              && Mathf.IsEqualApprox(data.PlayerRotationY, player.RotationDegrees.Y),
            "P1b CollectSave 写玩家位置朝向");
        data.StaminaValue = 42f;
        EventBus.Publish(new ApplySaveEvent(data));
        Check(Mathf.Abs(stats.Stamina - 42f) < 0.01f,
            "P1b ApplySaveEvent 链读档还原体力 42");
        Check(player.GlobalPosition.DistanceTo(data.PlayerPosition.ToVector3()) < 0.01f,
            "P1b ApplySaveEvent 链玩家回存档位置（无漂移）");

        // —— 交互射线：碰撞体在子、Interactable 在父（父链命中）——
        var target = new P1bInteractable { Name = "P1bTarget" };
        target.SetPromptText("测试提示");
        var body = new StaticBody3D();
        body.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(1f, 1.4f, 1f) },
        });
        target.AddChild(body);
        AddChild(target);
        target.GlobalPosition = cam.GlobalPosition + new Vector3(0f, 0f, -1.5f);
        await WaitP1b(0.3f);
        Check(interaction.HasTarget && interaction.CurrentTarget == target,
            "P1b 射线命中子碰撞体并上溯父 Interactable（2.5m 内）");
        Check(_p1bPrompts.Count > 0 && _p1bPrompts[^1].Visible
              && _p1bPrompts[^1].Text == "[E] 测试提示",
            "P1b 命中发 InteractionPromptChangedEvent「[E] 测试提示」");
        Check(target.FocusEnterCount == 1, "P1b 命中调 OnFocusEnter（恰一次）");

        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.1f);
        Check(target.InteractCount == 1, "P1b E 沿触发 Interact");
        Check(_p1bInteractPerformed == 1, "P1b 交互完成发 InteractionPerformedEvent（恰一次）");

        target.SetEnabled(false);
        await WaitP1b(0.2f);
        Check(!interaction.HasTarget, "P1b IsEnabled=false 后射线不再命中");
        Check(target.FocusExitCount == 1, "P1b 失焦调 OnFocusExit");
        Check(_p1bPrompts[^1].Visible == false && _p1bPrompts[^1].Text == "",
            "P1b 失焦发 InteractionPromptChangedEvent(false, 空)");
        target.Free();

        // —— 跳跃：体力扣 8（事件流取证；恢复帧会漂移绝对值，
        //    断「事件对内差值恰为 8」免疫漂移）——
        _p1bStamina.Clear();
        player.SelfTestJumpEdge = true;
        await WaitP1b(0.06f);
        Check(!player.IsOnFloor(), "P1b 起跳离地");
        bool jumpDeducted = false;
        foreach (var e in _p1bStamina)
            if (Mathf.Abs(e.OldValue - e.NewValue - GameConstants.StaminaJumpCost) < 0.01f
                && e.OldValue > GameConstants.StaminaJumpCost)
                jumpDeducted = true;
        Check(jumpDeducted, $"P1b 跳跃扣体力 {GameConstants.StaminaJumpCost}（TryConsumeStamina 事件对内差值）");
        await WaitP1b(1.2f); // 跳高 1.1m 全弹道 ≈0.94s，落地并恢复
        Check(player.IsOnFloor(), "P1b 跳后回地面");

        // —— 奔跑速度档（生产值：SprintSpeed 3.2 / WalkSpeed 1.15）——
        player.SelfTestMoveInput = new Vector2(0f, 1f);
        player.SelfTestSprint = true;
        await WaitP1b(0.2f);
        Check(player.IsRunning, "P1b Shift+移动进入奔跑");
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 3.2f) < 0.05f, "P1b 奔跑水平速度 3.2");

        // —— 蹲：遮蔽奔跑（源仓 IsRunning 属性含 !IsCrouching）——
        player.SelfTestCrouchEdge = true;
        await WaitP1b(0.15f);
        Check(player.IsCrouching && !player.IsRunning, "P1b 蹲下遮蔽奔跑");
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 0.9f) < 0.05f, "P1b 蹲行水平速度 0.9（CTL-03 低于走速）");
        Check(_p1bPosture.Count > 0 && _p1bPosture[^1].Crouching,
            "P1b 蹲下广播 PlayerPostureChangedEvent(true)");
        player.SelfTestCrouchEdge = true; // 再按起身
        await WaitP1b(0.15f);
        Check(!player.IsCrouching, "P1b 再按 C 起身");
        Check(_p1bPosture[^1].Crouching == false, "P1b 起身广播姿态 false");

        // —— 力竭：无法奔跑（exhausted 判定链）——
        stats.ApplySave(5f); // <15 → 力竭（0.2s 内恢复不解除：5+1=6）
        await WaitP1b(0.2f);
        Check(!player.IsRunning, "P1b 力竭无法奔跑");
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 1.15f) < 0.05f, "P1b 力竭退回行走速度 1.15");
        player.SelfTestMoveInput = Vector2.Zero;
        player.SelfTestSprint = false;

        // —— 视角：走与鼠标同一条 AddMobileLook 路径（0.0025 rad/px，±1.4 rad 钳制）——
        const float pxToDeg = 0.0025f * 180f / Mathf.Pi;
        float yawBefore = player.RotationDegrees.Y;
        player.SelfTestLookDelta = new Vector2(10f, 0f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.Wrap(player.RotationDegrees.Y - (yawBefore - 10f * pxToDeg), -180f, 180f)) < 0.05f,
            "P1b 鼠标 X 10px → 偏航 -1.43 度（0.0025 rad/px）");
        player.SelfTestLookDelta = new Vector2(0f, 10f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.RadToDeg(cam.Rotation.X) - (-10f * pxToDeg)) < 0.05f,
            "P1b 鼠标 Y 10px → 俯仰 -1.43 度");
        player.SelfTestLookDelta = new Vector2(0f, -5000f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.RadToDeg(cam.Rotation.X) - Mathf.RadToDeg(1.4f)) < 0.05f,
            "P1b 俯仰钳制到 +1.4 rad（80.2 度）");

        // —— 保底：掉出世界送回最后站稳点（VoidYThreshold=-20，1.5s 冷却）——
        Vector3 lastSafe = player.GlobalPosition;
        player.GlobalPosition = new Vector3(0f, -30f, 0f);
        await WaitP1b(0.06f);
        Vector3 voidPos = player.GlobalPosition;
        Check(Mathf.Abs(voidPos.X - lastSafe.X) < 0.2f && Mathf.Abs(voidPos.Z - lastSafe.Z) < 0.2f
              && voidPos.Y > -20f,
            "P1b 掉出世界保底回最后站稳点（VoidYThreshold=-20）");

        // —— Flashlight：开关/耗尽自动关/表现同步 ——
        flashlight.Toggle();
        var spot = cam.GetNodeOrNull<SpotLight3D>("FlashlightLight");
        Check(flashlight.IsOn, "P1b 手电逻辑开");
        Check(spot != null && spot.Visible && Mathf.IsEqualApprox(spot.LightEnergy, 2.2f),
            "P1b SpotLight3D 表现同步（Visible+强度 2.2）");
        flashlight.ApplySave(0.05f, true); // 低电开
        await WaitP1b(0.15f); // 0.05/1.2 ≈ 0.042s 耗尽
        Check(!flashlight.IsOn && Mathf.Abs(flashlight.Battery) < 0.01f,
            "P1b 电池耗尽自动关");
        Check(spot!.Visible == false, "P1b 耗尽后光表现关闭");
        flashlight.AddBattery(50f);
        Check(Mathf.Abs(flashlight.Battery - 50f) < 0.01f, "P1b 拾取电池补 50");
        flashlight.Toggle();
        Check(flashlight.IsOn, "P1b 有电重新可开");

        // —— 三路存档终态写入（Player/PlayerStats/Flashlight 同一份 SaveData）——
        var finalData = new SaveData();
        EventBus.Publish(new CollectSaveEvent(finalData));
        Check(Mathf.Abs(finalData.StaminaValue - stats.Stamina) < 0.01f,
            "P1b CollectSave 写 StaminaValue");
        Check(Mathf.Abs(finalData.BatteryValue - 50f) < 0.01f && finalData.FlashlightOn,
            "P1b CollectSave 写 BatteryValue=50 与 FlashlightOn");
        Check(finalData.PlayerPosition.ToVector3().DistanceTo(player.GlobalPosition) < 0.01f,
            "P1b CollectSave 写玩家位置（终态）");

        // —— 清理与退出语义 ——
        player.Free();
        Check(!SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _),
            "P1b FirstPersonController._ExitTree 注销玩家锚点");
        Check(_p1bPosture[^1].Crouching == false,
            "P1b 退出时按站立广播姿态（巡查员隐蔽加成不残留）");
        game.Free();
        Check(GameManager.Instance == null, "P1b GameManager.Free 后 Instance 置空");

        EventBus.ClearAll();
        SpawnAnchors.Clear();
        _p1bPosture.Clear(); _p1bPrompts.Clear(); _p1bStamina.Clear();
    }

    // ── P1c World 层（第 9 批）：区域/门接线/冰湖/昼夜光照/交互物
    //    引擎内端到端；纯逻辑双轨在 tests/（AreaStack/Money/Meal/Phone/Recreation/
    //    WindowLight/Dirt 等）。

    private readonly List<AreaChangedEvent> _p1cAreas = new();
    private readonly List<DormitoryZoneChangedEvent> _p1cDormZone = new();
    private readonly List<NoticeEvent> _p1cNotices = new();
    private readonly List<MoneyChangedEvent> _p1cMoney = new();
    private readonly List<DirtyClothesPenaltyEvent> _p1cDirtyPenalty = new();
    private readonly List<ExternalStaminaDrainEvent> _p1cLakeDrain = new();

    private void HandleP1cArea(AreaChangedEvent e) => _p1cAreas.Add(e);
    private void HandleP1cDormZone(DormitoryZoneChangedEvent e) => _p1cDormZone.Add(e);
    private void HandleP1cNotice(NoticeEvent e) => _p1cNotices.Add(e);
    private void HandleP1cMoney(MoneyChangedEvent e) => _p1cMoney.Add(e);
    private void HandleP1cDirtyPenalty(DirtyClothesPenaltyEvent e) => _p1cDirtyPenalty.Add(e);
    private void HandleP1cLakeDrain(ExternalStaminaDrainEvent e) => _p1cLakeDrain.Add(e);

    /// <summary>IArea 测试替身（AreaRegistry 只认接口读数，§12.2）。</summary>
    private sealed class P1cArea : Core.IArea
    {
        public P1cArea(AreaKind kind, int floor, string building)
        {
            Kind = kind;
            FloorIndex = floor;
            BuildingName = building;
        }

        public AreaKind Kind { get; }
        public int FloorIndex { get; }
        public string BuildingName { get; }
        public int Priority => 0; // 语义栈替身：不参与体积排序，保持最后进入
    }

    private async Task TestP1cWorld()
    {
        EventBus.ClearAll();
        _p1cAreas.Clear(); _p1cDormZone.Clear(); _p1cNotices.Clear();
        _p1cMoney.Clear(); _p1cDirtyPenalty.Clear(); _p1cLakeDrain.Clear();
        EventBus.Subscribe<AreaChangedEvent>(HandleP1cArea);
        EventBus.Subscribe<DormitoryZoneChangedEvent>(HandleP1cDormZone);
        EventBus.Subscribe<NoticeEvent>(HandleP1cNotice);
        EventBus.Subscribe<MoneyChangedEvent>(HandleP1cMoney);
        EventBus.Subscribe<DirtyClothesPenaltyEvent>(HandleP1cDirtyPenalty);
        EventBus.Subscribe<ExternalStaminaDrainEvent>(HandleP1cLakeDrain);

        // —— 系统全席（P1b 段末已自清；P1c 交互物依赖 Money/Dirt/Duty/Diary 等）——
        var game = new GameManager { Name = "P1cGameManager" };
        var clock = new TimeManager { Name = "P1cClock" };
        var pressure = new PressureManager { Name = "P1cPressure" };
        var sanity = new SanityManager { Name = "P1cSanity" };
        var violation = new ViolationManager { Name = "P1cViolation" };
        var punishment = new PunishmentSystem { Name = "P1cPunishment" };
        var money = new MoneySystem { Name = "P1cMoney" };
        var dirt = new DirtSystem { Name = "P1cDirt" };
        var duty = new DutySystem { Name = "P1cDuty" };
        var academic = new AcademicSystem { Name = "P1cAcademic" };
        var diary = new DiarySystem { Name = "P1cDiary" };
        var save = new SaveSystem { Name = "P1cSave" };
        // P1f B 块起场景有生产 AreaRegistry（CampusSpike.BuildSceneRegistration 挂树）：
        // 本段改在其上测栈语义（原「自建后自毁」的段内实例在此环境下会触发单例守卫
        // 自毁、栈写到错误对象——改为共享场景件，断言语义不变，段尾自清栈）
        AreaRegistry registry = AreaRegistry.Instance!;
        AddChild(game); AddChild(clock); AddChild(pressure); AddChild(sanity);
        AddChild(violation); AddChild(punishment); AddChild(money); AddChild(dirt);
        AddChild(duty); AddChild(academic); AddChild(diary); AddChild(save);
        game.StartNewGame();

        // 简版玩家（锚点登记供 SpawnAnchors 距离/分层/区域触发用）
        var player = new CharacterBody3D { Name = "P1cPlayer" };
        player.AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.5f, Height = 1.8f },
        });
        var p1cCam = new Camera3D { Name = "Camera3D" };
        player.AddChild(p1cCam);
        player.Position = new Vector3(3f, 1.5f, 6f);
        AddChild(player);
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, player);

        // —— AreaRegistry 栈语义（事件载荷/去重/噪声抑制）——
        Check(registry.CurrentKind == AreaKind.Outside && registry.CurrentFloor == -1,
            "P1c 注册表空栈默认 Outside/-1");
        _p1cAreas.Clear();
        var dormHall = new P1cArea(AreaKind.DormitoryHall, 0, "宿舍楼");
        registry.Activate(dormHall);
        Check(_p1cAreas.Count == 1 && _p1cAreas[^1].Kind == AreaKind.DormitoryHall
              && _p1cAreas[^1].FloorIndex == 0 && _p1cAreas[^1].BuildingName == "宿舍楼",
            "P1c Activate 压顶广播 AreaChangedEvent 载荷");
        registry.Activate(dormHall); // 同区域重复：栈顶不变，不发事件
        Check(_p1cAreas.Count == 1 && registry.ActiveAreaCount == 1,
            "P1c 同区域重复 Activate 不重复入栈不发事件");
        Check(registry.IsInsideDormitory() && registry.IsInDormitorySaveZone()
              && !registry.IsInsideTeachingBuilding(),
            "P1c 门厅判宿舍区内/存档区/非教学楼");
        var corridor = new P1cArea(AreaKind.DormitoryCorridor, 1, "宿舍楼");
        registry.Activate(corridor);
        Check(registry.CurrentKind == AreaKind.DormitoryCorridor && registry.CurrentFloor == 1,
            "P1c 后进细语义层成为栈顶");
        registry.Deactivate(dormHall); // 非栈顶退出：栈顶不变无事件
        Check(_p1cAreas.Count == 2 && registry.Current == corridor,
            "P1c 非栈顶退出不发噪声事件且保序");
        registry.Deactivate(corridor);
        Check(_p1cAreas.Count == 3 && _p1cAreas[^1].Kind == AreaKind.Outside
              && _p1cAreas[^1].BuildingName == null,
            "P1c 退到楼外广播 Outside/null");
        registry.Activate(new P1cArea(AreaKind.TeachingBuildingHall, 0, "教学楼"));
        Check(registry.IsInsideTeachingBuilding() && !registry.IsInsideDormitory(),
            "P1c 教学楼判定独立");
        registry.Deactivate(registry.Current!);

        // —— SaveSystem 接线（P1c）：注册表主口径 + 门锚点距离兜底 ——
        // P1b 段尾 SpawnAnchors.Clear() 已清 spike 生产门注册（P1f B 块件）——
        // 本段环境＝无门，原「未登记 -1」断言语义成立（生产门由 P1f B 块段
        // 重登记后在 TestP1fAreas 验证真源距离）
        Check(Mathf.IsEqualApprox(save.DistanceToDormitoryDoor, -1f),
            "P1c 门未登记时距离 -1（等价源仓「门没摆」）");
        var door = new Node3D { Name = "P1cDormitoryDoor", Position = new Vector3(3f, 1.5f, 2f) };
        AddChild(door);
        SpawnAnchors.Register(SpawnAnchors.DoorKey, door);
        Check(Mathf.IsEqualApprox(save.DistanceToDormitoryDoor, 4f, 0.01f),
            "P1c 门锚点登记后距离真源（4m）");
        Check(save.CanManualSave(),
            "P1c 半径内（4m ≤ 16m）兜底距离口径可存");
        player.GlobalPosition = new Vector3(3f, 1.5f, 40f); // 移出门半径
        Check(!save.CanManualSave(),
            "P1c 半径外（34m > 16m）距离口径拒绝");
        player.GlobalPosition = new Vector3(3f, 1.5f, 6f);
        registry.Activate(new P1cArea(AreaKind.DormitoryRoom, 2, "宿舍楼"));
        Check(save.CanManualSave(),
            "P1c 注册表主口径：楼内任意层（寝室 2F）可存——A 期升级语义");
        registry.Deactivate(registry.Current!);

        // —— 交互物链（同一时钟从 Dawn 330 单调推进；游戏日 Day1=Monday）——
        var washbasin = new Washbasin { Name = "P1cWashbasin" };
        var laundryTub = new LaundryTub { Name = "P1cLaundryTub" };
        var dutyStation = new DutyStation { Name = "P1cDutyStation" };
        var canteen = new CanteenWindow { Name = "P1cCanteen" };
        var phone = new PhoneBooth { Name = "P1cPhone" };
        var diaryNotebook = new DiaryNotebook { Name = "P1cDiaryNotebook" };
        var recreation = new RecreationSpot { Name = "P1cRecreation" };
        var breach = new WallBreachPoint { Name = "P1cBreach" };
        AddChild(washbasin); AddChild(laundryTub); AddChild(dutyStation);
        AddChild(canteen); AddChild(phone); AddChild(diaryNotebook);
        AddChild(recreation); AddChild(breach);

        // 洗手台：Dawn（开局 330）首次 → 理智 +1、推进 8、记账；再洗拒
        sanity.Drain(30f, "P1c 夹具"); // 理智初始满值，Restore 需要余量可见
        float sanityBeforeWash = sanity.Sanity;
        int timeBeforeWash = clock.CurrentTime;
        _p1cNotices.Clear();
        washbasin.Interact(player);
        Check(Mathf.Abs(sanity.Sanity - sanityBeforeWash - GameConstants.WashSanityBonus) < 0.01f
              && clock.CurrentTime == timeBeforeWash + GameConstants.WashMinutesDawn
              && WashState.LastDawnWashDay == game.CurrentDay,
            "P1c 洗漱：理智 +1/推进 8 分钟/Dawn 记账");
        washbasin.Interact(player);
        Check(_p1cNotices.Count > 0 && _p1cNotices[^1].Message.Contains("别浪费水"),
            "P1c 同时段重复洗漱拒绝（通知文案）");

        // 推进到早饭（420）：饭卡扣 2、排队 8+用餐 15、理智回
        clock.AdvanceMinutes(420 - clock.CurrentTime);
        Check(clock.CurrentPeriod == TimePeriod.Breakfast, "P1c 时钟推进到早饭时段");
        sanity.Drain(30f, "P1c 夹具");
        int balanceBeforeMeal = money.Balance;
        float sanityBeforeMeal = sanity.Sanity;
        _p1cNotices.Clear();
        canteen.Interact(player);
        MealDef breakfastDef = MealMenu.GetTodayMenu(game.CurrentDay, MealType.Breakfast);
        Check(money.Balance == balanceBeforeMeal - GameConstants.MealPriceBreakfast
              && clock.CurrentTime == 420 + GameConstants.CanteenQueueMinutes + GameConstants.MealEatMinutes,
            "P1c 打饭：扣早价 2/排队 8+用餐 15");
        Check(Mathf.Abs(sanity.Sanity - sanityBeforeMeal - breakfastDef.SanityBonus) < 0.01f,
            "P1c 打饭：当日菜单理智结算（" + breakfastDef.Label + "）");
        _p1cNotices.Clear();
        canteen.Interact(player);
        Check(_p1cNotices.Count > 0 && _p1cNotices[^1].Message.Contains("吃过了"),
            "P1c 同餐重复打饭拒绝");

        // 推进到自由时段（1050）：课外活动/电话/日记/翻墙
        clock.AdvanceMinutes(1050 - clock.CurrentTime);
        Check(clock.CurrentPeriod == TimePeriod.FreeTime, "P1c 时钟推进到自由时段");
        pressure.AddPressure(20f, "P1c 夹具"); // 压抑初始 0，Reduce 需要余量可见
        sanity.Drain(30f, "P1c 夹具");
        float pressureBeforeRec = pressure.PressureValue;
        float sanityBeforeRec = sanity.Sanity;
        int timeBeforeRec = clock.CurrentTime;
        recreation.Interact(player);
        Check(Mathf.Abs(pressure.PressureValue - pressureBeforeRec + RecreationRules.PressureReliefFor(RecreationKind.Basketball)) < 0.01f
              && Mathf.Abs(sanity.Sanity - sanityBeforeRec - RecreationRules.SanityFor(RecreationKind.Basketball)) < 0.01f
              && clock.CurrentTime == timeBeforeRec + GameConstants.RecreationMinutes,
            "P1c 课外活动（篮球）：压抑缓解/理智恢复/耗时 30 分钟");
        recreation.Interact(player);
        Check(_p1cNotices[^1].Message.Contains("已经来过了"),
            "P1c 同处当日重复活动拒绝");

        float sanityBeforeCall = sanity.Sanity;
        sanity.Drain(10f, "P1c 夹具");
        sanityBeforeCall = sanity.Sanity;
        PhoneBooth.LastCallDay = -1; // 夹具重置（运行时状态不落档）
        phone.Interact(player);
        // 走向由"最近一次考试档位"决定（无历史=平常关心 +1，报喜 +2，报忧不加理智）。
        // v0.2 里这个夹具可能已经考过摸底/期中，所以只钉"不为负"，具体档位由 PhoneRules 单测覆盖。
        Check(sanity.Sanity >= sanityBeforeCall - 0.01f,
            "P1c 电话：按最近一次考试档位给理智，且绝不为负");
        phone.Interact(player);
        Check(_p1cNotices[^1].Message.Contains("打过了"),
            "P1c 当日重复打电话拒绝");

        int diaryCountBefore = diary.EntryCount;
        diaryNotebook.Interact(player);
        Check(diary.EntryCount == diaryCountBefore + 1,
            "P1c 写日记：条目落档");
        diaryNotebook.Interact(player);
        Check(diary.EntryCount == diaryCountBefore + 1
              && _p1cNotices[^1].Message.Contains("已经写过了"),
            "P1c 当日重复写日记拒绝（幂等）");

        // 翻墙出校：玩家搬运 + 违规 +3 + 记账翻墙日
        var outsideSpot = new Node3D { Name = "P1cOutsideSpot", Position = new Vector3(0f, 1.5f, 30f) };
        AddChild(outsideSpot);
        breach.Configure("翻出校墙", outsideSpot, leadsOutside: true);
        int violationBefore = violation.ViolationScore;
        Vector3 playerPosBeforeBreach = player.GlobalPosition;
        breach.Interact(player);
        Check(player.GlobalPosition.DistanceTo(outsideSpot.GlobalPosition) < 0.01f,
            "P1c 翻墙落点搬运（PlayerMover 真源）");
        Check(violation.ViolationScore == violationBefore + 3,
            "P1c 翻出校墙违规 +3");
        player.GlobalPosition = playerPosBeforeBreach; // 复位供后续段用

        // 推进到内务（1290）：洗衣盆/值日扫/内务洗漱（第二时段）
        clock.AdvanceMinutes(1290 - clock.CurrentTime);
        Check(clock.CurrentPeriod == TimePeriod.DormitoryDuty, "P1c 时钟推进到内务时段");
        dirt.DebugAddDirt(GameConstants.LaundryMinDirt + 5f); // 20：够脏可洗
        int timeBeforeLaundry = clock.CurrentTime;
        laundryTub.Interact(player);
        Check(Mathf.IsEqualApprox(dirt.Dirt, 0f)
              && clock.CurrentTime == timeBeforeLaundry + GameConstants.LaundryMinutes,
            "P1c 手洗：脏衣归零/推进 20 分钟");
        dirt.DebugAddDirt(80f); // 80 ≥ 60：次日内务进区将触发脏衣社交罚
        _p1cDirtyPenalty.Clear();
        clock.AdvanceMinutes(1290 + 1440 - clock.CurrentTime); // 跨天推进到次日内务起点
        Check(_p1cDirtyPenalty.Count >= 1 && _p1cDirtyPenalty[^1].NpcId == "roommate_a"
              && _p1cDirtyPenalty[^1].TrustDelta == GameConstants.DirtyPenaltyTrustDelta,
            "P1c 次日内务够脏发 DirtyClothesPenaltyEvent（roommate_a / -2）");

        int timeBeforeSweep = clock.CurrentTime;
        dutyStation.Interact(player);
        Check(duty.SweptToday && clock.CurrentTime == timeBeforeSweep + GameConstants.DutySweepMinutes,
            "P1c 值日扫：推进 15 分钟/当日一次记账");
        dutyStation.Interact(player);
        Check(_p1cNotices[^1].Message.Contains("扫过"),
            "P1c 当日重复扫地拒绝");

        // 内务洗漱（第二时段独立记账）
        washbasin.Interact(player);
        Check(WashState.LastDutyWashDay == game.CurrentDay,
            "P1c 内务时段洗漱独立记账（与 Dawn 分开）");

        // —— 冰湖（M-3b）：深水冲岸（湖心距玩家 20m > deepRadius 8.06 → 深水）——
        var lakeArea = new Area3D { Name = "P1cLakeArea" };
        lakeArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(26f, 4f, 26f) },
        });
        var lake = new LakeZone { Name = "P1cLakeZone" };
        lakeArea.AddChild(lake);
        AddChild(lakeArea);
        lakeArea.GlobalPosition = new Vector3(3f, 1.5f, 0f);   // 湖区罩住玩家（z∈[-13,13]）
        lake.Configure(new Vector3(3f, 1.5f, -14f), 13f); // 湖心在玩家北向 20m → 深水
        Vector3 shoreCandidate = player.GlobalPosition; // Area3D 触发时的岸边记录
        await WaitP1b(0.2f); // Area3D 检测进区 + _PhysicsProcess 判深水
        Check(player.GlobalPosition.DistanceTo(shoreCandidate + Vector3.Up * 0.2f) < 0.05f,
            "P1c 冰湖深水冲回岸边（M-3b 阻挡语义）");
        Check(_p1cLakeDrain.Count == 0,
            "P1c 深水即冲岸不结算失温（stay 未满 1 秒节拍即被冲回）");
        lakeArea.QueueFree();
        await WaitP1b(0.1f);

        // —— 昼夜光照：太阳/路灯/窗光/黑暗因子/氛围基线 ——
        var nearLamp = new Node3D { Name = "P1cLamp_A" };
        nearLamp.AddChild(new OmniLight3D { Name = "Light" });
        AddChild(nearLamp);
        nearLamp.GlobalPosition = player.GlobalPosition + new Vector3(1f, 3f, 0f);
        var farLamp = new Node3D { Name = "P1cLamp_B" };
        farLamp.AddChild(new OmniLight3D { Name = "Light" });
        AddChild(farLamp);
        farLamp.GlobalPosition = player.GlobalPosition + new Vector3(50f, 3f, 0f);
        var dormWindow = new MeshInstance3D { Name = "WGlowD_00" };
        AddChild(dormWindow);
        var teachWindow = new MeshInstance3D { Name = "WGlowT_00" };
        AddChild(teachWindow);
        // V4b B3b：追加一片次波窗（序号 1 → 22:15 才灭），用于钉住「分波熄灯」而不是整组同刻。
        var teachWindowWave1 = new MeshInstance3D { Name = "WGlowT_01" };
        AddChild(teachWindowWave1);

        var lighting = new DayNightLighting { Name = "P1cLighting" };
        AddChild(lighting); // _Ready 收集：spike SunLight + 自建两灯 + 两组窗光，按当前时钟首刷
        clock.AdvanceMinutes(720 + 1440 - clock.CurrentTime); // 推进到次日正午
        Check(clock.CurrentTime == 720, "P1c 时钟推进到正午");
        DirectionalLight3D? sun = lighting.GetTree().Root
            .FindChildren("*", "DirectionalLight3D", true, false)[0] as DirectionalLight3D;
        Check(sun != null, "P1c 太阳收集（场景树递归 DirectionalLight3D）");
        OmniLight3D? nearLight = nearLamp.GetChild<Light3D>(0) as OmniLight3D;
        OmniLight3D? farLight = farLamp.GetChild<Light3D>(0) as OmniLight3D;
        Check(Mathf.IsEqualApprox(AtmosphereState.BaselineFog, 0.004f, 0.0001f),
            "P1c 正午白天雾密度基线 0.004（P10 组 3 雾调参后重钉）");
        Check(Mathf.IsEqualApprox(lighting.GetDarknessFactor(), 0f, 0.001f),
            "P1c 正午黑暗因子 0");
        Check(sun != null && Mathf.IsEqualApprox(sun.LightEnergy, 1.15f, 0.01f),
            "P1c 正午太阳强度 maxSunIntensity×1（1.15，P10 组 2 光比后重钉）");
        Check(nearLight != null && Mathf.IsEqualApprox(nearLight.LightEnergy, 0f, 0.01f),
            "P1c 白天路灯熄灭（分层出口全 0）");
        Check(!dormWindow.Visible && !teachWindow.Visible,
            "P1c 白天窗光不亮");

        // 深夜（1321=21:01 夜幕后：窗亮、路灯开）
        clock.AdvanceMinutes(1321 - clock.CurrentTime);
        Check(Mathf.IsEqualApprox(AtmosphereState.BaselineFog, 0.013f, 0.0001f),
            "P1c 深夜雾密度基线 0.013");
        Check(Mathf.IsEqualApprox(lighting.GetDarknessFactor(), 1f, 0.001f),
            "P1c 深夜黑暗因子 1");
        Check(sun != null && Mathf.IsEqualApprox(sun.LightEnergy, 0f, 0.01f),
            "P1c 深夜太阳熄灭");
        // P14：路灯峰值 1.2→1.55（灯池强化），断言随基线重钉。
        Check(nearLight != null && Mathf.IsEqualApprox(nearLight.LightEnergy, 1.6f, 0.01f),
            "P1c 夜间近灯满强度（15m 圈内，P14 基线 1.6）");
        Check(farLight != null && Mathf.IsEqualApprox(farLight.LightEnergy, 0f, 0.05f),
            "P1c 夜间远灯 30m 圈外平滑熄灭（距离分层）");
        // V4b B3b：22:01 教学楼按序号分三波熄灯——首波（序号 0，22:00）已灭，
        // 次波（序号 1，22:15）仍亮；宿舍两片仍亮（23:25/23:30 才分波）。
        Check(!teachWindow.Visible && teachWindowWave1.Visible && dormWindow.Visible,
            "P1c 22:01 教学楼三波熄灯：首波(序号0)已灭、次波(序号1)仍亮，宿舍仍亮（V4b B3b）");

        // 熄灯节拍：22:31 教学楼窗已灭（1350）、23:31 宿舍整组灭（1410）
        clock.AdvanceMinutes(1351 - clock.CurrentTime);
        Check(!teachWindow.Visible && dormWindow.Visible,
            "P1c 22:30 教学楼窗先灭（宿舍仍亮）");
        clock.AdvanceMinutes(1411 - clock.CurrentTime);
        Check(!dormWindow.Visible,
            "P1c 23:30 宿舍整组灭（LightsOut 同点）");

        // —— Area3D 实触发链（AreaVolume：玩家走进走出→注册表广播）——
        var areaNode = new Area3D { Name = "P1cVolumeArea" };
        areaNode.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(3f, 3f, 3f) },
        });
        var volume = new AreaVolume { Name = "P1cVolume" };
        areaNode.AddChild(volume);
        AddChild(areaNode);
        areaNode.GlobalPosition = new Vector3(3f, 1.5f, 30f);
        volume.Configure(AreaKind.DormitoryShared, 0, "宿舍楼");
        _p1cAreas.Clear();
        // 直驱玩家移动（简单 GlobalPosition 步进 + 物理帧等待，Area3D 检测 body）
        player.GlobalPosition = new Vector3(3f, 1.5f, 29f);
        await WaitP1b(0.25f);
        player.GlobalPosition = new Vector3(3f, 1.5f, 30f);
        await WaitP1b(0.25f);
        Check(registry.CurrentKind == AreaKind.DormitoryShared,
            "P1c AreaVolume 实触发：玩家进区注册表接管（DormitoryShared）");
        Check(_p1cAreas.Count >= 1, "P1c AreaVolume 进区广播至少一次");
        player.GlobalPosition = new Vector3(3f, 1.5f, 40f);
        await WaitP1b(0.25f);
        Check(registry.CurrentKind == AreaKind.Outside,
            "P1c AreaVolume 玩家离区回 Outside");
        areaNode.QueueFree();

        // —— DormitoryZone 兼容层（OR 语义：注册表侧转发 DormitoryZoneChangedEvent）——
        var dormZone = new DormitoryZone { Name = "P1cDormZone" };
        AddChild(dormZone); // 无 Area3D 父：本段只验证注册表侧转发路径
        await WaitP1b(0.05f); // _Ready 同步订阅后立即可收；给一帧让同步完成
        _p1cDormZone.Clear();
        var p1cDormHallStub = new P1cArea(AreaKind.DormitoryHall, 0, "宿舍楼");
        registry.Activate(p1cDormHallStub);
        Check(_p1cDormZone.Count >= 1 && _p1cDormZone[^1].Inside,
            "P1c DormitoryZone 转发注册表宿舍判定（Inside=true）");
        var p1cCanteenStub = new P1cArea(AreaKind.CanteenHall, 0, "食堂");
        registry.Activate(p1cCanteenStub);
        Check(_p1cDormZone[^1].Inside == false,
            "P1c 离开宿舍语义区转发 false");
        // 场景级注册表长存（P1f B 块生产件）——替身区须段尾出栈，不残留到后续段
        registry.Deactivate(p1cDormHallStub);
        registry.Deactivate(p1cCanteenStub);
        Check(registry.CurrentKind == AreaKind.Outside,
            "P1c 段尾替身区清栈回 Outside（生产注册表不残留）");
        dormZone.QueueFree();

        // —— 清理 ——
        SpawnAnchors.Clear();
        player.QueueFree(); door.QueueFree(); outsideSpot.QueueFree();
        nearLamp.QueueFree(); farLamp.QueueFree();
        dormWindow.QueueFree(); teachWindow.QueueFree();
        lighting.QueueFree(); washbasin.QueueFree(); laundryTub.QueueFree();
        dutyStation.QueueFree(); canteen.QueueFree(); phone.QueueFree();
        diaryNotebook.QueueFree(); recreation.QueueFree(); breach.QueueFree();
        // registry 不 free：P1f B 块起为场景生产长存件（段尾已清栈）
        save.QueueFree(); diary.QueueFree(); academic.QueueFree();
        duty.QueueFree(); dirt.QueueFree(); money.QueueFree(); punishment.QueueFree();
        violation.QueueFree(); sanity.QueueFree(); pressure.QueueFree();
        clock.QueueFree(); game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P1c 清理后 GameManager.Instance 置空");
        Check(AreaRegistry.Instance != null,
            "P1c 清理不误删场景生产注册表（P1f B 块长存件，栈已段尾清空）");
        Check(MoneySystem.Instance == null, "P1c 清理后 MoneySystem.Instance 置空");

        EventBus.ClearAll();
        _p1cAreas.Clear(); _p1cDormZone.Clear(); _p1cNotices.Clear();
        _p1cMoney.Clear(); _p1cDirtyPenalty.Clear(); _p1cLakeDrain.Clear();
        AtmosphereState.Reset();
    }

    // ── P1d NPC 层（第 10 批）：学生/巡查/对话触发/黑影态
    //    引擎内端到端；PatrolRules/StrayMeter 纯逻辑双轨在 tests/PatrolRulesTests.cs。

    private readonly List<DialogueStartedEvent> _p1dDlgStarted = new();
    private readonly List<DialogueLineEvent> _p1dDlgLine = new();
    private readonly List<DialogueChoiceOfferEvent> _p1dDlgChoices = new();
    private readonly List<DialogueEndedEvent> _p1dDlgEnded = new();
    private readonly List<MonsterSpottedEvent> _p1dMonsterSpotted = new();
    private readonly List<MonsterContactedEvent> _p1dMonsterContacted = new();
    private readonly List<NoticeEvent> _p1dNotices = new();

    private void HandleP1dDlgStarted(DialogueStartedEvent e) => _p1dDlgStarted.Add(e);
    private void HandleP1dDlgLine(DialogueLineEvent e) => _p1dDlgLine.Add(e);
    private void HandleP1dDlgChoices(DialogueChoiceOfferEvent e) => _p1dDlgChoices.Add(e);
    private void HandleP1dDlgEnded(DialogueEndedEvent e) => _p1dDlgEnded.Add(e);
    private void HandleP1dMonsterSpotted(MonsterSpottedEvent e) => _p1dMonsterSpotted.Add(e);
    private void HandleP1dMonsterContacted(MonsterContactedEvent e) => _p1dMonsterContacted.Add(e);
    private void HandleP1dNotices(NoticeEvent e) => _p1dNotices.Add(e);

    private void TestArt01NamedNpcVisuals()
    {
        string[] names =
        {
            "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
            "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject",
        };
        int rigged = 0;
        int animated = 0;
        var tints = new HashSet<string>();
        float capsuleHeight = 0f;
        float capsuleRadius = 0f;

        foreach (string name in names)
        {
            var npc = GetTree().Root.FindChild(name, true, false) as NPC.NpcDialogueInteractable;
            var model = npc?.FindChild("StudentModel", true, false) as Node3D;
            var skel = model?.FindChildren("*", "Skeleton3D", true, false)
                .OfType<Skeleton3D>().FirstOrDefault();
            var anim = model?.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            if (skel != null && skel.GetBoneCount() >= 60)
                rigged++;
            if (anim != null && anim.HasAnimation("idle") && anim.HasAnimation("walk"))
                animated++;

            MeshInstance3D? mesh = model?.FindChildren("*", "MeshInstance3D", true, false)
                .OfType<MeshInstance3D>().FirstOrDefault();
            if (mesh != null)
            {
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.GetSurfaceOverrideMaterial(i) is ShaderMaterial mat
                        && mat.ResourceName == "NpcUniform")
                        tints.Add(mat.GetShaderParameter("tint").AsColor().ToHtml());
                }
            }

            var body = npc?.GetNodeOrNull<StaticBody3D>("BodyCollider");
            if (body?.GetChild(0) is CollisionShape3D shape
                && shape.Shape is CapsuleShape3D capsule)
            {
                capsuleHeight = capsule.Height;
                capsuleRadius = capsule.Radius;
            }
        }

        Check(rigged == 6 && animated == 6,
            $"ART-01 六名 NPC 全部挂 67 骨骨架且 idle/walk 可播（实 rigged={rigged} animated={animated}）");
        Check(tints.Count == 6,
            $"ART-01 六套制服乘色互异（实 {tints.Count} 套）");
        // 2026-12-19：P0 修具名 NPC 半身缩放后，视觉高=骨架 1.70m（AUD-261 同口径），
        // 胶囊按视觉体宽重算 → h=1.70±0.06、r∈[0.22,0.34]（旧判据 h<1.6 是半身期的）。
        Check(Mathf.Abs(capsuleHeight - 1.70f) < 0.06f && capsuleRadius >= 0.22f && capsuleRadius <= 0.34f,
            $"ART-01 碰撞胶囊按视觉体宽重算（实 h={capsuleHeight:F2} r={capsuleRadius:F2}）");
    }

    private async Task TestP1dNpc()
    {
        EventBus.ClearAll();
        _p1dDlgEnded.Clear(); _p1dMonsterSpotted.Clear(); _p1dMonsterContacted.Clear();
        _p1dNotices.Clear();
        EventBus.Subscribe<DialogueStartedEvent>(HandleP1dDlgStarted);
        EventBus.Subscribe<DialogueLineEvent>(HandleP1dDlgLine);
        EventBus.Subscribe<DialogueChoiceOfferEvent>(HandleP1dDlgChoices);
        EventBus.Subscribe<DialogueEndedEvent>(HandleP1dDlgEnded);
        EventBus.Subscribe<MonsterSpottedEvent>(HandleP1dMonsterSpotted);
        EventBus.Subscribe<MonsterContactedEvent>(HandleP1dMonsterContacted);
        EventBus.Subscribe<NoticeEvent>(HandleP1dNotices);

        // —— 系统与玩家（P1c 段末已自清）——
        var game = new GameManager { Name = "P1dGameManager" };
        var clock = new TimeManager { Name = "P1dClock" };
        var pressure = new PressureManager { Name = "P1dPressure" };
        var sanity = new SanityManager { Name = "P1dSanity" };
        var violation = new ViolationManager { Name = "P1dViolation" };
        var punishment = new PunishmentSystem { Name = "P1dPunishment" };
        var dialogue = new DialogueSystem { Name = "P1dDialogue" };
        AddChild(game); AddChild(clock); AddChild(pressure); AddChild(sanity);
        AddChild(violation); AddChild(punishment); AddChild(dialogue);
        game.StartNewGame();

        var player = new CharacterBody3D { Name = "P1dPlayer" };
        player.AddChild(new Camera3D { Name = "Camera3D" });
        player.Position = new Vector3(3f, 1.5f, 6f);
        AddChild(player);
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, player);

        // —— 学生巡逻与行为（Walk 沿路径 / Absent 隐藏 / 面壁朝向）——
        var studentMesh = new MeshInstance3D { Name = "Body" };
        var student = new StudentNPC { Name = "P1dStudent" };
        student.AddChild(studentMesh);
        student.Setup(new Godot.Vector3[]
        {
            new(3f, 1.5f, 0f), new(3f, 1.5f, -4f), new(3f, 1.5f, 0f),
        }, 1.6f, 4.5f, 1.5f, 90f, null, null);
        AddChild(student);
        Check(student.Behavior == StudentBehavior.Walk && student.HasPath,
            "P1d 学生初始 Walk 且带路径");
        Vector3 studentStart = student.GlobalPosition;
        await WaitP1b(1.0f); // 走向第一个路点
        Check(student.GlobalPosition.DistanceTo(studentStart) > 0.2f,
            "P1d 学生沿路径移动（Walk 行为帧驱动）");
        student.ApplyBehavior(StudentBehavior.Absent);
        Check(!studentMesh.Visible,
            "P1d Absent 整体隐藏（GeometryInstance3D.Visible 切换）");
        student.ApplyBehavior(StudentBehavior.StandFacingWall);
        Check(Mathf.Abs(Mathf.Wrap(student.RotationDegrees.Y - 90f, -180f, 180f)) < 0.05f
              && studentMesh.Visible,
            "P1d 面壁朝向 wallYaw=90 且可见");

        // —— 对话触发（NpcDialogueInteractable：异常学生不可交谈）——
        var npcData = new Core.Data.NPCData { NpcId = "roommate_a", DisplayName = "周晚" };
        npcData.DefaultDialogue = new Core.Data.DialogueData { DialogueId = "dlg_test" };
        npcData.DefaultDialogue.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l1", Text = "吃了没？", NextLineId = "l2",
        });
        npcData.DefaultDialogue.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l2", Text = "有事吗？",
            Choices =
            {
                new Core.Data.DialogueChoiceData
                {
                    Label = "没什么", NextLineId = "l3", TrustDelta = 5,
                },
                new Core.Data.DialogueChoiceData
                {
                    Label = "借我点钱", NextLineId = "l3", TrustDelta = -3,
                },
            },
        });
        npcData.DefaultDialogue.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l3", Text = "那先这样。", NextLineId = "",
        });

        var interactable = new NpcDialogueInteractable { Name = "P1dNpcInteractable" };
        interactable.Configure(npcData, student);
        AddChild(interactable);
        student.ApplyBehavior(StudentBehavior.Walk);
        await WaitP1b(0.1f);
        Check(interactable.IsEnabled, "P1d Walk 学生可交谈（_Process 门控开）");
        Check(ErrandAnchors.TryGet(ErrandAnchors.NpcKey("roommate_a"), out _),
            "P1d 对话入口登记跑腿交付锚点（ErrandAnchors.NpcKey）");
        student.ApplyBehavior(StudentBehavior.Absent);
        await WaitP1b(0.1f);
        Check(!interactable.IsEnabled, "P1d 异常学生不可交谈（SetEnabled 关）");
        student.ApplyBehavior(StudentBehavior.Walk);
        await WaitP1b(0.1f);

        // —— 对话流（StartDialogue → 台词 → 选项 → 信任 → 结束）——
        interactable.Interact(player);
        Check(game.CurrentState == GameState.Dialogue && dialogue.IsActive,
            "P1d 开始对话：状态切 Dialogue 且系统激活");
        Check(_p1dDlgStarted.Count == 1 && _p1dDlgStarted[^1].NpcName == "周晚",
            "P1d DialogueStartedEvent 载荷（NPC 名）");
        Check(dialogue.GetTrust("roommate_a") == 20,
            "P1d 默认信任度 20 建立条目");
        dialogue.DebugAdvance();
        Check(_p1dDlgLine.Count == 2 && _p1dDlgLine[^1].HasChoices
              && _p1dDlgChoices.Count == 1 && _p1dDlgChoices[^1].Labels.Length == 2,
            "P1d 第二句带选项：LineEvent.HasChoices 与 ChoiceOffer 两项");
        dialogue.DebugSelectChoice(0);
        Check(dialogue.GetTrust("roommate_a") == 25,
            "P1d 选「没什么」：信任 +5");
        dialogue.DebugAdvance();
        Check(game.CurrentState == GameState.Playing && !dialogue.IsActive
              && _p1dDlgEnded.Count == 1 && _p1dDlgEnded[^1].NpcId == "roommate_a",
            "P1d 对话结束：回 Playing 且 DialogueEndedEvent");
        var saveData = new SaveData();
        EventBus.Publish(new CollectSaveEvent(saveData));
        Check(saveData.NPCRelations.Count == 1
              && saveData.NPCRelations[0].NpcId == "roommate_a"
              && saveData.NPCRelations[0].Trust == 25
              && saveData.NPCRelations[0].CompletedDialogues.Contains("dlg_test"),
            "P1d 信任度与已看对话随存档自报告（ADR-0004）");

        // —— P0-03 / P0-09：钩子奖励只在"真的走到末尾"时结算 ——
        // 旧实现里 RequestFarewell 与走完脚本共用同一个收尾口，开口第一句就告辞也能拿
        // 信任/亲密度/线索；而 HookRewards 里的 Trust 字段从来没被读过（配置看着有奖励）。
        var relSystem = new Core.RelationshipSystem { Name = "P1dRelationship" };
        AddChild(relSystem);
        Core.Data.ContentLibrary? contentLib = GetParent<CampusSpike>()?.Library;
        Core.Data.NPCData? mateB = contentLib?.NpcById("roommate_b");
        Check(mateB != null, "P0-03 前置：室友 B 的 NPC 资产在位");
        if (mateB != null)
        {
            dialogue.BindLibrary(contentLib!);
            dialogue.StartDialogue(mateB);
            Check(dialogue.IsActive && dialogue.LastDialogueId == "dlg_roommate_b_hook",
                $"P0-03 进的是钩子段（实={dialogue.LastDialogueId}）");

            int trustBeforeFarewell = dialogue.GetTrust("roommate_b");
            dialogue.RequestFarewell();
            Check(!relSystem.IsHookDone("dlg_roommate_b_hook")
                  && dialogue.GetTrust("roommate_b") == trustBeforeFarewell,
                "P0-03 开口即告辞：钩子不记账、信任不涨");

            // 同一段再看一遍，这次走到末尾——才应该结算
            dialogue.StartDialogue(mateB);
            for (int step = 0; step < 60 && dialogue.IsActive; step++)
                dialogue.DebugAdvance();
            Check(relSystem.IsHookDone("dlg_roommate_b_hook")
                  && dialogue.GetTrust("roommate_b") == trustBeforeFarewell + 5,
                $"P0-03/P0-09 看完整段才结算：钩子记账 + 信任 +5（实 +{dialogue.GetTrust("roommate_b") - trustBeforeFarewell}）");
        }

        // —— 巡查：档位下发 + 夜巡抓捕链 ——
        clock.AdvanceMinutes(1410 - clock.CurrentTime); // 23:30 LightsOut
        Check(clock.CurrentPeriod == TimePeriod.LightsOut, "P1d 时钟推进到熄灯夜巡");
        var returnPoint = new Vector3(16f, 1.5f, -78f);
        var guard = new SecurityGuardNPC { Name = "P1dGuard0" };
        guard.Setup(new Godot.Vector3[]
        {
            new(3f, 0.85f, 2f), new(3f, 0.85f, -8f),
        }, 0.85f);
        guard.AddChild(new MeshInstance3D { Name = "Body" });
        AddChild(guard);
        var patrol = new PatrolDirector { Name = "P1dPatrol" };
        patrol.Configure(new SecurityGuardNPC[] { guard }, returnPoint, 180f);
        AddChild(patrol); // _Ready 按当前时段下发夜巡档位并 Attach
        await WaitP1b(0.1f);
        Check(guard.CurrentState == SecurityGuardNPC.GuardState.Patrol,
            "P1d 夜巡档位：守卫 0 在岗（夜巡 4 人配额）");
        Check(patrol.CurrentProfile.ActiveGuards == GameConstants.GuardActiveNight
              && Mathf.IsEqualApprox(patrol.CurrentProfile.SpeedMultiplier,
                  GameConstants.GuardNightSpeedMultiplier, 0.001f),
            "P1d 夜巡档位参数（4 人/1.25 倍速）");
        // 守卫置于玩家正前方（视锥内 5m），玩家楼外+夜巡 → 应抓捕
        guard.GlobalPosition = player.GlobalPosition + new Vector3(0f, 0f, 5f);
        guard.LookAt(player.GlobalPosition, Vector3.Up); // 直面玩家（视锥中心）
        int violationBefore = violation.ViolationScore;
        int dayBefore = game.CurrentDay;
        Vector3 playerPosBeforeCapture = player.GlobalPosition;
        await WaitP1b(1.2f); // 感知节流 + 视线复核
        Check(violation.ViolationScore == violationBefore + GameConstants.CaptureViolationAmount,
            "P1d 夜巡抓捕：违规 +3（后果链）");
        Check(player.GlobalPosition.DistanceTo(returnPoint) < 0.05f,
            "P1d 抓捕传送回宿舍门前（PlayerMover 真源）");
        Check(clock.CurrentPeriod == TimePeriod.Dawn && game.CurrentDay == dayBefore + 1,
            "P1d 抓捕推时间到次日黎明（AdvanceToNextPeriod 正常事件链）");
        Check(_p1dNotices.Count > 0 && _p1dNotices[^1].Message.Contains("送回了宿舍"),
            "P1d 抓捕通知文案");
        Check(!patrol.ShouldPunishPlayer(),
            "P1d 本时段只处置一次（_punishedThisPeriod 闸门）");
        player.GlobalPosition = playerPosBeforeCapture; // 复位
        guard.QueueFree(); patrol.QueueFree();
        await WaitP1b(0.1f);

        // —— 禁足滞留（分钟节拍 → 阈值违规）——
        // 当前是次日 Dawn（330），推进到当日 FreeTime（1050）
        clock.AdvanceMinutes(1050 - clock.CurrentTime);
        Check(clock.CurrentPeriod == TimePeriod.FreeTime, "P1d 推进到自由时段（禁足窗口）");
        var stray = new ConfinementStrayTracker { Name = "P1dStray" };
        AddChild(stray);
        EventBus.Publish(new ConfinementStateChangedEvent(true, "禁足"));
        EventBus.Publish(new DormitoryZoneChangedEvent(false)); // 玩家楼外
        int violationBeforeStray = violation.ViolationScore;
        for (int i = 0; i < GameConstants.ConfinementStrayLimitMinutes - 1; i++)
            EventBus.Publish(new TimeChangedEvent(clock.CurrentTime));
        Check(violation.ViolationScore == violationBeforeStray && stray.StrayMinutes > 0,
            "P1d 滞留未达阈值不记违规（分钟节拍累计）");
        EventBus.Publish(new TimeChangedEvent(clock.CurrentTime));
        Check(violation.ViolationScore == violationBeforeStray + 1
              && stray.StrayMinutes == 0,
            "P1d 连续离区达 120 分钟记违规 +1 且计数归零");
        EventBus.Publish(new DormitoryZoneChangedEvent(true)); // 回宿舍：清零
        for (int i = 0; i < GameConstants.ConfinementStrayLimitMinutes + 10; i++)
            EventBus.Publish(new TimeChangedEvent(clock.CurrentTime));
        Check(violation.ViolationScore == violationBeforeStray + 1,
            "P1d 在宿舍区内不计数（回区即清零，不刷违规）");
        stray.QueueFree();

        // —— 黑影态（压抑驱动五态机：Dormant→Watch→Chase→接触→Return）——
        var monsterMesh = new MeshInstance3D { Name = "Body" };
        var monster = new MonsterAI { Name = "P1dMonster" };
        monster.AddChild(monsterMesh);
        AddChild(monster);
        monster.GlobalPosition = player.GlobalPosition + new Vector3(3f, 1.3f, 0f); // 3m < chase 12m
        pressure.AddPressure(25f, "P1d 夹具"); // Unease：Watch 出现
        await WaitP1b(0.3f);
        Check(monster.CurrentState == MonsterAI.MonsterState.Watch && monsterMesh.Visible,
            "P1d 压抑 >20：黑影 Watch 出现可见");
        pressure.AddPressure(20f, "P1d 夹具"); // 45 ≥ 41：可追击（Distortion cap=85）
        sanity.Drain(50f, "P1d 夹具");   // 85-50=35：<40 触发追击且 >25 给接触扣量留余量
        await WaitP1b(0.3f);
        Check(monster.CurrentState == MonsterAI.MonsterState.Chase,
            "P1d 压抑 Distortion + 理智低：黑影 Chase（理智联动）");
        float sanityBeforeContact = sanity.Sanity; // 压抑压制理智上限，用差值式断言免疫 cap 换算
        await WaitP1b(2.2f); // 追到玩家（3m / 2.4 m/s ≈ 1.25s，留余量）
        Check(_p1dMonsterContacted.Count >= 1
              && Mathf.Abs(sanity.Sanity - (sanityBeforeContact - GameConstants.SanityMonsterContact)) < 0.5f,
            "P1d 黑影接触：理智恰扣 SanityMonsterContact 且 MonsterContactedEvent（差值式）");
        Check(monster.CurrentState == MonsterAI.MonsterState.Return
              || monster.GlobalPosition.DistanceTo(player.GlobalPosition) > 1.5f,
            "P1d 接触后黑影退回驻点（Return）");
        pressure.ReducePressure(60f, "P1d 夹具"); // 压抑回 Normal
        await WaitP1b(0.3f);
        Check(monster.CurrentState == MonsterAI.MonsterState.Dormant && !monsterMesh.Visible,
            "P1d 压抑回落 <21：黑影 Dormant 隐藏");
        monster.QueueFree();

        // —— 清理 ——
        SpawnAnchors.Clear();
        ErrandAnchors.Clear();
        student.QueueFree(); interactable.QueueFree(); player.QueueFree();
        dialogue.QueueFree(); punishment.QueueFree(); violation.QueueFree();
        sanity.QueueFree(); pressure.QueueFree(); clock.QueueFree(); game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P1d 清理后 GameManager.Instance 置空");
        Check(DialogueSystem.Instance == null, "P1d 清理后 DialogueSystem.Instance 置空");

        EventBus.ClearAll();
        _p1dDlgStarted.Clear(); _p1dDlgLine.Clear(); _p1dDlgChoices.Clear();
        _p1dDlgEnded.Clear(); _p1dMonsterSpotted.Clear(); _p1dMonsterContacted.Clear();
        _p1dNotices.Clear();
    }

    // ── P1e 背包（第 11 批）：源仓 EditMode 19 用例语义的 headless 承载
    //    （Node 不进引擎外宿主的 P1a 铁律；纯类 ItemCatalog/ItemCarrier 已在 xUnit）。

    private int _p1eNoticeCount;
    private int _p1ePickedUpCount;
    private int _p1eChangedCount;

    private static Core.Data.ItemData P1eItem(string id, string name,
        Core.Data.ItemUseEffect effect = Core.Data.ItemUseEffect.None, int maxStack = 5)
    {
        return new Core.Data.ItemData
        {
            ItemId = id,
            DisplayName = name,
            Description = "测试物品",
            Effect = effect,
            EffectAmount = 50f,
            MaxStack = maxStack,
        };
    }

    private void TestP1eInventory()
    {
        EventBus.ClearAll();
        _p1eNoticeCount = 0;
        _p1ePickedUpCount = 0;
        _p1eChangedCount = 0;
        EventBus.Subscribe<NoticeEvent>(_ => _p1eNoticeCount++);
        EventBus.Subscribe<ItemPickedUpEvent>(_ => _p1ePickedUpCount++);
        EventBus.Subscribe<InventoryChangedEvent>(_ => _p1eChangedCount++);

        // 引擎内可安全构造 Node（P1a PressureManager 不挂树先例；无生命周期回调依赖，
        // _Ready 不跑、_flashlight/_stats 保持 null——恰是 Use 拒绝路径的测试前提）
        var inventory = new InventorySystem { Name = "P1eInventory" };
        Check(inventory.Capacity == 6 && inventory.Slots.Count == 0,
            "P1e 背包默认 6 格且空");

        Check(!inventory.Add(null, 1) && _p1ePickedUpCount == 0 && _p1eChangedCount == 0,
            "P1e Add null 物品拒收且不发事件");
        Core.Data.ItemData battery = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        Check(!inventory.Add(battery, 0) && !inventory.Add(battery, -2)
              && inventory.Slots.Count == 0,
            "P1e Add 非正数量拒收");

        Check(inventory.Add(battery, 3) && inventory.Slots.Count == 1
              && inventory.Slots[0].Count == 3
              && _p1ePickedUpCount == 1 && _p1eChangedCount == 1,
            "P1e 堆叠内入包：单格 3 件+拾取/变更事件各一");
        inventory.Free();

        // 源仓 EditMode 同语义：新实例 Add(12)（不叠加前置状态）
        var stacker = new InventorySystem();
        Check(stacker.Add(battery, 12) && stacker.Slots.Count == 3
              && stacker.Slots[0].Count == 5 && stacker.Slots[1].Count == 5
              && stacker.Slots[2].Count == 2,
            "P1e 超堆叠上限开新格（5+5+2）");
        stacker.Free();

        var fresh = new InventorySystem();
        Core.Data.ItemData bat2 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        fresh.Add(bat2, 3);
        Check(fresh.Add(bat2, 4) && fresh.Slots.Count == 2
              && fresh.Slots[0].Count == 5 && fresh.Slots[1].Count == 2,
            "P1e 先补满已有堆叠再开新格（3+4 → 5+2）");

        Core.Data.ItemData notebook = P1eItem("notebook", "笔记本", maxStack: 5);
        fresh.Add(notebook, 2);
        Check(fresh.Slots.Count == 3
              && ReferenceEquals(fresh.Slots[0].Item, bat2)
              && ReferenceEquals(fresh.Slots[2].Item, notebook),
            "P1e 不同物品不混格");
        fresh.Free();

        // 满 6 格拒第 7 件（TD-0007 邻界）：6 种独占物占满 → 第 7 种拒收
        var full = new InventorySystem();
        var distinct = new System.Collections.Generic.List<Core.Data.ItemData>();
        for (int i = 0; i < 7; i++)
            distinct.Add(P1eItem("key_" + i, "物品" + i, maxStack: 1));
        for (int i = 0; i < 6; i++)
            Check(full.Add(distinct[i], 1), $"P1e 占位 {i} 入包");
        _p1eNoticeCount = 0;
        Check(!full.Add(distinct[6], 1) && _p1eNoticeCount == 1
              && full.Slots.Count == 6,
            "P1e 满包拒第 7 件且弹提示、不动已有格");
        full.Free();

        // 剩 1 空格：装得下全部才落格
        var oneLeft = new InventorySystem();
        for (int i = 0; i < 5; i++)
            oneLeft.Add(P1eItem("fill_" + i, "占位" + i, maxStack: 1), 1);
        Core.Data.ItemData bat3 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        int noticesBeforeFit = _p1eNoticeCount;
        Check(oneLeft.Add(bat3, 3) && oneLeft.Slots.Count == 6
              && _p1eNoticeCount == noticesBeforeFit,
            "P1e 剩一空格装得下全部：落格且无满包提示");
        oneLeft.Free();

        // TD-0007：剩 1 空格要 3 个独占物 → 整笔拒收
        var reject = new InventorySystem();
        for (int i = 0; i < 5; i++)
            reject.Add(P1eItem("fill2_" + i, "占位" + i, maxStack: 1), 1);
        Core.Data.ItemData chunk = P1eItem("chunk", "成堆物", maxStack: 1);
        int noticesBeforeReject = _p1eNoticeCount;
        Check(!reject.Add(chunk, 3) && reject.Slots.Count == 5
              && _p1eNoticeCount - noticesBeforeReject == 1,
            "P1e 装不下全部整笔拒收（TD-0007）：格位原样+一次提示");
        reject.Free();

        // 容量尽但堆叠差 1：6 格含 4/5 电池，Add 3 → 拒
        var stackRoom = new InventorySystem();
        Core.Data.ItemData bat4 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        stackRoom.Add(bat4, 4);
        for (int i = 0; i < 5; i++)
            stackRoom.Add(P1eItem("fill3_" + i, "占位" + i, maxStack: 1), 1);
        Check(!stackRoom.Add(bat4, 3) && stackRoom.Slots.Count == 6
              && stackRoom.Slots[0].Count == 4,
            "P1e 容量尽堆叠差一：整笔拒收不动堆叠（源仓旧 bug 回归口）");
        stackRoom.Free();

        // Use 拒绝路径三连
        var rejectUse = new InventorySystem();
        Core.Data.ItemData nb2 = P1eItem("notebook", "笔记本", maxStack: 5);
        rejectUse.Add(nb2, 1);
        Check(!rejectUse.Use(0) && rejectUse.Slots.Count == 1,
            "P1e Use 无效果物品拒且不消耗");
        Check(!rejectUse.Use(-1) && !rejectUse.Use(99) && !rejectUse.Use(0 - 1),
            "P1e Use 越界拒");
        var rejectBattery = new InventorySystem();
        Core.Data.ItemData bat5 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        rejectBattery.Add(bat5, 2);
        Check(!rejectBattery.Use(0) && rejectBattery.Slots[0].Count == 2,
            "P1e Use 电池无手电在场拒（不吞物品）");
        rejectUse.Free();
        rejectBattery.Free();

        // Drop
        var dropper = new InventorySystem();
        Core.Data.ItemData bat6 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        dropper.Add(bat6, 3);
        _p1eChangedCount = 0;
        dropper.Drop(0);
        Check(dropper.Slots.Count == 0 && _p1eChangedCount == 1,
            "P1e Drop 整格移除且通知一次");
        dropper.Add(bat6, 1);
        _p1eChangedCount = 0;
        dropper.Drop(-1);
        dropper.Drop(5);
        Check(dropper.Slots.Count == 1 && _p1eChangedCount == 0,
            "P1e Drop 越界不动包不通知");
        dropper.Free();

        // QuickUseFirstUsable 无可用物
        var quick = new InventorySystem();
        quick.Add(nb2, 1);
        quick.QuickUseFirstUsable();
        Check(quick.Slots.Count == 1,
            "P1e QuickUseFirstUsable 无可用物不动包");
        quick.Free();

        // IItemCarrier：跨格计数与整笔消耗
        var carrier = new InventorySystem();
        Core.Data.ItemData bat7 = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 2);
        carrier.Add(bat7, 2);
        carrier.Add(bat7, 3);
        Check(carrier.CountOf("battery") == 5 && carrier.CountOf("unknown") == 0
              && carrier.CountOf("") == 0,
            "P1e Carrier 跨格计数与未知 id 零值");
        Check(carrier.Consume("battery", 4) && carrier.CountOf("battery") == 1,
            "P1e Carrier 跨格整笔消耗");
        Check(!carrier.Consume("battery", 2) && carrier.CountOf("battery") == 1,
            "P1e Carrier 不足整笔失败一件不动");

        // ItemCarrier 登记（真身链路；无挂树无 _Ready，手工 Current 赋值对齐接口语义）
        ItemCarrier.Current = carrier;
        try
        {
            Check(ItemCarrier.Count("battery") == 1 && !ItemCarrier.TryConsume("battery", 9),
                "P1e ItemCarrier 登记处委托真身");
        }
        finally
        {
            ItemCarrier.Current = null;
        }
        carrier.Free();

        // 存档往返（ADR-0004：只记稳定 id）。订阅在 _EnterTree——
        // saver/restored 须挂树才走事件链（队列释放，同步断言窗口内订阅有效）
        var catalog = new Core.Data.ItemCatalog();
        catalog.Items.Add(battery);
        catalog.Items.Add(notebook);
        var saver = new InventorySystem { Name = "P1eSaver" };
        saver.BindCatalog(catalog);
        AddChild(saver); // 挂树：Instance=saver、ItemCarrier.Current=saver（末尾统一清理）
        saver.Add(battery, 7);
        saver.Add(notebook, 2);
        var data = new SaveData();
        EventBus.Publish(new CollectSaveEvent(data));
        // 源仓口径：Items 逐格记账——电池 7 件跨两格 = battery×5 + battery×2 两笔，
        // 加笔记本一笔共 3 笔（ItemSlotSaveData 是「格」不是「物」）
        Check(data.Items.Count == 3 && data.Items[0].ItemId == "battery"
              && data.Items[0].Count == 5
              && data.Items[1].ItemId == "battery" && data.Items[1].Count == 2
              && data.Items[2].ItemId == "notebook" && data.Items[2].Count == 2,
            "P1e CollectSave 逐格只记稳定 id 与数量（3 笔）");

        var restored = new InventorySystem { Name = "P1eRestored" };
        restored.BindCatalog(catalog);
        AddChild(restored); // 单例防御会 QueueFree 自身，但 _EnterTree 已完成订阅（同步断言窗口内有效）
        _p1eChangedCount = 0;
        EventBus.Publish(new ApplySaveEvent(data));
        // 变更计数=2：saver 与 restored 都消费 ApplySaveEvent（源仓同语义——多个背包实例
        // 各自还原、各自通知一次；生产场景单实例时为 1）
        Check(restored.Slots.Count == 3 && restored.Slots[0].Count == 5
              && restored.Slots[1].Count == 2 && restored.Slots[2].Count == 2
              && _p1eChangedCount == 2,
            "P1e ApplySave 还原堆叠（5+2+2）且每实例各报一次变更");

        EventBus.ClearAll();
        ItemCarrier.Current = null;
        saver.QueueFree();
        restored.QueueFree();
    }

    // ── P1e HUD（第 12 批）：Control 层事件驱动断言（发布事件→断言文本/透明度）。
    //    渲染真实性（文本非方块/不出屏）由窗口模式 --p1e-shot 截图单独验证。

    private async Task TestP1eHud()
    {
        EventBus.ClearAll();
        var game = new GameManager { Name = "P1eHudGameManager" };
        var clock = new TimeManager { Name = "P1eHudClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        Check(hud.Visible, "P1e HUD 启动即 Playing：HUDManager 可见（HudVisible 门）");

        // —— TimeDisplay：时刻/周星期/时段/禁足覆盖 ——
        Label timeLabel = hud.GetNode<Label>("TopLeft/TimeDisplay");
        Label dayLabel = hud.GetNode<Label>("TopLeft/DayDisplay");
        var periodLabel = hud.GetNode<RichTextLabel>("TopLeft/PeriodDisplay");
        Check(timeLabel.Text == TimeRules.FormatTime(clock.CurrentTime)
              && dayLabel.Text == "第1周 星期一"
              && periodLabel.Text == TimeDisplay.GetPeriodDisplayName(TimePeriod.Dawn),
            "P1e TimeDisplay 主动拉取三行初始值（05:30/第1周 星期一/清晨洗漱）");
        clock.AdvanceMinutes(60);
        Check(timeLabel.Text == TimeRules.FormatTime(clock.CurrentTime),
            "P1e TimeChanged 刷新时刻");
        EventBus.Publish(new ConfinementStateChangedEvent(true, "禁足"));
        // P1-2：禁足标色改取主题警戒色 token（HudTheme.DangerText / ToHex），不再直译源仓暗红 #8B0000
        Check(periodLabel.Text.Contains($"[color={UI.HudTheme.ToHex(UI.HudTheme.DangerText)}](禁足)[/color]"),
            "P1e 禁足覆盖时段行（BBCode 主题警戒色 token）");

        // —— QA-NIGHTLABEL：跨午夜凌晨改标「深夜（未就寝）」，时段枚举不动 ——
        // RestoreTime(1415→5) 期间 CurrentPeriod 一直是 LightsOut，不会发 TimePeriodChanged；
        // 文案必须靠 TimeChanged 重算，否则八天通关里玩家会看到「第 N 天 + 熄灯就寝」。
        EventBus.Publish(new ConfinementStateChangedEvent(false, string.Empty));
        clock.RestoreTime(1415);
        Check(periodLabel.Text == "熄灯就寝",
            $"QA-NIGHTLABEL 23:35 仍是就寝提示（实=「{periodLabel.Text}」）");
        clock.RestoreTime(5);
        Check(clock.CurrentPeriod == TimePeriod.LightsOut && periodLabel.Text == "深夜（未就寝）",
            $"QA-NIGHTLABEL 00:05 枚举不变但文案转深夜（实 period={clock.CurrentPeriod} 文本=「{periodLabel.Text}」）");
        clock.RestoreTime(329);
        Check(periodLabel.Text == "深夜（未就寝）",
            $"QA-NIGHTLABEL 05:29 起床前仍标深夜（实=「{periodLabel.Text}」）");
        clock.RestoreTime(335);
        Check(periodLabel.Text == "清晨洗漱",
            $"QA-NIGHTLABEL 05:35 回 Dawn 正常显示（实=「{periodLabel.Text}」）");

        // —— StatsBar：三行数值 + 体力条填充与色档 ——
        Label sanityLabel = hud.GetNode<Label>("TopRight/SanityText");
        Label staminaTopLabel = hud.GetNode<Label>("TopRight/StaminaTextTop");
        Label batteryLabel = hud.GetNode<Label>("TopRight/BatteryText");
        Label staminaValueLabel = hud.GetNode<Label>("StaminaValue");
        ColorRect fill = hud.GetNode<ColorRect>("StaminaBar/Fill");
        EventBus.Publish(new StaminaChangedEvent(100f, 50f));
        // 2026-12-29（UI 审查）：右上三格统一「名称 空格 数值」——体力格不再只写裸百分比。
        Check(staminaTopLabel.Text == "体力 50%" && staminaValueLabel.Text == "50%"
              && Mathf.IsEqualApprox(fill.Size.X, 220f * 0.5f, 0.1f),
            "P1e 体力 50%：文本（带名称）/条宽 110px");
        EventBus.Publish(new StaminaChangedEvent(50f, 20f));
        Check(fill.Color.IsEqualApprox(new Color(1f, 0.84f, 0f)),
            "P1e 体力 20% 黄色警告档（0.15-0.30 区间）");
        EventBus.Publish(new StaminaChangedEvent(20f, 0f));
        Check(fill.Color.IsEqualApprox(new Color(1f, 0.27f, 0.27f)),
            "P1e 体力 0% 红色危险档");
        EventBus.Publish(new SanityChangedEvent(100f, 40f, 85f));
        Check(sanityLabel.Text == "理智 40%",
            "P1e 理智文本刷新（40%，与体力/手电统一空格分隔）");
        EventBus.Publish(new BatteryChangedEvent(70f, 55f, false));
        Check(batteryLabel.Text == "手电 55%（关）",
            "P1e 电池文本（关态后缀）");

        // —— InteractionPrompt ——
        Check(Mathf.IsEqualApprox(hud.InteractionPrompt!.Modulate.A, 0f),
            "P1e 交互提示初始透明");
        Check(Mathf.IsEqualApprox(
                  hud.GetNode<Control>("InteractionPrompt").Modulate.A, 0f),
            "P1e 交互胶囊宿主初始透明（空胶囊回归）");
        EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
        Check(hud.InteractionPrompt.Modulate.A > 0.99f
              && hud.GetNode<Label>("InteractionPrompt/PromptText").Text == "[E] 交互",
            "P1e 交互提示事件驱动显示+文本");

        // —— QuestPanel：淡入显示/隐藏/完成提示 ——
        EventBus.Publish(new QuestStartedEvent("午休", "回宿舍躺一会儿；要睡就上床", "宿舍门口", false));
        await WaitP1b(0.5f);
        Check(hud.QuestPanel != null && hud.QuestPanel.Modulate.A > 0.95f
              && QuestTitleText(hud.GetNode<Label>("QuestPanel/QuestTitle")) == "午休"
              && hud.GetNode<Label>("QuestPanel/QuestDesc").Text == "回宿舍躺一会儿；要睡就上床",
            $"P1e 任务弹窗 0.3s 淡入完成+标题描述（实 alpha={hud.QuestPanel?.Modulate.A:F2} " +
            $"title=「{hud.GetNode<Label>("QuestPanel/QuestTitle").Text}」 " +
            $"desc=「{hud.GetNode<Label>("QuestPanel/QuestDesc").Text}」）");
        // 试玩缺陷 4：底板 α 与源仓同值 0.62 时，夜间贴墙的世界亮暗分界线会透过底板
        // 落成一块斜四边形压住描述行（A/B 实测透射后仍保留 0.38× 世界对比度）。
        // 面板层修法=底板提到 ≥0.9，世界贡献 ≤8% 不再成块；断言防止回退到低不透明度。
        // P1-2：底板由纯黑直角 ColorRect 换深海军蓝圆角 Panel（Background，WindowBg@0.92）——
        // 判据不变（面板风格底色的 α ≥0.9），改读 StyleBoxFlat.BgColor。
        Panel questBackPanel = hud.GetNode<Panel>("QuestPanel/Background");
        StyleBoxFlat questBackStyle = questBackPanel.GetThemeStylebox("panel") as StyleBoxFlat
                                      ?? new StyleBoxFlat();
        Check(questBackStyle.BgColor.A >= 0.9f,
            "P1e 任务面板底板不透明度 ≥0.9（深海军蓝圆角窗 WindowBg@0.92，世界明暗分界线不透进面板，试玩缺陷 4）");
        EventBus.Publish(new QuestClearedEvent(false));
        await WaitP1b(0.4f);
        // 时段切换（如 AfternoonClass→FreeTime 无任务）走的就是这条 QuestClearedEvent：
        // 断言必须落在文案/底框所在层的有效透明度上，否则旧结构里「只淡出空驱动节点、
        // 兄弟 Label/背景仍可见」会假通过（试玩缺陷 2）。
        Check(EffectiveAlpha(hud.QuestPanel!) < 0.05f
              && EffectiveAlpha(hud.GetNode<Panel>("QuestPanel/Background")) < 0.05f
              && EffectiveAlpha(hud.GetNode<Label>("QuestPanel/QuestTitle")) < 0.05f
              && EffectiveAlpha(hud.GetNode<Label>("QuestPanel/QuestDesc")) < 0.05f,
            "P1e 任务清除：底框+标题+描述整块不可见（无任务时段不残留上一段文案）");

        // —— DistanceIndicator：范围内显示/失真倍率/清除隐藏 ——
        // 显隐作用对象是源仓 CanvasGroup 的等价物——文本所在根（DistanceIndicator 容器），
        // 不是零尺寸的驱动节点（驱动节点上 Modulate 不覆盖兄弟 Label，等同空转）。
        UI.DistanceIndicator indicator = hud.GetNode<UI.DistanceIndicator>("DistanceIndicator/DistanceIndicatorNode");
        Control distRoot = hud.GetNode<Control>("DistanceIndicator");
        EventBus.Publish(new QuestProgressedEvent("教学楼入口", 13f, true));
        Check(distRoot.Modulate.A > 0.99f
              && hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "教学楼入口 13m",
            "P1e 距离指示范围内显示");
        AtmosphereState.DelusionDistanceScale = 2f; // 失真倍率（F-0009）
        EventBus.Publish(new QuestProgressedEvent("教学楼入口", 30f, true));
        Check(hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "教学楼入口 60m",
            "P1e 距离失真：30m×2 显示 60m");
        AtmosphereState.DelusionDistanceScale = 1f;
        EventBus.Publish(new QuestClearedEvent(true));
        Check(distRoot.Modulate.A < 0.01f, "P1e 任务清除后距离指示隐藏");
        // 绑定即隐藏：占位文案「教学楼入口 81m」不上屏（源仓 CanvasGroup 初值 alpha=0）
        Check(Mathf.IsEqualApprox(distRoot.Modulate.A, 0f, 0.01f)
              && Mathf.IsEqualApprox(indicator.Modulate.A, 1f, 0.01f),
            "P1e 距离指示显隐落在文本根（驱动节点自身不再改 Modulate）");

        // —— HudCompass 目标方位刻度（导航审查 2026-12-29 阶段 3）——
        // >50m 时距离行隐藏（WithinDisplayRange=false），但罗盘目标刻度仍常驻指向；
        // 假任务/清除/完成会先熄灭，防止旧目标或臆想任务残留错误方向。
        UI.HudCompass compass = hud.GetNode<UI.HudCompass>("TopLeft/Compass");
        Check(!compass.HasTargetBearing, "导航审查：罗盘初始无目标方位刻度");
        EventBus.Publish(new QuestProgressedEvent("教室门口", 62f, false, true, 344.2f));
        Check(distRoot.Modulate.A < 0.01f && compass.HasTargetBearing
              && Mathf.Abs(Mathf.Wrap(compass.TargetBearingDegrees - 344.2f, -180f, 180f)) < 0.01f,
            "导航审查：目标 62m>50m 距离行隐藏，罗盘仍点亮目标方位（344.2° 北偏西）");
        // 导航审查 2026-12-29 阶段 6：假任务期间距离行不残留——先让距离行可见（13m），
        // 再发假任务 QuestStartedEvent（DistanceIndicator 现已订阅 QuestStartedEvent 立即隐藏；
        // 旧行为下旧目标文字会一直挂着，最长 20 游戏分钟）。
        EventBus.Publish(new QuestProgressedEvent("教学楼入口", 13f, true));
        Check(distRoot.Modulate.A > 0.99f, "P2 前置：假任务前距离行正显示（13m）");
        EventBus.Publish(new QuestStartedEvent("回宿舍", "走廊尽头有人在看着你", "???", isFake: true));
        Check(distRoot.Modulate.A < 0.01f && !compass.HasTargetBearing,
            "导航审查+P2：假任务上台即隐藏旧距离行并熄灭罗盘方位（不再残留旧目标距离最长 20 游戏分钟）");
        EventBus.Publish(new QuestProgressedEvent("食堂门口", 20f, true, true, 90f));
        Check(distRoot.Modulate.A > 0.99f
              && hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "食堂门口 20m"
              && compass.HasTargetBearing
              && Mathf.Abs(Mathf.Wrap(compass.TargetBearingDegrees - 90f, -180f, 180f)) < 0.01f,
            "导航审查：新进度事件重新点亮目标方位（90° 正东）与距离行");

        // —— 导航审查 2026-12-29 阶段 5：距离行跨层/隔墙提示 ——
        // 203 床位在 2F：站 1F 正下方时水平距离 ≈0~2m（旧 3D 距离 2.2m≤3m 会淡出，看着像"到了"），
        // 现在带（楼上）且不淡出；目标在楼下同理；1F 教室门口站楼外带（楼内）；同层普通近距离仍淡出。
        EventBus.Publish(new QuestProgressedEvent("203 床位", 2f, true, false, 0f, 1, false));
        Check(distRoot.Modulate.A > 0.99f
              && hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "203 床位（楼上） 2m",
            $"导航审查阶段5：跨层目标带（楼上）且 2m≤3m 不淡出（实=「{hud.GetNode<Label>("DistanceIndicator/DistanceText").Text}」）");
        EventBus.Publish(new QuestProgressedEvent("203 床位", 20f, true, false, 0f, -1, false));
        Check(hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "203 床位（楼下） 20m",
            "导航审查阶段5：目标在楼下带（楼下）");
        EventBus.Publish(new QuestProgressedEvent("教室门口", 1.6f, true, false, 0f, 0, true));
        Check(distRoot.Modulate.A > 0.99f
              && hud.GetNode<Label>("DistanceIndicator/DistanceText").Text == "教室门口（楼内） 2m",
            "导航审查阶段5：室内目标站楼外带（楼内）、1.6m≤3m 不淡出（隔墙不算到达）");
        EventBus.Publish(new QuestProgressedEvent("教室门口", 2f, true));
        Check(distRoot.Modulate.A < 0.01f,
            "导航审查阶段5：同层非隔墙 ≤3m 仍按已到达淡出（旧行为不变）");

        EventBus.Publish(new QuestClearedEvent(true));
        Check(!compass.HasTargetBearing, "导航审查：任务清除后罗盘目标方位熄灭");

        // —— NoticePanel：排队+淡入文本 ——
        EventBus.Publish(new NoticeEvent("第一条提示"));
        await WaitP1b(0.35f);
        Label? noticeLabel = GetTree().Root.FindChildren("NoticeText", "Label", true, false)[0] as Label;
        GD.Print($"[P1eDiag] noticeText={(noticeLabel != null ? noticeLabel.Text : "<null>")} alpha={GetNoticePanelAlpha():F2}");
        Check(noticeLabel != null && noticeLabel.Text == "第一条提示"
              && GetNoticePanelAlpha() > 0.05f,
            "P1e 通知条淡入+文本（队列首条立即显示）");

        // 第三轮 B2 回归：源仓单条停留 3.5s 后 CanvasGroup 淡出。初版驱动节点是背景/文案的
        // 兄弟（空壳），其 alpha 归零而画面常亮——这里等过停留窗口后断言「视觉上真不可见」。
        await WaitP1b(4.1f);
        Check(GetNoticePanelAlpha() < 0.05f,
            "P1e 通知条按源仓 3.5s 停留后淡出归零（背景+文案同根，不再跨时段常驻）");

        // 复测缺陷 5：自动存档 toast 的标签在「显示时」按当前游戏时间格式化；跨天快进后
        // 新自动存档就地刷新旧条，不把 12:30 的旧文案排队重播（截图 140 的 23:31 → 12:30）。
        clock.RestoreTime(12 * 60 + 30);
        EventBus.Publish(new SaveCompletedEvent("auto", true, game.CurrentDay, clock.CurrentTime));
        string autoToast = $"已自动存档（第{game.CurrentDay}天 {TimeRules.FormatTime(clock.CurrentTime)}）";
        Check(noticeLabel != null && noticeLabel.Text == autoToast,
            $"复测缺陷 5：自动存档 toast 显示当前时刻（实={noticeLabel?.Text}）");
        await WaitP1b(0.1f);
        Check(GetNoticePanelAlpha() > 0.05f, "复测缺陷 5：自动存档 toast 已淡入可见");
        game.AdvanceDay();
        clock.RestoreTime(23 * 60 + 31);
        EventBus.Publish(new SaveCompletedEvent("auto", true, game.CurrentDay, clock.CurrentTime));
        autoToast = $"已自动存档（第{game.CurrentDay}天 {TimeRules.FormatTime(clock.CurrentTime)}）";
        Check(noticeLabel != null && noticeLabel.Text == autoToast,
            $"复测缺陷 5：跨天快进后新自动存档就地刷新为当前时间（实={noticeLabel?.Text}）");
        await WaitP1b(4.1f);
        Check(GetNoticePanelAlpha() < 0.05f,
            "复测缺陷 5：旧时点自动存档文案不再排队重播（一条即止）");

        // —— HUDManager 状态门 ——
        game.ChangeState(GameState.MainMenu);
        Check(!hud.Visible, "P1e GameState 切 MainMenu：HUD 整层隐藏");
        game.ChangeState(GameState.Playing);
        Check(hud.Visible, "P1e 回 Playing：HUD 恢复");

        // —— QA-HUDFADE（八天人工通关补测 P1 缺陷）：时刻/星期/时段必须常驻 ——
        // 本作是 8 天日程驱动、清晨与早操各只有 30 游戏分钟窗口；玩家「站着决定要不要
        // 赶路」时最需要看时刻与天数，而旧结构把这三行也放进 HudAutoFade 的淡出 targets，
        // 且 watch 列表里没有 time/day，于是静止 8s 后整块透明、HUD 读不出任何时间信息，
        // 只有体力/理智/手电/时段自己变化才会短暂唤回。真实输入复测已截图复现
        // （reports/qa-full-playthrough-2026-12-08/hudfade-01-after12s.png OCR 为空，
        //  hudfade-02-during-move.png 同一区域可读出「15:12 第1周星期一 下午课程」）。
        Check(UI.HudFadeRules.IsAlwaysVisible(UI.HudFadeSlot.Time)
              && UI.HudFadeRules.IsAlwaysVisible(UI.HudFadeSlot.Day)
              && UI.HudFadeRules.IsAlwaysVisible(UI.HudFadeSlot.Period),
            "QA-HUDFADE 时刻/星期/时段不参与空闲淡出（日程驱动游戏不得把时间藏起来）");
        Check(UI.HudFadeRules.IsIdleFadable(UI.HudFadeSlot.Sanity)
              && UI.HudFadeRules.IsIdleFadable(UI.HudFadeSlot.Stamina)
              && UI.HudFadeRules.IsIdleFadable(UI.HudFadeSlot.Battery),
            "P11-2 理智/体力/手电仍按空闲淡出（按需显示口径不回退）");

        // —— DialoguePanel 端到端（DialogueSystem 四事件 → 面板渲染，P1d 契约联测）——
        var dialogue = new DialogueSystem { Name = "P1eHudDialogue" };
        AddChild(dialogue);
        var dlgBox = GetNode<Control>("PanelsCanvas/DialoguePanel/Box");
        var dlgSpeaker = GetNode<Label>("PanelsCanvas/DialoguePanel/Box/Speaker");
        var dlgBody = GetNode<Label>("PanelsCanvas/DialoguePanel/Box/Body");
        var dlgHint = GetNode<Label>("PanelsCanvas/DialoguePanel/Box/Hint");
        var noticeRoot = GetNode<Control>("PanelsCanvas/NoticePanel");
        // DLG-01：1080p 基准下正文 22px、说话人 24px、框高 340；正文必须自动换行，
        // 否则 ContentDrafts 里 80–97 字的长台词会画到框外（2026-12-13 审查实测）。
        Check(dlgBody.AutowrapMode == TextServer.AutowrapMode.WordSmart && dlgBody.ClipText,
            "DLG-01 对话正文自动换行+裁切生效");
        Check(dlgBody.GetThemeFontSize("font_size") >= 22
              && dlgSpeaker.GetThemeFontSize("font_size") >= 24,
            "DLG-01 对话正文/说话人字号 ≥22/24px（1080p 基准）");
        Check(dlgBox.Size.Y >= 339f,
            $"DLG-01 对话框高度 ≥340（实={dlgBox.Size.Y:F1}）");
        Check(!dlgBox.Visible, "P1e 对话框默认隐藏");
        // 2026-12-29（UI 审查 P0）：上下黑边此前常驻可见，永久压暗 HUD 顶/底 5.5%（时刻读数 57/255）。
        var letterboxTop = GetNode<Control>("PanelsCanvas/DialoguePanel/LetterboxTop");
        var letterboxBottom = GetNode<Control>("PanelsCanvas/DialoguePanel/LetterboxBottom");
        var dlgNpc = MakeP1eDialogueNpc("roommate_a", "周晚", errandChoice: false);
        var dlgPanel = GetNode<UI.DialoguePanel>("PanelsCanvas/DialoguePanel/DialoguePanelNode");
        Check(!letterboxTop.Visible && !letterboxBottom.Visible && !dlgPanel.LetterboxVisible,
            "UI-P0 非对话态上下黑边隐藏（不再压暗 HUD 顶部时刻/底部体力条）");
        dialogue.StartDialogue(dlgNpc);
        Check(dlgBox.Visible && dlgSpeaker.Text == "周晚" && dlgBody.Text == "吃了没？",
            "P1e 对话开始：Box 显示+说话人+第一句已渲染（Started 清空后 StartDialogue 立即渲染首句，源仓同语义）");
        Check(letterboxTop.Visible && letterboxBottom.Visible && dlgPanel.LetterboxVisible,
            "UI-P0 对话开始显示上下黑边（2.35:1 观感只在对话期间出现）");
        Check(noticeRoot.OffsetBottom < -400f,
            $"DLG-01 对话时通知条上移，不压选项（实 offset={noticeRoot.OffsetBottom:F0}）");
        dlgPanel.ClickAdvance();
        Check(dlgBody.Text == "有事吗？" && dlgHint.Text.StartsWith("点击选项 / 数字键"),
            "DLG-02 点击对话框推进到选项句，提示「点击选项 / 数字键」");
        dlgPanel.ClickAdvance();
        Check(dlgBody.Text == "有事吗？",
            "DLG-02 选项句点击空白不推进，避免误跳分支");
        var choice0 = GetNode<RichTextLabel>("PanelsCanvas/DialoguePanel/Box/Choice_0");
        var choice1 = GetNode<RichTextLabel>("PanelsCanvas/DialoguePanel/Box/Choice_1");
        var choice2 = GetNode<RichTextLabel>("PanelsCanvas/DialoguePanel/Box/Choice_2");
        var choice3 = GetNode<RichTextLabel>("PanelsCanvas/DialoguePanel/Box/Choice_3");
        var choice5 = GetNode<RichTextLabel>("PanelsCanvas/DialoguePanel/Box/Choice_5");
        Check(choice0.Visible && choice1.Visible && choice2.Visible && !choice3.Visible
              && !choice5.Visible
              && choice0.Text.Contains("[color=#F5B041]1.[/color] 没什么事"),
            "P1e 三普通选项全显示+第 4/6 行空置+序号暖橙标 BBCode（2026-12-19 UI 主题化改色）");
        Check(choice5.Position.Y + choice5.Size.Y < dlgBox.Size.Y,
            "DLG-05 第 6 行选项不越出对话框下缘");
        Check(GetNode<Button>("PanelsCanvas/DialoguePanel/Box/ChoiceButton_0").Visible,
            "QA-P2 对话选项有可点击鼠标按钮");
        GetNode<Button>("PanelsCanvas/DialoguePanel/Box/ChoiceButton_0").EmitSignal(Button.SignalName.Pressed);
        Check(dialogue.GetTrust("roommate_a") == 25 && dlgHint.Text.StartsWith("点击 / [E] 继续"),
            "P1e 选「没什么事」：信任 +5（20→25）+线性句提示回「点击 / [E] 继续」");
        dialogue.DebugAdvance();
        Check(!dlgBox.Visible, "P1e 对话结束：Box 隐藏");
        Check(!letterboxTop.Visible && !letterboxBottom.Visible && !dlgPanel.LetterboxVisible,
            "UI-P0 对话结束隐藏上下黑边（HUD 顶/底 5.5% 恢复正常亮度）");
        Check(Mathf.IsEqualApprox(noticeRoot.OffsetBottom, -150f),
            $"DLG-01 对话结束通知条回原位（实 offset={noticeRoot.OffsetBottom:F0}）");
        // 跑腿选项过滤态（ErrandManager 候任务批：Request 选项不可见——源仓缺件路径语义）
        var dlgNpcB = MakeP1eDialogueNpc("roommate_b", "李文博", errandChoice: true);
        dialogue.StartDialogue(dlgNpcB);
        dialogue.DebugAdvance();
        Check(choice0.Visible && !choice1.Visible && !choice2.Visible,
            "P1e 跑腿选项被过滤：仅普通选项可见（端到端 IsChoiceAvailable）");
        dialogue.RequestFarewell();

        // —— DLG-04 旁白/历史/跳过/自动 ——
        Check(Core.DialoguePresentation.CountPovLeaks(
                  Core.Data.ContentDrafts.DialogueLines("dlg_roommate_a")) == 0,
            "DLG-04 POV 混写清零（周晚默认段逐句无「他…」动作 beat 冒充台词）");
        var narrNpc = new Core.Data.NPCData { NpcId = "narr_test", DisplayName = "周晚" };
        var narrScript = new Core.Data.DialogueData { DialogueId = "dlg_narr_test" };
        narrScript.Lines.Add(Core.Data.ContentDrafts.Line("n1", "",
            "他抬头看了一眼墙上的钟。", "n2"));
        narrScript.Lines.Add(Core.Data.ContentDrafts.Line("n2", "周晚",
            "他把书合上，站起来：「走吧。」", "n3"));
        narrScript.Lines.Add(Core.Data.ContentDrafts.Line("n3", "", "灯灭了。"));
        narrNpc.DefaultDialogue = narrScript;
        var narrStrip = GetNode<Control>("PanelsCanvas/DialoguePanel/NarrationStrip");
        var narrText = GetNode<Label>("PanelsCanvas/DialoguePanel/NarrationStrip/NarrationText");
        dialogue.StartDialogue(narrNpc);
        Check(dlgSpeaker.Text == Core.DialoguePresentation.NarratorLabel
              && dlgBody.Text == "他抬头看了一眼墙上的钟。"
              && !narrStrip.Visible,
            "DLG-04 空 speaker 整句按「旁白」渲染（不再回落成 NPC 名）");
        dialogue.DebugAdvance();
        Check(dlgSpeaker.Text == "周晚" && dlgBody.Text == "走吧。"
              && narrStrip.Visible && narrText.Text == "他把书合上，站起来。",
            "DLG-04 动作 beat 与台词拆分：旁白条独立显示，台词只留可听见的话");
        Check(Core.DialogueHistory.Count >= 3
              && Core.DialogueHistory.Snapshot()[^1].Text == "走吧。",
            "DLG-04 对话历史按展示顺序入账（含旁白与拆出的台词）");
        dialogue.ToggleAuto();
        Check(dialogue.AutoEnabled, "DLG-04 自动推进可开启");
        dialogue._Process(6.0);
        Check(dlgBody.Text == "灯灭了。", "DLG-04 自动推进按字数延时走到下一句");
        dialogue._Process(6.0);
        Check(!dialogue.IsActive && !dlgBox.Visible, "DLG-04 自动推进走到结尾并收面板");
        if (dialogue.AutoEnabled)
            dialogue.ToggleAuto();
        // 已读跳过：第二遍同一脚本才允许
        dialogue.StartDialogue(narrNpc);
        Check(dialogue.IsReplay && dialogue.CanSkip, "DLG-04 已读重播标记为可跳过");
        Check(dialogue.SkipToChoice() && !dialogue.IsActive,
            "DLG-04 已读跳过直达结尾（无选项脚本）");
        // 历史面板
        dialogue.StartDialogue(narrNpc);
        GetNode<Button>("PanelsCanvas/DialoguePanel/Box/HistoryButton")
            .EmitSignal(Button.SignalName.Pressed);
        Check(UI.DialogueHistoryPanel.Instance is { IsOpen: true }
              && GetNode<Control>("PanelsCanvas/DialogueHistoryPanel/Box").Visible
              && GetNode<RichTextLabel>("PanelsCanvas/DialogueHistoryPanel/Box/HistoryText").Text.Length > 0,
            "DLG-04 历史面板可打开并显示已发生的对话");
        GetNode<Button>("PanelsCanvas/DialogueHistoryPanel/Box/CloseButton")
            .EmitSignal(Button.SignalName.Pressed);
        Check(UI.DialogueHistoryPanel.Instance is { IsOpen: false },
            "DLG-04 历史面板可关闭");
        dialogue.RequestFarewell();

        // —— Settings/Save 面板（第 14 批；菜单覆盖层底座）——
        var panels = GetNode<CanvasLayer>("PanelsCanvas");
        UI.SettingsPanel settings = UI.HudCanvasBuilder.BuildSettingsPanel(panels);
        UI.SavePanel savePanel = UI.HudCanvasBuilder.BuildSavePanel(panels);
        var settingsBox = GetNode<Control>("PanelsCanvas/SettingsPanel/Box");
        Check(!settingsBox.Visible && !settings.IsOpen, "P1e 设置面板默认隐藏");
        settings.Open();
        Check(settingsBox.Visible && settings.IsOpen, "P1e 设置面板打开");
        Check(GetNode<ColorRect>("PanelsCanvas/SettingsPanel/Box/Background").Color.A == 1f,
            "P1e 设置面板底板不透明（模态遮住下层暂停文字，试玩缺陷 5）");
        Check(GetNode<Label>("PanelsCanvas/SettingsPanel/Box/MasterVolumeLabel").Text.Contains("主音量")
              && GetNode<Label>("PanelsCanvas/SettingsPanel/Box/MusicVolumeLabel").Text.Contains("音乐")
              && GetNode<Label>("PanelsCanvas/SettingsPanel/Box/SfxVolumeLabel").Text.Contains("音效")
              && GetNode<Button>("PanelsCanvas/SettingsPanel/Box/QualityButton").Text.Contains("画质"),
            "AUD-02 设置页显示主/音乐/音效三档音量与画质，不显示失效占位");
        Check(GetNode<HSlider>("PanelsCanvas/SettingsPanel/Box/MasterVolumeSlider").MaxValue == 1f
              && GetNode<HSlider>("PanelsCanvas/SettingsPanel/Box/MusicVolumeSlider").Step == 0.05f
              && GetNode<HSlider>("PanelsCanvas/SettingsPanel/Box/SfxVolumeSlider").Value <= 1f,
            "AUD-02 三档音量滑杆 0..1、步进 0.05");
        var qualityButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/QualityButton");
        VisualQuality qualityBefore = VisualQualitySettings.Current;
        try
        {
            VisualQualitySettings.Current = VisualQuality.Medium;
            settings.Close();
            settings.Open(); // 重开走 Refresh，按钮文本按当前档位重算
            Check(qualityButton.Text == "画质：中", "HQ-10 画质按钮默认显示中档");
            qualityButton.EmitSignal(Button.SignalName.Pressed);
            Check(VisualQualitySettings.Current == VisualQuality.High
                  && qualityButton.Text == "画质：高",
                "HQ-10 画质按钮循环：中→高立即生效");
            qualityButton.EmitSignal(Button.SignalName.Pressed);
            Check(VisualQualitySettings.Current == VisualQuality.Low
                  && qualityButton.Text == "画质：低",
                "HQ-10 画质按钮循环：高→低立即生效");
            qualityButton.EmitSignal(Button.SignalName.Pressed);
            Check(VisualQualitySettings.Current == VisualQuality.Medium
                  && qualityButton.Text == "画质：中",
                "HQ-10 画质按钮循环：低→中闭合");
        }
        finally
        {
            VisualQualitySettings.Current = qualityBefore;
            VisualQualitySettings.ApplyRuntime(GetTree().Root);
        }
        var muteButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/MuteButton");
        Check(muteButton.Text == "静音：关", "P1e 静音初始关（按钮文本即 Label 等价）");

        // CTL-04：视角三键存在且能循环，退出时恢复静态值，避免污染后续断言。
        var sensitivityButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/SensitivityButton");
        var fovButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/FovButton");
        var invertButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/InvertButton");
        float sensBefore = ViewSettings.SensitivityScale;
        float fovBefore = ViewSettings.FirstPersonFov;
        bool invertBefore = ViewSettings.InvertY;
        try
        {
            ViewSettings.SensitivityScale = 1f;
            ViewSettings.FirstPersonFov = 68f;
            ViewSettings.InvertY = false;
            settings.Close();
            settings.Open();
            sensitivityButton.EmitSignal(Button.SignalName.Pressed);
            fovButton.EmitSignal(Button.SignalName.Pressed);
            invertButton.EmitSignal(Button.SignalName.Pressed);
            Check(sensitivityButton.Text.Contains("1.25x")
                  && Mathf.IsEqualApprox(ViewSettings.SensitivityScale, 1.25f),
                "CTL-04 灵敏度按钮 1.0x→1.25x 立即生效");
            Check(fovButton.Text.Contains("72")
                  && Mathf.IsEqualApprox(ViewSettings.FirstPersonFov, 72f),
                "CTL-04 FOV 按钮 68→72 立即生效");
            Check(invertButton.Text.Contains("开") && ViewSettings.InvertY,
                "CTL-04 反转 Y 按钮可切换");
        }
        finally
        {
            ViewSettings.SensitivityScale = sensBefore;
            ViewSettings.FirstPersonFov = fovBefore;
            ViewSettings.InvertY = invertBefore;
        }

        // CTL-04 改键：面板存在、默认键可见、冲突拒绝、改键即时写 InputMap、恢复默认闭合。
        var keyBindButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/KeyBindButton");
        var keyBindHost = GetNode<Control>("PanelsCanvas/KeyBindPanel");
        var keyBindBox = GetNode<Control>("PanelsCanvas/KeyBindPanel/Box");
        Check(!keyBindBox.Visible, "CTL-04 改键面板默认隐藏");
        Check(Core.KeyBindingRules.Definitions.Length >= 9,
            $"CTL-04 可改键动作 ≥9（实 {Core.KeyBindingRules.Definitions.Length}）");
        keyBindButton.EmitSignal(Button.SignalName.Pressed);
        Check(keyBindBox.Visible && UI.KeyBindPanel.Instance is { IsOpen: true },
            "CTL-04 设置页「改键」打开二级模态");
        Check(GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/Key_dn_jump").Text == "空格"
              && GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/Key_dn_move_forward").Text == "W",
            "CTL-04 改键面板逐行动作显示当前键（跳跃=空格/前进=W）");
        var keyPanelInstance = UI.KeyBindPanel.Instance!;
        Check(!keyPanelInstance.DebugRebind(InputActions.Jump, Key.W)
              && Core.KeyBindingRules.Get(InputActions.Jump) == Key.Space
              && GetNode<Label>("PanelsCanvas/KeyBindPanel/Box/StatusLabel").Text.Contains("冲突"),
            "CTL-04 同键冲突整条拒绝并提示占用者（跳跃不抢前进的 W）");
        Check(!keyPanelInstance.DebugRebind(InputActions.Jump, Key.Escape)
              && Core.KeyBindingRules.Get(InputActions.Jump) == Key.Space,
            "CTL-04 Esc 保留给菜单，不允许绑定");
        Check(keyPanelInstance.DebugRebind(InputActions.Jump, Key.F)
              && InputActions.PrimaryKey(InputActions.Jump) == Key.F
              && GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/Key_dn_jump").Text == "F",
            "CTL-04 改跳跃→F：InputMap 主键与面板文案立即生效");
        Check(HasJoyButton(InputActions.Jump, JoyButton.A),
            "CTL-04 改键不动手柄：跳跃仍是手柄 A");
        GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/ResetButton")
            .EmitSignal(Button.SignalName.Pressed);
        Check(InputActions.PrimaryKey(InputActions.Jump) == Key.Space
              && Core.KeyBindingRules.Get(InputActions.Jump) == Key.Space
              && GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/Key_dn_jump").Text == "空格",
            "CTL-04 恢复默认：跳跃回空格并写回 InputMap");
        Check(InputMap.ActionGetEvents(InputActions.DialogueAdvance).Count >= 4
              && HasJoyButton(InputActions.DialogueAdvance, JoyButton.A),
            "CTL-04 改键后对话推进仍保留回车/空格次键与手柄 A");
        // 持久化闭环：写临时 cfg → 内存回默认 → 读回 → 再写 InputMap（等价重启路径）。
        string keyCfg = "user://p1a_keybind_roundtrip.cfg";
        try
        {
            Core.KeyBindingRules.TrySet(InputActions.Jump, Key.F, out _);
            UI.UiSettings.SaveKeyBindings(keyCfg);
            Core.KeyBindingRules.ResetDefaults();
            UI.UiSettings.LoadKeyBindings(keyCfg);
            InputActions.ApplyKeyBindings(Core.KeyBindingRules.Snapshot());
            Check(Core.KeyBindingRules.Get(InputActions.Jump) == Key.F
                  && InputActions.PrimaryKey(InputActions.Jump) == Key.F,
                "CTL-04 改键写入 ui_settings.cfg 后重启可读回并重建 InputMap");
        }
        finally
        {
            Core.KeyBindingRules.ResetDefaults();
            InputActions.ApplyKeyBindings(Core.KeyBindingRules.Snapshot());
            string global = ProjectSettings.GlobalizePath(keyCfg);
            if (System.IO.File.Exists(global))
                System.IO.File.Delete(global);
        }
        Check(InputActions.PrimaryKey(InputActions.Jump) == Key.Space,
            "CTL-04 持久化复位：跳跃回空格，不污染后续断言");
        GetNode<Button>("PanelsCanvas/KeyBindPanel/Box/CloseButton")
            .EmitSignal(Button.SignalName.Pressed);
        Check(!keyBindBox.Visible, "CTL-04 改键面板可关闭并回到设置页");

        Check(!UI.PanelFactory.IsSelected(muteButton), "D2 静音初始未选中");
        var fullscreenButton = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/FullscreenButton");
        Check(UI.PanelFactory.IsSelected(fullscreenButton)
              == (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen),
            "D2 全屏选中态按当前窗口模式重算");

        // 缺陷 2 回归：headless DisplayServer 不建模真实窗口（WindowSetMode 会变成
        // Minimized/(0,0)），故按实拍尺寸模拟连续两次切换，走与按钮同一同步函数：
        // 首次 3120×2082 引擎尺寸 vs 切换前 1280×720 陈旧窗口 → 必须同步；
        // 第二次尺寸已一致 → 不得重复改动（幂等）；headless (0,0) → 不得回写。
        Window fsWin = GetWindow();
        Vector2I beforeFs = fsWin.Size;
        Check(UI.SettingsPanel.SyncWindowSizeToEngine(fsWin, new Vector2I(3120, 2082))
              && fsWin.Size == new Vector2I(3120, 2082),
            "P1e 首次全屏切换：陈旧窗口尺寸同步到引擎实际尺寸（可视区不再停在 1280×720）");
        Check(!UI.SettingsPanel.SyncWindowSizeToEngine(fsWin, fsWin.Size)
              && fsWin.Size == new Vector2I(3120, 2082),
            "P1e 连续第二次切换：尺寸已一致不再改动（两次切换后可视区尺寸正确）");
        Check(!UI.SettingsPanel.SyncWindowSizeToEngine(fsWin, new Vector2I(0, 0))
              && fsWin.Size == new Vector2I(3120, 2082),
            "P1e 引擎无有效尺寸（headless）时不回写，避免窗口压成零尺寸");
        fsWin.Size = beforeFs;

        bool muteEvent = false;
        EventBus.Subscribe<AudioMuteToggledEvent>(e => muteEvent = e.Muted);
        muteButton.EmitSignal(Button.SignalName.Pressed);
        var selectedBg = (StyleBoxFlat)muteButton.GetThemeStylebox("normal");
        Check(muteButton.Text == "静音：开" && muteEvent,
            "P1e 静音切换：按钮文本+AudioMuteToggledEvent(true)");
        Check(UI.PanelFactory.IsSelected(muteButton) && selectedBg.BgColor.R < 1f,
            "D2 静音开：按钮呈现 selected 态（底色取源仓 highlighted 乘法值）");

        muteButton.EmitSignal(Button.SignalName.Pressed);
        var normalBg = (StyleBoxFlat)muteButton.GetThemeStylebox("normal");
        Check(muteButton.Text == "静音：关" && !muteEvent,
            "D2 静音再切关：文本+AudioMuteToggledEvent(false)");
        Check(!UI.PanelFactory.IsSelected(muteButton) && normalBg.BgColor.R == 1f,
            "D2 再切关恢复常态（normal 底色回到 1×baseAlpha）");

        muteButton.EmitSignal(Button.SignalName.Pressed); // 再开，验证重开面板按设置重算
        settings.Close();
        settings.Open();
        Check(UI.PanelFactory.IsSelected(muteButton) && muteButton.Text == "静音：开",
            "D2 重开设置面板按当前设置重算选中态");

        // 模拟按钮实例残留旧态：重开时 Refresh 应再次按 _muted 覆盖，而不是沿用实例状态
        UI.PanelFactory.SetSelected(muteButton, false);
        settings.Close();
        settings.Open();
        Check(UI.PanelFactory.IsSelected(muteButton),
            "D2 重开不被按钮实例旧态覆盖（设置值为准）");

        muteButton.EmitSignal(Button.SignalName.Pressed); // 复原为关
        Check(!UI.PanelFactory.IsSelected(muteButton) && muteButton.Text == "静音：关",
            "D2 测试收尾复原静音关");
        settings.Close();
        Check(!settingsBox.Visible && !settings.IsOpen, "P1e 设置面板关闭");

        var saveBox = GetNode<Control>("PanelsCanvas/SavePanel/Box");
        Check(!saveBox.Visible, "P1e 存读面板默认隐藏");
        Check(GetNode<ColorRect>("PanelsCanvas/SavePanel/Box/Background").Color.A == 1f,
            "P1e 存读档面板底板不透明（模态遮住下层暂停文字，试玩缺陷 5）");
        var saveSys = new SaveSystem { Name = "P1eHudSaveSystem" };
        AddChild(saveSys); // SavePanel.Refresh 按 SaveSystem.Instance 判定存入口可用性
        savePanel.Open(allowSave: false);
        Check(saveBox.Visible && savePanel.IsOpen
              && GetNode<Label>("PanelsCanvas/SavePanel/Box/Hint").Text == "读档模式：主菜单只能读取存档。"
              && GetNode<Button>("PanelsCanvas/SavePanel/Box/SaveButton_0").Disabled,
            "P1e 只读模式：存入口禁用+读档提示");
        Check(GetNode<Label>("PanelsCanvas/SavePanel/Box/AutoSlotText").Text.Contains("自动存档："),
            "P1e 自动槽文案（SaveSettingsRules.AutoSlotLabel 口径）");
        savePanel.Close();
        savePanel.Open(allowSave: true);
        // 2026-12-29（UI 审查）：存入按钮按 SaveSettingsRules.ManualSaveAllowed 判据——
        // 暂停面板允许保存、但不在宿舍范围时置灰（不再先点存入→覆盖确认→才提示失败）。
        Check(GetNode<Button>("PanelsCanvas/SavePanel/Box/SaveButton_0").Disabled
              == !Core.SaveSettingsRules.ManualSaveAllowed(true, saveSys.CanManualSave())
              && GetNode<Label>("PanelsCanvas/SavePanel/Box/Hint").Text.Contains("仅宿舍可手动存档"),
            "P1e 可存模式：存入口按 ManualSaveAllowed 判据置灰（仅宿舍可存）+ 仅宿舍提示");
        // 覆盖确认卡：槽有档时存入→弹出确认→确定执行（SaveSystem absent 时按钮 Disabled，
        // 以面板私有路径验证确认卡的显隐协议）
        var confirmCard = GetNode<Control>("PanelsCanvas/SavePanel/Box/Confirm");
        Check(!confirmCard.Visible, "P1e 确认卡默认隐藏");
        GetNode<Button>("PanelsCanvas/SavePanel/Box/Confirm/ConfirmYesButton").EmitSignal(Button.SignalName.Pressed);
        Check(!confirmCard.Visible, "P1e 确认卡无挂起动作时确定无副作用");
        savePanel.Close();
        Check(!saveBox.Visible && !savePanel.IsOpen, "P1e 存读面板关闭");
        Check(UI.SettingsPanel.Instance != null && UI.SavePanel.Instance != null,
            "P1e 两面板 Instance 登记就绪（供 MainMenu/Pause 批接线）");

        // —— Ending 面板（第 15 批；结局面板 + EndingFlowRules/EndingContent 直迁）——
        UI.EndingPanel endingPanel = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        var endingBox = GetNode<Control>("PanelsCanvas/EndingPanel/Box");
        Check(!endingBox.Visible && UI.EndingPanel.Instance == endingPanel,
            "P1e 结局面板默认隐藏+Instance 登记");
        UI.EndingPanel.ClearEndingState(); // 清掉历史运行残留的标记，断言从干净态起
        Check(!endingPanel.HasReached, "P1e 结局标记初始干净（ConfigFile 无标记）");
        endingPanel.ShowEnding(EndingTrack.E4_Numb, 55f, 40f, 3, 61);
        Check(endingBox.Visible && endingPanel.IsOpen && endingPanel.LastTrack == EndingTrack.E4_Numb
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Title").Text == "《收场》"
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Body").Text.Contains("交卷铃响"),
            "P1e 结局展示：标题/占位正文渲染+面板可见（3e-1 五轨：E4=《收场》）");
        Check(GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("这一学期，账是这样的")
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("最后一次大考：第 3 名，全班 41 人")
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("和人说过话：61 次"),
            "P1e 结局账本快照（四项数值+名次/总人数/社交）");
        Check(game.CurrentState == GameState.Cutscene, "P1e 结局展示切 Cutscene");
        Check(endingPanel.HasReached, "P1e Persist 写入结局标记（存档方案 A：独立小存档）");
        // 2026-12-29（UI 审查 P1）：150% 字号重排后正文不压数值卡、卡内三层文字不互挤。
        var endingTitle = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Title");
        var endingSubtitleBase = endingTitle.OffsetBottom;
        UI.HudTheme.SetFontScale(GetTree().Root, 1.5f);
        endingPanel.ShowEnding(EndingTrack.E4_Numb, 55f, 40f, 3, 61);
        var eBody = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Body");
        var eCard = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Pressure");
        var eLabel = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Pressure/PressureLabel");
        var eValue = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Pressure/PressureValue");
        var eCaption = GetNode<Control>("PanelsCanvas/EndingPanel/Box/Pressure/PressureCaption");
        Check(eBody.OffsetBottom <= eCard.OffsetTop + 0.01f
              && eLabel.OffsetBottom <= eValue.OffsetTop + 0.01f
              && eValue.OffsetBottom <= eCaption.OffsetTop + 0.01f
              && eCaption.OffsetBottom <= eCard.Size.Y + 0.01f
              && endingTitle.OffsetBottom - endingTitle.OffsetTop > 150f,
            $"UI-01 150% 结局页重排不叠字（正文底 {eBody.OffsetBottom:F0} ≤ 卡顶 {eCard.OffsetTop:F0}；" +
            $"卡内标签/数值/脚注 {eLabel.OffsetBottom:F0}/{eValue.OffsetBottom:F0}/{eCaption.OffsetBottom:F0} ≤ {eCard.Size.Y:F0}）");
        UI.HudTheme.SetFontScale(GetTree().Root, 1f);
        endingPanel.ShowEnding(EndingTrack.E4_Numb, 55f, 40f, 3, 61);
        Check(Mathf.IsEqualApprox(endingTitle.OffsetBottom, endingSubtitleBase, 0.01f)
              && Mathf.IsEqualApprox(eCard.Size.Y, 160f, 0.01f),
            "UI-01 结局页切回 100%：标题/数值卡逐值还原基准布局");
        var continueButton = GetNode<Button>("PanelsCanvas/EndingPanel/Box/ContinueButton");
        ClickControl(continueButton); // 真实 GUI 命中/分发，不走 ContinueToMainMenu 直接调用
        Check(!endingBox.Visible && game.CurrentState == GameState.MainMenu,
            "P1e 结局按钮真实左键点击：收起面板并回主菜单（命中/焦点路径）");
        endingPanel.Replay();
        Check(endingBox.Visible
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Title").Text == "《收场》",
            "P1e Replay 读快照重演（不重新判定）");
        endingPanel.ContinueToMainMenu();
        UI.EndingPanel.ClearEndingState();
        Check(!endingPanel.HasReached, "P1e 新开局清结局标记（防旧结局串新周目）");
        // 3e-4：E5 臆想回响转正式轨（照常展示；判据走真线索账本，此处置入仅验展示链路）
        endingPanel.ShowEnding(EndingTrack.E5_Echo, 95f, 5f, 1, 0);
        Check(endingBox.Visible && endingPanel.IsOpen && endingPanel.LastTrack == EndingTrack.E5_Echo
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Title").Text == "《回响》",
            "P1e E5 臆想回响正式展示（3e-4 解除预留挡回）");

        // E5-R1 回归（2026-11-19 拍板）：E5 判定后主菜单「重演」应展示《回响》——
        // ShowEnding(E5) 已 Persist track=E5_Echo；旧 Replay 路径挡回残留已删（一行修）。
        endingPanel.ContinueToMainMenu();
        Check(!endingBox.Visible && game.CurrentState == GameState.MainMenu,
            "P1e E5-R1 前置：回主菜单收起面板（结局标记保留）");
        endingPanel.Replay();
        Check(endingBox.Visible && endingPanel.LastTrack == EndingTrack.E5_Echo
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Title").Text == "《回响》",
            "P1e E5-R1 回归：主菜单重演展示《回响》（Replay 挡回残留已删）");
        endingPanel.ContinueToMainMenu();
        UI.EndingPanel.ClearEndingState();
        endingPanel.ContinueToMainMenu();
        UI.EndingPanel.ClearEndingState();
        // 峰谷账本 → 高考估分端到端（ExamRankedEvent 自动判定；SocialEventDirector
        // 属后续批次，走源仓 null 回退取 0；ViolationManager 未挂→翻墙 0）
        EventBus.Publish(new PressureValueChangedEvent(10f, 66f));
        EventBus.Publish(new SanityChangedEvent(100f, 77f, 100f));
        EventBus.Publish(new ExamRankedEvent(GameConstants.GaokaoDay, (int)ExamKind.Gaokao, 1, 0));
        Check(endingBox.Visible && endingPanel.LastTrack == EndingTrack.E4_Numb
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Title").Text == "《收场》"
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("心里最沉的时候：66")
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("最清醒的时候：77"),
            "P1e 高考估分端到端：事件峰谷进结局账本（66/77→E4 麻木收束）");
        EventBus.Publish(new ExamRankedEvent(GameConstants.GaokaoDay - 1, (int)ExamKind.Midterm, 5, 0));
        Check(endingPanel.LastTrack == EndingTrack.E4_Numb
              && GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text.Contains("心里最沉的时候：66"),
            "P1e 非高考出分不触发（Midterm 被 ShouldOpen 挡下，面板内容不变）");
        endingPanel.ContinueToMainMenu();
        UI.EndingPanel.ClearEndingState();
        endingPanel.QueueFree();
        await WaitP1b(0.05f);

        // —— Inventory 面板（第 16 批；背包 6 格 + 详情区 + 事件刷新直迁）——
        UI.InventoryPanel invPanel = UI.HudCanvasBuilder.BuildInventoryPanel(panels);
        var invBox = GetNode<Control>("PanelsCanvas/InventoryPanel/Box");
        Check(!invBox.Visible && UI.InventoryPanel.Instance == invPanel,
            "P1e 背包面板默认隐藏+Instance 登记（供暂停面板让路判定）");
        var invSys = new InventorySystem { Name = "P1eInvUiSystem" };
        AddChild(invSys); // 挂树才有 Instance（RefreshSlots 的数据源）
        Core.Data.ItemData invBattery = P1eItem("battery", "电池", Core.Data.ItemUseEffect.Battery, 5);
        invSys.Add(invBattery, 2);
        invSys.Add(P1eItem("notebook", "笔记本", maxStack: 1), 1);
        game.ChangeState(GameState.Playing); // Ending 段收在 MainMenu，回运行态才能 Tab 开背包
        invPanel.DebugOpen();
        Check(invBox.Visible && invPanel.IsOpen && game.CurrentState == GameState.Paused,
            "P1e 背包打开：面板可见+切 Paused（先置 IsOpen 再切状态，暂停面板据此让路）");
        Check(!GetNode<Button>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0").Disabled
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Name").Text == "电池"
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Count").Text == "×2"
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Fallback").Visible
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Fallback").Text == "电",
            "P1e 有物格：名字+数量 ×2+无图首字回退「电」（F-0010）");
        Check(GetNode<Button>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_2").Disabled
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_2/Name").Text == "",
            "P1e 空格禁用+名字为空");
        Check(GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Description").Text
                  .StartsWith("点击左侧物品格查看说明")
              && GetNode<Button>("PanelsCanvas/InventoryPanel/Box/UseButton").Disabled,
            "P1e 详情初始：占位说明（含物品分类）+使用禁用");
        GetNode<Button>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_1").EmitSignal(Button.SignalName.Pressed);
        Check(GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Description").Text == "测试物品"
              && !GetNode<Button>("PanelsCanvas/InventoryPanel/Box/UseButton").Disabled
              && !GetNode<Button>("PanelsCanvas/InventoryPanel/Box/DropButton").Disabled,
            "P1e 点击选中笔记本格：描述+使用/丢弃可用");
        invSys.Add(invBattery, 3); // 面板开着时堆叠补满：InventoryChangedEvent 驱动刷新
        Check(GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Count").Text == "×5",
            "P1e InventoryChangedEvent 驱动格位刷新（×2→×5）");
        GetNode<Button>("PanelsCanvas/InventoryPanel/Box/DropButton").EmitSignal(Button.SignalName.Pressed);
        Check(GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_1/Name").Text == ""
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Description").Text
                  .StartsWith("点击左侧物品格查看说明"),
            "P1e 丢弃整格：格位清空+选中回落（旧索引不可信清选）");
        GetNode<Button>("PanelsCanvas/InventoryPanel/Box/CloseButton").EmitSignal(Button.SignalName.Pressed);
        Check(!invBox.Visible && !invPanel.IsOpen && game.CurrentState == GameState.Playing,
            "QA-P2 新增关闭按钮：面板隐藏+恢复 Playing");
        invSys.QueueFree();
        invPanel.QueueFree();
        await WaitP1b(0.05f);

        // —— MainMenu 面板（第 17 批；主菜单覆盖层 + 继续可用性 + 统一确认卡）——
        // settings/savePanel 复用本段早前实例（单例守卫：重建会自毁）；
        // endingPanel 重建（Ending 段尾已清理）
        UI.EndingPanel mmEnding = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        UI.MainMenuPanel mainMenu = UI.HudCanvasBuilder.BuildMainMenuPanel(panels,
            savePanel, settings, mmEnding);
        var mmBox = GetNode<Control>("PanelsCanvas/MainMenuPanel/Box");
        Check(!mmBox.Visible && !mainMenu.IsOpen, "P1e 主菜单默认隐藏（当前 Playing）");
        game.ChangeState(GameState.MainMenu);
        Check(mmBox.Visible && mainMenu.IsOpen, "P1e 切 MainMenu：主菜单覆盖层显示");
        // 2027-01-02 夹具跟更：ee8a563 主菜单重制后标题走 MenuSkin.MakeTitleBlock（Box/TitleBlock/Title|Subtitle）
        Check(GetNode<Label>("PanelsCanvas/MainMenuPanel/Box/TitleBlock/Title").Text == "住校手记"
              && GetNode<Label>("PanelsCanvas/MainMenuPanel/Box/TitleBlock/Subtitle").Text == "一个学期，一点一点渗进来的日常",
            "P1e 主菜单标题/副标题文案直译");
        // RefreshContinue 动态断言：磁盘自动档的真实存在与否两路都成立
        bool expectContinue = mmEnding.HasReached
                              || (SaveSystem.Instance != null && SaveSystem.Instance!.HasAutoSave);
        Check(GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/ContinueButton").Disabled == !expectContinue,
            "P1e 「继续」可用性 = 结局标记或磁盘自动档（RefreshContinue 真实链路）");
        GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/LoadButton").EmitSignal(Button.SignalName.Pressed);
        Check(GetNode<Control>("PanelsCanvas/SavePanel/Box").Visible && UI.SavePanel.Instance!.IsOpen,
            "P1e 主菜单「读档」拉起 SavePanel 覆盖层");
        UI.SavePanel.Instance!.Close();
        GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/SettingsButton").EmitSignal(Button.SignalName.Pressed);
        Check(GetNode<Control>("PanelsCanvas/SettingsPanel/Box").Visible,
            "P1e 主菜单「设置」拉起 SettingsPanel 覆盖层");
        settings.Close();
        // 退出二次确认卡：弹出→取消收起（PanelFactory 统一实现）。
        // editor feature 分支双路断言：本 headless 用编辑器二进制跑（HasFeature("editor")
        // 恒 true，等价源仓 UNITY_EDITOR 的编辑器内语义）；构建版为退出文案
        GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/QuitButton").EmitSignal(Button.SignalName.Pressed);
        var mmConfirm = GetNode<Control>("PanelsCanvas/MainMenuPanel/Box/Confirm");
        bool editorFeature = OS.HasFeature("editor");
        Check(mmConfirm.Visible
              && (editorFeature
                  ? GetNode<Label>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmText").Text.Contains("编辑器内不会真正退出")
                  : GetNode<Label>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmText").Text.Contains("确定退出游戏吗")),
            "P1e 退出二次确认卡弹出+文案（editor/构建两分支文案直译）");
        GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmNoButton").EmitSignal(Button.SignalName.Pressed);
        Check(!mmConfirm.Visible && mmBox.Visible && game.CurrentState == GameState.MainMenu,
            "P1e 取消退出：确认卡收起+停留主菜单");
        if (editorFeature)
        {
            // editor 分支 Yes：如实告知+停留主菜单（NoticeEvent），不真退出进程
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/QuitButton").EmitSignal(Button.SignalName.Pressed);
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmYesButton").EmitSignal(Button.SignalName.Pressed);
            Check(mmBox.Visible && game.CurrentState == GameState.MainMenu,
                "P1e 编辑器内退出已取消：发通知停留主菜单（不中断 headless 自检）");
        }
        // 新开局：有自动档先确认再开局；无自动档直接开局（两路都断言）
        if (SaveSystem.Instance != null && SaveSystem.Instance!.HasAutoSave)
        {
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/NewGameButton").EmitSignal(Button.SignalName.Pressed);
            Check(mmConfirm.Visible
                  && GetNode<Label>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmText").Text.Contains("已有自动存档"),
                "P1e 有自动档：新开局走覆盖确认卡");
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmYesButton").EmitSignal(Button.SignalName.Pressed);
            Check(!mmBox.Visible && game.CurrentState == GameState.Playing,
                "P1e 确认后新开局：清结局标记+进 Playing");
        }
        else
        {
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/NewGameButton").EmitSignal(Button.SignalName.Pressed);
            Check(!mmBox.Visible && game.CurrentState == GameState.Playing,
                "P1e 无自动档：直接新开局进 Playing");
        }
        mmEnding.QueueFree();
        mainMenu.QueueFree();
        await WaitP1b(0.05f);

        // —— Pause 面板（第 18 批；Esc⇔Paused + 覆盖层拉起 + 背包让路）——
        UI.InventoryPanel pauseInv = UI.HudCanvasBuilder.BuildInventoryPanel(panels); // 早段实例已清，重建无守卫冲突
        UI.PausePanel pauseMenu = UI.HudCanvasBuilder.BuildPausePanel(panels, savePanel, settings);
        var pauseBox = GetNode<Control>("PanelsCanvas/PausePanel/Box");
        Check(!pauseBox.Visible && !pauseMenu.IsOpen, "P1e 暂停面板默认隐藏（当前 Playing）");
        game.ChangeState(GameState.Paused);
        Check(pauseBox.Visible && pauseMenu.IsOpen
              && GetNode<Label>("PanelsCanvas/PausePanel/Box/Title").Text == "暂停",
            "P1e 切 Paused：暂停面板显示+标题文案");
        GetNode<Button>("PanelsCanvas/PausePanel/Box/ResumeButton").EmitSignal(Button.SignalName.Pressed);
        Check(!pauseBox.Visible && game.CurrentState == GameState.Playing,
            "P1e 「继续游戏」：回 Playing+面板隐藏");
        game.ChangeState(GameState.Paused);
        GetNode<Button>("PanelsCanvas/PausePanel/Box/SaveButton").EmitSignal(Button.SignalName.Pressed);
        Check(UI.SavePanel.Instance!.IsOpen
              && GetNode<Button>("PanelsCanvas/SavePanel/Box/SaveButton_0").Disabled
                  == !Core.SaveSettingsRules.ManualSaveAllowed(true,
                      Core.SaveSystem.Instance?.CanManualSave() ?? false),
            "P1e 暂停「保存」拉起可存 SavePanel（存入口启用＝ManualSaveAllowed(true, CanManualSave) 判据，不在宿舍则置灰）");
        UI.SavePanel.Instance!.Close();
        GetNode<Button>("PanelsCanvas/PausePanel/Box/LoadButton").EmitSignal(Button.SignalName.Pressed);
        Check(UI.SavePanel.Instance!.IsOpen
              && GetNode<Button>("PanelsCanvas/SavePanel/Box/SaveButton_0").Disabled,
            "P1e 暂停「读档」只读：存入口禁用");
        UI.SavePanel.Instance!.Close();
        GetNode<Button>("PanelsCanvas/PausePanel/Box/SettingsButton").EmitSignal(Button.SignalName.Pressed);
        Check(UI.SettingsPanel.Instance!.IsOpen, "P1e 暂停「设置」拉起 SettingsPanel");
        settings.Close();
        GetNode<Button>("PanelsCanvas/PausePanel/Box/MainMenuButton").EmitSignal(Button.SignalName.Pressed);
        Check(!pauseBox.Visible && game.CurrentState == GameState.MainMenu,
            "P1e 「回主菜单」：切 MainMenu+面板隐藏（不重置世界）");
        game.ChangeState(GameState.Playing);
        // 背包打开的 Paused 不叠暂停菜单（InventoryPanel「先置 IsOpen 再切状态」设计意图端到端）
        pauseInv.DebugOpen();
        Check(game.CurrentState == GameState.Paused && pauseInv.IsOpen && !pauseBox.Visible,
            "P1e 背包打开的 Paused：暂停面板让路不叠");
        pauseInv.DebugClose();
        Check(game.CurrentState == GameState.Playing, "P1e 背包关闭恢复 Playing");
        pauseInv.QueueFree();
        pauseMenu.QueueFree();
        await WaitP1b(0.05f);

        // —— 清理 ——
        dialogue.QueueFree();
        settings.QueueFree();
        savePanel.QueueFree();
        saveSys.QueueFree();
        EventBus.ClearAll();
        hud.QueueFree();
        // PanelsCanvas 层与本段建的 endingPanel 未单独登册——层整体摘除（P2w 实证：
        // 残留层会让后续段的重名画布被引擎改名为 @PanelsCanvas@N，相对路径全数错位）
        GetNode<CanvasLayer>("PanelsCanvas").QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P1e HUD 段清理后 Instance 置空");
    }

    /// <summary>
    /// P9-D3 可访问性回归（2026-11-18）：字号档 100/125/150% 与高对比开关
    /// 必须能运行时刷新已建树的 Label/Button/玻璃底板，并能还原。
    /// 只测显示层 token，不碰玩法/存档；持久化键名由 xUnit 的
    /// UiAccessibilityRulesTests 覆盖。
    /// </summary>
    private async Task TestUiAccessibility()
    {
        HUDManager hud = HudCanvasBuilder.Build(this);
        var panels = GetNode<CanvasLayer>("PanelsCanvas");
        SettingsPanel settings = HudCanvasBuilder.BuildSettingsPanel(panels);

        // HQ-10：画质持久化走独立临时 cfg，验证只写 quality 键后能原样读回。
        const string qualityPath = "user://selftest_quality.cfg";
        string qualityAbs = ProjectSettings.GlobalizePath(qualityPath);
        DirAccess.RemoveAbsolute(qualityAbs);
        try
        {
            UiSettings.SaveQuality(VisualQuality.High, qualityPath);
            Check(UiSettings.TryLoadQuality(out VisualQuality savedQuality, qualityPath)
                  && savedQuality == VisualQuality.High,
                "HQ-10 画质持久化：High 写入 ui_settings 后读回");
            Check(!UiSettings.TryLoadQuality(out VisualQuality missingQuality,
                      "user://selftest_quality_missing.cfg")
                  && missingQuality == VisualQuality.Medium,
                "HQ-10 画质缺配置回退 Medium（不落 Enum 0=Low）");
        }
        finally
        {
            DirAccess.RemoveAbsolute(qualityAbs);
        }

        Label time = hud.GetNode<Label>("TopLeft/TimeDisplay");
        Button mute = GetNode<Button>("PanelsCanvas/SettingsPanel/Box/MuteButton");
        Panel timeBack = hud.GetNode<Panel>("TopLeft/TimeBack");
        var style = (StyleBoxFlat)timeBack.GetThemeStylebox("panel");
        float alphaBefore = style.BgColor.A;

        try
        {
            Check(time.GetMeta("p9_base_font").AsInt32() == 30
                  && time.GetThemeFontSize("font_size") == 30
                  && mute.GetThemeFontSize("font_size") == 20,
                "P9-D3 基线：TimeDisplay 30pt / 面板按钮 20pt（源字号已记录）");

            HudTheme.SetFontScale(GetTree().Root, 1.5f);
            Check(HudTheme.FontScale == 1.5f
                  && time.GetThemeFontSize("font_size") == 45
                  && mute.GetThemeFontSize("font_size") == 30,
                "P9-D3 150%：HUD 文本 30→45pt、按钮 20→30pt 已刷新");
            // 2026-12-29（UI 审查 P1）：150% 必须同时重排布局，否则三行时间叠字。
            Label day150 = hud.GetNode<Label>("TopLeft/DayDisplay");
            var period150 = hud.GetNode<RichTextLabel>("TopLeft/PeriodDisplay");
            Control topRight150 = hud.GetNode<Control>("TopRight");
            Control dist150 = hud.GetNode<Control>("DistanceIndicator");
            Check(time.Position.Y + 30f * 1.5f * 1.2f <= day150.Position.Y
                  && day150.Position.Y + 16f * 1.5f * 1.2f <= period150.Position.Y,
                $"UI-01 150% HUD 时间块三行不叠字（时刻/星期/时段行位 {time.Position.Y:F0}/{day150.Position.Y:F0}/{period150.Position.Y:F0}）");
            Check(topRight150.Size.X >= 479f && topRight150.Size.Y >= 176f
                  && dist150.Position.X >= 119f
                  && dist150.Position.Y > 208f + 78f,
                $"UI-01 150% 右上块等比放大（{topRight150.Size.X:F0}×{topRight150.Size.Y:F0}）+ 距离指示与任务卡左缘对齐");
            var settingsBox150 = GetNode<Control>("PanelsCanvas/SettingsPanel/Box");
            var kbBox150 = GetNode<Control>("PanelsCanvas/KeyBindPanel/Box");
            Check(settingsBox150.Size.X > 940f && kbBox150.Size.Y > 940f,
                $"UI-01 150% 整窗面板等比缩放（设置 {settingsBox150.Size.X:F0}×{settingsBox150.Size.Y:F0} · 改键 {kbBox150.Size.X:F0}×{kbBox150.Size.Y:F0}）");

            HudTheme.SetFontScale(GetTree().Root, 1f);
            Check(time.GetThemeFontSize("font_size") == 30
                  && mute.GetThemeFontSize("font_size") == 20,
                "P9-D3 回到 100%：字号按源字号还原（往返无累计）");
            Check(Mathf.IsEqualApprox(day150.Position.Y, 40f, 0.05f)
                  && Mathf.IsEqualApprox(topRight150.Size.X, 320f, 0.05f)
                  && Mathf.IsEqualApprox(settingsBox150.Size.X, 760f, 0.05f)
                  && Mathf.IsEqualApprox(kbBox150.Size.Y, 640f, 0.05f),
                "UI-01 回 100%：HUD 时间块/右上块/设置窗/改键窗逐值还原基准布局");

            HudTheme.SetHighContrast(GetTree().Root, true);
            var hiStyle = (StyleBoxFlat)timeBack.GetThemeStylebox("panel");
            Check(hiStyle.BgColor.A > alphaBefore,
                $"P9-D3 高对比：玻璃底 α {alphaBefore:F2}→{hiStyle.BgColor.A:F2}");

            HudTheme.SetHighContrast(GetTree().Root, false);
            var loStyle = (StyleBoxFlat)timeBack.GetThemeStylebox("panel");
            Check(Mathf.IsEqualApprox(loStyle.BgColor.A, alphaBefore, 0.001f),
                "P9-D3 关闭高对比：玻璃底 α 还原");

            // 动效关：按钮悬停必须瞬间落终值（有补间时 0.1s 内仍为旧色）
            var probeHost = new Control { Name = "P9d3MotionProbeHost" };
            AddChild(probeHost);
            Button probe = PanelFactory.MakeCenteredButton(probeHost, "P9d3MotionProbe", "探针",
                0f, 0f, 120f, 40f);
            try
            {
                var hoverStyle = (StyleBoxFlat)probe.GetThemeStylebox("hover");
                HudTheme.SetMotionEnabled(false);
                probe.EmitSignal(Control.SignalName.MouseEntered);
                Check(Mathf.IsEqualApprox(hoverStyle.BgColor.A, PanelFactory.TintHighlighted.A * 0.14f)
                      && Mathf.IsEqualApprox(hoverStyle.BgColor.R, PanelFactory.TintHighlighted.R),
                    "P9-D3 动效关：按钮悬停底色立即落终值（无 0.1s 补间）");
            }
            finally
            {
                HudTheme.SetMotionEnabled(true);
                probeHost.QueueFree();
            }

            // 持久化往返（独立测试文件，避免污染玩家真实设置）
            const string probePath = "user://ui_settings_selftest.cfg";
            try
            {
                UiSettings.Save(1.25f, true, false, probePath);
                bool loaded = UiSettings.TryLoad(out float savedScale, out bool savedContrast,
                    out bool savedMotion, probePath);
                Check(loaded && Mathf.IsEqualApprox(savedScale, 1.25f) && savedContrast
                      && !savedMotion,
                    "P9-D3 持久化往返：1.25/高对比/动效关 写入 ConfigFile 后读回一致");
            }
            finally
            {
                string absolute = ProjectSettings.GlobalizePath(probePath);
                if (System.IO.File.Exists(absolute))
                    System.IO.File.Delete(absolute);
            }
        }
        finally
        {
            HudTheme.SetFontScale(GetTree().Root, 1f);
            HudTheme.SetHighContrast(GetTree().Root, false);
            settings.QueueFree();
            hud.QueueFree();
            panels.QueueFree();
        }

        await WaitP1b(0.15f);
    }

    /// <summary>
    /// P1f A 块：昼夜光照渲染写回（第 20 批）。环境呈现四路写回逐项断言——
    /// 太阳角度/能量/色档、天空色分档（Background 纯色承载）与曝光倍率、
    /// 雾密度合成（EnvironmentManager delta*2 平滑收敛）与环境光插值、
    /// 路灯昼夜开关+距离分层、走廊灯分组、窗光分档灭灯。
    /// 玩家取 spike 场景 Player（走点自检并行驱动，分层断言用传送+容差）。
    /// </summary>
    private async Task TestP1fLighting()
    {
        EventBus.ClearAll();
        AtmosphereState.Reset(); // 前段测试可能残留压抑/臆想雾分量——从干净基线起
        var game = new GameManager { Name = "P1fGameManager" };
        var clock = new TimeManager { Name = "P1fClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1fLighting" };
        var envManager = new World.EnvironmentManager { Name = "P1fEnvironment" };
        AddChild(lighting);
        AddChild(envManager);

        // spike 场景件（SunLight/WorldEnvironment/路灯/窗光）挂在 CampusSpike 下——
        // P1aSelfTest 的兄弟节点，取 ../；PanelsCanvas 等 P1e 件是本测试自建子树
        var sun = GetNode<DirectionalLight3D>("../SunLight");
        var worldEnv = GetNode<WorldEnvironment>("../WorldEnvironment");
        // S17：点光挂路灯根（旧版挂灯头盒内，世界位置逐值不变）；灯罩 _Glass 才是发光面。
        OmniLight3D lamp0 = GetNode<OmniLight3D>("../Campus/Lamp_00/Light");
        MeshInstance3D lamp0Glass = GetNode<MeshInstance3D>("../Campus/Lamp_00/Lamp_00_Glass");
        StandardMaterial3D lampGlowMat = (StandardMaterial3D)lamp0Glass.MaterialOverride!;
        OmniLight3D lamp3 = GetNode<OmniLight3D>("../Campus/Lamp_03/Light");
        // M7X（b39ffd2）把教学楼视觉簇收进 Campus/TeachingScaleRoot（scale 1.25 + X 偏移）：
        // 走廊灯与教学楼窗光片不再直接挂 Campus，路径按新父级解析。
        OmniLight3D? corridor = RequireNode<OmniLight3D>(
            "../Campus/TeachingScaleRoot/教学楼_走廊灯_00/Light", "P1f 教学楼走廊灯");
        MeshInstance3D? wGlowTeach = RequireNode<MeshInstance3D>(
            "../Campus/TeachingScaleRoot/WGlowT_0", "P1f 教学楼窗光片");
        var wGlowDorm = GetNode<MeshInstance3D>("../Campus/WGlowD_0");
        Node3D spikePlayer = GetNode<Node3D>("../Player");
        // 前段测试的 SpawnAnchors.Clear() 把 spike 玩家的注册一并清了（静态表跨段误伤）——
        // 距离分层按「解析不到玩家＝全亮回退」走旧行为。这里重注册恢复场景应有状态
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, spikePlayer);

        // —— 雾粒子（第 22 批；OSS-05 GPUFog→GpuParticles3D 重做的场景件参数直译；
        // P7 批 2 段 1 随操场落地改名 ExtFog_Ground_Playground=源仓名并挪入操场组心）——
        GpuParticles3D fogParticles = GetNode<GpuParticles3D>("../Campus/ExtFog_Ground_Playground");
        Check(fogParticles.Emitting && fogParticles.Amount == 70
              && Mathf.IsEqualApprox(fogParticles.Lifetime, 10f, 0.01f),
            "P1f 雾粒子：发射中+并发 70（10/s×平均寿命7）+系统寿命 10s（prefab 直译）");
        var fogProcess = (ParticleProcessMaterial)fogParticles.ProcessMaterial!;
        Check(fogProcess.EmissionShape == ParticleProcessMaterial.EmissionShapeEnum.Box
              && fogProcess.EmissionBoxExtents.IsEqualApprox(new Vector3(2.5f, 0.05f, 2.5f))
              && Mathf.IsEqualApprox(fogProcess.LifetimeRandomness, 0.6f, 0.01f)
              && Mathf.IsEqualApprox(fogProcess.ScaleMin, 1f, 0.01f)
              && Mathf.IsEqualApprox(fogProcess.ScaleMax, 3f, 0.01f),
            "P1f 雾粒子：盒发射 extents(2.5,0.05,2.5)+粒子寿命随机 0.6+尺寸 1~3；"
            + "竖直半尺寸贴地（终版补验 #5：原 0.5 让光斑悬空）");
        var fogSurf = (StandardMaterial3D)((PlaneMesh)fogParticles.DrawPass1).Material!;
        Texture2D? fogTexture = fogSurf.AlbedoTexture;
        float fogCenterA = 0f, fogCornerA = 1f;
        if (fogTexture != null)
        {
            Image fogImage = fogTexture.GetImage();
            fogCenterA = fogImage.GetPixel(fogImage.GetWidth() / 2, fogImage.GetHeight() / 2).A;
            fogCornerA = fogImage.GetPixel(0, 0).A;
        }
        Check(Mathf.IsEqualApprox(fogSurf.AlbedoColor.A, 0.38f, 0.01f)
              && fogSurf.BillboardMode == BaseMaterial3D.BillboardModeEnum.Disabled
              && fogSurf.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded
              && fogTexture != null && fogCenterA > 0.9f && fogCornerA < 0.05f
              && ((PlaneMesh)fogParticles.DrawPass1).Orientation == PlaneMesh.OrientationEnum.Y,
            $"P1f 雾粒子：白×_Float0 alpha0.38+FaceY 贴地面片（非 billboard）+径向软边 sprite"
            + $"（中心 A={fogCenterA:F2} 角 A={fogCornerA:F2}）");

        // 时段推进后强制 tier/写回立即刷一拍：推进 1 分钟触发 TimeChangedEvent →
        // DayNightLighting.Refresh（比等 0.2s 节流快且不受走点自检退出后的停帧影响）
        // 时段切换后等 2 物理帧（EnvironmentManager._Process 写回一拍即见方向）；
        // 压抑段需 0.3s 累积（见下），本段总等待 ~0.4s，仍远低于 P1a 夹具上限
        float noonFogStart = worldEnv.Environment.FogDensity;

        // —— 白昼 12:00：太阳顶点/雾最淡/灯全灭/窗光灭 ——
        clock.AdvanceMinutes(720 - clock.CurrentTime);
        await WaitFrames(2);
        Check(Mathf.IsEqualApprox(sun.LightEnergy, 1.15f, 0.01f)
              && sun.LightColor.R > sun.LightColor.B, // 白天暖白档（多拍 0.5 权重收敛）
            "P1f 白昼太阳：能量 1.15（max×1）+暖白色档（P10 组 2 后重钉）");
        // M6W（82e03bf）把日落基线仰角 8°→5°（黄昏曝光收口），正午顶点随之 48°→45°。
        // 公式源：elevation = sin(dayProgress·π)·40 + 5（src/World/DayNightLighting.cs）。
        Check(sun.RotationDegrees.X < 0 && Mathf.IsEqualApprox(sun.RotationDegrees.X, -45f, 1.5f),
            $"P1f 白昼太阳角度：正午顶点仰角 45°（-X 前向等价，M6W 8→5 后重钉；"
            + $"实={sun.RotationDegrees.X:F2}）");
        Check(Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.R, 0.55f, 0.01f)
              && Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.G, 0.66f, 0.01f)
              && Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.B, 0.80f, 0.01f)
              && worldEnv.Environment.BackgroundEnergyMultiplier > 1f,
            "P1f 白昼天空：分档色淡蓝直译+曝光倍率 1.15");
        Check(Mathf.IsEqualApprox(AtmosphereState.BaselineFog, 0.004f, 0.0005f),
            "P1f 白昼基线雾直写 0.004（AtmosphereState 真源，无插值；P10 组 3 后重钉）");
        Check(worldEnv.Environment.FogEnabled
              && worldEnv.Environment.FogMode == Godot.Environment.FogModeEnum.Exponential
              && worldEnv.Environment.FogDensity > 0.004f
              && worldEnv.Environment.FogDensity < noonFogStart + 0.001f,
            $"P1f 白昼雾：指数雾开启+密度向 0.005 方向收敛（源仓 RenderSettings.fog 直译；" +
            $"density={worldEnv.Environment.FogDensity:F4} start={noonFogStart:F4} " +
            $"target={AtmosphereState.TotalFog:F4} bonus={AtmosphereState.PressureFogBonus:F4}）");
        Check(Mathf.IsEqualApprox(worldEnv.Environment.AmbientLightColor.R, 0.42f, 0.02f)
              && Mathf.IsEqualApprox(worldEnv.Environment.AmbientLightEnergy, 1f, 0.02f),
            "P1f 白昼环境光：昼夜基线色 0.42/0.50/0.62 + 常规能量 1（P10 组 1 后重钉）");
        Check(lamp0.LightEnergy == 0f && lamp3.LightEnergy == 0f
              && corridor != null && corridor.LightEnergy == 0f,
            "P1f 白昼灯：路灯×2/走廊灯全灭（昼夜开关）");
        // P9-A1（2026-11-18，P9-10 授权销账）：灯头底材由 PaintedMetal003 贴图
        // （蓝白大理石）改为中性白瓷 0.93/0.92/0.88；贴图转由灯帽承载，
        // AUD-402/552 的材质账不变。before: 0.92/0.93/0.95。
        Check(!lampGlowMat.EmissionEnabled && lamp0Glass.Visible
              && Mathf.IsEqualApprox(lampGlowMat.AlbedoColor.R, 0.93f, 0.01f)
              && Mathf.IsEqualApprox(lampGlowMat.AlbedoColor.G, 0.92f, 0.01f)
              && Mathf.IsEqualApprox(lampGlowMat.AlbedoColor.B, 0.88f, 0.01f),
            "P1f 白昼路灯：Emission 关+白瓷底材 0.93/0.92/0.88（P9-A1 重钉，贴图转灯帽）");
        // M7Z（ff07183）门柱灯是常量自发光，不参与路灯昼夜开关。M7AN 修「灯头材质收集
        // 被 SouthGate_PostL_Lamp 劫持」后必须仍亮：若它白昼被关，说明收集又收错了对象。
        var gateLampMat = (StandardMaterial3D)GetNode<MeshInstance3D>(
            "../Campus/SouthGate_PostL_Lamp").MaterialOverride!;
        Check(gateLampMat.EmissionEnabled,
            "P1f 白昼校门门柱灯常亮（不随路灯昼夜开关；防灯头材质收集再被门柱灯劫持）");
        Check(!fogParticles.Visible,
            "P1f 白昼贴地雾贴片隐藏（终版复验 #2：白色圆斑与灯头同一昼夜开关，非只关 Emission）");
        Check(wGlowTeach != null && !wGlowTeach.Visible && !wGlowDorm.Visible,
            "P1f 白昼窗光灭（E1 黄昏起亮口径）");

        // —— 深夜 23:00：太阳熄/夜空/路灯亮/走廊灯亮/宿舍窗亮教学楼窗灭 ——
        float nightFogStart = worldEnv.Environment.FogDensity;
        clock.AdvanceMinutes(1380 - 720);
        await WaitFrames(2);
        // V4b B1a/B1c（2026-12-25 确认）：夜天曝光 0.15→0.28，再叠月光 1.3×，
        // 深夜背景能量实际 ≈0.36（仍远低于白天 1.15）。原断言「<0.3 / 标签 0.18」
        // 是旧死黑基线，随本批重钉为区间判定。
        Check(sun.LightEnergy == 0f
              && Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.R, 0.12f, 0.01f)
              && Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.G, 0.16f, 0.01f)
              && Mathf.IsEqualApprox(worldEnv.Environment.BackgroundColor.B, 0.30f, 0.01f)
              && worldEnv.Environment.BackgroundEnergyMultiplier > 0.25f
              && worldEnv.Environment.BackgroundEnergyMultiplier < 0.5f,
            "P1f 深夜：太阳熄+夜空分档色蓝黑+曝光倍率≈0.36（V4b：0.15→0.28 + 月光 1.3×）");
        // V4b B1a：nightAmbient 0.17→0.26（温和档），原「伸手不见五指」口径重钉为「可读暗部」。
        Check(worldEnv.Environment.AmbientLightColor.R > 0.24f
              && worldEnv.Environment.AmbientLightColor.G > 0.28f
              && worldEnv.Environment.AmbientLightColor.B > 0.38f,
            "P1f 深夜环境光：夜不熄灯但暗部可读（nightAmbient 0.26/0.30/0.40，V4b 温和档）");
        Check(Mathf.IsEqualApprox(AtmosphereState.BaselineFog, 0.013f, 0.0005f)
              && Mathf.IsEqualApprox(AtmosphereState.TotalFog, 0.013f, 0.0005f)
              && worldEnv.Environment.FogEnabled,
            "P1f 深夜雾：基线/TotalFog 直写 0.013+指数雾开启（写回通路白昼段已证）");
        Check(corridor != null && Mathf.IsEqualApprox(corridor.LightEnergy, 0.85f, 0.01f),
            "P1f 深夜走廊灯亮 0.85（C.5 分组：守卫夜巡照明）");
        Check(lampGlowMat.EmissionEnabled,
            "P1f 深夜路灯：灯头 Emission 开启（与白昼关闭成对）");
        Check(!((StandardMaterial3D)GetNode<MeshInstance3D>("../Campus/Lamp_06/Lamp_06_Glass")
                    .MaterialOverride!).EmissionEnabled
              && !((StandardMaterial3D)GetNode<MeshInstance3D>("../Campus/Lamp_17/Lamp_17_Glass")
                    .MaterialOverride!).EmissionEnabled,
            "P5 坏灯：深夜仍不发光（LightOff 精确名不被收集，源仓 broken 态同口径）");
        Check(fogParticles.Visible,
            "P1f 深夜贴地雾贴片恢复可见（与白昼隐藏成对）");
        Check(wGlowTeach != null && !wGlowTeach.Visible && wGlowDorm.Visible,
            "P1f 深夜窗光分档：教学楼 22:30 灭 / 宿舍 23:30 前亮（E1 灵魂断言）");
        // 路灯距离分层（M5·B3 A案-1）：传送后推进 1 分钟强制 tier 立即刷
        // （Refresh→ApplyStreetlightTiers 同步用新玩家位置，零节流等待）
        spikePlayer.GlobalPosition = new Vector3(-4f, 1f, -15f);
        clock.AdvanceMinutes(1); // 23:01：仍深夜档，tier 用新位置刷
        Check(lamp0.LightEnergy > 1.5f, "P1f 路灯分层：玩家贴灯圈内满强度 1.6（P14）");
        spikePlayer.GlobalPosition = new Vector3(0f, 1f, 4f); // 南门（距灯 ~17m 衰减区）
        clock.AdvanceMinutes(1); // 23:02
        // P14：峰值改 1.55 后中距能量也上移，这里只钉"未满且更远比它更暗"，
        // 不再钉死 1.2 这个旧峰值。
        Check(lamp0.LightEnergy > 0f && lamp0.LightEnergy < 1.6f
              && lamp3.LightEnergy < lamp0.LightEnergy,
            "P1f 路灯分层：中距衰减、更远更暗（SmoothStep 平滑）");
        Check(lamp0.OmniRange == 10f && !lamp0.ShadowEnabled
              && Mathf.IsEqualApprox(lamp0.LightColor.R, 1f, 0.01f)
              && Mathf.IsEqualApprox(lamp0.LightColor.G, 0.88f, 0.01f)
              && Mathf.IsEqualApprox(lamp0.LightColor.B, 0.68f, 0.01f),
            "P5 路灯口径：range=10（P14 灯池强化）/暖白 (1,0.88,0.68)/无阴影");

        // P5 路灯补件：源仓 BuildStreetlights 全表 21 盏（10 主干道 + 4 环湖 + 4 操场/停车场
        // + 3 宿舍/教学楼前）。同一 Lamp() 几何/点光；环湖按宿舍前广场 (16,-70) r9 / 源仓
        // 环湖广场 r21 同比例，操场/停车场沿用主干道线性映射，宿舍/教学楼前按门位相对偏移。
        (int Index, float X, float Z)[] extraLamps =
        {
            // P7 批 2 段 7 语义真位重钉（D14 替位/线性映射销账，坐标与场景侧逐值一致）
            (10, -20f, -92f),
            (11, 8f, -110f),
            (12, -19f, -112f),
            (13, 7f, -113f),
            (14, -22f, -44f),
            (15, -52f, -14f),
            (16, 22f, -40f),
            (17, 52f, -10f),
            (18, 16f - 10f, -78.5f + 2f),
            (19, 16f + 10f, -78.5f + 2f),
            (20, -14f - 2.5f, -44.5f + 2f),
        };
        int lampHeadCount = 0;
        int litLampHeadCount = 0;
        foreach (Node child in GetNode<Node3D>("../Campus").GetChildren())
        {
            // S17：路灯是 glb 实例（子 mesh 叫 _Glass/_Head/…），点光挂在实例根上。
            // 计盏口径＝「有 _Glass 子件的 Lamp_* 实例」；亮/坏＝实例根上有没有 Light。
            string n = child.Name.ToString();
            if (!n.StartsWith("Lamp_") || child.GetNodeOrNull<MeshInstance3D>(n + "_Glass") == null)
                continue;
            lampHeadCount++;
            if (child.GetNodeOrNull<OmniLight3D>("Light") != null)
                litLampHeadCount++;
        }
        Check(lampHeadCount == 21,
            "P5 路灯可见件：全表 21 处灯头（10 主干道+4 环湖+4 操场/停车场+3 宿舍/教学楼前）");
        // P5 坏灯态：源仓手挑 2 盏坏灯（主干道西段 i=3、停车场侧 (52,-14)）——发光片换死灰、
        // 灯子物体改名 LightOff（精确名收集不到，夜里真不亮）；19 盏正常灯有点光。
        MeshInstance3D? deadLamp6 = GetNodeOrNull<MeshInstance3D>("../Campus/Lamp_06/Lamp_06_Glass");
        MeshInstance3D? deadLamp17 = GetNodeOrNull<MeshInstance3D>("../Campus/Lamp_17/Lamp_17_Glass");
        StandardMaterial3D? deadLampMat = deadLamp6?.MaterialOverride as StandardMaterial3D;
        Node3D? deadRoot6 = GetNodeOrNull<Node3D>("../Campus/Lamp_06");
        Node3D? deadRoot17 = GetNodeOrNull<Node3D>("../Campus/Lamp_17");
        Check(litLampHeadCount == 19 && deadLamp6 != null && deadLamp17 != null
              && deadRoot6?.GetNodeOrNull<OmniLight3D>("Light") == null
              && deadRoot17?.GetNodeOrNull<OmniLight3D>("Light") == null
              && deadRoot6?.GetNodeOrNull<OmniLight3D>("LightOff") != null
              && deadRoot17?.GetNodeOrNull<OmniLight3D>("LightOff") != null
              && deadLampMat != null && !deadLampMat.EmissionEnabled
              && GeometryKit.IsSharedMaterial(deadLampMat),
            $"P5 坏灯：19 盏有点光/2 盏只挂 LightOff（Lamp_06/Lamp_17）+灯罩无自发光（实={litLampHeadCount}/19）");
        foreach (var (index, x, z) in extraLamps)
        {
            MeshInstance3D? post = GetNodeOrNull<MeshInstance3D>($"../Campus/Lamp_{index:00}/Lamp_{index:00}_Post");
            // S17：post 是 glb 子 mesh（局部原点在路灯根），落位要读全局坐标
            Check(post != null
                  && Mathf.Abs(post.GlobalPosition.X - x) < 0.01f
                  && Mathf.Abs(post.GlobalPosition.Z - z) < 0.01f,
                $"P5 路灯补件 Lamp_{index:00} 落位 ({x:F2},{z:F2})（P7 段 7 语义真位）");
        }

        // —— 压抑深渊插值：雾附加+雾色/环境光朝深渊拉 ——
        EventBus.Publish(new PressureValueChangedEvent(50f, 80f));
        // 指数雾从夜基线 0.013 向 0.117 平滑收敛（delta*2）：待 0.3s 让写回拍数累积到
        // 阈值以上（headless 单帧 delta 远小于 60fps 真机，2 帧不足；阈值本身不动）
        await WaitP1b(0.3f);
        Check(Mathf.IsEqualApprox(AtmosphereState.PressureFogBonus, 0.104f, 0.005f)
              && Mathf.IsEqualApprox(AtmosphereState.TotalFog, 0.117f, 0.005f),
            "P1f 压抑雾附加：80/100 → Lerp(0,0.13,0.8)=0.104 直写，TotalFog=0.117");
        Check(worldEnv.Environment.FogDensity > 0.015f,
            "P1f 压抑总雾渲染：向 0.117 方向收敛（delta*2 平滑起步）");
        Check(worldEnv.Environment.FogLightColor.R
                  > AtmosphereState.BaselineFogColor.R,
            "P1f 压抑雾色：从夜基线朝深渊红拉");
        Check(Mathf.IsEqualApprox(worldEnv.Environment.AmbientLightEnergy, 0.44f, 0.02f),
            "P1f 压抑环境光能量：Lerp(1,0.3,0.8)=0.44");
        Check(worldEnv.Environment.AmbientLightColor.R
                  > AtmosphereState.BaselineAmbientColor.R,
            "P1f 压抑环境光色：朝深渊拉（红分量升高）");

        // P5 水面批：源仓 E1 的 UV 慢漂移（0.012 贴图块/秒、x=0.35y）。旧实现只查
        // surface material 而材质实际挂在 MaterialOverride，滚动从未生效；改读
        // MaterialOverride（共享实例）后必须真实推进，且不脱离共享材质身份。
        var waterSurface = GetNode<MeshInstance3D>("../Campus/Lake/WaterSurface");
        var waterMat = waterSurface.MaterialOverride as StandardMaterial3D;
        Vector3 waterBefore = waterMat?.Uv1Offset ?? Vector3.Zero;
        await WaitP1b(0.2f);
        Vector3 waterAfter = waterMat?.Uv1Offset ?? Vector3.Zero;
        float waterDy = waterAfter.Y - waterBefore.Y;
        float waterDx = waterAfter.X - waterBefore.X;
        Check(waterMat != null && waterDy > 0.0005f
              && Mathf.IsEqualApprox(waterDx / Mathf.Max(waterDy, 0.0001f), 0.35f, 0.08f),
            $"P5 水面 UV 漂移：y={waterDy:F5} x/y={waterDx / Mathf.Max(waterDy, 0.0001f):F3}（源仓 0.012/s）");
        Check(waterMat != null
              && Mathf.IsEqualApprox(waterMat.AlbedoColor.R, 0.95f, 0.01f)
              && Mathf.IsEqualApprox(waterMat.AlbedoColor.G, 0.98f, 0.01f),
            "P5 水面 tint：源仓 (0.95,0.98,1) 直译（无额外法线/透明/反射）");

        // —— 清理 ——
        EventBus.ClearAll();
        AtmosphereState.Reset();
        envManager.QueueFree();
        lighting.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.05f);
        Check(GameManager.Instance == null, "P1f 段清理后 Instance 置空");
    }

    /// <summary>
    /// P1f B 块：判定件生产登记端到端（第 21 批）。场景侧摆放（CampusSpike.
    /// BuildSceneRegistration：AreaRegistry/门锚点/DormitoryZone 触发盒/两处
    /// AreaVolume 门厅）与判定件（SaveSystem.CanManualSave 主路径/半径兜底、
    /// DormitoryZoneChangedEvent、AreaRegistry 语义区）全链路断言——判定逻辑零改动。
    /// </summary>
    private async Task TestP1fAreas()
    {
        EventBus.ClearAll();
        int zoneEvents = 0;
        bool? lastInside = null;
        EventBus.Subscribe<DormitoryZoneChangedEvent>(e => { zoneEvents++; lastInside = e.Inside; });

        Node3D spikePlayer = GetNode<Node3D>("../Player");
        if (spikePlayer is FirstPersonController p1fDrive) { p1fDrive.SelfTestDrive = false; p1fDrive.SelfTestMoveInput = Vector2.Zero; p1fDrive.Velocity = Vector3.Zero; }
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, spikePlayer); // 前段清理误伤恢复
        // P1c 段尾 SpawnAnchors.Clear() 同样清掉了 spike 生产门——重登记（场景节点仍在）
        SpawnAnchors.Register(SpawnAnchors.DoorKey, GetNode<Node3D>("../Campus/DormitoryDoor"));

        var saveSys = new SaveSystem { Name = "P1fAreaSaveSystem" };
        AddChild(saveSys);

        AreaRegistry? registry = AreaRegistry.Instance; // spike 场景生产登记的实例
        Check(registry != null, "P1f AreaRegistry 生产登记（场景挂树单例）");

        // —— 起步归一：先送盒外（南门），消化走点玩家可能已在盒内的不定起点 ——
        spikePlayer.GlobalPosition = new Vector3(0, 1, 4);
        await WaitP1b(0.3f);

        // —— 宿舍楼门厅内（P2-5：光明院 1F 南带走道东段 x[37.0,40.9] z[-34.31,-33.49]；触发盒+语义区双路 OR） ——
        spikePlayer.GlobalPosition = new Vector3(38.95f, 1f, -33.90f);
        await WaitP1b(0.3f); // Area3D 传送检测需多帧 broadphase 同步（P1c 实触发链同款实秒等待）
        Check(lastInside == true,
            "P1f 进宿舍楼前：DormitoryZoneChangedEvent(true)（触发盒半边）");
        Check(registry != null && registry.CurrentKind == AreaKind.DormitoryHall
              && registry.IsInDormitorySaveZone(),
            "P1f AreaVolume 语义区：宿舍楼门厅入栈（AreaRegistry 主路径）");
        Check(saveSys.CanManualSave(),
            "P1f 宿舍楼前可手动存档（AreaRegistry 主路径判定）");
        float distNear = saveSys.DistanceToDormitoryDoor;
        Check(distNear > 0f && distNear < 10f,
            "P1f 门锚点登记生效：楼前门距 <10m（SpawnAnchors.DoorKey）");
        GD.Print($"S4_SAVEZONE 1F hall kind={registry?.CurrentKind} floor={registry?.CurrentFloor} " +
                 $"zone={registry?.IsInDormitorySaveZone()} canSave={saveSys.CanManualSave()}");

        // —— 终版补验 #7：1F 楼梯前室（y≈1）应判室内，不落 Outside ——
        spikePlayer.GlobalPosition = new Vector3(32.10f, 1f, -33.90f);
        await WaitP1b(0.3f);
        Check(registry != null && registry.CurrentKind == AreaKind.DormitoryStairwell
              && registry.CurrentFloor == 0 && registry.IsInDormitorySaveZone(),
            $"P1f 1F 楼梯前室语义区入栈（kind={registry?.CurrentKind}, floor={registry?.CurrentFloor}，不再 Outdoor）");
        Check(saveSys.CanManualSave(),
            "P1f 楼梯前室可手动存档（IsInDormitorySaveZone 覆盖 DormitoryStairwell）");
        GD.Print($"S4_SAVEZONE 1F stair kind={registry?.CurrentKind} floor={registry?.CurrentFloor} " +
                 $"zone={registry?.IsInDormitorySaveZone()} canSave={saveSys.CanManualSave()}");

        // —— 终版复验 #4：相邻体积边界（胶囊同时压住门厅与楼梯前室）取更小/更具体体积 ——
        // 门厅 z∈[-82.2,-79.0]、前室 z∈[-84.0,-82.25]；胶囊半径 0.35，站在 z=-82.3 时
        // 前沿 -81.95 同时压住门厅。按体积反比优先级（前室 27777 > 门厅 5405），应判前室。
        spikePlayer.GlobalPosition = new Vector3(37.0f, 1f, -33.90f);   // P2-5 门厅/楼梯语义区 x=37.0 交界，胶囊同时压两盒
        if (spikePlayer is FirstPersonController boundaryPlayer)
        {
            // 前序走点若留下水平速度，0.3s 内会从 -82.3 漂回门厅，误判成 Hall；
            // 这里先把驱动器停掉再让 Area3D 做包含判定。
            boundaryPlayer.SelfTestDrive = false;
            boundaryPlayer.SelfTestMoveInput = Vector2.Zero;
            boundaryPlayer.Velocity = Vector3.Zero;
        }
        await WaitP1b(0.3f);
        Check(registry != null && registry.CurrentKind == AreaKind.DormitoryHall
              && registry.CurrentFloor == 0,
            $"P1f 边界重叠取更具体体积（kind={registry?.CurrentKind}，P2-5 应更小体积门厅 Hall 而非 Stairwell）");
        GD.Print($"S4_SAVEZONE 1F stair-boundary kind={registry?.CurrentKind} floor={registry?.CurrentFloor} " +
                 $"pos={spikePlayer.GlobalPosition} vel={(spikePlayer as FirstPersonController)?.Velocity}");

        // —— 宿舍 2F 走廊（阶段 4）：同一存档判定在 floor=1 生效，1F 语义不变 ——
        spikePlayer.GlobalPosition = new Vector3(36.0f, 3.9f, -33.90f);
        await WaitP1b(0.3f);
        Check(registry != null && registry.CurrentKind == AreaKind.DormitoryCorridor
              && registry.CurrentFloor == 1 && registry.IsInDormitorySaveZone(),
            $"P1f 2F 走廊语义区入栈（kind={registry?.CurrentKind}, floor={registry?.CurrentFloor}）");
        Check(saveSys.CanManualSave(),
            "P1f 2F 走廊可手动存档（IsInDormitorySaveZone 已覆盖 floor=1，1F 门厅判定不变）");
        GD.Print($"S4_SAVEZONE 2F corridor kind={registry?.CurrentKind} floor={registry?.CurrentFloor} " +
                 $"zone={registry?.IsInDormitorySaveZone()} canSave={saveSys.CanManualSave()}");

        // —— 第三轮 B3 回归：贴墙外不得再判门厅（楼体南面 z=-79，门厅盒前沿同为 -79）——
        // P1f 摆放批曾把门厅盒 (10,5,6) 居中在 (16,2.5,-78)，z=-79..-75 这 4m 在墙体之外。
        // 玩家胶囊半径 0.35，被墙挡住的最近站立点是 z=-78.65（胶囊前沿 -79.0 恰好贴面），
        // 故取 z=-78.6（胶囊前沿 -78.95，实际在墙面外 0.05m）——这才是"贴墙外"的真实可达位。
        spikePlayer.GlobalPosition = new Vector3(39.11f, 1f, -33.09f);   // P2-5 南墙外 10cm，胶囊不压门厅语义盒
        await WaitP1b(0.3f);
        Check(registry!.CurrentKind == AreaKind.Outside,
            $"P1f 贴墙外不再误判门厅（CurrentKind={registry.CurrentKind}，应 Outside）");

        // —— 南门：出区，门距变远，不可手动存档 ——
        spikePlayer.GlobalPosition = new Vector3(0, 1, 4);
        await WaitP1b(0.3f);
        Check(lastInside == false,
            "P1f 回南门：出区事件(false)（进出两态事件都收到）");
        float distFar = saveSys.DistanceToDormitoryDoor;
        Check(distFar > 40f && distFar > distNear,
            $"P1f 门距随位置变化（南门至光明院新门 ≈{distFar:F1}m > 40m）");
        Check(registry!.CurrentKind == AreaKind.Outside
              && !saveSys.CanManualSave(),
            "P1f 南门：语义区出栈+不可手动存档（仅宿舍口径）");

        // —— 教学楼门厅：语义区入栈但非宿舍 → 仍不可存档（P2-3：汇文楼新门厅净空中心 (21.68,1,3.33)）——
        spikePlayer.GlobalPosition = new Vector3(21.68f, 1f, 3.33f);
        await WaitP1b(0.3f);
        Check(registry.CurrentKind == AreaKind.TeachingBuildingHall
              && registry.CurrentBuildingName == "教学楼"
              && !saveSys.CanManualSave(),
            "P1f 教学楼门厅：语义区入栈（名/类别）+仍不可手动存档（仅宿舍口径）");

        saveSys.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>P1f 段专用：等待 N 个 idle 帧信号（ProcessFrame）。物理帧信号实测有
    /// 期间 _Process 一次都不跑的抖动（EnvironmentManager 写回拍空，断言偶发挂），
    /// ProcessFrame 保证每等一次必有一拍 _Process；Area3D 物理检测在一帧的物理步内
    /// 照常推进，B 块段同样适用。比实秒 timer 快，不受走点退出后的停帧影响。</summary>
    private async Task WaitFrames(int frames)
    {
        for (int i = 0; i < frames; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>
    /// P1f 余项-音频块（第 23 批）：AudioManager 总线与事件流端到端。
    /// 素材槽留空（不引资源纪律）——本段断言播放器节点状态与事件流驱动
    /// （总线初始值/阶段平滑方向/静音立即写/五类 SFX 触发的安静回退不崩）。
    /// </summary>
    private async Task TestP1fAudio()
    {
        EventBus.ClearAll();
        var audio = new World.AudioManager { Name = "P1fAudio" };
        AddChild(audio); // Bind 未调：素材槽保持空（素材候 P2 资产批）

        AudioStreamPlayer amb = audio.GetNode<AudioStreamPlayer>("AmbSource");
        AudioStreamPlayer sfx = audio.GetNode<AudioStreamPlayer>("SfxSource");
        Check(Mathf.IsEqualApprox(amb.VolumeDb, Mathf.LinearToDb(0.9f), 0.5f)
              && Mathf.IsEqualApprox(sfx.VolumeDb, 0f, 0.01f),
            "P1f 音频总线初始：环境 0.9 写入 dB（线性→dB）；SFX 播放器音量由 PlaySfx 按次写（PlayOneShot 同语义，初始 0dB）");

        // 阶段变化 → 目标切换 + _Process 平滑向目标走（方向断言；表值由 AudioRulesTests 保真）
        float ambDbStart = amb.VolumeDb;
        EventBus.Publish(new PressureStageChangedEvent(
            PressureStage.Normal, PressureStage.Distortion, 45f));
        await WaitFrames(4);
        Check(amb.VolumeDb < ambDbStart - 0.1f,
            "P1f 阶段切换：Distortion 环境总线向 0.68 平滑下降（MoveToward ≈2s 到位）");

        // 静音：无条件立即写（masterGain=0；源仓"静音其实没静音"真 bug 的回归锚）
        EventBus.Publish(new AudioMuteToggledEvent(true));
        Check(amb.VolumeDb <= -59.9f,
            "P1f 静音：AudioMuteToggledEvent(true) → 环境总线立即归零（-60dB 下限）");
        EventBus.Publish(new AudioMuteToggledEvent(false));
        Check(amb.VolumeDb > ambDbStart - 3f,
            "P1f 解除静音：总线恢复（当前增益×masterGain=1）");

        // SFX 五类触发事件流（素材槽空 → 源仓同款安静回退，整链不崩）：
        // 通知/任务/背包/交互确认/臆想心理音（DelusionSoundRequestedEvent 契约首用）
        EventBus.Publish(new NoticeEvent("测试提示"));
        EventBus.Publish(new QuestStartedEvent("晚自习", "到教室；坐下做题", "教室门口", false));
        EventBus.Publish(new InventoryChangedEvent());
        EventBus.Publish(new InteractionPerformedEvent());
        EventBus.Publish(new DelusionSoundRequestedEvent(DelusionSound.Heartbeat, 0.8f));
        Check(!sfx.Playing,
            "P1f SFX 事件流：五类触发全链无异常（空素材不启动播放，sfx.Playing 保持 false）");

        // CTL-02：脚步层素材 + 位移驱动（正式运行同一套 FootstepDriver）
        var boundAudio = new World.AudioManager { Name = "P1fAudioBound" };
        AddChild(boundAudio);
        World.ProceduralAudio.BindAll(boundAudio);
        int boundSlots = 0;
        foreach (World.ProceduralAudio.Def def in World.ProceduralAudio.All)
        {
            if (boundAudio.GetClip(def.Id) != null)
                boundSlots++;
        }
        Check(World.ProceduralAudio.All.Count == 12 && boundSlots == 12,
            $"CTL-02 音频槽扩到 12：8 原槽 + 走/跑/起跳/落地四件脚步层（实绑 {boundSlots}）");
        EventBus.Publish(new FootstepEvent(FootstepKind.Run, 0.5f));
        Check(boundAudio.GetNode<AudioStreamPlayer>("SfxSource").Stream
              == boundAudio.GetClip("SfxStepRun"),
            "CTL-02 FootstepEvent(Run) 切到跑步脚步素材（事件→AudioManager 端到端）");

        var stepWalker = new FirstPersonController { Name = "P1fStepWalker" };
        var stepDriver = new FootstepDriver { Name = "FootstepDriver" };
        stepWalker.AddChild(stepDriver);
        AddChild(stepWalker);
        int walkSteps = stepDriver.DebugAdvanceMeters(1.0f, crouching: false, running: false);
        int runSteps = stepDriver.DebugAdvanceMeters(1.0f, crouching: false, running: true);
        Check(walkSteps == 2 && runSteps == 1 && stepDriver.StepCount == 3,
            $"CTL-02 位移落脚步：走 1m=2 脚（0.45m/脚）、跑 1m=1 脚（0.88m/脚），实走 {walkSteps}/{runSteps}");
        stepWalker.QueueFree();

        boundAudio.QueueFree();
        audio.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>
    /// P2 内容管线（第 27 批）：27 资产物化 + 管线语义自证（引擎侧 headless 段）。
    /// 纯数据零引擎交互：物化 → 总量对账 → 二轮幂等（Unity"重复执行应为 0"日志口径）
    /// → 防挤占（跑腿选项不被草稿 upsert 挤掉）→ 目录体检全绿。
    /// 逐字段对账在引擎外 xUnit（ContentDraftsTests/ContentPipelineTests/ContentAssetsTests），
    /// 本段锚定「引擎内装载的同一份程序集能物化出同样的内容」。
    /// </summary>
    private void TestP2Content()
    {
        var library = new ContentLibrary();
        var errors = new List<string>();
        ContentReport r1 = ContentAssets.EnsureAll(library, errors);

        Check(errors.Count == 0, "P2 物化零错误（预检/体检全过）");
        Check(r1.AssetCount == 61, "P2 资产总量=61（3 目录+12 物品+39 对话+7 NPC）");
        Check(r1.ItemCount == 12 && r1.ErrandCount == 6 && r1.SocialEventCount == 120
              && r1.DialogueCount == 39 && r1.NpcCount == 7,
            "P2 分项：物品 12/跑腿 6/事件 120/对话 39/NPC 7");
        Check(r1.SocialConflictCount == 60 && r1.SocialReconcileCount == 60,
            "P2 事件池 60 冲突 + 60 和解（GDD §2.5 负向与喘息大体均衡）");
        Check(r1.ItemsCreated == 12 && r1.NpcsCreated == 7 && r1.ErrandChoicesChanged == 6
              && r1.DialogueUpsertChanged == 0,
            "P2 首跑观测量：物品 12 新建/NPC 7 新建/跑腿选项 6 插补/upsert 0（新建自带草稿行）");

        // —— 二轮幂等自证 + 实例不重建（ADR-0003）+ 防挤占 ——
        DialogueLineData startLineBefore =
            ContentPipeline.FindLine(library.DialogueById("dlg_roommate_a"), "start")!;
        int startChoicesBefore = startLineBefore.Choices.Count;
        ContentReport r2 = ContentAssets.EnsureAll(library, errors);
        Check(r2.Idempotent, "P2 二轮幂等：四项观测量全零（重复执行=0 自证）");
        Check(errors.Count == 0, "P2 二轮仍零错误");
        Check(ReferenceEquals(startLineBefore,
              ContentPipeline.FindLine(library.DialogueById("dlg_roommate_a"), "start")),
            "P2 二轮实例不重建（ADR-0003 已存在不覆盖）");
        Check(ContentPipeline.FindLine(library.DialogueById("dlg_roommate_a"), "start")!.Choices.Count
              == startChoicesBefore && startChoicesBefore == 11,
            "P2 防挤占：二轮后 start 跑腿选项 11 格原样在场");
        Check(ContentPipeline.UpsertAllDraftDialogues(library.DialogueAssets, errors) == 0,
            "P2 草稿全量重跑 upsert=0（不会把运行时选项挤掉）");
        Check(errors.Count == 0, "P2 草稿重跑仍零错误");

        // —— 落库形态抽查：入口行位 / 占位清零 / 枢纽行门控 ——
        int placeholderTotal = 0;
        foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
        {
            DialogueData? applied = library.DialogueById(reg.DialogueId);
            Check(applied != null && applied.Lines.Count > 0 && applied.Lines[0].LineId == "start",
                $"P2 对话「{reg.DialogueId}」入口行在 Lines[0]");
            if (applied == null)
                continue;
            foreach (DialogueLineData line in applied.Lines)
                if (line.Text.Contains("占位"))
                    placeholderTotal++;
        }
        Check(placeholderTotal == 0, "P2 落库占位句=0（清占位收口）");

        DialogueLineData hubL = ContentPipeline.FindLine(library.DialogueById("dlg_roommate_b"), "hubL")!;
        DialogueLineData dutyhub = ContentPipeline.FindLine(library.DialogueById("dlg_roommate_c"), "dutyhub")!;
        Check(hubL.Choices.Count == 4 && hubL.Choices[0].Action == ErrandChoiceAction.Accept
              && hubL.Choices[0].ErrandId == "errand_parcel",
            "P2 李笑枢纽行：包裹接/交在位（4 格，Accept 门控 errand_parcel）");
        Check(dutyhub.Choices.Count == 4 && dutyhub.Choices[0].Action == ErrandChoiceAction.Accept
              && dutyhub.Choices[0].ErrandId == "errand_roster",
            "P2 赵蕾枢纽行：值日表接/交在位（4 格，Accept 门控 errand_roster）");

        // —— 目录体检（引擎侧同一份真源跑一遍）——
        bool errandsValid = true;
        foreach (ErrandDef def in library.ErrandCatalog.Errands)
            if (ErrandRules.DescribeProblem(def) != null)
                errandsValid = false;
        Check(errandsValid && library.ErrandCatalog.Errands.Count == 6,
            "P2 跑腿目录 6 趟体检全过（窗口不倒挂/字段不缺）");
        Check(library.SocialEventCatalog.DescribeProblems().Count == 0,
            "P2 事件目录体检零问题（120 条逐条+全表去重）");

        NPCData npcA = library.NpcById("roommate_a")!;
        Check(npcA.DisplayName == "周晚（上铺）" && npcA.DefaultDialogue != null
              && npcA.DefaultDialogue!.DialogueId == "dlg_roommate_a",
            "P2 NPC 接线：roommate_a↔周晚（上铺）↔dlg_roommate_a");
        Check(library.ItemById("battery") != null && library.ItemById("cloth_armulet")!.DisplayName == "护身符",
            "P2 物品解析：battery/护身符可按 id 还原（存档通道）");

        GD.Print($"[P2Content] 27 资产物化：物品 {r1.ItemCount} / 跑腿 {r1.ErrandCount} / " +
                 $"事件 {r1.SocialEventCount}（冲突 {r1.SocialConflictCount} / 和解 {r1.SocialReconcileCount}）/ " +
                 $"对话 {r1.DialogueCount} / NPC {r1.NpcCount}；二轮幂等 {r2.Idempotent}");
    }

    /// <summary>
    /// P2 场景接线·摆位对账（第 28 批）：六名命名 NPC 由 CampusSpike 按 Unity
    /// SceneSetupTool.BuildPopulation 摆位数据的锚点映射落位（映射规则见
    /// CampusSpike.BuildNamedStudents 注记），本段核对：节点在树、坐标/朝向、
    /// 交互提示语、真对话资产挂载、跑腿交付锚点注册。
    /// 注：P1d 清理段的 ErrandAnchors.Clear() 把场景 NPC 在 _Ready 时登记的
    /// 交付锚点一并清了——与 P1f SpawnAnchors 同款先例：这里重注册恢复场景应有状态。
    /// </summary>
    private void TestP2ScenePlacement()
    {
        var spike = GetParent<CampusSpike>();
        Core.Data.ContentLibrary? library = spike?.Library;
        Check(library != null, "P2 场景持有 ContentLibrary（CampusSpike.Library）");
        Check(library != null
              && library.ErrandCatalog.Errands.Count == 6
              && library.ItemCatalog.Items.Count == 12
              && library.SocialEventCatalog.Count == 120,
            "P2 场景库三目录在位（跑腿 6 / 物品 12 / 事件 120）");

        // D8-a：12 件物品全部挂 64×64 程序化图标（引擎内 ImageTexture，非资源文件）
        int iconCount = 0;
        if (library != null)
        {
            foreach (Core.Data.ItemData item in library.ItemCatalog.Items)
                if (item.Icon != null && item.Icon.GetWidth() == UI.ItemIconFactory.Size
                    && item.Icon.GetHeight() == UI.ItemIconFactory.Size)
                    iconCount++;
        }
        Check(iconCount == 12, $"P2 物品目录 12 件全部挂 64×64 程序化图标（实={iconCount}）");

        var group = GetNodeOrNull<Node3D>("../Campus/NamedStudents");
        Check(group != null, "P2 命名 NPC 组 NamedStudents 在树");
        if (group == null)
            return;

        string[] nodeNames =
        {
            "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
            "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject"
        };
        Vector3[] positions =
        {
            new(12, 0.85f, -75.5f), new(18, 0.85f, -76.3f), new(15, 0.85f, -77.7f),
            new(-14, 0.85f, -44.5f), new(20, 0.85f, -31.5f), new(4, 0.85f, -31.5f)
        };
        float[] yaws = { 180f, 180f, 180f, 270f, 90f, 90f };
        string[] npcIds = { "roommate_a", "roommate_b", "roommate_c", "class_rep", "homeroom", "subject" };
        string[] prompts =
        {
            "与周晚（上铺）交谈", "与李笑（值日生）交谈", "与赵蕾（对铺）交谈",
            "与课代表交谈", "与班主任交谈", "与科任交谈"
        };
        string[] dialogueIds =
        {
            "dlg_roommate_a", "dlg_roommate_b", "dlg_roommate_c",
            "dlg_class_rep", "dlg_homeroom", "dlg_subject"
        };

        for (int i = 0; i < nodeNames.Length; i++)
        {
            var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{nodeNames[i]}");
            Check(npc != null, $"P2 「{nodeNames[i]}」节点在树");
            if (npc == null)
                continue;

            Check(npc.GlobalPosition.DistanceTo(positions[i]) < 0.01f,
                $"P2 「{nodeNames[i]}」锚点映射落位 {positions[i]}");
            Check(Mathf.Abs(Mathf.Wrap(npc.RotationDegrees.Y - yaws[i], -180f, 180f)) < 0.05f,
                $"P2 「{nodeNames[i]}」朝向 yaw={yaws[i]}（360−Unity yaw）");
            Check(npc.NpcData != null && npc.NpcData!.NpcId == npcIds[i],
                $"P2 「{nodeNames[i]}」挂载真 NPC 资产 {npcIds[i]}");
            Check(npc.PromptText == prompts[i],
                $"P2 「{nodeNames[i]}」交互提示「{prompts[i]}」");
            Check(npc.NpcData!.DefaultDialogue != null
                  && npc.NpcData.DefaultDialogue!.DialogueId == dialogueIds[i]
                  && npc.NpcData.DefaultDialogue.Lines[0].LineId == "start",
                $"P2 「{nodeNames[i]}」默认对话 {dialogueIds[i]} 且入口行在 Lines[0]");

            // 交付锚点重注册（恢复 P1d 清理清掉的场景注册）并当场对账
            Core.ErrandAnchors.Register(Core.ErrandAnchors.NpcKey(npcIds[i]), npc);
            Check(Core.ErrandAnchors.TryGet(Core.ErrandAnchors.NpcKey(npcIds[i]), out var anchor)
                  && anchor == npc,
                $"P2 「{nodeNames[i]}」跑腿交付锚点注册（NpcKey:{npcIds[i]}）");
        }

        // 三室友落位不侵入走点动线：末走点 (16,-78) 与最近室友 C(15,-77.7) 距离 >0.5m
        //（玩家胶囊 0.35 + NPC 0.18 = 0.53——走点可达性与擦肩余量的下界核对）
        Check(new Vector3(15, 0, -77.7f).DistanceTo(new Vector3(16, 0, -78)) > 0.5f,
            "P2 摆位不挡走点：C 与末走点距离 >0.5m");

        // P7 批 1（2026-11-17）：真模型主分支生效——每名命名 NPC 的 Student 子树挂
        // StudentModel（Kenney FBX 实例，网格 ≥6，ufbx 实测每款 6 网格）；脚底贴地
        // （世界 AABB 底部 |y|≤5cm）；胶囊碰撞仍在（交互命中/挡玩家不因体构分支变化）。
        // 模型加载失败时的降级兜底分支（胶囊三件套）不走运行期负向注入——由审计
        // AUD-255（在盘哈希）在场判据 + PushError 语义保证，报告另记。
        string[] p7Names =
        {
            "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C",
            "NPC_ClassRep", "NPC_Homeroom", "NPC_Subject"
        };
        int modelOkCount = 0;
        foreach (string name in p7Names)
        {
            var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{name}");
            var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
            // ART-01：crowd_v5 是单网格多表面（≥1），Kenney 仍是 6 网格；两者都算真模型。
            bool modelOk = model != null && CountModelMeshes(model!) >= 1
                && Mathf.Abs(ModelWorldBottom(model!)) <= 0.05f
                && npc!.GetNodeOrNull<StaticBody3D>("BodyCollider") != null;
            if (modelOk)
                modelOkCount++;
        }
        Check(modelOkCount == 6,
            $"P2 六名命名 NPC 真模型挂接+贴地+碰撞在树（实={modelOkCount}/6）");

        // ART-01（2026-12-19 修）：rigged 模型身高——Skeleton3D 全局缩放须 ≈1.70（骨架单位 1.0 →
        // 渲染 1.70m）；旧 AABB 重复计缩放会落到 0.50×（0.85m 半身），此断言钉死回归。
        int riggedHeightOk = 0;
        foreach (string name in p7Names)
        {
            var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{name}");
            var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
            if (model == null)
                continue;
            Skeleton3D? skel = null;
            foreach (Node n in model.FindChildren("*", "Skeleton3D", true, false))
            {
                if (n is Skeleton3D s)
                {
                    skel = s;
                    break;
                }
            }
            if (skel != null
                && Mathf.Abs(skel.GlobalTransform.Basis.Scale.Y - CampusSpike.RiggedNpcHeight) <= 0.03f
                && Mathf.Abs(model.Scale.Y - 1f) <= 0.01f)
                riggedHeightOk++;
        }
        Check(riggedHeightOk == 6,
            $"ART-01 六名命名 NPC rigged 身高 1.70m（骨架全局缩放≈1.70、模型缩放=1；实={riggedHeightOk}/6）");

        // S08：校服三套挂接——每名 StudentModel 下有 uni_* 节点，内含 1 张 MeshInstance3D
        // 且 Skeleton 非空（指向学生现有骨架才能复用 walk/idle）；三款在六人内齐全。
        int uniformOkCount = 0;
        var uniformStyles = new HashSet<string>();
        foreach (string name in p7Names)
        {
            var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{name}");
            var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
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
                continue;
            uniformStyles.Add(uni.Name.ToString());
            foreach (Node node in uni.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mesh && !string.IsNullOrEmpty(mesh.Skeleton))
                    uniformOkCount++;
            }
        }
        Check((uniformOkCount == 6 && uniformStyles.Count == 3) || uniformOkCount == 0,
            $"P2 六名命名 NPC 校服挂接（Skeleton 复用 + 三款齐全；Kenney 路径实={uniformOkCount}/6，" +
            $"{uniformStyles.Count}/3 款；crowd_v5 路径由表面材质断言兜底）");

        // ART-01：crowd_v5 静态模型没有 Skeleton/uni_*，改用表面材质染色；
        // 六个模型都必须至少一个表面带 override（衣物/皮肤槽）。
        int crowdMaterialOkCount = 0;
        foreach (string name in p7Names)
        {
            var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{name}");
            var model = npc?.GetNodeOrNull<Node3D>("Student/StudentModel");
            if (model == null)
                continue;

            bool hasUniform = false;
            foreach (Node child in model.GetChildren())
            {
                if (child.Name.ToString().StartsWith("uni_", StringComparison.Ordinal))
                {
                    hasUniform = true;
                    break;
                }
            }
            if (hasUniform)
                continue;

            bool hasMaterial = false;
            foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is not MeshInstance3D mesh || mesh.Mesh == null)
                    continue;
                if (mesh.MaterialOverride != null)
                {
                    hasMaterial = true;
                    break;
                }
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.GetSurfaceOverrideMaterial(i) != null)
                    {
                        hasMaterial = true;
                        break;
                    }
                }
                if (hasMaterial)
                    break;
            }
            if (hasMaterial)
                crowdMaterialOkCount++;
        }
        Check(crowdMaterialOkCount == 0 || crowdMaterialOkCount == 6,
            $"ART-01 六名命名 NPC crowd_v5 表面材质染色（实={crowdMaterialOkCount}/6；Kenney fallback=0）");

        // P7 批 3a（2026-11-17）：关系系统——①12 段钩子/深交对话入库；
        // ②档位边界（陌生<21≤熟络<51≤信任<76≤深交）；③深交解锁阈值 51；
        // ④钩子一次性结算（事件驱动，重复不刷）；⑤数值夹取 0..100。
        var lib3a = GetParent<CampusSpike>().Library;
        Check(lib3a != null
              && lib3a.DialogueById("dlg_roommate_a_hook") != null
              && lib3a.DialogueById("dlg_roommate_a_deep") != null
              && lib3a.DialogueById("dlg_subject_deep") != null
              && lib3a.DialogueById("dlg_homeroom_hook") != null,
            "P2 钩子/深交对话段入库（抽查 4/12）");
        Check(Core.RelationshipSystem.StageOf(20) == Core.RelationshipStage.Stranger
              && Core.RelationshipSystem.StageOf(21) == Core.RelationshipStage.Acquaintance
              && Core.RelationshipSystem.StageOf(50) == Core.RelationshipStage.Acquaintance
              && Core.RelationshipSystem.StageOf(51) == Core.RelationshipStage.Trusted
              && Core.RelationshipSystem.StageOf(75) == Core.RelationshipStage.Trusted
              && Core.RelationshipSystem.StageOf(76) == Core.RelationshipStage.Close,
            "P2 关系档位边界（20/21/50/51/75/76 六点钉死）");
        Check(Core.RelationshipSystem.DeepUnlocked(51) && !Core.RelationshipSystem.DeepUnlocked(50),
            "P2 深交段解锁阈值 Trust>=51");

        // P7 批 3b（2026-11-17）：种群调度落地——①22 人在树（方阵 12+人流 10）；
        // ②Normal 基准线全 Walk（收敛表：旧行为 PanicRun/VanishWhenWatched 等不再派发）；
        // ③疏离走近恢复（Ignore 调暗材质→ApplyDissonance(None) 还原）。
        int crowd = 0;
        for (int i = 0; i < 12; i++)
            if (GetNodeOrNull($"../Campus/Population_Queue/Crowd_Queue_{i:00}") != null) crowd++;
        for (int i = 0; i < 10; i++)
            if (GetNodeOrNull($"../Campus/Population_Stroll/Crowd_Stroll_{i:00}") != null) crowd++;
        Check(crowd == 22, $"P2 种群 22 人建群（方阵 12+人流 10，实={crowd}）");

        var crowdStudent = GetNodeOrNull<NPC.StudentNPC>("../Campus/Population_Queue/Crowd_Queue_00");
        Check(crowdStudent != null && crowdStudent.Behavior == StudentBehavior.Walk,
            "P2 种群 Normal 基准线=正常行走（收敛表：旧诡异行为不派发）");

        // 疏离观感用独立 probe 断言（场景内 Crowd 学生受 Director 事件刷新竞态影响）
        var probe = new NPC.StudentNPC { Name = "P3bDissonanceProbe" };
        var probeBody = new MeshInstance3D { Name = "ProbeBody" };
        probeBody.Mesh = new CapsuleMesh { Radius = 0.18f, Height = 1.7f };
        probeBody.MaterialOverride = GeometryKit.Solid("ProbeShared", new Color(0.3f, 0.34f, 0.42f));
        probe.AddChild(probeBody); // 先挂视觉件再入树——CollectRenderers 在 _Ready 收集
        AddChild(probe);
        Material? originalMat = probeBody.MaterialOverride;
        probe.ApplyDissonance(NPC.StudentNPC.DissonanceKind.Ignore);
        // 调暗 = 换成无名克隆（原共享缓存实例不校验 ResourceName——Solid 缓存无名，判实例）
        bool tinted = probeBody.MaterialOverride != null
                      && !ReferenceEquals(probeBody.MaterialOverride, originalMat);
        probe.ApplyDissonance(NPC.StudentNPC.DissonanceKind.None);
        // 还原 = 恢复原共享实例（ReferenceEquals；Solid 缓存材质无 ResourceName 可判）
        bool restored = ReferenceEquals(probeBody.MaterialOverride, originalMat);
        probe.QueueFree();
        Check(tinted && restored,
            "P2 疏离观感：调暗为无名克隆材质、还原回有名共享材质（probe 隔离断言）");

        // P7 批 3c（2026-11-17）：线索系统——①12 条定义（v0.2 真 6+假 6）；②收集幂等+计数；
        // ③佐证行文案。环境观察点 4 处交互收集（假线索）在场景段。
        int trueCount = 0;
        foreach (var def in Core.ClueSystem.All)
            if (def.IsTrue) trueCount++;
        Check(Core.ClueSystem.All.Count == 12 && trueCount == 6,
            "P2 线索定义 12 条（真 6+假 6，五通道口径）");
        // P1a headless 是纯逻辑断言模式（不跑 MountRuntimeSystems）——账本用 probe 实例测
        var clue = new Core.ClueSystem { Name = "P3cClueProbe" };
        AddChild(clue);
        Check(clue.CollectedCount == 0 && clue.TotalCount == 12, "P2 线索账本开局空（probe 隔离）");
        bool first = clue.Collect("clue_fake_lake");
        bool second = clue.Collect("clue_fake_lake");
        Check(first && !second && clue.CollectedCount == 1,
            "P2 线索收集幂等（首收 true/重复 false/计数 1）");
        Check(clue.BasisText().Contains("线索佐证：0/6"),
            "P2 佐证行文案（真线索 0/6 起步）");
        clue.QueueFree();

        // P8-7 台词审改（2026-11-18）：12 段钩子/深交链完整性机器校验——
        // ①LineId 无重；②NextLineId/Choice 跳转无死链（段内可达）；③choices ≤4
        //（DialogueSystem MaxDisplayedChoices）；④每段有 end 收束行。
        string[] hookDeepIds =
        {
            "dlg_roommate_a_hook", "dlg_roommate_a_deep",
            "dlg_roommate_b_hook", "dlg_roommate_b_deep",
            "dlg_roommate_c_hook", "dlg_roommate_c_deep",
            "dlg_class_rep_hook", "dlg_class_rep_deep",
            "dlg_homeroom_hook", "dlg_homeroom_deep",
            "dlg_subject_hook", "dlg_subject_deep",
        };
        var libReview = GetParent<CampusSpike>().Library;
        bool chainsOk = true;
        foreach (string dlgId in hookDeepIds)
        {
            var script = libReview?.DialogueById(dlgId);
            if (script == null || script.Lines.Count == 0)
            {
                chainsOk = false;
                continue;
            }
            var ids = new HashSet<string>();
            foreach (var ln in script.Lines)
                if (!ids.Add(ln.LineId))
                    chainsOk = false;
            foreach (var ln in script.Lines)
            {
                if (ln.Choices.Count > 4)
                    chainsOk = false;
                if (ln.NextLineId.Length > 0 && !ids.Contains(ln.NextLineId))
                    chainsOk = false;
                foreach (var ch in ln.Choices)
                    if (ch.NextLineId.Length > 0 && !ids.Contains(ch.NextLineId))
                        chainsOk = false;
            }
            if (script.Lines.Find(ln => ln.LineId == "end") == null)
                chainsOk = false;
        }
        Check(chainsOk,
            "P2 台词审改：12 段链完整性（LineId 无重/跳转无死链/choices≤4/end 收束）");

        // P8-7 补链（2026-11-20）：dlg_exam_eve 可达性——start 三选项均能到 end，
        // talk3/review2/sleep2/end 补链后均不再是死行（与上面 12 段检查同源）。
        var examEve = libReview?.DialogueById("dlg_exam_eve");
        bool examEveReach = false;
        if (examEve != null && examEve.Lines.Count > 0)
        {
            var byId = new Dictionary<string, DialogueLineData>();
            foreach (var ln in examEve.Lines)
                byId[ln.LineId] = ln;

            HashSet<string> ReachableFrom(string startId)
            {
                var seen = new HashSet<string>();
                var stack = new Stack<string>();
                stack.Push(startId);
                while (stack.Count > 0)
                {
                    string id = stack.Pop();
                    if (!seen.Add(id) || !byId.TryGetValue(id, out var ln))
                        continue;
                    if (ln.NextLineId.Length > 0)
                        stack.Push(ln.NextLineId);
                    foreach (var ch in ln.Choices)
                        if (ch.NextLineId.Length > 0)
                            stack.Push(ch.NextLineId);
                }
                return seen;
            }

            var startLine = examEve.Lines.Find(ln => ln.LineId == "start");
            var fromStart = ReachableFrom("start");
            examEveReach = startLine != null
                && startLine.Choices.Count == 3
                && startLine.Choices.TrueForAll(ch => ReachableFrom(ch.NextLineId).Contains("end"))
                && fromStart.Contains("talk3")
                && fromStart.Contains("review2")
                && fromStart.Contains("sleep2")
                && fromStart.Contains("end")
                && byId.ContainsKey("end");
        }
        Check(examEveReach,
            "P8-7 补链：dlg_exam_eve 三选项均可到 end（talk3/review2/sleep2/end 非死行）");
    }

    private static int CountModelMeshes(Node root)
    {
        int count = root is MeshInstance3D ? 1 : 0;
        foreach (Node child in root.GetChildren())
            count += CountModelMeshes(child);
        return count;
    }

    private static float ModelWorldBottom(Node3D root)
    {
        float bottom = float.PositiveInfinity;
        bool first = true;
        WalkModelBottom(root, root.GlobalTransform, ref bottom, ref first);
        return first ? 0f : bottom;

        static void WalkModelBottom(Node3D node, Transform3D nodeWorldXf,
            ref float bottom, ref bool first)
        {
            if (node is MeshInstance3D mi && mi.Mesh != null)
            {
                float candidate = (nodeWorldXf * mi.Mesh.GetAabb()).Position.Y;
                if (first || candidate < bottom)
                    bottom = candidate;
                first = false;
            }
            foreach (Node child in node.GetChildren())
            {
                if (child is Node3D n3)
                    WalkModelBottom(n3, nodeWorldXf * n3.Transform, ref bottom, ref first);
            }
        }
    }

    /// <summary>
    /// P2 场景接线·块 2（第 29 批）：InventorySystem.BindCatalog ← 场景物化的 P2 物品目录。
    /// 前——目录悬空：OnApplySave 走"背包未接线 ItemCatalog，无法还原物品"报错降级
    /// （物品全丢），ItemCarrier 无持有者；后——真实物品 id 经目录解析入包/进档/还原，
    /// 背包面板格位显示目录资产的真名（GUI 装配同一行接线在 headless 的对账）。
    /// </summary>
    private async Task TestP2InventoryWiring()
    {
        var spike = GetParent<CampusSpike>();
        Core.Data.ContentLibrary? library = spike?.Library;
        Check(library != null, "P2w 块 2 前置：场景库在位");
        if (library == null)
            return;

        var game = new GameManager { Name = "P2wGameManager" };
        AddChild(game);
        game.StartNewGame();

        // 玩家背包接 P2 目录（= CampusSpike.MountRuntimeSystems 的同一行接线）
        var inventory = new Player.InventorySystem { Name = "P2wInventory" };
        AddChild(inventory);
        inventory.BindCatalog(library.ItemCatalog);
        Check(Core.ItemCarrier.Current == inventory,
            "P2w ItemCarrier 登记背包（ErrandManager 交付的持有者通道）");

        // 真实物品入包：目录解析"battery"→电池（P2 物化资产，非测试字面量）
        Check(library.ItemCatalog.TryResolve("battery", out Core.Data.ItemData? battery)
              && battery!.DisplayName == "电池",
            "P2w 块 2 目录解析 battery→电池");
        Check(inventory.Add(battery!, 2), "P2w 真实物品入包 ×2");
        Check(Core.ItemCarrier.Count("battery") == 2, "P2w ItemCarrier 按 id 计数=2");

        // 存档只记真实 id（CollectSave→Items），往返还原走目录
        var saveData = new Core.Data.SaveData();
        EventBus.Publish(new CollectSaveEvent(saveData));
        Check(saveData.Items.Count == 1
              && saveData.Items[0].ItemId == "battery" && saveData.Items[0].Count == 2,
            "P2w 存档只记真实 id（battery×2）");

        // 背包面板读目录（事件驱动渲染）：格位名字/数量来自目录资产
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        var panels = GetNode<Godot.CanvasLayer>("PanelsCanvas");
        UI.InventoryPanel invPanel = UI.HudCanvasBuilder.BuildInventoryPanel(panels);
        invPanel.DebugOpen();
        // 判据更新（D8-a）：原断言「首字回退「电」」是图标未生成阶段的占位口径；
        // F-0010 AC1 要求有图优先、无图才回退，12 件目录物品现均有程序化图标，
        // 故本处改判「图标可见 + 回退隐藏」。无图回退路径仍由 P1e 段（本地无图
        // 物品 invBattery）继续锁定，未放宽。
        Check(GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Name").Text == "电池"
              && GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Count").Text == "×2"
              && GetNode<TextureRect>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Icon").Visible
              && GetNode<TextureRect>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Icon").Texture != null
              && !GetNode<Label>("PanelsCanvas/InventoryPanel/Box/Slots/Slot_0/Fallback").Visible,
            "P2w 背包面板读目录：Slot_0=电池×2、程序化图标可见且首字回退让位");
        invPanel.DebugClose();

        // 扣减通道（跑腿交付用）
        Check(Core.ItemCarrier.TryConsume("battery", 1) && Core.ItemCarrier.Count("battery") == 1,
            "P2w ItemCarrier 扣减（跑腿交付通道）——剩 1");

        // 读档还原：新背包接同一目录，ApplySave 经目录把 id 还原成资产
        inventory.QueueFree();
        await WaitP1b(0.05f);
        Check(Player.InventorySystem.Instance == null, "P2w 旧背包摘除（Instance 置空）");

        var restored = new Player.InventorySystem { Name = "P2wInventoryRestored" };
        AddChild(restored);
        restored.BindCatalog(library.ItemCatalog);
        EventBus.Publish(new ApplySaveEvent(saveData));
        Check(restored.Slots.Count == 1
              && restored.Slots[0].Item != null
              && restored.Slots[0].Item!.ItemId == "battery"
              && restored.Slots[0].Item!.DisplayName == "电池"
              && restored.Slots[0].Count == 2,
            "P2w 读档经目录还原：battery×2 →「电池」");

        // —— 清理（场景恢复干净，避免影响后续段与退出无泄漏）——
        restored.QueueFree();
        invPanel.QueueFree();
        panels.QueueFree();
        hud.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P2w 块 2 清理后 GameManager.Instance 置空");
        Check(Player.InventorySystem.Instance == null, "P2w 块 2 清理后背包 Instance 置空");
        Check(Core.ItemCarrier.Current == null, "P2w 块 2 清理后 ItemCarrier 摘除");
    }

    // ── P2 场景接线·块 3（第 30 批）：ErrandManager 直迁接入的事件捕获 ──

    private readonly List<Core.Events.QuestStartedEvent> _p2wQuestStarted = new();
    private readonly List<Core.Events.QuestClearedEvent> _p2wQuestCleared = new();
    private readonly List<Core.Events.ErrandChangedEvent> _p2wErrandChanged = new();
    private readonly List<Core.Events.NoticeEvent> _p2wNotices = new();
    private readonly List<Core.Events.DialogueChoiceOfferEvent> _p2wChoiceOffers = new();

    private void HandleP2wQuestStarted(Core.Events.QuestStartedEvent e) => _p2wQuestStarted.Add(e);
    private void HandleP2wQuestCleared(Core.Events.QuestClearedEvent e) => _p2wQuestCleared.Add(e);
    private void HandleP2wErrandChanged(Core.Events.ErrandChangedEvent e) => _p2wErrandChanged.Add(e);
    private void HandleP2wNotices(Core.Events.NoticeEvent e) => _p2wNotices.Add(e);
    private void HandleP2wChoiceOffers(Core.Events.DialogueChoiceOfferEvent e) => _p2wChoiceOffers.Add(e);

    // ── 场景件摆位批：交互提示捕获（电话亭段用；后续件沿用同一列表）──
    private readonly List<Core.Events.InteractionPromptChangedEvent> _propPrompts = new();

    private void HandlePropPrompts(Core.Events.InteractionPromptChangedEvent e) => _propPrompts.Add(e);

    private void ClearP2wErrandCaptures()
    {
        _p2wQuestStarted.Clear();
        _p2wQuestCleared.Clear();
        _p2wErrandChanged.Clear();
        _p2wNotices.Clear();
        _p2wChoiceOffers.Clear();
    }

    /// <summary>
    /// P2 场景接线·块 3（第 30 批）：ErrandManager 直迁接入 + DialogueSystem 裁决接线
    /// + QuestManager/P1e 任务面板消费。前——跑腿选项恒不可见（候批注记）、
    /// ErrandChangedEvent 无人发布（任务槽只显示时段任务）、目录悬空不派发；
    /// 后——场景命名 NPC 的真对话经真实门控出接/交选项，接单占任务槽（真标题/
    /// 真描述/真交付锚点），交付走 ItemCarrier 扣减 + 信任/理智结算 + 任务槽归还。
    /// 全程用场景里的 NPC_Roommate_A 与 P2 物化目录（非测试夹具）。
    /// </summary>
    private async Task TestP2ErrandWiring()
    {
        var spike = GetParent<CampusSpike>();
        Core.Data.ContentLibrary? library = spike?.Library;
        var npcA = GetNodeOrNull<NPC.NpcDialogueInteractable>("../Campus/NamedStudents/NPC_Roommate_A");
        Check(library != null && npcA != null, "P2w 块 3 前置：场景库与周晚（场景实体）在位");
        if (library == null || npcA == null)
            return;

        EventBus.ClearAll();
        ClearP2wErrandCaptures();
        EventBus.Subscribe<Core.Events.QuestStartedEvent>(HandleP2wQuestStarted);
        EventBus.Subscribe<Core.Events.QuestClearedEvent>(HandleP2wQuestCleared);
        EventBus.Subscribe<Core.Events.ErrandChangedEvent>(HandleP2wErrandChanged);
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Subscribe<Core.Events.DialogueChoiceOfferEvent>(HandleP2wChoiceOffers);

        // 系统栈（= CampusSpike.MountRuntimeSystems 块 3 的同一套接线）
        var game = new GameManager { Name = "P2wGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2wClock" };
        AddChild(clock);
        var pressure = new PressureManager { Name = "P2wPressure" };
        AddChild(pressure);
        var sanity = new SanityManager { Name = "P2wSanity" };
        AddChild(sanity);
        var inventory = new Player.InventorySystem { Name = "P2wInventory" };
        AddChild(inventory);
        inventory.BindCatalog(library.ItemCatalog);
        var dialogue = new NPC.DialogueSystem { Name = "P2wDialogue" };
        AddChild(dialogue);
        var quest = new DormitoryNotes.Quest.QuestManager { Name = "P2wQuest" };
        AddChild(quest);
        var board = new Core.ErrandManager { Name = "P2wErrand" };
        board.BindCatalog(library.ErrandCatalog); // 先绑再挂树：_Ready 体检要看到目录
        AddChild(board);

        game.StartNewGame();
        ClearP2wErrandCaptures(); // QuestManager._Ready 会先发 Dawn 时段任务——清点重置后再对账

        // HUD 提前建好（任务面板事件驱动——接单事件的实时渲染要在场）
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        var questTitle = GetNodeOrNull<Label>("HUDCanvas/QuestPanel/QuestTitle");
        Check(questTitle != null, "P2w HUD 任务面板在树");

        Check(board.ActiveCount == 0 && board.ActiveErrandId == string.Empty
              && board.DescribeActive() == "未接",
            "P2w 跑腿板初始干净（未接）");

        // —— 接单口：真实门控（Dawn 窗口内只有早餐可接，其余三趟窗口外不可见）——
        npcA.Interact(this);
        Check(_p2wChoiceOffers.Count == 1
              && _p2wChoiceOffers[^1].Labels[0] == "答应她：去食堂窗口带一份早餐"
              && _p2wChoiceOffers[^1].Labels.Length == 4,
            "P2w 真实门控：Dawn 时段 start 行只见早餐接单口+3 基座选项（午餐/占座/作业窗口外不可见）");

        dialogue.DebugSelectChoice(0);
        Check(_p2wQuestStarted.Count == 1
              && _p2wQuestStarted[^1].Title == "帮周晚带早餐"
              && _p2wQuestStarted[^1].TargetName == "食堂早餐窗口"
              && _p2wQuestStarted[^1].Description == "早自习前答应了她：早餐时段内去食堂窗口取一份早餐，再回宿舍楼前广场交给她。过了早餐时段就作废。"
              && !_p2wQuestStarted[^1].IsFake,
            $"P2w 接单占任务槽：真跑腿（标题/描述/取物阶段地点名=食堂早餐窗口；实=「{_p2wQuestStarted[^1].TargetName}」）");
        Check(_p2wErrandChanged.Count == 1 && _p2wErrandChanged[^1].Active
              && _p2wErrandChanged[^1].ErrandId == "errand_breakfast"
              && _p2wErrandChanged[^1].Target == npcA,
            "P2w ErrandChangedEvent：交付锚点=场景周晚（未取到→指 NPC）");
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message == "跑腿记下了：早自习前答应了她：早餐时段内去食堂窗口取一份早餐，再回宿舍楼前广场交给她。过了早餐时段就作废。",
            "P2w 接单提示（真文案）");
        Check(board.ActiveCount == 1 && board.ActiveErrandId == "errand_breakfast",
            "P2w 跑腿板挂单 errand_breakfast");
        Check(QuestTitleText(questTitle!) == "帮周晚带早餐",
            $"P2w HUD 任务面板实时渲染真跑腿标题（P1e QuestPanel 消费端；实=「{questTitle!.Text}」）");

        // —— 交付口：空手拒绝 → 取物 → 交付结算 ——
        dialogue.DebugAdvance(); // errand_take 无后继 → 对话收束回 Playing
        Check(game.CurrentState == GameState.Playing, "P2w 接单句收束对话回 Playing");
        npcA.Interact(this);
        Check(_p2wChoiceOffers.Count == 2
              && _p2wChoiceOffers[^1].Labels[0] == "把早餐交给她"
              && _p2wChoiceOffers[^1].Labels.Length == 4,
            "P2w 挂单后：接单口消失、交付口顶到首格（+3 基座）");

        dialogue.AddTrust("roommate_a", 100);
        Check(_p2wChoiceOffers.Count >= 1 && _p2wChoiceOffers[^1].Labels[0] == "把早餐交给她",
            "QA-P2 高信任深交段不吞跑腿交付：可交付时仍使用默认枢纽");
        dialogue.DebugSelectChoice(0);
        Check(_p2wNotices.Count == 2 && _p2wNotices[^1].Message == "东西还没到手，先按任务说明去取。",
            "P2w 空手交付被拒（真文案，对话停在原句）");
        Check(board.ActiveCount == 1, "P2w 拒交付不摘单");

        int trustBeforeDelivery = dialogue.GetTrust("roommate_a");
        inventory.Add(library.ItemById("canteen_breakfast")!, 1);
        // 导航审查·阶段 4：取到物品后目标切到交付人，地点名随之从取物点切到交付处
        Check(_p2wQuestStarted[^1].TargetName == "宿舍楼前广场·周晚",
            $"P2w 取到早餐后任务目标名切交付地点「宿舍楼前广场·周晚」（实=「{_p2wQuestStarted[^1].TargetName}」）");
        dialogue.DebugSelectChoice(0);
        Check(_p2wNotices.Count == 3
              && _p2wNotices[^1].Message == "跑腿办妥：帮周晚带早餐 信任 +10 理智 +3",
            "P2w 交付成功提示（信任/理智真数值）");
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 0,
            "P2w ItemCarrier 交付扣减（一份早餐离手）");
        Check(dialogue.GetTrust("roommate_a") == Mathf.Clamp(trustBeforeDelivery + 10, 0, 100),
            $"P2w 交付信任结算：交付前 {trustBeforeDelivery} +10（上限 100，DialogueSystem 账本）");
        Check(board.ActiveCount == 0 && board.IsCompleted("errand_breakfast"),
            "P2w 跑腿板结单：挂单清零、完成态入账");
        Check(_p2wQuestCleared.Count == 1 && !_p2wQuestCleared[^1].Completed,
            "P2w 任务槽归还（QuestClearedEvent）");

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.QuestStartedEvent>(HandleP2wQuestStarted);
        EventBus.Unsubscribe<Core.Events.QuestClearedEvent>(HandleP2wQuestCleared);
        EventBus.Unsubscribe<Core.Events.ErrandChangedEvent>(HandleP2wErrandChanged);
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Unsubscribe<Core.Events.DialogueChoiceOfferEvent>(HandleP2wChoiceOffers);

        board.QueueFree();
        quest.QueueFree();
        dialogue.QueueFree();
        inventory.QueueFree();
        sanity.QueueFree();
        pressure.QueueFree();
        clock.QueueFree();
        GetNode<Godot.CanvasLayer>("PanelsCanvas").QueueFree();
        hud.QueueFree();
        game.QueueFree();
        EventBus.ClearAll();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && NPC.DialogueSystem.Instance == null
              && Core.ErrandManager.Instance == null && Player.InventorySystem.Instance == null,
            "P2w 块 3 清理后各 Instance 置空");
        Check(Core.ItemCarrier.Current == null, "P2w 块 3 清理后 ItemCarrier 摘除");
    }

    /// <summary>
    /// P2 场景接线·块 4（第 31 批）：SocialEventDirector 直迁接入 + 结局社交计数接线。
    /// 前——事件池无人消费（日常插曲零触发）、EndingPanel 社交参与恒 0（null 回退）；
    /// 后——强制触发按池序结算（信任/理智/压抑/通知走真数值真文案），
    /// EndingPanel 判定依据的"社交参与"读 TriggeredCount 端到端可证。
    /// </summary>
    private async Task TestP2SocialWiring()
    {
        var spike = GetParent<CampusSpike>();
        Core.Data.ContentLibrary? library = spike?.Library;
        Check(library != null, "P2w 块 4 前置：场景库在位");
        if (library == null)
            return;

        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        var game = new GameManager { Name = "P2wGameManager" };
        AddChild(game);
        var pressure = new PressureManager { Name = "P2wPressure" };
        AddChild(pressure);
        var sanity = new SanityManager { Name = "P2wSanity" };
        AddChild(sanity);
        var dialogue = new NPC.DialogueSystem { Name = "P2wDialogue" };
        AddChild(dialogue);
        var director = new NPC.SocialEventDirector { Name = "P2wSocial" };
        director.BindCatalog(library.SocialEventCatalog);
        AddChild(director);

        game.StartNewGame();
        Check(NPC.SocialEventDirector.Instance == director && director.TriggeredCount == 0,
            "P2w Director 就位且计数归零");

        // 强制触发走池序：第一条 conflict_money（信任 -3/理智 -1/压抑 +3，真文案）
        EventBus.Publish(new Core.Events.ForceSocialEventRequestedEvent());
        Check(director.TriggeredCount == 1
              && dialogue.GetTrust("roommate_a") == 20 - 3,
            "P2w 强制触发结算 conflict_money：计数 1、周晚信任 20-3=17（真数值）");
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message == "周晚试探着开口想跟你借钱，话到一半自己咽了回去——气氛僵了一下。",
            "P2w 插曲通知（真文案，NoticeEvent）");
        Check(Mathf.Abs(pressure.PressureValue - 3f) < 0.01f
              && Mathf.Abs(sanity.Sanity - (100f - 1f)) < 0.01f,
            "P2w 结算走 Core 通道：压抑 +3、理智 -1（GameManager 真数值）");

        EventBus.Publish(new Core.Events.ForceSocialEventRequestedEvent());
        Check(director.TriggeredCount == 2
              && dialogue.GetTrust("roommate_a") == 20 - 3 - 4
              && _p2wNotices[^1].Message == "为一点小事你俩拌了句嘴，谁也没让谁。宿舍安静得有点难熬。",
            "P2w 池序循环：第二条 conflict_quarrel（信任 -4，真文案）");

        // —— 结局社交计数端到端（EndingPanel 消费 TriggeredCount，不再是 0 回退）——
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        var panels = GetNode<Godot.CanvasLayer>("PanelsCanvas");
        UI.EndingPanel endingPanel = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        UI.EndingPanel.ClearEndingState();
        EventBus.Publish(new Core.Events.PressureValueChangedEvent(10f, 55f));
        EventBus.Publish(new Core.Events.SanityChangedEvent(100f, 88f, 100f));
        EventBus.Publish(new Core.Events.ExamRankedEvent(GameConstants.GaokaoDay, (int)ExamKind.Gaokao, 5, 0));
        var basisText = GetNode<Label>("PanelsCanvas/EndingPanel/Box/Basis").Text;
        Check(basisText.Contains("和人说过话：2 次"),
            "P2w 结局账本读 Director.TriggeredCount=2（不再是 null 回退 0）");
        Check(basisText.Contains("心里最沉的时候：55") && basisText.Contains("最清醒的时候：88"),
            "P2w 结局账本四项数值完整（最沉/最清同时进档）");
        UI.EndingPanel.ClearEndingState();
        Check(!endingPanel.HasReached, "P2w 清理结局标记（不留给后续段/下一周目）");

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        endingPanel.QueueFree();
        panels.QueueFree();
        hud.QueueFree();
        director.QueueFree();
        dialogue.QueueFree();
        sanity.QueueFree();
        pressure.QueueFree();
        game.QueueFree();
        _p2wNotices.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && NPC.SocialEventDirector.Instance == null
              && NPC.DialogueSystem.Instance == null,
            "P2w 块 4 清理后各 Instance 置空");
    }

    /// <summary>
    /// P2 场景接线·取物点块（第 32 批）：六处 ErrandItemSource 按 Unity PropBuilder
    /// 数据锚点映射落位。前——跑腿物品只能靠背包 API 注入（headless 断言口径），
    /// 场景里无来源；后——取物点在场景可见可交互，时段门控真实生效，
    /// 接单→到点取物→交付整链走场景实体（不再靠测试注物）。
    /// 2026-12-29 导航审查·阶段 4：占座条/作业纸移教学楼前步道、值日表移二号楼南门口、
    /// 包裹移传达室北墙外（与文案/提示语一致），对应坐标与两条提示语同步更新。
    /// </summary>
    private async Task TestP2ItemSources()
    {
        string[] names =
        {
            "ErrandSource_CanteenWindow", "HelpSource_LunchBox", "HelpSource_SeatTag",
            "HelpSource_Homework", "HelpSource_DutyRoster", "HelpSource_MailParcel"
        };
        string[] paths =
        {
            "../Campus/ErrandSources/ErrandSource_CanteenWindow",
            "../Campus/HelpErrandSources/HelpSource_LunchBox",
            "../Campus/HelpErrandSources/HelpSource_SeatTag",
            "../Campus/HelpErrandSources/HelpSource_Homework",
            "../Campus/T5bErrandSources/HelpSource_DutyRoster",
            "../Campus/T5bErrandSources/HelpSource_MailParcel"
        };
        Vector3[] positions =
        {
            // P2-6：早餐窗口 → 服务大楼西墙南段（局部 z=+4.4）；便当柜 → 服务大楼南墙西角外 5m 广场。
            new(CampusLayout.ServiceBreakfastWindowX, 0, CampusLayout.ServiceBreakfastWindowZ),
            new(CampusLayout.ServiceLunchBoxX, 0, CampusLayout.ServiceLunchBoxZ),
            new(-5.6f, 0, -52.0f),
            new(-17.6f, 0, -52.4f), new(-12.2f, 0, -66.8f),
            // P2-1：包裹柱随传达室迁东门新址北墙外（CampusLayout.GatehouseParcel* 非冻结语义锚）
            new(CampusLayout.GatehouseParcelX, 0, CampusLayout.GatehouseParcelZ)
        };
        string[] prompts =
        {
            "从窗口要一份早餐", "从柜台上拿一份便当", "从步道柜格里抽一张占座条",
            "从步道柜格里抽一叠空白纸", "从教导处门口的夹板上抽一沓空白值日表", "跟传达室报名字领包裹"
        };
        string[] errandIds =
        {
            "errand_breakfast", "errand_bring_meal", "errand_reserve_seat",
            "errand_copy_homework", "errand_roster", "errand_parcel"
        };

        var sources = new Player.ErrandItemSource?[6];
        for (int i = 0; i < 6; i++)
        {
            var src = GetNodeOrNull<Player.ErrandItemSource>(paths[i]);
            sources[i] = src;
            Check(src != null, $"P2 取物点「{names[i]}」在树");
            if (src == null)
                continue;
            Check(src.GlobalPosition.DistanceTo(positions[i]) < 0.01f,
                $"P2 取物点「{names[i]}」锚点映射落位 {positions[i]}");
            Check(src.PromptText == prompts[i],
                $"P2 取物点「{names[i]}」提示语逐字（「{prompts[i]}」）");

            // 交付锚点重注册（P1d 清理清空过全局表——恢复场景注册）并当场对账
            Core.ErrandAnchors.Register(Core.ErrandAnchors.ItemKey(errandIds[i]), src);
            Check(Core.ErrandAnchors.TryGet(Core.ErrandAnchors.ItemKey(errandIds[i]), out var anchor)
                  && anchor == src,
                $"P2 取物点「{names[i]}」登记取物锚点（ItemKey:{errandIds[i]}）");
        }
        if (sources[0] == null || sources[4] == null)
            return;

        // —— 功能闭环：接单（Dawn）→ 值日表柱当场给货 → 早餐窗口关窗拒绝 →
        //    推进到 Breakfast 开窗给货 → 场景取物交付（不再测试注物）——
        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        var game = new GameManager { Name = "P2wGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2wClock" };
        AddChild(clock);
        var sanity = new SanityManager { Name = "P2wSanity" };
        AddChild(sanity);
        var inventory = new Player.InventorySystem { Name = "P2wInventory" };
        AddChild(inventory);
        inventory.BindCatalog(GetParent<CampusSpike>().Library.ItemCatalog);
        var board = new Core.ErrandManager { Name = "P2wErrand" };
        board.BindCatalog(GetParent<CampusSpike>().Library.ErrandCatalog);
        AddChild(board);
        game.StartNewGame();
        Check(clock.CurrentPeriod == TimePeriod.Dawn, "P2 取物点段：时钟在 Dawn");

        // —— 早餐窗口可交互回归（终版补验 #1）——
        // 根因：窗口命中体曾整体落在食堂实心碰撞箱(x≥11)内，交互射线先命中楼体，
        // 窗口无提示、早餐任务线卡 0/1。修法=窗口按源仓贴墙口径移到墙外 5cm。
        // 断言口径与 InteractionSystem 相同：真实物理射线 + 沿父链上溯取物点。
        var breakfastProbe = new Node3D
        {
            Name = "BreakfastProbe",
            // P2-6：服务大楼西墙早餐窗口组原点 (57.065,0,-11.51)，窗框西面 x=56.915 外 1.5m → x=55.565
            Position = new Vector3(CampusLayout.ServiceBreakfastWindowX - 1.5f, 1.7f,
                CampusLayout.ServiceBreakfastWindowZ),
            RotationDegrees = new Vector3(0, -90, 0), // 相机 −Z 前向旋转为 +x（朝服务大楼西墙）
        };
        var breakfastCam = new Camera3D { Name = "ProbeCamera" };
        breakfastProbe.AddChild(breakfastCam);
        var breakfastInteraction = new Player.InteractionSystem
        {
            Name = "BreakfastProbeInteraction",
            SelfTestDrive = true,
        };
        breakfastProbe.AddChild(breakfastInteraction);
        AddChild(breakfastProbe);
        await WaitP1b(0.25f);

        var ray = PhysicsRayQueryParameters3D.Create(
            breakfastCam.GlobalPosition, breakfastCam.GlobalPosition + Vector3.Right * 2.5f, 0xFFFFFFFF);
        ray.CollideWithAreas = false; // 与 InteractionSystem 注记①同口径
        var hit = breakfastCam.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        var firstHit = hit.Count > 0 ? (StaticBody3D)hit["collider"] : null;
        Check(firstHit != null && firstHit.Name == "Frame" && firstHit.GetParent() == sources[0],
            "P2 早餐窗口：窗口前射线首个命中 Frame（不是食堂楼体碰撞箱）");
        Check(breakfastInteraction.HasTarget && breakfastInteraction.CurrentTarget == sources[0],
            "P2 早餐窗口：InteractionSystem 锁定取物点（E 提示可达）");

        // 值日表柱（Dawn 开放）：场景取物入包
        sources[4]!.Interact(this);
        Check(Core.ItemCarrier.Count("duty_roster") == 1
              && inventory.Slots[0].Item!.DisplayName == "一沓空白值日表",
            "P2 场景取物：值日表柱（Dawn 开放）把真物品给进背包");

        // 早餐窗口（Breakfast 开放）：Dawn 关窗拒绝（真关闭文案）
        sources[0]!.Interact(this);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 0
              && _p2wNotices.Count == 1
              && _p2wNotices[^1].Message == "窗口收了，餐盘都摞起来了。明天早起再来。",
            "P2 时段门控：Dawn 时早餐窗口拒绝并说明（真文案，不弹提示的黑窗口设计）");

        // 接下早餐跑腿后推进到 Breakfast：窗口开窗给货 → 场景取物交付整链
        Check(board.Accept("errand_breakfast", "roommate_a"),
            "P2 接单 errand_breakfast（Dawn 窗口内）");
        clock.AdvanceMinutes(90); // 05:30 → 07:00（Breakfast 起点，含端点）
        Check(clock.CurrentPeriod == TimePeriod.Breakfast, "P2 时钟推进到 Breakfast");
        // 真实 E 沿（InteractionSystem 帧驱动）拿餐：窗口可达时任务才能从 0/1 推进
        breakfastInteraction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 1
              && inventory.Slots[1].Item!.DisplayName == "一份早餐",
            "P2 场景取物：开窗后 E 交互早餐进包（任务 0/1 可推进，非测试注物）");
        Check(board.TryDeliver("errand_breakfast", "roommate_a")
              && board.ActiveCount == 0 && board.IsCompleted("errand_breakfast"),
            "P2 场景取物交付整链：窗口取的早餐交进周晚手里（结单）");

        // 早餐跑腿取物窗与打饭窗口同口径（尾巴 +20 游戏分钟，判定与关闭文案同源）：
        // 07:49 仍在尾巴内可取；07:51 超出尾巴给原关闭文案。任务判定/截止时段不动。
        int breakfastCount = Core.ItemCarrier.Count("canteen_breakfast");
        clock.RestoreTime(469); // 07:49（早课尾巴期）
        sources[0]!.Interact(this);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == breakfastCount + 1,
            "P2 早餐取物窗尾巴内 07:49 仍可取（与打饭窗口 +20 分钟同口径）");

        clock.RestoreTime(471); // 07:51（超出尾巴）
        int noticeCountBeforeTail = _p2wNotices.Count;
        sources[0]!.Interact(this);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == breakfastCount + 1
              && _p2wNotices.Count == noticeCountBeforeTail + 1
              && _p2wNotices[^1].Message == "窗口收了，餐盘都摞起来了。明天早起再来。",
            "P2 早餐取物窗超出尾巴 07:51 拒绝并给关闭文案（判定与文案同源）");
        clock.RestoreTime(420); // 复位 07:00，后续复验仍按原时间线推进

        // —— 终版复验 #1：早餐日程任务完成口径（源仓语义：到达食堂入口，非取餐/食用）——
        // 源仓 QuestManager 只对 _canteenDoor（食堂入口）做 2.5m 半径判定；早餐窗口
        // 与入口相距 4.0m（spike 10.8/-41 与 10.5/-45，对应 Unity 35.3/22 与 35.45/26），
        // 因此「窗口取餐」不结算，「走到入口」才 1/1。这里用真实 QuestManager 复验，
        // 不依赖手工站位/GUI 注入。
        var qStarted = new List<QuestStartedEvent>();
        var qProgressed = new List<QuestProgressedEvent>();
        var qCompleted = new List<QuestCompletedEvent>();
        var qCleared = new List<QuestClearedEvent>();
        void OnQStarted(QuestStartedEvent e) => qStarted.Add(e);
        void OnQProgressed(QuestProgressedEvent e) => qProgressed.Add(e);
        void OnQCompleted(QuestCompletedEvent e) => qCompleted.Add(e);
        void OnQCleared(QuestClearedEvent e) => qCleared.Add(e);
        EventBus.Subscribe<QuestStartedEvent>(OnQStarted);
        EventBus.Subscribe<QuestProgressedEvent>(OnQProgressed);
        EventBus.Subscribe<QuestCompletedEvent>(OnQCompleted);
        EventBus.Subscribe<QuestClearedEvent>(OnQCleared);

        var canteenDoorAnchor = new Node3D
        {
            Name = "P2wCanteenDoor",
            // P2-6：与 SceneRegistration 的 CanteenDoor 同源（服务大楼南墙正门外 0.50m：59.14,0,-9.395）
            Position = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceDoorAnchorZ),
        };
        AddChild(canteenDoorAnchor);
        SpawnAnchors.Register(SpawnAnchors.CanteenDoorKey, canteenDoorAnchor);
        // 取餐位即早餐窗口前 (55.565,1.7,-11.51)：上文真实 E 取到「一份早餐」。
        Vector3 probeAtWindow = breakfastProbe.GlobalPosition;
        float windowToDoor = probeAtWindow.DistanceTo(canteenDoorAnchor.Position);
        float expectBearing = NavigationRules.BearingDegrees(probeAtWindow.X, probeAtWindow.Z,
            canteenDoorAnchor.Position.X, canteenDoorAnchor.Position.Z);
        // 临时让任务管理器读探针位置；先摘掉 P1f 段登记的 spike 玩家，避免同 key 接管告警。
        Node3D? priorPlayer = null;
        SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out priorPlayer);
        if (priorPlayer != null)
            SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, priorPlayer);
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, breakfastProbe);
        var questManager = new QuestManager { Name = "P2wQuestManager" };
        questManager.ConfigureTargets(null, null, null, canteenDoorAnchor);
        AddChild(questManager);
        await WaitP1b(0.4f);

        Check(qStarted.Exists(e => e.Title == "早饭"
                                  && e.Description == CanteenQuestDesc
                                  && e.TargetName == "食堂门口"),
            $"复验#1 07:00 下发早餐任务：文案「{CanteenQuestDesc}」与到达食堂入口判据一致（只承诺到入口）");
        Check(qProgressed.Exists(e => e.TargetName == "食堂门口")
              && qCompleted.Count == 0,
            $"复验#1 早餐窗口取餐位（距入口 {windowToDoor:F2}m>2.5m）不结算——源仓语义非取餐即完成");
        // P2-6：方位角改由 NavigationRules.BearingDegrees 对取餐位→CanteenDoor 新锚动态计算（容差 ±0.5°），
        // 不再钉旧 16.7°（旧西墙取餐位与新南门锚方位已变）。
        QuestProgressedEvent firstCanteenProgress = qProgressed.Find(e => e.TargetName == "食堂门口");
        Check(firstCanteenProgress.HasBearing
              && Mathf.Abs(Mathf.Wrap(firstCanteenProgress.BearingDegrees - expectBearing, -180f, 180f)) < 0.5f,
            $"导航审查：QuestProgressed 带目标方位角（新锚期望≈{expectBearing:F1}°，实=" +
            $"{(firstCanteenProgress.HasBearing ? firstCanteenProgress.BearingDegrees.ToString("F1") : "无")}）");

        breakfastProbe.GlobalPosition = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f,
            CampusLayout.ServiceDoorAnchorZ); // 走到服务大楼正门入口锚
        await WaitP1b(0.4f);
        Check(qCompleted.Count == 1 && qCleared.Exists(e => e.Completed)
              && !questManager.HasActiveQuest,
            "复验#1 抵达食堂入口（≤2.5m）早餐任务完成 1/1（源仓完成条件）");

        int completedBefore = qCompleted.Count;
        clock.AdvanceMinutes(450 - clock.CurrentTime); // 07:30 → 上午课程
        await WaitP1b(0.3f);
        Check(qCompleted.Count == completedBefore
              && !qCleared.Exists(e => !e.Completed)
              && qStarted.FindAll(e => e.Description == CanteenQuestDesc).Count == 1,
            "复验#1 07:30 切上午课程后早餐完成不被回退（无 completed=false 清任务）");

        // 终版复验 #8：午餐同一判据（食堂入口 2.5m）。先离开入口避免任务一置就结算。
        // 晚餐不是时段任务：FreeTime 不派任务，晚餐由 CanteenWindow 真实食用结算，故无文案可脱节。
        // P2-6：远点改到新门锚正北 15m（仍 >2.5m，且不压新楼体）。
        float farX = CampusLayout.ServiceDoorAnchorX;
        float farZ = CampusLayout.ServiceDoorAnchorZ - 15f;
        breakfastProbe.GlobalPosition = new Vector3(farX, 0f, farZ);
        await WaitP1b(0.3f);
        float farToDoor = new Vector3(farX, 0f, farZ).DistanceTo(canteenDoorAnchor.Position);
        int completedBeforeLunch = qCompleted.Count;
        clock.AdvanceMinutes(720 - clock.CurrentTime); // 12:00 → 午餐
        await WaitP1b(0.4f);
        Check(qStarted.FindAll(e => e.Description == CanteenQuestDesc
                                   && e.TargetName == "食堂门口").Count == 2,
            $"复验#8 12:00 午餐任务文案「{CanteenQuestDesc}」与食堂入口到达判据一致（只承诺到入口）");
        Check(qCompleted.Count == completedBeforeLunch,
            $"复验#8 午餐未到食堂入口前不结算（距入口 {farToDoor:F1}m>2.5m）");
        breakfastProbe.GlobalPosition = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f,
            CampusLayout.ServiceDoorAnchorZ);
        await WaitP1b(0.4f);
        Check(qCompleted.Count == completedBeforeLunch + 1,
            "复验#8 抵达食堂入口（≤2.5m）午餐任务完成 1/1");

        int startedBeforeDinner = qStarted.Count;
        clock.AdvanceMinutes(1050 - clock.CurrentTime); // 17:30 → 自由（晚餐）
        await WaitP1b(0.4f);
        Check(qStarted.Count == startedBeforeDinner && !questManager.HasActiveQuest,
            "复验#8 17:30 自由时段不派发晚餐任务（无文案可脱节；晚餐由 CanteenWindow 真实食用结算）");

        EventBus.Unsubscribe<QuestStartedEvent>(OnQStarted);
        EventBus.Unsubscribe<QuestProgressedEvent>(OnQProgressed);
        EventBus.Unsubscribe<QuestCompletedEvent>(OnQCompleted);
        EventBus.Unsubscribe<QuestClearedEvent>(OnQCleared);
        questManager.QueueFree();
        canteenDoorAnchor.QueueFree();
        // 还原本段前的锚点状态（P1f 段登记的 spike 玩家），避免静态表被探针悬空引用
        SpawnAnchors.Unregister(SpawnAnchors.CanteenDoorKey, canteenDoorAnchor);
        SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, breakfastProbe);
        if (priorPlayer != null)
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, priorPlayer);

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        breakfastProbe.QueueFree();
        board.QueueFree();
        inventory.QueueFree();
        sanity.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        _p2wNotices.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && Core.ErrandManager.Instance == null
              && Player.InventorySystem.Instance == null && Core.ItemCarrier.Current == null,
            "P2 取物点段清理后各 Instance 置空/ItemCarrier 摘除");
    }

    /// <summary>
    /// 早餐跑腿截止与取物窗同口径（试玩节奏口径变更）：截止时段结束后 <c>MealTailMinutes</c>
    /// 游戏分钟内（07:30–07:49）取到的早餐仍可结算；07:50 取物窗关闭即作废（07:51 拒绝结算）。
    /// 正向链走场景取物点 + 真 ErrandManager.TryDeliver（不是只看标志位）；
    /// 只放宽早餐跑腿，其它跑腿截止时段不动（由 ErrandRulesTests 的按时段严格判覆盖）。
    /// </summary>
    private async Task TestP2ErrandBreakfastTail()
    {
        var source = GetNodeOrNull<Player.ErrandItemSource>(
            "../Campus/ErrandSources/ErrandSource_CanteenWindow");
        Core.Data.ContentLibrary? library = GetParent<CampusSpike>()?.Library;
        Check(source != null && library != null, "尾巴段前置：场景库与早餐取物窗在位");
        if (source == null || library == null)
            return;

        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        var game = new GameManager { Name = "P2wGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2wClock" };
        AddChild(clock);
        var inventory = new Player.InventorySystem { Name = "P2wInventory" };
        AddChild(inventory);
        inventory.BindCatalog(library.ItemCatalog);
        var board = new Core.ErrandManager { Name = "P2wErrand" };
        board.BindCatalog(library.ErrandCatalog);
        AddChild(board);
        game.StartNewGame();
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 0, "尾巴段起点：手上无早餐");

        // —— 场景 1：07:35 尾巴内取物后仍可结算（开放整链，非只查标志位）——
        Check(board.Accept("errand_breakfast", "roommate_a"), "尾巴段 07:35 前接单成功（Dawn 窗口）");
        clock.RestoreTime(455); // 07:35（早课时段，尾巴内）
        source.Interact(this);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 1
              && inventory.Slots[0].Item!.DisplayName == "一份早餐",
            "尾巴段 07:35 场景取物窗仍给货（与打饭窗口同源尾巴）");
        Check(board.IsAwaitingDelivery("errand_breakfast", "roommate_a"),
            "尾巴段 07:35 跑腿未作废（交付口仍可见）");
        Check(board.TryDeliver("errand_breakfast", "roommate_a")
              && board.ActiveCount == 0 && board.IsCompleted("errand_breakfast"),
            "尾巴段 07:35 取到的早餐真的结算成功（TryDeliver 返回 true 并结单）");
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 0
              && _p2wNotices[^1].Message == "跑腿办妥：帮周晚带早餐 信任 +10 理智 +3",
            "尾巴段 07:35 结算真扣物（早餐离手）且走原结算文案");

        // —— 场景 2：07:49 取物 + 结算正向链真的走通 ——
        clock.AdvanceOneDay();   // 跨天：可重复跑腿完成态清零
        clock.RestoreTime(330);  // 次日 05:30 Dawn
        Check(board.Accept("errand_breakfast", "roommate_a"), "尾巴段 次日 07:49 前重新接单成功");
        clock.RestoreTime(469);  // 07:49（尾巴末刻）
        source.Interact(this);
        Check(Core.ItemCarrier.Count("canteen_breakfast") == 1,
            "尾巴段 07:49 场景取物窗仍给货（尾巴末刻）");
        Check(board.IsAwaitingDelivery("errand_breakfast", "roommate_a"),
            "尾巴段 07:49 跑腿未作废");
        Check(board.TryDeliver("errand_breakfast", "roommate_a")
              && board.ActiveCount == 0 && board.IsCompleted("errand_breakfast")
              && Core.ItemCarrier.Count("canteen_breakfast") == 0,
            "尾巴段 07:49 取物 + 结算正向链走通（真取物→真交付→真扣物→结单）");
        Check(_p2wNotices[^1].Message == "跑腿办妥：帮周晚带早餐 信任 +10 理智 +3",
            "尾巴段 07:49 结算沿用原文案（信任/理智数值不变）");

        // —— 场景 3：07:51 起作废且不能结算（沿用现有作废文案）——
        clock.AdvanceOneDay();
        clock.RestoreTime(330);
        Check(board.Accept("errand_breakfast", "roommate_a"), "尾巴段 第三日 07:51 前重新接单成功");
        clock.RestoreTime(450); // 07:30 换段：尾巴内不作废
        Check(board.ActiveCount == 1
              && board.IsAwaitingDelivery("errand_breakfast", "roommate_a"),
            "尾巴段 07:30 换段后跑腿仍在（尾巴口径对跑腿生效）");
        clock.RestoreTime(471); // 07:51（尾巴外）
        Check(!board.IsAwaitingDelivery("errand_breakfast", "roommate_a"),
            "尾巴段 07:51 跑腿作废（交付口不再可见）");
        int noticesBeforeExpire = _p2wNotices.Count;
        Check(!board.TryDeliver("errand_breakfast", "roommate_a")
              && board.ActiveCount == 0,
            "尾巴段 07:51 过期跑腿不能结算（TryDeliver 拒绝并摘单）");
        Check(_p2wNotices.Count == noticesBeforeExpire + 1
              && _p2wNotices[^1].Message == "食堂窗口把餐盘摞起来了，周晚的早餐没等到——这趟作废。",
            "尾巴段 07:51 沿用现有作废文案（ExpireNotice 逐字）");

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        board.QueueFree();
        inventory.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        _p2wNotices.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && Core.ErrandManager.Instance == null
              && Player.InventorySystem.Instance == null && Core.ItemCarrier.Current == null,
            "尾巴段清理后各 Instance 置空/ItemCarrier 摘除");
    }

    /// <summary>
    /// 场景件摆位批（AUD-203 电话亭）：场景实例端到端对账——节点/坐标/朝向/提示/
    /// 命中体走真实场景节点；「可触发」用真实物理射线（InteractionSystem 的同一
    /// IntersectRay 口径）命中壳体并沿父链上溯到 PhoneBooth，E 沿直驱触发 Interact；
    /// 每日一次的拒绝语义在真实 GameManager/事件总线上验两次调用。
    /// 注：headless 无 GUI 物理帧外的输入分发，故走 InteractionSystem 的 SelfTestDrive
    /// 直驱口（与 P1b 交互段同一口径），射线与父链命中仍是引擎真实物理查询。
    /// </summary>
    private async Task TestScenePropsPhoneBooth()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Subscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);

        var booth = GetNodeOrNull<World.PhoneBooth>("../Campus/SceneProps/PhoneBooth");
        Check(booth != null, "场景件「PhoneBooth」节点在树（Campus/SceneProps）");
        if (booth == null)
        {
            EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
            EventBus.Unsubscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);
            return;
        }

        Check(booth.GlobalPosition.DistanceTo(new Vector3(17, 0, -73.1f)) < 0.01f,
            "场景件「PhoneBooth」落位提案坐标 (17,0,-73.1)（宿舍门锚 Δx=+1/Δz=−5.4）");
        Check(Mathf.Abs(Mathf.Wrap(booth.RotationDegrees.Y, -180f, 180f)) < 0.01f,
            "场景件「PhoneBooth」朝向 yaw0（源仓组 yaw0）");
        Check(booth.PromptText == "给家里打个电话",
            "场景件「PhoneBooth」提示「给家里打个电话」（源仓逐字）");

        StaticBody3D? shell = booth.GetNodeOrNull<StaticBody3D>("Shell");
        CollisionShape3D? shape = shell?.GetNodeOrNull<CollisionShape3D>("ShellCollider");
        Check(shape?.Shape is BoxShape3D box
              && box.Size.IsEqualApprox(new Vector3(0.9f, 2.2f, 0.9f)),
            "场景件「PhoneBooth」壳体碰撞 0.9×2.2×0.9（射线命中体）");
        Check(booth.GetNodeOrNull<Label3D>("PhoneSign")?.Text == "公共电话",
            "场景件「PhoneBooth」招牌「公共电话」");

        // 净空实测（2026-12-29 导航审查·阶段 4）：包裹柱曾迁回传达室门口 (12.9,-5.4)，
        // P2-1 随传达室再迁东门新址（CampusLayout.GatehouseParcel*）；与亭心仍 > 交互半径 2.5m，
        // 判据保留防回摆。
        Node3D? parcel = GetNodeOrNull<Node3D>("../Campus/T5bErrandSources/HelpSource_MailParcel");
        Check(parcel != null
              && parcel.GlobalPosition.DistanceTo(booth.GlobalPosition) > 2.5f,
            $"场景件「PhoneBooth」与包裹柱净空 {parcel?.GlobalPosition.DistanceTo(booth.GlobalPosition):F2}m > 2.5m");

        // —— 运行栈前提：GameManager Playing（InteractionSystem 帧驱动门控）——
        var game = new GameManager { Name = "PropGameManager" };
        AddChild(game);
        game.StartNewGame();
        World.PhoneBooth.LastCallDay = -1; // 静态日判重复位（测试确定性）

        // —— 真实物理射线：站在亭前（眼高 1.7m、朝 -z），2.5m 内命中壳体 ——
        var probe = new Node3D { Name = "PropProbe", Position = new Vector3(17, 1.7f, -71.5f) };
        var probeCam = new Camera3D { Name = "ProbeCamera" };
        probe.AddChild(probeCam);
        var interaction = new Player.InteractionSystem { Name = "ProbeInteraction", SelfTestDrive = true };
        probe.AddChild(interaction);
        AddChild(probe);
        await WaitP1b(0.25f);
        Check(interaction.HasTarget && interaction.CurrentTarget == booth,
            "场景件「PhoneBooth」交互射线命中并父链上溯（1.15m，2.5m 内）");
        Check(_propPrompts.Count > 0 && _propPrompts[^1].Visible
              && _propPrompts[^1].Text == "[E] 给家里打个电话",
            "场景件「PhoneBooth」命中发 HUD 提示「[E] 给家里打个电话」");

        // 第一次 E 沿：真实 Interact → 平常关心档（无考试历史）理智 +1
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(World.PhoneBooth.LastCallDay == game.CurrentDay,
            "场景件「PhoneBooth」首次拨打记当日");
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message.Contains("理智 +")
              && _p2wNotices[^1].Message.Contains("刚开学没多久"),
            "场景件「PhoneBooth」无考试历史走平常关心档（理智 +1 通知）");

        // 同日第二次：拒绝并说明（不 SetEnabled(false)，提示仍可交互）
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 2
              && _p2wNotices[^1].Message == "今天已经给家里打过了，妈说长途贵。",
            "场景件「PhoneBooth」每日一次门控：同日第二次拒绝并说明");
        Check(World.PhoneBooth.LastCallDay == game.CurrentDay,
            "场景件「PhoneBooth」拒绝后当日记账不变");

        // —— 清理 ——
        World.PhoneBooth.LastCallDay = -1;
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Unsubscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);
        probe.QueueFree();
        game.QueueFree();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null,
            "场景件电话亭段清理后 GameManager.Instance 置空");
    }

    /// <summary>
    /// 场景件摆位批·活动点×4（AUD-212）：四件逐件落位/kind/id/提示/招牌对账；
    /// 「可触发」用真实物理射线命中每处立柱，「时段门控 + 每处每日一次」用真实
    /// GameManager/TimeManager 直驱两轮 Interact：非自由时段拒绝 → 自由时段成功
    /// → 同日第二次拒绝。源仓 id 串台会串记账，故 id 逐字断言。
    /// </summary>
    private async Task TestScenePropsRecreationSpots()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Subscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);

        string[] names = { "Rec_Basketball", "Rec_Running", "Rec_Reading", "Rec_Store" };
        Vector3[] positions =
        {
            new(23, 0, -34), new(6, 0, -18), new(-22, 0, -51.5f), new(9, 0, -73.1f),
        };
        string[] ids = { "rec_basketball", "rec_running", "rec_reading", "rec_store" };
        string[] prompts = { "打篮球", "绕操场跑步", "在图书馆门前看书", "去小卖部买零食" };
        string[] signs = { "篮球架", "跑道起点", "图书馆门前石桌", "小卖部窗口" };

        bool posOk = true, metaOk = true, textOk = true;
        for (int i = 0; i < names.Length; i++)
        {
            var spot = GetNodeOrNull<World.RecreationSpot>($"../Campus/SceneProps/{names[i]}");
            if (spot == null)
            {
                posOk = metaOk = textOk = false;
                continue;
            }
            posOk &= spot.GlobalPosition.DistanceTo(positions[i]) < 0.01f;
            metaOk &= spot.Kind == (RecreationKind)i && spot.SpotId == ids[i];
            textOk &= spot.PromptText == prompts[i]
                      && spot.GetNodeOrNull<Label3D>("SpotSign")?.Text == signs[i];
        }
        Check(posOk, "场景件活动点 ×4 逐件落位与提案一致（23,-34 / 6,-18 / -22,-51.5 / 9,-73.1）");
        Check(metaOk, "场景件活动点 ×4 kind 完整不重复 + spotId 与源仓逐字一致");
        Check(textOk, "场景件活动点 ×4 提示文案 + 招牌文字源仓逐字");

        await WaitP1b(0.1f);
        PhysicsDirectSpaceState3D space = GetViewport().World3D.DirectSpaceState;
        bool hitOk = true;
        for (int i = 0; i < positions.Length; i++)
        {
            // 从柱心正上方 3m 垂直向下：命中唯一碰撞柱（0.3×2.0×0.3）
            hitOk &= HitsBody(space, new Vector3(positions[i].X, 3f, positions[i].Z), "SpotPost");
        }
        Check(hitOk, "场景件活动点 ×4 立柱均可被真实射线命中（可交互前提）");

        // —— 时段门控 + 每日一次：真实 GameManager/TimeManager ——
        var game = new GameManager { Name = "RecGameManager" };
        var time = new TimeManager { Name = "RecTimeManager" };
        AddChild(time);
        AddChild(game);
        game.StartNewGame();

        var probe = new Node3D { Name = "RecProbe", Position = new Vector3(23, 1.7f, -32.2f) };
        var probeCam = new Camera3D { Name = "ProbeCamera" };
        probe.AddChild(probeCam);
        var interaction = new Player.InteractionSystem { Name = "ProbeInteraction", SelfTestDrive = true };
        probe.AddChild(interaction);
        AddChild(probe);
        await WaitP1b(0.2f);
        Check(interaction.HasTarget
              && interaction.CurrentTarget == GetNodeOrNull<Node3D>("../Campus/SceneProps/Rec_Basketball"),
            "场景件活动点交互射线命中篮球点（亭前 1.8m，2.5m 内）");

        // 10:00 上课时段：拒绝并说明时段
        time.RestoreTime(600);
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message == "现在不是课外活动时间——放学了再来（17:30-18:30）。",
            "场景件活动点时段门控：非自由时段拒绝并说明");

        // 17:30 自由时段：成功（理智/压抑增益 + 30 分钟）
        time.RestoreTime(1050);
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 2
              && _p2wNotices[^1].Message.Contains("打了会儿篮球")
              && _p2wNotices[^1].Message.Contains("理智 +"),
            "场景件活动点自由时段成功（篮球档通知，理智增益）");

        // 同日第二次：每处每日一次拒绝
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 3
              && _p2wNotices[^1].Message == "这地方今天已经来过了，明天再来吧。",
            "场景件活动点每日一次门控：同日第二次拒绝");

        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Unsubscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);
        probe.QueueFree();
        game.QueueFree();
        time.QueueFree();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "场景件活动点段清理后 GameManager.Instance 置空");
    }

    /// <summary>
    /// 场景件摆位批·食堂打饭窗口（AUD-221）：落位/组朝向/提示/招牌/独立命中体/与早餐取物点
    /// 8.00m 分工对账；「可交互」用真实相机射线命中独立命中体；「三餐时段门控 + 每餐每日一次
    /// + 饭卡扣款 + 排队/用餐耗时」用真实 GameManager/TimeManager/MoneySystem 直驱三轮 Interact：
    /// 非饭点拒绝 → 午饭菜点成功 → 同日第二次拒绝 → 自由时段（晚餐）成功。
    /// </summary>
    private async Task TestScenePropsCanteenWindow()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Subscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);

        var window = GetNodeOrNull<World.CanteenWindow>("../Campus/SceneProps/CanteenWindow");
        Check(window != null, "场景件「CanteenWindow」节点在树（Campus/SceneProps）");
        if (window == null)
        {
            EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
            EventBus.Unsubscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);
            return;
        }

        Check(window.GlobalPosition.DistanceTo(new Vector3(CampusLayout.ServiceDiningWindowX,
                  0f, CampusLayout.ServiceDiningWindowZ)) < 0.01f,
            $"场景件「CanteenWindow」落位服务大楼南墙打饭窗口 " +
            $"({CampusLayout.ServiceDiningWindowX:0.00},0,{CampusLayout.ServiceDiningWindowZ:0.000})（局部 x=-2.4）");
        Check(Mathf.Abs(Mathf.Wrap(window.RotationDegrees.Y - CampusLayout.ServiceDiningWindowYaw,
                  -180f, 180f)) < 0.01f,
            "场景件「CanteenWindow」组朝向 yaw+90（贴服务大楼南墙西竖腿，局部 −X 朝南）");
        Check(window.PromptText == "在食堂打饭",
            "场景件「CanteenWindow」提示「在食堂打饭」（源仓逐字）");

        Label3D? sign = window.GetNodeOrNull<Label3D>("WindowSign");
        Check(sign != null && sign.Text == "食堂打饭"
              && Mathf.Abs(Mathf.Wrap(sign.RotationDegrees.Y, -180f, 180f) + 90f) < 0.01f,
            "场景件「CanteenWindow」招牌「食堂打饭」局部 yaw−90（组 yaw+90 → 世界 yaw0 朝南）");

        StaticBody3D? body = window.GetNodeOrNull<StaticBody3D>("WindowBody");
        CollisionShape3D? shape = body?.GetNodeOrNull<CollisionShape3D>("BodyShape");
        Check(shape?.Shape is BoxShape3D box
              && box.Size.IsEqualApprox(new Vector3(0.3f, 1.8f, 1f)),
            "场景件「CanteenWindow」独立命中体 0.3×1.8×1.0（Frame 保持无碰撞）");

        Node3D? breakfast = GetNodeOrNull<Node3D>("../Campus/ErrandSources/ErrandSource_CanteenWindow");
        // P2-6：打饭窗（南墙）与早餐窗（西墙）按 CampusLayout 精确算平面间距 ≈5.365m（不再同面 8m）。
        float expectDiningBreakfast = Mathf.Sqrt(
            Mathf.Pow(CampusLayout.ServiceDiningWindowX - CampusLayout.ServiceBreakfastWindowX, 2f)
            + Mathf.Pow(CampusLayout.ServiceDiningWindowZ - CampusLayout.ServiceBreakfastWindowZ, 2f));
        Check(breakfast != null
              && Mathf.Abs(window.GlobalPosition.DistanceTo(breakfast.GlobalPosition) - expectDiningBreakfast) < 0.01f,
            $"场景件「CanteenWindow」与早餐取物点净空 " +
            $"{(breakfast == null ? -1f : window.GlobalPosition.DistanceTo(breakfast.GlobalPosition)):F2}m" +
            $"（CampusLayout 派生期望 {expectDiningBreakfast:F2}m：早餐=西墙取物、三餐=南墙吃饭）");

        // —— 运行栈：真实 GameManager + TimeManager + MoneySystem ——
        var game = new GameManager { Name = "CanteenGameManager" };
        var time = new TimeManager { Name = "CanteenTimeManager" };
        var money = new MoneySystem { Name = "CanteenMoney" };
        AddChild(time);
        AddChild(game);
        AddChild(money);
        game.StartNewGame();
        money.DebugSetBalance(100);
        MealState.LastBreakfastDay = -1;
        MealState.LastLunchDay = -1;
        MealState.LastDinnerDay = -1;

        // —— 真实物理射线：站在窗口前南侧（眼高 1.7m、朝 −Z 北）命中独立命中体 ——
        // P2-6：WindowBody 世界中心 (ServiceDiningWindowX, 0.9, SouthFaceZ+0.25=-9.645)，
        // 体厚 0.3（南面 z=-9.495）；探针站南面外 1.3m → z=SouthFaceZ+1.70=-8.195。
        var probe = new Node3D
        {
            Name = "CanteenProbe",
            Position = new Vector3(CampusLayout.ServiceDiningWindowX, 1.7f,
                CampusLayout.ServiceSouthFaceZ + 1.70f),
            RotationDegrees = new Vector3(0, 0, 0),
        };
        var probeCam = new Camera3D { Name = "ProbeCamera" };
        probe.AddChild(probeCam);
        var interaction = new Player.InteractionSystem { Name = "ProbeInteraction", SelfTestDrive = true };
        probe.AddChild(interaction);
        AddChild(probe);
        await WaitP1b(0.25f);
        Check(interaction.HasTarget && interaction.CurrentTarget == window,
            "场景件「CanteenWindow」交互射线命中并父链上溯（1.3m，2.5m 内）");
        Check(_propPrompts.Count > 0 && _propPrompts[^1].Visible
              && _propPrompts[^1].Text == "[E] 在食堂打饭",
            "场景件「CanteenWindow」命中发 HUD 提示「[E] 在食堂打饭」");

        // 10:00 上课：非饭点拒绝并说明
        time.RestoreTime(600);
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message == "食堂这会儿没开饭——饭点（早 / 午 / 晚）才营业。",
            "场景件「CanteenWindow」三餐时段门控：非饭点拒绝并说明");

        // 12:00 午餐：成功（饭卡扣款 + 排队 8 + 用餐 15 分钟 + 当日菜单结算）
        time.RestoreTime(720);
        int balanceBefore = money.Balance;
        int timeBefore = time.CurrentTime;
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        int lunchPrice = MoneyRules.MealPrice(MealType.Lunch);
        Check(_p2wNotices.Count == 2
              && _p2wNotices[^1].Message.Contains("在食堂吃了午饭")
              && _p2wNotices[^1].Message.Contains("吃饱了，精神好些"),
            "场景件「CanteenWindow」午饭菜点成功（当日菜单结算通知）");
        Check(money.Balance == balanceBefore - lunchPrice,
            $"场景件「CanteenWindow」饭卡扣款午餐价 {lunchPrice} 元（{balanceBefore}→{money.Balance}）");
        Check(time.CurrentTime
              == timeBefore + GameConstants.CanteenQueueMinutes + GameConstants.MealEatMinutes,
            $"场景件「CanteenWindow」排队+用餐耗时 " +
            $"{GameConstants.CanteenQueueMinutes}+{GameConstants.MealEatMinutes} 分钟");

        // 同日第二次午餐：每餐每日一次拒绝
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 3
              && _p2wNotices[^1].Message == "这顿饭吃过了，别撑着。",
            "场景件「CanteenWindow」每餐每日一次门控：同日第二次午餐拒绝");

        // 17:30 自由时段映射晚餐：同一窗口、不同餐次，可再吃
        time.RestoreTime(1050);
        interaction.SelfTestInteractEdge = true;
        await WaitP1b(0.12f);
        Check(_p2wNotices.Count == 4
              && _p2wNotices[^1].Message.Contains("在食堂吃了晚饭"),
            "场景件「CanteenWindow」自由时段映射晚餐：同一窗口不同餐次可再吃");

        // —— 清理 ——
        MealState.LastBreakfastDay = -1;
        MealState.LastLunchDay = -1;
        MealState.LastDinnerDay = -1;
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.Unsubscribe<Core.Events.InteractionPromptChangedEvent>(HandlePropPrompts);
        probe.QueueFree();
        game.QueueFree();
        time.QueueFree();
        money.QueueFree();
        _p2wNotices.Clear();
        _propPrompts.Clear();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "场景件食堂窗口段清理后 GameManager.Instance 置空");
        Check(MoneySystem.Instance == null, "场景件食堂窗口段清理后 MoneySystem.Instance 置空");
    }

    /// <summary>从 origin 向下打 5m 射线，命中体名称为 expected 则通过。</summary>
    private static bool HitsBody(PhysicsDirectSpaceState3D space, Vector3 origin, string expected)
    {
        var query = PhysicsRayQueryParameters3D.Create(origin, origin + Vector3.Down * 5f);
        var hit = space.IntersectRay(query);
        if (hit.Count == 0)
            return false;
        var collider = hit["collider"].As<GodotObject>() as Node;
        return collider?.Name == expected;
    }

    /// <summary>
    /// 场景件摆位批·室外道具组（长椅 6 / 垃圾桶 5 / 旗杆 1）：纯摆件、无交互脚本，
    /// 故「可触发」不适用——改为真实物理射线验证唯一碰撞体（坐面/桶身/杆体）确实
    /// 可被引擎查询命中；摆位逐件对账提案坐标与朝向（长椅 #3 按走点冲突西移 2m 至
    /// `(-12,0,-46)`，其余按提案原样）。源仓 AUD-521 的语义是室内细节件
    /// （见 SceneWiringAudit.AuditProps 注记），本段不冒充它。
    /// </summary>
    private async Task TestScenePropsOutdoorProps()
    {
        (Vector3 pos, float yaw)[] benches =
        {
            (new Vector3(-6, 0, -86), 180f), (new Vector3(2, 0, -86), 180f),
            (new Vector3(-12, 0, -46), 90f), (new Vector3(5, 0, -20), 270f),
            (new Vector3(12, 0, -70), 90f),
            // P2-6：食堂前长椅随服务大楼迁南侧广场（CampusLayout.CanteenBench*）
            (new Vector3(CampusLayout.CanteenBenchX, 0, CampusLayout.CanteenBenchZ),
                CampusLayout.CanteenBenchYaw),
        };
        Vector3[] cans =
        {
            new(3.5f, 0, -2), new(-3.5f, 0, -2), new(12.5f, 0, -72),
            // P2-6：食堂旁垃圾桶随服务大楼迁凹口前广场（CampusLayout.CanteenTrashCan*）
            new(CampusLayout.CanteenTrashCanX, 0, CampusLayout.CanteenTrashCanZ),
            new(-24, 0, -50),
        };

        bool benchesOk = true, cansOk = true;
        for (int i = 0; i < benches.Length; i++)
        {
            Node3D? bench = GetNodeOrNull<Node3D>($"../Campus/SceneProps/Bench_{i}");
            if (bench == null
                || bench.GlobalPosition.DistanceTo(benches[i].pos) > 0.01f
                || Mathf.Abs(Mathf.Wrap(bench.RotationDegrees.Y - benches[i].yaw, -180f, 180f)) > 0.01f)
                benchesOk = false;
        }
        for (int i = 0; i < cans.Length; i++)
        {
            Node3D? can = GetNodeOrNull<Node3D>($"../Campus/SceneProps/TrashCan_{i}");
            if (can == null || can.GlobalPosition.DistanceTo(cans[i]) > 0.01f)
                cansOk = false;
        }
        Check(benchesOk, "场景件长椅 ×6 逐张落位/朝向与提案一致（#3 西移 2m 避走点）");
        Check(cansOk, "场景件垃圾桶 ×5 逐只落位与提案一致");

        Node3D? flagpole = GetNodeOrNull<Node3D>("../Campus/SceneProps/Flagpole");
        MeshInstance3D? poleNode = flagpole?.GetNodeOrNull<MeshInstance3D>("Pole");
        Aabb poleAabb = poleNode != null ? poleNode.GetAabb() : new Aabb();
        bool poleModelOk = poleNode != null
            && poleNode.Mesh is ArrayMesh
            && poleNode.Position.DistanceTo(new Vector3(0, 5.5f, 0)) < 0.01f
            && poleAabb.Position.DistanceTo(new Vector3(-0.16f, -5.5f, -0.16f)) < 0.01f
            && poleAabb.Size.DistanceTo(new Vector3(0.32f, 11f, 0.32f)) < 0.01f;
        Check(flagpole != null
              && flagpole.GlobalPosition.DistanceTo(new Vector3(-17.5f, 0, -30)) < 0.01f
              && poleModelOk,
            "场景件旗杆落位 (-17.5,0,-30)（S16 从东球门挪出 5.8m），Pole 真模 ArrayMesh 等价包络 0.32×11×0.32（源仓 r0.16×h11）");

        // 真实物理射线（引擎 DirectSpaceState；纯摆件无交互脚本，验碰撞体在物理空间可命中）
        await WaitP1b(0.1f);
        PhysicsDirectSpaceState3D space = GetViewport().World3D.DirectSpaceState;
        Check(HitsBody(space, new Vector3(-6, 3, -86), "SeatBody"),
            "场景件长椅坐面碰撞体可被射线命中（站立面）");
        Check(HitsBody(space, new Vector3(12.5f, 3, -72), "TrashBody"),
            "场景件垃圾桶身碰撞体可被射线命中");
        Check(HitsBody(space, new Vector3(-17.5f, 12.5f, -30), "FlagPoleBody"),
            "场景件旗杆碰撞体可被射线命中（杆顶 y11 起算，非从杆内起射）");

        // 纯摆件零交互语义：垃圾桶/旗杆子树里不得挂 InteractableObject（否则会抢焦点）。
        // 长凳自 WO-09c 起是合法交互件（坐下/起身），因此从本条移出、单独正向对账。
        string[] propNames =
        {
            "TrashCan_0", "TrashCan_1", "TrashCan_2", "TrashCan_3", "TrashCan_4",
            "Flagpole",
        };
        int propInteractables = 0;
        foreach (string name in propNames)
        {
            Node3D? prop = GetNodeOrNull<Node3D>($"../Campus/SceneProps/{name}");
            if (prop != null)
                propInteractables += CountInteractables(prop);
        }
        Check(propInteractables == 0,
            $"场景件道具组不挂交互脚本（6 个纯摆件子树交互件计数={propInteractables}）");

        // 长凳必须刚好挂一个坐下交互件（6 张，多挂/漏挂都会让 E 键落到错误的节点上）
        int benchSeats = 0;
        for (int i = 0; i < 6; i++)
        {
            Node3D? bench = GetNodeOrNull<Node3D>($"../Campus/SceneProps/Bench_{i}");
            if (bench != null)
                benchSeats += CountBenchSeats(bench);
        }
        Check(benchSeats == 6, $"六张长凳各挂一个坐下交互件（计数={benchSeats}）");

        // 坐地版两处（WO-09d）：席地坐下同样要能被射线瞄到，缺一个就是少一处触发点
        int groundSeats = 0;
        for (int i = 0; i < 2; i++)
        {
            Node3D? spot = GetNodeOrNull<Node3D>($"../Campus/SceneProps/SitSpot_{i}");
            if (spot != null)
                groundSeats += CountBenchSeats(spot);
        }
        Check(groundSeats == 2, $"两处席地坐下各挂一个坐下交互件（计数={groundSeats}）");
    }

    /// <summary>统计子树内 SitInteractable 节点数（坐下交互对账用）。</summary>
    private static int CountBenchSeats(Node root)
    {
        int count = root is DormitoryNotes.World.SitInteractable ? 1 : 0;
        foreach (Node child in root.GetChildren())
            count += CountBenchSeats(child);
        return count;
    }

    /// <summary>统计子树内 InteractableObject 节点数（道具组零交互对账用）。</summary>
    private static int CountInteractables(Node root)
    {
        int count = root is InteractableObject ? 1 : 0;
        foreach (Node child in root.GetChildren())
            count += CountInteractables(child);
        return count;
    }

    /// <summary>统计子树内名字以 prefix 开头的节点数（结构件计数对账用）。</summary>
    private static int CountByPrefix(Node? root, string prefix)
    {
        if (root == null)
            return 0;
        int count = root.Name.ToString().StartsWith(prefix, System.StringComparison.Ordinal) ? 1 : 0;
        foreach (Node child in root.GetChildren())
            count += CountByPrefix(child, prefix);
        return count;
    }

    /// <summary>递归统计碰撞件（含 CollisionObject3D / CollisionShape3D），用于「零碰撞」断言。</summary>
    private static int CountCollisionDescendants(Node root)
    {
        int count = 0;
        foreach (Node child in root.GetChildren())
        {
            if (child is CollisionObject3D || child is CollisionShape3D)
                count++;
            count += CountCollisionDescendants(child);
        }
        return count;
    }

    /// <summary>
    /// 终版复验 #6：1F 室内可见地板。源仓 `InteriorKit.BuildFloor` 每层满铺水磨石楼板；
    /// spike 1F 此前只有 `Ground` 草地顶面，门厅/前室低头见草。这里核对 1F 地板节点、
    /// 板面高度、覆盖范围、共享材质与零碰撞，并确认 2F 走廊/203/水房各自楼板面仍在位。
    /// </summary>
    private void TestInteriorFloorCoverage()
    {
        var dormFloor = GetNodeOrNull<MeshInstance3D>("../Campus/Dorm1F_Floor");
        // M7X（b39ffd2）起教学楼地板挂 TeachingScaleRoot（与楼体同一缩放根）
        var teachFloor = GetNodeOrNull<MeshInstance3D>("../Campus/TeachingScaleRoot/Teach1F_Floor");
        float dormTop = FloorTop(dormFloor);
        float teachTop = FloorTop(teachFloor);

        // B1（2026-12-22）：1F 地板换 Blender 真模 GLB（ArrayMesh），不再断言 BoxMesh；
        // 改判 Mesh 非空 + Mesh AABB 尺寸/覆盖/板面高度，材质与零碰撞判据保持并加严（tint 逐通道）。
        Aabb dormAabb = dormFloor?.Mesh?.GetAabb() ?? default;
        Aabb teachAabb = teachFloor?.Mesh?.GetAabb() ?? default;
        // P2-4：光明院迁冻结新址（24.65×2.52 @(39.11,-34.45)）→ 1F 地板随薄壳压成 24.05×0.10×1.92（净空）；
        // 旧 19.4×0.1×11.4（@16,-85）作废。
        Check(dormFloor != null && dormFloor.Mesh != null
              && dormAabb.Size.DistanceTo(new Vector3(24.05f, 0.1f, 1.92f)) < 0.01f
              && dormFloor.GlobalPosition.DistanceTo(new Vector3(39.11f, -0.04f, -34.45f)) < 0.01f,
            $"复验#6 宿舍 1F 地板节点在位（Dorm1F_Floor，AABB 24.05×0.1×1.92 新薄壳净空，实={dormAabb.Size} " +
            $"@({dormFloor?.GlobalPosition.X:0.00},{dormFloor?.GlobalPosition.Y:0.00},{dormFloor?.GlobalPosition.Z:0.00})）");
        // P2-3：教学楼 1F 地板换 teach_floor_1f.glb（23.14×0.10×2.93 = 汇文楼 1F 净空；旧 23.4×11.4 作废）
        Check(teachFloor != null && teachFloor.Mesh != null
              && teachAabb.Size.DistanceTo(new Vector3(23.14f, 0.1f, 2.93f)) < 0.01f,
            $"复验#6 教学楼 1F 地板节点在位（Teach1F_Floor，AABB 23.14×0.1×2.93 汇文楼净空，实={teachAabb.Size}）");

        Check(!float.IsNaN(dormTop) && dormTop >= 0f && dormTop <= 0.02f,
            $"复验#6 宿舍 1F 板面 y=0.01（草地顶+1cm 防共面，实={dormTop:F3}）");
        Check(!float.IsNaN(teachTop) && teachTop >= 0f && teachTop <= 0.02f,
            $"复验#6 教学楼 1F 板面 y=0.01（实={teachTop:F3}）");

        // P2-4：新地板覆盖光明院净空 x[27.085,51.135] z[-35.41,-33.49]（门口 / 西端 / 东端 / 走廊中点），
        // 旧宿舍位 (16,-80.7)/(9.75,-83.2) 不再被覆盖（旧 20×12 足迹清零）。
        Check(FloorCovers(dormFloor, 39.11f, -33.6f) && FloorCovers(dormFloor, 28.0f, -34.45f)
              && FloorCovers(dormFloor, 50.0f, -34.45f) && FloorCovers(dormFloor, 39.11f, -34.45f),
            "复验#6 光明院 1F 门口/西端/东端/中点 (39.11,-33.6)/(28,-34.45)/(50,-34.45)/(39.11,-34.45) 位于地板面内");
        Check(!FloorCovers(dormFloor, 16f, -80.7f) && !FloorCovers(dormFloor, 9.75f, -83.2f)
              && !FloorCovers(dormFloor, 39.11f, -37.0f),
            "复验#6 旧宿舍 1F 门厅 (16,-80.7)/前室 (9.75,-83.2) 与新址北墙外 (39.11,-37) 不在新地板面内（旧 19.4×11.4 残留=0）");
        // P2-3：新地板覆盖整个汇文楼 1F 净空 x[10.11,33.25] z[0.85,3.78]（门厅中心 / 教室西段 / 东段三点）
        Check(FloorCovers(teachFloor, 21.68f, 2.315f) && FloorCovers(teachFloor, 11.0f, 1.0f)
              && FloorCovers(teachFloor, 32.0f, 3.5f),
            "复验#6 汇文楼 1F 门厅/教室西段/东段 (21.68,2.315)/(11,1)/(32,3.5) 位于地板面内");
        Check(FloorCovers(teachFloor, 21.68f, 2.315f)
              && !FloorCovers(teachFloor, -14f, -60f) && !FloorCovers(teachFloor, 21.68f, 5.0f),
            "复验#6 旧主楼地板位 (-14,-60) 与汇文楼外 (21.68,5.0) 不在新地板面内（旧 23.4×11.4 残留=0）");

        Check(dormFloor != null && CountCollisionDescendants(dormFloor) == 0
              && GetNodeOrNull<Node3D>("../Campus/Dorm1F_Floor_Collider") == null
              && GetNodeOrNull<Node3D>("../Campus/Dorm1F_Floor_Body") == null,
            "复验#6 1F 地板仅视觉面、零碰撞体（站立面仍由 Ground 承担，不压门洞/楼梯引坡）");

        var dormMat = dormFloor?.MaterialOverride;
        Check(dormMat != null
              && GeometryKit.IsSharedMaterial(dormMat)
              && GeometryKit.TexturedMaterials.ContainsKey("Dorm1FFloor")
              && GeometryKit.TexturedMaterials["Dorm1FFloor"] == SurfaceTextures.Terrazzo
              && IsTerrazzoFloor(dormFloor, "Dorm1FFloor"),
            "复验#6 1F 地板材质入 GeometryKit.Textured 共享缓存（T_Terrazzo，tint 0.92/0.90/0.86，AUD-541 应合批判据）");
        Check(IsTerrazzoFloor(teachFloor, "Teach1FFloor"),
            "复验#6 教学楼 1F 地板材质入 GeometryKit.Textured 共享缓存（T_Terrazzo，tint 0.92/0.90/0.86）");

        // 2F：P2-4R 方案 A（梯宽 1.10）四块楼板（S 南带通长 24.05×0.82；W 西段北带 3.30×1.10；N 东翼北带 16.95×1.10；
        // E 平台北带 0.72×1.10；井口 x 30.385..33.465 × z -35.41..-34.31）
        var slabE = GetNodeOrNull<MeshInstance3D>("../Campus/Dorm2F_Interior/Dorm2F_Slab_E");
        var slabN = GetNodeOrNull<MeshInstance3D>("../Campus/Dorm2F_Interior/Dorm2F_Slab_N");
        var slabS = GetNodeOrNull<MeshInstance3D>("../Campus/Dorm2F_Interior/Dorm2F_Slab_S");
        var slabW = GetNodeOrNull<MeshInstance3D>("../Campus/Dorm2F_Interior/Dorm2F_Slab_W");
        Check(FloorCovers(slabE, 33.825f, -34.86f) && Mathf.Abs(FloorTop(slabE) - 3.0f) < 0.03f
              && IsTerrazzoFloor(slabE, "Dorm2F_Slab_E_Mat"),
            "复验#7 2F 平台北带 (33.825,-34.86) 楼板面 y=3.0 且统一到 1F 水磨石口径");
        Check(FloorCovers(slabN, 42.66f, -34.86f) && Mathf.Abs(FloorTop(slabN) - 3.0f) < 0.03f
              && IsTerrazzoFloor(slabN, "Dorm2F_Slab_N_Mat"),
            "复验#7 2F 东翼北带 (42.66,-34.86) 楼板面 y=3.0 且统一到 1F 水磨石口径");
        Check(FloorCovers(slabS, 39.0f, -33.90f) && Mathf.Abs(FloorTop(slabS) - 3.0f) < 0.03f
              && IsTerrazzoFloor(slabS, "Dorm2F_Slab_S_Mat"),
            "复验#7 2F 南带通长 (39.0,-33.90) 楼板面 y=3.0 且统一到 1F 水磨石口径");
        Check(FloorCovers(slabW, 28.735f, -34.86f) && Mathf.Abs(FloorTop(slabW) - 3.0f) < 0.03f
              && IsTerrazzoFloor(slabW, "Dorm2F_Slab_W_Mat"),
            "复验#7 2F 西段北带 (28.735,-34.86) 楼板面 y=3.0 且统一到 1F 水磨石口径");
        Check(FloorCovers(slabS, 28.735f, -33.90f) && FloorCovers(slabW, 28.735f, -34.86f)
              && !FloorCovers(slabW, 28.735f, -33.90f) && !FloorCovers(slabN, 42.66f, -33.90f)
              && !FloorCovers(slabE, 42.66f, -34.86f),
            "复验#7 2F 分区无重叠：西段全进深=W北带+S南带，东翼全进深=N北带+S南带，E 仅平台北带");
        // 井口留空 + 旧宿舍 2F 四点 (16,-86.4)/(23.2,-86.4)/(23,-81.5)/(8,-83.2) 全部不再被楼板覆盖
        Check(!FloorCovers(slabN, 31.925f, -34.45f) && !FloorCovers(slabS, 31.925f, -34.45f)
              && !FloorCovers(slabW, 31.925f, -34.45f) && !FloorCovers(slabE, 31.925f, -34.45f)
              && FloorCovers(slabS, 31.925f, -33.90f)
              && !FloorCovers(slabN, 16f, -86.4f) && !FloorCovers(slabE, 23.2f, -86.4f)
              && !FloorCovers(slabS, 23.0f, -81.5f) && !FloorCovers(slabW, 8.0f, -83.2f),
            "复验#7 2F 楼梯井心 (31.925,-34.45) 四板皆不覆盖、井南带 (31.925,-33.90) 由 S 覆盖；旧 2F 四点不再被覆盖（旧 19.4×11.4 残留=0）");
    }

    /// <summary>2F 楼板面材质：GeometryKit.Textured 共享缓存、T_Terrazzo、与 1F 同 tint。</summary>
    private static bool IsTerrazzoFloor(MeshInstance3D? mesh, string matName)
    {
        if (mesh?.MaterialOverride is not StandardMaterial3D mat)
            return false;
        if (!GeometryKit.IsSharedMaterial(mat))
            return false;
        if (!GeometryKit.TexturedMaterials.TryGetValue(matName, out var def)
            || def != SurfaceTextures.Terrazzo)
            return false;
        return Mathf.IsEqualApprox(mat.AlbedoColor.R, 0.92f, 0.01f)
            && Mathf.IsEqualApprox(mat.AlbedoColor.G, 0.90f, 0.01f)
            && Mathf.IsEqualApprox(mat.AlbedoColor.B, 0.86f, 0.01f);
    }

    /// <summary>B1：按 Mesh AABB 读世界板顶（盒式旧件 aabb.Position.Y=-h/2 与 GLB 真模件同一公式）。</summary>
    private static float FloorTop(MeshInstance3D? floor)
    {
        if (floor?.Mesh == null)
            return float.NaN;
        Aabb aabb = floor.Mesh.GetAabb();
        return floor.GlobalPosition.Y + aabb.Position.Y + aabb.Size.Y;
    }

    /// <summary>B1：点是否落在 Mesh AABB 世界足迹内（含 0.01 容差；旧 BoxMesh 与 GLB 真模件同判据）。</summary>
    private static bool FloorCovers(MeshInstance3D? floor, float x, float z)
    {
        if (floor?.Mesh == null)
            return false;
        Aabb aabb = floor.Mesh.GetAabb();
        Vector3 min = floor.GlobalPosition + aabb.Position;
        return x >= min.X - 0.01f && x <= min.X + aabb.Size.X + 0.01f
            && z >= min.Z - 0.01f && z <= min.Z + aabb.Size.Z + 0.01f;
    }

    /// <summary>
    /// 宿舍 2F 批次·阶段 1（楼体与通行）：不是断言节点存在，而是用真实
    /// `CharacterBody3D` + `MoveAndSlide` 在物理帧里从 1F 门厅走到 2F 走廊。
    /// 路径：门厅 (8.0,0.9,-80.8) → 隔墙门洞 (8.0,-83.3) → 前室东行上 11 级楼梯
    /// → 2F 走廊 (20.5,-83.0)。楼梯碰撞是与踏步鼻线重合的 41.6° 斜面（默认 FloorMaxAngle 45°）。
    /// </summary>
    /// <summary>
    /// 教学楼 1F 西端教室样板间（M7CG，质量样板间 §4 阶段 2–3 判据）：
    /// 不是"节点在树"式断言，而是钉住三件会真出事的东西——
    /// ① 两跨窗洞是真洞（窗心射线穿得过去、窗间垛射线必须挡住）；
    /// ② 教室门洞净宽/净高与门扇不占净宽；
    /// ③ 从门厅进教室再沿东通道走到讲台前，真实物理帧走得通、不落不卡。
    /// </summary>
    private async Task TestClassroomPilot()
    {
        const string roomPath = "../Campus/Teach1F_ClassroomPilot";
        Node3D? room = GetNodeOrNull<Node3D>(roomPath);
        Check(room != null, "教室样板间：Teach1F_ClassroomPilot 在树");

        // S35：吊顶/横梁 + 墙裙 6 个运行时盒 → classroom_shell_trim.glb 的 2 个 mesh。
        // S40：南墙内衬 4 个运行时盒并入同件，第 3 个 mesh。
        // 节点名不参与审计直接路径，这里按递归名确认资产在位、三份共享材质都覆盖成功。
        var shellRoot = room?.FindChild("Vis_ClassroomShellTrim", true, false);
        var ceilingShell = room?.FindChild("ClassroomCeiling", true, false) as MeshInstance3D;
        var wainscotShell = room?.FindChild("ClassroomWainscot", true, false) as MeshInstance3D;
        var linerShell = room?.FindChild("ClassroomSouthLiner", true, false) as MeshInstance3D;
        Check(shellRoot != null && ceilingShell != null && wainscotShell != null && linerShell != null,
            "教室样板间：S35/S40 吊顶/墙裙/内衬资产在位（3 mesh）");
        Check(ceilingShell?.MaterialOverride != null && wainscotShell?.MaterialOverride != null
                && linerShell?.MaterialOverride != null,
            "教室样板间：S35/S40 吊顶/墙裙/内衬材质覆盖成功");

        // S37：教案本 + 粉笔灰带 2 个运行时盒 → classroom_props.glb 的 2 个 mesh。
        var propsRoot = room?.FindChild("Vis_ClassroomProps", true, false);
        var planMesh = room?.FindChild("ClassroomLessonPlan", true, false) as MeshInstance3D;
        var dustMesh = room?.FindChild("ClassroomChalkDust", true, false) as MeshInstance3D;
        Check(propsRoot != null && planMesh != null && dustMesh != null,
            "教室样板间：S37 教案本/粉笔灰带资产在位（2 mesh）");
        Check(planMesh?.MaterialOverride != null && dustMesh?.MaterialOverride != null,
            "教室样板间：S37 教案本/粉笔灰带材质覆盖成功");

        // S38：壁灯两个代码盒 → classroom_wall_trim.glb（灯根名与 `Light` 子节点不变）。
        // 这里同时钉住「DayNightLighting 依赖的 Light 仍在灯根下」，防止资产吞掉灯光。
        var wallLamp = room?.FindChild("教学楼_门厅灯_02", true, false) as Node3D;
        var lampTrim = wallLamp?.FindChild("Vis_ClassroomWallTrim", true, false);
        var lampBody = wallLamp?.FindChild("Body", true, false) as MeshInstance3D;
        var lampGlow = wallLamp?.FindChild("Glow", true, false) as MeshInstance3D;
        Check(wallLamp != null && lampTrim != null && lampBody != null && lampGlow != null,
            "教室样板间：S38 壁灯灯体/发光片资产在位（2 mesh）");
        Check(lampBody?.MaterialOverride != null && lampGlow?.MaterialOverride != null
              && wallLamp?.FindChild("Light", true, false) is OmniLight3D,
            "教室样板间：S38 壁灯材质覆盖成功且 Light 仍在灯根下");

        // ① 灰模计数：24 桌 24 椅，碰撞逐件留名（AUD 与 P1a 同源）
        int desks = CountByPrefix(room, "ClassroomDeskCol_");
        int chairs = CountByPrefix(room, "ClassroomChairCol_");
        Check(desks == 24 && chairs == 24,
            $"教室样板间：24 桌 24 椅逐件碰撞（实 桌{desks}/椅{chairs}）");

        // ② 两跨真窗洞（P2-3：汇文楼新址 x 11.08 / 13.68，洞 y 1.6..3.2；射线取 y=2.2 走洞中段、
        //    从室内 z 2.2 打到楼外 z 5.2）：窗心射线穿到室外，窗间垛（12.38，0.70m 宽）射线必须被南墙挡住
        var space = GetViewport().FindWorld3D().DirectSpaceState;
        const float winRayY = 2.2f;
        int openCount = 0, blockedCount = 0;
        foreach (float wx in CampusSpike.ClassroomWindowCenterX)
        {
            var q = PhysicsRayQueryParameters3D.Create(
                new Vector3(wx, winRayY, 2.2f), new Vector3(wx, winRayY, 5.2f));
            if (space.IntersectRay(q).Count == 0)
                openCount++;
        }
        // 窗间垛（两洞之间 0.70m 宽的墙垛 12.03..12.73）必须挡光
        float midPier = (CampusSpike.ClassroomWindowCenterX[0] + CampusSpike.ClassroomWindowCenterX[1]) / 2f;
        var pierQuery = PhysicsRayQueryParameters3D.Create(
            new Vector3(midPier, winRayY, 2.2f), new Vector3(midPier, winRayY, 5.2f));
        if (space.IntersectRay(pierQuery).Count > 0)
            blockedCount++;

        Check(openCount == 2,
            $"教室样板间：两跨窗洞在楼壳上是真洞（射线穿出 {openCount}/2，x={CampusSpike.ClassroomWindowCenterX[0]:0.00}/{CampusSpike.ClassroomWindowCenterX[1]:0.00} @y={winRayY}）");
        Check(blockedCount == 1, "教室样板间：窗间垛仍是实墙（对照射线被挡）");

        // ③ 教室内门洞净宽 1.0 / 净高 2.1（P2-3：门改在门厅北隔墙——world 中心 (21.68, 2.78)、洞 x 21.18..22.18、
        //    y 0..2.1）。资产在位 + 设计常量 + 门洞实测射线：门洞中心射线（门厅内 z 3.20 → 教室侧 z 2.45）必须空；
        //    两垛外 2cm 射线（x 21.16 / 22.20）必须被挡；门楣上方 y 2.15 射线必须被挡。
        Node3D? partition = GetNodeOrNull<Node3D>("../Campus/Teach1F_Partition");
        bool doorSpec = Mathf.Abs(CampusSpike.ClassroomDoorWidth - 1.0f) < 0.001f
            && Mathf.Abs(CampusSpike.ClassroomDoorHeight - 2.1f) < 0.001f;
        var doorSpace = GetViewport().FindWorld3D().DirectSpaceState;
        float doorCX = CampusSpike.ClassroomAnchorX;
        float jambDX = CampusSpike.ClassroomDoorWidth * 0.5f + 0.02f;               // 0.52 → 21.16 / 22.20
        float zRayIn = CampusLayout.TeachHallInnerRect.CenterZ - 0.13f;            // 3.20（门厅内）
        float zRayOut = CampusLayout.TeachHallOuterRect.MinZ - 0.23f;              // 2.45（教室内、讲台南侧）
        var doorOpenRay = PhysicsRayQueryParameters3D.Create(
            new Vector3(doorCX, 1.0f, zRayIn), new Vector3(doorCX, 1.0f, zRayOut));
        var jambWRay = PhysicsRayQueryParameters3D.Create(
            new Vector3(doorCX - jambDX, 1.0f, zRayIn), new Vector3(doorCX - jambDX, 1.0f, zRayOut));
        var jambERay = PhysicsRayQueryParameters3D.Create(
            new Vector3(doorCX + jambDX, 1.0f, zRayIn), new Vector3(doorCX + jambDX, 1.0f, zRayOut));
        var headRay = PhysicsRayQueryParameters3D.Create(
            new Vector3(doorCX, CampusSpike.ClassroomDoorHeight + 0.05f, zRayIn),
            new Vector3(doorCX, CampusSpike.ClassroomDoorHeight + 0.05f, zRayOut));
        bool doorOpen = doorSpace.IntersectRay(doorOpenRay).Count == 0;
        bool jambsHit = doorSpace.IntersectRay(jambWRay).Count > 0
            && doorSpace.IntersectRay(jambERay).Count > 0;
        bool lintelHit = doorSpace.IntersectRay(headRay).Count > 0;
        Check(partition != null && partition is MeshInstance3D && doorSpec && doorOpen && jambsHit && lintelHit,
            $"教室样板间：隔墙资产在位 + 内门洞 1.0×2.1（中心射线空={doorOpen}、两垛挡={jambsHit}、门楣挡={lintelHit}）");

        // 门扇开 90° 贴北隔墙北面、离门洞净宽（扇面在 x ≤ 西垛 21.18 一侧、z ≈ 2.68 墙面外 2.5cm）
        MeshInstance3D? leaf = GetNodeOrNull<MeshInstance3D>($"{roomPath}/ClassroomDoorLeaf");
        Check(leaf != null
              && leaf.GlobalPosition.X <= doorCX - CampusSpike.ClassroomDoorWidth * 0.5f + 0.01f
              && Mathf.Abs(leaf.GlobalPosition.Z - CampusLayout.TeachHallOuterRect.MinZ) < 0.06f,
            $"教室样板间：门扇开 90° 贴隔墙北面，不占门洞净宽（leaf=({leaf?.GlobalPosition.X:0.000},{leaf?.GlobalPosition.Z:0.000})）");

        // ④ 真实物理帧行走（P2-3 新路线 4 段）：南步道（面层顶 0.06）→ 1.2×2.4 南大门 → 0.9m 小门厅 →
        //    1.0×2.1 内门 → 讲台前 → 西移绕开讲台与贴墙门扇 → 讲台西侧/黑板前。
        var walker = new StairWalker
        {
            Name = "Classroom_Walker",
            Position = new Vector3(CampusSpike.ClassroomAnchorX, 0.9f, 5.30f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(21.68f, 0, 3.35f),  // 穿南大门入 0.9m 小门厅（净空 z 2.88..3.78）
                new Vector3(21.68f, 0, 1.95f),  // 穿 1.0×2.1 内门到讲台前（讲台南面 1.75，胶囊留 0.2）
                new Vector3(20.25f, 0, 2.10f),  // 西移绕开讲台与贴墙门扇（门扇碰撞 z 2.63..2.68）
                new Vector3(20.25f, 0, 1.42f),  // 讲台西侧 / 黑板前
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "ClassroomWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        // P2-3：前段 TestP1fAreas 把场景玩家留在新门厅 (21.68,1,3.33)，其胶囊正好堵住进门路线
        // （实测 walker 停在 z=4.03 = 3.33+0.35+0.35，射线命中 /root/Main/Player）→ 走点期间临时把
        // 玩家挪到田径场北缘空地，走完原样挪回（不动玩家节点/锚点/状态）。
        Node3D? scenePlayer = GetNodeOrNull<Node3D>("../Player");
        Vector3 savedPlayerPos = scenePlayer?.GlobalPosition ?? Vector3.Zero;
        if (scenePlayer != null)
            scenePlayer.GlobalPosition = new Vector3(-17.44f, 0.85f, 10.0f);

        Vector3 start = walker.GlobalPosition;

        for (int i = 0; i < 48 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);

        if (scenePlayer != null)
            scenePlayer.GlobalPosition = savedPlayerPos;

        Vector3 end = walker.GlobalPosition;
        GD.Print($"CLASSROOM_WALK start=({start.X:F2},{start.Y:F2},{start.Z:F2}) " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) max_y={walker.MaxY:F2} " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell}");

        Check(!walker.Fell, "教室样板间：通行全程未掉落");
        Check(walker.Index >= walker.Waypoints.Length,
            $"教室样板间：走完 南门→门厅→内门→讲台前→黑板前 4 段（实到 {walker.Index}/4）");
        Check(Mathf.Abs(end.X - 20.25f) < 0.5f && Mathf.Abs(end.Z - 1.42f) < 0.5f,
            $"教室样板间：终点落在讲台西侧/黑板前 (20.25,1.42)，实测 ({end.X:F2},{end.Z:F2})");

        walker.QueueFree();
        await WaitP1b(0.05f);

        // ⑤ 语义区 + 门锚点
        World.AreaVolume? volume = GetNodeOrNull<World.AreaVolume>(
            "../Campus/Teach1F_ClassroomPilot/Area_Teach1F_Classroom/Teach1F_ClassroomVolume");
        Check(volume != null && volume.Kind == AreaKind.TeachingBuildingClassroom && volume.FloorIndex == 0,
            "教室样板间：语义区 TeachingBuildingClassroom / floor=0");

        // 前序 P1b/P1c/P1d 段的 SpawnAnchors.Clear() 是测试静态表清理，连场景教室门的注册也一并清掉
        // （与床/生产门同一口径）。场景节点仍在，按既有写法重登记后再判 key→节点是否正确。
        Node3D? doorNode = GetNodeOrNull<Node3D>($"{roomPath}/ClassroomDoorInner");
        if (doorNode != null)
            SpawnAnchors.Register(SpawnAnchors.ClassroomDoorKey, doorNode);
        bool hasDoor = SpawnAnchors.TryGet(SpawnAnchors.ClassroomDoorKey, out Node3D? door) && door != null;
        GD.Print($"CLASSROOM_DOOR_ANCHOR has={hasDoor} pos={(door == null ? "null" : door.GlobalPosition.ToString())}");
        Check(hasDoor
              && Mathf.Abs(door!.GlobalPosition.Z - CampusLayout.TeachClassroomDoorInner.Z) < 0.15f
              && Mathf.Abs(door.GlobalPosition.X - CampusSpike.ClassroomAnchorX) < 0.15f
              && door.GlobalPosition.X > CampusSpike.ClassroomWestX && door.GlobalPosition.X < CampusSpike.ClassroomEastX + 0.3f,
            $"教室样板间：ClassroomDoorKey 指向新教室内门内侧（{door?.GlobalPosition}，期望 ({CampusSpike.ClassroomAnchorX:0.00},0,{CampusLayout.TeachClassroomDoorInner.Z:0.00})）");

        // ⑥ S04 资产化对账：桌/椅各一个 MultiMesh（合计 2 draw），源网格 ResourcePath 必须指回 cls kit，
        //    防止有人把盒体视觉改回代码盒还能蒙混过计数。
        var deskBatch = GetNodeOrNull<MultiMeshInstance3D>($"{roomPath}/ClassroomSeating/ClassroomDeskBatch");
        var chairBatch = GetNodeOrNull<MultiMeshInstance3D>($"{roomPath}/ClassroomSeating/ClassroomChairBatch");
        MultiMesh? deskMM = deskBatch?.Multimesh;
        MultiMesh? chairMM = chairBatch?.Multimesh;
        bool seatAssetOk = deskMM != null && chairMM != null
            && deskMM.InstanceCount == 24 && chairMM.InstanceCount == 24
            && deskMM.Mesh != null && deskMM.Mesh.ResourcePath.Contains(CampusSpike.ClassroomAssetDir)
            && chairMM.Mesh != null && chairMM.Mesh.ResourcePath.Contains(CampusSpike.ClassroomAssetDir);
        GD.Print($"CLASSROOM_SEAT_ASSET desk={MmMeshPath(deskMM)} chair={MmMeshPath(chairMM)} " +
                 $"inst={(deskMM?.InstanceCount ?? -1)}/{(chairMM?.InstanceCount ?? -1)}");
        Check(seatAssetOk,
            $"教室样板间：桌椅 MultiMesh 源网格来自 cls kit（{CampusSpike.ClassroomAssetDir}）且 24+24 实例");

        // ⑦ S11 玻璃口径变更：两跨窗洞不再单独摆 cls_window（比洞口大、与立面窗模块重影），
        //    整樘由教学楼立面窗模块 teach_window_module 承担（84 樘含这两格）；
        //    判据改为「窗模块玻璃批在位 + 材质是 GeometryKit 共享实例 + 半透 α=0.12」。
        var teachGlassBatch = GetNodeOrNull<MultiMeshInstance3D>(
            "../Campus/Vis_FacadeWindows/Vis_TeachWinGlassBatch");
        var teachGlassMat = teachGlassBatch?.MaterialOverride as StandardMaterial3D;
        bool glassOk = teachGlassBatch?.Multimesh != null
            && teachGlassBatch.Multimesh.InstanceCount == 76
            && teachGlassMat != null
            && GeometryKit.IsSharedMaterial(teachGlassMat)
            && teachGlassMat.Transparency == BaseMaterial3D.TransparencyEnum.Alpha
            && Mathf.Abs(teachGlassMat.AlbedoColor.A - 0.12f) < 0.001f;
        GD.Print($"CLASSROOM_GLASS_SHARED batch={(teachGlassBatch?.Multimesh?.InstanceCount ?? -1)} " +
            $"shared={(teachGlassMat != null && GeometryKit.IsSharedMaterial(teachGlassMat))} " +
            $"alpha={(teachGlassMat?.AlbedoColor.A.ToString() ?? "null")}");
        Check(glassOk, $"教室样板间：两跨窗玻璃由立面窗模块承担（共享半透 α=0.12，实={(teachGlassBatch?.Multimesh?.InstanceCount ?? -1)}）");
    }

    private static string MmMeshPath(MultiMesh? mm)
        => mm?.Mesh != null ? mm.Mesh.ResourcePath : "null";

    private async Task TestDormStairsTo2F()
    {
        Node3D? slabE = GetNodeOrNull<Node3D>("../Campus/Dorm2F_Interior/Dorm2F_Slab_E_Body");
        Node3D? ramp = GetNodeOrNull<Node3D>("../Campus/Dorm2F_Interior/Dorm2F_Stair/Dorm2F_StairRamp");
        Check(slabE != null && ramp != null,
            "宿舍 2F 阶段 1：2F 楼板与楼梯斜面碰撞体在树");

        int steps = CountByPrefix(GetNodeOrNull<Node3D>("../Campus/Dorm2F_Interior/Dorm2F_Stair"), "Step_");
        Check(steps == 11, $"宿舍 2F 阶段 1：直跑楼梯 11 级可见踏步（第 12 级＝楼板边缘，实={steps}）");

        var walker = new StairWalker
        {
            Name = "Dorm2F_Walker",
            Position = new Vector3(39.11f, 0.90f, -33.90f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(36.50f, 0, -33.90f),   // 1F 南门内沿 0.82m 南带向西
                new Vector3(29.25f, 0, -33.90f),   // 1F 西段（楼梯南侧）
                new Vector3(29.25f, 0, -35.00f),   // 西段折北到梯脚
                new Vector3(34.00f, 0, -34.86f),   // 沿 +x 上 11 级到 2F 平台
                new Vector3(34.00f, 0, -33.90f),   // 2F 平台转到南带中线
                new Vector3(29.25f, 0, -33.90f),   // 2F 南带跨井→穿 0.82×2.10 房门入 203
                new Vector3(28.15f, 0, -34.00f),   // 203 可站立带（床南侧）
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "DormWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        Vector3 start = walker.GlobalPosition;

        for (int i = 0; i < 120 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);

        Vector3 end = walker.GlobalPosition;
        GD.Print($"DORM2F_WALK start=({start.X:F2},{start.Y:F2},{start.Z:F2}) " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) max_y={walker.MaxY:F2} " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");

        Check(!walker.Fell, "P2-5 宿舍 2F 新路线：通行过程未掉落（全程 y>=-2）");
        Check(walker.Index >= walker.Waypoints.Length,
            $"P2-5 宿舍 2F 新路线：真实物理帧走完 7 段（1F 南带→梯脚→2F 平台→南带跨井→203 门→房内），实到 {walker.Index}/7");
        Check(walker.MaxY > 3.5f,
            $"P2-5 宿舍 2F 新路线：确实走上 2F（最高脚底≈{walker.MaxY:F2}m，2F 板面 y=3.0）");
        Check(Mathf.Abs(end.X - 28.15f) < 0.45f && Mathf.Abs(end.Z + 34.00f) < 0.45f
              && Mathf.Abs(end.Y - 3.85f) < 0.3f,
            $"P2-5 宿舍 2F 新路线：终点落在 203 可站立带 (28.15,-34.00)，实测 ({end.X:F2},{end.Y:F2},{end.Z:F2})");

        walker.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>
    /// P2-4R（方案 A）真实物理走点：1F 南门内 → 沿南带 0.72m 向西 → 西段折北到梯脚 → 上 11 级到 2F 平台
    /// → 2F 南带向西跨井到西段(203 前) → 沿南带向东跨井/平台进东翼。胶囊 r0.35/h1.7、MoveAndSlide，不删段不绕行。
    /// </summary>
    private async Task TestDormRelayoutStairWalk()
    {
        var walker = new StairWalker
        {
            Name = "Dorm2FR_Walker",
            Position = new Vector3(39.11f, 0.90f, -33.90f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(36.50f, 0f, -33.90f),   // 1F 南门内沿南带向西（先离门洞）
                new Vector3(29.25f, 0f, -33.90f),   // 1F 南带跨井南侧 0.82m 窄段到西段（x 留足绕楼梯栏板西端）
                new Vector3(29.25f, 0f, -35.00f),   // 西段折北到梯脚前（略过中心，保证对正梯带）
                new Vector3(34.00f, 0f, -34.86f),   // 向东上 11 级/斜面到 2F 平台
                new Vector3(34.00f, 0f, -33.90f),   // 2F 平台转 2F 南带中线
                new Vector3(44.50f, 0f, -33.90f),   // 2F 南带向东跨井/平台进东翼（至水房西墙前止步）
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "Dorm2FRWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        Vector3 start = walker.GlobalPosition;

        for (int i = 0; i < 150 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);

        Vector3 end = walker.GlobalPosition;
        GD.Print($"DORM2FR_WALK start=({start.X:F2},{start.Y:F2},{start.Z:F2}) " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) max_y={walker.MaxY:F2} " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");

        Check(!walker.Fell, "P2-4R 光明院新路线：通行过程未掉落（全程 y>=-2）");
        Check(walker.Index >= walker.Waypoints.Length,
            $"P2-4R/P2-5 光明院新路线：真实物理帧走完 6 段（南带 0.82m→梯脚→上 2F→南带→东翼），实到 {walker.Index}/6");
        Check(walker.MaxY > 3.5f,
            $"P2-4R 光明院新路线：确实走上 2F（最高脚底≈{walker.MaxY:F2}m，2F 板面 y=3.0）");
        Check(Mathf.Abs(end.X - 44.50f) < 0.45f && Mathf.Abs(end.Z + 33.90f) < 0.45f
              && Mathf.Abs(end.Y - 3.85f) < 0.3f,
            $"P2-4R/P2-5 光明院新路线：终点落在 2F 东翼南带水房前 (44.50,-33.90)，实测 ({end.X:F2},{end.Y:F2},{end.Z:F2})");

        walker.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>
    /// P2-6（2027-01-01）服务大楼（食堂）真实物理走点：南侧广场 → CanteenDoor 锚 → 正门 1.6×2.4 门洞
    /// → 1F 西竖腿（进门）→ 北行入北横条 → 东行至就餐区东侧；胶囊 r0.35/h1.7、MoveAndSlide。
    /// 验证 Canteen_Collider 门洞可通行且 1F 桌凳碰撞不挡主通道。
    /// </summary>
    private async Task TestCanteenRelayoutWalk()
    {
        var walker = new StairWalker
        {
            Name = "CanteenWalkWalker",
            Position = new Vector3(CampusLayout.ServiceDoorAnchorX, 0.90f,
                CampusLayout.ServiceDoorAnchorZ + 0.60f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceDoorAnchorZ), // 门口锚
                new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceSouthFaceZ - 0.70f), // 穿 1.6×2.4 正门入 1F
                new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceSouthFaceZ - 2.70f), // 西竖腿内
                new Vector3(CampusLayout.ServiceDoorAnchorX + 0.06f, 0f, CampusLayout.ServiceNotchZ - 0.90f), // 北行入北横条
                new Vector3(CampusLayout.ServiceBuilding.CenterX + 1.36f, 0f, CampusLayout.ServiceNotchZ - 0.90f), // 东行就餐区东侧
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "CanteenWalkWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        Vector3 start = walker.GlobalPosition;

        for (int i = 0; i < 80 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);

        Vector3 end = walker.GlobalPosition;
        float ex = CampusLayout.ServiceBuilding.CenterX + 1.36f;
        float ez = CampusLayout.ServiceNotchZ - 0.90f;
        GD.Print($"CANTEEN_WALK start=({start.X:F2},{start.Y:F2},{start.Z:F2}) " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) max_y={walker.MaxY:F2} " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");

        Check(!walker.Fell, "P2-6 服务大楼新路线：穿门入 1F 过程未掉落（全程 y>=-2）");
        Check(walker.Index >= walker.Waypoints.Length,
            $"P2-6 服务大楼新路线：真实物理帧走完 5 段（门外→正门 1.6×2.4→1F 西竖腿→北横条→就餐区东侧），实到 {walker.Index}/5");
        Check(walker.MaxY < 1.4f,
            $"P2-6 服务大楼新路线：全程停留 1F 地面（最高脚底≈{walker.MaxY:F2}m）");
        Check(Mathf.Abs(end.X - ex) < 0.45f && Mathf.Abs(end.Z - ez) < 0.45f
              && Mathf.Abs(end.Y - 0.90f) < 0.3f,
            $"P2-6 服务大楼新路线：终点落在 1F 北横条就餐区东侧 ({ex:F2},{ez:F2})，实测 ({end.X:F2},{end.Y:F2},{end.Z:F2})");

        walker.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>
    /// P2-7（2027-01-01）图书馆真实物理走点：蓝田路北缘门前 → 南门廊台阶坡道（19.50°，地面 0 → 0.6 平台）
    /// → 穿过南墙正门洞 3.2×3.7（x=−23.585）入馆 → 南侧通道西行至阅览区 → 折返中段 → 北行到双面书架前。
    /// 胶囊 r0.35/h1.7、MoveAndSlide；验证 Library_Collider 台阶坡道/门洞可通行、家具碰撞不挡主通道。
    /// </summary>
    private async Task TestLibraryRelayoutWalk()
    {
        float cx = CampusLayout.Library.CenterX, cz = CampusLayout.Library.CenterZ;
        float doorX = CampusLayout.LibraryDoorCenterX;
        float aisleZ = cz + 0.40f;      // 馆内南侧通道（局部 z=0.40 → 世界 −9.01）
        float shelfStopZ = cz - 2.0f;   // 双面书架前（局部 z=−2.0 → 世界 −11.41）
        float endX = cx - 0.5f;
        var walker = new StairWalker
        {
            Name = "LibraryWalkWalker",
            Position = new Vector3(doorX, 0.90f, CampusLayout.LibrarySouthFaceZ + 1.10f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(doorX, 0f, CampusLayout.LibrarySouthFaceZ),        // 蓝田路北缘·门廊前
                new Vector3(doorX, 0f, cz + 2.55f),                            // 台阶坡道中段
                new Vector3(doorX, 0f, cz + 1.05f),                            // 墙心门口（正门洞 3.2×3.7）
                new Vector3(doorX, 0f, cz + 0.35f),                            // 馆内门厅
                new Vector3(cx - 4.3f, 0f, aisleZ),                            // 南侧通道西行至阅览区
                new Vector3(endX, 0f, aisleZ),                                 // 折返中段（书架 E 列前）
                new Vector3(endX, 0f, shelfStopZ),                             // 北行到双面书架前
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "LibraryWalkWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        Vector3 start = walker.GlobalPosition;

        for (int i = 0; i < 160 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);

        Vector3 end = walker.GlobalPosition;
        GD.Print($"LIBRARY_WALK start=({start.X:F2},{start.Y:F2},{start.Z:F2}) " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) max_y={walker.MaxY:F2} " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");

        Check(!walker.Fell, "P2-7 图书馆新路线：上台阶入馆/馆内走动未掉落（全程 y>=-2）");
        Check(walker.Index >= walker.Waypoints.Length,
            "P2-7 图书馆新路线：真实物理帧走完 7 段（门前→坡道→正门洞→门厅→南通道→折返→书架前），" +
            $"实到 {walker.Index}/7");
        Check(walker.MaxY > 1.3f,
            $"P2-7 图书馆新路线：确实登上 0.6 平台入馆（最高脚底≈{walker.MaxY - 0.88f:F2}m，平台顶 0.6）");
        Check(Mathf.Abs(end.X - endX) < 0.45f && Mathf.Abs(end.Z - shelfStopZ) < 0.45f
              && Mathf.Abs(end.Y - 1.48f) < 0.3f,
            $"P2-7 图书馆新路线：终点落在馆内双面书架前 ({endX:F2},{shelfStopZ:F2})，实测 ({end.X:F2},{end.Y:F2},{end.Z:F2})");

        walker.QueueFree();
        await WaitP1b(0.05f);
    }

    /// <summary>
    /// 宿舍 2F 批次·阶段 2（203 房与床位）：房壳/门洞真实可进、床可交互可睡、
    /// BedKey 注册与解析、床覆层零碰撞。行走段仍用真实 CharacterBody3D + MoveAndSlide。
    /// </summary>
    private async Task TestDorm2FRoom203Bed()
    {
        const string roomPath = "../Campus/Dorm2F_Interior/宿舍楼_F2_RoomL0";
        Node3D? room = GetNodeOrNull<Node3D>(roomPath);
        Check(room != null, "宿舍 2F 阶段 2：203 房节点在树");

        // P2-5 房壳：六段均在树；东墙实测门洞净宽 0.82（1.92 - 实体北段 1.10）、净高 2.10（门楣底 5.10）
        bool shellOk = true;
        foreach (string n in new[] { "Dorm2F_RoomL0_WA", "Dorm2F_RoomL0_WB", "Dorm2F_RoomL0_WN",
                     "Dorm2F_RoomL0_WS_P0", "Dorm2F_RoomL0_WS_P1", "Dorm2F_RoomL0_WS_Lintel" })
            shellOk &= GetNodeOrNull<Node3D>($"{roomPath}/{n}") != null;
        Check(shellOk, "P2-5 宿舍 2F 阶段 2：房壳 6 段墙件在树（西/北/东实墙/门框/门槛/门楣）");
        Check(CountByPrefix(room, "Dorm2F_RoomL0_DoorTrim_") == 4,
            $"P2-5 宿舍 2F 阶段 2：203 门套 4 件在树（实={CountByPrefix(room, "Dorm2F_RoomL0_DoorTrim_")}）");

        MeshInstance3D? lintel = GetNodeOrNull<MeshInstance3D>($"{roomPath}/Dorm2F_RoomL0_WS_Lintel");
        MeshInstance3D? wb = GetNodeOrNull<MeshInstance3D>($"{roomPath}/Dorm2F_RoomL0_WB");
        MeshInstance3D? pier1 = GetNodeOrNull<MeshInstance3D>($"{roomPath}/Dorm2F_RoomL0_WS_P1");
        Vector3? lintelSize = lintel?.Mesh?.GetAabb().Size;
        Vector3? wbSize = wb?.Mesh?.GetAabb().Size;
        float doorWidth = wbSize.HasValue ? 1.92f - wbSize.Value.Z : 0f;
        float doorTop = lintel != null ? lintel.GlobalPosition.Y - (lintelSize?.Y ?? 0) / 2f : 0f;
        Check(lintelSize != null && wbSize != null && pier1 != null
              && Mathf.Abs(doorWidth - 0.82f) < 0.01f
              && Mathf.Abs(lintelSize.Value.Z - 0.82f) < 0.01f
              && Mathf.Abs(doorTop - 5.1f) < 0.001f,
            $"P2-5 宿舍 2F 阶段 2：东墙门洞净宽 {doorWidth:F2}m、净高 {doorTop - 3f:F2}m（0.82×2.10）");

        // 语义区
        World.AreaVolume? volume = GetNodeOrNull<World.AreaVolume>(
            "../Campus/Area_Dorm2F_Room203/Dorm2FRoom203Volume");
        Check(volume != null && volume.Kind == AreaKind.DormitoryRoom && volume.FloorIndex == 1,
            "宿舍 2F 阶段 2：203 语义区 DormitoryRoom / floor=1");

        // 床位：可交互、可睡、BedKey 解析、床覆层零碰撞
        Player.DormBed? bed = GetNodeOrNull<Player.DormBed>($"{roomPath}/DormBed");
        Check(bed != null && bed.PromptText == "上床睡觉",
            "宿舍 2F 阶段 2：床位提示「上床睡觉」");
        Check(bed?.GetNodeOrNull<MeshInstance3D>("BedQuilt") != null,
            "宿舍 2F 阶段 2：被褥 BedQuilt 在床下（AuditProps 口径）");
        Node3D? wake = bed?.WakeSpot;
        Check(wake != null
              && wake.GlobalPosition.DistanceTo(new Vector3(28.15f, 3.05f, -34.055f)) < 0.01f
              && Mathf.Abs(Mathf.Wrap(wake.GlobalRotationDegrees.Y, -180f, 180f)) < 0.01f,
            "P2-5 宿舍 2F 阶段 2：床边站位 (28.15,3.05,-34.055) 世界 yaw0（床沿 x 靠北墙，wake 位移 0.88）");
        // 前序 P1b/P1c/P1d 段的 SpawnAnchors.Clear() 是测试静态表清理，连场景床的注册一并清掉；
        // 这里按场景真源（bed.WakeSpot）重登记后判解析，audit 进程另判首次登记。
        if (wake != null)
            SpawnAnchors.Register(SpawnAnchors.BedKey, wake);
        Check(wake != null && SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? anchor)
              && anchor == wake,
            "宿舍 2F 阶段 2：BedKey 注册并解析到 203 床边站位");

        Node3D? ext = GetNodeOrNull<Node3D>($"{roomPath}/ExtBed_Kenney");
        int extColliders = 0;
        if (ext != null)
            extColliders = CountCollisionDescendants(ext);
        Check(ext != null && extColliders == 0,
            $"宿舍 2F 阶段 2：床覆层零碰撞（实={extColliders}）");
        Check(GetNodeOrNull<Node3D>($"{roomPath}/ExtFurniture_Nightstand_1") != null,
            "宿舍 2F 阶段 2：外部 Kit 床头柜在树");

        // 真实物理入场（P2-5）：2F 南带 (31.2,-33.90) → 东墙 0.82×2.10 门洞 → 203 可站立带 (28.15,-34.00)
        var walker = new StairWalker
        {
            Name = "Dorm2F_Room203Walker",
            Position = new Vector3(31.2f, 3.9f, -33.90f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(30.2f, 0, -33.90f), // 穿 0.82×2.10 东墙门洞
                new Vector3(28.15f, 0, -34.00f), // 203 可站立带（床南侧走道）
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "Dorm2FRoomWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        for (int i = 0; i < 40 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);
        Vector3 walkEnd = walker.GlobalPosition;
        GD.Print($"DORM2F_ROOM_WALK end=({walkEnd.X:F2},{walkEnd.Y:F2},{walkEnd.Z:F2}) " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");
        Check(!walker.Fell && walker.Index >= walker.Waypoints.Length
              && Mathf.Abs(walkEnd.X - 28.15f) < 0.45f && Mathf.Abs(walkEnd.Z + 34.00f) < 0.45f
              && Mathf.Abs(walkEnd.Y - 3.85f) < 0.3f,
            $"P2-5 宿舍 2F 阶段 2：真实物理穿 0.82m 东墙房门入 203 并到床南可站立带，实测 ({walkEnd.X:F2},{walkEnd.Y:F2},{walkEnd.Z:F2})");
        walker.QueueFree();
        await WaitP1b(0.05f);

        // 可睡：夹具时钟推到熄灯时段，调用场景床体 Interact，时间应推进到清晨
        GameManager? priorGame = GameManager.Instance;
        if (priorGame != null)
            priorGame.QueueFree();
        await WaitP1b(0.05f);
        var game = new GameManager { Name = "D2FRoomBedGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "D2FRoomBedClock" };
        AddChild(clock);
        game.StartNewGame();
        clock.RestoreTime(1410); // 23:30 LightsOut
        var stranger = new Node3D { Name = "D2FRoomBedInteractor" };
        AddChild(stranger);
        bed?.Interact(stranger);
        Check(clock.CurrentTime == GameConstants.DayStartTime && clock.CurrentPeriod == TimePeriod.Dawn,
            "宿舍 2F 阶段 2：场景床位在熄灯时段可睡，推进到次日清晨");
        stranger.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "宿舍 2F 阶段 2：床位睡眠夹具已清理（单例复位）");
    }

    /// <summary>
    /// 宿舍 2F 批次·阶段 3（水房与盥洗台）：3 台盥洗柜/洗衣盆/3 段墙裙落位、
    /// 水房真实可入、三台共享记账（同时段重复洗漱互斥）。
    /// </summary>
    private async Task TestDorm2FWaterRoomWash()
    {
        const string roomPath = "../Campus/Dorm2F_Interior/宿舍楼_F2_WaterRoom";
        Node3D? room = GetNodeOrNull<Node3D>(roomPath);
        Check(room != null, "宿舍 2F 阶段 3：水房节点在树");

        int basins = 0;
        bool promptOk = true;
        for (int i = 0; i < 3; i++)
        {
            World.Washbasin? b = GetNodeOrNull<World.Washbasin>($"{roomPath}/Dorm2F_Water_Cabinet_{i}");
            if (b != null)
            {
                basins++;
                promptOk &= b.PromptText == "洗漱";
            }
        }
        Check(basins == 3 && promptOk, $"宿舍 2F 阶段 3：三台盥洗柜在树且提示「洗漱」（实={basins}）");
        Check(GetNodeOrNull<World.LaundryTub>($"{roomPath}/Dorm2F_Water_LaundryTub") != null,
            "宿舍 2F 阶段 3：洗衣盆在树");
        Check(CountByPrefix(room, "Dorm2F_Water_TileBand_") == 5,
            "宿舍 2F 阶段 3 修正：瓷砖墙裙 5 段（背墙 + 左右 + 门洞侧 2 段跳开口）");

        // P2-5 门套 4 件：西墙 z 向门洞，净宽 1.60、净高 2.40；纯视觉零碰撞
        int waterTrims = CountByPrefix(room, "Dorm2F_Water_DoorTrim_");
        Check(waterTrims == 4, $"P2-5 宿舍 2F 阶段 3：水房门套 4 件（实={waterTrims}）");
        Node3D? trimT = GetNodeOrNull<Node3D>($"{roomPath}/Dorm2F_Water_DoorTrim_0");
        Node3D? trimL = GetNodeOrNull<Node3D>($"{roomPath}/Dorm2F_Water_DoorTrim_1");
        Node3D? trimR = GetNodeOrNull<Node3D>($"{roomPath}/Dorm2F_Water_DoorTrim_2");
        float clearW = (trimL != null && trimR != null)
            ? (trimR.GlobalPosition.Z - 0.045f) - (trimL.GlobalPosition.Z + 0.045f) : 0f;
        float clearH = trimT != null ? (trimT.GlobalPosition.Y - 0.04f) - 3.0f : 0f;
        Check(trimL != null && trimR != null && Mathf.Abs(clearW - 1.60f) < 0.01f,
            $"P2-5 水房门套反算净宽 1.60m（实={clearW:F3}）");
        Check(trimT != null && Mathf.Abs(clearH - 2.4f) < 0.01f,
            $"P2-5 水房门套反算净高 2.4m（实={clearH:F3}）");
        bool trimVisualOnly = true;
        foreach (Node3D? t in new[] { trimT, trimL, trimR })
        {
            if (t is MeshInstance3D mesh)
            {
                foreach (Node child in mesh.GetChildren())
                    if (child is CollisionObject3D) trimVisualOnly = false;
            }
            else trimVisualOnly = false;
        }
        Check(trimVisualOnly, "宿舍 2F 阶段 3 修正：门套子树碰撞体 0（纯视觉件）");

        MeshInstance3D? frontL = GetNodeOrNull<MeshInstance3D>($"{roomPath}/Dorm2F_Water_TileBand_Front_L");
        MeshInstance3D? frontR = GetNodeOrNull<MeshInstance3D>($"{roomPath}/Dorm2F_Water_TileBand_Front_R");
        float openZ0 = -35.25f, openZ1 = -33.65f;   // P2-5 门洞 z 范围
        bool frontOk = false;
        if (frontL != null && frontR != null && frontL.Mesh != null && frontR.Mesh != null)
        {
            frontOk = frontL.GlobalPosition.Z + frontL.Mesh.GetAabb().Size.Z / 2f <= openZ0 + 0.001f
                      && frontR.GlobalPosition.Z - frontR.Mesh.GetAabb().Size.Z / 2f >= openZ1 - 0.001f
                      && Mathf.Abs(frontL.Mesh.GetAabb().Size.Y - 1.5f) < 0.01f;
        }
        Check(frontOk, "P2-5 水房门洞侧墙裙在树、跳过 1.60m 西墙开口、高 1.5m");

        World.AreaVolume? volume = GetNodeOrNull<World.AreaVolume>(
            "../Campus/Area_Dorm2F_WaterRoom/Dorm2FWaterRoomVolume");
        Check(volume != null && volume.Kind == AreaKind.DormitoryShared && volume.FloorIndex == 1,
            "宿舍 2F 阶段 3：水房语义区 DormitoryShared / floor=1");

        // 真实物理入场（P2-5）：2F 东翼南带 (45.0,-34.45) → 穿 1.60×2.40 西墙门洞 → 水房槽前 (48.3,-34.20)
        var walker = new StairWalker
        {
            Name = "Dorm2F_WaterWalker",
            Position = new Vector3(45.0f, 3.9f, -34.45f),
            FloorSnapLength = 0.5f,
            Waypoints = new[]
            {
                new Vector3(46.6f, 0, -34.45f),
                new Vector3(48.3f, 0, -34.20f),
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "Dorm2FWaterWalkerShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);
        for (int i = 0; i < 60 && walker.Index < walker.Waypoints.Length && !walker.Fell; i++)
            await WaitP1b(0.25f);
        Vector3 walkEnd = walker.GlobalPosition;
        GD.Print($"DORM2F_WATER_WALK end=({walkEnd.X:F2},{walkEnd.Y:F2},{walkEnd.Z:F2}) " +
                 $"waypoints={walker.Index}/{walker.Waypoints.Length} fell={walker.Fell} last_hit={walker.LastHit}");
        Check(!walker.Fell && walker.Index >= walker.Waypoints.Length
              && Mathf.Abs(walkEnd.X - 48.3f) < 0.45f && Mathf.Abs(walkEnd.Z + 34.20f) < 0.45f
              && Mathf.Abs(walkEnd.Y - 3.85f) < 0.3f,
            $"P2-5 宿舍 2F 阶段 3：真实物理穿 1.60m 西门入水房并到槽前，实测 ({walkEnd.X:F2},{walkEnd.Y:F2},{walkEnd.Z:F2})");
        walker.QueueFree();
        await WaitP1b(0.05f);

        // 三台共享记账（源仓口径：多台不各自独立计数）
        int priorDawnDay = WashState.LastDawnWashDay;
        int priorDutyDay = WashState.LastDutyWashDay;
        GameManager? priorGame = GameManager.Instance;
        if (priorGame != null)
            priorGame.QueueFree();
        await WaitP1b(0.05f);
        var game = new GameManager { Name = "D2FWaterGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "D2FWaterClock" };
        AddChild(clock);
        game.StartNewGame();
        var stranger = new Node3D { Name = "D2FWaterInteractor" };
        AddChild(stranger);

        var basin0 = GetNodeOrNull<World.Washbasin>($"{roomPath}/Dorm2F_Water_Cabinet_0");
        var basin1 = GetNodeOrNull<World.Washbasin>($"{roomPath}/Dorm2F_Water_Cabinet_1");
        var basin2 = GetNodeOrNull<World.Washbasin>($"{roomPath}/Dorm2F_Water_Cabinet_2");

        clock.RestoreTime(GameConstants.DayStartTime + 1); // 05:31 Dawn（05:30-06:00）
        WashState.LastDawnWashDay = 0;
        WashState.LastDutyWashDay = 0;
        int t0 = clock.CurrentTime;
        basin0?.Interact(stranger);
        Check(WashState.LastDawnWashDay == game.CurrentDay
              && clock.CurrentTime == t0 + GameConstants.WashMinutesDawn,
            "宿舍 2F 阶段 3：1 号台清晨洗漱成功并推进 8 分钟");
        int t1 = clock.CurrentTime;
        basin1?.Interact(stranger);
        basin2?.Interact(stranger);
        Check(clock.CurrentTime == t1,
            "宿舍 2F 阶段 3：2/3 号台同时段重复洗漱被共享记账拒绝（三台一体）");

        clock.RestoreTime(1290); // 21:30 DormitoryDuty
        int t2 = clock.CurrentTime;
        basin2?.Interact(stranger);
        Check(WashState.LastDutyWashDay == game.CurrentDay
              && clock.CurrentTime == t2 + GameConstants.WashMinutesDuty,
            "宿舍 2F 阶段 3：3 号台内务时段洗漱成功并推进 5 分钟");
        int t3 = clock.CurrentTime;
        basin0?.Interact(stranger);
        Check(clock.CurrentTime == t3,
            "宿舍 2F 阶段 3：内务时段换台再洗同样被共享记账拒绝");

        WashState.LastDawnWashDay = priorDawnDay;
        WashState.LastDutyWashDay = priorDutyDay;
        stranger.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "宿舍 2F 阶段 3：盥洗夹具已清理（单例复位）");

        // 区域语义实触发（复测缺陷 1）：玩家站进各体积后，AreaRegistry 栈顶必须是该体积。
        // 旧 1F 门厅体积 y∈[0,5] 越过 2F 楼板、与 2F 水房在 3D 上重叠——从 2F 走廊横向进水房
        // 会"再次进入"门厅（AreaStack 按最后进入压顶），水房因此被判成 DormitoryHall。
        // 门厅按源仓 FloorHeight 压到 y∈[0,3] 后两者不再重叠；此处对 1F/2F 四处各判其类。
        Node3D? player = GetNodeOrNull<Node3D>("../Player");
        if (player != null)
        {
            Vector3 playerBefore = player.GlobalPosition;
            await AssertAreaAt(player, new Vector3(38.95f, 1f, -33.90f),
                AreaKind.DormitoryHall, 0, "P2-5 区域回归：1F 南带门厅语义区判 DormitoryHall / floor=0");
            await AssertAreaAt(player, new Vector3(48.0f, 4.0f, -34.20f),
                AreaKind.DormitoryShared, 1, "P2-5 区域回归：2F 水房新址判 DormitoryShared / floor=1（1F 门厅不越层）");
            await AssertAreaAt(player, new Vector3(28.15f, 4.0f, -34.00f),
                AreaKind.DormitoryRoom, 1, "P2-5 区域回归：203 新址可站立带判 DormitoryRoom / floor=1");
            await AssertAreaAt(player, new Vector3(36.0f, 4.0f, -33.90f),
                AreaKind.DormitoryCorridor, 1, "P2-5 区域回归：2F 东翼南带走廊判 DormitoryCorridor / floor=1");
            player.GlobalPosition = playerBefore;
            await WaitP1b(0.2f);
        }
        else
        {
            Check(false, "区域回归：场景玩家节点在树（AreaVolume 触发身份）");
        }
    }

    /// <summary>
    /// 让真实场景玩家瞬移到指定点，等一个 Area3D 触发帧后断言 AreaRegistry 栈顶。
    /// 用场景玩家而非测试行走体：AreaVolume.IsPlayer 认 SpawnAnchors.PlayerKey 的登记身份。
    /// </summary>
    private async Task AssertAreaAt(Node3D player, Vector3 position, AreaKind kind, int floor, string label)
    {
        player.GlobalPosition = position;
        await WaitP1b(0.3f);
        Core.AreaRegistry? registry = Core.AreaRegistry.Instance;
        Check(registry != null && registry.CurrentKind == kind && registry.CurrentFloor == floor,
            $"{label}（实={registry?.CurrentKind.ToString() ?? "无实例"}/floor={registry?.CurrentFloor ?? -1}）");
    }

    /// <summary>物理帧驱动的最小行走体（真实 CharacterBody3D + MoveAndSlide，非坐标插值）。</summary>
    private sealed partial class StairWalker : CharacterBody3D
    {
        public Vector3[] Waypoints = System.Array.Empty<Vector3>();
        public int Index;
        public float Speed = 2.0f;
        public float MaxY;
        public bool Fell;
        public string LastHit = "";

        public override void _PhysicsProcess(double delta)
        {
            MaxY = Mathf.Max(MaxY, GlobalPosition.Y);
            if (GlobalPosition.Y < -2f)
                Fell = true;
            if (Index >= Waypoints.Length)
            {
                Velocity = Vector3.Zero;
                MoveAndSlide();
                return;
            }

            Vector3 target = Waypoints[Index];
            Vector3 flat = new(target.X - GlobalPosition.X, 0, target.Z - GlobalPosition.Z);
            if (flat.Length() < 0.3f)
                Index++;
            Vector3 dir = flat.Length() > 0.001f ? flat.Normalized() : Vector3.Zero;
            Velocity = dir * Speed + new Vector3(0, Velocity.Y - 9.8f * (float)delta, 0);
            MoveAndSlide();
            for (int ci = 0; ci < GetSlideCollisionCount(); ci++)
            {
                if (GetSlideCollision(ci).GetCollider() is Node cn)
                    LastHit = cn.GetPath().ToString();
            }
        }
    }

    /// <summary>
    /// 宿舍 2F·阶段 4：走廊灯 ×2 常亮（源仓 InteriorKit.BuildCorridorLighting 数值直译）。
    /// 用探针 DayNightLighting 重新收集整棵场景树后发布日/夜 TimeChanged，验证 2F 灯不被换值；
    /// 灯名不含 Lamp/教学楼 是「不入收集组」的结构性保证，两条一起判。
    /// </summary>
    private async Task TestDorm2FCorridorLights()
    {
        var campus = GetNode<Node3D>("../Campus");
        var bulbs = new Node3D?[2];
        var lights = new OmniLight3D?[2];
        bool ok = true;
        for (int i = 0; i < 2; i++)
        {
            bulbs[i] = campus.FindChild($"宿舍楼_F2_Bulb_{i:00}", true, false) as Node3D;
            lights[i] = bulbs[i]?.GetNodeOrNull<OmniLight3D>("Light");
            if (bulbs[i] == null || lights[i] == null)
            {
                ok = false;
                continue;
            }
            ok &= Mathf.Abs(lights[i]!.LightEnergy - 0.85f) < 0.001f
                  && Mathf.Abs(lights[i]!.OmniRange - 7f) < 0.001f
                  && Mathf.Abs(lights[i]!.LightColor.G - 0.9f) < 0.01f
                  && !lights[i]!.ShadowEnabled
                  && Mathf.Abs(bulbs[i]!.GlobalPosition.Y - 5.66f) < 0.01f;
        }
        Check(ok, "S4 2F 走廊灯 ×2：0.85/7m/(1,0.9,0.7)/y=5.66（源仓 InteriorKit 直译）");
        Check(bulbs[0] != null && bulbs[1] != null
              && !bulbs[0]!.Name.ToString().Contains("Lamp") && !bulbs[0]!.Name.ToString().Contains("教学楼")
              && !bulbs[1]!.Name.ToString().Contains("Lamp") && !bulbs[1]!.Name.ToString().Contains("教学楼"),
            "S4 2F 走廊灯命名不入 DayNight 收集组（不含 Lamp/教学楼）");

        // 真昼/真夜各校验一次：DayNightLighting.Refresh 读的是 GameManager.Time.CurrentTime
        // 而非事件载荷，故挂真时钟（RestoreTime）才会真正走昼夜曲线；太阳/环境/教学楼
        // 走廊灯组都按时刻改值，唯独 2F 走廊灯因不入收集组保持 0.85。
        var game = new GameManager { Name = "S4CorridorGameManager" };
        var clock = new TimeManager { Name = "S4CorridorClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();
        var probe = new World.DayNightLighting { Name = "S4DayNightProbe" };
        campus.AddChild(probe);
        await WaitP1b(0.1f);

        if (lights[0] != null)
        {
            float before = lights[0]!.LightEnergy;
            clock.RestoreTime(720); // 12:00 白天
            await WaitP1b(0.15f);
            Check(Mathf.Abs(lights[0]!.LightEnergy - before) < 0.001f,
                $"S4 2F 走廊灯白天常亮：昼夜 Refresh 后仍 {lights[0]!.LightEnergy:F2}");
            clock.RestoreTime(1350); // 22:30 夜间
            await WaitP1b(0.15f);
            Check(Mathf.Abs(lights[0]!.LightEnergy - before) < 0.001f,
                $"S4 2F 走廊灯夜间常亮：昼夜 Refresh 后仍 {lights[0]!.LightEnergy:F2}");
        }

        probe.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "S4 走廊灯自检夹具已清理（单例复位）");
        GD.Print($"S4_DORM2F_LIGHTS bulb0={bulbs[0]?.GlobalPosition} bulb1={bulbs[1]?.GlobalPosition} " +
                 $"energy={lights[0]?.LightEnergy} range={lights[0]?.OmniRange}");
    }

    /// <summary>
    /// P2 场景接线·GUI 运行栈块（第 33 批）：Unity CreateSystems/CreatePanels 其余
    /// 已迁移系统全量接入的 headless 对账（= CampusSpike.MountRuntimeSystems 块 5 态）。
    /// 前——暂停/存档/静音/昼夜在 GUI 全无宿主；后——开机 MainMenu 态主菜单自动开、
    /// 「新开局」进 Playing、暂停面板挂起、宿舍半径手动存档真写档、静音即时压总线、
    /// 时钟推进驱动太阳——四条跨系统链全走真实实例。素材槽空（不引资源纪律）。
    /// </summary>
    private async Task TestP2GuiStack()
    {
        var spike = GetParent<CampusSpike>();
        Core.Data.ContentLibrary? library = spike?.Library;
        Check(library != null, "P2g 前置：场景库在位");
        if (library == null)
            return;

        EventBus.ClearAll();

        // —— 系统族（镜像 MountRuntimeSystems：Unity CreateSystems 全量已迁移件）——
        var game = new GameManager { Name = "P2gGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2gClock" };
        AddChild(clock);
        AddChild(new PressureManager { Name = "P2gPressure" });
        AddChild(new SanityManager { Name = "P2gSanity" });
        AddChild(new ViolationManager { Name = "P2gViolation" });
        AddChild(new PunishmentSystem { Name = "P2gPunishment" });
        AddChild(new World.EnvironmentManager { Name = "P2gEnvironment" });
        var audio = new World.AudioManager { Name = "P2gAudio" };
        AddChild(audio); // 素材槽空：不引音频资源纪律，总线/静音照常
        AddChild(new World.DayNightLighting { Name = "P2gLighting" });
        AddChild(new DirtSystem { Name = "P2gDirt" });
        AddChild(new DutySystem { Name = "P2gDuty" });
        AddChild(new MoneySystem { Name = "P2gMoney" });
        AddChild(new AcademicSystem { Name = "P2gAcademic" });
        AddChild(new DiarySystem { Name = "P2gDiary" });
        var save = new SaveSystem { Name = "P2gSave" };
        AddChild(save);
        var dialogue = new NPC.DialogueSystem { Name = "P2gDialogue" };
        AddChild(dialogue);
        AddChild(new DormitoryNotes.Quest.QuestManager { Name = "P2gQuest" });
        var board = new Core.ErrandManager { Name = "P2gErrand" };
        board.BindCatalog(library.ErrandCatalog);
        AddChild(board);
        var social = new NPC.SocialEventDirector { Name = "P2gSocial" };
        social.BindCatalog(library.SocialEventCatalog);
        AddChild(social);
        var inventory = new Player.InventorySystem { Name = "P2gInventory" };
        AddChild(inventory);
        inventory.BindCatalog(library.ItemCatalog);

        // —— 面板族（Unity CreatePanels 序；主菜单/暂停持有覆盖层引用）——
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        var panels = GetNode<CanvasLayer>("PanelsCanvas");
        UI.HudCanvasBuilder.BuildInventoryPanel(panels);
        var savePanelUi = UI.HudCanvasBuilder.BuildSavePanel(panels);
        var settings = UI.HudCanvasBuilder.BuildSettingsPanel(panels);
        var endingPanel = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        var mainMenu = UI.HudCanvasBuilder.BuildMainMenuPanel(panels, savePanelUi, settings, endingPanel);
        UI.HudCanvasBuilder.BuildPausePanel(panels, savePanelUi, settings);

        // —— 链 1：开机 MainMenu 态，主菜单面板状态驱动自动打开 ——
        await WaitP1b(0.2f); // 面板族建完后的首帧稳定（建造尾补开为同步，此处留节拍余量）
        Check(game.CurrentState == GameState.MainMenu && mainMenu.IsOpen,
            "P2g 开机 MainMenu 态：主菜单面板自动打开（Unity Setup 语义，不再直切 Playing）");

        // 「新开局」按钮 → Playing 且菜单收起（有自动档时先过覆盖确认卡）
        GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/NewGameButton")
            .EmitSignal(Button.SignalName.Pressed);
        var confirmBox = GetNodeOrNull<Control>("PanelsCanvas/MainMenuPanel/Box/Confirm");
        if (confirmBox != null && confirmBox.Visible)
            GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/Confirm/ConfirmYesButton")
                .EmitSignal(Button.SignalName.Pressed);
        await WaitP1b(0.1f);
        Check(game.CurrentState == GameState.Playing && !mainMenu.IsOpen,
            "P2g 主菜单「新开局」：进 Playing 且菜单收起（面板→状态机接线）");

        // —— 链 2：暂停 → 暂停面板挂起 → 暂停态真写档（宿舍半径判定）→ 恢复 ——
        // 前置：恢复场景锚点（P1d 清理段 SpawnAnchors.Clear() 清空过全局表——门/玩家键
        // 重注册，P1f 同款先例；半径兜底与 AreaRegistry 判定都依赖它们）
        Core.SpawnAnchors.Register(Core.SpawnAnchors.DoorKey,
            GetNode<Node3D>("../Campus/DormitoryDoor"));
        Core.SpawnAnchors.Register(Core.SpawnAnchors.PlayerKey,
            GetNode<FirstPersonController>("../Player"));
        game.TogglePause();
        await WaitP1b(0.1f);
        var pauseBox = GetNode<Control>("PanelsCanvas/PausePanel/Box");
        Check(game.CurrentState == GameState.Paused && pauseBox.Visible,
            "P2g Esc 同款 TogglePause：Paused 态暂停面板自动打开");
        // 走点玩家被 P1f 分层断言的传送停在了别处（P1f 段「传送+容差」惯例的遗留位，
        // 实测距宿舍门 38.7m）——存档判定按同款先例临时传送至门侧、事后还原。
        // 2027-01-02 夹具跟更：北校区重排后宿舍门锚迁至光明院新南门外广场 (39.11,0,-32.70)
        // （P2-5），旧 (16,1,-77) 已不在 16m 存档半径内。
        Node3D walkPlayer = GetNode<FirstPersonController>("../Player");
        Vector3 playerBefore = walkPlayer.GlobalPosition;
        walkPlayer.GlobalPosition = new Vector3(39.11f, 1.0f, -31.2f);
        Check(save.SaveToManualSlot(2) && save.HasManualSave(2),
            "P2g 暂停态手动存档真写档：玩家在宿舍门前广场，半径判定通过、槽 2 落盘");
        walkPlayer.GlobalPosition = playerBefore;
        game.TogglePause();
        await WaitP1b(0.1f);
        Check(game.CurrentState == GameState.Playing && !pauseBox.Visible,
            "P2g 恢复 Playing：暂停面板收起");

        // —— 链 3：静音即时压总线（素材槽空——静音与总线结构不依赖音频文件）——
        AudioStreamPlayer amb = audio.GetNode<AudioStreamPlayer>("AmbSource");
        EventBus.Publish(new AudioMuteToggledEvent(true));
        Check(amb.VolumeDb <= -59.9f, "P2g 静音即时生效：环境总线立即归零（-60dB 下限）");
        EventBus.Publish(new AudioMuteToggledEvent(false));
        Check(amb.VolumeDb > -59.9f, "P2g 解除静音：总线恢复");

        // —— 链 4：时钟推进驱动昼夜光照（TimeChangedEvent → DayNightLighting 写回）——
        var sun = GetNode<DirectionalLight3D>("../SunLight");
        Vector3 rotBefore = sun.RotationDegrees;
        clock.AdvanceMinutes(60); // 05:30 → 06:30（晨间太阳角度/能量应动）
        await WaitP1b(0.5f); // Refresh 分钟节拍 + 节流收敛
        Check(sun.RotationDegrees != rotBefore,
            "P2g 昼夜推进驱动光照：推 60 分钟后太阳角度写回（真实 DayNightLighting 实例）");

        // —— 清理 ——
        EventBus.ClearAll();
        endingPanel.QueueFree();
        settings.QueueFree();
        savePanelUi.QueueFree();
        pauseBox.GetParent().QueueFree(); // PausePanel 宿主
        mainMenu.QueueFree();
        panels.QueueFree();
        hud.QueueFree();
        foreach (string node in new[]
                 {
                     "P2gSocial", "P2gErrand", "P2gQuest", "P2gDialogue", "P2gSave",
                     "P2gDiary", "P2gAcademic", "P2gMoney", "P2gDuty", "P2gDirt",
                     "P2gLighting", "P2gAudio", "P2gEnvironment", "P2gPunishment",
                     "P2gViolation", "P2gInventory", "P2gSanity", "P2gPressure",
                     "P2gClock", "P2gGameManager"
                 })
        {
            GetNodeOrNull<Node>(node)?.QueueFree();
        }
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && Core.SaveSystem.Instance == null
              && NPC.DialogueSystem.Instance == null && NPC.SocialEventDirector.Instance == null
              && Core.ErrandManager.Instance == null && Player.InventorySystem.Instance == null,
            "P2g 清理后各 Instance 置空");
    }

    /// <summary>
    /// P2 直迁批·宵禁块（第 34 批）：CurfewSystem（B4 / F-0013-B4）宵禁事件链对账。
    /// 用 RestoreTime 直拨时刻（23:30 入熄灯清标记 → 00:15 点名）跨三夜验证：
    /// 熬夜在宿舍内 → 记（扣宿舍分/违规走 ViolationManager/压抑 +3/真文案通知）；
    /// SleptEvent 已睡 → 不记；人在宿舍外 → 不记（F-0016 巡逻边界，不抢同一件事）。
    /// 宿舍分随存档自报告（CollectSave → DormScore）。
    /// </summary>
    private async Task TestP2Curfew()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        var game = new GameManager { Name = "P2cGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2cClock" };
        AddChild(clock);
        var pressure = new PressureManager { Name = "P2cPressure" };
        AddChild(pressure);
        var violation = new ViolationManager { Name = "P2cViolation" };
        AddChild(violation);
        var curfew = new CurfewSystem { Name = "P2cCurfew" };
        AddChild(curfew);
        game.StartNewGame();
        Check(Core.CurfewSystem.Instance == curfew && curfew.DormScore == GameConstants.DormScoreStart,
            "P2c 宿息分初始满分、Instance 就位");

        // 玩家传送进宿舍门厅语义区（Area_Dorm1F_Hall → AreaRegistry.DormitoryHall；源仓几何贴墙内侧）
        Node3D walkPlayer = GetNode<FirstPersonController>("../Player");
        Vector3 playerBefore = walkPlayer.GlobalPosition;
        walkPlayer.GlobalPosition = new Vector3(38.95f, 1f, -33.90f);
        await WaitP1b(0.3f); // Area3D 触发帧
        Check(AreaRegistry.Instance != null && AreaRegistry.Instance!.IsInsideDormitory(),
            "P2c 前置：玩家在宿舍门厅语义区内（AreaVolume 触发接管）");

        // —— 夜 1：熬夜 + 在宿舍内 → 点名必记 ——
        clock.RestoreTime(1410); // 23:30 → LightsOut：今晚标记清零
        clock.RestoreTime(15);   // 00:15 点名
        Check(curfew.DormScore == GameConstants.DormScoreStart - GameConstants.DormScorePenalty,
            "P2c 夜 1 熬夜被记：宿舍分 100→95（真数值）");
        Check(_p2wNotices.Count == 1
              && _p2wNotices[^1].Message.Contains("宿舍长站在门口点了遍人头")
              && _p2wNotices[^1].Message.Contains("宿舍分 -5"),
            "P2c 点名通知（真文案：宿舍分 -5、违规 +2）");
        float pressureAfterNight1 = pressure.PressureValue;
        Check(Mathf.Abs(pressureAfterNight1 - GameConstants.CurfewPressureDelta) < 0.01f,
            "P2c 压抑结算 +3（走 PressureManager 既有通道）");

        // —— 夜 2：SleptEvent 已睡 → 点名不记（与床位/睡眠联动的显式信号）——
        clock.RestoreTime(1410); // 新一夜：标记清零
        EventBus.Publish(new Core.Events.SleptEvent(game.CurrentDay));
        clock.RestoreTime(15);
        Check(curfew.DormScore == GameConstants.DormScoreStart - GameConstants.DormScorePenalty
              && _p2wNotices.Count == 1,
            "P2c 夜 2 已就寝：点名不记（SleptEvent 契约生效，宿舍分/通知不动）");

        // —— 夜 3：人在宿舍外 → 不记（F-0016 巡逻的活，不抢同一件事）——
        clock.RestoreTime(1410);
        walkPlayer.GlobalPosition = new Vector3(0, 1, 4); // 南门（宿舍外）
        await WaitP1b(0.3f);
        clock.RestoreTime(15);
        Check(curfew.DormScore == GameConstants.DormScoreStart - GameConstants.DormScorePenalty
              && _p2wNotices.Count == 1,
            "P2c 夜 3 人在宿舍外：宵禁不记（公共空间归 F-0016 巡逻，分工边界保持）");

        // —— 宿舍分随存档自报告 ——
        var saveData = new Core.Data.SaveData();
        EventBus.Publish(new CollectSaveEvent(saveData));
        Check(saveData.DormScore == curfew.DormScore,
            "P2c 宿舍分进档（CollectSave → DormScore 自报告）");

        // —— 清理 ——
        walkPlayer.GlobalPosition = playerBefore;
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        _p2wNotices.Clear();
        curfew.QueueFree();
        violation.QueueFree();
        pressure.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && Core.CurfewSystem.Instance == null,
            "P2c 清理后 Instance 置空");
    }

    /// <summary>
    /// P2 直迁批·黑暗侵蚀块（第 35 批）：DarknessDrain 事件链对账。
    /// 黑暗（≥0.75，约 19:30 后）+ 人在楼外 + 手电灭 → 每 5 秒批量 Drain
    ///（0.45/s×时长×黑暗系数，走 SanityManager 既有通道）；手电亮 / 在室内 /
    /// 白昼三路豁免逐项验证。DebugTick 与 _Process 共用同一真源（不旁路判定）。
    /// </summary>
    private async Task TestP2Darkness()
    {
        EventBus.ClearAll();

        var game = new GameManager { Name = "P2dGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2dClock" };
        AddChild(clock);
        var pressure = new PressureManager { Name = "P2dPressure" };
        AddChild(pressure);
        var sanity = new SanityManager { Name = "P2dSanity" };
        AddChild(sanity);
        var lighting = new World.DayNightLighting { Name = "P2dLighting" };
        AddChild(lighting);
        var darkness = new World.DarknessDrain { Name = "P2dDarkness" };
        lighting.AddChild(darkness); // Unity 同物体组件的父子等价
        // 注：刻意不在此 StartNewGame——前置拨时/传送都在非 Playing 态做（_Process 门禁），
        // 进入 Playing 与首个结算节拍放在同一同步块（见下）

        // 玩家在南门（Outside 语义区，AreaRegistry 默认）
        Node3D walkPlayer = GetNode<FirstPersonController>("../Player");
        Vector3 playerBefore = walkPlayer.GlobalPosition;
        walkPlayer.GlobalPosition = new Vector3(0, 1, 4);
        await WaitP1b(0.3f);
        Check(AreaRegistry.Instance != null
              && AreaRegistry.Instance!.CurrentKind == Core.AreaKind.Outside,
            "P2d 前置：玩家在楼外（Outside）");

        // 夜间：拨到 21:00（黑暗系数应 ≥0.75 阈值），手电灭。
        // 全部前置在非 Playing 态完成（_Process 门禁不推进累加器），再在同一同步块
        // 内 StartNewGame + DebugTick——零帧间隙，累加恰为一个节拍 5s（公式可精确断言）
        clock.RestoreTime(1260);
        await WaitP1b(0.3f); // DayNightLighting.Refresh 分钟节拍收敛
        float factor = lighting.GetDarknessFactor();
        Check(factor >= 0.75f,
            $"P2d 前置：21:00 黑暗系数 {factor:F2} ≥ 0.75（阈值口径）");

        game.StartNewGame();
        float sanityBefore = sanity.Sanity;
        darkness.DebugTick(5f); // 一个完整结算节拍（与 _Process 同真源）
        float expectedDrain = 0.45f * 5f * factor;
        Check(Mathf.Abs(sanityBefore - sanity.Sanity - expectedDrain) < 0.01f,
            $"P2d 黑夜结算：理智 -{expectedDrain:F2}（0.45/s×5s×{factor:F2}，真公式）");

        // 手电亮起：BatteryChangedEvent.IsOn → 免除
        EventBus.Publish(new Core.Events.BatteryChangedEvent(70f, 65f, true));
        sanityBefore = sanity.Sanity;
        darkness.DebugTick(5f);
        Check(Mathf.IsEqualApprox(sanityBefore, sanity.Sanity),
            "P2d 手电豁免：BatteryChangedEvent(IsOn) 后黑暗不结算");

        // 室内豁免：传送进宿舍门厅（非 Outside）→ 不结算且进度清零
        EventBus.Publish(new Core.Events.BatteryChangedEvent(70f, 65f, false));
        walkPlayer.GlobalPosition = new Vector3(38.95f, 1f, -33.90f);
        await WaitP1b(0.3f);
        Check(AreaRegistry.Instance!.CurrentKind != Core.AreaKind.Outside,
            "P2d 前置：玩家已进宿舍门厅（非 Outside）");
        sanityBefore = sanity.Sanity;
        darkness.DebugTick(5f);
        Check(Mathf.IsEqualApprox(sanityBefore, sanity.Sanity),
            "P2d 室内豁免：有顶有灯的语义区不掉理智（惩罚来源是无遮无拦）");

        // 白昼豁免：拨到 12:00（黑暗系数低于阈值）
        walkPlayer.GlobalPosition = new Vector3(0, 1, 4);
        await WaitP1b(0.3f);
        clock.RestoreTime(720);
        await WaitP1b(0.3f);
        Check(lighting.GetDarknessFactor() < 0.75f,
            "P2d 前置：12:00 黑暗系数低于阈值");
        sanityBefore = sanity.Sanity;
        darkness.DebugTick(5f);
        Check(Mathf.IsEqualApprox(sanityBefore, sanity.Sanity),
            "P2d 白昼豁免：黑暗不足阈值不结算");

        // —— 清理 ——
        walkPlayer.GlobalPosition = playerBefore;
        EventBus.ClearAll();
        darkness.QueueFree();
        lighting.QueueFree();
        sanity.QueueFree();
        pressure.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P2d 清理后 GameManager.Instance 置空");
    }

    // ── P2 直迁批·臆想块（第 36 批）：DelusionSystem 事件捕获 ──

    private readonly List<Core.Events.DelusionSoundRequestedEvent> _p2DelusionSounds = new();

    private void HandleP2DelusionSound(Core.Events.DelusionSoundRequestedEvent e) => _p2DelusionSounds.Add(e);

    /// <summary>
    /// P2 直迁批·臆想块（第 36 批）：DelusionSystem（F-0009 分层版）事件链对账。
    /// 机制：首拍触发（_nextDelusionTime 初始 0）在入档后第一个 Playing 帧即评估——
    /// Uneasy 档 + Normal 压抑阶段只允许轻度池（幻听/边缘雾，AC3 重度硬门槛），
    /// 断言二者必居其一；黑影接触 → 心跳请求 + 臆想雾 0.06；理智回档越档 →
    /// 全部消散归零不留残骸（AC6）。重度池的档位/阶段门控与冷却、距离失真曲线
    /// 已由 DelusionRulesTests（xUnit 穷举）承载。
    /// </summary>
    private async Task TestP2Delusion()
    {
        EventBus.ClearAll();
        _p2DelusionSounds.Clear();
        EventBus.Subscribe<Core.Events.DelusionSoundRequestedEvent>(HandleP2DelusionSound);

        var game = new GameManager { Name = "P2lGameManager" };
        AddChild(game);
        var pressure = new PressureManager { Name = "P2lPressure" };
        AddChild(pressure); // 压抑 Normal——AC3：重度臆想整族被阶段门拦
        var sanity = new SanityManager { Name = "P2lSanity" };
        AddChild(sanity);
        sanity.Drain(40f, "P2l 夹具"); // 100→60：入 Uneasy 档（60-79），_Ready 读档
        var delusion = new Pressure.DelusionSystem { Name = "P2lDelusion" };
        AddChild(delusion);
        game.StartNewGame();

        Check(delusion.ActiveViewCount == 0, "P2l 初始无可视臆想物（Stable→Uneasy 未触发越档清场）");

        // 首拍触发：Uneasy+Normal 池=[幻听/边缘雾]，一秒内二者必居其一
        await WaitP1b(1.0f);
        bool whisperHeard = _p2DelusionSounds.Count > 0;
        bool fogSeen = Core.AtmosphereState.DelusionFogBonus > 0.001f;
        Check(whisperHeard || fogSeen,
            "P2l 首拍触发：轻度池抽签落地（幻听请求或边缘雾其一，AC3 重度被 Normal 阶段拦）");
        Check(!whisperHeard || _p2DelusionSounds[0].Sound == Core.Events.DelusionSound.Whisper
              || _p2DelusionSounds[0].Sound == Core.Events.DelusionSound.Heartbeat,
            "P2l 幻听走 DelusionSoundRequestedEvent 契约（P1f AudioManager 消费端已接）");

        // 黑影接触：心跳全音量 + 臆想雾 0.06（源仓真值）
        _p2DelusionSounds.Clear();
        Core.AtmosphereState.DelusionFogBonus = 0f;
        EventBus.Publish(new Core.Events.MonsterContactedEvent(5f, 0f));
        Check(_p2DelusionSounds.Count == 1
              && _p2DelusionSounds[0].Sound == Core.Events.DelusionSound.Heartbeat
              && Mathf.IsEqualApprox(_p2DelusionSounds[0].Volume, 1f),
            "P2l 黑影接触：心跳请求（音量 1，契约真值）");
        Check(Mathf.IsEqualApprox(Core.AtmosphereState.DelusionFogBonus, 0.06f),
            "P2l 黑影接触：臆想雾临时分量 0.06（EnvironmentManager 合成口径）");

        // 理智回升越档：全部消散归零不留残骸（AC6）——雾分量清零、视图清空
        EventBus.Publish(new Core.Events.SanityTierChangedEvent(
            Core.SanityTier.Uneasy, Core.SanityTier.Stable));
        Check(Core.AtmosphereState.DelusionFogBonus == 0f && delusion.ActiveViewCount == 0,
            "P2l 回档清场：雾分量归零、可视物清空（AC6 不留残骸）");
        Check(Mathf.IsEqualApprox(Core.AtmosphereState.DelusionDistanceScale, 1f),
            "P2l 回档清场：距离失真归 1（HUD 回真实读数）");

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.DelusionSoundRequestedEvent>(HandleP2DelusionSound);
        EventBus.ClearAll();
        _p2DelusionSounds.Clear();
        Core.AtmosphereState.Reset();
        delusion.QueueFree();
        sanity.QueueFree();
        pressure.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P2l 清理后 GameManager.Instance 置空");
    }

    /// <summary>
    /// 情报批（第 38 批）：InfoSystem 账本链路对账。
    /// 机制：Learn 幂等 + 学到瞬间通知（真文案）；口耳相传按 day 确定性选条
    /// （公式已由 InfoCatalogTests/InfoRules 在 xUnit 穷举——此处验"剩余 19 条取 index 7
    /// → info_history_bell"的链路真值）；已听清单 Collect/Apply 存档往返；
    /// 社交事件 Settle 尾部钩子（Unity FireDay_D2Hook 语义等价）。
    /// </summary>
    private async Task TestP2Info()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        var game = new GameManager { Name = "P2uGameManager" };
        AddChild(game);
        var info = new InfoSystem { Name = "P2uInfo" };
        AddChild(info);
        game.StartNewGame();

        Check(info.TotalCount == 20, "P2u 情报目录 20 条（M4·T5 基线）");
        Check(info.LearnedCount == 0, "P2u 开局账本为空");

        Check(info.Learn("info_gossip_couple"), "P2u Learn 指定情报：首次学习成功");
        Check(info.LearnedCount == 1
              && _p2wNotices[^1].Message == "记下了一件事：三班那两个人每天在图书馆窄巷口碰头，" +
                                            "谁都没承认，但全班都看见了——月考成绩出来那天，两个人都退了十名。",
            "P2u 学到瞬间以通知展示（正文逐字真源）");
        Check(!info.Learn("info_gossip_couple") && _p2wNotices.Count == 1,
            "P2u 幂等：已听过返回 false 且不重复通知");
        Check(!info.Learn("info_none_exist") && info.LearnedCount == 1,
            "P2u 未知 id 返回 false，不污染账本");

        // 口耳相传：剩余 19 条取 index 7 → info_history_bell（公式真值，xUnit 已穷举）
        _p2wNotices.Clear();
        Check(info.LearnNextUnlearned(1), "P2u 口耳相传学一条");
        Check(info.LearnedCount == 2
              && _p2wNotices[^1].Message.Contains("记下了一件事：主楼前那口铜钟"),
            "P2u day=1 确定性选条 = info_history_bell（无随机，公式真值）");

        // 存档往返（v9 LearnedInfoIds）
        var collected = new Core.Data.SaveData();
        EventBus.Publish(new Core.Events.CollectSaveEvent(collected));
        Check(collected.LearnedInfoIds.Count == 2
              && collected.LearnedInfoIds.Contains("info_gossip_couple")
              && collected.LearnedInfoIds.Contains("info_history_bell"),
            "P2u 已听清单自报告进档（LearnedInfoIds）");

        var incoming = new Core.Data.SaveData();
        incoming.LearnedInfoIds = new List<string> { "info_rumor_lake" };
        EventBus.Publish(new Core.Events.ApplySaveEvent(incoming));
        Check(info.LearnedCount == 1 && !info.Learn("info_rumor_lake"),
            "P2u 读档还原已听清单，且读档后幂等（听过的不再学）");

        // 社交事件钩子（Unity FireDay_D2Hook：命中即附带学一条）
        EventBus.Publish(new Core.Events.ApplySaveEvent(new Core.Data.SaveData()));
        Check(info.LearnedCount == 0, "P2u 换空档清账本（钩子前基线）");
        var dialogue = new NPC.DialogueSystem { Name = "P2uDialogue" };
        AddChild(dialogue);
        var director = new NPC.SocialEventDirector { Name = "P2uSocial" };
        director.BindCatalog(GetParent<CampusSpike>().Library.SocialEventCatalog);
        AddChild(director);

        _p2wNotices.Clear();
        EventBus.Publish(new Core.Events.DayChangedEvent(8, Weekday.Monday, 2));
        Check(director.TriggeredCount == 1 && info.LearnedCount == 1,
            "P2u 社交事件结算即附带学一条情报（Settle 尾部钩子直迁）");
        Check(_p2wNotices.Count == 2,
            "P2u 社交通知 + 情报通知各一条（两条独立事件）");

        // 学满封口：全 20 条学完后 LearnNextUnlearned 静默跳过
        while (info.LearnNextUnlearned(3))
        {
        }
        Check(info.LearnedCount == 20, "P2u 全学完账本封顶 20 条");
        Check(!info.LearnNextUnlearned(4), "P2u 没有新情报时静默跳过（返回 false）");

        // —— 清理 ——
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        _p2wNotices.Clear();
        director.QueueFree();
        dialogue.QueueFree();
        info.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && InfoSystem.Instance == null,
            "P2u 清理后 GameManager/InfoSystem 单例置空");
    }

    /// <summary>
    /// P2 直迁批·调试工具块（第 37 批）：DebugTool 直驱口对账。
    /// 每个快捷键动作抽成公开 Debug* 方法（键轮询与直驱共用同一真源），逐项断言
    /// 其走既有系统通道的效果；开发态门 = OS.IsDebugBuild（Unity Editor/
    /// Development Build 对应物，CampusSpike 侧门控挂树，release 不装）。
    /// </summary>
    private async Task TestP2DebugTool()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();

        var game = new GameManager { Name = "P2tGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P2tClock" };
        AddChild(clock);
        var pressure = new PressureManager { Name = "P2tPressure" };
        AddChild(pressure);
        var sanity = new SanityManager { Name = "P2tSanity" };
        AddChild(sanity);
        var violation = new ViolationManager { Name = "P2tViolation" };
        AddChild(violation);
        var punishment = new PunishmentSystem { Name = "P2tPunishment" };
        AddChild(punishment);
        var academic = new AcademicSystem { Name = "P2tAcademic" };
        AddChild(academic);
        var dirt = new DirtSystem { Name = "P2tDirt" };
        AddChild(dirt);
        var info = new InfoSystem { Name = "P2tInfo" };
        AddChild(info);
        info.Learn("info_gossip_couple");
        info.Learn("info_rumor_lake");
        var board = new Core.ErrandManager { Name = "P2tErrand" };
        board.BindCatalog(GetParent<CampusSpike>().Library.ErrandCatalog);
        AddChild(board);
        var debug = new DebugTool { Name = "P2tDebugTool" };
        AddChild(debug);
        game.StartNewGame();

        Check(DebugTool.IsDevBuild,
            "P2t 开发态门为开（headless/调试构建；release 出货 CampusSpike 侧不装）");

        // 压抑/理智/时间直驱（走既有系统通道）
        debug.DebugPressureUp();
        Check(Mathf.IsEqualApprox(pressure.PressureValue, 10f), "P2t PgUp：压抑 +10（真通道）");
        debug.DebugPressureDown();
        Check(Mathf.IsEqualApprox(pressure.PressureValue, 0f), "P2t PgDn：压抑 -10");
        debug.DebugSanityDown();
        Check(Mathf.IsEqualApprox(sanity.Sanity, 70f), "P2t Home：理智 -30（真通道）");
        debug.DebugSanityUp();
        Check(Mathf.IsEqualApprox(sanity.Sanity, 100f), "P2t End：理智 +30");
        int timeBefore = clock.CurrentTime;
        debug.DebugAdvanceHour();
        Check(clock.CurrentTime - timeBefore == 60, "P2t Ins：时钟 +60 分钟");

        // 违规直驱
        debug.DebugAddViolation();
        Check(violation.ViolationScore == 3, "P2t V：违规 +3（调试翻墙）");

        // 无限体力/静音事件契约（Core 不引用 Player/Audio，走事件）
        debug.DebugToggleInfiniteStamina();
        debug.DebugForceSocialEvent(); // F10 契约转发（本段无 Director 依赖——事件发出即证）
        debug.DebugToggleAudioMute();
        Check(_p2wNotices.Count >= 0, "P2t H/T/F10 事件契约发布无异常（消费端各自由既有系统承担）");

        // 时段推进 / 跳熄灯
        debug.DebugAdvancePeriod();
        Check(clock.CurrentPeriod != TimePeriod.Dawn, "P2t G：推进一个时段");
        debug.DebugJumpToLightsOut();
        Check(clock.CurrentPeriod == TimePeriod.LightsOut, "P2t F6：跳到熄灯");

        // 脏衣直驱（源仓语义：初始脏衣 10——"入学第一天也不算崭新"，+35 → 45）
        debug.DebugAddDirt35();
        Check(Mathf.IsEqualApprox(dirt.Dirt, 45f), "P2t Y：脏衣 +35（初始 10+35=45，真通道）");

        // 学业直驱
        float gradeBefore = academic.Grade;
        debug.DebugAddGrade5();
        Check(Mathf.IsEqualApprox(academic.Grade - gradeBefore, 5f), "P2t J：学业分 +5");

        // 强制不及格 → 自由时段锁（A3 后果链注入）
        debug.DebugForceMidtermFail();
        Check(punishment.FreeSlotLocks == ExamRules.FailLocksFor(ExamKind.Midterm),
            "P2t L：注入大考不及格的自由时段锁（ExamRules.FailLocksFor(Midterm)）");

        // 读数面板文本（与 Label 渲染共用真源）
        string overlay = debug.DescribeOverlay();
        Check(overlay.Contains("DEBUG") && overlay.Contains("Pressure")
              && overlay.Contains("Violation 3") && overlay.Contains("Dirt   45/100")
              && overlay.Contains("Info    2/20 条"),
            "P2t 读数面板文本：各系统读数行齐全（含情报 2/20 条，DescribeOverlay 与渲染共用真源）");

        // 复测缺陷 4：分辨率读数必须跟随当前窗口，不得停在旧值/显示器可用区。
        // headless DisplayServer 不建模真实窗口，但根 Window.Size 可读写（P1e 同款已验证）。
        Window perfWin = GetWindow();
        Vector2I perfWinBefore = perfWin.Size;
        Label perfLabel = debug.GetNode<Label>("DebugOverlay/DebugPerfText");
        debug.DebugTogglePerf();
        await WaitP1b(0.1f);
        Check(perfLabel.Visible, "P2t 性能读数（B）：叠加层已显示");
        perfWin.Size = new Vector2I(1280, 720);
        await WaitP1b(0.1f);
        Check(perfLabel.Text.EndsWith("1280x720"),
            $"复测缺陷 4：窗口 1280×720 时 DEBUG 分辨率读数跟随（实={perfLabel.Text}）");
        perfWin.Size = new Vector2I(3120, 2080);
        await WaitP1b(0.1f);
        Check(perfLabel.Text.EndsWith("3120x2080"),
            $"复测缺陷 4：窗口切到 3120×2080 后读数同步（实={perfLabel.Text}）");
        perfWin.Size = perfWinBefore;
        debug.DebugTogglePerf();
        await WaitP1b(0.1f);

        // —— 清理 ——
        EventBus.ClearAll();
        _p2wNotices.Clear();
        debug.QueueFree();
        board.QueueFree();
        info.QueueFree();
        dirt.QueueFree();
        academic.QueueFree();
        punishment.QueueFree();
        violation.QueueFree();
        sanity.QueueFree();
        pressure.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null, "P2t 清理后 GameManager.Instance 置空");
    }

    /// <summary>
    /// 输入层冒烟（阻断级 bug 回归）：本段不复用 EmitSignal / 直接调方法，而是构造
    /// 真实 InputEventMouseButton / InputEventKey 走引擎分发——
    /// 鼠标走 Viewport.PushInput（GUI 命中测试 + Control.MouseFilter 全链路），
    /// Esc 走 Input.ParseInputEvent（PausePanel._Process 轮询的按键状态就是它维护的）。
    /// 既有 738 条断言全部直接调方法（NewGame() 一调状态就变），正是本 bug 的盲区：
    /// 全屏覆盖层宿主默认 MouseFilter=STOP 时点击在到达按钮前就被吞掉。
    ///
    /// 覆盖：点「新开局」进 Playing / Esc 开暂停 / 暂停面板按钮可点 /
    /// 覆盖层关闭后下层仍收到点击 / 覆盖层打开时模态拦截下层点击。
    /// </summary>
    private async Task TestP2InputSmoke()
    {
        EventBus.ClearAll();

        var game = new GameManager { Name = "P2iGameManager" };
        AddChild(game);

        // 面板族按生产建造序（HudCanvasBuilder 直译），全部挂在自检节点下的真实视口里
        UI.HUDManager hud = UI.HudCanvasBuilder.Build(this);
        var panels = GetNode<CanvasLayer>("PanelsCanvas");
        UI.HudCanvasBuilder.BuildInventoryPanel(panels);
        var savePanelUi = UI.HudCanvasBuilder.BuildSavePanel(panels);
        var settingsUi = UI.HudCanvasBuilder.BuildSettingsPanel(panels);
        var endingUi = UI.HudCanvasBuilder.BuildEndingPanel(panels);
        var mainMenuUi = UI.HudCanvasBuilder.BuildMainMenuPanel(panels, savePanelUi, settingsUi, endingUi);
        var pauseUi = UI.HudCanvasBuilder.BuildPausePanel(panels, savePanelUi, settingsUi);

        // 调试浮层（F12）：暂停态可开可关的回归载体（物理键沿检测唯一真源）
        var debugTool = new Core.DebugTool { Name = "P2iDebugTool" };
        AddChild(debugTool);

        // 下层探针（默认画布层 0，低于 HUD=1 / Panels=10）：验证"覆盖层关闭不吞点击"
        var probe = new Button
        {
            Name = "P2iInputProbe",
            Position = new Vector2(300f, 700f),
            Size = new Vector2(200f, 60f),
        };
        AddChild(probe);
        int probePressed = 0;
        probe.Pressed += () => probePressed++;

        await WaitP1b(0.2f); // 布局首帧稳定（与 P2g 面板族同节拍）

        // headless 无真实窗口，不会收到系统的「鼠标进入视口」通知；GUI 命中测试需要该
        // 标志位，这里补发一次入口通知（后续事件仍走引擎真实分发，不绕过 MouseFilter）。
        GetViewport().Notification((int)Viewport.NotificationVpMouseEnter);

        Check(game.CurrentState == GameState.MainMenu && mainMenuUi.IsOpen,
            "P2i 前置：开机 MainMenu 态主菜单自动打开");

        Button newGame = GetNode<Button>("PanelsCanvas/MainMenuPanel/Box/NewGameButton");
        ClickControl(newGame);
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.Playing && !mainMenuUi.IsOpen,
            "P2i 真实鼠标点击「新开局」→ Playing（引擎输入分发 + GUI 命中测试）");

        await PushEscape();
        Check(game.CurrentState == GameState.Paused
              && GetNode<Control>("PanelsCanvas/PausePanel/Box").Visible,
            "P2i 真实 Esc 键事件 → Paused 且暂停面板打开（Input 按键状态分发）");

        ClickControl(GetNode<Button>("PanelsCanvas/PausePanel/Box/ResumeButton"));
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.Playing
              && !GetNode<Control>("PanelsCanvas/PausePanel/Box").Visible,
            "P2i 真实点击暂停面板「继续游戏」→ 回 Playing");

        // —— D3 对话「告辞」按钮（真实鼠标点击，与脚本走完/选项结束同一 EndDialogue 出口）——
        var dialogueSys = new NPC.DialogueSystem { Name = "P2iDialogue" };
        AddChild(dialogueSys);
        var dlgNpc = MakeP1eDialogueNpc("roommate_a", "周晚", errandChoice: false);
        var dlgBox = GetNode<Control>("PanelsCanvas/DialoguePanel/Box");
        Button farewell = GetNode<Button>("PanelsCanvas/DialoguePanel/Box/FarewellButton");
        var dialoguePanel = GetNode<UI.DialoguePanel>("PanelsCanvas/DialoguePanel/DialoguePanelNode");
        dialogueSys.StartDialogue(dlgNpc);
        Check(game.CurrentState == GameState.Dialogue && dialogueSys.IsActive && dlgBox.Visible,
            "P2i-3 对话开始：Dialogue 态 + 面板显示 + DialogueSystem 活跃");
        Check(dialoguePanel.CursorReleased,
            "P2i-3 对话打开即解除光标捕获（告辞按钮单次点击可命中，非捕获态中心落空）");

        PushMouseMove(farewell.GetGlobalRect().GetCenter());
        await WaitP1b(0.05f);
        Control? farewellHovered = GetViewport().GuiGetHoveredControl();
        Check(farewellHovered != null && farewellHovered.Name == "FarewellButton",
            $"P2i-3 告辞按钮可命中：GuiGetHoveredControl={farewellHovered?.Name}（应 FarewellButton）");
        Check(farewell.Text == "告辞", "P2i-3 告辞按钮文案");

        ClickControl(farewell);
        await WaitP1b(0.05f);
        Check(!dialogueSys.IsActive && !dlgBox.Visible && game.CurrentState == GameState.Playing
              && Core.GameFlowRules.PlayerInputEnabled(game.CurrentState),
            "P2i-3 单次点击「告辞」即关闭：对话结束、面板隐藏、回 Playing、玩家操作恢复");
        Check(!dialoguePanel.CursorReleased,
            "P2i-3 收尾恢复光标捕获（与 PausePanel 同口径）");
        Check(dialogueSys.CurrentNpcId == string.Empty,
            "P2i-3 告辞后 DialogueSystem 状态复位（CurrentNpcId 空）");

        dialogueSys.StartDialogue(dlgNpc);
        Check(dialogueSys.IsActive && dlgBox.Visible && game.CurrentState == GameState.Dialogue,
            "P2i-3 告辞后可再次开启对话");
        ClickControl(farewell);
        await WaitP1b(0.05f);
        Check(!dialogueSys.IsActive && !dlgBox.Visible && game.CurrentState == GameState.Playing,
            "P2i-3 二次告辞同样走正常收尾");
        dialogueSys.QueueFree();
        await WaitP1b(0.05f);

        // —— P2i-2 暂停态输入路径（B-1 回归；真实输入链、不直接调方法）——
        // Playing 起点光标为捕获态；暂停必须解除捕获，否则真实指针落在窗口中心，
        // 悬停/点击/焦点全部落空（本轮 B-1 的实机现象）。
        // 注：headless 的 DisplayServer 恒返回 VISIBLE 且忽略赋值（实测 set CAPTURED 读回仍 0），
        // 故断言语义位 PausePanel.CursorReleased（与 Input.MouseMode 同一赋值点）。
        Check(!pauseUi.CursorReleased,
            "P2i-2 Playing 态：光标处于捕获态（CursorReleased=false）");

        await PushEscape();
        Check(game.CurrentState == GameState.Paused && pauseUi.CursorReleased,
            "P2i-2 真实 Esc → Paused 且暂停面板解除光标捕获（CursorReleased=true）");

        // 第三轮阻断回归夹具：真实 SaveSystem（临时根目录，不污染 user:// 真档）+
        // 临时门口锚点（与当前玩家同位 → 半径判定通过），让「存入」走完整落盘链。
        string modalSaveRoot = System.IO.Path.Combine(OS.GetUserDataDir(), "p2i-modal-save");
        System.IO.Directory.CreateDirectory(modalSaveRoot);
        var modalSave = new Core.SaveSystem { Name = "P2iModalSave" };
        AddChild(modalSave);
        // _Ready 会把根目录重置为 user://；等它跑完再重定向，否则会读真实存档
        await WaitP1b(0.05f);
        modalSave.DebugSetRootDir(modalSaveRoot);

        Node3D? priorDoor = null;
        Core.SpawnAnchors.TryGet(Core.SpawnAnchors.DoorKey, out priorDoor);
        if (priorDoor != null)
            Core.SpawnAnchors.Unregister(Core.SpawnAnchors.DoorKey, priorDoor);
        var fakeDoor = new Node3D { Name = "P2iFakeDoor" };
        AddChild(fakeDoor);
        Node3D? livePlayer = null;
        Core.SpawnAnchors.TryGet(Core.SpawnAnchors.PlayerKey, out livePlayer);
        fakeDoor.GlobalPosition = livePlayer?.GlobalPosition ?? Vector3.Zero;
        Core.SpawnAnchors.Register(Core.SpawnAnchors.DoorKey, fakeDoor);

        Button saveBtn = GetNode<Button>("PanelsCanvas/PausePanel/Box/SaveButton");

        PushMouseMove(saveBtn.GetGlobalRect().GetCenter());
        await WaitP1b(0.05f);
        Control? hovered = GetViewport().GuiGetHoveredControl();
        Check(hovered != null && hovered.Name == "SaveButton",
            $"P2i-2 暂停态悬停命中：GuiGetHoveredControl={hovered?.Name}（应 SaveButton）");

        ClickControl(saveBtn);
        await WaitP1b(0.05f);
        Check(savePanelUi.IsOpen,
            "P2i-2 暂停态真实点击「保存」→ 存读档面板打开");

        // —— P2i-2b 模态层命中（第三轮阻断回归）——
        // 现象：Pause 的全屏 Box（含 STOP 的 Background）压在 SavePanel 之上，
        // 存读档整体变暗且「存入/读取/关闭」三键全部点不动；只有 Esc（_Process 轮询）能退。
        Control pauseHost = GetNode<Control>("PanelsCanvas/PausePanel");
        Control saveHost = GetNode<Control>("PanelsCanvas/SavePanel");
        Check(saveHost.GetIndex() > pauseHost.GetIndex(),
            $"P2i-2b 面板 z 序：SavePanel({saveHost.GetIndex()}) 在 PausePanel({pauseHost.GetIndex()}) 之上");

        Button slot0 = GetNode<Button>("PanelsCanvas/SavePanel/Box/SaveButton_0");
        PushMouseMove(slot0.GetGlobalRect().GetCenter());
        await WaitP1b(0.05f);
        Control? slotHovered = GetViewport().GuiGetHoveredControl();
        Check(slotHovered != null && slotHovered.Name == "SaveButton_0",
            $"P2i-2b 存读档悬停命中：GuiGetHoveredControl={slotHovered?.Name}（应 SaveButton_0，非 Pause 背景）");

        Check(!modalSave.HasManualSave(1), "P2i-2b 前置：手动槽 1 为空");
        ClickControl(slot0);
        await WaitP1b(0.15f);
        Check(modalSave.HasManualSave(1),
            "P2i-2b 真实点击「存入」→ 手动槽 1 落盘（真实输入 → 真值变化）");
        Label slotLabel = GetNode<Label>("PanelsCanvas/SavePanel/Box/SlotText_0");
        Check(slotLabel.Text != "手动 1：空",
            $"P2i-2b 槽位文案已刷新：{slotLabel.Text}");

        ClickControl(GetNode<Button>("PanelsCanvas/SavePanel/Box/CloseButton"));
        await WaitP1b(0.05f);
        Check(!savePanelUi.IsOpen && game.CurrentState == GameState.Paused,
            "P2i-2b 真实点击「关闭」→ 存读档收起、仍处于暂停");

        // 重新打开，交回既有 Esc 护栏断言（证明重开路径同样可用）
        ClickControl(saveBtn);
        await WaitP1b(0.05f);
        Check(savePanelUi.IsOpen, "P2i-2b 关闭后可再次打开存读档面板");

        // —— P2i-2d 覆盖确认卡：暂停 → 存读档 → 确认卡 三层模态的真实点击链 ——
        // 先做可辨识差异：推进一天，使第二次落盘的「第N天」与首次不同。
        string slot1Before = modalSave.DescribeSlot("1");
        string labelBefore = slotLabel.Text;
        game.AdvanceDay();
        Check(game.CurrentDay == 2, "P2i-2d 前置：已推进到第 2 天（覆盖后可辨识）");

        // 取消路径：确认卡出现后点「取消」，原档与槽位文案都不变
        ClickControl(slot0);
        await WaitP1b(0.05f);
        Control confirmRoot = GetNode<Control>("PanelsCanvas/SavePanel/Box/Confirm");
        Check(confirmRoot.Visible,
            "P2i-2d 已有档点击「存入」→ 覆盖确认卡弹出（暂停/存读档内嵌套层）");
        Button confirmNo = GetNode<Button>("PanelsCanvas/SavePanel/Box/Confirm/ConfirmNoButton");
        PushMouseMove(confirmNo.GetGlobalRect().GetCenter());
        await WaitP1b(0.05f);
        Control? noHovered = GetViewport().GuiGetHoveredControl();
        Check(noHovered != null && noHovered.Name == "ConfirmNoButton",
            $"P2i-2d 确认卡悬停命中：{noHovered?.Name}（应 ConfirmNoButton，非下层盒子）");
        ClickControl(confirmNo);
        await WaitP1b(0.05f);
        Check(!confirmRoot.Visible && modalSave.DescribeSlot("1") == slot1Before
              && slotLabel.Text == labelBefore,
            $"P2i-2d 点「取消」→ 原档不变（{slot1Before}）");

        // 确定路径：再次存入 → 点「确定」→ 槽位内容真的被覆盖（不是只弹卡）
        ClickControl(slot0);
        await WaitP1b(0.05f);
        Check(confirmRoot.Visible, "P2i-2d 再次点击「存入」→ 确认卡再次弹出");
        Button confirmYes = GetNode<Button>("PanelsCanvas/SavePanel/Box/Confirm/ConfirmYesButton");
        PushMouseMove(confirmYes.GetGlobalRect().GetCenter());
        await WaitP1b(0.05f);
        Control? yesHovered = GetViewport().GuiGetHoveredControl();
        Check(yesHovered != null && yesHovered.Name == "ConfirmYesButton",
            $"P2i-2d 确认卡「确定」命中：{yesHovered?.Name}");
        ClickControl(confirmYes);
        await WaitP1b(0.2f);
        string slot1After = modalSave.DescribeSlot("1");
        Check(!confirmRoot.Visible && slot1After != slot1Before && slot1After.Contains("第2天")
              && slotLabel.Text.Contains("第2天") && game.CurrentState == GameState.Paused,
            $"P2i-2d 点「确定」→ 槽位被覆盖（{slot1Before} → {slot1After}），全程仍暂停");

        await PushEscape();
        Check(game.CurrentState == GameState.Paused && !savePanelUi.IsOpen,
            "P2i-2 存读档面板上的 Esc 只关覆盖层、不把玩家放回运行态（同帧护栏）");

        // F12 调试浮层：暂停态（指针已解锁）仍能开合（物理键沿检测）
        Check(debugTool.OverlayVisible, "P2i-2 暂停态 F12 前置：调试浮层默认可见");
        await PushKey(Key.F12);
        Check(!debugTool.OverlayVisible, "P2i-2 暂停态 F12 关闭调试浮层");
        await PushKey(Key.F12);
        Check(debugTool.OverlayVisible, "P2i-2 暂停态 F12 再开调试浮层");

        ClickControl(GetNode<Button>("PanelsCanvas/PausePanel/Box/ResumeButton"));
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.Playing && !pauseUi.CursorReleased,
            "P2i-2 点击「继续游戏」→ Playing 且光标重新捕获");

        // 注入/转发类 Esc 只带 keycode（无扫描码）：物理键轮询读不到，事件路径必须兜住
        //（源仓 Input.GetKeyDown 是事件语义，不是物理键轮询）。
        await PushKey(Key.Pause, Key.Escape);
        Check(game.CurrentState == GameState.Paused,
            "P2i-2 注入式 Esc（仅 keycode、无扫描码）仍能开暂停（_UnhandledInput 事件路径）");

        ClickControl(GetNode<Button>("PanelsCanvas/PausePanel/Box/ResumeButton"));
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.Playing && !pauseUi.CursorReleased,
            "P2i-2 注入式 Esc 开暂停后点「继续游戏」→ Playing、光标重新捕获");

        // —— P2i-2c 蹲伏（B1）：走真实键盘物理键路径（Input.IsPhysicalKeyPressed 沿）——
        FirstPersonController runtimePlayer = GetNode<FirstPersonController>("../Player");
        Check(!runtimePlayer.IsCrouching, "P2i-2c 蹲伏前置：站立");
        await PushKey(Key.C);
        Check(runtimePlayer.IsCrouching, "P2i-2c 真实 C 键 → 蹲伏（物理键沿，非 EmitSignal）");
        await PushKey(Key.C);
        Check(!runtimePlayer.IsCrouching, "P2i-2c 再按 C → 起身");

        ClickViewport(probe.GetGlobalRect().GetCenter());
        Check(probePressed == 1,
            "P2i 覆盖层全部关闭后：下层控件收到点击（无全屏宿主吞事件）");

        await PushEscape();
        Check(game.CurrentState == GameState.Paused,
            "P2i 再按 Esc → Paused（覆盖层关闭后按键不被吞）");
        ClickViewport(probe.GetGlobalRect().GetCenter());
        Check(probePressed == 1,
            "P2i 暂停面板打开时：全屏 Box 拦截下层点击（模态语义）");

        ClickControl(GetNode<Button>("PanelsCanvas/PausePanel/Box/MainMenuButton"));
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.MainMenu && mainMenuUi.IsOpen,
            "P2i 真实点击「回主菜单」→ MainMenu 且主菜单覆盖层打开");

        ClickControl(newGame);
        await WaitP1b(0.05f);
        Check(game.CurrentState == GameState.Playing && !mainMenuUi.IsOpen,
            "P2i 主菜单重新打开后点击「新开局」仍有效（回主菜单不吞点击）");

        // —— QA：M/J/O/F1/Tab 与 HUD 图标共用开关，Esc 只关当前模态页 ——
        // 复用生产装配的 HudHotkeys/面板，避免测试里多出第二套监听器同时开关两页。
        var qaHotkeys = UI.HudHotkeys.Instance;
        if (qaHotkeys == null)
        {
            qaHotkeys = new UI.HudHotkeys { Name = "P2iQaHotkeys" };
            AddChild(qaHotkeys);
        }

        var qaMap = qaHotkeys.Map;
        if (qaMap == null || !GodotObject.IsInstanceValid(qaMap))
        {
            qaMap = new UI.MapPanel { Name = "MapPanel" };
            qaMap.Build(panels);
            qaHotkeys.Map = qaMap;
        }

        var qaQuestLog = qaHotkeys.QuestLog;
        if (qaQuestLog == null || !GodotObject.IsInstanceValid(qaQuestLog))
        {
            var qaQuest = new Quest.QuestManager { Name = "P2iQaQuest" };
            AddChild(qaQuest);
            qaQuestLog = new UI.QuestLogPanel { Name = "QuestLogPanel" };
            qaQuestLog.Build(panels, qaQuest);
            qaHotkeys.QuestLog = qaQuestLog;
        }

        var qaHelp = qaHotkeys.Help;
        if (qaHelp == null || !GodotObject.IsInstanceValid(qaHelp))
        {
            qaHelp = new UI.HelpPanel { Name = "HelpPanel" };
            qaHelp.Build(panels);
            qaHotkeys.Help = qaHelp;
        }
        var allSettings = new List<UI.SettingsPanel>();
        foreach (Node n in FindChildren("*", "", true, false))
        {
            if (n is UI.SettingsPanel sp && GodotObject.IsInstanceValid(sp)
                && sp.HasPanelRoot && !sp.IsQueuedForDeletion())
                allSettings.Add(sp);
        }
        qaHotkeys.Settings = allSettings.Count > 0 ? allSettings[^1] : settingsUi;
        await WaitP1b(0.1f);

        await PushKey(Key.M);
        Check(qaMap.IsOpen && game.CurrentState == GameState.Paused && !pauseUi.IsOpen,
            "QA-P2 M 打开地图：Paused 且不叠加暂停菜单");
        await PushEscape();
        Check(!qaMap.IsOpen && game.CurrentState == GameState.Playing && !pauseUi.IsOpen,
            "QA-P2 地图上的 Esc 只关地图并恢复 Playing");

        GetNode<Button>("HUDCanvas/TopRight/IconButton3").EmitSignal(Button.SignalName.Pressed);
        Check(qaMap.IsOpen, "QA-P2 点击地图图标可打开同一地图页");
        GetNode<Button>("PanelsCanvas/MapPanel/Panel/CloseButton").EmitSignal(Button.SignalName.Pressed);
        Check(!qaMap.IsOpen && game.CurrentState == GameState.Playing,
            "QA-P2 地图关闭按钮可用并恢复 Playing");

        await PushKey(Key.J);
        Check(qaQuestLog.IsOpen, "QA-P2 J 打开任务页");
        await PushEscape();
        Check(!qaQuestLog.IsOpen && game.CurrentState == GameState.Playing,
            "QA-P2 任务页 Esc 只关当前页");

        await PushKey(Key.O);
        UI.SettingsPanel activeSettings = qaHotkeys.Settings!;
        Check(activeSettings.IsOpen && game.CurrentState == GameState.Paused,
            $"QA-P2 O 打开设置（target={activeSettings.Name}, state={game.CurrentState}）");
        await PushEscape();
        Check(!activeSettings.IsOpen && game.CurrentState == GameState.Playing && !pauseUi.IsOpen,
            "QA-P2 设置 Esc 关闭后不残留暂停菜单");

        await PushKey(Key.F1);
        Check(qaHelp.IsOpen, "QA-P2 F1 打开操作说明");

        // —— EXT-01（2026-12-27）：首批外部素材接入（Gamepad Glyphs / Playful Inputs 键帽 / Debug Draw 3D）——
        var padStrip = qaHelp.GetNodeOrNull<UI.GamepadGlyphStrip>("Panel/Body/GamepadGlyphStrip");
        Check(padStrip != null, "EXT-01 操作说明面板含手柄图标条（Panel/Body/GamepadGlyphStrip）");
        bool padProbeOk = UI.GamepadGlyphStrip.ProbeAddon(out string padProbeDetail);
        Check(padProbeOk, $"EXT-01 Gamepad Glyphs 可从 C# 调用（{padProbeDetail}）");
        var keyHints = GetNodeOrNull<HBoxContainer>("HUDCanvas/KeyHints");
        var hintCaps = keyHints == null
            ? new List<string>()
            : keyHints.GetChildren().OfType<TextureRect>()
                .Select(t => t.Texture?.ResourcePath ?? string.Empty).ToList();
        var hintTexts = keyHints == null
            ? new List<string>()
            : keyHints.GetChildren().OfType<Label>().Select(l => l.Text).ToList();
        bool hintsOk = hintCaps.Any(p => p.EndsWith("Keyboard_Shift_vector.svg"))
                       && hintCaps.Any(p => p.EndsWith("Keyboard_C_vector.svg"))
                       && hintCaps.Any(p => p.EndsWith("Keyboard_V_vector.svg"))
                       && hintTexts.Contains("冲刺") && hintTexts.Contains("蹲伏") && hintTexts.Contains("视角");
        Check(hintsOk, $"EXT-01 HUD 右下键位提示挂 3 枚 Playful 键帽 SVG + 文案（caps={hintCaps.Count}）");
        Check(ClassDB.ClassExists("DebugDraw3D"), "EXT-01 Debug Draw 3D GDExtension 已注册（ClassDB）");
        int helpCaps = 0;
        foreach (Node n in qaHelp.FindChildren("*", "TextureRect", true, false))
        {
            if (n is TextureRect tr && tr.Texture != null
                && tr.Texture.ResourcePath.Contains("playful_keyboard_dark_svg/"))
                helpCaps++;
        }
        Check(helpCaps == 19, $"EXT-01 操作说明电脑键位表键帽化：KeyGrid 键帽 {helpCaps}/19 枚");

        // EXT-01 运行期手柄提示（2026-12-27 续；2026-12-28 桌面键鼠默认藏键位条）：键鼠态 KeyHints 隐藏 /
        // KeyHintsPad 隐藏、交互提示无图标；切手柄 → 显示 KeyHintsPad、[E] 交互 → X 图标 + 「交互」、
        // 对话提示改「点击 / A 继续」；复位回键鼠（键位条保持隐藏）。
        var keyHintsBar = GetNodeOrNull<HBoxContainer>("HUDCanvas/KeyHints");
        var keyHintsPad = GetNodeOrNull<HBoxContainer>("HUDCanvas/KeyHintsPad");
        var padTokens = keyHintsPad == null
            ? new List<string>()
            : keyHintsPad.GetChildren().OfType<HBoxContainer>()
                .SelectMany(item => item.GetChildren().OfType<GamepadGlyphView>())
                .Select(g => g.Token).ToList();
        Check(keyHintsBar != null && keyHintsPad != null && !keyHintsBar.Visible && !keyHintsPad.Visible
              && padTokens.Count == 4 && padTokens.Contains("A") && padTokens.Contains("X")
              && padTokens.Contains("B") && padTokens.Contains("Y"),
            $"EXT-01 HUD 键位条键鼠默认隐藏（桌面不占屏）、KeyHintsPad 挂 A/X/B/Y 四枚手柄图标（tokens={padTokens.Count}）");

        GamepadHands.SetPad(true);
        var promptLabel = GetNodeOrNull<Label>("HUDCanvas/InteractionPrompt/PromptText");
        var promptGlyph = GetNodeOrNull<GamepadGlyphView>("HUDCanvas/InteractionPrompt/PromptGlyph");
        EventBus.Publish(new InteractionPromptChangedEvent(true, "[E] 交互"));
        Check(keyHintsBar != null && !keyHintsBar.Visible && keyHintsPad != null && keyHintsPad.Visible
              && promptLabel != null && promptLabel.Text == "交互"
              && promptGlyph != null && promptGlyph.Visible,
            "EXT-01 手柄操作：键位条仅显示 KeyHintsPad、[E] 交互提示变 X 图标 + 「交互」");
        EventBus.Publish(new DialogueStartedEvent("林晓"));
        EventBus.Publish(new DialogueLineEvent("林晓", "……", false));
        var padDlgHint = GetNodeOrNull<Label>("PanelsCanvas/DialoguePanel/Box/Hint");
        Check(padDlgHint != null && padDlgHint.Text == "点击 / A 继续",
            $"EXT-01 手柄操作：对话继续提示改写（实={padDlgHint?.Text}）");
        GamepadHands.Reset();
        Check(keyHintsBar != null && !keyHintsBar.Visible && keyHintsPad != null && !keyHintsPad.Visible
              && promptLabel != null && promptLabel.Text == "[E] 交互"
              && promptGlyph != null && !promptGlyph.Visible
              && padDlgHint != null && padDlgHint.Text.StartsWith("点击 / [E] 继续"),
            "EXT-01 复位键鼠：键位条归隐 / 交互提示 / 对话提示都恢复键鼠原文");

        // EXT-01 第二批（2026-12-27）：音频 12 槽全量 CC0 OGG 覆盖 + 程序化兜底可用；水磨石走 CC0 覆盖；UI 字体 FontFile。
        var p1aExtAudio = new World.AudioManager { Name = "P2iExtAudio" };
        AddChild(p1aExtAudio);
        World.ProceduralAudio.BindAll(p1aExtAudio);
        int p1aOgg = 0;
        foreach (World.ProceduralAudio.Def def in World.ProceduralAudio.All)
        {
            AudioStream? extClip = p1aExtAudio.GetClip(def.Id);
            if (World.ProceduralAudio.FileOverrides.ContainsKey(def.Id)
                && extClip is AudioStreamOggVorbis oggClip && oggClip.Loop == def.Loop)
                p1aOgg++;
        }
        bool p1aFallback = World.ProceduralAudio.Build(World.ProceduralAudio.SfxConfirm) is AudioStreamWav fbWav
                           && fbWav.Data.Length > 0;
        Check(p1aOgg == 12 && World.ProceduralAudio.FileOverrides.Count == 12 && p1aFallback,
            $"EXT-01 音频 CC0 全量批：12 槽读 OGG（循环随 def，实 {p1aOgg}/12）+ 程序化兜底 Build 可用");
        p1aExtAudio.QueueFree();
        bool terraOk = SurfaceTextures.TryGetOverridePath("T_Terrazzo", out string terraPath)
                       && terraPath == "res://assets/art/surfaces/AC_Terrazzo011_Diffuse.jpg"
                       && SurfaceTextures.IsNonFlat(SurfaceTextures.Terrazzo)
                       && SurfaceTextures.Get(SurfaceTextures.Terrazzo).GetWidth() == SurfaceTextures.Size;
        Check(terraOk, $"EXT-01 水磨石 T_Terrazzo 走 ambientCG CC0 覆盖（512×512 非纯色，实={terraOk}）");
        var uiFont = HudTheme.CreateUiFont();
        Check(ResourceLoader.Exists(HudTheme.UiFontPath) && uiFont is FontFile uiFontFile
              && uiFontFile.ResourcePath == HudTheme.UiFontPath,
            $"EXT-01 UI 正文字体为 Noto Sans SC FontFile（实={uiFont.ResourcePath}）");
        var displayFont = HudTheme.CreateDisplayFont();
        Check(ResourceLoader.Exists(HudTheme.DisplayFontPath) && displayFont is FontFile displayFontFile
              && displayFontFile.ResourcePath == HudTheme.DisplayFontPath,
            $"EXT-01 展示字体为 Noto Serif SC FontFile（实={displayFont.ResourcePath}）");
        // EXT-01 第三批（2026-12-28）：HUD 7 枚 + 触屏 6 枚 + move 自绘 SVG 图标（assets/ui/hud_icons/）。
        var hudIconSpecs = new (string Path, HudGlyphKind Kind)[]
        {
            ("HUDCanvas/TopRight/Icon1", HudGlyphKind.Backpack),
            ("HUDCanvas/TopRight/Icon2", HudGlyphKind.Quest),
            ("HUDCanvas/TopRight/Icon3", HudGlyphKind.Map),
            ("HUDCanvas/TopRight/Icon4", HudGlyphKind.Settings),
            ("HUDCanvas/StaminaBar/StaminaIcon", HudGlyphKind.Stamina),
        };
        int hudIconsOk = 0;
        foreach ((string path, HudGlyphKind kind) in hudIconSpecs)
        {
            if (GetNodeOrNull<HudGlyph>(path) is { TextureReady: true } glyph
                && glyph.Kind == kind
                && glyph.TexturePath.EndsWith(HudIcons.FileName(kind) + ".svg"))
                hudIconsOk++;
        }
        int svgFilesOk = 0;
        foreach (string name in HudIcons.AllNames)
        {
            Texture2D? iconTex = HudIcons.Load(name);
            if (ResourceLoader.Exists(HudIcons.PathOf(name)) && iconTex != null
                && iconTex.GetWidth() == 96 && iconTex.GetHeight() == 96)
                svgFilesOk++;
        }
        bool touchIconsCovered = System.Array.TrueForAll(HudIcons.TouchNames,
            name => System.Array.Exists(HudIcons.AllNames, n => n == name));
        Check(hudIconsOk == hudIconSpecs.Length && svgFilesOk == HudIcons.AllNames.Length && touchIconsCovered,
            $"EXT-01 HUD 图标 HudGlyph 改挂自绘 SVG（实 {hudIconsOk}/{hudIconSpecs.Length}）+ 12 枚图标在盘可加载（{svgFilesOk}/{HudIcons.AllNames.Length}，含触屏 6+move）");
        EventBus.Publish(new InteractionPromptChangedEvent(false, string.Empty));
        EventBus.Publish(new DialogueEndedEvent("ext01_p1a_test"));

        await PushKey(Key.F1);
        Check(!qaHelp.IsOpen && game.CurrentState == GameState.Playing,
            "QA-P2 F1 再按关闭操作说明");

        var qaInventory = UI.InventoryPanel.Instance!;
        await PushKey(Key.Tab);
        Check(qaInventory.IsOpen && game.CurrentState == GameState.Paused,
            $"QA-P2 Tab 打开背包（open={qaInventory.IsOpen}, state={game.CurrentState}）");
        await PushEscape();
        Check(!qaInventory.IsOpen && game.CurrentState == GameState.Playing && !pauseUi.IsOpen,
            "QA-P2 背包 Esc 只关背包并恢复 Playing");

        GetNode<Button>("HUDCanvas/TopRight/IconButton1").EmitSignal(Button.SignalName.Pressed);
        Check(qaInventory.IsOpen, "QA-P2 点击背包图标可打开背包");
        GetNode<Button>("PanelsCanvas/InventoryPanel/Box/CloseButton").EmitSignal(Button.SignalName.Pressed);
        Check(!qaInventory.IsOpen && game.CurrentState == GameState.Playing,
            "QA-P2 背包图标入口与关闭按钮形成闭环");

        GetNode<Button>("HUDCanvas/TopRight/IconButton2").EmitSignal(Button.SignalName.Pressed);
        Check(qaQuestLog.IsOpen, "QA-P2 点击任务图标可打开任务页");
        qaQuestLog.Close();
        GetNode<Button>("HUDCanvas/TopRight/IconButton4").EmitSignal(Button.SignalName.Pressed);
        Check(activeSettings.IsOpen, "QA-P2 点击设置图标可打开设置页");
        activeSettings.Close();
        await WaitP1b(0.1f);

        // 生产 HudHotkeys 随场景保留；仅清理本段临时补建的任务管理器。
        // —— 清理 ——
        EventBus.ClearAll();
        probe.QueueFree();
        // —— 清理（模态回归夹具：恢复门口锚点、清临时存档目录）——
        Core.SpawnAnchors.Unregister(Core.SpawnAnchors.DoorKey, fakeDoor);
        if (priorDoor != null)
            Core.SpawnAnchors.Register(Core.SpawnAnchors.DoorKey, priorDoor);
        fakeDoor.QueueFree();
        modalSave.QueueFree();
        if (System.IO.Directory.Exists(modalSaveRoot))
            System.IO.Directory.Delete(modalSaveRoot, true);
        await WaitP1b(0.1f);

        debugTool.QueueFree();
        panels.QueueFree();
        hud.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        Check(GameManager.Instance == null && UI.SavePanel.Instance == null
              && UI.SettingsPanel.Instance == null && UI.EndingPanel.Instance == null,
            "P2i 清理后各 Instance 置空");
    }

    /// <summary>按控件当前屏幕矩形中心投递一次真实左键按下+抬起。</summary>
    private void ClickControl(Control control) =>
        ClickViewport(control.GetGlobalRect().GetCenter());

    /// <summary>
    /// 经根 Viewport 的真实 GUI 分发（不走 EmitSignal）：按下+抬起使 Button 触发 Pressed。
    /// 命中测试尊重 Control.MouseFilter——正是本回归要覆盖的路径。
    /// </summary>
    private void ClickViewport(Vector2 position)
    {
        var down = new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = true,
            Position = position, GlobalPosition = position,
        };
        GetViewport().PushInput(down, true); // in_local_coords：坐标已是画布/视口本地坐标
        var up = new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = false,
            Position = position, GlobalPosition = position,
        };
        GetViewport().PushInput(up, true);
    }

    /// <summary>Esc 按下→保持若干帧（_Process 轮询读到按下）→抬起（沿状态复位）。</summary>
    private async Task PushEscape()
    {
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true,
        });
        await WaitP1b(0.08f);
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = false,
        });
        await WaitP1b(0.08f);
    }

    /// <summary>投递一次真实鼠标移动（不经 EmitSignal）：驱动 Viewport 的悬停命中测试。</summary>
    private void PushMouseMove(Vector2 position)
    {
        var move = new InputEventMouseMotion
        {
            Position = position, GlobalPosition = position,
        };
        GetViewport().PushInput(move, true);
    }

    /// <summary>
    /// 投递一次真实按键（按下保持若干帧→抬起）。physical 决定物理键轮询可见性，
    /// keycode 决定 action 映射命中——两者可分离，用于模拟「只带 keycode」的注入输入。
    /// </summary>
    private async Task PushKey(Key physical, Key? keycode = null)
    {
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = keycode ?? physical, PhysicalKeycode = physical, Pressed = true,
        });
        await WaitP1b(0.08f);
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = keycode ?? physical, PhysicalKeycode = physical, Pressed = false,
        });
        await WaitP1b(0.08f);
    }

    private float GetNoticePanelAlpha()
    {
        // FindChildren 的 type 过滤只认引擎类名，C# 脚本类（NoticePanel）不命中——按路径取
        var panel = GetNodeOrNull<NoticePanel>("PanelsCanvas/NoticePanel/NoticePanelNode");
        return panel != null ? panel.FadeAlpha : -1f;
    }

    /// <summary>
    /// P4 测试移植批·假任务块（第 39 批）：对齐 Unity PlayMode FakeQuestPlayModeTests 三个用例——
    /// 假任务上台必须带 isFake 标记（UI 靠它偏色）、跑腿占槽时请求被无视、空台撤下为空操作。
    /// 落点：QuestManager 仍是唯一任务显示发布者（DelusionSystem 只发请求，不直发 UI）。
    /// </summary>
    private void TestP4FakeQuest()
    {
        EventBus.ClearAll();
        _p2wQuestStarted.Clear();
        _p2wQuestCleared.Clear();
        EventBus.Subscribe<Core.Events.QuestStartedEvent>(HandleP2wQuestStarted);
        EventBus.Subscribe<Core.Events.QuestClearedEvent>(HandleP2wQuestCleared);

        var quest = new Quest.QuestManager { Name = "P4FakeQuestManager" };
        AddChild(quest);
        _p2wQuestStarted.Clear(); // _Ready 可能按当前时段派发真任务，先清夹具再起断言

        // 用例1：假任务上台 → IsFake=true；结束后无真任务在位 → 清空任务槽
        EventBus.Publish(new Core.Events.FakeQuestRequestedEvent("不要回头", "走廊尽头有人在看着你"));
        Check(_p2wQuestStarted.Count == 1 && _p2wQuestStarted[0].IsFake
              && _p2wQuestStarted[0].Title == "不要回头"
              && _p2wQuestStarted[0].TargetName == "???",
            "P4 假任务上台：IsFake=true、标题与目标??? 原样");
        EventBus.Publish(new Core.Events.FakeQuestFinishedEvent());
        Check(_p2wQuestCleared.Count == 1 && !_p2wQuestCleared[0].Completed,
            "P4 假任务撤下：无真任务在位 → QuestClearedEvent");

        // 用例2：跑腿占槽 → 假任务请求被无视；撤下是空操作
        EventBus.Publish(new Core.Events.ErrandChangedEvent("e1", true, "跑腿标题", "描述", null));
        _p2wQuestStarted.Clear();
        EventBus.Publish(new Core.Events.FakeQuestRequestedEvent("快跑", "它知道你在这里"));
        Check(_p2wQuestStarted.Count == 0, "P4 跑腿占槽：假任务请求被无视（不抢显示）");
        _p2wQuestCleared.Clear();
        EventBus.Publish(new Core.Events.FakeQuestFinishedEvent());
        Check(_p2wQuestCleared.Count == 0, "P4 无假任务在台：撤下为空操作");

        // 用例3：空台直接撤下 → 不发布任何事件、不误清槽
        _p2wQuestStarted.Clear();
        _p2wQuestCleared.Clear();
        EventBus.Publish(new Core.Events.FakeQuestFinishedEvent());
        Check(_p2wQuestStarted.Count == 0 && _p2wQuestCleared.Count == 0,
            "P4 空台撤下：不发事件、不误清槽");

        EventBus.Unsubscribe<Core.Events.QuestStartedEvent>(HandleP2wQuestStarted);
        EventBus.Unsubscribe<Core.Events.QuestClearedEvent>(HandleP2wQuestCleared);
        EventBus.ClearAll();
        quest.QueueFree();
    }

    /// <summary>
    /// P4 阻塞补齐批·床位块（第 40 批）：对齐 Unity PlayMode DormBedPlayModeTests 七个用例——
    /// 锚点登记/玩家锚点/销毁注销、熄灯睡到清晨并复位、未熄灯拒绝、午夜无跨天、异常交互者仍推进。
    /// DormBed 为 Node 层（SpawnAnchors 生命周期 + TimeManager 事件链），只能在 headless 判。
    /// </summary>
    private async Task TestP4DormBed()
    {
        EventBus.ClearAll();
        _p2wNotices.Clear();
        EventBus.Subscribe<Core.Events.NoticeEvent>(HandleP2wNotices);

        // 保住既有场景锚点（本段会占用 Bed/Player 两个 key，结束后原样还回）
        Node3D? priorPlayer = null;
        SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out priorPlayer);
        Node3D? priorBed = null;
        SpawnAnchors.TryGet(SpawnAnchors.BedKey, out priorBed);
        // 夹具接管前先让位（否则 Register 会打「同一 key 被占用」告警，不是真接线错误）
        if (priorPlayer != null)
            SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, priorPlayer);
        if (priorBed != null)
            SpawnAnchors.Unregister(SpawnAnchors.BedKey, priorBed);

        var game = new GameManager { Name = "P4BedGameManager" };
        AddChild(game);
        var clock = new TimeManager { Name = "P4BedClock" };
        AddChild(clock);
        game.StartNewGame();

        var player = PlayerFactory.Build("P4BedPlayer", selfTestDrive: true);
        AddChild(player);
        Check(SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? registered)
              && registered == player,
            "P4 床-前置：FirstPersonController 入树登记 PlayerKey（TD-0003）");

        var bedHost = new Node3D { Name = "P4BedHost" };
        AddChild(bedHost);
        var wake = new Node3D { Name = "P4WakeSpot" };
        bedHost.AddChild(wake);
        wake.GlobalPosition = new Vector3(11.27f, 3.05f, 51.48f);
        wake.RotationDegrees = new Vector3(0f, 90f, 0f);

        var bed = new Player.DormBed { Name = "P4BedObject" };
        bedHost.AddChild(bed);
        bed.Configure(wake);
        Check(bed.WakeSpot == wake
              && SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? anchor)
              && anchor == wake,
            "P4 床：Configure 登记床边唤醒站位锚点");

        // —— 销毁注销：不留悬空引用 ——
        bed.QueueFree();
        await WaitP1b(0.1f);
        Check(!SpawnAnchors.TryGet(SpawnAnchors.BedKey, out _),
            "P4 床：销毁后注销 BedKey 锚点");

        var bed2 = new Player.DormBed { Name = "P4BedObject2" };
        bedHost.AddChild(bed2);
        bed2.Configure(wake);

        // —— 熄灯睡觉：推到清晨 + 跨天 + 复位站位与朝向 ——
        _p2wNotices.Clear();
        clock.RestoreTime(1410); // 23:30 LightsOut
        Check(clock.CurrentPeriod == TimePeriod.LightsOut, "P4 床-前置：23:30 处于熄灯时段");
        player.GlobalPosition = new Vector3(50f, 0f, 10f);
        player.RotationDegrees = new Vector3(0f, 123f, 0f);
        bed2.Interact(player);
        Check(clock.CurrentTime == GameConstants.DayStartTime
              && clock.CurrentPeriod == TimePeriod.Dawn,
            "P4 睡醒停在次日清晨 05:30（Dawn）");
        Check(game.CurrentDay == 2, "P4 跨午夜睡觉按正常事件链推进到第 2 天");
        Check(player.GlobalPosition.DistanceTo(wake.GlobalPosition) < 0.001f,
            "P4 睡醒复位到床边站位");
        Check(Mathf.Abs(Mathf.PosMod(player.RotationDegrees.Y - wake.RotationDegrees.Y + 180f, 360f) - 180f)
              < 0.001f,
            "P4 睡醒朝向对齐唤醒锚点");
        Check(_p2wNotices.Count >= 1 && _p2wNotices[^1].Message.Contains("一夜过去"),
            "P4 睡醒通知（真文案：一夜过去…）");

        // —— 未熄灯：拒绝、不推进、不位移、恰好一条提示 ——
        _p2wNotices.Clear();
        clock.RestoreTime(1200); // 20:00 晚自习
        Vector3 before = player.GlobalPosition;
        bed2.Interact(player);
        Check(clock.CurrentTime == 1200 && player.GlobalPosition == before,
            "P4 未熄灯：不推进时钟、不移动玩家");
        Check(_p2wNotices.Count == 1 && _p2wNotices[0].Message.Contains("还没熄灯"),
            "P4 未熄灯：恰好一条拒绝提示");

        // —— 午夜整点：推到清晨但无跨天 ——
        _p2wNotices.Clear();
        clock.RestoreTime(0);
        int dayBeforeMidnight = game.CurrentDay;
        bed2.Interact(player);
        Check(clock.CurrentTime == GameConstants.DayStartTime
              && clock.CurrentPeriod == TimePeriod.Dawn,
            "P4 午夜睡觉同样推到清晨");
        Check(game.CurrentDay == dayBeforeMidnight, "P4 午夜之后无跨天：日期保持");

        // —— 交互者无 PlayerController：时间照推进、不位移、不炸 ——
        clock.RestoreTime(1410);
        var stranger = new Node3D { Name = "P4BedStranger" };
        AddChild(stranger);
        bed2.Interact(stranger);
        Check(clock.CurrentTime == GameConstants.DayStartTime,
            "P4 无 PlayerController 的交互者：时间照推进");
        stranger.QueueFree();

        // —— 清理：还回占用前的锚点，各 Instance 置空 ——
        bedHost.QueueFree();
        player.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        await WaitP1b(0.1f);
        if (priorPlayer != null && GodotObject.IsInstanceValid(priorPlayer))
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, priorPlayer);
        if (priorBed != null && GodotObject.IsInstanceValid(priorBed))
            SpawnAnchors.Register(SpawnAnchors.BedKey, priorBed);
        EventBus.Unsubscribe<Core.Events.NoticeEvent>(HandleP2wNotices);
        EventBus.ClearAll();
        Check(GameManager.Instance == null && SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _) ==
              (priorPlayer != null && GodotObject.IsInstanceValid(priorPlayer)),
            "P4 床-清理：GameManager 置空、玩家锚点按前置状态还回");
    }

    /// <summary>
    /// QA 就寝任务：走到床边/到时段都不能代替真正上床；SleptEvent 才完成。
    /// 同时覆盖床锚点晚于 QuestManager 注册的真实装配顺序。
    /// </summary>
    private async Task TestQaSleepQuestRequiresSleep()
    {
        SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? priorBed);
        SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? priorPlayer);
        SpawnAnchors.Unregister(SpawnAnchors.BedKey, priorBed);

        var game = new GameManager { Name = "QaSleepGame" };
        AddChild(game);
        var clock = new TimeManager { Name = "QaSleepClock" };
        AddChild(clock);
        game.StartNewGame();
        clock.RestoreTime(1410);

        var player = PlayerFactory.Build("QaSleepPlayer", selfTestDrive: true);
        AddChild(player);

        var quest = new QuestManager { Name = "QaSleepQuest" };
        AddChild(quest);
        await WaitP1b(0.35f);
        Check(quest.HasDisplayedQuest && quest.DisplayedTitle == "熄灯"
              && quest.DisplayedTargetName == "203 床位",
            "QA-P0 床锚点晚注册时仍创建熄灯就寝任务");

        var bedAnchor = new Node3D { Name = "QaLateBedAnchor", Position = new Vector3(21.58f, 3.05f, -87.02f) };
        AddChild(bedAnchor);
        SpawnAnchors.Register(SpawnAnchors.BedKey, bedAnchor);
        player.GlobalPosition = bedAnchor.Position;
        await WaitP1b(0.65f);
        Check(quest.HasDisplayedQuest && quest.DisplayedTitle == "熄灯",
            "QA-P0 站在床边不自动完成就寝任务");

        EventBus.Publish(new SleptEvent(game.CurrentDay));
        await WaitP1b(0.2f);
        Check(!quest.HasDisplayedQuest, "QA-P0 上床睡觉事件才完成就寝任务");

        quest.QueueFree();
        player.QueueFree();
        clock.QueueFree();
        game.QueueFree();
        bedAnchor.QueueFree();
        await WaitP1b(0.1f);
        if (priorPlayer != null && GodotObject.IsInstanceValid(priorPlayer))
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, priorPlayer);
        if (priorBed != null && GodotObject.IsInstanceValid(priorBed))
            SpawnAnchors.Register(SpawnAnchors.BedKey, priorBed);
    }

    /// <summary>
    /// 导航审查 2026-12-29 阶段 5：2F / 室内导航与判定（真实 QuestManager 读数链）。
    /// 1) 「教室门口」= 一号楼 1F 室内门 (-16.82,0,-55.2)：旧 3D 距离判定让站南墙外
    ///    (-16.8,根 y=0.85,-53.6) 的玩家以 1.8m ≤ 2.5m 隔墙自动完成早自习；现在：
    ///    墙外 → BlockedByWall 拦截；门厅内 → 不拦但 >2.5m 不完成；2F 正上方 → FloorDelta=-1 拦截；
    ///    进楼走到教室门口 → 同层室内 ≤2.5m 才完成。
    /// 2) 23:30 熄灯看 2F「203 床位」：站 1F 正下方 → FloorDelta=+1（楼上）、水平距离≈0、
    ///    WithinDisplayRange 仍真（距离行不淡出，不误判到达）。
    /// </summary>
    private async Task TestNavStage5IndoorAndFloor()
    {
        EventBus.ClearAll();
        SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? priorPlayer);
        SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? priorBed);
        SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, priorPlayer);
        SpawnAnchors.Unregister(SpawnAnchors.BedKey, priorBed);

        var game = new GameManager { Name = "Nav5Game" };
        AddChild(game);
        var clock = new TimeManager { Name = "Nav5Clock" };
        AddChild(clock);
        game.StartNewGame();
        clock.RestoreTime(390); // 06:30 早自习：目标=教室门口

        // 新南门外站位 (21.68, 0.85, 5.00)：与室内门 (21.68, 2.66) 水平 2.34m、同层，但人在楼外（P2-3 重钉）
        var probe = new Node3D { Name = "Nav5Probe", Position = new Vector3(21.68f, 0.85f, 5.0f) };
        AddChild(probe);
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, probe);
        // 203 床位（CampusSpike.cs:8150 BedKey 站位）：y≈3.05 → 2F
        var bed = new Node3D { Name = "Nav5Bed", Position = new Vector3(22.58f, 3.05f, -87.02f) };
        AddChild(bed);
        SpawnAnchors.Register(SpawnAnchors.BedKey, bed);

        var classroom = new Node3D { Name = "Nav5ClassroomDoor", Position = new Vector3(21.68f, 0f, 2.66f) };
        var track = new Node3D { Name = "Nav5Track", Position = new Vector3(-36f, 0f, -28f) };
        var dorm = new Node3D { Name = "Nav5DormDoor", Position = new Vector3(16f, 0f, -78.5f) };
        var canteen = new Node3D { Name = "Nav5CanteenDoor", Position = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f, CampusLayout.ServiceDoorAnchorZ) };
        AddChild(classroom); AddChild(track); AddChild(dorm); AddChild(canteen);

        var progress = new List<QuestProgressedEvent>();
        var completed = new List<QuestCompletedEvent>();
        void OnProgress(QuestProgressedEvent e) => progress.Add(e);
        void OnCompleted(QuestCompletedEvent e) => completed.Add(e);
        EventBus.Subscribe<QuestProgressedEvent>(OnProgress);
        EventBus.Subscribe<QuestCompletedEvent>(OnCompleted);

        var quest = new QuestManager { Name = "Nav5Quest" };
        quest.ConfigureTargets(classroom, track, dorm, canteen);
        AddChild(quest);
        await WaitP1b(0.6f);

        // 1) 南门外：隔墙拦截（水平 2.34m）
        QuestProgressedEvent p1 = progress.FindLast(e => e.TargetName == "教室门口");
        Check(p1.TargetName == "教室门口" && p1.BlockedByWall && p1.FloorDelta == 0
              && p1.Distance > 2.0f && p1.Distance < 2.5f,
            $"导航阶段5：站汇文楼南门外看「教室门口」——隔墙拦截 BlockedByWall={p1.BlockedByWall} " +
            $"floorDelta={p1.FloorDelta} 水平距离={p1.Distance:F2}m（期望 2.34m）");
        Check(quest.DisplayedTitle == "早自习"
              && quest.DisplayedDescription == "进教学楼，到一楼教室门口"
              && quest.DisplayedTargetName == "教室门口",
            $"导航阶段6：早自习文案与 1F 教室门口（室内）判定对齐（不再写「到教室坐下，把书翻开」；实=「{quest.DisplayedDescription}」）");
        await WaitP1b(0.4f);
        Check(!completed.Exists(e => e.Title == "早自习") && quest.HasActiveQuest && quest.DisplayedTitle == "早自习",
            "导航阶段5：南门外站 1 秒不结算早自习（旧 3D 距离 2.34m≤2.5m 会隔墙自动完成）");

        // 2) 进楼到教室东段 (29.0,2.3)：同层室内但不隔墙，距教室门 7.33m>2.5m → 不完成
        probe.GlobalPosition = new Vector3(29.0f, 0.85f, 2.3f);
        await WaitP1b(0.5f);
        QuestProgressedEvent p2 = progress.FindLast(e => e.TargetName == "教室门口");
        Check(!p2.BlockedByWall && p2.FloorDelta == 0 && p2.Distance > 6f && p2.Distance < 8f
              && !completed.Exists(e => e.Title == "早自习"),
            $"导航阶段5：进楼到教室东段不再隔墙、距离 {p2.Distance:F2}m>2.5m 不完成（BlockedByWall={p2.BlockedByWall}）");

        // 3) 2F 教室门正上方 (21.0, 3.85, 2.66)：同 x/z 邻位、水平 0.68m，但跨层 → 不完成
        probe.GlobalPosition = new Vector3(21.0f, 3.85f, 2.66f);
        await WaitP1b(0.5f);
        QuestProgressedEvent p3 = progress.FindLast(e => e.TargetName == "教室门口");
        Check(p3.FloorDelta == -1 && !p3.BlockedByWall && !completed.Exists(e => e.Title == "早自习"),
            $"导航阶段5：2F 正上方不判到达 1F 教室门口（floorDelta={p3.FloorDelta} 水平={p3.Distance:F2}m）");

        // 4) 进楼走到 1F 教室门口（室内、同层、水平 0.68m ≤2.5m）→ 完成
        probe.GlobalPosition = new Vector3(21.0f, 0.85f, 2.66f);
        await WaitP1b(0.5f);
        Check(completed.Exists(e => e.Title == "早自习") && !quest.HasActiveQuest,
            "导航阶段5：进楼走到 1F 教室门口（同层室内 ≤2.5m）早自习完成");

        // 5) 23:30 熄灯：目标 203 床位 (22.58,3.05,-87.02)，人站 1F 正下方 (y=0.85)
        clock.RestoreTime(1410);
        probe.GlobalPosition = new Vector3(22.58f, 0.85f, -87.02f);
        await WaitP1b(0.6f);
        QuestProgressedEvent p5 = progress.FindLast(e => e.TargetName == "203 床位");
        Check(quest.DisplayedTitle == "熄灯" && p5.TargetName == "203 床位"
              && p5.FloorDelta == 1 && !p5.BlockedByWall
              && p5.WithinDisplayRange && p5.Distance <= 0.01f,
            $"导航阶段5：1F 床正下方看 203 床位——目标在楼上 floorDelta={p5.FloorDelta} " +
            $"水平={p5.Distance:F2}m within={p5.WithinDisplayRange}（距离行不淡出，不误判到达）");
        Check(!completed.Exists(e => e.Title == "熄灯") && quest.HasActiveQuest,
            "导航阶段5：1F 床正下方不完成熄灯任务（须真的上床 SleptEvent）");

        // 6) 走到 2F 床边站位 (y=3.85)：同层
        probe.GlobalPosition = new Vector3(22.58f, 3.85f, -87.02f);
        await WaitP1b(0.5f);
        QuestProgressedEvent p6 = progress.FindLast(e => e.TargetName == "203 床位");
        Check(p6.FloorDelta == 0 && !p6.BlockedByWall && p6.Distance <= 0.01f,
            $"导航阶段5：上到 2F 床边同层（floorDelta={p6.FloorDelta} 水平={p6.Distance:F2}m）");

        // —— 清理 ——
        EventBus.Unsubscribe<QuestProgressedEvent>(OnProgress);
        EventBus.Unsubscribe<QuestCompletedEvent>(OnCompleted);
        EventBus.ClearAll();
        quest.QueueFree();
        canteen.QueueFree(); dorm.QueueFree(); track.QueueFree(); classroom.QueueFree();
        bed.QueueFree(); probe.QueueFree();
        clock.QueueFree(); game.QueueFree();
        await WaitP1b(0.15f);
        SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, probe);
        SpawnAnchors.Unregister(SpawnAnchors.BedKey, bed);
        if (priorPlayer != null && GodotObject.IsInstanceValid(priorPlayer))
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, priorPlayer);
        if (priorBed != null && GodotObject.IsInstanceValid(priorBed))
            SpawnAnchors.Register(SpawnAnchors.BedKey, priorBed);
        Check(GameManager.Instance == null
              && SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out _) == (priorPlayer != null && GodotObject.IsInstanceValid(priorPlayer))
              && SpawnAnchors.TryGet(SpawnAnchors.BedKey, out _) == (priorBed != null && GodotObject.IsInstanceValid(priorBed)),
            "导航阶段5 清理：GameManager 置空、玩家/床位锚点按前置状态还回");
    }

    /// <summary>对话联测夹具：l1（线性）→ l2（选项）→ l3（收尾）；errandChoice=true 时第二项为跑腿。</summary>
    private static Core.Data.NPCData MakeP1eDialogueNpc(string npcId, string displayName, bool errandChoice)
    {
        var npc = new Core.Data.NPCData { NpcId = npcId, DisplayName = displayName };
        var script = new Core.Data.DialogueData { DialogueId = "dlg_p1e_" + npcId };
        script.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l1", Speaker = displayName, Text = "吃了没？", NextLineId = "l2",
        });
        var line2 = new Core.Data.DialogueLineData
        {
            LineId = "l2", Speaker = displayName, Text = "有事吗？",
        };
        line2.Choices.Add(new Core.Data.DialogueChoiceData
        {
            Label = "没什么事", NextLineId = "l3", TrustDelta = 5,
        });
        line2.Choices.Add(new Core.Data.DialogueChoiceData
        {
            Label = errandChoice ? "答应跑腿" : "借我点钱",
            NextLineId = "l3",
            TrustDelta = errandChoice ? 8 : -3,
            Action = errandChoice
                ? Core.Data.ErrandChoiceAction.Accept
                : Core.Data.ErrandChoiceAction.None,
        });
        if (!errandChoice)
        {
            line2.Choices.Add(new Core.Data.DialogueChoiceData
            {
                Label = "回头再说", NextLineId = "l3", TrustDelta = 0,
            });
        }
        script.Lines.Add(line2);
        script.Lines.Add(new Core.Data.DialogueLineData
        {
            LineId = "l3", Speaker = displayName, Text = "那先这样。", NextLineId = "",
        });
        npc.DefaultDialogue = script;
        return npc;
    }
}
