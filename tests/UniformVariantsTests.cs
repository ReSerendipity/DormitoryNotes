using Godot;
using Xunit;
using DormitoryNotes.NPC;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 校服配色重写规则（M7BZ）。M7BS 的贴图路早被判废，颜色只走 COLOR_0：
    /// 近白主体向目标色插值、藏青拼色块（#4f575f 一族）相对原色乘算，
    /// 皮肤/裤子/鞋底一律排除。这些判据写在 UniformVariants 的注释里，
    /// 单测把它们钉住——以后改包围盒或阈值，先看这组红。
    /// </summary>
    public class UniformVariantsTests
    {
        // 探针实测的三个代表色（tools/probe_v2_parts.gd）
        private static readonly Color WhiteBody = new(0.92f, 0.92f, 0.93f);   // 外套主体（贴图近白）
        private static readonly Color NavyPatch = new(0.31f, 0.34f, 0.37f);   // 外套拼色 #4f575f
        private static readonly Color Skin = new(0.75f, 0.50f, 0.45f);        // 手
        private static readonly Color ShoeWhite = new(0.96f, 0.96f, 0.96f);   // 鞋底（y 0–0.10）

        [Fact]
        public void Palette_OffersFiveNamedVariants()
        {
            Assert.Equal(5, UniformVariants.Count);
            Assert.Equal(UniformVariants.Count, UniformVariants.Names.Length);
            Assert.Equal("原色", UniformVariants.Names[0]);
        }

        [Fact]
        public void VariantZero_LeavesEveryColourUntouched()
        {
            Assert.Equal(WhiteBody, UniformVariants.RetintColor(WhiteBody, 0.9f, 0, out bool changed));
            Assert.False(changed);
        }

        [Fact]
        public void WhiteBody_IsPulledTowardTheVariantColour()
        {
            Color result = UniformVariants.RetintColor(WhiteBody, 0.9f, 1, out bool changed);

            Assert.True(changed);
            // 藏青：目标 (0.40,0.48,0.64)、插值 0.72 → 红掉得最多、蓝掉得最少
            Assert.True(result.R < result.G && result.G < result.B);
            Assert.InRange(result.R, 0.50f, 0.56f);
            Assert.InRange(result.B, 0.70f, 0.75f);
        }

        [Fact]
        public void NavyPatch_IsMultipliedNotReplaced()
        {
            Vector3 dark = UniformVariants.DarkTintOf(1);
            Color result = UniformVariants.RetintColor(NavyPatch, 1.0f, 1, out bool changed);

            Assert.True(changed);
            Assert.Equal(NavyPatch.R * dark.X, result.R, 4);
            Assert.Equal(NavyPatch.G * dark.Y, result.G, 4);
            Assert.Equal(NavyPatch.B * dark.Z, result.B, 4);
        }

        [Fact]
        public void Skin_IsNeverTinted()
        {
            foreach (int variant in new[] { 0, 1, 2, 3, 4 })
            {
                Assert.Equal(Skin, UniformVariants.RetintColor(Skin, 0.9f, variant, out bool changed));
                Assert.False(changed);
            }
        }

        [Fact]
        public void ShoeSoles_StayWhite_BecauseTheySitBelowTheBodyCutoff()
        {
            // 鞋底是白色但 y<0.15：必须走「近白也不动」的分支，否则会出现蓝鞋。
            Assert.Equal(ShoeWhite, UniformVariants.RetintColor(ShoeWhite, 0.05f, 1, out bool changed));
            Assert.False(changed);
        }

        [Fact]
        public void VariantIndex_WrapsAroundAndHandlesNegatives()
        {
            Color wrapped = UniformVariants.RetintColor(WhiteBody, 0.9f, 6, out bool changed6);
            Color first = UniformVariants.RetintColor(WhiteBody, 0.9f, 1, out _);
            Color negative = UniformVariants.RetintColor(WhiteBody, 0.9f, -4, out bool changedNeg);

            Assert.True(changed6);
            Assert.True(changedNeg);
            Assert.Equal(first, wrapped);
            Assert.Equal(first, negative);
        }

        [Fact]
        public void DarkTint_IsPairwiseDistinct_SoVariantsReadApart()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 1; i < UniformVariants.Count; i++)
            {
                Vector3 tint = UniformVariants.DarkTintOf(i);
                Assert.True(seen.Add($"{tint.X:F2}/{tint.Y:F2}/{tint.Z:F2}"),
                    $"变体 {i} 的乘算色偏与前面重复，人群里会串色");
            }
        }
    }
}
