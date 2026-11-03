using System.Collections.Generic;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 情报目录与口耳相传选条（D2 / F-0013-D2 最小情报载体）。
    /// 直迁自 Unity 仓 EditMode Core\InfoCatalogTests.cs（逐用例语义等价）+ 选条算术
    /// （Unity 内联在 InfoSystem.LearnNextUnlearned，Godot 侧外提到 InfoRules 以便引擎外穷举）。
    /// </summary>
    public class InfoCatalogTests
    {
        [Fact]
        public void Entries_UniqueIds_AllKindsCovered()
        {
            var ids = new HashSet<string>();
            var kinds = new HashSet<InfoKind>();

            Assert.True(InfoCatalog.All.Length >= 20,
                "M4·T5 基线 20 条（8→20；口耳相传的储备量，审计 FloorInfoDefs 同数）");
            foreach (InfoDef def in InfoCatalog.All)
            {
                Assert.True(ids.Add(def.Id));
                Assert.False(string.IsNullOrEmpty(def.Text));
                kinds.Add(def.Kind);
            }

            Assert.Contains(InfoKind.SchoolHistory, kinds);
            Assert.Contains(InfoKind.Rumor, kinds);
            Assert.Contains(InfoKind.Gossip, kinds);
        }

        [Fact]
        public void Find_RoundTripsById()
        {
            foreach (InfoDef def in InfoCatalog.All)
                Assert.Same(def, InfoCatalog.Find(def.Id));
            Assert.Null(InfoCatalog.Find("info_none_exist"));
        }

        [Fact]
        public void M5T5_Batch_KindDistributionPinned()
        {
            // T5 扩批口径：校史 ≥5 / 传闻 ≥7 / 八卦 ≥8（合计 ≥20）。
            // 分布精确钉防"12 条全塞一类"——三类是 GDD §7.2 日常化方向的三条腿。
            int hist = 0, rumor = 0, gossip = 0;
            foreach (InfoDef def in InfoCatalog.All)
            {
                if (def.Kind == InfoKind.SchoolHistory) hist++;
                else if (def.Kind == InfoKind.Rumor) rumor++;
                else gossip++;
            }
            Assert.True(hist >= 5);
            Assert.True(rumor >= 7);
            Assert.True(gossip >= 8);
        }

        [Fact]
        public void PickNextIndex_FormulaMatchesUnity()
        {
            // Unity 原式：(day * 7 + remaining * 13) % remaining
            Assert.Equal(7, InfoRules.PickNextIndex(1, 20));
            Assert.Equal(14, InfoRules.PickNextIndex(2, 19));
            Assert.Equal(16, InfoRules.PickNextIndex(8, 20));
            Assert.Equal(0, InfoRules.PickNextIndex(1, 1));
        }

        [Fact]
        public void PickNextIndex_AlwaysInRange_AndDeterministic()
        {
            for (int day = 1; day <= 40; day++)
            {
                for (int remaining = 1; remaining <= InfoCatalog.All.Length; remaining++)
                {
                    int first = InfoRules.PickNextIndex(day, remaining);
                    int again = InfoRules.PickNextIndex(day, remaining);
                    Assert.Equal(first, again);        // 同输入同输出（无随机）
                    Assert.InRange(first, 0, remaining - 1);
                }
            }
        }

        [Fact]
        public void PickNextIndex_EmptyList_ReturnsMinusOne()
        {
            Assert.Equal(-1, InfoRules.PickNextIndex(5, 0));
            Assert.Equal(-1, InfoRules.PickNextIndex(5, -3));
        }
    }
}
