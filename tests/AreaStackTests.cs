using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 活动区域栈纯逻辑回归测试（P1c 第 9 批）。语义逐字对齐 Unity 仓 Core/IArea.cs
    /// 的 AreaStack（源仓 EditMode 穷举的进出顺序/去重/中途弹出语义）。
    /// </summary>
    public class AreaStackTests
    {
        /// <summary>最小 IArea 测试替身（身份语义用引用相等，无需字段）。AreaKind.Outside 兜底。</summary>
        private sealed class TestArea : IArea
        {
            public TestArea(AreaKind kind = AreaKind.DormitoryHall, int floor = 0,
                string building = "测试楼", int priority = 0)
            {
                Kind = kind;
                FloorIndex = floor;
                BuildingName = building;
                Priority = priority;
            }

            public AreaKind Kind { get; }
            public int FloorIndex { get; }
            public string BuildingName { get; }
            public int Priority { get; }
        }

        [Fact]
        public void Push_EmptyStack_TopIsPushed()
        {
            var stack = new AreaStack();
            var hall = new TestArea(AreaKind.DormitoryHall);
            stack.Push(hall);
            Assert.Equal(1, stack.Count);
            Assert.Same(hall, stack.Top);
            Assert.True(stack.Contains(hall));
        }

        [Fact]
        public void Push_SecondBecomesTop_LastEnteredWins()
        {
            // 重叠处「最后进入的是更细语义层」——取栈顶
            var stack = new AreaStack();
            var hall = new TestArea(AreaKind.DormitoryHall);
            var corridor = new TestArea(AreaKind.DormitoryCorridor);
            stack.Push(hall);
            stack.Push(corridor);
            Assert.Same(corridor, stack.Top);
        }

        [Fact]
        public void Push_SameAreaTwice_NoDuplicate()
        {
            // 进 A → 进 B → 再碰 A：A 不得占两层，且 A 成为新栈顶
            var stack = new AreaStack();
            var a = new TestArea(AreaKind.DormitoryHall);
            var b = new TestArea(AreaKind.DormitoryCorridor);
            stack.Push(a);
            stack.Push(b);
            stack.Push(a);
            Assert.Equal(2, stack.Count);
            Assert.Same(a, stack.Top);
            Assert.True(stack.Contains(b));
        }

        [Fact]
        public void Top_HigherPriorityWins_EvenIfEnteredFirst()
        {
            // 终版复验 #4：门厅（大体积、低优先级）后进入，也不能压住
            // 已在栈内的小体积楼梯前室（高优先级）
            var stack = new AreaStack();
            var stairwell = new TestArea(AreaKind.DormitoryStairwell, 0, "宿舍楼", priority: 27777);
            var hall = new TestArea(AreaKind.DormitoryHall, 0, "宿舍楼", priority: 5405);
            stack.Push(stairwell);
            stack.Push(hall);
            Assert.Same(stairwell, stack.Top);
        }

        [Fact]
        public void Top_HigherPriorityRemoved_FallsBackToLowerPriority()
        {
            var stack = new AreaStack();
            var stairwell = new TestArea(AreaKind.DormitoryStairwell, 0, "宿舍楼", priority: 27777);
            var hall = new TestArea(AreaKind.DormitoryHall, 0, "宿舍楼", priority: 5405);
            stack.Push(stairwell);
            stack.Push(hall);
            Assert.True(stack.Remove(stairwell));
            Assert.Same(hall, stack.Top);
        }

        [Fact]
        public void Top_EqualPriority_StillLastEnteredWins()
        {
            // 无 Priority（测试替身默认 0）保持源仓「最后进入」语义
            var stack = new AreaStack();
            var a = new TestArea(AreaKind.DormitoryHall);
            var b = new TestArea(AreaKind.DormitoryCorridor);
            stack.Push(a);
            stack.Push(b);
            Assert.Same(b, stack.Top);
        }

        [Fact]
        public void Push_Null_SilentlyIgnored()
        {
            var stack = new AreaStack();
            stack.Push(null!);
            Assert.Equal(0, stack.Count);
        }

        [Fact]
        public void Remove_Middle_KeepsRelativeOrderOfOthers()
        {
            // 中途离开非栈顶区域，其余元素的相对顺序不变
            var stack = new AreaStack();
            var a = new TestArea(AreaKind.DormitoryHall);
            var b = new TestArea(AreaKind.DormitoryCorridor);
            var c = new TestArea(AreaKind.DormitoryRoom);
            stack.Push(a);
            stack.Push(b);
            stack.Push(c);
            Assert.True(stack.Remove(b));
            Assert.Equal(2, stack.Count);
            Assert.Same(c, stack.Top);
            Assert.True(stack.Contains(a));
            Assert.False(stack.Contains(b));
        }

        [Fact]
        public void Remove_Top_MovesTopDown()
        {
            var stack = new AreaStack();
            var a = new TestArea(AreaKind.DormitoryHall);
            var b = new TestArea(AreaKind.DormitoryCorridor);
            stack.Push(a);
            stack.Push(b);
            Assert.True(stack.Remove(b));
            Assert.Same(a, stack.Top);
        }

        [Fact]
        public void Remove_NeverPushed_ReturnsFalseAndIgnoresQuietly()
        {
            var stack = new AreaStack();
            var stranger = new TestArea();
            Assert.False(stack.Remove(stranger));
            Assert.Equal(0, stack.Count);

            var member = new TestArea();
            stack.Push(member);
            Assert.False(stack.Remove(stranger)); // 未入过栈的退出安静忽略
            Assert.Equal(1, stack.Count);
        }

        [Fact]
        public void Remove_Null_ReturnsFalse()
        {
            var stack = new AreaStack();
            Assert.False(stack.Remove(null!));
        }

        [Fact]
        public void Top_EmptyStack_IsNull()
        {
            var stack = new AreaStack();
            Assert.Null(stack.Top);
        }

        [Fact]
        public void Clear_EmptiesAll()
        {
            var stack = new AreaStack();
            stack.Push(new TestArea());
            stack.Push(new TestArea());
            stack.Clear();
            Assert.Equal(0, stack.Count);
            Assert.Null(stack.Top);
        }

        [Fact]
        public void Contains_UsesReferenceIdentity_NotEqualsOverride()
        {
            // 两个"内容相同"的区域实例不得混淆（ReferenceEquals 语义）
            var stack = new AreaStack();
            var area1 = new TestArea(AreaKind.DormitoryRoom, 1, "宿舍楼");
            var area2 = new TestArea(AreaKind.DormitoryRoom, 1, "宿舍楼");
            stack.Push(area1);
            Assert.False(stack.Contains(area2));
            Assert.True(stack.Contains(area1));
        }
    }
}
