using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 可交互物体基类。挂载到需要交互的物体上。
    /// 放在 Core 程序集，使 Player 和 World 都能引用，避免跨模块依赖。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：MonoBehaviour→Node3D（交互物都在 3D 场景且
    /// 需要位置语义）；[SerializeField]→[Export]（string/bool 均可导出）；
    /// Debug.Log→GD.Print；Interact 的 GameObject interactor→Node interactor
    /// （Godot 单一根对象语义，调用方传玩家根节点）。
    /// </summary>
    public partial class InteractableObject : Node3D
    {
        [Export] private string _promptText = "交互";
        [Export] private bool _isEnabled = true;

        public string PromptText => _promptText;
        public bool IsEnabled => _isEnabled;

        public void SetEnabled(bool enabled)
        {
            _isEnabled = enabled;
        }

        /// <summary>
        /// 供场景搭建工具或子类设置提示文字，避免依赖 Inspector 手工填写。
        /// </summary>
        public void SetPromptText(string text)
        {
            _promptText = text;
        }

        public virtual void OnFocusEnter() { }

        public virtual void OnFocusExit() { }

        public virtual void Interact(Node interactor)
        {
            GD.Print($"[Interactable] {Name} 被交互");
        }
    }
}
