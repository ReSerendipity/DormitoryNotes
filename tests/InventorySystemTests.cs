using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 背包纯逻辑回归测试（P1e 第 11 批）。ItemCatalog（键解析）与 ItemCarrier
    /// （持有者登记处的接口语义，用 Fake 替身）是纯 C#，可在引擎外直测；
    /// InventorySystem 本体是 Node 子类——按 P1a 定式（Node 不进引擎外宿主，
    /// testhost 缺 Godot 原生库即 Fatal，本批实证再现），它的 19 用例
    /// （对齐源仓 Assets/Tests/EditMode/Player/InventorySystemTests.cs 语义：
    /// 堆叠/容量边界/TD-0007 整笔拒收/拒绝路径）全部在 P1aSelfTest.TestP1eInventory
    /// 的 headless 段以同语义断言承载。
    /// </summary>
    public class ItemCatalogTests
    {
        private static ItemData CreateItem(string id, string displayName, int maxStack = 5)
        {
            return new ItemData
            {
                ItemId = id,
                DisplayName = displayName,
                Description = "测试物品",
                Effect = ItemUseEffect.None,
                EffectAmount = 50f,
                MaxStack = maxStack,
            };
        }

        [Fact]
        public void TryResolve_MatchesByStableId()
        {
            var catalog = new ItemCatalog();
            ItemData battery = CreateItem("battery", "电池");
            ItemData notebook = CreateItem("notebook", "笔记本");
            catalog.Items.Add(battery);
            catalog.Items.Add(notebook);

            Assert.True(catalog.TryResolve("battery", out ItemData? found));
            Assert.Same(battery, found);
            Assert.True(catalog.TryResolve("notebook", out ItemData? second));
            Assert.Same(notebook, second);
        }

        [Theory]
        [InlineData("unknown")]
        [InlineData("")]
        [InlineData(null)]
        public void TryResolve_UnknownOrEmptyId_ReturnsFalse(string? itemId)
        {
            var catalog = new ItemCatalog();
            catalog.Items.Add(CreateItem("battery", "电池"));

            Assert.False(catalog.TryResolve(itemId!, out _));
        }

        [Fact]
        public void TryResolve_EmptyCatalog_ReturnsFalse()
        {
            var catalog = new ItemCatalog();
            Assert.False(catalog.TryResolve("battery", out _));
        }

        [Fact]
        public void KeyOf_StableIdOnly()
        {
            // Godot 注记：源仓「ItemId 空时退回资产名」在纯 C# 无资产名（.tres 候 P2）——空即空
            ItemData battery = CreateItem("battery", "电池");
            Assert.Equal("battery", ItemCatalog.KeyOf(battery));
            Assert.Equal("", ItemCatalog.KeyOf(CreateItem("", "未命名")));
            Assert.Equal("", ItemCatalog.KeyOf(null));
        }
    }

    /// <summary>持有者登记处的接口语义（F-0011，跨程序集只认 IItemCarrier）。</summary>
    public class ItemCarrierTests
    {
        private sealed class FakeCarrier : IItemCarrier
        {
            public int Held;

            public int CountOf(string itemId) =>
                itemId == "errand_key" ? Held : 0;

            public bool Consume(string itemId, int count)
            {
                if (itemId != "errand_key" || Held < count)
                    return false;
                Held -= count;
                return true;
            }
        }

        [Fact]
        public void Registry_CountAndTryConsume_DelegateToCurrentCarrier()
        {
            var carrier = new FakeCarrier { Held = 1 };
            ItemCarrier.Current = carrier;
            try
            {
                Assert.Equal(1, ItemCarrier.Count("errand_key"));
                Assert.Equal(0, ItemCarrier.Count("unknown"));
                Assert.True(ItemCarrier.TryConsume("errand_key", 1));
                Assert.False(ItemCarrier.TryConsume("errand_key", 1)); // 已耗尽
            }
            finally
            {
                ItemCarrier.Current = null;
            }
        }

        [Fact]
        public void Registry_NoCarrier_CountZeroAndConsumeFalseWithoutThrowing()
        {
            ItemCarrier.Current = null;
            Assert.Equal(0, ItemCarrier.Count("errand_key"));
            Assert.False(ItemCarrier.TryConsume("errand_key", 1));
        }
    }
}
