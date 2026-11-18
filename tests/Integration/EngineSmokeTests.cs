using GdUnit4;
using static GdUnit4.Assertions;
using DormitoryNotes.Core;
using System.Threading.Tasks;

namespace DormitoryNotesGodot.Integration.Tests
{
    /// <summary>
    /// 引擎集成冒烟（gdUnit4Net 接入验收，工程四件套 2/4）：
    /// ① LogicOnly——框架无引擎跑通 + 真实域函数断言（TimeRules.FormatTime，
    ///    与 xUnit 双轨同语义，不另立判据）；
    /// ② RequireGodotRuntime——适配器拉起 GODOT_BIN 指定的 Godot 进程做节点操作；
    /// ③ SceneRunner——装载 tests/Integration/SmokeScene.tscn（无脚本空场景，
    ///    避免触发 CampusSpike 自检链的 Quit 行为）并模拟帧处理。
    /// 判据铁律：本套件只证「框架 × 引擎」链路可用，不重复 xUnit 纯逻辑判据、
    /// 不新增域判据（判据只增不减的归属仍在 xUnit 双轨与 P1a）。
    /// 运行口径：GODOT_BIN 环境变量指向 Godot 可执行文件（本机绝对路径不入库）；
    /// 未设时 RequireGodotRuntime 用例被适配器跳过，LogicOnly 仍可跑（官方降级语义）。
    /// </summary>
    [TestSuite]
    public class EngineSmokeTests
    {
        [TestCase]
        public void LogicOnly_FrameworkWorks()
        {
            AssertThat(TimeRules.FormatTime(368)).IsEqual("06:08");
        }

        [TestCase]
        [RequireGodotRuntime]
        public void GodotRuntime_NodeOperations()
        {
            var node = new Godot.Node3D { Name = "SmokeNode" };
            AssertThat(node).IsNotNull();
            AssertThat(node.Name.ToString()).IsEqual("SmokeNode");
            // 未入树：直接 Free 立即释放（QueueFree 是延迟释放，测试结束仍存活会被
            // gdUnit4 判 orphan node 警告）
            node.Free();
        }

        [TestCase]
        [RequireGodotRuntime]
        public async Task SceneRunner_SmokeSceneProcesses()
        {
            // 本测试工程自带 SmokeScene（无脚本空场景，避免触发游戏自检链的 Quit 行为）
            ISceneRunner runner = ISceneRunner.Load("res://SmokeScene.tscn");
            await runner.SimulateFrames(5);
            AssertThat(runner.Scene()).IsNotNull();
        }
    }
}
