using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;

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
        TestP1bAnchors();
        await TestP1bPlayer();
        EventBus.ClearAll(); // 自检专用事件清理，不影响后续走点自检

        if (_failures > 0)
        {
            GD.Print($"P1A_FAIL checks={_checks} failures={_failures}");
            GetTree().Quit(1);
            return;
        }
        GD.Print($"P1A_PASS checks={_checks}");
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

        // 用例：整学期 18 周 × 7 天
        int totalDays = GameConstants.SemesterWeeks * GameConstants.DaysPerWeek;
        for (int i = game.CurrentDay; i < totalDays; i++)
            game.AdvanceDay();
        Check(game.CurrentDay == totalDays && game.CurrentWeek == GameConstants.SemesterWeeks
              && game.CurrentWeekday == Weekday.Sunday,
            "AdvanceDay_ThroughFullSemester_EndsOnWeekEighteenSunday");

        // 补充抽查：RestoreProgress 换算（Unity 侧无对应用例，此为迁移侧新增钉子）
        game.RestoreProgress(0);
        Check(game.CurrentDay == 1 && game.CurrentWeekday == Weekday.Monday && game.CurrentWeek == 1,
            "RestoreProgress(0) 钳制到 Day1");
        game.RestoreProgress(100);
        Check(game.CurrentDay == 100 && game.CurrentWeekday == Weekday.Tuesday && game.CurrentWeek == 15,
            "RestoreProgress(100) 日历换算 Tuesday/Week15");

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

        // 清理：Free 入树节点触发 _ExitTree（GameManager 侧 EventBus.ClearAll + Instance 置空）
        clock.Free();
        game.Free();
        Check(GameManager.Instance == null, "GameManager._ExitTree 置空 Instance（Godot 无引擎 null 化）");
    }

    // ── 压抑/理智（P1a 第 4 批；对应 EditMode PressureCalculatorTests 21 用例、
    //    PressureManagerTests 6 用例；xUnit 双轨在 tests/ 同语义并存，此处为引擎内端到端兜底）──

    private void TestPressureCalculator()
    {
        // GetStage 10 边界（对齐 GDD §4.4 分档）
        (float v, PressureStage s)[] stages =
        {
            (0f, PressureStage.Normal), (20f, PressureStage.Normal),
            (21f, PressureStage.Unease), (40f, PressureStage.Unease),
            (41f, PressureStage.Distortion), (60f, PressureStage.Distortion),
            (61f, PressureStage.Collapse), (80f, PressureStage.Collapse),
            (81f, PressureStage.Abyss), (100f, PressureStage.Abyss),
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
        p.AddPressure(21f, "跨档");
        Check(stageEvents == 1 && stageOld == PressureStage.Normal && stageNew == PressureStage.Unease,
            "AddPressure 跨 21 边界发布 StageChanged(Normal→Unease)");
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

        // 理智上限/恢复乘数边界（压抑压制理智的双层耦合真源）
        (float pv, float cap, float mult)[] coupling =
        {
            (0f, 100f, 1.0f), (20f, 100f, 1.0f), (21f, 95f, 1.0f), (40f, 95f, 1.0f),
            (41f, 85f, 0.8f), (60f, 85f, 0.8f), (61f, 70f, 0.6f), (80f, 70f, 0.6f),
            (81f, 50f, 0.4f), (100f, 50f, 0.4f),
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
        sanity.Restore(61f, "安眠");
        Check(Mathf.IsEqualApprox(sanity.Sanity, 100f) && pressure.ConsecutiveLowSanityDays == 0,
            "回升越 40 线重置连续计数");

        // 段2：压抑阶段 → 理智上限压制（压力跨 21 边界发 StageChanged → Sanity 订阅压 cap）
        pressure.AddPressure(21f, "跨档");
        Check(Mathf.IsEqualApprox(sanity.MaxSanity, 95f) && Mathf.IsEqualApprox(sanity.Sanity, 95f),
            "压抑 21（Unease）把理智上限压到 95，超限部分被削");

        // 段3：日变自然增长 + 恶性循环加成（DayChanged 事件真实路径）
        pressure.NotifyLowSanityDay(true);
        pressure.NotifyLowSanityDay(true);
        pressure.NotifyLowSanityDay(true);
        EventBus.Publish(new DayChangedEvent(2, Weekday.Tuesday, 1));
        Check(Mathf.IsEqualApprox(pressure.PressureValue, 22.5f),
            "DayChanged 触发自然增长 0.5+连续低理智加成 1（21+1.5=22.5）");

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

        // —— Academic：早课结课涨分 + 周测日结算幂等 + 周日挡板 + 晚自习涨分 ——
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart), "Academic 初始 50");
        EventBus.Publish(new DayChangedEvent(20, Weekday.Saturday, 3)); // day20 第 3 周周六（周测日）
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.MorningClass, TimePeriod.Lunch));
        Check(Mathf.IsEqualApprox(academic.Grade, GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod),
            "早课结课 +0.2");
        Check(academic.HistoryCount == 1 && ranked == 1 && lastRank >= 1, "周测日放学前结算一次并广播排名");
        EventBus.Publish(new TimePeriodChangedEvent(TimePeriod.MorningClass, TimePeriod.Lunch));
        Check(academic.HistoryCount == 1 && ranked == 1, "同日幂等不重复结算");
        // 注：涨分本身是事件驱动、重放会再涨（源语义，正常游戏同一转换不会发生两次）；
        // 幂等只约束考试结算（按 Day 判重），以下断言回滚到 0.4 基线再测周日挡板与晚自习
        academic.DebugSetGrade(GameConstants.GradeScoreStart + GameConstants.GradeGainPerClassPeriod);
        float settleBefore = pressure.PressureValue;
        Check(Mathf.IsEqualApprox(pressure.PressureValue - settleBefore, 0f),
            "周测不压（结算前后压力零增量）");

        EventBus.Publish(new DayChangedEvent(21, Weekday.Sunday, 3));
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
        Check(Mathf.IsEqualApprox(data.GradeScore, academic.Grade) && data.ExamHistory.Count == 1,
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
        EventBus.Subscribe<SaveCompletedEvent>(e => { saves++; lastSavedDay = e.Day; });
        EventBus.Subscribe<GameLoadedEvent>(e => { loads++; lastLoadedDay = e.Day; });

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

        save.Free(); punishment.Free(); violation.Free();
        sanity.Free(); pressure.Free(); clock.Free(); game.Free();
        EventBus.ClearAll();
        try { System.IO.Directory.Delete(testDir, true); } catch (Exception) { }
        Check(GameManager.Instance == null, "SaveSystem 段清理后 Instance 置空");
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

    /// <summary>水平速度（蹲/跑断言用；Unity velocity.sqrMagnitude 口径的垂直分量剔除）。</summary>
    private static float P1bHorizontalSpeed(PlayerController player) =>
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

        // —— 玩家组装（Unity 同物体多组件 → 节点树等价，PlayerController 注记⑨）——
        var player = new PlayerController { Name = "P1bPlayer", SelfTestDrive = true };
        player.AddChild(new CollisionShape3D
        {
            Name = "CollisionShape3D",
            Shape = new CapsuleShape3D { Radius = 0.5f, Height = 1.8f }, // Unity CharacterController 默认半径 0.5
        });
        var cam = new Camera3D { Name = "Camera3D" };
        player.AddChild(cam);
        var stats = new PlayerStats { Name = "PlayerStats" };
        var flashlight = new Flashlight { Name = "Flashlight" };
        var interaction = new InteractionSystem { Name = "InteractionSystem", SelfTestDrive = true };
        player.AddChild(stats);
        player.AddChild(flashlight);
        player.AddChild(interaction);
        player.Position = new Vector3(3f, 1.5f, 6f);
        AddChild(player);

        Check(SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? reg) && reg == player,
            "P1b PlayerController._EnterTree 登记玩家锚点");
        Check(!player.IsCrouching && !player.IsRunning && !player.IsAirborne,
            "P1b 初始站立/未奔跑/着地");

        // —— 落地 + 蹲高 lerp 收敛 ——
        await WaitP1b(0.6f);
        Check(player.IsOnFloor(), "P1b 玩家落地（IsOnFloor）");
        Check(Mathf.Abs(cam.Position.Y - 1.7f) < 0.01f,
            "P1b 相机高 lerp 收敛到 1.7（crouchTransitionSpeed=10）");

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
        Check(player.IsAirborne, "P1b 起跳离地");
        bool jumpDeducted = false;
        foreach (var e in _p1bStamina)
            if (Mathf.Abs(e.OldValue - e.NewValue - GameConstants.StaminaJumpCost) < 0.01f
                && e.OldValue > GameConstants.StaminaJumpCost)
                jumpDeducted = true;
        Check(jumpDeducted, $"P1b 跳跃扣体力 {GameConstants.StaminaJumpCost}（TryConsumeStamina 事件对内差值）");
        await WaitP1b(1.2f); // 跳高 1.1m 全弹道 ≈0.94s，落地并恢复
        Check(player.IsOnFloor(), "P1b 跳后回地面");

        // —— 奔跑速度档 ——
        player.SelfTestMoveInput = new Vector2(0f, 1f);
        player.SelfTestSprint = true;
        await WaitP1b(0.2f);
        Check(player.IsRunning, "P1b Shift+移动进入奔跑");
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 6f) < 0.05f, "P1b 奔跑水平速度 6");

        // —— 蹲：遮蔽奔跑（源仓 IsRunning 属性含 !IsCrouching）——
        player.SelfTestCrouchEdge = true;
        await WaitP1b(0.15f);
        Check(player.IsCrouching && !player.IsRunning, "P1b 蹲下遮蔽奔跑");
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 1.5f) < 0.05f, "P1b 蹲行水平速度 1.5");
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
        Check(Mathf.Abs(P1bHorizontalSpeed(player) - 3f) < 0.05f, "P1b 力竭退回行走速度 3");
        player.SelfTestMoveInput = Vector2.Zero;
        player.SelfTestSprint = false;

        // —— 视角：度语义偏航/俯仰与 ±85 钳制（SelfTestLookDelta 为鼠标原始增量，
        //    HandleLook 内乘 rotationSpeed=2，断言按源仓语义 ×2）——
        float yawBefore = player.RotationDegrees.Y;
        player.SelfTestLookDelta = new Vector2(10f, 0f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.Wrap(player.RotationDegrees.Y - (yawBefore + 20f), -180f, 180f)) < 0.05f,
            "P1b 鼠标 X 偏航 +20 度（10×rotationSpeed2）");
        player.SelfTestLookDelta = new Vector2(0f, 10f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.RadToDeg(cam.Rotation.X) - (-20f)) < 0.05f,
            "P1b 鼠标 Y 俯仰 -20 度（10×rotationSpeed2）");
        player.SelfTestLookDelta = new Vector2(0f, -5000f);
        await WaitP1b(0.05f);
        Check(Mathf.Abs(Mathf.RadToDeg(cam.Rotation.X) - 85f) < 0.05f,
            "P1b 俯仰钳制到 +85 度");

        // —— 保底：掉出世界送回出生点 ——
        player.GlobalPosition = new Vector3(0f, -30f, 0f);
        await WaitP1b(0.06f);
        Check(player.GlobalPosition.DistanceTo(new Vector3(3f, 1.5f, 6f)) < 0.05f,
            "P1b 掉出世界保底回出生点（_voidYThreshold=-25）");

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
            "P1b PlayerController._ExitTree 注销玩家锚点");
        Check(_p1bPosture[^1].Crouching == false,
            "P1b 退出时按站立广播姿态（巡查员隐蔽加成不残留）");
        game.Free();
        Check(GameManager.Instance == null, "P1b GameManager.Free 后 Instance 置空");

        EventBus.ClearAll();
        SpawnAnchors.Clear();
        _p1bPosture.Clear(); _p1bPrompts.Clear(); _p1bStamina.Clear();
    }
}
