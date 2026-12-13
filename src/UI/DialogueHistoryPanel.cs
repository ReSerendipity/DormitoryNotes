using System.Collections.Generic;
using System.Text;
using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// DLG-04 对话历史（最多 50 条）：对话条右上「历史」或 H 打开；
    /// 只读滚动，不打断当前对话（打开时 DialogueSystem.AutoPaused 停自动推进）。
    /// </summary>
    public partial class DialogueHistoryPanel : Control
    {
        private Control? _root;
        private RichTextLabel? _text;
        private Label? _count;

        public bool IsOpen { get; private set; }

        public static DialogueHistoryPanel? Instance { get; private set; }

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
            if (_root != null)
                _root.Visible = false;
        }

        public override void _ExitTree()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Bind(Control root, RichTextLabel text, Label count, Button close)
        {
            _root = root;
            _text = text;
            _count = count;
            if (close != null)
                close.Pressed += Close;
        }

        public void Open(IReadOnlyList<DialogueHistoryEntry> entries)
        {
            if (_root == null)
                return;

            IsOpen = true;
            _root.Visible = true;
            Fill(entries);

            if (DisplayServer.GetName() != "headless")
                Input.MouseMode = Input.MouseModeEnum.Visible;
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            if (_root != null)
                _root.Visible = false;
        }

        public override void _Input(InputEvent e)
        {
            if (!IsOpen || e is not InputEventKey key || !key.Pressed || key.Echo)
                return;

            if (key.PhysicalKeycode is Key.Escape or Key.H)
            {
                Close();
                GetViewport().SetInputAsHandled();
            }
        }

        private void Fill(IReadOnlyList<DialogueHistoryEntry> entries)
        {
            if (_count != null)
                _count.Text = $"最近 {entries.Count} / {DialoguePresentation.HistoryCapacity} 条";

            if (_text == null)
                return;

            var sb = new StringBuilder();
            foreach (DialogueHistoryEntry entry in entries)
            {
                string who = string.IsNullOrEmpty(entry.Speaker)
                    ? DialoguePresentation.NarratorLabel
                    : entry.Speaker;
                string color = string.IsNullOrEmpty(entry.Speaker) ? "#9AA0A8" : "#D98A8A";
                sb.Append("[color=").Append(color).Append(']').Append(EscapeBb(who))
                    .Append("[/color]  ").Append(EscapeBb(entry.Text)).Append("\n\n");
            }

            _text.Text = sb.Length > 0 ? sb.ToString() : "[color=#9AA0A8]还没有对话记录。[/color]";
            _text.ScrollFollowing = true;
            _text.ScrollToLine(_text.GetLineCount());
        }

        private static string EscapeBb(string text) => text.Replace("[", "[lb]");
    }
}
