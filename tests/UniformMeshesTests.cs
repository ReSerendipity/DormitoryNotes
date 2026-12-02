using Xunit;
using DormitoryNotes.NPC;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// S08 校服款式分配（UniformMeshes.StyleFor）：确定性轮换，同名两算同款、
    /// 三套（夏/秋/体育）都要出现。分配是「构建期按名稳定哈希 % 3」，
    /// 换名才会换款；这里把当前六名命名学生的落位钉住，改哈希先动这组。
    /// </summary>
    public class UniformMeshesTests
    {
        [Fact]
        public void StyleFor_IsDeterministic()
        {
            foreach (string name in new[] { "NPC_Roommate_A", "NPC_ClassRep", "NPC_Subject" })
                Assert.Equal(UniformMeshes.StyleFor(name), UniformMeshes.StyleFor(name));
        }

        [Fact]
        public void StyleFor_CoversAllThreeSets()
        {
            var styles = new System.Collections.Generic.HashSet<UniformMeshes.UniformStyle>();
            for (int i = 0; i < 12; i++)
                styles.Add(UniformMeshes.StyleFor($"NPC_Roommate_{i}"));
            Assert.Equal(3, styles.Count);
        }

        [Fact]
        public void StyleFor_NamedStudentsUseThreeDistinctSets()
        {
            // 实测落位（2026-11-29，S08 取证）：A=体育 / B=夏 / C=秋。
            Assert.Equal(UniformMeshes.UniformStyle.Pe, UniformMeshes.StyleFor("NPC_Roommate_A"));
            Assert.Equal(UniformMeshes.UniformStyle.Summer, UniformMeshes.StyleFor("NPC_Roommate_B"));
            Assert.Equal(UniformMeshes.UniformStyle.Autumn, UniformMeshes.StyleFor("NPC_Roommate_C"));
        }
    }
}
