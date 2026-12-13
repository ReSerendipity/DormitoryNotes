using Godot;
using Xunit;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>DLG-03 对话双人越肩机位纯几何回归（机位相对玩家）。</summary>
    public class DialogueCameraRulesTests
    {
        [Fact]
        public void Frame_SpeakerAhead_CameraSitsBehindPlayerShoulder()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f));

            Assert.InRange(camera.X, -0.78f, -0.66f);  // 肩侧让位 0.62m
            Assert.InRange(camera.Y, 1.52f, 1.56f);
            Assert.InRange(camera.Z, -1.10f, -1.00f); // 玩家身后 0.55m
            Assert.Equal(1.42f, lookAt.Y, 3);
            Assert.Equal(2.0f, lookAt.Z, 3);
            Assert.Equal(50f, DialogueCameraRules.Fov, 3);
        }

        [Fact]
        public void Frame_CameraStaysBehindPlayerAtAnySpeakerDistance()
        {
            // 说话人贴脸（0.8m）或站远（8m），相机都应固定在玩家身后 0.55m，
            // 不能因为说话人近就把相机挤到玩家身上（旧「说话人前 2.25m」的坑）。
            foreach (float distance in new[] { 0.8f, 2.5f, 8f })
            {
                var (camera, _) = DialogueCameraRules.Frame(
                    Vector3.Zero, new Vector3(0f, 0f, distance));
                Assert.Equal(-1.05f, camera.Z, 2);
                Assert.Equal(-0.72f, camera.X, 2);
            }
        }

        [Fact]
        public void Frame_OppositeSideSign_MirrorsCamera()
        {
            var (right, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), 1f);
            var (left, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), -1f);

            Assert.InRange(right.X, -0.78f, -0.66f);
            Assert.InRange(left.X, 0.66f, 0.78f);
        }

        [Fact]
        public void Frame_SamePosition_DoesNotProduceNaN()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(Vector3.Zero, Vector3.Zero);

            Assert.False(float.IsNaN(camera.X) || float.IsNaN(camera.Y) || float.IsNaN(camera.Z));
            Assert.False(float.IsNaN(lookAt.X) || float.IsNaN(lookAt.Y) || float.IsNaN(lookAt.Z));
            Assert.True(camera.DistanceSquaredTo(lookAt) > 0.01f);
        }

        [Fact]
        public void Frame_SpeakerBehind_StillTurnsCameraAround()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, -2f));

            Assert.InRange(camera.Z, 1.00f, 1.10f);
            Assert.Equal(-2.0f, lookAt.Z, 3);
        }
    }
}
