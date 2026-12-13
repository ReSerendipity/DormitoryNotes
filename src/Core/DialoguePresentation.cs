using System;
using System.Collections.Generic;
using DormitoryNotes.Core.Data;

namespace DormitoryNotes.Core
{
    /// <summary>拆完 beat 的一句：说话人（空=旁白）、动作旁白、可听见的台词。</summary>
    public readonly record struct DialogueBeat(string Speaker, string Narration, string Text);

    /// <summary>
    /// DLG-04 对话呈现纯逻辑（2026-12-13）：
    /// - 把「他揉了揉眼睛：「行，那我等着。」」这类混写句拆成旁白 beat + 台词；
    /// - 纯第三人称动作句（「他把餐盘接过去……」）整句转旁白（speaker 置空）；
    /// - 自动推进时长按字数估算；
    /// - 历史条数上限 50。
    /// 入口唯一：<c>ContentDrafts.Line</c> 构造时调用 <see cref="Normalize"/>，
    /// 因而所有对话资产（含运行时补丁行）都走同一口径，xUnit 可直测。
    /// </summary>
    public static class DialoguePresentation
    {
        public const string NarratorLabel = "旁白";

        /// <summary>DLG-04 验收：历史最多 50 条（超出丢最旧）。</summary>
        public const int HistoryCapacity = 50;

        /// <summary>自动推进：底 1.3s + 每字 0.055s，夹在 1.6–5.0s。</summary>
        public static float AutoDelaySeconds(string text)
        {
            int length = string.IsNullOrEmpty(text) ? 0 : text.Length;
            float seconds = 1.3f + length * 0.055f;
            return Math.Clamp(seconds, 1.6f, 5.0f);
        }

        /// <summary>
        /// 拆句。只处理 speaker 非空的混写；旁白句原样返回。
        /// 处理三类：
        /// 1) 开头括号动作：「（他正数着饭票）……你中午去食堂？」→ 旁白 + 台词；
        /// 2) 动作 beat + 引号台词：「他把榜纸往你手里一按：「拿去。」」→ 旁白 + 台词；
        /// 3) 整句第三人称动作：「他把餐盘接过去，先喝了口粥。」→ speaker 置空。
        /// 引号后的补充（如跑腿提示）保留在台词正文里，不吞。
        /// </summary>
        public static DialogueBeat Normalize(string speaker, string text)
        {
            if (string.IsNullOrEmpty(text))
                return new DialogueBeat(speaker, "", text);

            string trimmed = text.Trim();

            if (string.IsNullOrEmpty(speaker))
                return new DialogueBeat(speaker, "", trimmed);

            // 1) 开头括号动作
            if (trimmed[0] is '（' or '(')
            {
                char close = trimmed[0] == '（' ? '）' : ')';
                int closeIndex = trimmed.IndexOf(close, 1);
                if (closeIndex > 1)
                {
                    string beat = trimmed[1..closeIndex].Trim();
                    string rest = trimmed[(closeIndex + 1)..].TrimStart('…', '。', '.', ' ');
                    if (rest.Length == 0)
                        return new DialogueBeat("", "", trimmed);
                    return new DialogueBeat(speaker, EnsureSentence(beat), rest);
                }
            }

            // 2) 第三人称动作 + 冒号引号台词（取第一处「：」+「，前面可能有轻声引号）
            int openQuote = trimmed.IndexOf("：「", StringComparison.Ordinal);
            if (openQuote > 0 && IsThirdPersonBeat(trimmed))
            {
                string beat = trimmed[..openQuote].Trim();
                int quote = openQuote + 1;
                int quoteEnd = trimmed.LastIndexOf('」');
                string speech = quoteEnd > quote
                    ? trimmed[(quote + 1)..quoteEnd].Trim()
                    : trimmed[(quote + 1)..].Trim();
                string tail = quoteEnd > quote ? trimmed[(quoteEnd + 1)..].Trim() : "";

                string body = speech;
                if (tail.Length > 0)
                    body = body.Length > 0 ? body + "\n" + tail : tail;

                if (body.Length > 0)
                    return new DialogueBeat(speaker, EnsureSentence(beat), body);
            }

            // 3) 整句第三人称动作：没有可听见的话，按旁白
            if (IsThirdPersonBeat(trimmed))
                return new DialogueBeat("", "", trimmed);

            return new DialogueBeat(speaker, "", trimmed);
        }

        /// <summary>
        /// 是否仍是「第三人称动作塞在说话人嘴里」的混写句（P1A 清零判据）。
        /// 只看句首：台词里提到「他」不算，例如周远说「他比我还睡不成」。
        /// </summary>
        public static bool IsPovLeak(string speaker, string text)
        {
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(text))
                return false;

            string trimmed = text.TrimStart();

            if (trimmed.StartsWith("（", StringComparison.Ordinal)
                || trimmed.StartsWith("(", StringComparison.Ordinal))
                return true;

            if (!trimmed.StartsWith("他", StringComparison.Ordinal)
                && !trimmed.StartsWith("她", StringComparison.Ordinal))
                return false;

            // 动作 beat + 引号台词：一定是混写。
            if (trimmed.Contains("：「", StringComparison.Ordinal))
                return true;

            // 纯第三人称动作句通常没有第一/第二人称；台词里提到「他」往往同时有「我/你」。
            return !trimmed.Contains('我') && !trimmed.Contains('你') && !trimmed.Contains('咱');
        }

        /// <summary>逐条统计混写句（内容测试/自检共用）。</summary>
        public static int CountPovLeaks(IEnumerable<DialogueLineData>? lines)
        {
            if (lines == null)
                return 0;

            int count = 0;
            foreach (DialogueLineData line in lines)
            {
                if (line != null && IsPovLeak(line.Speaker, line.Text))
                    count++;
            }
            return count;
        }

        private static bool IsThirdPersonBeat(string text)
        {
            return text.StartsWith("他", StringComparison.Ordinal)
                   || text.StartsWith("她", StringComparison.Ordinal);
        }

        private static string EnsureSentence(string beat)
        {
            if (beat.Length == 0)
                return beat;

            char last = beat[^1];
            return last is '。' or '！' or '？' or '…' or '」' ? beat : beat + "。";
        }
    }
}
