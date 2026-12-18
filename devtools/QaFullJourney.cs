using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.NPC;
using DormitoryNotes.Player;
using DormitoryNotes.Quest;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike;

/// <summary>
/// 临时 QA 全旅程入口（--qa-journey，日志前缀 QAJ）。
///
/// 这是**引擎辅助自动化**，不是人工通关，也不声称真人跑图：
/// - transport：把玩家直接传到当前任务锚点附近，只用于让真实 QuestManager 做距离判定；
/// - clock：只用 TimeManager.AdvanceMinutes 逐分钟推进，不调用 RestoreTime 跳天；
/// - dialogue：直接驱动真实 DialogueSystem.DebugAdvance/DebugSelectChoice，不模拟真人找 NPC；
/// - trust/hook：AddTrust 到 51、RelationshipSystem.ResetRuntime 仅用于重复解锁/遍历互斥图。
/// 本类不改任务、对话、时间、睡眠或结局规则；失败只记录，不替业务系统补判定。
/// </summary>
public partial class QaFullJourney : Node
{
    public const string RequestArg = "--qa-journey";
    public const string LogPrefix = "QAJ";

    // 报告目录不写死本机路径：默认工程内 reports/，可用 DN_QA_REPORT_DIR 覆盖。
    private static readonly string ReportDirectory = ResolveReportDirectory();
    private const string ReportFileName = "engine-journey.json";
    private const float QuestSettleSeconds = 0.35f;
    private const int MaxDialogueSteps = 80;

    private static string ResolveReportDirectory()
    {
        string env = OS.GetEnvironment("DN_QA_REPORT_DIR");
        return string.IsNullOrEmpty(env)
            ? ProjectSettings.GlobalizePath("res://reports/qa-full-playthrough-2026-12-08")
            : env;
    }

    private static readonly string[] NpcIds =
    {
        "roommate_a", "roommate_b", "roommate_c",
        "class_rep", "homeroom", "subject",
    };

    private sealed class PathAction
    {
        public string ExpectedLineId = "";
        public int ChoiceIndex = -1; // data-list index; -1 means DebugAdvance
    }

    private sealed class VisitRecord
    {
        public int Day;
        public string Weekday = "";
        public int Minute;
        public string ClockTime = "";
        public string Phase = "";
        public string Target = "";
        public string Anchor = "";
        public bool TransportOk;
        public float WaitSeconds = QuestSettleSeconds;
        public int AdvancedMinutes;
        public string TitleAtArrival = "";
        public string TargetNameAtArrival = "";
        public string DisplayedTitleAfter = "";
        public string DisplayedDescriptionAfter = "";
        public string DisplayedTargetAfter = "";
        public bool StillDisplayed;
        public bool CompletedThisVisit;
        public string Status = "";
        public string? Failure;
    }

    private sealed class DayRecord
    {
        public int Day;
        public string Weekday = "";
        public List<VisitRecord> Visits { get; } = new();
        public bool Slept;
        public int? WakeDay;
        public int? WakeMinute;
        public string? SleepFailure;
    }

    private sealed class DialogueRunRecord
    {
        public string NpcId = "";
        public string DialogueId = "";
        public string TargetLineId = "";
        public int? OptionIndex;
        public string OptionLabel = "";
        public string Outcome = "";
        public bool NormalEnd;
        public int Steps;
        public List<string> LineIds { get; set; } = new();
        public string? Failure;
    }

    private sealed class LineObservation
    {
        public string DialogueId = "";
        public string LineId = "";
        public string Speaker = "";
        public string Text = "";
        public List<string> Choices { get; } = new();
        public int Occurrences;
    }

    private sealed class TestMutationRecord
    {
        public string Kind = "";
        public string NpcId = "";
        public string DialogueId = "";
        public int? FromTrust;
        public int? ToTrust;
        public string Reason = "";
        public int Day;
        public int Minute;
    }

    private GameManager _game = null!;
    private TimeManager _clock = null!;
    private QuestManager _quest = null!;
    private DialogueSystem _dialogue = null!;
    private ContentLibrary _library = null!;
    private FirstPersonController _player = null!;
    private RelationshipSystem? _relationships;
    private DormBed? _bed;
    private EndingPanel? _ending;

    private FieldInfo? _currentLineField;
    private FieldInfo? _awaitingChoiceField;
    private FieldInfo? _visibleChoicesField;

    private readonly List<DayRecord> _days = new();
    private readonly List<DialogueRunRecord> _dialogueRuns = new();
    private readonly List<TestMutationRecord> _mutations = new();
    private readonly List<string> _events = new();
    private readonly Dictionary<string, LineObservation> _lineCatalog = new();
    private readonly HashSet<string> _dialogueScriptsSeen = new();
    private readonly List<string> _completedQuestTitles = new();

    private int _failures;
    private int _transportCount;
    private int _sleepCount;
    private int _testResetCount;
    private int _dialogueStepCount;

    private byte[]? _endingStateBackup;
    private bool _endingStateExisted;
    private string _endingStatePath = "";
    private bool _endingBackedUp;

    private DateTime _startedUtc;

    public override void _Ready()
    {
        // 2026-12-18 审查：Godot 回调不能是 async void——异常会吞掉或崩进程；
        // 改成显式 Task 入口，内部全量 try/catch，并保证最终 Quit 永远执行。
        _ = RunJourneyAsync();
    }

    private async Task RunJourneyAsync()
    {
        _startedUtc = DateTime.UtcNow;
        GD.Print($"QAJ_START engine-assisted automation; NOT a human playthrough; arg={RequestArg}");

        try
        {
            await WaitSeconds(2.0f);
            ResolveDependencies();
            BackupAndClearEndingMarker();

            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);

            // 全新运行态。StartNewGame 只走既有状态入口；天数/时钟保持本进程新开局的 1 天 06:00。
            _game.StartNewGame();
            RecordEvent("StartNewGame via GameManager.StartNewGame; no day/time restore");

            for (int day = 1; day <= 8; day++)
            {
                await RunDay(day);
                if (day < 8 && _game.CurrentDay != day + 1)
                {
                    Fail("day_advance_aborted", $"第 {day} 天结束后未进入第 {day + 1} 天，停止后续日程",
                        $"currentDay={_game.CurrentDay} time={_clock.CurrentTime}");
                    break;
                }
            }

            RecordEnding();
        }
        catch (Exception ex)
        {
            _failures++;
            GD.PrintErr($"QAJ_EXCEPTION {ex}");
            RecordEvent("EXCEPTION " + ex);
        }
        finally
        {
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
            RestoreEndingMarker();
        }

        int exitCode = _failures == 0 ? 0 : 1;
        try
        {
            string reportPath = TryWriteReport();
            int dialogues = _dialogueScriptsSeen.Count;
            int lines = _lineCatalog.Count;

            if (_failures == 0)
                GD.Print($"QAJ_PASS days={_days.Count} dialogues={dialogues} lines={lines} failures=0 report={reportPath}");
            else
                GD.Print($"QAJ_FAIL days={_days.Count} dialogues={dialogues} lines={lines} failures={_failures} report={reportPath}");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"QAJ_EXCEPTION report: {ex}");
            exitCode = 1;
        }
        finally
        {
            try
            {
                GetTree().Quit(exitCode);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"QAJ_EXCEPTION quit: {ex}");
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 依赖与基础工具
    // ─────────────────────────────────────────────────────────────

    private async Task WaitSeconds(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    private void ResolveDependencies()
    {
        _game = GameManager.Instance ?? throw new InvalidOperationException("GameManager.Instance missing");
        _clock = _game.Time ?? throw new InvalidOperationException("GameManager.Time missing");
        _quest = GetNodeOrNull<QuestManager>("../QuestManager")
                 ?? throw new InvalidOperationException("QuestManager missing");
        _dialogue = DialogueSystem.Instance ?? throw new InvalidOperationException("DialogueSystem.Instance missing");
        _relationships = RelationshipSystem.Instance;
        _ending = EndingPanel.Instance;
        _library = (GetParent() as CampusSpike)?.Library
                   ?? throw new InvalidOperationException("CampusSpike.Library missing");

        _player = GetNodeOrNull<FirstPersonController>("../Player")
                  ?? SpawnAnchors.ResolvePlayerTransform() as FirstPersonController
                  ?? GetTree().Root.FindChild("Player", true, false) as FirstPersonController
                  ?? throw new InvalidOperationException("FirstPersonController Player missing");

        _bed = GetTree().Root.FindChild("DormBed", true, false) as DormBed;
        if (_bed == null)
        {
            foreach (Node node in GetTree().Root.FindChildren("*", "", true, false))
            {
                if (node is DormBed bed)
                {
                    _bed = bed;
                    break;
                }
            }
        }

        _currentLineField = typeof(DialogueSystem).GetField("_currentLine",
            BindingFlags.Instance | BindingFlags.NonPublic);
        _awaitingChoiceField = typeof(DialogueSystem).GetField("_awaitingChoice",
            BindingFlags.Instance | BindingFlags.NonPublic);
        _visibleChoicesField = typeof(DialogueSystem).GetField("_visibleChoices",
            BindingFlags.Instance | BindingFlags.NonPublic);

        if (_currentLineField == null || _awaitingChoiceField == null || _visibleChoicesField == null)
            throw new InvalidOperationException("DialogueSystem reflection fields missing");

        if (_relationships == null)
            Fail("relationship_missing", "RelationshipSystem.Instance 缺失；hook/deep 选择可能不符合预期");
        if (_ending == null)
            Fail("ending_missing", "EndingPanel.Instance 缺失，无法验证结局");
        if (_bed == null)
            Fail("bed_missing", "场景 DormBed 未找到；day1-7 将无法执行真实睡觉路径");

        GD.Print($"QAJ_DEPS day={_game.CurrentDay} time={_clock.CurrentTime} " +
                 $"player={_player.GetPath()} bed={(_bed != null ? _bed.GetPath().ToString() : "null")} " +
                 $"ending={(_ending != null ? _ending.GetPath().ToString() : "null")}");

        if (!SpawnAnchors.TryGet(SpawnAnchors.ClassroomDoorKey, out Node3D? classroom) || classroom == null)
            Fail("classroom_anchor_missing", "ClassroomDoorKey 未注册；不会回退到楼外 ClassroomEntrance");
        else
            GD.Print($"QAJ_ANCHOR classroomDoor={classroom.GetPath()} pos={classroom.GlobalPosition}");

        if (!SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bedAnchor) || bedAnchor == null)
            Fail("bed_anchor_missing", "BedKey 未注册，1350/1410 无法传到真实床边站位");
        else
            GD.Print($"QAJ_ANCHOR bedWake={bedAnchor.GetPath()} pos={bedAnchor.GlobalPosition}");
    }

    private void OnQuestCompleted(QuestCompletedEvent e)
    {
        _completedQuestTitles.Add(e.Title);
        RecordEvent($"QUEST_COMPLETED day={_game.CurrentDay} time={_clock.CurrentTime} title={e.Title}");
    }

    private void Fail(string code, string message, string? context = null)
    {
        _failures++;
        string line = $"QAJ_FAIL code={code} {message}" +
                      (string.IsNullOrEmpty(context) ? "" : $" context={context}");
        GD.PrintErr(line);
        _events.Add(line);
    }

    private void RecordEvent(string message)
    {
        string line = $"QAJ_EVENT {message}";
        GD.Print(line);
        _events.Add(line);
    }

    private void RecordTestMutation(TestMutationRecord mutation)
    {
        _mutations.Add(mutation);
        GD.Print($"QAJ_TEST_MUTATION kind={mutation.Kind} npc={mutation.NpcId} " +
                 $"dialogue={mutation.DialogueId} trust={mutation.FromTrust}->{mutation.ToTrust} " +
                 $"day={mutation.Day} time={mutation.Minute} reason={mutation.Reason}");
    }

    // ─────────────────────────────────────────────────────────────
    // 八天日程：全部显式分钟点 + 真实锚点附近传送
    // ─────────────────────────────────────────────────────────────

    private async Task RunDay(int expectedDay)
    {
        DayRecord day = new()
        {
            Day = expectedDay,
            Weekday = _game.CurrentWeekday.ToString(),
        };
        _days.Add(day);

        if (_game.CurrentDay != expectedDay)
            Fail("day_mismatch", $"期望第 {expectedDay} 天，实际第 {_game.CurrentDay} 天");

        GD.Print($"QAJ_DAY_BEGIN day={expectedDay} weekday={day.Weekday} time={_clock.CurrentTime}");

        await Visit(day, 360, "morning_exercise", "track", SpawnAnchors.TrackCenterKey,
            new Vector3(-36f, 1f, -28f), 8f);
        await Visit(day, 390, "morning_study", "classroom", SpawnAnchors.ClassroomDoorKey, null, 2.5f);
        await Visit(day, 420, "breakfast", "canteen", SpawnAnchors.CanteenDoorKey, null, 2.5f);

        if (expectedDay == 1)
        {
            // 只跑普通可见选项：此时 07:30，早餐/午餐/占座/作业等跑腿接取窗均已关闭，
            // 且不主动接跑腿，避免 ErrandManager 的单任务槽替换日程任务显示。
            await TraverseAllNpcDialoguesAtMorningClass();
        }

        await Visit(day, 450, "morning_class", "classroom", SpawnAnchors.ClassroomDoorKey, null, 2.5f);
        await Visit(day, 720, "lunch", "canteen", SpawnAnchors.CanteenDoorKey, null, 2.5f);
        await Visit(day, 750, "noon_break", "dorm", SpawnAnchors.DoorKey,
            new Vector3(16f, 1f, -78.5f), 2.5f);

        bool sunday = _game.CurrentWeekday == Weekday.Sunday;
        await Visit(day, 840,
            sunday ? "sunday_free_track" : expectedDay == 6 ? "saturday_weekly_test" : "afternoon_class",
            sunday ? "track" : "classroom",
            sunday ? SpawnAnchors.TrackCenterKey : SpawnAnchors.ClassroomDoorKey,
            sunday ? new Vector3(-36f, 1f, -28f) : null,
            sunday ? 8f : 2.5f);

        // 第 8 天 17:30 是期末结算/结局点，不再安排后续晚自习和睡觉。
        await Visit(day, 1050, expectedDay == 8 ? "final_exam_ending" : "free_time",
            "canteen", SpawnAnchors.CanteenDoorKey, null, 2.5f);
        if (expectedDay == 8)
            return;

        await Visit(day, 1110, "evening_study", "classroom", SpawnAnchors.ClassroomDoorKey, null, 2.5f);
        await Visit(day, 1290, "dormitory_duty", "dorm", SpawnAnchors.DoorKey,
            new Vector3(16f, 1f, -78.5f), 2.5f);
        await Visit(day, 1350, "before_lights_out", "bed_wake", SpawnAnchors.BedKey, null, 2.5f);

        // 1350 的 DormStudy 是 CompleteOnSlept，而 SleepRules 只允许 LightsOut 上床；
        // 到 1410 时它会被「熄灯就寝」替换。这是日程表的既有语义，不当缺陷报。
        // 真正的判定挪到 SleepInRealBed 之后：只要睡觉让熄灯就寝结算了，就记为被取代。
        VisitRecord? beforeLights = day.Visits.Find(v => v.Minute == 1350);
        await Visit(day, 1410, "lights_out_bed", "bed_wake", SpawnAnchors.BedKey, null, 2.5f);

        if (expectedDay == 7)
            await TraverseExamEveDialogues();

        await SleepInRealBed(day);

        if (beforeLights is { Status: "PENDING_SLEEP" })
        {
            if (day.Slept)
            {
                beforeLights.Status = "SUPERSEDED_BY_LIGHTS_OUT";
                RecordEvent($"DormStudy(1350) 由 LightsOut(1410) 的睡觉结算取代 day={expectedDay}");
            }
            else
            {
                beforeLights.Status = "INCOMPLETE_BEFORE_LIGHTS_OUT";
                beforeLights.Failure = "DormStudy 在 1350-1410 未完成；1410 切到 LightsOut 后原任务被清除，且本次睡觉未发生";
                Fail("quest_not_completed", beforeLights.Failure,
                    $"day={expectedDay} minute=1410 title={beforeLights.TitleAtArrival}");
            }
        }
    }

    private async Task Visit(DayRecord day, int targetMinute, string phase, string targetKind,
        string anchorKey, Vector3? explicitPosition, float radius)
    {
        int beforeTime = _clock.CurrentTime;
        bool advanced = AdvanceTo(targetMinute, out int advancedMinutes);

        var record = new VisitRecord
        {
            Day = day.Day,
            Weekday = _game.CurrentWeekday.ToString(),
            Minute = targetMinute,
            ClockTime = TimeRules.FormatTime(targetMinute),
            Phase = phase,
            Target = $"{targetKind}:{anchorKey}",
            AdvancedMinutes = advancedMinutes,
        };
        day.Visits.Add(record);

        if (!advanced)
        {
            record.Status = "CLOCK_ADVANCE_FAILED";
            record.Failure = $"无法从 {_clock.CurrentTime} 正向推进到 {targetMinute}";
            Fail("clock_advance_failed", record.Failure, $"day={day.Day} phase={phase}");
            return;
        }

        record.TitleAtArrival = _quest.DisplayedTitle;
        record.TargetNameAtArrival = _quest.DisplayedTargetName;
        int completedBefore = _completedQuestTitles.Count;

        Vector3? destination = ResolveTransportPosition(anchorKey, explicitPosition, targetKind);
        if (destination.HasValue)
        {
            TransportPlayer(destination.Value, targetKind, day.Day, targetMinute);
            record.TransportOk = true;
            record.Anchor = DescribeAnchor(anchorKey);
        }
        else
        {
            record.TransportOk = false;
            record.Failure = $"缺少或无法解析锚点 {anchorKey}";
            Fail("transport_anchor_missing", record.Failure, $"day={day.Day} phase={phase} key={anchorKey}");
        }

        await WaitSeconds(QuestSettleSeconds);

        record.DisplayedTitleAfter = _quest.DisplayedTitle;
        record.DisplayedDescriptionAfter = _quest.DisplayedDescription;
        record.DisplayedTargetAfter = _quest.DisplayedTargetName;
        record.StillDisplayed = _quest.HasDisplayedQuest;

        for (int i = completedBefore; i < _completedQuestTitles.Count; i++)
        {
            if (_completedQuestTitles[i] == record.TitleAtArrival)
            {
                record.CompletedThisVisit = true;
                break;
            }
        }

        if (string.IsNullOrEmpty(record.TitleAtArrival))
        {
            record.Status = "NO_SCHEDULED_QUEST";
        }
        else if (record.CompletedThisVisit)
        {
            record.Status = "COMPLETED";
        }
        else if (record.TitleAtArrival.Contains("睡前准备") || record.TitleAtArrival.Contains("熄灯就寝"))
        {
            record.Status = "PENDING_SLEEP";
        }
        else
        {
            record.Status = "INCOMPLETE_AFTER_TRANSPORT";
            record.Failure = $"到达后等待 {QuestSettleSeconds:0.##}s，任务仍未完成";
            Fail("quest_not_completed", record.Failure,
                $"day={day.Day} time={targetMinute} title={record.TitleAtArrival} " +
                $"displayedAfter={record.DisplayedTitleAfter} still={record.StillDisplayed}");
        }

        GD.Print($"QAJ_VISIT day={day.Day} {record.ClockTime} phase={phase} target={record.Target} " +
                 $"transport={record.TransportOk} title=\"{record.TitleAtArrival}\" " +
                 $"displayed=\"{record.DisplayedTitleAfter}\" still={record.StillDisplayed} " +
                 $"completed={record.CompletedThisVisit} status={record.Status} " +
                 $"clock={beforeTime}->{_clock.CurrentTime}");
    }

    private bool AdvanceTo(int targetMinute, out int advancedMinutes)
    {
        advancedMinutes = 0;
        if (_clock.CurrentTime == targetMinute)
            return true;
        if (_clock.CurrentTime > targetMinute)
            return false;

        advancedMinutes = targetMinute - _clock.CurrentTime;
        _clock.AdvanceMinutes(advancedMinutes);
        return _clock.CurrentTime == targetMinute;
    }

    private Vector3? ResolveTransportPosition(string anchorKey, Vector3? explicitPosition, string targetKind)
    {
        // 教室只接受真实 ClassroomDoorKey。显式坐标只用于任务表中本来就写死的操场/宿舍门兜底，
        // 但仍优先使用已登记锚点，避免误用楼外 ClassroomEntrance。
        if (SpawnAnchors.TryGet(anchorKey, out Node3D? anchor) && anchor != null)
        {
            float heightOffset = targetKind == "bed_wake" ? 0f : 1f;
            return anchor.GlobalPosition + new Vector3(0f, heightOffset, 0f);
        }

        if (anchorKey == SpawnAnchors.ClassroomDoorKey || anchorKey == SpawnAnchors.BedKey)
            return null;

        return explicitPosition;
    }

    private string DescribeAnchor(string key)
    {
        if (!SpawnAnchors.TryGet(key, out Node3D? anchor) || anchor == null)
            return key + ":missing";
        return $"{key}:{anchor.GetPath()}@{anchor.GlobalPosition}";
    }

    private void TransportPlayer(Vector3 position, string target, int day, int minute)
    {
        _player.ApplySave(position, _player.RotationDegrees.Y);
        _player.Velocity = Vector3.Zero;
        _transportCount++;
        GD.Print($"QAJ_TRANSPORT engine-assisted teleport (NOT human running) day={day} " +
                 $"time={TimeRules.FormatTime(minute)} target={target} position={position}");
    }

    private async Task SleepInRealBed(DayRecord day)
    {
        if (_bed == null || !GodotObject.IsInstanceValid(_bed))
        {
            day.SleepFailure = "DormBed unavailable";
            Fail("sleep_unavailable", day.SleepFailure, $"day={day.Day}");
            await EmergencyAdvanceToNextMorning(day);
            return;
        }

        int beforeDay = _game.CurrentDay;
        int beforeTime = _clock.CurrentTime;
        _bed.Interact(_player); // 真实 DormBed.Interact -> SleptEvent + AdvanceMinutes + ApplyWake
        _sleepCount++;
        await WaitSeconds(QuestSettleSeconds);

        // 真实 DormBed.Interact 把钟推到次日 DayStartTime；随后 0.35s 的结算等待里
        // TimeManager 仍会走 1 分钟，所以判据必须是「进入新的一天且仍在清晨时段」，
        // 而不是死盯 330 这一分钟——否则一次正常的睡觉会被记成 sleep_failed，
        // 再触发 emergency 续钟，把整天整天地点跳掉。
        day.Slept = _game.CurrentDay == beforeDay + 1 && _clock.CurrentPeriod == TimePeriod.Dawn;
        day.WakeDay = _game.CurrentDay;
        day.WakeMinute = _clock.CurrentTime;

        GD.Print($"QAJ_SLEEP real DormBed.Interact day={beforeDay} {beforeTime}->{_clock.CurrentTime} " +
                 $"wakeDay={_game.CurrentDay} slept={day.Slept}");

        if (!day.Slept)
        {
            day.SleepFailure = "DormBed.Interact 未把时钟推进到次日清晨（Dawn）";
            Fail("sleep_failed", day.SleepFailure,
                $"day={beforeDay} currentDay={_game.CurrentDay} time={_clock.CurrentTime} period={_clock.CurrentPeriod}");
            await EmergencyAdvanceToNextMorning(day);
        }
    }

    /// <summary>
    /// 仅在真实床交互失败后用于继续收集后续日期证据；明确标记为 emergency clock continuation，
    /// 绝不冒充睡眠成功。正常路径不会走到这里。
    /// </summary>
    private async Task EmergencyAdvanceToNextMorning(DayRecord day)
    {
        int guard = 0;
        int startingDay = day.Day;
        while (guard++ < GameConstants.MinutesPerDay + GameConstants.DayStartTime + 5)
        {
            // 只要已经落到「新的一天 + 清晨」就停；死盯 330 会再多绕一整天，
            // 把 day+1 变成 day+2，后续日程全部错位。
            if (_game.CurrentDay > startingDay && _clock.CurrentPeriod == TimePeriod.Dawn)
                break;
            _clock.AdvanceMinutes(1);
        }

        day.WakeDay = _game.CurrentDay;
        day.WakeMinute = _clock.CurrentTime;
        RecordEvent($"QAJ_SLEEP_FALLBACK emergency AdvanceMinutes continuation (not bed, not human) " +
                    $"day={day.Day} nowDay={_game.CurrentDay} time={_clock.CurrentTime}");
        await WaitSeconds(QuestSettleSeconds);
    }

    private void RecordEnding()
    {
        bool open = _ending?.IsOpen == true;
        string track = _ending?.LastTrack.ToString() ?? "";
        bool cutscene = _game.CurrentState == GameState.Cutscene;
        string title = "";

        if (_ending != null)
        {
            Label? titleLabel = _ending.FindChild("Title", true, false) as Label;
            title = titleLabel?.Text ?? "";
        }

        GD.Print($"QAJ_ENDING day={_game.CurrentDay} time={_clock.CurrentTime} open={open} " +
                 $"lastTrack={track} title=\"{title}\" cutscene={cutscene} state={_game.CurrentState}");

        if (!open)
            Fail("ending_not_open", "第 8 天 17:30 EndingPanel 未打开",
                $"day={_game.CurrentDay} time={_clock.CurrentTime} state={_game.CurrentState}");
        if (open && !cutscene)
            Fail("ending_not_cutscene", "EndingPanel 已打开但 GameManager 未进入 Cutscene",
                $"state={_game.CurrentState}");
    }

    // ─────────────────────────────────────────────────────────────
    // 六 NPC × default/hook/deep 图遍历
    // ─────────────────────────────────────────────────────────────

    private async Task TraverseAllNpcDialoguesAtMorningClass()
    {
        // 上一段 Visit(420) 结算后时钟已自然越过 420；先把钟正向推到 450 再判守卫，
        // 否则守卫拿到的是 421/Breakfast，报出一条假的 dialogue_phase_time。
        if (_clock.CurrentTime < 450)
            AdvanceTo(450, out _);

        if (_clock.CurrentTime != 450 || _clock.CurrentPeriod != TimePeriod.MorningClass)
            Fail("dialogue_phase_time", "NPC 图遍历不在 day1 07:30 MorningClass",
                $"day={_game.CurrentDay} time={_clock.CurrentTime} period={_clock.CurrentPeriod}");
        RecordEvent("Dialogue graph phase at day1 450; no errand accepted; hook -> default -> deep per NPC");

        for (int i = 0; i < NpcIds.Length; i++)
        {
            string npcId = NpcIds[i];
            NPCData npc = _library.NpcById(npcId)
                          ?? throw new InvalidOperationException("NPC missing from library: " + npcId);

            DialogueData defaultDialogue = npc.DefaultDialogue
                                           ?? throw new InvalidOperationException("DefaultDialogue missing: " + npcId);
            DialogueData hook = _library.DialogueById("dlg_" + npcId + "_hook")
                                ?? throw new InvalidOperationException("hook missing: " + npcId);
            DialogueData deep = _library.DialogueById("dlg_" + npcId + "_deep")
                                ?? throw new InvalidOperationException("deep missing: " + npcId);

            // 选择器顺序为 hook > deep > default。每个 hook 分支都需清掉一次性完成标记，
            // 否则第二次 StartDialogue 会回落。ResetRuntime 会同时清关系内存账，报告如实披露。
            foreach (DialogueTarget target in EnumerateTargets(hook))
                await RunDialogueTarget(npc, hook, target, resetRuntimeBeforeStart: true, trustTarget: null);

            EnsureHookSettledForDefault(npcId, hook.DialogueId);

            // 默认图重复跑前把 trust 调回 20，避免某些选项累计到 51 后选择器改选 deep。
            foreach (DialogueTarget target in EnumerateTargets(defaultDialogue))
                await RunDialogueTarget(npc, defaultDialogue, target, resetRuntimeBeforeStart: false, trustTarget: 20);

            // 仅测试解锁：AddTrust 到 51，不修改 DeepUnlockTrust 或任何业务条件。
            foreach (DialogueTarget target in EnumerateTargets(deep))
                await RunDialogueTarget(npc, deep, target, resetRuntimeBeforeStart: false, trustTarget: 51);
        }

        await Task.CompletedTask;
    }

    private void EnsureHookSettledForDefault(string npcId, string hookId)
    {
        if (_relationships == null || _relationships.IsHookDone(hookId))
            return;

        RecordTestMutation(new TestMutationRecord
        {
            Kind = "ReportDialogueFinished(test selector cleanup)",
            NpcId = npcId,
            DialogueId = hookId,
            Day = _game.CurrentDay,
            Minute = _clock.CurrentTime,
            Reason = "hook 遍历未能正常结束；为进入 default 选择器而补齐一次性结算标记，不改变对话数据",
        });
        _relationships.ReportDialogueFinished(hookId, npcId);
    }

    private async Task TraverseExamEveDialogues()
    {
        if (_game.CurrentDay != 7 || _clock.CurrentTime != 1410 ||
            _clock.CurrentPeriod != TimePeriod.LightsOut)
        {
            Fail("exam_eve_time", "考前夜图遍历条件不是 day7 1410 LightsOut",
                $"day={_game.CurrentDay} time={_clock.CurrentTime} period={_clock.CurrentPeriod}");
        }

        DialogueData examEve = _library.DialogueById("dlg_exam_eve")
                               ?? throw new InvalidOperationException("dlg_exam_eve missing");
        NPCData npc = _library.NpcById(NpcIds[0])
                      ?? throw new InvalidOperationException("exam eve host NPC missing");

        RecordEvent("Exam eve: all choice targets, including three start options; ResetRuntime before each run");

        // 每个目标前都 ResetRuntime，确保一次性 dlg_exam_eve 可再次被选择。
        foreach (DialogueTarget target in EnumerateTargets(examEve))
            await RunDialogueTarget(npc, examEve, target, resetRuntimeBeforeStart: true, trustTarget: null);

        await Task.CompletedTask;
    }

    private sealed class DialogueTarget
    {
        public string LineId = "";
        public int OptionIndex = -1;
        public string OptionLabel = "";
        public bool HasOption;
    }

    private static IEnumerable<DialogueTarget> EnumerateTargets(DialogueData script)
    {
        bool anyChoice = false;
        foreach (DialogueLineData line in script.Lines)
        {
            if (line.Choices == null || line.Choices.Count == 0)
                continue;

            anyChoice = true;
            for (int i = 0; i < line.Choices.Count; i++)
            {
                yield return new DialogueTarget
                {
                    LineId = line.LineId,
                    OptionIndex = i,
                    OptionLabel = line.Choices[i]?.Label ?? "",
                    HasOption = true,
                };
            }
        }

        // 无选项脚本（多数 deep）只需线性走一遍；起点就是 start，
        // 否则收尾的 ValidateCurrentLine 会拿空串去比 "start" 报假偏离。
        if (!anyChoice)
            yield return new DialogueTarget { LineId = "start" };
    }

    private async Task RunDialogueTarget(NPCData npc, DialogueData script, DialogueTarget target,
        bool resetRuntimeBeforeStart, int? trustTarget)
    {
        Dictionary<string, DialogueLineData> lines = BuildLineMapAndValidate(script);
        List<PathAction>? path = FindShortestPath(script, lines, target.LineId, out string? pathFailure);

        if (pathFailure != null)
        {
            Fail("dialogue_graph", pathFailure, $"dialogue={script.DialogueId} target={target.LineId}");
            AddRunRecord(npc.NpcId, script.DialogueId, target, "FAIL", false, 0,
                new List<string>(), pathFailure);
            return;
        }

        if (path == null)
        {
            string message = $"无法从 start 到达 line={target.LineId}";
            Fail("dialogue_unreachable", message, $"dialogue={script.DialogueId}");
            AddRunRecord(npc.NpcId, script.DialogueId, target, "FAIL", false, 0,
                new List<string>(), message);
            return;
        }

        if (resetRuntimeBeforeStart)
        {
            _relationships?.ResetRuntime();
            _testResetCount++;
            RecordTestMutation(new TestMutationRecord
            {
                Kind = "RelationshipSystem.ResetRuntime",
                NpcId = npc.NpcId,
                DialogueId = script.DialogueId,
                Day = _game.CurrentDay,
                Minute = _clock.CurrentTime,
                Reason = "TEST ONLY: clear one-time hook/exam-eve marker for another branch run; also clears runtime relationship memory",
            });
        }

        if (trustTarget.HasValue)
        {
            int before = _dialogue.GetTrust(npc.NpcId);
            int delta = trustTarget.Value - before;
            if (delta != 0)
            {
                _dialogue.AddTrust(npc.NpcId, delta);
                RecordTestMutation(new TestMutationRecord
                {
                    Kind = "DialogueSystem.AddTrust",
                    NpcId = npc.NpcId,
                    DialogueId = script.DialogueId,
                    FromTrust = before,
                    ToTrust = _dialogue.GetTrust(npc.NpcId),
                    Day = _game.CurrentDay,
                    Minute = _clock.CurrentTime,
                    Reason = trustTarget.Value == RelationshipSystem.DeepUnlockTrust
                        ? "TEST ONLY: unlock deep dialogue at Trust>=51"
                        : "TEST ONLY: keep default selector below deep threshold between repeated branch runs",
                });
            }
        }

        // 每次 StartDialogue 前恢复 Playing；上一次异常残留对话先走真实告辞出口清理。
        if (_dialogue.IsActive)
            _dialogue.RequestFarewell();
        _game.ChangeState(GameState.Playing);

        _dialogue.StartDialogue(npc);
        _dialogueStepCount = 0;

        var run = new DialogueRunRecord
        {
            NpcId = npc.NpcId,
            DialogueId = script.DialogueId,
            TargetLineId = target.LineId,
            OptionIndex = target.HasOption ? target.OptionIndex : null,
            OptionLabel = target.OptionLabel,
        };
        _dialogueRuns.Add(run);

        if (!_dialogue.IsActive || _dialogue.LastDialogueId != script.DialogueId)
        {
            string message = $"StartDialogue 选中了 {_dialogue.LastDialogueId}，期望 {script.DialogueId}";
            run.Outcome = "FAIL_WRONG_SCRIPT";
            run.Failure = message;
            Fail("dialogue_selection", message, $"npc={npc.NpcId}");
            CleanupDialogue();
            return;
        }

        _dialogueScriptsSeen.Add(script.DialogueId);

        try
        {
            // 先沿最短路径到目标 line；路径上的每个选择按 BFS 结果执行。
            foreach (PathAction action in path)
            {
                if (!ValidateCurrentLine(action.ExpectedLineId, run))
                {
                    // 偏离也必须走真实告辞出口：留在 Dialogue 态会让
                    // QuestManager._Process 的 Playing 门禁此后永不判到达，
                    // 于是「一条偏离」伪装成「后面每天每个任务都没完成」。
                    CleanupDialogue();
                    return;
                }
                if (!ExecuteAction(action.ChoiceIndex, script, run, out string? error, out bool skipped))
                {
                    run.Outcome = skipped ? "SKIP_UNAVAILABLE_ERRAND" : "FAIL_PATH_ACTION";
                    run.Failure = error;
                    if (!skipped)
                        Fail("dialogue_path_action", error!, $"dialogue={script.DialogueId}");
                    else
                        RecordEvent($"SKIP unavailable errand path option dialogue={script.DialogueId} line={action.ExpectedLineId}");
                    CleanupDialogue();
                    return;
                }

                if (_dialogue.IsActive)
                    ObserveCurrentLine(script, run);
            }

            if (!_dialogue.IsActive)
            {
                string message = "到达目标 line 前对话已结束（可能存在断链）";
                run.Outcome = "FAIL_EARLY_END";
                run.Failure = message;
                Fail("dialogue_early_end", message, $"dialogue={script.DialogueId} target={target.LineId}");
                CleanupDialogue();
                return;
            }

            if (!ValidateCurrentLine(target.LineId, run))
            {
                CleanupDialogue();
                return;
            }

            if (target.HasOption)
            {
                if (!ExecuteAction(target.OptionIndex, script, run, out string? targetError, out bool targetSkipped))
                {
                    run.Outcome = targetSkipped ? "SKIP_UNAVAILABLE_ERRAND" : "FAIL_TARGET_OPTION";
                    run.Failure = targetError;
                    if (!targetSkipped)
                        Fail("dialogue_target_option", targetError!,
                            $"dialogue={script.DialogueId} line={target.LineId} option={target.OptionIndex}");
                    else
                        RecordEvent($"SKIP unavailable errand option dialogue={script.DialogueId} line={target.LineId} index={target.OptionIndex}");
                    CleanupDialogue();
                    return;
                }
            }

            // 目标选项之后：其余含选项 line 一律选 0，线性句继续 DebugAdvance，直到结束。
            var postTargetSeen = new HashSet<string>();
            while (_dialogue.IsActive)
            {
                if (_dialogueStepCount >= MaxDialogueSteps)
                {
                    string message = $"超过 {MaxDialogueSteps} 步，疑似 loop；强制结束本次运行";
                    run.Outcome = "FAIL_STEP_LIMIT_OR_LOOP";
                    run.Failure = message;
                    Fail("dialogue_loop", message, $"dialogue={script.DialogueId} target={target.LineId}");
                    CleanupDialogue();
                    return;
                }

                DialogueLineData line = ReadCurrentLine();
                if (!postTargetSeen.Add(line.LineId))
                {
                    string message = $"目标分支后再次遇到 line={line.LineId}，默认 0 选项路径存在 loop";
                    run.Outcome = "FAIL_LOOP";
                    run.Failure = message;
                    Fail("dialogue_loop", message, $"dialogue={script.DialogueId} target={target.LineId}");
                    CleanupDialogue();
                    return;
                }

                ObserveCurrentLine(script, run);
                int choiceIndex = ReadAwaitingChoice() ? 0 : -1;
                if (!ExecuteAction(choiceIndex, script, run, out string? error, out bool skipped))
                {
                    run.Outcome = skipped ? "SKIP_UNAVAILABLE_ERRAND" : "FAIL_DEFAULT_ACTION";
                    run.Failure = error;
                    if (!skipped)
                        Fail("dialogue_default_action", error!, $"dialogue={script.DialogueId}");
                    CleanupDialogue();
                    return;
                }
            }

            run.NormalEnd = !_dialogue.IsActive && _game.CurrentState == GameState.Playing;
            run.Steps = _dialogueStepCount;
            run.Outcome = run.NormalEnd ? "PASS" : "FAIL_ABNORMAL_END";
            if (!run.NormalEnd)
            {
                run.Failure = $"结束状态异常 active={_dialogue.IsActive} state={_game.CurrentState}";
                Fail("dialogue_end", run.Failure, $"dialogue={script.DialogueId}");
            }
        }
        catch (Exception ex)
        {
            run.Outcome = "EXCEPTION";
            run.Failure = ex.ToString();
            run.Steps = _dialogueStepCount;
            Fail("dialogue_exception", ex.Message, $"dialogue={script.DialogueId}");
            CleanupDialogue();
        }
    }

    private Dictionary<string, DialogueLineData> BuildLineMapAndValidate(DialogueData script)
    {
        var map = new Dictionary<string, DialogueLineData>();
        foreach (DialogueLineData line in script.Lines)
        {
            if (line == null)
            {
                Fail("dialogue_bad_data", "null line", $"dialogue={script.DialogueId}");
                continue;
            }

            if (string.IsNullOrEmpty(line.LineId) || !map.TryAdd(line.LineId, line))
                Fail("dialogue_bad_data", $"空或重复 LineId={line.LineId}", $"dialogue={script.DialogueId}");

            if (line.Choices == null || line.Choices.Count == 0)
            {
                ValidateNext(script, line.LineId, line.NextLineId, "advance");
            }
            else
            {
                for (int i = 0; i < line.Choices.Count; i++)
                {
                    DialogueChoiceData choice = line.Choices[i];
                    if (choice == null)
                    {
                        Fail("dialogue_bad_data", $"null choice at {line.LineId}[{i}]", $"dialogue={script.DialogueId}");
                        continue;
                    }
                    ValidateNext(script, line.LineId, choice.NextLineId, $"choice[{i}]={choice.Label}");
                }
            }
        }

        if (!map.ContainsKey("start"))
            Fail("dialogue_bad_data", "缺少 start line", $"dialogue={script.DialogueId}");
        return map;
    }

    private void ValidateNext(DialogueData script, string lineId, string nextId, string edge)
    {
        if (!string.IsNullOrEmpty(nextId) && script.Lines.Find(l => l.LineId == nextId) == null)
        {
            Fail("dialogue_bad_link", $"找不到 NextLineId={nextId}",
                $"dialogue={script.DialogueId} line={lineId} edge={edge}");
        }
    }

    private List<PathAction>? FindShortestPath(DialogueData script,
        Dictionary<string, DialogueLineData> map, string targetLineId, out string? failure)
    {
        failure = null;
        if (string.IsNullOrEmpty(targetLineId))
            targetLineId = "start";
        if (!map.ContainsKey(targetLineId))
        {
            failure = $"目标 line 不存在：{targetLineId}";
            return null;
        }
        if (!map.ContainsKey("start"))
            return null;

        var previous = new Dictionary<string, (string From, int ChoiceIndex)>();
        var queue = new Queue<string>();
        queue.Enqueue("start");

        while (queue.Count > 0)
        {
            string currentId = queue.Dequeue();
            if (currentId == targetLineId)
                break;
            if (!map.TryGetValue(currentId, out DialogueLineData? line))
                continue;

            var edges = new List<(string Next, int Choice)>();
            if (line.Choices == null || line.Choices.Count == 0)
            {
                if (!string.IsNullOrEmpty(line.NextLineId))
                    edges.Add((line.NextLineId, -1));
            }
            else
            {
                for (int i = 0; i < line.Choices.Count; i++)
                {
                    string next = line.Choices[i]?.NextLineId ?? "";
                    if (!string.IsNullOrEmpty(next))
                        edges.Add((next, i));
                }
            }

            foreach ((string next, int choice) in edges)
            {
                if (!map.ContainsKey(next) || previous.ContainsKey(next) || next == "start")
                    continue;
                previous[next] = (currentId, choice);
                queue.Enqueue(next);
            }
        }

        if (targetLineId == "start")
            return new List<PathAction>();
        if (!previous.ContainsKey(targetLineId))
            return null;

        var reversed = new List<PathAction>();
        string cursor = targetLineId;
        int guard = 0;
        while (cursor != "start")
        {
            if (++guard > MaxDialogueSteps || !previous.TryGetValue(cursor, out var prev))
            {
                failure = "最短路径回溯失败或成环";
                return null;
            }
            reversed.Add(new PathAction { ExpectedLineId = prev.From, ChoiceIndex = prev.ChoiceIndex });
            cursor = prev.From;
        }
        reversed.Reverse();
        return reversed;
    }

    private bool ValidateCurrentLine(string expectedLineId, DialogueRunRecord run)
    {
        if (!_dialogue.IsActive)
        {
            string message = $"期望 line={expectedLineId}，但对话已结束";
            run.Outcome = "FAIL_EARLY_END";
            run.Failure = message;
            Fail("dialogue_early_end", message, $"dialogue={run.DialogueId}");
            return false;
        }

        string actual = ReadCurrentLine().LineId;
        if (actual != expectedLineId)
        {
            string message = $"路径偏离：期望 line={expectedLineId}，实际={actual}";
            run.Outcome = "FAIL_PATH_MISMATCH";
            run.Failure = message;
            Fail("dialogue_path_mismatch", message, $"dialogue={run.DialogueId}");
            return false;
        }

        ObserveCurrentLine(run.DialogueId, run);
        return true;
    }

    private bool ExecuteAction(int dataChoiceIndex, DialogueData script, DialogueRunRecord run,
        out string? error, out bool skipped)
    {
        error = null;
        skipped = false;
        if (!_dialogue.IsActive)
        {
            error = "对话未激活，无法执行动作";
            return false;
        }

        DialogueLineData line = ReadCurrentLine();
        if (dataChoiceIndex < 0)
        {
            if (ReadAwaitingChoice())
            {
                error = $"line={line.LineId} 等待选项，但路径要求线性 advance";
                return false;
            }
            _dialogue.DebugAdvance();
            _dialogueStepCount++;
            run.Steps = _dialogueStepCount;
            return true;
        }

        if (!ReadAwaitingChoice())
        {
            error = $"line={line.LineId} 不等待选项，无法选择 dataIndex={dataChoiceIndex}";
            return false;
        }
        if (line.Choices == null || dataChoiceIndex >= line.Choices.Count)
        {
            error = $"data choice index 越界 line={line.LineId} index={dataChoiceIndex}";
            return false;
        }

        DialogueChoiceData requested = line.Choices[dataChoiceIndex];
        IList visible = ReadVisibleChoices();
        int visibleIndex = -1;
        for (int i = 0; i < visible.Count; i++)
        {
            if (ReferenceEquals(visible[i], requested))
            {
                visibleIndex = i;
                break;
            }
        }

        if (visibleIndex < 0)
        {
            skipped = requested.Action != ErrandChoiceAction.None;
            error = $"选项当前不可见 line={line.LineId} dataIndex={dataChoiceIndex} " +
                    $"label={requested.Label} action={requested.Action}";
            return false;
        }

        if (visibleIndex >= 4) // DialogueSystem.MaxDisplayedChoices，DebugSelectChoice 同样拒绝
        {
            error = $"选项可见但超过面板/Debug 上限 4：visibleIndex={visibleIndex}";
            return false;
        }

        _dialogue.DebugSelectChoice(visibleIndex);
        _dialogueStepCount++;
        run.Steps = _dialogueStepCount;
        return true;
    }

    private DialogueLineData ReadCurrentLine()
    {
        return (_currentLineField!.GetValue(_dialogue) as DialogueLineData)
               ?? throw new InvalidOperationException("DialogueSystem._currentLine is null while active");
    }

    private bool ReadAwaitingChoice() =>
        _awaitingChoiceField!.GetValue(_dialogue) is bool value && value;

    private IList ReadVisibleChoices() =>
        (_visibleChoicesField!.GetValue(_dialogue) as IList)
        ?? throw new InvalidOperationException("DialogueSystem._visibleChoices unavailable");

    private void ObserveCurrentLine(DialogueData script, DialogueRunRecord run)
    {
        ObserveCurrentLine(script.DialogueId, run);
    }

    private void ObserveCurrentLine(string dialogueId, DialogueRunRecord run)
    {
        DialogueLineData line = ReadCurrentLine();
        if (!run.LineIds.Contains(line.LineId))
            run.LineIds.Add(line.LineId);

        string key = dialogueId + "/" + line.LineId;
        if (!_lineCatalog.TryGetValue(key, out LineObservation? observation))
        {
            observation = new LineObservation
            {
                DialogueId = dialogueId,
                LineId = line.LineId,
                Speaker = line.Speaker,
                Text = line.Text,
            };
            if (line.Choices != null)
            {
                foreach (DialogueChoiceData choice in line.Choices)
                    observation.Choices.Add(choice?.Label ?? "");
            }
            _lineCatalog[key] = observation;
        }
        observation.Occurrences++;
    }

    private void CleanupDialogue()
    {
        if (_dialogue.IsActive)
            _dialogue.RequestFarewell();
        _game.ChangeState(GameState.Playing);
    }

    private void AddRunRecord(string npcId, string dialogueId, DialogueTarget target,
        string outcome, bool normalEnd, int steps, List<string> lineIds, string? failure)
    {
        _dialogueRuns.Add(new DialogueRunRecord
        {
            NpcId = npcId,
            DialogueId = dialogueId,
            TargetLineId = target.LineId,
            OptionIndex = target.HasOption ? target.OptionIndex : null,
            OptionLabel = target.OptionLabel,
            Outcome = outcome,
            NormalEnd = normalEnd,
            Steps = steps,
            LineIds = lineIds,
            Failure = failure,
        });
    }

    // ─────────────────────────────────────────────────────────────
    // 结局标记隔离与 JSON 报告
    // ─────────────────────────────────────────────────────────────

    private void BackupAndClearEndingMarker()
    {
        _endingStatePath = ProjectSettings.GlobalizePath("user://ending_state.cfg");
        _endingStateExisted = File.Exists(_endingStatePath);
        if (_endingStateExisted)
            _endingStateBackup = File.ReadAllBytes(_endingStatePath);
        EndingPanel.ClearEndingState();
        _endingBackedUp = true;
        RecordEvent("Ending HasReached marker backed up and cleared only for this QA process; restored on exit");
    }

    private void RestoreEndingMarker()
    {
        if (!_endingBackedUp || string.IsNullOrEmpty(_endingStatePath))
            return;

        try
        {
            if (_endingStateExisted && _endingStateBackup != null)
            {
                File.WriteAllBytes(_endingStatePath, _endingStateBackup);
            }
            else if (!_endingStateExisted && File.Exists(_endingStatePath))
            {
                // 只删除本次 QA 新生成的临时 marker；原文件不存在，finally 中恢复“不存在”状态。
                File.Delete(_endingStatePath);
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"QAJ_EXCEPTION restore ending marker failed: {ex}");
            _failures++;
        }
        finally
        {
            _endingBackedUp = false;
        }
    }

    private string TryWriteReport()
    {
        try
        {
            Directory.CreateDirectory(ReportDirectory);
            string path = Path.Combine(ReportDirectory, ReportFileName);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            var report = new
            {
                schema = "qa-full-journey-engine-v1",
                runKind = "ENGINE_ASSISTED_AUTOMATION_NOT_HUMAN_PLAYTHROUGH",
                entry = "QaFullJourney",
                commandArg = RequestArg,
                logPrefix = "QAJ",
                startedAtUtc = _startedUtc,
                finishedAtUtc = DateTime.UtcNow,
                durationSeconds = (DateTime.UtcNow - _startedUtc).TotalSeconds,
                disclosure = new
                {
                    transport = "Player.ApplySave directly to real quest anchors/bed wake spot; not human movement",
                    clock = "TimeManager.AdvanceMinutes only; no RestoreTime day jumps",
                    dialogue = "StartDialogue + reflection reads + DebugAdvance/DebugSelectChoice; not physical NPC interaction",
                    trust = "AddTrust to 51 for deep unlock; additional returns to 20 keep default selector stable",
                    reset = "RelationshipSystem.ResetRuntime only for repeatable hook/exam-eve graph coverage",
                    sleep = "DormBed.Interact publishes real SleptEvent and uses real clock progression",
                },
                summary = new
                {
                    expectedDays = 8,
                    daysRecorded = _days.Count,
                    dialogueScripts = _dialogueScriptsSeen.Count,
                    dialogueRuns = _dialogueRuns.Count,
                    uniqueLines = _lineCatalog.Count,
                    completedQuestEvents = _completedQuestTitles.Count,
                    transports = _transportCount,
                    realBedInteractions = _sleepCount,
                    relationshipResets = _testResetCount,
                    failures = _failures,
                    exitCode = _failures == 0 ? 0 : 1,
                },
                dependencies = new
                {
                    gameManager = _game?.GetPath().ToString(),
                    timeManager = _clock?.GetPath().ToString(),
                    questManager = _quest?.GetPath().ToString(),
                    dialogueSystem = _dialogue?.GetPath().ToString(),
                    player = _player?.GetPath().ToString(),
                    bed = _bed?.GetPath().ToString(),
                    endingPanel = _ending?.GetPath().ToString(),
                    libraryNpcCount = _library?.NpcAssets.Count,
                    classroomDoor = DescribeAnchor(SpawnAnchors.ClassroomDoorKey),
                    bedWake = DescribeAnchor(SpawnAnchors.BedKey),
                    finalDay = _game?.CurrentDay,
                    finalMinute = _clock?.CurrentTime,
                    finalState = _game?.CurrentState.ToString(),
                },
                testMutations = _mutations,
                days = _days,
                dialogueRuns = _dialogueRuns,
                dialogueLines = _lineCatalog.Values,
                events = _events,
            };

            File.WriteAllText(path, JsonSerializer.Serialize(report, options));
            return path;
        }
        catch (Exception ex)
        {
            GD.PrintErr($"QAJ_EXCEPTION write report failed: {ex}");
            return "<report-write-failed>";
        }
    }
}
