using Godot;
using Xunit;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>DLG-03 对话机位纯几何回归。</summary>
    public class DialogueCameraRulesTests
    {
        [Fact]
        public void Frame_SpeakerAhead_CameraSitsBehindPlayerShoulder()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f));

            Assert.InRange(camera.X, -0.30f, -0.15f); // 眼睛位置略向侧面，避免正中死板
            Assert.InRange(camera.Y, 1.42f, 1.50f);
            Assert.InRange(camera.Z, 0.02f, 0.12f);
            Assert.Equal(1.35f, lookAt.Y, 3);
            Assert.Equal(2.0f, lookAt.Z, 3);
        }

        [Fact]
        public void Frame_OppositeSideSign_MirrorsCamera()
        {
            var (right, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), 1f);
            var (left, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), -1f);

            Assert.InRange(right.X, -0.30f, -0.15f);
            Assert.InRange(left.X, 0.15f, 0.30f);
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
        public void Frame_SpeakerBehind_StillFramesBothSides()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, -2f));

            Assert.InRange(camera.Z, -0.12f, -0.02f); // 说话人在背后时仍转向他
            Assert.Equal(-2.0f, lookAt.Z, 3);
        }
    }
}
