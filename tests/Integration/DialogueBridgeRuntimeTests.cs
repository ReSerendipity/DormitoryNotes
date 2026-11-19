using GdUnit4;
using static GdUnit4.Assertions;
using DialogueManagerRuntime;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using System.Threading.Tasks;

namespace DormitoryNotesGodot.Integration.Tests
{
    /// <summary>
    /// 对话桥运行时判据（设计档 §4-②③ + DM4 spike ⑤，2026-11-19）：
    /// 生成器产物经 DM C# 运行时端到端——CreateResourceFromText 解析、GetNextDialogueLine
    /// 逐句推进、responses 分支与收束。
    /// 输入与 xUnit 快照同一合成 fixture（桥冒烟专用非剧情内容，不触发 P8-7 审改流程）。
    /// 数值结算不在本轨（R3 校准：TrustDelta 不进 .dialogue，结算按 Legacy 同路径在模型侧
    /// 记账；DM mutation 通道实测不可靠，见 dm4-spike 报告）。
    /// 判据铁律：只证「桥 × DM 运行时」结构链路，不新增域判据。
    /// </summary>
    [TestSuite]
    public class DialogueBridgeRuntimeTests
    {
        private static DialogueData BuildSmoke()
        {
            return new DialogueData
            {
                DialogueId = "dlg_bridge_smoke",
                Lines =
                {
                    new DialogueLineData
                    {
                        LineId = "l1", Speaker = "", Text = "第一句（桥冒烟占位文本，非剧情内容）。",
                        NextLineId = "l2",
                    },
                    new DialogueLineData
                    {
                        LineId = "l2", Speaker = "周远", Text = "第二句：带选项的提问？",
                        Choices =
                        {
                            new DialogueChoiceData
                            {
                                Label = "选项 A（信任 +2）", NextLineId = "l3", TrustDelta = 2,
                            },
                            new DialogueChoiceData
                            {
                                Label = "选项 B（结束）", NextLineId = "", TrustDelta = 0,
                            },
                        },
                    },
                    new DialogueLineData
                    {
                        LineId = "l3", Speaker = "周远", Text = "第三句：A 支收尾。",
                        NextLineId = "",
                    },
                },
            };
        }

        [TestCase]
        [RequireGodotRuntime]
        public async Task Bridge_WalksGeneratedDialogue()
        {
            var dialogue = BuildSmoke();
            var text = DialogueBridgeGenerator.Generate(dialogue);

            // §4-②：DM 运行时解析生成产物（spike ⑤——C# API 端到端）
            var resource = DialogueManager.CreateResourceFromText(text);
            AssertThat(resource).IsNotNull();

            // R1/R2：入口标题 = DialogueId；首句占位 NPC
            var l1 = await DialogueManager.GetNextDialogueLine(resource, dialogue.DialogueId);
            AssertThat(l1).IsNotNull();
            AssertThat(l1!.Text).IsEqual("第一句（桥冒烟占位文本，非剧情内容）。");

            // R4：线性跳转
            var l2 = await DialogueManager.GetNextDialogueLine(resource, l1.NextId);
            AssertThat(l2).IsNotNull();
            AssertThat(l2!.Responses.Count).IsEqual(2);
            AssertThat(l2.Responses[0].Text).IsEqual("选项 A（信任 +2）");
            AssertThat(l2.Responses[1].Text).IsEqual("选项 B（结束）");

            // R3：选 A → 直达目的地块
            var l3 = await DialogueManager.GetNextDialogueLine(resource, l2.Responses[0].NextId);
            AssertThat(l3).IsNotNull();
            AssertThat(l3!.Text).IsEqual("第三句：A 支收尾。");

            // R3：末句 next 空 → 下一句为 null（对话收束）
            var end = await DialogueManager.GetNextDialogueLine(resource, l3.NextId);
            AssertThat(end).IsNull();
        }
    }
}
