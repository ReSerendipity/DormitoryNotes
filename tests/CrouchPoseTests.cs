using Xunit;
using DormitoryNotes.Player;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 蹲姿数值回归（M7BZ）。这些角度不是随便填的：M7BP/M7BR 用 `--p22-crouch` 逐帧量过
    /// 膝角 78°、头高 1.103m、最低脚踝 0.108m，M7BR 又实测了收臂必须绕骨架 −X。
    /// 单测锁死这组取证值——以后调姿态，先让这里的红告诉你「取证图要重拍」。
    /// </summary>
    public class CrouchPoseTests
    {
        [Fact]
        public void LegAngles_MatchTheABProvenPose()
        {
            Assert.Equal(40f, CrouchPose.ThighDeg);
            Assert.Equal(80f, CrouchPose.KneeDeg);
        }

        [Fact]
        public void SpineAngles_KeepTheTorsoFromLocking()
        {
            Assert.Equal(10f, CrouchPose.SpineDeg);
            Assert.Equal(6f, CrouchPose.Spine1Deg);
        }

        [Fact]
        public void ArmAngles_AreTheCrouchWalkTuck()
        {
            Assert.Equal(10f, CrouchPose.UpperArmDeg);
            Assert.Equal(70f, CrouchPose.ElbowDeg);
        }

        [Fact]
        public void TransitionSpeeds_ArePositiveAndFinite()
        {
            // 6 是「约 0.17s 蹲到位」，14 是落踝补偿。只锁量级：太快会弹、太慢像卡住。
            Assert.InRange(CrouchPose.BlendSpeed, 4f, 8f);
            Assert.InRange(CrouchPose.LiftSpeed, 10f, 20f);
        }

        [Fact]
        public void KneeFold_ExceedsThighSwing()
        {
            // 结构判据：小腿回折必须大于大腿前摆，否则读成弓步而不是蹲。
            // 差值 40° 是这版蹲姿的「蹲深」来源；实测骨骼夹角 78°（= 回折 80° 减动画底帧的 2°），
            // 所以不在这里逐度复算，只锁关系与量级。
            Assert.True(CrouchPose.KneeDeg > CrouchPose.ThighDeg,
                "蹲姿必须小腿回折大于大腿前摆，否则是弓步不是蹲");
            Assert.InRange(CrouchPose.KneeDeg - CrouchPose.ThighDeg, 35f, 45f);
        }
    }
}
