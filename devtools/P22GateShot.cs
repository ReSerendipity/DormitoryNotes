using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;
using DormitoryNotes.Quest;
using DormitoryNotes.World;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// P22 校门样板取证：门外四个时段/机位，验证 Blender 石材校门在引擎内的观感。
    /// 触发：`godot --path . -- --p22-shot --p22-tag=demo`；图落 reports/p22-tag-*.png。
    /// </summary>
    public partial class P22GateShot : Node
    {
        private string _tag = "shot";
        private int _skip;
        private int _take = -1;
        private int _shotIndex;

        public static bool IsRequested()
        {
            // M7CB：手机上传不进命令行参数（am start 被非导出 Activity 拒、monkey --es args 引擎不读），
            // 所以设备端探针改用导出特性门：导出预设里写 custom_features="p22probe,p22soak"。
            if (OS.HasFeature("p22probe") || OS.HasFeature("p22soak"))
                return true;
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                // --p22-perf / --p22-crowdperf 也走本探针；只认 --p22-shot 会让
                // 单独跑性能命令时节点根本不挂载，进程停在 SPIKE_BUILT 后空转。
                if (arg == "--p22-shot" || arg == "--p22-perf" || arg == "--p22-crowdperf")
                    return true;
            }
            return false;
        }

        private static string ParseTag()
        {
            const string prefix = "--p22-tag=";
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length)
                    return arg.Substring(prefix.Length);
            }
            return "shot";
        }

        private static int ParseIntArg(string prefix, int fallback)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && int.TryParse(arg.Substring(prefix.Length), out int value))
                    return value;
            }
            return fallback;
        }

        private static float ParseFloatArg(string prefix, float fallback)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix) && arg.Length > prefix.Length
                    && float.TryParse(arg.Substring(prefix.Length),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float value))
                    return value;
            }
            return fallback;
        }

        private static bool HasUserArg(string flag)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == flag)
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            _tag = ParseTag();
            GD.Print($"P22_GATE ready tag={_tag} args={string.Join(" ", OS.GetCmdlineUserArgs())}");
            // Intel Arc/D3D12 连续九张 1080p 截图会在第 7 张附近丢设备；
            // 允许分段取证：--p22-skip=N --p22-take=M，两次进程各拍一段。
            _skip = ParseIntArg("--p22-skip=", 0);
            _take = ParseIntArg("--p22-take=", -1);
            // 设备端（特性门）优先：这一支不吃任何命令行参数，桌面端不会走到。
            if (OS.HasFeature("p22probe") && !HasUserArg("--p22-shot"))
            {
                _ = RunDeviceCrowdProbe();
                return;
            }
            if (HasUserArg("--p22-brow"))
            {
                _ = RunBrowProbe();
                return;
            }
            if (HasUserArg("--p22-brow2"))
            {
                _ = RunBrowProbe2();
                return;
            }
            if (HasUserArg("--p22-perf"))
            {
                _ = RunSpillPerfProbe();
                return;
            }
            if (HasUserArg("--p22-dorm"))
            {
                _ = RunStillProbe("dorm-night", 1380, new Vector3(16f, 1.7f, -70f), 0f, 0.05f);
                return;
            }
            if (HasUserArg("--p22-duskpair"))
            {
                _ = RunDuskPairProbe();
                return;
            }
            if (HasUserArg("--p22-duskcurve"))
            {
                _ = RunDuskCurveProbe();
                return;
            }
            if (HasUserArg("--p22-windowramp"))
            {
                _ = RunWindowRampProbe();
                return;
            }
            if (HasUserArg("--p22-stride"))
            {
                _ = RunStrideProbe();
                return;
            }
            if (HasUserArg("--p22-jump"))
            {
                _ = RunJumpProbe();
                return;
            }
            if (HasUserArg("--p22-walk"))
            {
                _ = RunWalkProbe(false);
                return;
            }
            if (HasUserArg("--p22-run"))
            {
                _ = RunWalkProbe(true);
                return;
            }
            if (HasUserArg("--p22-crouch"))
            {
                _ = RunCrouchProbe();
                return;
            }
            if (HasUserArg("--p22-crowd"))
            {
                _ = RunCrowdVariantProbe();
                return;
            }
            if (HasUserArg("--p22-facade"))
            {
                _ = RunFacadeProbe();
                return;
            }
            if (HasUserArg("--p22-link"))
            {
                _ = RunLinkProbe();
                return;
            }
            if (HasUserArg("--p22-crowdlod"))
            {
                _ = RunCrowdLodProbe();
                return;
            }
            if (HasUserArg("--p22-crowdface"))
            {
                _ = RunCrowdFaceProbe();
                return;
            }
            if (HasUserArg("--p22-seat"))
            {
                _ = RunSeatProbe();
                return;
            }
            if (HasUserArg("--p22-glance"))
            {
                _ = RunGlanceProbe();
                return;
            }
            if (HasUserArg("--p22-crowdperf"))
            {
                _ = RunCrowdPerfProbe();
                return;
            }
            if (HasUserArg("--p22-eastgate"))
            {
                // P2-1（2026-12-30）：东门新位取证（机位取 CampusLayout）→ reports/relayout-P2-1-gate.png
                _ = RunEastGateShot();
                return;
            }
            if (HasUserArg("--p22-teach"))
            {
                // P2-2（2026-12-31）：三栋教学楼同框同排取证 → reports/relayout-P2-2-teach.png
                _ = RunTeachP2Shot();
                return;
            }
            _ = Run();
        }

        /// <summary>
        /// WO-09c/d 坐下取证：`--p22-seat`。长凳（sit_bench）与席地（sit）各走一遍
        /// 「瞄准 → E 坐下 → 读数 → 出图 → E 起身 → 读数」，检查三件事：
        /// ① 髋落到该坐法该有的高度（长凳 0.52 压在座面，席地 0.17 坐在地上）；
        /// ② 两脚踝仍贴地（席地版会把脚伸出去，长凳版必须踩地）；
        /// ③ 起身后 MovementLocked 解除、头高回到 1.42 一档。
        /// 判据看数字，不看图——坐姿摆错时渲染上仍像「一个蹲着的人」。
        /// </summary>
        private async Task RunSeatProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("WO-09c 坐下取证：主角模型缺失");
                GetTree().Quit(1);
                return;
            }
            // 交互必须在第一人称下做：第三人称相机在身后 3~4m，
            // 而 InteractionSystem 射程 2.5m 是从相机起算，够不到座前的长凳；
            // 而且 PlayerAvatar._Process 每帧重写第三人称相机位姿，会把下面设的俯角冲掉
            // （实测 2 帧内 CurrentTarget 还在、0.5s 后已失焦，E 沿因此空转）。
            // 走 player.SetThirdPerson(false) 而不是直接 avatar.EnableThirdPerson(false)：
            // 后者把相机放到 local 1.62（世界 2.47m，眼高越过座面），前者随后会
            // ResetFirstPersonCamera() 把视高复位到站立档 1.45。
            player.SetThirdPerson(false);

            InteractionSystem? interaction = player.GetNodeOrNull<InteractionSystem>("InteractionSystem");
            if (interaction == null)
            {
                GD.Print("WO-09c 坐下取证：InteractionSystem 缺失");
                GetTree().Quit(1);
                return;
            }
            interaction.SelfTestDrive = true;

            bool ok = true;
            // 碰撞中心高度不同：长凳 SeatBody 在 0.42，席地贴地盒在 0.25，俯角要分开算
            SitInteractable? bench = await FindSitAsync(
                CollectSits("Bench_*"), player, camera, interaction, 0.42f, "bench");
            if (bench == null)
            {
                GD.Print("WO-09c seat FAIL 六张长凳的射线全部被挡住，交互无从触发");
                await SaveBrowShot($"p22-{_tag}-seat-miss");
                ok = false;
            }
            else
            {
                await ProbeSitAsync(bench, "bench", avatar, player, camera, interaction);
                // 第三人称回归：桌面默认越肩（相机在身后 3m）下，交互起点应回退到眼位，
                // 低头对准长凳仍能锁定目标——否则正常游玩里长凳根本按不到 E。
                // 必须紧跟着长凳探针做：席地探针会把人挪到别处，届时射线根本够不到这张凳。
                // 起身后玩家背对长凳（坐向朝外），要先回身、再低头 60°。
                player.SetThirdPerson(true);
                player.LookTowards(bench.GlobalPosition - player.GlobalPosition);
                camera.Rotation = new Vector3(-1.05f, 0f, 0f);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                GD.Print($"WO-09c seat thirdperson target={interaction.CurrentTarget?.Name ?? "-"}");
            }

            SitInteractable? spot = await FindSitAsync(
                CollectSits("SitSpot_*"), player, camera, interaction, 0.25f, "ground");
            if (spot == null)
            {
                GD.Print("WO-09d seat FAIL 两处席地坐下都瞄不到");
                await SaveBrowShot($"p22-{_tag}-groundsit-miss");
                ok = false;
            }
            else
            {
                await ProbeSitAsync(spot, "ground", avatar, player, camera, interaction);
            }

            interaction.SelfTestDrive = false;
            GetTree().Quit(ok ? 0 : 1);
        }

        private List<SitInteractable> CollectSits(string pattern)
        {
            var list = new List<SitInteractable>();
            foreach (Node node in GetTree().Root.FindChildren(pattern, "Node3D", true, false))
            {
                if (node is SitInteractable candidate)
                {
                    list.Add(candidate);
                }
            }
            return list;
        }

        /// <summary>逐个候选试：园区里有树/垃圾桶挡在座前，射线会先命中它们
        /// （FindInteractableInParent 只认父链上的交互件，命中路人件即整条失效）。</summary>
        private async Task<SitInteractable?> FindSitAsync(
            List<SitInteractable> candidates, FirstPersonController player, Camera3D camera,
            InteractionSystem interaction, float aimY, string tag)
        {
            bool diagnose = true;
            foreach (SitInteractable candidate in candidates)
            {
                Vector3 dir = candidate.GlobalTransform.Basis.Z;
                dir.Y = 0f;
                dir = dir.LengthSquared() > 1e-6f ? dir.Normalized() : Vector3.Back;
                // 站位 1.6m 外、正对目标：太近会让视线俯角过陡（0.9m 时要低头 48°）
                player.ApplySave(candidate.GlobalPosition + dir * 1.6f + Vector3.Up * 0.85f,
                    Mathf.RadToDeg(Mathf.Atan2(dir.X, dir.Z)));
                // 俯角必须在等物理帧之前设好：InteractionSystem 用的是相机当前前向，
                // 摆好站位却还平视的话，射线从座面上方飞过去（实测 6 张全打空）。
                // 眼高约 1.45、水平 1.6m ⇒ 长凳低头 33°、席地低头 37°（Godot 相机 +X 抬头，取负）
                camera.Rotation = new Vector3(-Mathf.Atan((1.45f - aimY) / 1.6f), 0f, 0f);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                GD.Print($"WO-09c seat[{tag}] try {candidate.Name} " +
                    $"target={interaction.CurrentTarget?.Name ?? "-"}");
                if (diagnose)
                {
                    var q = PhysicsRayQueryParameters3D.Create(
                        camera.GlobalPosition,
                        camera.GlobalPosition + (-camera.GlobalTransform.Basis.Z) * 2.5f);
                    q.CollideWithAreas = false;
                    Godot.Collections.Dictionary hit = camera.GetWorld3D().DirectSpaceState.IntersectRay(q);
                    string what = hit.Count > 0 ? (hit["collider"].As<Node>()?.Name.ToString() ?? "?") : "-";
                    GD.Print($"WO-09c seat[{tag}] ray cam={camera.GlobalPosition.Snapped(Vector3.One * 0.01f)} " +
                        $"fwd={(-camera.GlobalTransform.Basis.Z).Snapped(Vector3.One * 0.01f)} " +
                        $"spot={candidate.GlobalPosition.Snapped(Vector3.One * 0.01f)} hit={what}");
                    diagnose = false;
                }
                if (interaction.CurrentTarget == candidate)
                {
                    return candidate;
                }
            }
            return null;
        }

        /// <summary>对一处坐点跑完整「坐下→出图→起身→出图」。</summary>
        private async Task ProbeSitAsync(SitInteractable seat, string tag,
            PlayerAvatar avatar, FirstPersonController player, Camera3D camera,
            InteractionSystem interaction)
        {
            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            GD.Print($"WO-09c seat[{tag}] prompt seat={seat.Name} " +
                $"text={(interaction.CurrentTarget != null ? interaction.CurrentTarget.PromptText : "-")}");

            interaction.SelfTestInteractEdge = true;
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree().CreateTimer(0.7f), SceneTreeTimer.SignalName.Timeout);
            DumpSeatPose(avatar, player, seat, $"{tag}-seated");

            // 出图：左前 3/4 机位，朝向骨盆。正侧机位被近端座板挡住大腿、背面机位被
            // 靠背挡住躯干，只有斜前方能同时看清「臀压住接触面」和「两脚踩地」两处接触。
            // 相机位置由 PlayerAvatar._Process 每帧按 _camSide/_camHeight/_camDist 重写，
            // 所以只能改这三个参数（dist 取负=落在玩家前方），朝向用 LookAt 定一次。
            player.SetThirdPerson(true);
            avatar.SetMobileThirdPerson(true);
            avatar.SetThirdPersonOffset(-1.5f, 0.55f, -2.0f);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            camera.LookAt(new Vector3(player.GlobalPosition.X,
                player.GlobalPosition.Y - 0.30f, player.GlobalPosition.Z), Vector3.Up);
            camera.Fov = 55f;
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-seat-{tag}");

            // 起身：第三人称机位下射线够不到坐点，靠 ForcedTarget（坐下时写入）
            // 仍把目标指回本座——这一步验的就是「坐姿下按 E 能起身」的完整链路。
            GD.Print($"WO-09c seat[{tag}] stand edge target={interaction.CurrentTarget?.Name ?? "-"} " +
                $"forced={(interaction.ForcedTarget != null ? interaction.ForcedTarget.Name.ToString() : "-")}");
            interaction.SelfTestInteractEdge = true;
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            DumpSeatPose(avatar, player, seat, $"{tag}-stood");
            await SaveBrowShot($"p22-{_tag}-stood-{tag}");
        }

        /// <summary>坐下取证读数：髋/膝/踝离地高度，外加锁移动与该坐法的目标髋高。</summary>
        private static void DumpSeatPose(
            PlayerAvatar avatar, FirstPersonController player, SitInteractable seat, string label)
        {
            float floorY = seat.GlobalPosition.Y;
            // 长凳要压在座面（0.45+骨盆 0.07），席地就是坐在地面（髋 0.17）
            float targetHip = seat.OnGround ? 0.17f : 0.52f;
            avatar.TryGetLegWorld(true, out Vector3 hip, out Vector3 knee, out Vector3 ankle, out _);
            avatar.TryGetFootWorld(out Vector3 footL, out Vector3 footR);
            avatar.TryGetHeadWorld(out Vector3 head);
            GD.Print($"WO-09c seat {label} seated={seat.IsSeated} locked={player.MovementLocked} " +
                $"playerY={player.GlobalPosition.Y - floorY:F3} " +
                $"hip={hip.Y - floorY:F3} (目标 {targetHip:F3}) " +
                $"knee={knee.Y - floorY:F3} ankle={ankle.Y - floorY:F3} " +
                $"footL={footL.Y - floorY:F3} footR={footR.Y - floorY:F3} " +
                $"head={head.Y - floorY:F3}");
        }

        /// <summary>
        /// WO-09d 幻听张望取证：`--p22-glance`。第三人称原地站住，发布一次
        /// DelusionWhisperEvent（走真链路，不直接调 PlayGlance），每 0.2s 采一次
        /// 「头骨相对静止姿态转过的角度」。判据三条：
        /// ① 峰角 ≥ 45°（look_back 设计是头+颈+胸合计 78°，头骨实测约 74.6°）；
        /// ② 窗口结束后回到 ≤ 5°（一次性动作，不能卡在回头位）；
        /// ③ 峰值出现在 0.4~1.2s 之间（包络 0.38 处到顶，clip 1.6s）。
        /// 峰角那一帧出图，肉眼复核脸是否真的侧过去了。
        /// </summary>
        private async Task RunGlanceProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("WO-09d 张望取证：主角模型缺失");
                GetTree().Quit(1);
                return;
            }
            // 张望只有第三人称看得见（第一人称下 _Process 整段早退，窗口会白跑到期）
            avatar.EnableThirdPerson(true);
            avatar.SetMobileThirdPerson(true);
            player.ApplySave(new Vector3(0f, 0.85f, -30f), 0f);
            camera.Rotation = Vector3.Zero;
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);

            float rest = avatar.DebugHeadTurnDeg();
            GD.Print($"WO-09d glance rest turn={rest:F1}deg");
            EventBus.Publish(new DelusionWhisperEvent());
            float peak = 0f;
            int peakIdx = -1;
            for (int i = 0; i < 10; i++)
            {
                await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
                float deg = avatar.DebugHeadTurnDeg();
                if (deg > peak)
                {
                    peak = deg;
                    peakIdx = i;
                }
                GD.Print($"WO-09d glance t={(i + 1) * 0.2f:F1}s turn={deg:F1}deg " +
                    $"clip={avatar.DebugActiveClip}");
                if (i == 4)
                {
                    // 默认越肩机位（身后 4m、60°）里主角只占屏高 1/3，回头根本读不出来。
                    // 取证改用头高侧后近机位：相机位置由 _Process 每帧按这三个参数重写。
                    // side 取负：look_back 是往**左**肩转（实测首版用 +1.05 拍到的是后脑勺），
                    // 站到转向那一侧才看得见脸，回头这个动作才算被证实。
                    // 顺序很关键——必须先等一帧让新位置真正落到相机上，再 LookAt：
                    // 反过来做的话 LookAt 用的是旧机位算的朝向，下一帧位置一改就拍成空场（实测过）。
                    avatar.SetThirdPersonOffset(-1.05f, 1.62f, 1.45f);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    camera.Fov = 40f;
                    if (avatar.TryGetHeadWorld(out Vector3 headPos))
                    {
                        camera.LookAt(headPos + Vector3.Up * 0.05f, Vector3.Up);
                    }
                    await SaveBrowShot($"p22-{_tag}-glance-mid");
                }
            }
            await ToSignal(GetTree().CreateTimer(1.0f), SceneTreeTimer.SignalName.Timeout);
            float tail = avatar.DebugHeadTurnDeg();
            // 判据一律相对 rest 基线：idle 自己就把头摆在静止姿态偏 13.5° 处
            // （量的是「头骨当前全局姿 vs 静止全局姿」），拿绝对 0° 当收尾会永远 FAIL。
            float swing = peak - rest;
            float settle = Mathf.Abs(tail - rest);
            bool pass = swing >= 45f && settle <= 5f && peakIdx >= 1 && peakIdx <= 5;
            GD.Print($"WO-09d glance peak={peak:F1}deg@t={(peakIdx + 1) * 0.2f:F1}s " +
                $"swing={swing:F1}deg tail={tail:F1}deg settle={settle:F1}deg " +
                $"verdict={(pass ? "PASS" : "FAIL")}");
            GetTree().Quit(pass ? 0 : 1);
        }

        /// <summary>
        /// M7BP 蹲姿取证：`--p22-crouch`。同一机位连拍「站 / 蹲立 / 蹲行」三帧，
        /// 每帧打印膝角、两脚踝离地高度、头高与身体下沉量——
        /// 蹲姿要同时满足「膝角明显弯」和「最低脚踝仍在踝高」两条，缺一条就是假蹲。
        /// </summary>
        private async Task RunCrouchProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("M7BP crouch avatar missing");
                GetTree().Quit(1);
                return;
            }
            avatar.EnableThirdPerson(true);
            // 越肩机位（34°/1.72m）会把蹲下的腿裁出画外，取证改用移动端全身机位
            avatar.SetMobileThirdPerson(true);
            player.ApplySave(new Vector3(-2f, 0.85f, 9f), 0f);
            camera.Rotation = new Vector3(0.10f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);

            DumpCrouchPose(avatar, player, "stand");
            await SaveBrowShot($"p22-{_tag}-crouch-stand");

            if (!player.IsCrouching)
            {
                // 蹲伏沿只在 SelfTestDrive 打开时被 _PhysicsProcess 消费
                player.SelfTestDrive = true;
                player.SelfTestCrouchEdge = true;
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                player.SelfTestDrive = false;
            }
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            DumpCrouchPose(avatar, player, "idle");
            await SaveBrowShot($"p22-{_tag}-crouch-idle");

            // 侧面：模型绕 Y 转 90°，相机（Player 的子节点）不动，正好看膝弯
            avatar.RotationDegrees = new Vector3(0f, 90f, 0f);
            await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-crouch-side");
            avatar.RotationDegrees = Vector3.Zero;

            player.SelfTestDrive = true;
            player.SelfTestMoveInput = new Vector2(0f, 1f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            DumpCrouchPose(avatar, player, "walk");
            await SaveBrowShot($"p22-{_tag}-crouch-walk");
            player.SelfTestDrive = false;
            player.SelfTestMoveInput = Vector2.Zero;

            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BS 配色变体取证：`--p22-crowd`。正午、把五套配色并排摆在相机前，
        /// 主角隐藏、人群不铺——只比校服本身。每套打印重写的顶点数与乘算色偏。
        /// </summary>
        private async Task RunCrowdVariantProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.Visible = false;
            }
            player.ApplySave(new Vector3(0f, 0.85f, 9f), 0f);
            camera.Rotation = new Vector3(0.05f, 0f, 0f);

            var packed = ResourceLoader.Load<PackedScene>("res://assets/art/ai_avatar_v2_uni.glb");
            if (packed == null)
            {
                GD.Print("M7BS crowd asset missing");
                GetTree().Quit(1);
                return;
            }
            var group = new Node3D { Name = "CrowdVariantProbe" };
            AddChild(group);
            for (int i = 0; i < DormitoryNotes.NPC.UniformVariants.Count; i++)
            {
                var model = packed.Instantiate<Node3D>();
                model.Name = "Variant_" + i;
                model.Position = new Vector3((i - 2) * 0.95f, 0f, 4.2f);
                model.RotationDegrees = Vector3.Zero; // 资产原生朝 +Z，正对相机
                model.Scale = Vector3.One * 1.07f;
                group.AddChild(model);
                int rewritten = DormitoryNotes.NPC.UniformVariants.Apply(model, i);
                DormitoryNotes.NPC.UniformVariants.ApplyLook(model, Colors.White);
                foreach (var anim in model.FindChildren("*", "AnimationPlayer", true, false)
                             .OfType<AnimationPlayer>())
                {
                    string[] list = anim.GetAnimationList();
                    if (list.Length == 0)
                    {
                        continue;
                    }
                    anim.Play(list[0]);
                    anim.Seek(0.25, true);
                    anim.Pause();
                    break;
                }
                Vector3 tint = DormitoryNotes.NPC.UniformVariants.DarkTintOf(i);
                GD.Print($"M7BS variant {i} {DormitoryNotes.NPC.UniformVariants.Names[i]} " +
                    $"rewritten={rewritten} tint=({tint.X:F2},{tint.Y:F2},{tint.Z:F2})");
            }
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-crowd-variants");
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BY 人群 LOD 取证：`--p22-crowdlod`。
        /// 同一批 22 名玩法人群，先站到操场环里（6m，近档 v2 模型），再退回主路（34m，远档胶囊），
        /// 两次都打印 detail/simple 可见计数——两档之和恒等于 22 才说明没漏人、没重影。
        /// </summary>
        private async Task RunCrowdLodProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.Visible = false;
            }

            // 操场环心 (-36,-28) 半径 13，0 号学生正落在 (-23,0.1,-28)
            player.ApplySave(new Vector3(-23f, 1.7f, -22.2f), 0f);
            camera.Rotation = new Vector3(0.02f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            DumpCrowdLod("near");
            await SaveBrowShot($"p22-{_tag}-crowd-near");

            player.ApplySave(new Vector3(-23f, 1.7f, 6f), 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            DumpCrowdLod("far");
            await SaveBrowShot($"p22-{_tag}-crowd-far");

            GetTree().Quit(0);
        }

        private void DumpCrowdLod(string phase)
        {            var crowd = new List<DormitoryNotes.NPC.StudentNPC>();
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is DormitoryNotes.NPC.StudentNPC student)
                {
                    crowd.Add(student);
                }
            }

            int modelled = 0, detailOn = 0, simpleOn = 0;
            foreach (DormitoryNotes.NPC.StudentNPC student in crowd)
            {
                Node3D? detail = student.GetNodeOrNull<Node3D>("Detail");
                Node3D? simple = student.GetNodeOrNull<Node3D>("Simple");
                if (detail != null)
                {
                    modelled++;
                    if (detail.Visible)
                    {
                        detailOn++;
                    }
                }
                if (simple != null && simple.Visible)
                {
                    simpleOn++;
                }
            }

            GD.Print($"M7BY crowd {phase} students={crowd.Count} modelled={modelled} " +
                $"detailOn={detailOn} simpleOn={simpleOn}");
        }

        /// <summary>
        /// WO-10c 人群正脸取证：`--p22-crowdface`。v4 人群用的是无脸的 ai_hero_v4_rigged.fbx，
        /// 五官只在主角身上；v5 换成带头颈的 ai_hero_v4_all.glb，所以必须有一张「引擎里的脸」，
        /// 光看 Blender 渲染不算。顺带打印逐表面材质，证明皮肤/衣物确实分成了两个槽。
        /// 人群 AI 先停（否则下一帧就走开/转身），把学生摆到玩家正前方拍特写，再并排 6 名看衣物配色。
        /// </summary>
        private async Task RunCrowdFaceProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.Visible = false;
            }

            var crowd = new List<Node3D>();
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is DormitoryNotes.NPC.StudentNPC { Visible: true } student)
                {
                    crowd.Add(student);
                }
            }
            if (crowd.Count < 6)
            {
                GD.Print($"WO-10c 可见人群不足 6（实={crowd.Count}），跳过脸部取证");
                GetTree().Quit(1);
                return;
            }
            foreach (Node3D student in crowd)
            {
                student.ProcessMode = Node.ProcessModeEnum.Disabled;
            }

            player.ApplySave(new Vector3(0f, 0.85f, 0f), 0f);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            // 站位一律以相机实际朝向为基准，不假设玩家被挪到了哪个坐标
            Vector3 eye = camera.GlobalPosition;
            Vector3 fwd = -camera.GlobalTransform.Basis.Z;
            fwd.Y = 0f;
            fwd = fwd.LengthSquared() > 1e-6f ? fwd.Normalized() : Vector3.Forward;
            Vector3 right = camera.GlobalTransform.Basis.X;
            right.Y = 0f;
            right = right.LengthSquared() > 1e-6f ? right.Normalized() : Vector3.Right;
            // 节点前向是 -Z，绕 Y 转 yaw 后前向 = (-sinθ,0,-cosθ)；要面向相机取 θ=atan2(fwd.X,fwd.Z)
            float yaw = Mathf.RadToDeg(Mathf.Atan2(fwd.X, fwd.Z));

            // 1) 正脸特写：只挪 XZ，Y 沿用人群自己的落地高度（相机眼高不是固定 1.7，算出来会悬空）
            Node3D lead = crowd[0];
            float groundY = lead.GlobalPosition.Y;
            lead.GlobalPosition = new Vector3(
                eye.X + fwd.X * 2.2f, groundY, eye.Z + fwd.Z * 2.2f);
            lead.RotationDegrees = new Vector3(0f, yaw, 0f);
            // 俯角按「眼高-头高(1.45)/水平距离」现算，别写死度数
            camera.Rotation = new Vector3(
                -Mathf.Atan2(eye.Y - (groundY + 1.45f), 2.2f), camera.Rotation.Y, 0f);
            foreach (MeshInstance3D mesh in lead.FindChildren("*", "MeshInstance3D", true, false)
                         .OfType<MeshInstance3D>())
            {
                Mesh? data = mesh.Mesh;
                if (data == null)
                {
                    continue;
                }
                for (int i = 0; i < data.GetSurfaceCount(); i++)
                {
                    GD.Print($"WO-10c surface {i} src={data.SurfaceGetMaterial(i)?.ResourceName} " +
                        $"override={mesh.GetSurfaceOverrideMaterial(i)?.ResourceName}");
                }
            }
            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-crowd-face");

            // 2) 六变体并排：衣物槽按 index%6 染色，摆一排才看得出是不是真分得开
            for (int i = 0; i < 6; i++)
            {
                crowd[i].GlobalPosition = new Vector3(
                    eye.X + fwd.X * 3.6f + right.X * (i - 2.5f) * 0.82f,
                    crowd[i].GlobalPosition.Y,
                    eye.Z + fwd.Z * 3.6f + right.Z * (i - 2.5f) * 0.82f);
                crowd[i].RotationDegrees = new Vector3(0f, yaw + (i - 2) * 5f, 0f);
            }
            camera.Rotation = new Vector3(
                -Mathf.Atan2(eye.Y - (groundY + 1.45f), 3.6f), camera.Rotation.Y, 0f);
            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-crowd-variants6");
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BY 人群换装的成本 A/B：`--p22-crowdperf`。机位压在操场环里正对人群，
        /// 同一进程交替量「22 套 v2 蒙皮模型」和「22 个胶囊替身」各两段 GPU 毫秒。
        /// LOD 管理器先停掉，否则它 0.25s 一次会把我们强制的可见性改回去。
        /// 判据：两轮配对差同号且量级一致，才认这个差值；第一轮偏快是集显爬频，不能单独引用。
        /// </summary>
        private async Task RunCrowdPerfProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.Visible = false;
            }
            player.ApplySave(new Vector3(-23f, 1.7f, -20f), 0f);
            camera.Rotation = new Vector3(0.02f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);

            if (GetTree().Root.FindChild("CrowdLod", true, false) is Node3D lod)
            {
                lod.SetProcess(false);
            }
            // 冻结行走：不冻的话每段看到的人群位置都不同（学生沿环/路线走出画），
            // 量到的是「画面里有多少人」，不是「一套人是什么模型」。
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is DormitoryNotes.NPC.StudentNPC walker)
                {
                    walker.SetProcess(false);
                }
            }

            // 预热 180 帧：这个机位正对操场，头 ~8s 的 GPU 毫秒会从 65 掉到 35（着色器/阴影图逐级就绪），
            // 按 spill 探针的 60 帧预热会把整段测量留在「还没就绪」的那一档里，三组配对出现假差。
            for (int i = 0; i < 180; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            // 三组配对、顺序交替（v2/cap、cap/v2、v2/cap）：单组的先后偏差会被反向那组抵掉。
            float a1 = await MeasureWithCrowd(true);
            float b1 = await MeasureWithCrowd(false);
            float b2 = await MeasureWithCrowd(false);
            float a2 = await MeasureWithCrowd(true);
            float a3 = await MeasureWithCrowd(true);
            float b3 = await MeasureWithCrowd(false);
            GD.Print($"P22_CROWDPERF v2={a1:F2},{a2:F2},{a3:F2} capsule={b1:F2},{b2:F2},{b3:F2} " +
                $"delta={a1 - b1:+0.00;-0.00},{a2 - b2:+0.00;-0.00},{a3 - b3:+0.00;-0.00}");
            GetTree().Quit(0);
        }

        private async Task<float> MeasureWithCrowd(bool detail)
        {
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is not DormitoryNotes.NPC.StudentNPC student
                    || student.GetNodeOrNull<Node3D>("Detail") is not Node3D detailNode
                    || student.GetNodeOrNull<Node3D>("Simple") is not Node3D simpleNode)
                {
                    continue;
                }
                detailNode.Visible = detail;
                simpleNode.Visible = !detail;
            }
            return await MeasureGpuMs(30);
        }

        /// <summary>
        /// M7CB 真机人群成本：导出特性 `p22probe` 触发（手机上传不进命令行参数，只能靠特性门）。
        /// 机位与 `--p22-crowdperf` 相同（操场环内正对人群），但手机和桌面有两处不同：
        /// ① GPU 爬频靠时间不靠帧数，预热按 10 秒算；② vsync 会把手感钉在 8.3ms，
        /// 所以同时记 RenderingServer 的 GPU 计时（与 vsync 无关）和关 vsync 后的墙上时间。
        /// 存档根目录重定向到 `user://p22_probe_saves`，不进玩家真存档。
        /// 带 `p22soak` 特性时再加 10 分钟热稳态，每 30s 打一条，看降频后的漂移。
        /// </summary>
        private async Task RunDeviceCrowdProbe()
        {
            if (GetNodeOrNull<SaveSystem>("../SaveSystem") is SaveSystem save)
            {
                save.DebugSetRootDir("user://p22_probe_saves");
            }
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;

            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;

            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.Visible = false;
            }
            player.ApplySave(new Vector3(-23f, 1.7f, -20f), 0f);
            camera.Rotation = new Vector3(0.02f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);

            if (GetTree().Root.FindChild("CrowdLod", true, false) is Node3D lod)
            {
                lod.SetProcess(false);
            }
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is DormitoryNotes.NPC.StudentNPC walker)
                {
                    walker.SetProcess(false);
                }
            }

            Vector2 size = GetViewport().GetVisibleRect().Size;
            GD.Print($"P22_DEVICE_PROBE soc={OS.GetProcessorName()} os={OS.GetVersion()} " +
                $"refresh={DisplayServer.ScreenGetRefreshRate():F0}hz vsync={DisplayServer.WindowGetVsyncMode()} " +
                $"viewport={size.X:F0}x{size.Y:F0} adapter={RenderingServer.GetVideoAdapterName()}");

            // 手机 GPU 爬频比集显慢：桌面 180 帧（≈5.4s）是「着色器和阴影图就绪」口径，不够。
            await ToSignal(GetTree().CreateTimer(10.0f), SceneTreeTimer.SignalName.Timeout);

            (float Gpu, float Wall) a1 = await MeasureDeviceSegment(true, 90);
            (float Gpu, float Wall) b1 = await MeasureDeviceSegment(false, 90);
            (float Gpu, float Wall) b2 = await MeasureDeviceSegment(false, 90);
            (float Gpu, float Wall) a2 = await MeasureDeviceSegment(true, 90);
            (float Gpu, float Wall) a3 = await MeasureDeviceSegment(true, 90);
            (float Gpu, float Wall) b3 = await MeasureDeviceSegment(false, 90);
            GD.Print($"P22_DEVICE_CROWDPERF v2_gpu={a1.Gpu:F2},{a2.Gpu:F2},{a3.Gpu:F2} " +
                $"cap_gpu={b1.Gpu:F2},{b2.Gpu:F2},{b3.Gpu:F2} " +
                $"v2_wall={a1.Wall:F2},{a2.Wall:F2},{a3.Wall:F2} " +
                $"cap_wall={b1.Wall:F2},{b2.Wall:F2},{b3.Wall:F2} " +
                $"delta_gpu={a1.Gpu - b1.Gpu:+0.00;-0.00},{a2.Gpu - b2.Gpu:+0.00;-0.00},{a3.Gpu - b3.Gpu:+0.00;-0.00} " +
                $"delta_wall={a1.Wall - b1.Wall:+0.00;-0.00},{a2.Wall - b2.Wall:+0.00;-0.00},{a3.Wall - b3.Wall:+0.00;-0.00}");

            // M7CD：draw call 归因。GPU 毫秒对像素不敏感（M7CC 已证），这一帧的成本在提交侧，
            // 所以直接数三档的 draw call / 物件数 / 图元数：场景底 / 全 v2 / 全胶囊。
            foreach (int mode in new[] { 0, 1, 2 })
            {
                SetCrowdMode(mode);
                await ToSignal(GetTree().CreateTimer(0.4f), SceneTreeTimer.SignalName.Timeout);
                (float dc, float obj, float prim, float cpu) = await MeasureFrameCounters(40);
                GD.Print($"P22_DEVICE_DRAWCALL stage={(mode == 0 ? "scene" : mode == 1 ? "v2" : "cap")} " +
                    $"dc={dc:F1} obj={obj:F1} prim={prim:F1} cpu_ms={cpu:F2}");
            }
            SetCrowdMode(1);

            // M7CD：把 dc 归到大件上——按「根节点下第一层子节点」分桶，数可见 MeshInstance3D 与 surface 数。
            if (OS.HasFeature("p22probe"))
            {
                var buckets = new System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces)>();
                Node root = GetTree().Root;
                foreach (Node n in root.FindChildren("*", "MeshInstance3D", true, false))
                {
                    if (n is not MeshInstance3D mi || !mi.IsVisibleInTree() || mi.Mesh == null)
                    {
                        continue;
                    }
                    // 相机/灯光挂在 scene root 下，真正的校园件在 root/scene/Campus/*；取 Campus 的直接子节点分桶。
                    Node top = mi;
                    while (top.GetParent() != null && Depth(top.GetParent(), root) > 3)
                    {
                        top = top.GetParent();
                    }
                    string key = top.GetParent() == null ? top.Name.ToString()
                        : $"{top.GetParent().Name}/{top.Name}";
                    buckets.TryGetValue(key, out (int Meshes, int Surfaces) cur);
                    buckets[key] = (cur.Meshes + 1, cur.Surfaces + mi.Mesh.GetSurfaceCount());
                }
                foreach (System.Collections.Generic.KeyValuePair<string, (int Meshes, int Surfaces)> kv
                    in System.Linq.Enumerable.Take(
                        System.Linq.Enumerable.OrderByDescending(buckets, p => p.Value.Surfaces), 12))
                {
                    GD.Print($"P22_DEVICE_DCTOP name={kv.Key} meshes={kv.Value.Meshes} surfaces={kv.Value.Surfaces}");
                }
            }

            if (OS.HasFeature("p22probe"))
            {
                // M7CC：没有低端机可测，就用「加像素」当代理——同一台机器把渲染分辨率抬高，
                // 看 GPU 毫秒随像素量的斜率，换算成低端 GPU 会掉到多少。
                // 注意：content_scale_factor 是「窗口 / 系数」，调大反而把 3D 视口调小，
                // 所以要加像素得往 0.75、0.60 走（视口变成 3167×1440、3958×1800）。
                float baseScale = GetWindow().ContentScaleFactor;
                foreach (float scale in new[] { 1.10f, 0.75f, 0.60f })
                {
                    GetWindow().ContentScaleFactor = scale;
                    await ToSignal(GetTree().CreateTimer(2.5f), SceneTreeTimer.SignalName.Timeout);
                    (float gpu, float wall) = await MeasureDeviceSegment(true, 90);
                    Vector2 px = GetViewport().GetVisibleRect().Size;
                    GD.Print($"P22_DEVICE_SCALE scale={scale:F2} viewport={px.X:F0}x{px.Y:F0} " +
                        $"mpix={px.X * px.Y / 1e6f:F2} gpu={gpu:F2} wall={wall:F2}");
                }
                GetWindow().ContentScaleFactor = baseScale;
                await ToSignal(GetTree().CreateTimer(1.5f), SceneTreeTimer.SignalName.Timeout);
            }

            if (OS.HasFeature("p22soak"))
            {
                ulong start = Time.GetTicksMsec();
                while (Time.GetTicksMsec() - start < 600_000UL)
                {
                    await ToSignal(GetTree().CreateTimer(30.0f), SceneTreeTimer.SignalName.Timeout);
                    (float gpu, float wall) = await MeasureDeviceSegment(true, 90);
                    float fps = wall > 0.01f ? 1000f / wall : 0f;
                    GD.Print($"P22_DEVICE_SOAK t={(Time.GetTicksMsec() - start) / 1000} " +
                        $"gpu={gpu:F2} wall={wall:F2} fps={fps:F1}");
                }
            }
            GetTree().Quit(0);
        }

        private static int Depth(Node node, Node root)
        {
            int d = 0;
            while (node != null && node != root)
            {
                node = node.GetParent();
                d++;
            }
            return d;
        }

        /// <summary>数每帧的 draw call / 物件数 / 图元数 / 脚本 CPU 毫秒（40 帧平均）。</summary>
        private async Task<(float Dc, float Obj, float Prim, float Cpu)> MeasureFrameCounters(int frames)
        {
            for (int i = 0; i < 8; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            double dc = 0, obj = 0, prim = 0, cpu = 0;
            for (int i = 0; i < frames; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                dc += Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
                obj += Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
                prim += Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
                // vsync 会把手感钉在 16.6ms，CPU 侧只能用引擎自己的计时看差
                cpu += Performance.GetMonitor(Performance.Monitor.TimeProcess)
                    + Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess);
            }
            return ((float)(dc / frames), (float)(obj / frames), (float)(prim / frames), (float)(cpu / frames));
        }

        /// <summary>0 = 人群整体隐藏，1 = 全 v2，2 = 全胶囊。</summary>
        private void SetCrowdMode(int mode)
        {
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is not DormitoryNotes.NPC.StudentNPC student
                    || student.GetNodeOrNull<Node3D>("Detail") is not Node3D detailNode
                    || student.GetNodeOrNull<Node3D>("Simple") is not Node3D simpleNode)
                {
                    continue;
                }
                student.Visible = mode != 0;
                detailNode.Visible = mode == 1;
                simpleNode.Visible = mode == 2;
            }
        }

        /// <summary>设备端一段测量：切换全 v2 / 全胶囊，返回（GPU 毫秒，墙上毫秒/帧）。</summary>
        private async Task<(float Gpu, float Wall)> MeasureDeviceSegment(bool detail, int frames)
        {
            foreach (Node node in GetTree().Root.FindChildren("Crowd_*", "Node3D", true, false))
            {
                if (node is not DormitoryNotes.NPC.StudentNPC student
                    || student.GetNodeOrNull<Node3D>("Detail") is not Node3D detailNode
                    || student.GetNodeOrNull<Node3D>("Simple") is not Node3D simpleNode)
                {
                    continue;
                }
                detailNode.Visible = detail;
                simpleNode.Visible = !detail;
            }

            Rid viewport = GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            for (int i = 0; i < 12; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            double gpu = 0;
            ulong t0 = Time.GetTicksUsec();
            for (int i = 0; i < frames; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
            }
            ulong t1 = Time.GetTicksUsec();
            return ((float)(gpu / frames), (t1 - t0) / 1000f / frames);
        }

        /// <summary>
        /// M7BT 立面单张：`--p22-facade`。正午、教学楼正立面机位（与默认批的 teach-facade 同机位），
        /// 只拍一张，用来快速迭代「砖砌中央体量」这类纯立面改动。
        /// </summary>
        private async Task RunFacadeProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            int minute = ParseIntArg("--p22-minute=", 720);
            await Shoot(clock, player, camera, minute, new Vector3(-14f, 1.7f, -26f), 0f, 0.06f,
                $"p22-{_tag}-facade");
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BV 右翼连桥取证：`--p22-link`。
        /// 正面机位（--p22-facade）离缺口 30m，2.25m 的世界缝只有十几个像素，看不出连廊；
        /// 这里从主路西侧 3/4 角拍，能同时看到连廊正面、底面与右翼西墙，才判得出「是不是连上了」。
        /// </summary>
        private async Task RunLinkProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            int minute = ParseIntArg("--p22-minute=", 990);
            await Shoot(clock, player, camera, minute, new Vector3(-9f, 1.7f, -44f), -22f, 0.24f,
                $"p22-{_tag}-link");
            GetTree().Quit(0);
        }

        /// <summary>打印一帧蹲姿指标：膝角、踝高、头高、下沉量。</summary>
        private static void DumpCrouchPose(PlayerAvatar avatar, FirstPersonController player, string label)        {
            float floorY = player.GlobalPosition.Y - 0.85f;
            avatar.TryGetFootWorld(out Vector3 footL, out Vector3 footR);
            avatar.TryGetLegWorld(true, out _, out _, out _, out float kneeL);
            avatar.TryGetLegWorld(false, out _, out _, out _, out float kneeR);
            avatar.TryGetHeadWorld(out Vector3 head);
            float handL = avatar.TryGetHandWorld(true, out Vector3 hl) ? hl.Y - floorY : float.NaN;
            float handZ = avatar.TryGetHandWorld(true, out Vector3 hz) ? hz.Z - player.GlobalPosition.Z : float.NaN;
            GD.Print($"M7BP crouch {label} blend={avatar.CrouchBlend:F2} offset={avatar.CrouchOffset:F3} " +
                $"ankleL={footL.Y - floorY:F3} ankleR={footR.Y - floorY:F3} " +
                $"kneeL={kneeL:F1} kneeR={kneeR:F1} head={head.Y - floorY:F3} headZ={head.Z - player.GlobalPosition.Z:F3} crouch={player.IsCrouching} " +
                $"handL={handL:F3} handLZ={handZ:F3} " +
                $"lowestLocal={avatar.DebugLowestAnkleY:F3} restAnkle={avatar.DebugAnkleRestHeight:F3} " +
                $"playing={avatar.DebugAnimPlaying} idleHold={avatar.DebugIdleHold} gait={avatar.DebugGaitScale:F2}");
        }

        /// <summary>
        /// M7BO 步态 A/B：`--p22-stride`。
        /// 做法：在离地图 600m 的空地铺一块 200×200 的静态地板，让主角在上面对直走，
        /// 逐物理帧采两脚踝的世界坐标（PlayerAvatar.TryGetFootWorld）。「接触帧」定义为
        /// 脚踝高度落在该脚全段最低点 +3cm 之内——接触相脚底应当相对地面静止，
        /// 它相对世界的横向速度就是滑步速度；拿它除身体速度得到滑步比。
        /// 三档速度（蹲 1.5 / 走 4.0 / 跑 6.5）各跑「旧映射 / 新映射」两遍，直接给 A/B 数字。
        /// 空地是为了排除撞墙、台阶、门洞对速度的影响——这里量的是步态本身。
        /// </summary>
        private async Task RunStrideProbe()
        {
            GD.Print("P22_STRIDE start");
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            GD.Print("P22_STRIDE scene ready");
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("M7BO stride avatar missing");
                GetTree().Quit(1);
                return;
            }
            GD.Print($"P22_STRIDE avatar asset={avatar.AssetFile} locomotion={avatar.HasLocomotion}");
            avatar.EnableThirdPerson(true);

            var floorBody = new StaticBody3D { Name = "StrideFloor", Position = new Vector3(600f, -0.05f, 600f) };
            floorBody.AddChild(new CollisionShape3D
            {
                Name = "StrideFloorShape",
                Shape = new BoxShape3D { Size = new Vector3(200f, 0.1f, 200f) },
            });
            AddChild(floorBody);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

            await MeasureGait(player, avatar, 1.15f, false, true, "walk-legacy");
            await MeasureGait(player, avatar, 1.15f, false, false, "walk-new");
            await MeasureGait(player, avatar, 3.2f, false, true, "run-legacy");
            await MeasureGait(player, avatar, 3.2f, false, false, "run-new");
            // CTL-03 把蹲速从 1.5 降到 0.9，探针按当前真实蹲速量（旧 1.5 会顶到倍率上限）。
            await MeasureGait(player, avatar, 0.9f, true, true, "crouch-legacy");
            await MeasureGait(player, avatar, 0.9f, true, false, "crouch-new");

            // 视觉证据：回到校园实景（越肩机位已知正确），新映射走姿连拍 + 一张蹲姿。
            // 空地上的数字够客观了，但观感要在地图里看：地面、影子、镜头距离都不同。
            player.SprintSpeed = 3.2f;
            player.WalkSpeed = 1.15f;
            player.SelfTestSprint = false;
            if (player.IsCrouching)
            {
                player.SelfTestCrouchEdge = true;
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            player.ApplySave(new Vector3(-2f, 0.85f, 9f), 0f);
            camera.Rotation = new Vector3(0.30f, 0f, 0f);
            player.SelfTestDrive = true;
            player.SelfTestMoveInput = new Vector2(0f, 1f);
            await ToSignal(GetTree().CreateTimer(0.9f), SceneTreeTimer.SignalName.Timeout);
            for (int i = 1; i <= 2; i++)
            {
                await SaveBrowShot($"p22-{_tag}-gait-walk-{i}");
                await ToSignal(GetTree().CreateTimer(0.10f), SceneTreeTimer.SignalName.Timeout);
            }
            player.SelfTestCrouchEdge = true;
            await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-gait-crouch");
            player.SelfTestDrive = false;
            player.SelfTestMoveInput = Vector2.Zero;

            GetTree().Quit(0);
        }

        /// <summary>
        /// 跳跃取证：`--p22-shot --p22-jump`。在校园实景原地跳，按时间点连拍；
        /// 相机跟人一起升，靠地面/影子的相对位置判断是否真的离地、腿是否收起来。
        /// </summary>
        private async Task RunJumpProbe()
        {
            GD.Print("P22_JUMP start");
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("P22_JUMP avatar missing");
                GetTree().Quit(1);
                return;
            }
            avatar.EnableThirdPerson(true);
            // 全身机位：越肩机位会把起跳后的腿裁出画外。
            avatar.SetMobileThirdPerson(true);
            var floorBody = new StaticBody3D { Name = "JumpFloor", Position = new Vector3(-2f, -0.05f, 9f) };
            floorBody.AddChild(new CollisionShape3D
            {
                Name = "JumpFloorShape",
                Shape = new BoxShape3D { Size = new Vector3(20f, 0.1f, 20f) },
            });
            AddChild(floorBody);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

            player.WalkSpeed = 0f;
            player.SprintSpeed = 0f;
            player.ApplySave(new Vector3(-2f, 0.85f, 9f), 0f);
            if (GetTree().Root.FindChild("PanelsCanvas", true, false) is CanvasLayer panels)
                panels.Visible = false;
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            camera.Rotation = new Vector3(0.10f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(2.5f), SceneTreeTimer.SignalName.Timeout);
            GD.Print($"P22_JUMP ready state={GameManager.Instance?.CurrentState} " +
                $"pos={player.GlobalPosition} onFloor={player.IsOnFloor()}");
            player.MobileJumpEdge = true;
            player.SelfTestJumpEdge = true;
            GD.Print($"P22_JUMP trigger onFloor={player.IsOnFloor()} vy={player.Velocity.Y:F2}");
            for (int i = 0; i < 5; i++)
            {
                await ToSignal(GetTree().CreateTimer(0.12f), SceneTreeTimer.SignalName.Timeout);
                GD.Print($"P22_JUMP {i} onFloor={player.IsOnFloor()} vy={player.Velocity.Y:F2} " +
                    $"y={player.GlobalPosition.Y:F2} air={avatar.DebugAirBlend:F2}");
                await SaveBrowShot($"p22-{_tag}-jump-{i}");
            }
            player.SelfTestDrive = false;
            GetTree().Quit(0);
        }

        /// <summary>走/跑取证：`--p22-walk` / `--p22-run`。正常 W 与 Shift 冲刺在校园实景连拍。</summary>
        private async Task RunWalkProbe(bool sprint)
        {
            GD.Print($"P22_WALK start sprint={sprint}");
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar == null)
            {
                GD.Print("P22_WALK avatar missing");
                GetTree().Quit(1);
                return;
            }
            avatar.EnableThirdPerson(true);
            avatar.SetMobileThirdPerson(true);
            player.ApplySave(new Vector3(-2f, 0.85f, 9f), 0f);
            if (GetTree().Root.FindChild("PanelsCanvas", true, false) is CanvasLayer panels)
                panels.Visible = false;
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;
            clock.ProcessMode = Node.ProcessModeEnum.Inherit;
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            camera.Rotation = new Vector3(0.10f, 0f, 0f);
            player.WalkSpeed = 1.15f;
            player.SprintSpeed = 3.2f;
            player.SelfTestSprint = sprint;
            player.SelfTestDrive = true;
            player.SelfTestMoveInput = new Vector2(0f, 1f);
            await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
            string label = sprint ? "run" : "walk";
            // 长按 W 连续走，连拍覆盖一个完整步周期（1.0m 周期 / 1.25m/s = 0.8s）。
            for (int i = 0; i < 12; i++)
            {
                GD.Print($"P22_WALK {i} clip={avatar.DebugActiveClip} scale={avatar.DebugGaitScale:F2}");
                await SaveBrowShot($"p22-{_tag}-{label}-{i}");
                await ToSignal(GetTree().CreateTimer(0.07f), SceneTreeTimer.SignalName.Timeout);
            }
            player.SelfTestDrive = false;
            player.SelfTestMoveInput = Vector2.Zero;
            GetTree().Quit(0);
        }

        private async Task MeasureGait(FirstPersonController player, PlayerAvatar avatar,
            float speed, bool crouch, bool legacy, string label)
        {
            if (crouch)
            {
                player.CrouchSpeed = 1.5f;
            }
            player.SprintSpeed = speed;
            player.WalkSpeed = speed;
            player.SelfTestSprint = label.StartsWith("run");
            avatar.SetGaitLegacy(legacy);
            player.ApplySave(new Vector3(600f, 0.95f, 600f), 0f);
            player.SelfTestDrive = true;
            player.SelfTestMoveInput = new Vector2(0f, 1f);
            if (player.IsCrouching != crouch)
            {
                // 蹲伏沿只在 SelfTestDrive 打开时被 _PhysicsProcess 消费，所以必须放在它之后
                player.SelfTestCrouchEdge = true;
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            // 预热：让倍率缓到目标档，姿态进入稳定步态
            await ToSignal(GetTree().CreateTimer(0.9f), SceneTreeTimer.SignalName.Timeout);

            var t = new System.Collections.Generic.List<float>();
            var dts = new System.Collections.Generic.List<float>();
            var body = new System.Collections.Generic.List<Vector3>();
            var fl = new System.Collections.Generic.List<Vector3>();
            var fr = new System.Collections.Generic.List<Vector3>();
            // 必须按**渲染帧**采样：AnimationPlayer 是在 idle 帧推进骨骼的，物理帧采到的是
            // 上一次渲染后的旧姿态（探针窗口只有几 fps，用物理帧会把姿态变化平均掉）。
            float acc = 0f;
            for (int i = 0; i < 90; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                float dt = (float)GetProcessDeltaTime();
                acc += dt;
                if (!avatar.TryGetFootWorld(out Vector3 left, out Vector3 right))
                {
                    GD.Print($"M7BO stride {label} no foot bones");
                    player.SelfTestDrive = false;
                    player.SelfTestMoveInput = Vector2.Zero;
                    return;
                }
                t.Add(acc);
                dts.Add(dt);
                body.Add(player.GlobalPosition);
                // 存「相对身体」的脚位：步幅 = 一个周期里脚相对身体沿前进轴的行程
                fl.Add(left - player.GlobalPosition);
                fr.Add(right - player.GlobalPosition);
            }
            player.SelfTestDrive = false;
            player.SelfTestMoveInput = Vector2.Zero;

            float elapsed = t[^1] - t[0];
            Vector3 flat = body[^1] - body[0];
            float bodySpeed = new Vector2(flat.X, flat.Z).Length() / Mathf.Max(elapsed, 0.001f);
            Vector3 fwd = new Vector3(flat.X, 0f, flat.Z).Normalized();
            float strideL = StrideExcursion(fl, fwd);
            float strideR = StrideExcursion(fr, fwd);
            float stride = (strideL + strideR) * 0.5f;
            // HQ-07c：程序化 IK 步态下播放倍率不再推进位移，地面速度由相位直接对齐身体速度；
            // stride 对照「每周期 1.0m × 支撑相 0.58」= 0.58m 的摆幅期望值。
            bool proc = avatar.ProceduralWalkActive;
            float ground = proc ? bodySpeed : stride * Mathf.Abs(avatar.GaitScale);
            float slip = Mathf.Max(0f, bodySpeed - ground);
            GD.Print($"M7BO stride {label} speed={speed:F2} crouch={crouch} legacy={legacy} " +
                $"body={bodySpeed:F2} strideL={strideL:F2} strideR={strideR:F2} stride={stride:F2} " +
                $"proc={proc} expect={1.0f * 0.58f:F2} " +
                $"ground={ground:F2} slip={slip:F2} ratio={Mathf.Clamp(slip / Mathf.Max(bodySpeed, 0.01f), 0f, 9f):F2} " +
                $"scale={avatar.GaitScale:F2} frames={t.Count} took={elapsed:F2}s");
        }

        /// <summary>
        /// 单脚步幅：一个周期里脚相对身体、沿前进轴的最大−最小行程（= 一步的长度）。
        /// 这是本轮最稳的量：不依赖接触帧判据，也不受渲染抖动影响，2s 窗口里必有完整循环。
        /// 夹在 0.2~0.9m 之间挡住起步/停下时的半程。
        /// </summary>
        private static float StrideExcursion(System.Collections.Generic.List<Vector3> rel, Vector3 fwd)
        {
            float lo = float.MaxValue;
            float hi = float.MinValue;
            foreach (Vector3 p in rel)
            {
                float v = p.Dot(fwd);
                lo = Mathf.Min(lo, v);
                hi = Mathf.Max(hi, v);
            }
            return Mathf.Clamp(hi - lo, 0.2f, 0.9f);
        }

        /// <summary>
        /// M7BJ 单张取证：`--p22-dorm` 用。布好取证局（GameManager/Time/昼夜/环境）+ 指定时刻/机位，
        /// 只出一张图。九图机位不含宿舍与 18:00 边界，这两处要单独取证。
        /// </summary>
        private async Task RunStillProbe(string label, int minute, Vector3 pos, float yaw, float pitch)
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            clock.AdvanceMinutes(minute - clock.CurrentTime);
            player.ApplySave(pos, yaw);
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
            await SaveBrowShot($"p22-{_tag}-{label}");
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BJ 换批边界取证：`--p22-duskpair`。同一机位拍 17:59（黄昏组）与 18:00（WGlow 接管）两张，
        /// 用来证明两组窗光位置重合、切换只多亮几间而不是「换了一批窗」。
        /// </summary>
        private async Task RunDuskPairProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            player.ApplySave(new Vector3(-2f, 1.70f, 9f), 0f);
            camera.Rotation = new Vector3(0.05f, 0f, 0f);
            clock.AdvanceMinutes(GameConstants.WindowGlowOnMinute - 1 - clock.CurrentTime);
            // 取证时钟必须冻住：TimeManager 自己会按真实时间走分钟，等 1.2s 再截图就可能
            // 已经跨到 18:00（18:00 一到黄昏组被 WGlow 顶掉，这张「17:59」就成了假证据）。
            clock.ProcessMode = Node.ProcessModeEnum.Disabled;
            // `--p22-hidedusk`：把黄昏那批关掉再拍同一时刻，差分就是「黄昏组占了哪几格窗」。
            bool hideDusk = HasUserArg("--p22-hidedusk");
            if (GetTree().Root.FindChild("DuskLitWindows", true, false) is Node3D duskNode)
            {
                GD.Print($"P22_DUSK found visible={duskNode.Visible} children={duskNode.GetChildCount()}");
                foreach (Node child in duskNode.GetChildren())
                {
                    if (child is MeshInstance3D pane)
                        GD.Print($"P22_DUSK pane {pane.Name} vis={pane.IsVisibleInTree()} " +
                            $"pos={pane.GlobalPosition} aabb={pane.GetAabb()} mat={pane.MaterialOverride?.ResourceName}");
                }
                if (GetTree().Root.FindChild("WGlowT_0", true, false) is MeshInstance3D refPane)
                    GD.Print($"P22_REF WGlowT_0 vis={refPane.IsVisibleInTree()} pos={refPane.GlobalPosition} " +
                        $"aabb={refPane.GetAabb()} mat={refPane.MaterialOverride?.ResourceName}");
                // 对照版：把每块 pane 自己关掉（只关组节点的 Visible 会被 DayNightLighting
                // 的下一次 Refresh 顶回来，之前那次「无黄昏组」就是这么白拍的）。
                if (hideDusk)
                {
                    duskNode.Visible = false;
                    foreach (Node child in duskNode.GetChildren())
                    {
                        if (child is Node3D pane)
                            pane.Visible = false;
                    }
                    GD.Print("P22_DUSK hidden (panes Visible=false)");
                }
            }
            else
            {
                GD.Print("P22_DUSK not-found");
            }
            await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
            GD.Print($"P22_DUSK shot1 minute={clock.CurrentTime}");
            await SaveBrowShot($"p22-{_tag}-dusk-1759");
            clock.AdvanceMinutes(1);
            await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
            GD.Print($"P22_DUSK shot2 minute={clock.CurrentTime}");
            await SaveBrowShot($"p22-{_tag}-dusk-1800");
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BK 黄昏色温曲线取证：`--p22-duskcurve`。同一机位（duskpair 那台）在
        /// 17:15 / 17:35 / 17:50 / 18:00 各拍一张，用来验「18:00 那一刀硬切」是否被抹平。
        /// 每推完一个时刻立刻冻时钟（M7BJ 的坑：1.2s 的截图窗口足够跨过一条时间边界）。
        /// </summary>
        private async Task RunDuskCurveProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            player.ApplySave(new Vector3(-2f, 1.70f, 9f), 0f);
            camera.Rotation = new Vector3(0.05f, 0f, 0f);
            foreach (int minute in new[] { 1035, 1055, 1070, 1080, 1095, 1110 })
            {
                clock.AdvanceMinutes(minute - clock.CurrentTime);
                clock.ProcessMode = Node.ProcessModeEnum.Disabled;
                await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
                GD.Print($"P22_DUSKCURVE minute={clock.CurrentTime}");
                await SaveBrowShot($"p22-{_tag}-duskcurve-{minute}");
            }
            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BL 亮窗陆续起亮取证：`--p22-windowramp`。同机位（duskpair 那台）拍
        /// 18:00 / 18:06 / 18:12 / 18:18，看亮窗是不是一块块加上去（而不是整批同点）。
        /// </summary>
        private async Task RunWindowRampProbe()
        {
            (TimeManager clock, FirstPersonController player, Camera3D camera) = await PrepareProbeScene();
            player.ApplySave(new Vector3(-2f, 1.70f, 9f), 0f);
            camera.Rotation = new Vector3(0.05f, 0f, 0f);
            foreach (int minute in new[] { 1080, 1086, 1092, 1098, 1110 })
            {
                clock.AdvanceMinutes(minute - clock.CurrentTime);
                clock.ProcessMode = Node.ProcessModeEnum.Disabled;
                await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
                int lit = 0;
                foreach (string n in new[] { "WGlowT_", "WGlowD_", "WGlowG_" })
                {
                    // 只统计，不参与判定：日志里给出「此刻亮了几块」，方便与报告对数。
                    foreach (Node node in GetTree().Root.FindChildren(n + "*", "", true, false))
                        if (node is MeshInstance3D m && m.IsVisibleInTree())
                            lit++;
                }
                GD.Print($"P22_RAMP minute={clock.CurrentTime} lit={lit}");
                if (minute == 1080)
                {
                    foreach (string n in new[] { "WGlowT_", "WGlowD_", "WGlowG_" })
                        foreach (Node node in GetTree().Root.FindChildren(n + "*", "", true, false))
                            if (node is MeshInstance3D m)
                                GD.Print($"P22_RAMP_PIECE {m.Name} vis={m.IsVisibleInTree()}");
                }
                await SaveBrowShot($"p22-{_tag}-windowramp-{minute}");
            }
            GetTree().Quit(0);
        }

        /// <summary>取证局通用布景：有主场景节点就复用，没有就地补一份。</summary>
        private async Task<(TimeManager Clock, FirstPersonController Player, Camera3D Camera)> PrepareProbeScene()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
            TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
            if (game == null)
            {
                game = new GameManager { Name = "ProbeGameManager" };
                AddChild(game);
            }
            if (clock == null)
            {
                clock = new TimeManager { Name = "ProbeClock" };
                AddChild(clock);
            }
            game.StartNewGame();
            if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
                AddChild(new World.DayNightLighting { Name = "ProbeLighting" });
            if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
                AddChild(new World.EnvironmentManager { Name = "ProbeEnvironment" });

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            HideDebugChrome();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;
            // 主菜单挂在 PanelsCanvas 上，不是 HUDCanvas；开机还有一个 ZIndex=100 的
            // BootSplash（静帧键艺 + 缓推），两者都会盖住取证画面——2026-12-13 的
            // duskcurve 六张全是键艺，就是漏了这个。
            if (GetTree().Root.FindChild("MainMenuPanel", true, false) is CanvasItem menu)
                menu.Visible = false;
            if (GetTree().Root.FindChild("BootSplash", true, false) is Node splash)
                splash.QueueFree();

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");
            return (clock, player, camera);
        }

        /// <summary>
        /// M7BI 光溢出成本 A/B：`--p22-perf`。同一进程、同一机位（21:30 night-mainblock），
        /// 先量 30 帧「灯开」的 GPU 毫秒，再把 23 盏 Spill 点光隐藏量 30 帧「灯关」。
        /// 用 RenderingServer 的 viewport 渲染计时（与 MaxFps/vsync 无关），比 --print-fps 可信。
        /// 判据：两段差值落在噪声内（或灯关更快），即本轮夜景光溢出不吃帧。
        /// </summary>
        private async Task RunSpillPerfProbe()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
            TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
            if (game == null)
            {
                game = new GameManager { Name = "PerfGameManager" };
                AddChild(game);
            }
            if (clock == null)
            {
                clock = new TimeManager { Name = "PerfClock" };
                AddChild(clock);
            }
            game.StartNewGame();
            if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
                AddChild(new World.DayNightLighting { Name = "PerfLighting" });
            if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
                AddChild(new World.EnvironmentManager { Name = "PerfEnvironment" });

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            HideDebugChrome();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");
            clock.AdvanceMinutes(1290 - clock.CurrentTime);
            player.ApplySave(new Vector3(-14f, 1.7f, -30f), 0f);
            camera.Rotation = new Vector3(0.09f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var spills = new List<Light3D>();
            CollectSpills(GetTree().Root, spills);
            // P2-3 定位遗留：这里曾卡在 SPIKE_BUILT 之后不再前进（FINAL §九·4）。
            // 现在保留一条就绪日志（状态/时刻/灯数），以后再卡一眼能看出停在哪一段。
            GD.Print($"P22_PERF ready state={GameManager.Instance?.CurrentState} " +
                $"clock={clock.CurrentTime} spills={spills.Count}");

            // 预热 60 帧：Arc 集显在空转后会掉频，头一段永远偏慢；不预热就量等于量时钟爬坡。
            for (int i = 0; i < 60; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            // 交替八段（关→开→关→开…）×20 帧：Arc 集显在这几秒里仍在掉频/爬频，
            // 单段对比会被漂移吃掉（实测首段永远偏快 2–4ms），所以再按「段序」做一次线性去漂移。
            var blocks = new List<(int Index, bool On, float Ms)>();
            for (int i = 0; i < 8; i++)
            {
                bool on = i % 2 == 1;
                foreach (Light3D light in spills)
                    light.Visible = on;
                blocks.Add((i, on, await MeasureGpuMs(20)));
            }
            foreach (Light3D light in spills)
                light.Visible = true;

            string detail = string.Join(" ", blocks.Select(b => $"{(b.On ? "on" : "off")}={b.Ms:F2}"));
            // 块均值对段序做最小二乘，残差里的 on/off 差就是去掉漂移后的灯成本。
            double n = blocks.Count;
            double sumX = blocks.Sum(b => (double)b.Index), sumY = blocks.Sum(b => (double)b.Ms);
            double sumXY = blocks.Sum(b => (double)b.Index * b.Ms), sumXX = blocks.Sum(b => (double)b.Index * b.Index);
            double slope = (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
            double intercept = (sumY - slope * sumX) / n;
            double resOn = blocks.Where(b => b.On).Average(b => b.Ms - (intercept + slope * b.Index));
            double resOff = blocks.Where(b => !b.On).Average(b => b.Ms - (intercept + slope * b.Index));
            GD.Print($"P22_PERF gpu_ms {detail}");
            GD.Print($"P22_PERF drift slope={slope:+0.000;-0.000}ms/段 resid_on={resOn:F2} resid_off={resOff:F2} delta={resOn - resOff:+0.00;-0.00}");

            // S18：同一机位/同一时刻/灯全开的整帧稳态——帧时、draw call、三角面、显存。
            // 帧时取 90 帧墙钟均值（含 VSync 后的实际节奏），与 gpu_ms 分开记，别混为一谈。
            double sumDt = 0.0;
            const int frameSamples = 90;
            var frameTimes = new List<double>(frameSamples);
            for (int i = 0; i < frameSamples; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                double dt = GetProcessDeltaTime();
                sumDt += dt;
                frameTimes.Add(dt * 1000.0);
            }
            double frameMs = sumDt / frameSamples * 1000.0;
            // PERF-02 部分：1% low / 0.1% low。均值 18ms 掩盖不住偶发 33ms 卡顿，
            // 排序后取最慢的 1% 帧（90 帧里约 1 帧），换算成等效 fps 一起记。
            frameTimes.Sort();
            double p1 = frameTimes[Mathf.Max(0, frameTimes.Count - Mathf.Max(1, frameTimes.Count / 100))];
            double p01 = frameTimes[frameTimes.Count - 1];
            GD.Print($"P22_PERF lows avg={frameMs:F2}ms p1={p1:F2}ms p1_fps={1000.0 / p1:F1} " +
                $"worst={p01:F2}ms worst_fps={1000.0 / p01:F1}");
            long drawCalls = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
            long primitives = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
            double vramMb = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / (1024.0 * 1024.0);
            GD.Print($"P22_PERF frame_ms={frameMs:F2} dc={drawCalls} prim={primitives} vram_mb={vramMb:F0}");

            GetTree().Quit(0);
        }

        private async Task<float> MeasureGpuMs(int frames)
        {
            Rid viewport = GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            // 预热：前几帧含材质/阴影/聚簇刷新，不进均值。
            for (int i = 0; i < 8; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double sum = 0;
            for (int i = 0; i < frames; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                sum += RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
            }
            return (float)(sum / frames);
        }

        private static void CollectSpills(Node node, List<Light3D> found)
        {
            if (node is Light3D light && node.Name.ToString() == "Spill")
                found.Add(light);
            foreach (Node child in node.GetChildren())
                CollectSpills(child, found);
        }

        /// <summary>
        /// M7BI 第二轮排查：`--p22-brow2`。把 Vis_TeachFacade / Vis_FacadeWindows 的
        /// 直接子节点逐个单独隐藏，每个出一张同机位图；哪一张的暗斑消失，哪一件就是来源。
        /// 第一轮按「类」关（AC/壁柱/线脚…）时单个类都没效果，说明来源要么在别的类里，
        /// 要么是「类内某一具体件」，所以这一轮按「件」关。
        /// </summary>
        private async Task RunBrowProbe2()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
            TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
            if (game == null)
            {
                game = new GameManager { Name = "BrowGameManager" };
                AddChild(game);
            }
            if (clock == null)
            {
                clock = new TimeManager { Name = "BrowClock" };
                AddChild(clock);
            }
            game.StartNewGame();
            if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
                AddChild(new World.DayNightLighting { Name = "BrowLighting" });
            if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
                AddChild(new World.EnvironmentManager { Name = "BrowEnvironment" });

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            HideDebugChrome();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            player.ApplySave(new Vector3(-14f, 1.7f, -26f), 0f);
            camera.Rotation = new Vector3(0.06f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            await SaveBrowShot("p22-brow2-base");

            var targets = new List<Node3D>();
            foreach (string groupName in new[] { "Vis_TeachFacade", "Vis_FacadeWindows" })
            {
                if (GetTree().Root.FindChild(groupName, true, false) is not Node3D group)
                    continue;
                foreach (Node child in group.GetChildren())
                {
                    if (child is Node3D node3D)
                        targets.Add(node3D);
                }
            }
            GD.Print($"P22_BROW2 targets={targets.Count}");
            int index = 0;
            foreach (Node3D target in targets)
            {
                string label = new string(target.Name.ToString()
                    .Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
                string aabb = target is VisualInstance3D vi
                    ? $"aabb={vi.GetAabb().Size} at={vi.GetAabb().Position}"
                    : "aabb=-";
                GD.Print($"P22_BROW2 {index:00} {target.Name} pos={target.GlobalPosition} {aabb}");
                target.Visible = false;
                await SaveBrowShot($"p22-brow2-{index:00}-{label}");
                target.Visible = true;
                index++;
            }

            GetTree().Quit(0);
        }

        /// <summary>
        /// M7BI 排查模式：`--p22-brow`。在 teach-facade 机位连拍，每张只关一类嫌疑件
        /// （或一种渲染项：太阳阴影 / SSAO），用「暗斑消失的那一张」给窗顶「黑眉毛」定位。
        /// 单因证据比猜参数可靠：M7BC 曾按「窗台投影」改过一次，M7BD 又排除了外机，
        /// 两轮都没落到真凶上，就是因为一直在猜而不是逐类关。
        /// 图落 reports/p22-brow-<序号>-<项>.png。
        /// </summary>
        private async Task RunBrowProbe()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
            TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
            if (game == null)
            {
                game = new GameManager { Name = "BrowGameManager" };
                AddChild(game);
            }
            if (clock == null)
            {
                clock = new TimeManager { Name = "BrowClock" };
                AddChild(clock);
            }
            game.StartNewGame();
            if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
                AddChild(new World.DayNightLighting { Name = "BrowLighting" });
            if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
                AddChild(new World.EnvironmentManager { Name = "BrowEnvironment" });

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            HideDebugChrome();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = false;

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");
            clock.AdvanceMinutes(720 - clock.CurrentTime);
            player.ApplySave(new Vector3(-14f, 1.7f, -26f), 0f);
            camera.Rotation = new Vector3(0.06f, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            Godot.Environment? env = FindDescendant<WorldEnvironment>(GetTree().Root)?.Environment;
            DirectionalLight3D? sun = FindDescendant<DirectionalLight3D>(GetTree().Root);

            await SaveBrowShot("p22-brow-0-base");

            if (sun != null)
            {
                sun.ShadowEnabled = false;
                await SaveBrowShot("p22-brow-1-nosunshadow");
                sun.ShadowEnabled = true;
            }
            if (env != null)
            {
                bool ssao = env.SsaoEnabled;
                env.SsaoEnabled = false;
                await SaveBrowShot("p22-brow-2-nossao");
                env.SsaoEnabled = ssao;
            }

            (string Label, string Token)[] classes =
            {
                ("glass", "Vis_WinGlassBatch"),
                ("frame", "Vis_WinFrameBatch"),
                ("sill", "Vis_WinSillBatch"),
                ("dusk-lit", "DuskLitWindows"),
                ("ac", "Vis_TeachAC"),
                ("pilaster", "Vis_TeachPilaster"),
                ("band", "Vis_TeachBand"),
                ("facade-props", "Vis_TeachFacade"),
            };
            int seq = 3;
            foreach ((string label, string token) in classes)
            {
                var hidden = new List<Node3D>();
                HideByName(GetTree().Root, token, hidden);
                await SaveBrowShot($"p22-brow-{seq}-hide-{label}");
                foreach (Node3D item in hidden)
                    item.Visible = true;
                seq++;
            }

            GetTree().Quit(0);
        }

        private static void HideByName(Node node, string token, List<Node3D> hidden)
        {
            if (node.Name.ToString().Contains(token) && node is Node3D node3D)
            {
                // 整棵子树一起关（父节点关掉后子节点不渲染）；逐个记下以便原样恢复。
                if (node3D.Visible)
                {
                    node3D.Visible = false;
                    hidden.Add(node3D);
                }
            }
            foreach (Node child in node.GetChildren())
                HideByName(child, token, hidden);
        }

        private static T? FindDescendant<T>(Node node) where T : Node
        {
            if (node is T match)
                return match;
            foreach (Node child in node.GetChildren())
            {
                if (FindDescendant<T>(child) is T found)
                    return found;
            }
            return null;
        }

        /// <summary>截当前帧并按角色屏幕位置裁一块（全身取证用，越肩近景拍不到腿）。</summary>
        private async Task SaveCropShot(string stem, Camera3D camera, Node3D target, Vector2I size)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Image image = GetViewport().GetTexture().GetImage();
            Vector2 screen = camera.UnprojectPosition(target.GlobalPosition + new Vector3(0f, 0.75f, 0f));
            int w = Mathf.Min(size.X, image.GetWidth());
            int h = Mathf.Min(size.Y, image.GetHeight());
            int x = Mathf.Clamp((int)screen.X - w / 2, 0, image.GetWidth() - w);
            int y = Mathf.Clamp((int)screen.Y - h / 2, 0, image.GetHeight() - h);
            Image crop = image.GetRegion(new Rect2I(x, y, w, h));
            string path = ReportPaths.ShotFile($"{stem}.png");
            Error err = crop.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P22_CROP_SAVED {path} at=({x},{y},{w},{h}) screen={screen}"
                : $"P22_CROP_FAILED {stem} {err}");
        }

        private async Task SaveBrowShot(string stem)
        {
            // 关掉一个类之后必须走两帧，否则截到的还是上一帧的画面。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string path = ReportPaths.ShotFile($"{stem}.png");
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P22_BROW_SAVED {path}"
                : $"P22_BROW_FAILED {stem} {err}");
        }

        /// <summary>
        /// P2-1（2026-12-30 校园重排）东门取证：`--p22-shot --p22-eastgate`。
        /// 只移动玩家/相机、推进时钟、隐藏玩家可视子树、冻结；不改场景几何/节点名/玩法状态。
        /// 与 P0-3 RelayoutBeforeShot 同口径（相机 TopLevel、眼高 +1.45、ForceDraw 后存图）：
        /// 机位全部取 CampusLayout（EastGate* / Gatehouse*），输出 reports/relayout-P2-1-gate.png
        /// （本机窗口 1564×1021）。相机不隐藏 GuardRoom（要拍它）。
        /// </summary>
        private async Task RunEastGateShot()
        {
            var game = new GameManager { Name = "EastGateShotGameManager" };
            var clock = new TimeManager { Name = "EastGateShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "EastGateShotLighting" };
            var environment = new World.EnvironmentManager { Name = "EastGateShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // 门外看东门：略偏西 + 右偏 4.5°，让开口、门楼与东侧传达室同框，门内方向可见。
            await ShootEastGate(clock, player, camera, 600,
                new Vector3(CampusLayout.EastGateCenterX - 1.1f, 0f, CampusLayout.EastGateLineZ + 9f),
                -4.5f, 0.03f, "relayout-P2-1-gate.png");
            // 门内看成形开口与传达室（第二视角：写临时目录，报告里与第一张合成两联图）。
            await ShootEastGate(clock, player, camera, 600,
                new Vector3(CampusLayout.EastGateCenterX - 4.4f, 0f, CampusLayout.EastGateLineZ - 9.4f),
                213f, 0.02f, null);
            GetTree().Quit(0);
        }

        private async Task ShootEastGate(TimeManager clock, FirstPersonController player, Camera3D camera,
            int minute, Vector3 position, float yaw, float pitch, string? fileName)
        {
            int step = minute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
            player.ProbeTeleport(position, yaw);
            if (player.ThirdPerson)
                player.SetThirdPerson(false);
            foreach (Node c in player.GetChildren())
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            player.SetPhysicsProcess(false);
            player.SetProcess(false);
            player.SetProcessInput(false);
            FreezeEastGateSubtree(player);
            // 0.8s 沉降期间第一人称控制器会把 PlayerAvatar 重新显出来；相机 TopLevel 后它正好贴在
            // 镜头里，会拍到衣料/头发背面的大片暗红碎片（首拍踩坑）。冻结后必须再压一次可见性。
            foreach (Node c in player.GetChildren())
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            camera.TopLevel = true;
            camera.GlobalPosition = new Vector3(position.X, position.Y + 1.45f, position.Z);
            camera.RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string path = fileName == null
                ? System.IO.Path.Combine(System.IO.Path.GetTempPath(), "relayout-P2-1-gate-in.png")
                : ReportPaths.ShotFile(fileName);
            RenderingServer.ForceDraw();
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"EASTGATE_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} " +
                  $"minute={clock.CurrentTime} yaw={yaw} pitch={pitch}"
                : $"EASTGATE_SHOT_FAILED {path} {err}");
        }

        private static void FreezeEastGateSubtree(Node node)
        {
            node.SetProcess(false);
            node.SetProcessInput(false);
            node.SetPhysicsProcess(false);
            foreach (Node child in node.GetChildren())
                FreezeEastGateSubtree(child);
        }

        /// <summary>
        /// P2-2（2026-12-31 校园重排）三栋教学楼同框取证：`--p22-shot --p22-teach`。
        /// 默认两联（左 1564×1021 / 12px 竖条 / 右 1564×1021 → 3140×1021）：
        ///   左联 = 站在田径场内南侧 (x=-4.31,z=32.12,y=1.45,FOV88) 朝北看三栋同排（P1 旧 V1_Trees 树列
        ///          仅用相机选位避让、不删旧物；两侧树列仍会压部分立面）；
        ///   右联 = 同朝向北、机位抬高到田径场南沿上空 y=22（仍只动相机选位），跨过现有树冠，三栋
        ///          腾文/鸿文/汇文 + 楼名牌 + 薄壳顶面同框可辨。
        /// 只移动玩家/相机、推进时钟、隐藏玩家可视子树、冻结；不改场景/玩法状态。
        /// 带自定义 `--p22-tag=xxx --p22-camx/camy/camz/yaw/pitch/fov/minute` 时只出单幅诊断图。
        /// </summary>
        private async Task RunTeachP2Shot()
        {
            var game = new GameManager { Name = "TeachP2ShotGameManager" };
            var clock = new TimeManager { Name = "TeachP2ShotClock" };
            AddChild(game);
            AddChild(clock);
            game.StartNewGame();

            var lighting = new World.DayNightLighting { Name = "TeachP2ShotLighting" };
            var environment = new World.EnvironmentManager { Name = "TeachP2ShotEnvironment" };
            AddChild(lighting);
            AddChild(environment);

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            float midX = (CampusLayout.TengWen.MinX + CampusLayout.HuiWen.MaxX) * 0.5f;
            float groundZ = CampusLayout.Track.MaxZ - 0.5f;
            player.ProbeTeleport(new Vector3(midX, 0f, groundZ), 0f);
            if (player.ThirdPerson)
                player.SetThirdPerson(false);
            foreach (Node c in player.GetChildren())
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            player.SetPhysicsProcess(false);
            player.SetProcess(false);
            player.SetProcessInput(false);
            FreezeEastGateSubtree(player);
            // P2-1 踩坑复压：0.8s 沉降期间 FirstPersonController 会把 PlayerAvatar 重显，冻结后再隐藏一次。
            foreach (Node c in player.GetChildren())
                if (c is Node3D n3 && c != camera && c is not Light3D)
                    n3.Visible = false;
            camera.TopLevel = true;
            camera.KeepAspect = Camera3D.KeepAspectEnum.Height;

            async Task<Image> Capture(float cx, float cy, float cz, float yaw, float pitch, float fov, int minute)
            {
                int step = minute - clock.CurrentTime;
                if (step > 0)
                    clock.AdvanceMinutes(step);
                camera.Fov = fov;
                camera.GlobalPosition = new Vector3(cx, cy, cz);
                camera.RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                RenderingServer.ForceDraw();
                return GetViewport().GetTexture().GetImage();
            }

            string outName = ParseTag();
            if (outName != "shot")
            {
                float cx = ParseFloatArg("--p22-camx=", midX);
                float cz = ParseFloatArg("--p22-camz=", groundZ);
                float cy = ParseFloatArg("--p22-camy=", 1.45f);
                float yaw = ParseFloatArg("--p22-yaw=", 0f);
                float pitch = ParseFloatArg("--p22-pitch=", 0.05f);
                float fov = ParseFloatArg("--p22-fov=", 88f);
                int minute = ParseIntArg("--p22-minute=", 600);
                Image image = await Capture(cx, cy, cz, yaw, pitch, fov, minute);
                string path = ReportPaths.ShotFile($"relayout-P2-2-teach-{outName}.png");
                Error err = image.SavePng(path);
                GD.Print(err == Error.Ok
                    ? $"TEACH_P2_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} " +
                      $"cam=({cx:0.00},{cy:0.00},{cz:0.00}) yaw={yaw:0.0} pitch={pitch:0.00} fov={fov:0.0} minute={clock.CurrentTime}"
                    : $"TEACH_P2_SHOT_FAILED {path} {err}");
                GetTree().Quit(0);
                return;
            }

            Image ground = await Capture(midX, 1.45f, groundZ, 0f, 0.05f, 88f, 600);
            Image aerial = await Capture(midX, 22f, 32.5f, 0f, -0.43f, 86f, 600);
            int gap = 12;
            int tw = ground.GetWidth() + aerial.GetWidth() + gap;
            int th = Mathf.Max(ground.GetHeight(), aerial.GetHeight());
            Image combined = Image.CreateEmpty(tw, th, false, Image.Format.Rgb8);
            combined.Fill(new Color(0.07f, 0.08f, 0.09f));
            combined.BlitRect(ground, new Rect2I(0, 0, ground.GetWidth(), ground.GetHeight()), new Vector2I(0, 0));
            combined.BlitRect(aerial, new Rect2I(0, 0, aerial.GetWidth(), aerial.GetHeight()),
                new Vector2I(ground.GetWidth() + gap, 0));
            string finalPath = ReportPaths.ShotFile("relayout-P2-2-teach.png");
            Error saveErr = combined.SavePng(finalPath);
            GD.Print(saveErr == Error.Ok
                ? $"TEACH_P2_SHOT_SAVED {finalPath} size={combined.GetWidth()}x{combined.GetHeight()} " +
                  $"ground=({midX:0.00},1.45,{groundZ:0.00}) fov=88 aerial=({midX:0.00},22.00,32.50) pitch=-0.43 fov=86 minute={clock.CurrentTime}"
                : $"TEACH_P2_SHOT_FAILED {finalPath} {saveErr}");
            GetTree().Quit(0);
        }

        private async Task Run()
        {
            // 等父场景 _Ready 把运行栈（GameManager/Time/HUD/NPC）装完；子节点 _Ready 先于父。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            GameManager? game = GetNodeOrNull<GameManager>("../GameManager");
            TimeManager? clock = GetNodeOrNull<TimeManager>("../TimeManager");
            if (game == null)
            {
                game = new GameManager { Name = "P22ShotGameManager" };
                AddChild(game);
            }
            if (clock == null)
            {
                clock = new TimeManager { Name = "P22ShotClock" };
                AddChild(clock);
            }
            game.StartNewGame();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
                hud.Visible = true;

            if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
                AddChild(new World.DayNightLighting { Name = "P22ShotLighting" });
            if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
                AddChild(new World.EnvironmentManager { Name = "P22ShotEnvironment" });

            // 参考图 HUD 需要一条在屏任务；P22 从 12:30 新局开始没有时段任务，
            // 用调试入口强制一条“追校”目标（只影响取证局，正式局仍走 QuestManager 时段表）。
            if (GetNodeOrNull<QuestManager>("../QuestManager") is QuestManager quest
                && GetTree().Root.FindChild("TeachingBuilding", true, false) is Node3D teach)
            {
                quest.ForceQuest("追校", "同正教学楼", "教学楼入口", teach, 8f);
            }

            // M7BB：A/B 量人群成本——`--p22-nocrowd` 时不铺人群，用 RENDER_TOTAL_PRIMITIVES_IN_FRAME
            // 的差值回答「11 个 v2 学生到底多画多少面」。
            if (!HasUserArg("--p22-nocrowd"))
                SpawnCrowdBacks();


            // DebugTool 在自己的 _Ready 里会把 DebugOverlay 重新置可见；等它建完再关，
            // 否则第一张 campus-approach 会把左侧整列调试文本一起截进去。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            HideDebugChrome();

            // M7BD 排查用：`--p22-hideac` 隐掉 16 台外机（机臂/冷凝管一起），
            // 用来判断窗顶那排「黑眉毛」是外机自身还是它的投影。
            if (HasUserArg("--p22-hideac")
                && GetTree().Root.FindChild("Vis_TeachFacade", true, false) is Node3D facade)
            {
                foreach (Node child in facade.GetChildren())
                {
                    string n = child.Name.ToString();
                    if (n.Contains("TeachAC") && child is Node3D ac)
                        ac.Visible = false;
                }
            }

            FirstPersonController player = GetNode<FirstPersonController>("../Player");
            Camera3D camera = player.GetNode<Camera3D>("Camera3D");

            // M2b 取证：从东门内向北看主教学楼主楼（参考图同轴）
            // P2-1：机位按东门新位（CampusLayout.EastGate*）换算——旧南门 (0,0)/(0,51) 机位作废。
            float eastGateX = CampusLayout.EastGateCenterX;
            float eastGateZ = CampusLayout.EastGateLineZ;
            await Shoot(clock, player, camera, 720,
                new Vector3(eastGateX, 1.65f, eastGateZ + 12f), 0f, 0.05f, "campus-approach");

            await Shoot(clock, player, camera, 720, new Vector3(-14f, 1.7f, -30f), 0f, 0.09f, "mainblock-view");

            // M3 取证：越肩第三人称（校门口朝校内，参考图同向）
            var avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatar != null)
            {
                avatar.EnableThirdPerson(true);
                avatar.ApplyEvidenceWalkPose(1.15f);
                await Shoot(clock, player, camera, 720,
                    new Vector3(eastGateX - 2f, 0.85f, eastGateZ + 9f), 0f, 0.20f, "over-shoulder");
                avatar.ClearEvidenceWalkPose();
                avatar.EnableThirdPerson(false);
            }

            // M2 取证：教学楼南立面（站位在楼前步道，朝北看；放在最前，保证正午光）
            await Shoot(clock, player, camera, 720, new Vector3(-14f, 1.7f, -26f), 0f, 0.06f, "teach-facade");

            // P2-1：校门正面三时段由旧围墙门 (0, 38..42) 改到东门内侧向北/向南看东门新位。
            await Shoot(clock, player, camera, 720,
                new Vector3(eastGateX, 0.85f, eastGateZ - 9f), 180f, 0.03f, "in-noon");
            await Shoot(clock, player, camera, 1070,
                new Vector3(eastGateX, 0.85f, eastGateZ - 11f), 180f, 0.03f, "in-dusk");
            // M3 参考同构：黄昏越肩，人物左、校门右、教学楼在中
            var avatarDusk = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
            if (avatarDusk != null)
            {
                avatarDusk.EnableThirdPerson(true);
                avatarDusk.ApplyEvidenceWalkPose(1.15f);
                await Shoot(clock, player, camera, 1070,
                    new Vector3(eastGateX - 2f, 0.85f, eastGateZ + 9f), 0f, 0.20f, "over-shoulder-dusk");
                avatarDusk.ClearEvidenceWalkPose();
                avatarDusk.EnableThirdPerson(false);
            }
            // 参考图同构：站在校门内侧朝北看教学楼（黄昏），校门在画面前景
            await Shoot(clock, player, camera, 1070,
                new Vector3(eastGateX - 2f, 1.70f, eastGateZ + 9f), 0f, 0.05f, "dusk-campus");
            await Shoot(clock, player, camera, 1290,
                new Vector3(eastGateX, 0.85f, eastGateZ - 13f), 180f, 0.04f, "in-night");
            // M7BD：夜景主楼机位。原 in-night 是校门机位（楼体不在画内），
            // 窗玻璃加了常量自发光后一直没在夜里验过——需要一张同轴夜景才能判断
            // 111 樘窗是「亮着的教室」还是「一排蓝色屏幕」。
            await Shoot(clock, player, camera, 1290, new Vector3(-14f, 1.7f, -30f), 0f, 0.09f, "night-mainblock");



            GetTree().Quit(0);
        }

        private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
            int minute, Vector3 position, float yaw, float pitch, string label)
        {
            int step = minute - clock.CurrentTime;
            if (step > 0)
                clock.AdvanceMinutes(step);
            int index = _shotIndex++;
            if (index < _skip || (_take >= 0 && index >= _skip + _take))
                return;
            player.ApplySave(position, yaw);
            camera.Rotation = new Vector3(pitch, 0f, 0f);
            await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (GetTree().Root.FindChild("HudAutoFade", true, false) is DormitoryNotes.UI.HudAutoFade fade)
                fade.Poke();
            if (GetTree().Root.FindChild("HUDCanvas", true, false) is CanvasLayer hud)
            {
                hud.Visible = true;
                GD.Print($"P22_HUD found vis={hud.Visible} layer={hud.Layer} children={hud.GetChildCount()}");
                if (hud.GetNodeOrNull("TopLeft") is Control topLeft)
                    GD.Print($"P22_HUD topLeft vis={topLeft.Visible} pos={topLeft.Position} size={topLeft.Size} mod={topLeft.Modulate}");
            }
            else
            {
                GD.Print("P22_HUD not found");
            }

            // 取证画面只要参考图那套 HUD：调试浮层/自动存档胶囊/空交互条一律不进入截图。
            HideDebugChrome();
            if (GetTree().Root.FindChild("QuestPanel", true, false) is DormitoryNotes.UI.QuestPanel questPanel)
                questPanel.Show("追校", "同正教学楼 · 81m", false);
            // 参考图 HUD 只有罗盘/任务/四图标：取证帧隐去时间、数值行与任务黑底。
            Node root = GetTree().Root;
            if (root.FindChild("TopLeft", true, false) is Control hudTopLeft)
            {
                foreach (string name in new[] { "TimeDisplay", "DayDisplay", "PeriodDisplay" })
                    if (hudTopLeft.GetNodeOrNull<Control>(name) is { } c)
                        c.Visible = false;
            }
            if (root.FindChild("TopRight", true, false) is Control hudTopRight)
            {
                foreach (string name in new[] { "SanityText", "StaminaTextTop", "BatteryText" })
                    if (hudTopRight.GetNodeOrNull<Control>(name) is { } c)
                        c.Visible = false;
                if (hudTopRight.GetNodeOrNull<Control>("StatusBack") is { } sb)
                    sb.Visible = false;
            }
            if (root.FindChild("QuestPanel", true, false) is DormitoryNotes.UI.QuestPanel qp
                && qp.GetNodeOrNull<Control>("Background") is { } questBg)
                questBg.Visible = false;
            // 任务卡是淡入的；只等一帧会截到 alpha≈0 的初始状态，补 0.22s 让淡入完成。
            await ToSignal(GetTree().CreateTimer(0.22f), SceneTreeTimer.SignalName.Timeout);
            // 隐藏后必须再走一帧，否则截到的还是上一帧的调试浮层。
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            string path = ReportPaths.ShotFile($"p22-{_tag}-{label}.png");
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok
                ? $"P22_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
                : $"P22_SHOT_FAILED {err}");
            GD.Print($"P22_PRIMS {label} prims={Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} " +
                $"dc={Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
        }

        private void HideDebugChrome()
        {
            Node root = GetTree().Root;
            if (root.FindChild("DebugOverlay", true, false) is CanvasLayer overlay)
                overlay.Visible = false;
            if (root.FindChild("NoticePanel", true, false) is Control notice)
                notice.Visible = false;
            if (root.FindChild("InteractionPrompt", true, false) is Control prompt)
                prompt.Visible = false;
            // 参考图的校门右侧没有白色门卫亭；取证机位隐藏其可见网格，碰撞/玩法仍保留。
            if (root.FindChild("GuardRoom", true, false) is Node3D guardRoom)
                guardRoom.Visible = false;
            if (root.FindChild("AnnouncementBoard", true, false) is Node3D board)
                board.Visible = false;
        }

        /// <summary>
        /// M5 参考构图的人群背影片。M7BA：优先用 AI v2 校服资产（与主角同一套模型），
        /// 避免「前景真模型 + 背景卡通模型」割裂；资产缺失时退回旧的 avatar_mvp.glb。
        /// 只摆位不带动画/碰撞，按序号锁一个不同的中步相位，给校门机位提供近中景人尺度。
        /// </summary>
        private void SpawnCrowdBacks()
        {
            const string v2Path = "res://assets/art/ai_avatar_v2_uni.glb";
            const string oldPath = "res://assets/art/avatar_mvp.glb";
            bool useV2 = ResourceLoader.Exists(v2Path);
            string path = useV2 ? v2Path : oldPath;
            if (!ResourceLoader.Exists(path))
                return;
            var packed = ResourceLoader.Load<PackedScene>(path);
            if (packed == null)
                return;

            var group = new Node3D { Name = "P22CrowdBacks" };
            AddChild(group);
            Vector3[] spots =
            {
                new(-3.5f, 0f, 4.0f), new(3.2f, 0f, 3.0f), new(-6.2f, 0f, 1.2f), new(6.6f, 0f, 1.8f),
                new(3.4f, 0f, -5.5f),
                new(-8f, 0f, -12f), new(0f, 0f, -15f), new(8f, 0f, -18f),
                new(-4f, 0f, -22f), new(5f, 0f, -26f), new(-9f, 0f, -30f),
            };
            float[] scales = { 1.00f, 0.97f, 1.04f, 0.99f, 1.02f, 0.98f, 1.03f, 0.95f, 1.06f, 0.99f, 0.96f };
            Color[] coats =
            {
                new(0.40f, 0.42f, 0.45f), new(0.11f, 0.13f, 0.19f), new(0.56f, 0.57f, 0.59f),
            };
            Color[] hairTones =
            {
                new(0.20f, 0.16f, 0.13f), new(0.10f, 0.085f, 0.075f), new(0.30f, 0.24f, 0.19f),
            };
            // v2 资产自带 COLOR_0 校服配色，NPC 只能整层乘色（乘在顶点色之上），
            // 所以变体控制在「同款校服不同明度/冷暖」而不是换色系。
            // M7BS：真正的配色变体改走顶点色——外套/领口按 NPC.UniformVariants 重写 COLOR_0，
            // 这里的 tint 退化成「亮度抖动」，不再参与色相，免得和配色变体互相打架。
            Color[] v2Tints =
            {
                new(1.00f, 1.00f, 1.00f), new(0.94f, 0.94f, 0.94f), new(1.03f, 1.03f, 1.03f),
                new(0.97f, 0.97f, 0.97f), new(0.90f, 0.90f, 0.90f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                if (packed.Instantiate() is not Node3D model)
                    continue;
                model.Name = "CrowdBack_" + i;
                model.Position = spots[i];
                model.RotationDegrees = new Vector3(0f, 180f, 0f);
                float phase = i * 1.7f + 0.4f;
                if (useV2)
                {
                    // 与主角同口径（PlayerAvatar.V2ModelScale）放大，人流身高才不会比主角矮一头。
                    model.Scale = Vector3.One * (scales[i] * 1.07f);
                    // M7BS：配色变体（只改外套/领口顶点色），与亮度 tint 正交。
                    DormitoryNotes.NPC.UniformVariants.Apply(model, i);
                    Color tint = v2Tints[i % v2Tints.Length];
                    foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false)
                                 .OfType<MeshInstance3D>())
                    {
                        mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                        mesh.Layers = 3;
                    }
                    // M7BS：材质那套（顶点色开光、壳面压镜面）抽进 UniformVariants，
                    // 取证探针与人群共用一条路径，免得两处口径漂移。
                    DormitoryNotes.NPC.UniformVariants.ApplyLook(model, tint);
                    // 同一个走路动作按序号 seek 到不同相位再暂停：人流不站桩，也不会各走各的漂移。
                    foreach (var ap in model.FindChildren("*", "AnimationPlayer", true, false)
                                 .OfType<AnimationPlayer>())
                    {
                        string[] list = ap.GetAnimationList();
                        if (list.Length == 0)
                            continue;
                        double len = ap.GetAnimation(list[0]).Length;
                        ap.Play(list[0]);
                        ap.Seek(phase % Mathf.Max(len, 0.1f), true);
                        ap.Pause();
                        break;
                    }
                }
                else
                {
                model.Scale = Vector3.One * scales[i];
                // M5：三名 NPC 变体（外套深灰/藏青/浅灰 × 发色深棕/近黑/栗色），
                // 避免整条校门人流是同一个模型；每个 clone 复制一份材质，互不串色。
                var own = new Dictionary<string, StandardMaterial3D>();
                int variant = i % 3;
                foreach (var mesh in model.FindChildren("*", "MeshInstance3D", true, false)
                             .OfType<MeshInstance3D>())
                {
                    mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    mesh.Layers = 3;
                    var srcMesh = mesh.Mesh;
                    if (srcMesh == null)
                        continue;
                    for (int s = 0; s < srcMesh.GetSurfaceCount(); s++)
                    {
                        if (mesh.GetActiveMaterial(s) is not StandardMaterial3D mat)
                            continue;
                        string key = mat.ResourceName;
                        if (!own.TryGetValue(key, out var copy))
                        {
                            copy = (StandardMaterial3D)mat.Duplicate();
                            switch (key)
                            {
                                case "MvpJacket":
                                    copy.AlbedoColor = coats[variant];
                                    break;
                                case "MvpNavy":
                                    copy.AlbedoColor = new Color(0.74f, 0.76f, 0.78f);
                                    break;
                                case "MvpHair":
                                case "MvpHairCards":
                                    copy.AlbedoColor = hairTones[variant];
                                    break;
                            }
                            own[key] = copy;
                        }
                        mesh.SetSurfaceOverrideMaterial(s, copy);
                    }
                }
                // 人流不能全像站桩：每个 clone 按序号锁一个不同的中步相位。
                float swing = Mathf.Sin(phase) * 0.30f;
                if (model.FindChild("LegL", true, false) is Node3D legL
                    && model.FindChild("LegR", true, false) is Node3D legR
                    && model.FindChild("ArmL", true, false) is Node3D armL
                    && model.FindChild("ArmR", true, false) is Node3D armR)
                {
                    legL.Rotation = new Vector3(swing, 0f, 0f);
                    legR.Rotation = new Vector3(-swing, 0f, 0f);
                    armL.Rotation = new Vector3(-swing * 0.8f, 0f, 0f);
                    armR.Rotation = new Vector3(swing * 0.8f, 0f, 0f);
                }
                }
                group.AddChild(model);
            }
        }
    }
}
