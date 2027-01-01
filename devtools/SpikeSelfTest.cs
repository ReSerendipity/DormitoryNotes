using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// P0 headless 自检 —— 程序化建校 + 脚本化走点。
/// P1-4 起走点表为校园重排新主线：出生点 → 东门内 → 龙门路 → 校友广场 → 蓝田路 →
/// 图书馆 → 三栋教学楼南侧步道 → 田径场（CampusSpike.Waypoints，取 CampusLayout 冻结值）。
/// 判定：全部走点到达 + 未坠地 + 终点在地面（on_floor）+ 累计步行距离达标 → SPIKE_PASS
/// 退出码 0；超时/坠地/未达/终点离地 → SPIKE_FAIL 退出码 1。
/// </summary>
public partial class SpikeSelfTest : Node
{
    // 正常移动速度 2.0/3.2 后，南门→宿舍全程不再靠 6.5m/s 冲刺压缩时间；
    // 45s 会在第 4 个走点前超时，放宽到 90s（只影响自检窗口，不参与玩法判据）。
    private const float DeadlineSec = 90f;
    private const float ReachRadius = 1.2f;
    private const float MinWalkedMeters = 40f;

    // P1a 等待上限（夹具超时，不是判据阈值）：实测 SPIKE_PASS → P1A_PASS 约 31.9s
    // （2026-11-07，checks=906；测量方式见 README），取 3.76 倍留整 120s。
    // 只是防 async void 吞异常导致进程永久挂起的保险；P1a 是否通过仍由
    // P1A_PASS/P1A_FAIL 与断言数决定，本上限不参与任何通过/失败判定。
    private const float P1aWaitLimitSec = 120f;

    private CampusSpike _main = null!;
    private FirstPersonController _player = null!;
    private int _wp;
    private float _elapsed;
    private float _walked;
    private Vector3 _lastPos;
    private bool _done;
    private float _waitP1a;

    public override void _Ready()
    {
        _main = GetParent<CampusSpike>();
        _player = _main.GetNode<FirstPersonController>("Player");
        // 自检走点仍按旧 6.5m/s 跑，保证在 P1a 的 P1f/P2 传送断言开始前走完；
        // 正常玩法速度已降到 2.0/3.2，不能把自检窗口也一起拉长。
        _player.WalkSpeed = 6.5f;
        _player.SprintSpeed = 6.5f;
        _lastPos = _player.GlobalPosition;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done)
        {
            // P1f 修正：走点 PASS 后等 P1aSelfTest 断言链打印完再退——并行赛跑中
            // 本处的 Quit 曾把未完成的 P1a 链拦腰截断（12.8s/15.6s 贴边实证）。
            // 保险上限 P1aWaitLimitSec：P1a 异常中断（async void 吞异常）也不永久挂起，
            // 缺失的 P1A_PASS 由验证链输出核查兜底
            _waitP1a += (float)delta;
            if (P1aSelfTest.Completed || _waitP1a > P1aWaitLimitSec)
            {
                GetTree().Quit(0);
            }
            return;
        }

        _elapsed += (float)delta;
        Vector3 pos = _player.GlobalPosition;

        if (_elapsed > DeadlineSec)
        {
            Fail($"deadline elapsed={_elapsed:F1}s wp={_wp}/{_main.Waypoints.Length} pos={pos}");
            return;
        }

        if (pos.Y < -5f)
        {
            Fail($"fell_through_floor pos={pos}");
            return;
        }

        Vector3[] wps = _main.Waypoints;
        Vector3 to = wps[_wp] - pos;
        to.Y = 0;

        if (to.Length() < ReachRadius)
        {
            _wp++;
            GD.Print($"SPIKE_WP reached={_wp}/{wps.Length} pos={pos} walked={_walked:F1}m t={_elapsed:F1}s");
            if (_wp >= wps.Length)
            {
                Pass(pos);
            }

            return;
        }

        _player.SelfTestDrive = true;
        _player.LookTowards(to.Normalized());
        _player.SelfTestMoveInput = new Vector2(0, 1);

        Vector3 moved = pos - _lastPos;
        moved.Y = 0;
        _walked += moved.Length();
        _lastPos = pos;
    }

    private void Pass(Vector3 pos)
    {
        _done = true;

        // 走点结束后必须关掉直驱：否则 SelfTestDrive 残留 + MoveInput(0,1) 会让玩家
        // 继续以跑速后走，P1f/P2 的传送断言（如"贴墙外应为 Outside"）会被走位污染。
        _player.SelfTestDrive = false;
        _player.SelfTestMoveInput = Vector2.Zero;

        if (_walked < MinWalkedMeters)
        {
            Fail($"walked_too_short {_walked:F1}m < {MinWalkedMeters}m");
            return;
        }
        // P1-4：新主线末点（田径场北缘）判定必须落在地面（不放宽 on_floor；旧实现只打印不拦截）
        if (!_player.IsOnFloor())
        {
            Fail($"end_not_on_floor pos={pos}");
            return;
        }

        // 退出不在本处：_PhysicsProcess 的 _done 分支等 P1aSelfTest 完成后统一退
        GD.Print($"SPIKE_PASS built={_main.BuiltCount} waypoints={_main.Waypoints.Length} " +
                 $"walked={_walked:F1}m time={_elapsed:F1}s final_pos={pos} on_floor={_player.IsOnFloor()}");
    }

    private void Fail(string reason)
    {
        _done = true;
        GD.Print($"SPIKE_FAIL reason={reason}");
        GetTree().Quit(1);
    }
}
