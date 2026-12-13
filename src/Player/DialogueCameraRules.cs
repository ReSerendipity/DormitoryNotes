using Godot;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// DLG-03：对话近景机位。相机落在玩家眼睛位置、略向侧面/前方偏移，
    /// 直接看向说话人头部；玩家模型在对话中隐藏，避免小房间里后脑/背包顶满画面。
    /// 这是演出等级 1 的稳健解，不依赖房间宽度；后续要双人过肩可在此扩展。
    /// </summary>
    public static class DialogueCameraRules
    {
        public const float PlayerHeadHeight = 1.45f;
        public const float SpeakerHeadHeight = 1.35f;
        public const float SideOffset = 0.22f;
        public const float ForwardOffset = 0.08f;
        public const float UpOffset = 0.02f;

        public static (Vector3 CameraPosition, Vector3 LookAt) Frame(
            Vector3 playerFeet, Vector3 speakerFeet, float sideSign = 1f)
        {
            Vector3 playerHead = playerFeet + Vector3.Up * PlayerHeadHeight;
            Vector3 speakerHead = speakerFeet + Vector3.Up * SpeakerHeadHeight;

            Vector3 forward = speakerHead - playerHead;
            if (forward.LengthSquared() < 0.0001f)
                forward = Vector3.Forward;
            forward = forward.Normalized();

            Vector3 side = forward.Cross(Vector3.Up);
            if (side.LengthSquared() < 0.0001f)
                side = Vector3.Right;
            side = side.Normalized() * Mathf.Sign(sideSign);

            Vector3 camera = playerHead
                             + side * SideOffset
                             + forward * ForwardOffset
                             + Vector3.Up * UpOffset;
            return (camera, speakerHead);
        }
    }
}
