using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 跑腿锚点表（F-0011）。运行期由「取物点」(Player/ErrandItemSource，候任务批次) 与
    /// 「交付对象」(NPC/NpcDialogueInteractable) 各自登记自己的节点，
    /// ErrandManager（候任务批次）按 key 查距离提示目标。
    ///
    /// 为什么不由场景搭建直接接线：锚点对象在搭建流程的后半段才生成
    /// （NPC 在 BuildPopulation、取物点在 BuildCampus），而 ErrandManager 在
    /// CreateSystems 就挂好了；跨这三处传引用要改三个签名，且旧场景一旦漏接就静默失去距离提示。
    /// 谁生成谁登记，少一处可能忘记接线的地方。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：Transform→Node3D；Unity 伪 null→IsInstanceValid
    /// （SpawnAnchors 同款适配先例）；RuntimeInitializeOnLoadMethod 域重置无 Godot
    /// 对应（无域重载，注记同 SpawnAnchors）。
    /// </summary>
    public static class ErrandAnchors
    {
        /// <summary>取物点 key 前缀（一个取物点服务一趟跑腿）。</summary>
        public const string ItemPrefix = "item:";

        /// <summary>命名 NPC 的交付点 key 前缀。</summary>
        public const string NpcPrefix = "npc:";

        private static readonly Dictionary<string, Node3D> _anchors = new();

        public static string ItemKey(string errandId) => ItemPrefix + errandId;
        public static string NpcKey(string npcId) => NpcPrefix + npcId;

        public static void Register(string key, Node3D? target)
        {
            if (string.IsNullOrEmpty(key) || target == null || !GodotObject.IsInstanceValid(target))
                return;

            if (_anchors.TryGetValue(key, out Node3D? existing) &&
                existing != null && GodotObject.IsInstanceValid(existing) && existing != target)
            {
                GD.PushWarning($"[Errand] 锚点 key「{key}」已被 {existing.Name} 占用，" +
                              $"改由 {target.Name} 接管——请检查是否有两个物体用了同一个 key");
            }

            _anchors[key] = target;
        }

        /// <summary>
        /// 注销。只在表项确实指向这个（或已释放的）目标时才删除，
        /// 避免重建场景时旧对象的 _ExitTree 把新对象的登记抹掉。
        /// </summary>
        public static void Unregister(string key, Node3D? target)
        {
            if (string.IsNullOrEmpty(key))
                return;

            if (!_anchors.TryGetValue(key, out Node3D? existing))
                return;

            if (existing == target || existing == null || !GodotObject.IsInstanceValid(existing))
                _anchors.Remove(key);
        }

        public static bool TryGet(string key, out Node3D? target)
        {
            target = null;
            if (string.IsNullOrEmpty(key))
                return false;

            if (!_anchors.TryGetValue(key, out Node3D? found) ||
                found == null || !GodotObject.IsInstanceValid(found))
                return false;

            target = found;
            return true;
        }

        public static void Clear()
        {
            _anchors.Clear();
        }
    }
}
