using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 准心位置的交互提示。检测到可交互物体时显示 [E] 操作描述。
    /// Godot 迁移注记（P1e 第 12 批）：CanvasGroup.alpha → Control.Modulate:A；
    /// 布局直译：屏中下 60px、320×28、15pt 居中。
    /// </summary>
    public partial class InteractionPrompt : Control
    {
        private Label? _promptText;

        public override void _Ready()
        {
            Modulate = new Color(1, 1, 1, 0f); // CanvasGroup.alpha = 0
        }

        public void Bind(Label promptText)
        {
            _promptText = promptText;
        }

        public void UpdatePrompt(string text, bool visible)
        {
            if (_promptText != null)
                _promptText.Text = text;

            Modulate = new Color(1, 1, 1, visible ? 1f : 0f);
        }
    }
}
