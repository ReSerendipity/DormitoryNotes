using Godot;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// DLG-03：对话双人越肩机位，参数是「相对玩家」而不是「相对说话人」。
    ///
    /// 早期版本按「说话人前 2.25m」定机位，玩家离得近时相机反而落到玩家身后，
    /// 主角整个人挡在镜头里甚至跑到相机背后（2026-12-13 校门实拍暴露）。
    /// 现在固定：相机退到玩家身后 1.05m、向肩侧让 0.72m，眼高 1.52m，
    /// 视线压说话人眼高 1.42m。玩家永远在镜头前当背肩前景，NPC 永远在视线上。
    /// </summary>
    public static class DialogueCameraRules
    {
        public const float PlayerEyeHeight = 1.52f;
        public const float SpeakerEyeHeight = 1.42f;
        public const float BackOffset = 1.05f;
        public const float ShoulderOffset = 0.72f;
        public const float Fov = 50f;

        public static (Vector3 CameraPosition, Vector3 LookAt) Frame(
            Vector3 playerFeet, Vector3 speakerFeet, float sideSign = 1f)
        {
            Vector3 playerEye = playerFeet + Vector3.Up * PlayerEyeHeight;
            Vector3 speakerEye = speakerFeet + Vector3.Up * SpeakerEyeHeight;

            Vector3 forward = speakerEye - playerEye;
            forward.Y = 0f;
            if (forward.LengthSquared() < 0.0001f)
                forward = Vector3.Forward;
            forward = forward.Normalized();

            Vector3 side = forward.Cross(Vector3.Up);
            if (side.LengthSquared() < 0.0001f)
                side = Vector3.Right;
            side = side.Normalized() * Mathf.Sign(sideSign);

            Vector3 camera = playerEye
                             - forward * BackOffset
                             + side * ShoulderOffset
                             + Vector3.Up * 0.02f;
            return (camera, speakerEye);
        }
    }
}
