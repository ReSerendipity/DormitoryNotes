using Godot;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// DLG-03：对话双人越肩机位。相机落在说话人前 2.25m、向一侧让 0.95m 的
    /// 肩膀后方，视线压在说话人眼睛上；FOV 50°。玩家模型保留在画面里做前景，
    /// 形成「玩家背肩 + NPC 正脸」的双人构图。房间太窄时相机只退到玩家身后
    /// 0.35m，避免穿墙（Dlg03Shot 的 203 场景即此边界）。
    /// </summary>
    public static class DialogueCameraRules
    {
        public const float PlayerEyeHeight = 1.52f;
        public const float SpeakerEyeHeight = 1.42f;
        public const float CameraDistance = 2.25f;
        public const float ShoulderOffset = 0.95f;
        public const float MinDistanceFromSpeaker = 1.10f;
        public const float BehindPlayer = 0.35f;
        public const float Fov = 50f;

        public static (Vector3 CameraPosition, Vector3 LookAt) Frame(
            Vector3 playerFeet, Vector3 speakerFeet, float sideSign = 1f)
        {
            Vector3 playerEye = playerFeet + Vector3.Up * PlayerEyeHeight;
            Vector3 speakerEye = speakerFeet + Vector3.Up * SpeakerEyeHeight;

            Vector3 back = playerEye - speakerEye;
            back.Y = 0f;
            if (back.LengthSquared() < 0.0001f)
                back = Vector3.Back;
            back = back.Normalized();

            Vector3 side = back.Cross(Vector3.Up);
            if (side.LengthSquared() < 0.0001f)
                side = Vector3.Right;
            side = side.Normalized() * Mathf.Sign(sideSign);

            // 说话人→玩家水平距离 + 0.35m（玩家身后）夹在 1.10–2.25m：
            // 正常房间得到 2.35m 越肩，203 这种窄房间退到玩家背后就停，不再穿墙。
            float speakerToPlayer = new Vector2(
                playerEye.X - speakerEye.X, playerEye.Z - speakerEye.Z).Length();
            float distance = Mathf.Clamp(
                speakerToPlayer + BehindPlayer, MinDistanceFromSpeaker, CameraDistance);

            Vector3 camera = speakerEye + back * distance + side * ShoulderOffset;
            camera.Y = speakerEye.Y + 0.02f;
            return (camera, speakerEye);
        }
    }
}
