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
        private Control? _root;

        public override void _Ready()
        {
            // 淡入淡出必须作用在整条提示（胶囊底 + 文字）的宿主上；
            // 只淡自己会让 PromptBack 永远留在屏幕中间变成空胶囊。
            _root = GetParent() as Control;
            SetAlpha(0f);
        }

        public void Bind(Label promptText)
        {
            _promptText = promptText;
        }

        public void UpdatePrompt(string text, bool visible)
        {
            if (_promptText != null)
                _promptText.Text = text;

            SetAlpha(visible ? 1f : 0f);
        }

        private void SetAlpha(float alpha)
        {
            // 自身 alpha 供既有 P1a 断言读取；宿主 alpha 才是真正让胶囊底一起淡出的那一层。
            Modulate = new Color(1f, 1f, 1f, alpha);
            if (_root != null)
                _root.Modulate = new Color(1f, 1f, 1f, alpha);
        }
    }
}
