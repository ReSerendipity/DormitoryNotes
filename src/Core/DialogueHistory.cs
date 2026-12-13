using System.Collections.Generic;

namespace DormitoryNotes.Core
{
    /// <summary>一条对话历史：说话人（空=旁白）与正文。</summary>
    public readonly record struct DialogueHistoryEntry(string Speaker, string Text);

    /// <summary>
    /// DLG-04 对话历史环形缓冲（进程内，上限 50 条）。只存已展示过的句子；
    /// 跨对话保留，方便玩家回看刚才说过什么。清空只在新周目/显式调用时发生。
    /// </summary>
    public static class DialogueHistory
    {
        private static readonly List<DialogueHistoryEntry> Entries = new();

        public static int Count => Entries.Count;

        public static IReadOnlyList<DialogueHistoryEntry> Snapshot() => Entries;

        public static void Add(string speaker, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            Entries.Add(new DialogueHistoryEntry(
                string.IsNullOrEmpty(speaker) ? "" : speaker.Trim(),
                text.Trim()));

            while (Entries.Count > DialoguePresentation.HistoryCapacity)
                Entries.RemoveAt(0);
        }

        public static void Clear() => Entries.Clear();
    }
}
