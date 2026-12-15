using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 射线交互系统。检测前方可交互物体，通过事件驱动 HUD 提示。
    /// 不直接引用 UI 程序集。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：
    /// ① Unity Physics.Raycast(camera, range, layerMask~0) → PhysicsRayQueryParameters3D +
    ///   DirectSpaceState.IntersectRay；LayerMask ~0（全部层）→ CollisionMask=0xFFFFFFFF；
    ///   只开另 Body（CollideWithAreas=false）：源仓全部 InteractableObject 的碰撞体都是实体
    ///   collider（非 trigger），语义体积在 Unity 里是位于楼内的 trigger，不会挡在玩家与目标之间；
    ///   本移植用 Area3D 承担语义体积（AreaVolume/DormitoryZone/GazeArea），压缩布局后体积边界
    ///   会落到目标身前，若让 Area 参与命中会先于目标被取为“最近命中”而整条交互失效
    ///   （P2 复测 B-2：周晚 (12,-75.5) 站在 Area_Dorm1F_Hall 南面 0.5m 内，射线 0.70m 处先命中区盒）。
    ///   与 SecurityGuardNPC 的视线复核（QueryTriggerInteraction.Ignore 等价）同一约定。
    /// ② GetComponentInParent&lt;InteractableObject&gt;（沿父链含自身）→ 手写父链上溯
    ///   （Godot 无内建组件查找，节点树父链遍历等价）。
    /// ③ 检测移入 _PhysicsProcess：Unity Raycast 在 Update 可用，Godot 的
    ///   DirectSpaceState 查询须在物理帧内（空间同步约束），语义等价（每帧一次检测）。
    /// ④ Unity camera.transform.forward（相机朝向）→ Godot 相机前向为 -Basis.Z
    ///   （与 PlayerController 注记④同一跨手性换算）。
    /// ⑤ E 键沿（GetKeyDown）→ 物理键 + 上帧状态对比；自检经 SelfTestInteractEdge 直驱。
    /// ⑥ Interact(gameObject) 的 interactor=Unity 所在物体（Player 根）→ GetParent()。
    /// ⑦ 本类无事件订阅（源仓 OnEnable 空），OnDisable ClearTarget → _ExitTree 等价。
    /// </summary>
    public partial class InteractionSystem : Node
    {
        [Export] private Camera3D? _playerCamera;
        [Export] private float _interactionRange = 2.5f;
        [Export] private uint _collisionMask = 0xFFFFFFFF; // Unity LayerMask ~0

        /// <summary>自检直驱：本帧是否触发一次 E 交互（沿语义，消费后自清零）。</summary>
        public bool SelfTestInteractEdge { get; set; }

        /// <summary>移动端「用」键沿：由 MobileControls 写入，消费后自清零。</summary>
        public bool MobileInteractEdge { get; set; }

        /// <summary>
        /// 强制目标（WO-09c）：坐下后视点下沉、射线未必还落在长凳上，
        /// 但玩家必须能按 E 起身。长凳交互件在坐下时把自己写进来，起身时清空；
        /// 非空时绕过射线，直接作为当前目标（同受 IsEnabled 约束）。
        /// </summary>
        public InteractableObject? ForcedTarget { get; set; }

        private InteractableObject? _currentTarget;
        private bool _interactKeyWasPressed;

        public InteractableObject? CurrentTarget => _currentTarget;
        public bool HasTarget => _currentTarget != null;

        public override void _Ready()
        {
            // 同物体多组件等价：相机是 Player 根的子节点，本类挂 Player 根下，从父节点向下找
            _playerCamera ??= FindDescendantCamera(GetParent());
        }

        public override void _ExitTree()
        {
            ClearTarget();
        }

        public override void _PhysicsProcess(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
            {
                ClearTarget();
                return;
            }

            DetectInteractable();

            if (TryConsumeInteractEdge() && _currentTarget != null)
            {
                _currentTarget.Interact(GetParent() ?? this);

                // 交互确认音（F-0012）：按下 E 即发，播不播、多响由 AudioManager 裁
                EventBus.Publish(new InteractionPerformedEvent());
            }
        }

        private bool TryConsumeInteractEdge()
        {
            if (SelfTestDrive)
            {
                bool injected = SelfTestInteractEdge;
                SelfTestInteractEdge = false;
                return injected;
            }

            if (MobileInteractEdge)
            {
                MobileInteractEdge = false;
                return true;
            }

            bool pressed = Input.IsActionPressed(InputActions.Interact);
            bool edge = pressed && !_interactKeyWasPressed;
            _interactKeyWasPressed = pressed;
            return edge;
        }

        /// <summary>headless 直驱总开关（沿 spike 先例：true 时物理键读取旁路）。</summary>
        public bool SelfTestDrive { get; set; }

        private void DetectInteractable()
        {
            InteractableObject? hit = ForcedTarget is { IsEnabled: true } forced
                ? forced
                : RaycastInteractable();

            if (hit == _currentTarget)
                return;

            ClearTarget();

            if (hit != null)
            {
                _currentTarget = hit;
                _currentTarget.OnFocusEnter();
                EventBus.Publish(new InteractionPromptChangedEvent(true,
                    "[E] " + _currentTarget.PromptText));
            }
        }

        private InteractableObject? RaycastInteractable()
        {
            if (_playerCamera == null)
                return null;

            Vector3 origin = _playerCamera.GlobalPosition;
            Vector3 forward = -_playerCamera.GlobalTransform.Basis.Z; // 注记④
            // 第三人称（WO-01 桌面默认越肩）相机在身后 3m、侧向 0.85m：以相机为原点时
            // 2.5m 射程连玩家身前都到不了，所有交互都点不中（长凳坐下同样因此无从触发）。
            // 只在 FirstPersonController 明确处于第三人称时把起点挪到眼位，方向仍取相机的
            // （准星指向）；第一人称分支与 P1b 迁移件的探针口径都逐值不变。
            if (GetParent() is DormitoryNotes.Spike.FirstPersonController { ThirdPerson: true } controller)
            {
                origin = controller.GlobalPosition + Vector3.Up * 0.6f + forward * 0.3f;
            }
            var query = PhysicsRayQueryParameters3D.Create(
                origin, origin + forward * _interactionRange, _collisionMask);
            query.CollideWithAreas = false; // 注记①：语义体积(Area3D)不参与交互命中，只挡实体 body
            query.CollideWithBodies = true;

            // 世界引用经相机获取（本类为 Node，不持有 3D 世界；射线语义本就依赖相机的世界）
            Godot.Collections.Dictionary result =
                _playerCamera.GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (result.Count == 0)
                return null;

            var collider = (CollisionObject3D)result["collider"];

            // 沿父链查找：组合体（如 NPC 的碰撞体在子物体 Body 上）也能命中根上的交互组件
            InteractableObject? interactable = FindInteractableInParent(collider);
            return interactable != null && interactable.IsEnabled ? interactable : null;
        }

        private static InteractableObject? FindInteractableInParent(Node node)
        {
            Node? current = node;
            while (current != null)
            {
                if (current is InteractableObject interactable)
                    return interactable;
                current = current.GetParent();
            }
            return null;
        }

        private void ClearTarget()
        {
            if (_currentTarget == null)
                return;

            _currentTarget.OnFocusExit();
            _currentTarget = null;
            EventBus.Publish(new InteractionPromptChangedEvent(false, string.Empty));
        }

        private static Camera3D? FindDescendantCamera(Node? node)
        {
            if (node == null)
                return null;
            if (node is Camera3D camera)
                return camera;
            foreach (var child in node.GetChildren())
            {
                if (child is Node n && FindDescendantCamera(n) is Camera3D found)
                    return found;
            }
            return null;
        }
    }
}
