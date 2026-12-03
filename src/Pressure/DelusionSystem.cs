using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Pressure
{
    /// <summary>
    /// 臆想系统（F-0009 分层版）。理智分档决定"能出现什么"（GDD §5.3），
    /// 压抑阶段决定"该不该出现"（Normal/Unease 不出重度）；裁决算术在 DelusionRules（纯逻辑），
    /// 本类只做事件驱动、生成与消散。
    ///
    /// 三条不可越界的规矩：
    /// ① 全部是视角层叠加——假门是贴在墙面上的视觉片，真墙碰撞体永远在它身后；
    /// ② 每种可看/可摸的臆想都能被揭穿（凝视 1.2s 或触摸 0.9m），揭穿后该类型冷却 15 游戏分钟；
    ///    距离失真则用"走近/原地停留自动恢复真值"完成同一件事；
    /// ③ 理智回升越档 → 全部消散归零，不留残骸（ActiveViewCount 供测试与自检）。
    /// 假任务不直发 UI：经 FakeQuestRequestedEvent 交 QuestManager 裁决（唯一任务显示发布者）。
    ///
    /// Godot 迁移注记（P2 直迁批，第 36 批）：MonoBehaviour→Node；Time.time→
    /// Time.GetTicksMsec 换算（_Now）；Camera.main→GetViewport().GetCamera3D；
    /// Unity Random→GD.Rand*；Capsule/Quad 原件→MeshInstance3D(CapsuleMesh/QuadMesh)，
    /// BoxCollider(isTrigger)→Area3D(BoxShape)（凝视射线经 CollideWithAreas 命中）；
    /// Physics.Raycast→DirectSpaceState.IntersectRay；Destroy→QueueFree（失效判 IsInstanceValid）；
    /// DelusionFade 挂目标节点下的子 Node、缩放其父（Godot 一节点一脚本）。
    /// 判定逻辑逐字直迁。
    /// </summary>
    public partial class DelusionSystem : Node
    {
        /// <summary>一个在场的可视臆想物（人影/假门）：揭穿判定与消散计时都挂在它身上。</summary>
        private sealed class View
        {
            public DelusionType Type;
            public Node3D? Go;
            public float DisperseAt;    // 无人揭穿时的自散时刻（真实秒）
            public float Gaze;
        }

        // ── 节奏 ──
        private float _minDelusionGap = 8f;

        /// <summary>候选全被档位/阶段/冷却挡下时，幻听的兜底触发概率。</summary>
        private float _whisperFallbackChance = 0.5f;

        // ── 摄像机畸变（Breaking 档常驻，不算可揭穿对象）──
        private float _baseFieldOfView = 70f;
        private float _breathAmplitude = 4f;
        private float _breathSpeed = 1.6f;

        private static readonly string[] FakeQuestTitles =
        {
            "任务目标", "不要回头", "有人在叫你", "快跑", "你已经迟到了"
        };

        private static readonly string[] FakeQuestDescriptions =
        {
            "走廊尽头有人在看着你", "回声来自不该有人的地方",
            "去天台 (0/1)", "熄灯前必须回宿舍", "它知道你在这里"
        };

        /// <summary>揭穿时给玩家的一句"确认反馈"——臆想要能被现实解释掉。</summary>
        private static readonly Dictionary<DelusionType, string> ExposeNotices =
            new()
            {
                { DelusionType.GhostFigure, "你盯着看了一会儿——那里根本没有人。" },
                { DelusionType.FakeDoor, "你走近了——那只是一面墙。刚才的门是你自己画上去的。" },
            };

        private readonly List<View> _views = new();
        private readonly Dictionary<DelusionType, int> _cooldownUntil = new();

        private Camera3D? _camera;
        private SanityTier _tier = SanityTier.Stable;
        private float _nextDelusionTime;
        private float _breathPhase;
        private float _fogDecayAt;
        private int _currentDay = 1;
        private int _currentMinute = GameConstants.DayStartTime;
        private bool _fakeQuestUp;
        private int _fakeQuestExpiresAt;
        private float _blurOffAt;
        private Vector3 _lastPlayerPos;
        private float _stillSince;

        /// <summary>在场可视臆想物数量（AC6 归零核对用）。</summary>
        public int ActiveViewCount => _views.Count;

        private int AbsoluteNow => DelusionRules.AbsoluteMinute(_currentDay, _currentMinute);

        /// <summary>Unity Time.time 的换算（真实秒，单调）。</summary>
        private static float Now => Time.GetTicksMsec() / 1000f;

        public override void _Ready()
        {
            _camera = GetViewport().GetCamera3D();
            if (_camera != null)
                _baseFieldOfView = _camera.Fov;

            SyncClockFromScene();

            if (GameManager.Instance != null && GameManager.Instance.Sanity != null)
                _tier = GameManager.Instance.Sanity.CurrentTier;
        }

        private void SyncClockFromScene()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
                return;

            _currentDay = gm.CurrentDay;
            if (gm.Time != null)
                _currentMinute = gm.Time.CurrentTime;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<SanityTierChangedEvent>(OnTierChanged);
            EventBus.Subscribe<MonsterContactedEvent>(OnMonsterContact);
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<DayChangedEvent>(OnDayChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<SanityTierChangedEvent>(OnTierChanged);
            EventBus.Unsubscribe<MonsterContactedEvent>(OnMonsterContact);
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<DayChangedEvent>(OnDayChanged);

            ClearAllViews();
        }

        private void OnTimeChanged(TimeChangedEvent e) => _currentMinute = e.CurrentTime;

        private void OnDayChanged(DayChangedEvent e) => _currentDay = e.NewDay;

        private void OnTierChanged(SanityTierChangedEvent e)
        {
            SanityTier old = _tier;
            _tier = e.NewTier;

            if (e.NewTier == SanityTier.Stable)
                AtmosphereState.DelusionFogBonus = 0f;

            // 理智回升：所有臆想立即退场，不留残骸（AC6）。冷却保留——
            // 骗过你的东西不该因为回血就马上回来
            if ((int)e.NewTier < (int)old)
                ClearAllViews();
        }

        private void OnMonsterContact(MonsterContactedEvent e)
        {
            RequestSound(DelusionSound.Heartbeat, 1f);
            DistortFog(0.06f, 2.5f);
        }

        public override void _Process(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            float sanity = GameManager.Instance.Sanity != null
                ? GameManager.Instance.Sanity.Sanity
                : 100f;

            float dt = (float)delta;
            UpdateCameraDistortion(sanity, dt);
            UpdateExposureAndDispersal(dt);
            UpdateSpaceWarp(sanity, dt);
            UpdateBlurWindow();
            UpdateFakeQuestExpiry();
            TryTriggerDelusion(sanity);
            UpdateFogDecay(dt);
        }

        // ──────────────────────────────────────────────
        // 触发：候选集 → 抽一个可出现的
        // ──────────────────────────────────────────────

        private void TryTriggerDelusion(float sanity)
        {
            if (Now < _nextDelusionTime)
                return;

            float pressure = 1f - Mathf.Clamp(sanity / 100f, 0f, 1f);
            float gap = Mathf.Lerp(24f, 5f, pressure);
            _nextDelusionTime = Now + Mathf.Max(gap, GetMinGap(pressure));

            if (_tier < SanityTier.Uneasy)
                return;

            GameManager? gmNow = GameManager.Instance;
            PressureStage stage = gmNow != null && gmNow.Pressure != null
                ? gmNow.Pressure.CurrentStage
                : PressureStage.Normal;

            DelusionType? picked = PickType(stage);
            if (picked == null)
                return;

            switch (picked.Value)
            {
                case DelusionType.GhostFigure: SpawnGhostFigure(); break;
                case DelusionType.FakeDoor: SpawnFakeDoor(); break;
                case DelusionType.FakeQuest: RequestFakeQuest(); break;
                case DelusionType.FaceBlur: TriggerFaceBlur(); break;
                case DelusionType.PeripheralFog: DistortFog(0.03f, 2.5f); break;
                case DelusionType.Whisper: PlayWhisper(); break;
            }
        }

        /// <summary>
        /// 等概率抽一种此刻允许出现的臆想（档位×阶段×冷却×在场排他）。
        /// SpaceWarp 不在抽签里——它是 0-19 档的常驻状态，不是瞬时事件。
        /// 全被挡下时回落到幻听（低档轻臆想不该空窗）。
        /// </summary>
        private DelusionType? PickType(PressureStage stage)
        {
            DelusionType[] candidates =
            {
                DelusionType.Whisper, DelusionType.PeripheralFog,
                DelusionType.GhostFigure, DelusionType.FakeDoor,
                DelusionType.FakeQuest, DelusionType.FaceBlur,
            };

            var pool = new List<DelusionType>(candidates.Length);
            foreach (DelusionType type in candidates)
            {
                if (!DelusionRules.CanAppear(type, _tier, stage))
                    continue;
                if (DelusionRules.OnCooldown(CooldownUntil(type), AbsoluteNow))
                    continue;
                if (type == DelusionType.FakeQuest && _fakeQuestUp)
                    continue;
                if ((type == DelusionType.GhostFigure || type == DelusionType.FakeDoor) &&
                    IsTypeInView(type))
                    continue;
                if (type == DelusionType.FaceBlur && Now < _blurOffAt)
                    continue;

                pool.Add(type);
            }

            if (pool.Count == 0)
            {
                return DelusionRules.TierAllows(DelusionType.Whisper, _tier) &&
                       GD.Randf() < _whisperFallbackChance
                    ? DelusionType.Whisper
                    : (DelusionType?)null;
            }

            return pool[(int)GD.RandRange(0, pool.Count - 1)];
        }

        private int CooldownUntil(DelusionType type)
        {
            return _cooldownUntil.TryGetValue(type, out int until) ? until : 0;
        }

        private bool IsTypeInView(DelusionType type)
        {
            for (int i = 0; i < _views.Count; i++)
                if (_views[i].Type == type)
                    return true;
            return false;
        }

        private float GetMinGap(float pressure)
        {
            return Mathf.Lerp(_minDelusionGap, 3f, pressure);
        }

        // ──────────────────────────────────────────────
        // 生成
        // ──────────────────────────────────────────────

        private void PlayWhisper()
        {
            RequestSound(GD.Randf() < 0.5f ? DelusionSound.Whisper : DelusionSound.Heartbeat, 0.3f);
            // WO-09d：幻听同时通知观感层，主角把头转回去看一眼（第三人称下玩家看得见）。
            EventBus.Publish(new DelusionWhisperEvent());
        }

        /// <summary>
        /// 在玩家前方远处闪现一个模糊人影。带 Area 碰撞仅供凝视/触摸判定，
        /// 不阻挡移动（客观数据不变，AC1）。
        /// </summary>
        private void SpawnGhostFigure()
        {
            if (_camera == null)
                return;

            float distance = (float)GD.RandRange(9f, 16f);
            Vector3 dir = -_camera.GlobalTransform.Basis.Z; // Unity forward(+Z)→Godot 前向(-Z)
            dir.Y = 0f;
            if (dir.LengthSquared() < 0.001f)
                return;

            Vector3 position = _camera.GlobalPosition + dir.Normalized() * distance;
            position.Y = 1.4f;

            var ghost = new MeshInstance3D { Name = "DelusionFigure" };
            ghost.Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.45f };
            ghost.Position = position;
            ghost.Scale = new Vector3(0.5f, 1f, 0.5f); // 源仓 localScale (0.5,1.45,0.5) 对胶囊原型的直径/总高比例
            var mat = new StandardMaterial3D();
            mat.AlbedoColor = new Color(0.02f, 0.02f, 0.03f, 1f);
            ghost.MaterialOverride = mat;

            var gaze = new Area3D { Name = "GazeArea" }; // Unity BoxCollider(isTrigger) 等价
            gaze.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.5f, 1.45f, 0.5f) } });
            ghost.AddChild(gaze);

            var fade = new DelusionFade();
            ghost.AddChild(fade);
            fade.Begin(GameConstants.DelusionGhostLifetimeSeconds);
            AddChild(ghost);
            Track(DelusionType.GhostFigure, ghost, GameConstants.DelusionGhostLifetimeSeconds);
        }

        /// <summary>
        /// 假门：向左右墙面投射射线，在命中点贴一块深色"门洞"视觉片（离开 0.02m 防 z-fighting）。
        /// 真墙的碰撞体原样留在它身后——走上去被挡住，就是"触摸"这一路揭穿。
        /// 找不到可贴的墙就静默放弃（下一轮抽签再来，宁可不出现也不悬浮在半空）。
        /// </summary>
        private void SpawnFakeDoor()
        {
            if (_camera == null)
                return;

            Vector3 forward = _camera.GlobalTransform.Basis.Z;
            forward.Y = 0f;
            if (forward.LengthSquared() < 0.001f)
                return;

            Vector3 origin = _camera.GlobalPosition;
            float[] angles = { -55f, -35f, 35f, 55f };

            foreach (float angle in angles)
            {
                Vector3 dir = forward.Rotated(Vector3.Up, Mathf.DegToRad(angle));
                if (dir.LengthSquared() < 0.001f)
                    continue;

                var query = PhysicsRayQueryParameters3D.Create(
                    origin, origin + dir.Normalized() * 4f);
                var hit = _camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
                if (hit.Count == 0 ||
                    ((Vector3)hit["position"]).DistanceTo(origin) < 1.4f)
                    continue;

                var hitPos = (Vector3)hit["position"];
                var hitNormal = (Vector3)hit["normal"];

                var door = new MeshInstance3D { Name = "DelusionDoor" };
                door.Mesh = new QuadMesh { Size = new Vector2(1.1f, 2.2f) };
                door.GlobalPosition = hitPos + hitNormal * 0.02f + Vector3.Up * 1.1f;
                // Unity LookRotation(-normal)：QuadMesh 可见面为 +Z，令 +Z 对准墙面外法线
                door.LookAt(door.GlobalPosition - hitNormal, Vector3.Up);
                var mat = new StandardMaterial3D();
                mat.AlbedoColor = new Color(0.015f, 0.015f, 0.02f, 1f);
                door.MaterialOverride = mat;

                var gaze = new Area3D { Name = "GazeArea" };
                gaze.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.1f, 2.2f, 0.1f) } });
                door.AddChild(gaze);

                var fade = new DelusionFade();
                door.AddChild(fade);
                fade.Begin(GameConstants.DelusionFakeDoorLifetimeSeconds);
                AddChild(door);
                Track(DelusionType.FakeDoor, door, GameConstants.DelusionFakeDoorLifetimeSeconds);
                return;
            }
        }

        private void Track(DelusionType type, Node3D go, float lifetimeSeconds)
        {
            _views.Add(new View
            {
                Type = type,
                Go = go,
                DisperseAt = Now + lifetimeSeconds + 1f, // 比渐隐器略晚，防止双重销毁竞争
            });
        }

        private void RequestFakeQuest()
        {
            int index = (int)GD.RandRange(0, FakeQuestTitles.Length - 1);
            EventBus.Publish(new FakeQuestRequestedEvent(
                FakeQuestTitles[index], FakeQuestDescriptions[index]));

            _fakeQuestUp = true;
            _fakeQuestExpiresAt = AbsoluteNow + GameConstants.DelusionFakeQuestExpireGameMinutes;
            GameManager.Instance?.Sanity?.Drain(2f, "臆想任务");
        }

        private void UpdateFakeQuestExpiry()
        {
            if (!_fakeQuestUp || AbsoluteNow < _fakeQuestExpiresAt)
                return;

            _fakeQuestUp = false;
            EventBus.Publish(new FakeQuestFinishedEvent());
        }

        private void TriggerFaceBlur()
        {
            EventBus.Publish(new DelusionFaceBlurEvent(true));
            _blurOffAt = Now + GameConstants.DelusionFaceBlurSeconds;
        }

        private void UpdateBlurWindow()
        {
            if (_blurOffAt <= 0f || Now < _blurOffAt)
                return;

            _blurOffAt = 0f;
            EventBus.Publish(new DelusionFaceBlurEvent(false));
        }

        // ──────────────────────────────────────────────
        // 揭穿（凝视/触摸）与消散
        // ──────────────────────────────────────────────

        private void UpdateExposureAndDispersal(float dt)
        {
            if (_views.Count == 0)
                return;

            Node3D? player = ResolvePlayerTf();

            for (int i = _views.Count - 1; i >= 0; i--)
            {
                View view = _views[i];

                if (view.Go == null || !GodotObject.IsInstanceValid(view.Go))
                {
                    _views.RemoveAt(i);
                    continue;
                }

                if (Now >= view.DisperseAt)
                {
                    view.Go.QueueFree();
                    _views.RemoveAt(i);
                    continue;
                }

                bool exposed = false;

                // 触摸：玩家贴到臆想物跟前
                if (player != null &&
                    player.GlobalPosition.DistanceTo(view.Go.GlobalPosition) <=
                    GameConstants.DelusionExposureTouchMeters)
                    exposed = true;

                // 凝视：准星中心射线命中，连续超过阈值秒数
                if (!exposed && _camera != null)
                {
                    var query = PhysicsRayQueryParameters3D.Create(
                        _camera.GlobalPosition,
                        _camera.GlobalPosition - _camera.GlobalTransform.Basis.Z * 14f);
                    query.CollideWithAreas = true; // 臆想物只有 Area 碰撞
                    var hit = _camera.GetWorld3D().DirectSpaceState.IntersectRay(query);

                    if (hit.Count > 0)
                    {
                        Node hitCollider = (Node)hit["collider"];
                        Node? hitRoot = hitCollider.GetParent(); // Area 的父=臆想物本体
                        if (hitRoot == view.Go || hitCollider == view.Go)
                        {
                            view.Gaze += dt;
                            exposed = view.Gaze >= GameConstants.DelusionExposureGazeSeconds;
                        }
                        else
                        {
                            view.Gaze = 0f; // "重看"——移开视线就打断，正是 AC4 的验证语义
                        }
                    }
                    else
                    {
                        view.Gaze = 0f;
                    }
                }

                if (!exposed)
                    continue;

                _views.RemoveAt(i);
                view.Go.QueueFree();
                _cooldownUntil[view.Type] =
                    AbsoluteNow + GameConstants.DelusionCooldownGameMinutes;

                if (ExposeNotices.TryGetValue(view.Type, out string? notice))
                    EventBus.Publish(new NoticeEvent(notice));
            }
        }

        private static Node3D? ResolvePlayerTf()
        {
            return SpawnAnchors.ResolvePlayerTransform();
        }

        // ──────────────────────────────────────────────
        // 距离失真（0-19 档原型）与常驻清理
        // ──────────────────────────────────────────────

        private void UpdateSpaceWarp(float sanity, float dt)
        {
            if (_tier != SanityTier.Breaking)
            {
                AtmosphereState.DelusionDistanceScale = 1f;
                _stillSince = 0f;
                _lastPlayerPos = Vector3.Zero;
                return;
            }

            Node3D? player = ResolvePlayerTf();
            if (player == null)
                return;

            // 原地停留计数：几乎不动即累计，够阈值则 recover=1（显示恢复真值）
            float moved = player.GlobalPosition.DistanceTo(_lastPlayerPos);
            _stillSince = moved < 0.05f ? _stillSince + dt : 0f;
            _lastPlayerPos = player.GlobalPosition;

            float recover = Mathf.Clamp(
                _stillSince / GameConstants.DelusionWarpRecoverStillSeconds, 0f, 1f);

            AtmosphereState.DelusionDistanceScale = DelusionRules.WarpScale(
                sanity, recover, GameConstants.DelusionWarpMaxExaggeration);
        }

        /// <summary>档位回升清场：可视物全销、假任务撤下、模糊解除、失真归 1。</summary>
        private void ClearAllViews()
        {
            for (int i = 0; i < _views.Count; i++)
                if (_views[i].Go != null && GodotObject.IsInstanceValid(_views[i].Go))
                    _views[i].Go!.QueueFree();
            _views.Clear();

            if (_fakeQuestUp)
            {
                _fakeQuestUp = false;
                EventBus.Publish(new FakeQuestFinishedEvent());
            }

            if (_blurOffAt > 0f)
            {
                _blurOffAt = 0f;
                EventBus.Publish(new DelusionFaceBlurEvent(false));
            }

            AtmosphereState.DelusionDistanceScale = 1f;
            AtmosphereState.DelusionFogBonus = 0f;
        }

        // ──────────────────────────────────────────────
        // 摄像机与雾（常驻视觉，不算可揭穿对象）
        // ──────────────────────────────────────────────

        /// <summary>
        /// 低理智时摄像机持续呼吸/压迫，与理智值线性相关。
        /// </summary>
        private void UpdateCameraDistortion(float sanity, float dt)
        {
            if (_camera == null)
                _camera = GetViewport().GetCamera3D();
            if (_camera == null)
                return;

            float pressure = 1f - Mathf.Clamp(sanity / 100f, 0f, 1f);
            if (pressure < 0.25f)
            {
                if (!Mathf.IsEqualApprox(_camera.Fov, _baseFieldOfView))
                    _camera.Fov = Mathf.Lerp(_camera.Fov, _baseFieldOfView, dt * 2f);
                return;
            }

            _breathPhase += dt * _breathSpeed * (0.5f + pressure);
            float amplitude = _breathAmplitude * Mathf.InverseLerp(0.25f, 1f, pressure);
            _camera.Fov = _baseFieldOfView + Mathf.Sin(_breathPhase) * amplitude;
        }

        /// <summary>
        /// 临时提升雾气浓度，随后自行衰减回零。
        /// 只写 AtmosphereState 的臆想分量，总雾密度由 EnvironmentManager 合成。
        /// </summary>
        private void DistortFog(float amount, float seconds)
        {
            AtmosphereState.DelusionFogBonus = amount;
            _fogDecayAt = Now + seconds;
        }

        private void UpdateFogDecay(float dt)
        {
            if (AtmosphereState.DelusionFogBonus <= 0.0001f)
                return;

            if (Now < _fogDecayAt)
                return;

            AtmosphereState.DelusionFogBonus = Mathf.Lerp(
                AtmosphereState.DelusionFogBonus, 0f, dt * 1.5f);

            if (AtmosphereState.DelusionFogBonus < 0.0005f)
                AtmosphereState.DelusionFogBonus = 0f;
        }

        /// <summary>
        /// 心理音只发请求（F-0012/TD-0004）：素材、SFX 总线、音量随压抑渐强与"不跳脸"上限
        /// 全归 AudioManager 裁——臆想系统不再自持播放器/内联采样生成。
        /// </summary>
        private void RequestSound(DelusionSound sound, float baseVolume)
        {
            EventBus.Publish(new DelusionSoundRequestedEvent(sound, baseVolume));
        }
    }

    /// <summary>
    /// 臆想物的消散：缩小后自毁。Godot 注记：Unity 该组件与视觉体同物体——
    /// Godot 一节点一脚本，故挂目标节点下的子 Node、缩放其父（语义等价）。
    /// </summary>
    public partial class DelusionFade : Node
    {
        private float _duration = 3.5f;
        private float _elapsed;
        private Vector3 _startScale = Vector3.One;

        public void Begin(float duration)
        {
            _duration = Mathf.Max(0.5f, duration);
            if (GetParent() is Node3D parent)
                _startScale = parent.Scale;
        }

        public override void _Process(double delta)
        {
            if (GetParent() is not Node3D parent)
                return;

            _elapsed += (float)delta;
            float t = Mathf.Clamp(_elapsed / _duration, 0f, 1f);

            // 前段保持可见，后段快速收缩消散
            float shrink = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
            parent.Scale = _startScale * Mathf.Max(0.01f, shrink);

            if (t >= 1f)
                parent.QueueFree();
        }
    }
}
