using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Pressure
{
    /// <summary>
    /// 西装黑影 AI。压抑值决定其能力上限：
    /// Normal 阶段不存在；Unease 阶段伫立注视；Distortion 起开始追击。
    /// 接触玩家造成理智重挫并被传送回原位，而非直接死亡。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node3D；Update→_Process；
    /// Time.time→Time.GetTicksMsec()/1000f（先例同 SecurityGuardNPC）；
    /// Renderer/Collider 开关→MeshInstance3D.Visible + CollisionShape3D.SetDeferred；
    /// SetVisible→SetVisualsVisible（Node3D 内建同名方法避让重命名，语义不变）；
    /// Quaternion.LookRotation/Slerp→Basis.LookingAt+Quaternion.Slerp（水平朝向）；
    /// 美术注记：西装黑影模型在 Unity 侧为既有资产，Godot 侧程序化占位
    /// （可见性切换即语义），真模型接入属 P2 资产管线批次。
    /// </summary>
    public partial class MonsterAI : Node3D
    {
        public enum MonsterState
        {
            Dormant, // 压抑值过低，不出现
            Watch,   // 伫立注视，缓慢转头跟随玩家
            Chase,   // 追击玩家
            Search,  // 追丢后前往最后目击点
            Return   // 返回驻点
        }

        [ExportGroup("驻点")]
        [Export] private Vector3 _postPosition;
        [Export] private float _groundY = 1.3f;

        [ExportGroup("感知")]
        /// <summary>进入注视状态的距离。</summary>
        [Export] private float _watchRange = 20f;
        /// <summary>进入追击状态的距离（需压抑值达到 Distortion）。</summary>
        [Export] private float _chaseRange = 12f;
        /// <summary>超过此距离判定追丢。</summary>
        [Export] private float _loseSightRange = 26f;
        /// <summary>压抑值达到该阶段后才会追击。</summary>
        [Export] private float _chasePressureThreshold = GameConstants.PressureUneaseMax + 1f;

        [ExportGroup("移动")]
        [Export] private float _chaseSpeed = 2.4f;
        [Export] private float _returnSpeed = 1.6f;
        [Export] private float _turnSpeed = 3f;
        [Export] private float _searchDuration = 4f;

        [ExportGroup("接触")]
        [Export] private float _contactDistance = 1.2f;
        [Export] private float _contactSanityDrain = GameConstants.SanityMonsterContact;
        [Export] private float _contactPressureGain = GameConstants.PressureMonsterContact;
        [Export] private float _contactCooldown = 10f;

        private MonsterState _state = MonsterState.Dormant;
        private Node3D? _player;
        private readonly List<MeshInstance3D> _renderers = new();
        private readonly List<CollisionShape3D> _shapes = new();
        private float _currentPressure;
        private float _lastContactTime = -999f;
        private float _searchTimer;
        private Vector3 _lastSeenPosition;
        private bool _witnessedThisRound;

        public MonsterState CurrentState => _state;

        public override void _Ready()
        {
            if (_postPosition == Vector3.Zero)
                _postPosition = GlobalPosition;

            CollectVisualParts(this);
            SetVisualsVisible(false);
        }

        private void CollectVisualParts(Node node)
        {
            if (node is MeshInstance3D mesh)
                _renderers.Add(mesh);
            if (node is CollisionShape3D shape)
                _shapes.Add(shape);
            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectVisualParts(n);
            }
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<PressureValueChangedEvent>(OnPressureChanged);
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PressureValueChangedEvent>(OnPressureChanged);
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (_state == MonsterState.Dormant)
                return;

            Node3D? player = ResolvePlayer();
            if (player == null)
                return;

            float distance = GlobalPosition.DistanceTo(player.GlobalPosition);

            switch (_state)
            {
                case MonsterState.Watch:
                    UpdateWatch(player, distance, dt);
                    break;
                case MonsterState.Chase:
                    UpdateChase(player, distance, dt);
                    break;
                case MonsterState.Search:
                    UpdateSearch(dt);
                    break;
                case MonsterState.Return:
                    UpdateReturn(distance, dt);
                    break;
            }
        }

        private void OnPressureChanged(PressureValueChangedEvent e)
        {
            _currentPressure = e.NewValue;

            bool shouldExist = _currentPressure >= GameConstants.PressureNormalMax + 1f;
            if (!shouldExist)
            {
                EnterDormant();
                return;
            }

            bool canChase = _currentPressure >= _chasePressureThreshold;
            if (_state == MonsterState.Dormant)
            {
                _state = MonsterState.Watch;
                _witnessedThisRound = false;
                SetVisualsVisible(true);
            }

            // 压抑值下降时若正在追击则退回注视
            if (!canChase && _state == MonsterState.Chase)
                _state = MonsterState.Watch;
        }

        private void OnSanityChanged(SanityChangedEvent e)
        {
            // 理智越低，黑影越容易主动靠近（压迫感随压抑化加深）
            if (_state == MonsterState.Watch && e.NewValue < GameConstants.SanityDisturbedMin &&
                _currentPressure >= _chasePressureThreshold)
            {
                _state = MonsterState.Chase;
            }
        }

        private void EnterDormant()
        {
            _state = MonsterState.Dormant;
            _witnessedThisRound = false;
            SetVisualsVisible(false);
        }

        /// <summary>
        /// 仅切换渲染可见性。不可用节点开关：禁用本体会在 _ExitTree 中退订压抑值事件，
        /// 导致压抑值再次升高时黑影永远无法重现。
        /// </summary>
        private void SetVisualsVisible(bool visible)
        {
            foreach (MeshInstance3D renderer in _renderers)
            {
                renderer.Visible = visible;
            }

            foreach (CollisionShape3D shape in _shapes)
            {
                shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !visible);
            }
        }

        private void UpdateWatch(Node3D player, float distance, float dt)
        {
            bool canChase = _currentPressure >= _chasePressureThreshold;

            if (distance <= _chaseRange && canChase)
            {
                _state = MonsterState.Chase;
                _lastSeenPosition = player.GlobalPosition;
                PublishWitnessOnce(distance);
                return;
            }

            if (distance <= _watchRange)
            {
                // 缓慢转头面向玩家：伫立观察的不安感
                LookAtSmooth(player.GlobalPosition, dt);
                PublishWitnessOnce(distance);
            }
        }

        private void UpdateChase(Node3D player, float distance, float dt)
        {
            _lastSeenPosition = player.GlobalPosition;

            if (distance > _loseSightRange)
            {
                _state = MonsterState.Search;
                _searchTimer = _searchDuration;
                return;
            }

            MoveTowards(player.GlobalPosition, _chaseSpeed, dt);

            if (distance <= _contactDistance)
                HandleContact(player, distance);
        }

        private void UpdateSearch(float dt)
        {
            _searchTimer -= dt;
            MoveTowards(_lastSeenPosition, _returnSpeed, dt);

            bool arrived = GlobalPosition.DistanceTo(_lastSeenPosition) < 1.5f;
            if (_searchTimer <= 0f || arrived)
                _state = MonsterState.Return;
        }

        private void UpdateReturn(float distanceToHome, float dt)
        {
            MoveTowards(_postPosition, _returnSpeed, dt);

            if (GlobalPosition.DistanceTo(_postPosition) < 0.8f)
                _state = MonsterState.Watch;
        }

        private void HandleContact(Node3D player, float distance)
        {
            float now = Time.GetTicksMsec() / 1000f;
            if (now - _lastContactTime < _contactCooldown)
                return;

            _lastContactTime = now;

            GameManager.Instance?.Sanity?.Drain(_contactSanityDrain, "被黑影接触");
            GameManager.Instance?.Pressure?.AddPressure(_contactPressureGain, "被黑影接触");

            EventBus.Publish(new MonsterContactedEvent(_contactSanityDrain, distance));

            // 黑影退回驻点：不杀死玩家，但把压迫感拉满
            _state = MonsterState.Return;
        }

        private void PublishWitnessOnce(float distance)
        {
            if (_witnessedThisRound)
                return;

            _witnessedThisRound = true;
            GameManager.Instance?.Pressure?.AddPressure(GameConstants.PressureWitnessMonster, "目击黑影");
            EventBus.Publish(new MonsterSpottedEvent(distance));
        }

        private void MoveTowards(Vector3 target, float speed, float dt)
        {
            Vector3 dir = target - GlobalPosition;
            dir.Y = 0f;

            if (dir.LengthSquared() < 0.01f)
                return;

            GlobalPosition += dir.Normalized() * (speed * dt);
            Vector3 pos = GlobalPosition;
            pos.Y = _groundY;
            GlobalPosition = pos;

            LookAtSmooth(target, dt);
        }

        private void LookAtSmooth(Vector3 target, float dt)
        {
            Vector3 dir = target - GlobalPosition;
            dir.Y = 0f;
            if (dir.LengthSquared() < 0.0001f)
                return;

            Quaternion look = Basis.LookingAt(dir.Normalized(), Vector3.Up).GetRotationQuaternion();
            Quaternion current = GlobalTransform.Basis.GetRotationQuaternion();
            GlobalTransform = new Transform3D(new Basis(current.Slerp(look, _turnSpeed * dt)), GlobalPosition);
        }

        private Node3D? ResolvePlayer()
        {
            _player ??= SpawnAnchors.ResolvePlayerTransform();
            return _player;
        }
    }
}
