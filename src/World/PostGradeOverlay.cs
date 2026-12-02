using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// WO-03：全屏后期层。挂在 CanvasLayer 0（HUD 是 1），只处理 3D 画面；
    /// 只在 PC 高档启用，移动端/中低档不挂，避免额外全屏采样。
    /// </summary>
    public partial class PostGradeOverlay : CanvasLayer
    {
        private const string ShaderPath = "res://src/Shaders/PostGrade.gdshader";

        public override void _Ready()
        {
            Layer = 0;
            Shader? shader = GD.Load<Shader>(ShaderPath);
            if (shader == null)
            {
                GD.PushWarning($"[WO-03] post grade shader not found: {ShaderPath}");
                QueueFree();
                return;
            }

            var rect = new ColorRect
            {
                Name = "PostGradeRect",
                Color = Colors.White,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            rect.Material = new ShaderMaterial { Shader = shader };
            AddChild(rect);
            rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
    }
}
