using System.Text;
using DormitoryNotes.Core.Data;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 对话桥生成器（对话桥设计档 §2-①，2026-11-19）：DialogueData（ContentDrafts 同源模型）
    /// → Dialogue Manager v4 .dialogue 文本。ContentDrafts 仍是唯一对话真源，生成器只读不写；
    /// 台词文本不在此处创作（P8-7 审改流程不变），生成产物为机械映射（逐规则判据见
    /// DialogueBridgeGeneratorTests + assets/dialogue/bridge_smoke.dialogue 快照对账）。
    ///
    /// 映射规则（v1，判据锚定）：
    /// R1 每个 DialogueLineData → 独立标题块；首句标题 = DialogueId，其余 = {DialogueId}_{LineId}
    ///    （DM 跳转只认 title，块化保证任意 NextLineId/Choice 图可达，规则简单性优先于紧凑性）；
    /// R2 行体 = "{Speaker|NPC}: {Text}"——Speaker 空按源语义「显示 NPC 名」由 NPC 占位符承载，
    ///    显示名运行时注入候 3e 对接；
    /// R3 有 Choices → responses 列表，**TrustDelta 不进 .dialogue**（2026-11-19 实测校准：
    /// DM v4.2 include_classes 仅解析 GDScript 全局类清单，C# 静态类不可达；C# 对象方法
    /// mutation 经 ResolveThingMethod 单帧等待，派发时序不稳定——数值结算留在模型侧，
    /// 运行时接线按 Legacy 同路径在选项选中时记账，单一真源=DialogueData.Choices）；
    /// 目的地 Choice.NextLineId 空则 END；
    /// R4 无 Choices → NextLineId 空则 "=&gt; END"，非空则 "=&gt; {DialogueId}_{NextLineId}"；
    /// R5 文本换行折叠为空格；行首 "-" 置换全角"－"避免被解析为选项（Text 与 Choice.Label 同规则）。
    /// </summary>
    public static class DialogueBridgeGenerator
    {
        /// <summary>行标题（R1）。</summary>
        public static string TitleOf(DialogueData dialogue, DialogueLineData line) =>
            ReferenceEquals(line, dialogue.Lines.Count > 0 ? dialogue.Lines[0] : null)
                ? dialogue.DialogueId
                : $"{dialogue.DialogueId}_{line.LineId}";

        public static string Generate(DialogueData dialogue)
        {
            var builder = new StringBuilder();
            for (var index = 0; index < dialogue.Lines.Count; index++)
            {
                var line = dialogue.Lines[index];
                if (index > 0)
                    builder.Append('\n');

                // 显式 '\n'：产物跨平台确定性（AppendLine 是 Environment.NewLine，Windows 下 \r\n）
                builder.Append('~').Append(' ').Append(TitleOf(dialogue, line)).Append('\n');
                builder.Append(BodyOf(dialogue, line)).Append('\n');
                AppendContinuation(dialogue, line, builder);
            }

            return builder.ToString();
        }

        private static string BodyOf(DialogueData dialogue, DialogueLineData line)
        {
            var speaker = line.Speaker.Length > 0 ? Escape(line.Speaker) : "NPC";
            return $"{speaker}: {Escape(line.Text)}";
        }

        private static void AppendContinuation(DialogueData dialogue, DialogueLineData line, StringBuilder builder)
        {
            if (line.Choices.Count > 0)
            {
                foreach (var choice in line.Choices)
                {
                    var destination = choice.NextLineId.Length > 0
                        ? $"{dialogue.DialogueId}_{choice.NextLineId}"
                        : "END";

                    builder.Append("- ").Append(Escape(choice.Label))
                        .Append(" => ").Append(destination).Append('\n');
                }

                return;
            }

            var next = line.NextLineId.Length > 0
                ? $"{dialogue.DialogueId}_{line.NextLineId}"
                : "END";
            builder.Append("=> ").Append(next).Append('\n');
        }

        /// <summary>R5：换行折叠 + 行首连字符置换（防被解析为选项/跳转）。</summary>
        private static string Escape(string text)
        {
            var flattened = text.Replace("\r", " ").Replace("\n", " ");
            return flattened.StartsWith("-") ? "－" + flattened[1..] : flattened;
        }
    }
}
