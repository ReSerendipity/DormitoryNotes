using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 出生/复位锚点表（F-0014 B 期）。与 ErrandAnchors 同一套做法：谁生成谁登记——
    /// 床位唤醒站位由 Player/DormBed 在 _EnterTree 登记，
    /// 新开局出生（PlayerController._Ready）、睡醒复位（DormBed）、DebugTool 传送三处共用一个真源，
    /// Core 因此不必引用 Player 程序集。
    /// 锚点指向「床边站位」而非床体本身：CharacterBody3D 落进床垫碰撞体里会卡住。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：Transform→Node3D 逐字等价；Unity 的伪 null
    /// （引用存在但对象已销毁）在 Godot 用 !IsInstanceValid 判等价；Unity 的
    /// RuntimeInitializeOnLoadMethod 域重置无 Godot 对应（无域重载概念，静态表随进程生命周期，
    /// headless 单次运行语义不受影响），ResolvePlayerTransform 的 FindGameObjectWithTag
    /// 回退改为场景树 "Player" 组查询（首次接入场景时由 PlayerController 登记 PlayerKey，
    /// 组回退仅兜底）。
    /// </summary>
    public static class SpawnAnchors
    {
        /// <summary>床位唤醒站位 key（睡醒/新开局/DebugTool 传送共用）。</summary>
        public const string BedKey = "bed";

        /// <summary>玩家实时 Node3D 登记表 key（PlayerController._EnterTree 登记；TD-0003 收敛标签查找）。</summary>
        public const string PlayerKey = "player";

        /// <summary>
        /// 宿舍门锚点 key（P1c 第 9 批）。Unity 侧由 CampusBuilder 建门口 Transform、
        /// SceneSetupTool 写入 SaveSystem._dormitoryDoor 与 QuestManager；Godot 侧
        /// 场景搭建批在摆门口物体时 Register——SaveSystem.DistanceToDormitoryDoor
        /// 从这里读（未登记等价源仓「门没摆」= -1）。
        /// </summary>
        public const string DoorKey = "dormitoryDoor";

        /// <summary>
        /// 教学楼入口锚点 key（任务距离提示用）。Unity 侧由 SceneSetupTool 写入
        /// QuestManager._classroomDoor；Godot 侧场景接线批摆门口时 Register。
        ///
        /// M7CG（2026-11-28 教室样板间）：此 key 改由 1F 教室门（教学楼内、东隔墙靠南）
        /// 登记——任务「去教室」量到真教室门口，不再量到楼外门洞。楼外南门另用具名 key
        /// <see cref="ClassroomEntranceKey"/>，两者不互相覆盖。
        /// </summary>
        public const string ClassroomDoorKey = "classroomDoor";

        /// <summary>教学楼南门（楼外入口，(-14,0,-52)）锚点 key（M7CG 从 ClassroomDoorKey 拆出）。</summary>
        public const string ClassroomEntranceKey = "classroomEntrance";

        /// <summary>食堂入口锚点 key（QuestManager._canteenDoor 直译）。</summary>
        public const string CanteenDoorKey = "canteenDoor";

        /// <summary>操场中心锚点 key（QuestManager._trackCenter 直译；跑道中心，非门口）。</summary>
        public const string TrackCenterKey = "trackCenter";

        private static readonly Dictionary<string, Node3D> _anchors = new();

        public static void Register(string key, Node3D? target)
        {
            if (string.IsNullOrEmpty(key) || target == null || !GodotObject.IsInstanceValid(target))
                return;

            if (_anchors.TryGetValue(key, out Node3D? existing) &&
                existing != null && GodotObject.IsInstanceValid(existing) && existing != target)
            {
                GD.PushWarning($"[Spawn] 锚点 key「{key}」已被 {existing.Name} 占用，" +
                              $"改由 {target.Name} 接管——请检查是否有两个物体用了同一个 key");
            }

            _anchors[key] = target!;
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

            // !IsAlive(existing) 成立表示那条引用指向已释放的节点（Unity 伪 null 判空的 Godot 等价）
            if (existing == target || !IsAlive(existing))
                _anchors.Remove(key);
        }

        public static bool TryGet(string key, out Node3D? target)
        {
            target = null;
            if (string.IsNullOrEmpty(key))
                return false;

            if (!_anchors.TryGetValue(key, out Node3D? found) || !IsAlive(found))
                return false;

            target = found;
            return true;
        }

        private static bool IsAlive(Node3D? node) =>
            node != null && GodotObject.IsInstanceValid(node);

        /// <summary>
        /// 解析玩家 Node3D（TD-0003）：优先取登记表（生产路径，O(1) 不遍历场景）；
        /// 未登记时回退场景树 "Player" 组查询，兼容只打了组标记、没走 PlayerController._EnterTree
        /// 登记的精简测试夹具。返回 null 表示玩家尚未就绪。
        /// </summary>
        public static Node3D? ResolvePlayerTransform()
        {
            if (TryGet(PlayerKey, out Node3D? player))
                return player;

            SceneTree? tree = (SceneTree?)Engine.GetMainLoop();
            return tree?.GetFirstNodeInGroup("Player") as Node3D;
        }

        public static void Clear()
        {
            _anchors.Clear();
        }
    }
}
