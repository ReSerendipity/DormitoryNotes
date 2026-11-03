namespace DormitoryNotes.Core
{
    /// <summary>
    /// 「谁带着物品」的抽象（F-0011）。Core 侧（ErrandManager，候任务批）需要按物品 id
    /// 计数并消耗，但 §12.2 禁止 Core 反向依赖 Player 程序集，
    /// 因此只认这个接口——与 IArea / AreaRegistry 同一套做法。
    /// （P1e 第 11 批直迁；RuntimeInitializeOnLoadMethod 域重置无 Godot 对应，
    /// 注记同 SpawnAnchors。）
    /// </summary>
    public interface IItemCarrier
    {
        /// <summary>当前持有该物品 id 的总件数。未知 id 返回 0。</summary>
        int CountOf(string itemId);

        /// <summary>
        /// 消耗指定件数。不足时不得部分扣除，必须整体失败并返回 false。
        /// </summary>
        bool Consume(string itemId, int count);
    }

    /// <summary>
    /// 持有者登记处。背包系统（Player/InventorySystem）在 _Ready 里把自身挂上来、
    /// _ExitTree 摘掉；缺席时跑腿一律判"手上没有物品"，不抛异常。
    /// </summary>
    public static class ItemCarrier
    {
        public static IItemCarrier? Current { get; set; }

        /// <summary>当前持有者身上该物品的件数；无持有者时为 0。</summary>
        public static int Count(string itemId)
        {
            IItemCarrier? carrier = Current;
            return carrier != null ? carrier.CountOf(itemId) : 0;
        }

        /// <summary>消耗；无持有者或不足时返回 false。</summary>
        public static bool TryConsume(string itemId, int count)
        {
            IItemCarrier? carrier = Current;
            return carrier != null && carrier.Consume(itemId, count);
        }
    }
}
