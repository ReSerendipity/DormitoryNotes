using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 物品清单。存档只记 ItemId 字符串（稳定标识），读档时需还原成 ItemData，
    /// 本组件即那张 id→物品 的对照表。
    ///
    /// Godot 迁移注记（P1e 第 11 批）：ScriptableObject→纯 C#（P1a 数据先例）；
    /// 源仓 KeyOf 的「ItemId 未填时退回资产名」在纯 C# 无资产名概念（.tres 候 P2）——
    /// 未填 ItemId 的物品 KeyOf 返回空串（与 TryResolve 的空 id 拒绝天然对齐），
    /// P2 生成资产时以 ItemId 为资源名即恢复完全同语义；ItemData 程序化构造必填 Id。
    /// </summary>
    public class ItemCatalog
    {
        /// <summary>参与存档解析的物品。id 为空时以资产名兜底匹配；重复 id 以先出现者为准。</summary>
        public List<ItemData> Items = new();

        /// <summary>
        /// 按存档里的 id 解析物品。找不到返回 false，调用方决定如何降级。
        /// </summary>
        public bool TryResolve(string itemId, out ItemData? item)
        {
            item = null;
            if (string.IsNullOrEmpty(itemId) || Items == null)
                return false;

            for (int i = 0; i < Items.Count; i++)
            {
                ItemData candidate = Items[i];
                if (candidate == null)
                    continue;

                if (KeyOf(candidate) == itemId)
                {
                    item = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 存档用的稳定 key：显式 ItemId 优先（注记见类头）。
        /// </summary>
        public static string KeyOf(ItemData? item)
        {
            if (item == null)
                return string.Empty;

            return item.ItemId ?? string.Empty;
        }
    }
}
