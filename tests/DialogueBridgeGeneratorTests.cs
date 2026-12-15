using System;
using System.IO;
using System.Linq;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 对话桥生成器判据（设计档 §4-①，2026-11-19）：映射规则 R1~R5 逐条 + 生成产物快照对账。
    /// 输入为合成 DialogueData（桥冒烟专用非剧情内容，不触发 P8-7 审改流程）；
    /// 快照 = assets/dialogue/bridge_smoke.dialogue（入库产物，Q3 口径）。
    /// 数值结算口径（R3 校准）：TrustDelta 不进 .dialogue——结算留在模型侧，运行时接线按
    /// Legacy 同路径记账；mutation 不走 DM（include_classes 仅解析 GDScript 全局类 + C# 对象
    /// 方法派发时序不稳定，2026-11-19 实测，见 dm4-spike 报告）。
    /// 判据铁律：只增不减——既有对话判据（ContentDraftsTests 等）不动。
    /// </summary>
    public class DialogueBridgeGeneratorTests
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
                        LineId = "l2", Speaker = "周晚", Text = "第二句：带选项的提问？",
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
                        LineId = "l3", Speaker = "周晚", Text = "第三句：A 支收尾。",
                        NextLineId = "",
                    },
                },
            };
        }

        [Fact]
        public void Generate_LineCountMatchesSource()
        {
            var text = DialogueBridgeGenerator.Generate(BuildSmoke());

            // R1：每句一个标题块（标题数 = 源行数；判据对账防漏行）
            var titles = text.Split('\n').Count(l => l.StartsWith("~ "));
            Assert.Equal(3, titles);
            Assert.Equal(3, BuildSmoke().Lines.Count);
        }

        [Fact]
        public void Generate_RulesR1ToR5_OnSmokeFixture()
        {
            var text = DialogueBridgeGenerator.Generate(BuildSmoke());

            // R1：首句标题 = DialogueId，其余 = {id}_{LineId}
            Assert.Contains("~ dlg_bridge_smoke\n", text);
            Assert.Contains("~ dlg_bridge_smoke_l2\n", text);
            Assert.Contains("~ dlg_bridge_smoke_l3\n", text);

            // R2：Speaker 空占位 NPC；非空原样
            Assert.Contains("NPC: 第一句（桥冒烟占位文本，非剧情内容）。", text);
            Assert.Contains("周晚: 第二句：带选项的提问？", text);

            // R3：responses 直达目的地（TrustDelta 不进 .dialogue——结算在模型侧，见头注）
            Assert.Contains("- 选项 A（信任 +2） => dlg_bridge_smoke_l3", text);
            Assert.Contains("- 选项 B（结束） => END", text);
            Assert.DoesNotContain("$>", text);

            // R4：线性跳转与收束
            Assert.Contains("=> dlg_bridge_smoke_l2", text);
            Assert.Contains("=> dlg_bridge_smoke_l3", text);
            Assert.Contains("=> END", text);
        }

        [Fact]
        public void Generate_EscapeRules()
        {
            var dialogue = new DialogueData
            {
                DialogueId = "dlg_escape_case",
                Lines =
                {
                    new DialogueLineData
                    {
                        // 折叠后 "-" 在串中——DM 只解析行首 "-"，无置换必要，保持原字符
                        LineId = "only", Speaker = "旁白", Text = "第一行\n第二行\n- 看起来像选项",
                        NextLineId = "",
                    },
                    new DialogueLineData
                    {
                        // 文本自身行首 "-"：置换全角，避免生成行体被解析为选项
                        LineId = "leading", Speaker = "旁白", Text = "- 置换验证",
                        NextLineId = "",
                    },
                },
            };

            var text = DialogueBridgeGenerator.Generate(dialogue);

            // R5：换行折叠为空格；串中 "-" 保持原样
            Assert.Contains("第一行 第二行 - 看起来像选项", text);
            // R5：文本自身行首 "-" 置换全角
            Assert.Contains("旁白: － 置换验证", text);
        }

        [Fact]
        public void GeneratedArtifact_MatchesCommittedSnapshot()
        {
            // Q3 口径：生成产物入库，快照对账（再生成 == 在盘字节）
            var text = DialogueBridgeGenerator.Generate(BuildSmoke());
            var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "assets", "dialogue", "bridge_smoke.dialogue");
            Assert.True(File.Exists(path), $"桥冒烟快照缺失：{path}");
            Assert.Equal(text, File.ReadAllText(path).Replace("\r\n", "\n"));
        }
    }
}
