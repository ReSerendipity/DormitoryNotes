using Godot;
using Xunit;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>DLG-03 对话双人越肩机位纯几何回归。</summary>
    public class DialogueCameraRulesTests
    {
        [Fact]
        public void Frame_SpeakerAhead_CameraSitsOnPlayerShoulderAt225m()
        {
            var (camera, lookAt) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f));

            Assert.InRange(camera.X, 0.90f, 1.00f);  // 越肩让位
            Assert.InRange(camera.Y, 1.42f, 1.46f);
            Assert.InRange(camera.Z, -0.30f, -0.20f); // 说话人前 2.25m，落在玩家身后 0.35m
            Assert.Equal(1.42f, lookAt.Y, 3);
            Assert.Equal(2.0f, lookAt.Z, 3);
            Assert.Equal(50f, DialogueCameraRules.Fov, 3);
        }

        [Fact]
        public void Frame_NarrowRoom_ClampsTo155mAndDoesNotBuryCameraInWall()
        {
            var (camera, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 1.2f));

            Assert.InRange(camera.Z, -0.40f, -0.30f); // 1.2 - 1.55
            Assert.True(camera.DistanceTo(new Vector3(0f, 1.42f, 1.2f)) <= 1.85f);
        }

        [Fact]
        public void Frame_OppositeSideSign_MirrorsCamera()
        {
            var (right, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), 1f);
            var (left, _) = DialogueCameraRules.Frame(
                Vector3.Zero, new Vector3(0f, 0f, 2f), -1f);

            Assert.InRange(right.X, 0.90f, 1.00f);
            Assert.InRange(left.X, -1.00f, -0.90f);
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

            Assert.InRange(camera.Z, 0.25f, 0.45f);
            Assert.Equal(-2.0f, lookAt.Z, 3);
        }
    }
}
