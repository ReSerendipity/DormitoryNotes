using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 支持「读档/睡醒复位」的玩家角色接口。PlayerController（P1b 迁移件）与运行时
    /// FirstPersonController（spike 角色）都实现本接口，交互物只按能力判定，
    /// 避免 Player 层反向引用 Spike 层。
    /// </summary>
    public interface ISaveTeleportTarget
    {
        void ApplySave(Vector3 position, float rotationY);
    }

    /// <summary>体力系统所需的最小移动读数；新旧两套玩家控制器均可实现。</summary>
    public interface IPlayerMovementState
    {
        bool IsRunning { get; }
        bool IsMoving { get; }
    }

    /// <summary>
    /// 玩家瞬移工具。直接改 transform.position 会与 CharacterController 缓存的
    /// 碰撞/着地状态打架（表现为卡进墙体或落地判定失效），
    /// 必须先禁用组件、挪完再恢复——项目内翻墙落点、湖区冲回岸边、读档复位
    /// 三处一直是同一套写法，这里收敛成唯一实现。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：Unity CharacterController 禁用/恢复的写法
    /// 在 Godot 无对应必要——CharacterBody3D 的着地/碰撞状态每物理帧由
    /// MoveAndSlide 重判，位置直改不会携带旧缓存；故 Teleport 直改位置
    /// 并按 rotationY 置朝向，语义与源仓一致（位置+朝向原子复位）。
    /// 位置用 Position 而非 GlobalPosition：源仓 transform.position 本就是相对父；
    /// Player 为根级物体（无带变换的父），两者等价，且 Position 在未挂树时也可用
    /// （GlobalPosition 未挂树会触发引擎 !is_inside_tree 报错，P1b 自检实证）。
    /// CharacterBody3D 版本的 Velocity 缓存由调用方负责归零
    /// （PlayerController.ApplySave 同步清 _verticalVelocity，对应源仓同一行）。
    /// </summary>
    public static class PlayerMover
    {
        /// <summary>
        /// 把目标（通常是玩家根物体）搬到指定位置与朝向。
        /// 目标为 null 时静默返回：调用方多为事件驱动的NPC，允许玩家尚未生成。
        /// </summary>
        public static void Teleport(Node3D? target, Vector3 position, float rotationY)
        {
            if (target == null)
                return;

            target.Position = position;
            // 源仓 Quaternion.Euler(0, rotationY, 0) 吃度数；Godot Rotation 为弧度，显式换算
            target.Rotation = new Vector3(0f, Mathf.DegToRad(rotationY), 0f);
        }
    }
}
