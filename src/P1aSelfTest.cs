using System;
using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Spike;

/// <summary>
/// P1a 第一批自检：EventBus 订阅/发布/退订语义 + 时间纯逻辑边界表等价断言。
/// 口径同 SpikeSelfTest：仅 headless 挂载；全过打印 P1A_PASS（不退出，让走点自检
/// 继续完成 SPIKE_PASS）；任一失败打印 P1A_FAIL 并 Quit(1)（fail-fast）。
/// 用例语义对应 Unity 仓 Assets/Tests/EditMode/Core/EventBusTests.cs（9 用例）
/// 与 TimeManagerTests.cs（28 边界 + 全覆盖 + DayStart + FormatTime 7），
/// 另补周日半休（F-0005）与 MinutesUntilNextPeriod 的最小抽查。
/// </summary>
public partial class P1aSelfTest : Node
{
    private int _failures;
    private int _checks;

    public override void _Ready()
    {
        TestEventBus();
        TestTimeRules();
        TestGameManagerFlow();
        TestGameManagerCalendar();
        TestTimeManager();
        TestPressureCalculator();
        TestPressureManager();
        TestPressureSanityIntegration();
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
}
