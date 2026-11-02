namespace DormitoryNotes.Core
{
    /// <summary>
    /// 区域的只读契约。Core 侧只认这个接口，不认具体实现类型。
    ///
    /// 存在理由（TechArchitecture §12.2）：AreaRegistry 住在 Core，而带碰撞体的区域体积
    /// 必须住在 World（要引用引擎的触发回调）。若 AreaRegistry 直接持有 AreaVolume，
    /// 就成了 Core → World 的反向依赖——实现方见 World/AreaVolume（P1c 第 9 批）。
    /// Godot 注记：asmdef 程序集隔离在单 csproj 下不存在，但接口边界语义照旧保留
    /// （判定与触发解耦，AreaStack 纯逻辑可进引擎外 xUnit 宿主）。
    /// </summary>
    public interface IArea
    {
        /// <summary>区域语义种类。</summary>
        AreaKind Kind { get; }

        /// <summary>楼层序号，0 起（0 = 1 层）。</summary>
        int FloorIndex { get; }

        /// <summary>所属建筑的可读名，供 UI 与调试面板显示。</summary>
        string BuildingName { get; }
    }

    /// <summary>
    /// 活动区域栈（纯逻辑，xUnit 直测——tests/AreaStackTests.cs）。
    ///
    /// 语义：玩家站在两个区域的重叠处（门厅 ⊂ 楼内、走廊 ⊂ 层内）时，
    /// **最后进入的那个是当前区域**——它总是语义上更细的一层，所以取栈顶。
    /// 中途离开非栈顶区域时保持其余元素的相对顺序不变。
    ///
    /// 之所以不直接在 AreaRegistry 里写栈：那要 Node 生命周期才能测；
    /// 抽成纯类后，进出顺序、去重、中途弹出这些最容易出错的地方都能穷举断言。
    /// </summary>
    public sealed class AreaStack
    {
        private readonly System.Collections.Generic.List<IArea> _items = new();

        public int Count => _items.Count;

        /// <summary>栈顶（当前区域）；空栈返回 null。</summary>
        public IArea? Top => _items.Count > 0 ? _items[_items.Count - 1] : null;

        /// <summary>
        /// 入栈。已在栈内时先摘掉旧的再压顶，保证同一区域不会重复存在——
        /// 否则"进 A → 进 B → 再碰 A"会让 A 占两层，离开 B 后仍卡在重复的 A 上。
        /// </summary>
        public void Push(IArea area)
        {
            if (area == null)
                return;

            RemoveUnordered(area);
            _items.Add(area);
        }

        /// <summary>
        /// 按身份移除。返回是否真的移除了（未入过栈的退出要能安静忽略）。
        /// </summary>
        public bool Remove(IArea area)
        {
            if (area == null)
                return false;

            return RemoveUnordered(area);
        }

        public void Clear()
        {
            _items.Clear();
        }

        /// <summary>是否包含某区域（用 ReferenceEquals，避免实现类自己重写 Equals）。</summary>
        public bool Contains(IArea area)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (ReferenceEquals(_items[i], area))
                    return true;
            }

            return false;
        }

        private bool RemoveUnordered(IArea area)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_items[i], area))
                {
                    _items.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }
    }
}
