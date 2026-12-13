using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 音频管理（F-0012，偿还 TD-0004，P1f 余项第 23 批直迁）。总线结构按 TechArch §7：
    /// Master/Ambience/SFX——实现为代码总线（阶段增益表 + _Process 平滑插值），
    /// 事件语义与 TechArch 一致：压抑阶段变化 → 总线增益 ≈2s 平滑劣化；
    /// 昼夜时段 → 环境底噪换带（淡出再换防硬切）。
    ///
    /// 职责边界：臆想系统（Pressure）只发 DelusionSoundRequestedEvent，素材与"该多响"
    /// 归本类（心理音音量上限压在环境声可盖过的水平，不跳脸）；读档后（ApplySaveEvent）
    /// 立刻按新时刻重挑底噪、重取阶段目标——不残留上一档音景。
    ///
    /// Godot 迁移注记（第 23 批）：
    /// - AudioSource×2 → AudioStreamPlayer×2（AmbSource/SfxSource 子节点）；
    ///   素材 AudioClip → AudioStream——**素材槽本批留空**（不引资源纪律），
    ///   Bind 一处共 Setup/测试写入口，素材候 P2 资产批接入（PlaySfx 空素材走
    ///   源仓同款安静回退，事件流与总线语义先行落地）
    /// - AudioSource.volume 线性 0..1 → AudioStreamPlayer.VolumeDb（Godot 侧
    ///   Mathf.LinearToDb 标准换算；0 线性写 -60dB 引擎静音下限，非发明值）
    /// - 环境底噪 loop：Unity 播放器级开关 → Godot 循环语义随**素材导入的 loop
    ///   标志**（播放器无开关），素材接入时于导入设置对齐（注记）
    /// - 淡出换带 Coroutine → async Task + 物理帧等待（_ambFading 让位标记同款）
    /// - 源仓 SceneSetupProbe.HasAudio 探针不迁移（P1a 第 2 批先例注记）
    /// - 订阅/建源同在 _Ready（源 Awake 建源 + OnEnable 订阅的合并；退订 _ExitTree）
    /// </summary>
    public partial class AudioManager : Node
    {
        private AudioStreamPlayer _ambSource = null!;
        private AudioStreamPlayer _sfxSource = null!;

        // 素材槽（F-0012 Bind 写入口；本批留空——素材候 P2 资产批）
        private AudioStream? _ambDay;
        private AudioStream? _ambNight;
        private AudioStream? _sfxConfirm;
        private AudioStream? _sfxNotify;
        private AudioStream? _sfxQuest;
        private AudioStream? _sfxPickup;
        private AudioStream? _sfxHeartbeat;
        private AudioStream? _sfxWhisper;
        // CTL-02 脚步层
        private AudioStream? _sfxStep;
        private AudioStream? _sfxStepRun;
        private AudioStream? _sfxJump;
        private AudioStream? _sfxLand;

        [Export(PropertyHint.None, "总线增益平滑速率（每秒趋近比例）")]
        private float _gainLerpSpeed = 2.5f;

        private PressureStage _stage = PressureStage.Normal;
        private bool _muted;

        // 淡出换带进行中标记：_Process 在此期间不得覆盖环境音量，
        // 否则淡出永远走不到 0、带也换不了（源仓 PlayMode 红灯抓到的真 bug，语义直译）
        private bool _ambFading;
        private bool _fadeRunning;

        private float _ambGainCurrent = 0.9f;
        private float _ambGainTarget = 0.9f;
        private float _sfxGainCurrent = 0.85f;
        private float _sfxGainTarget = 0.85f;
        private float _masterGain = 1f;

        public override void _Ready()
        {
            // 源仓 Awake：双播放器（环境 loop / SFX 单发）
            _ambSource = new AudioStreamPlayer { Name = "AmbSource" };
            _sfxSource = new AudioStreamPlayer { Name = "SfxSource" };
            AudioSettings.EnsureBuses();
            _ambSource.Bus = AudioSettings.MusicBus;
            _sfxSource.Bus = AudioSettings.SfxBus;
            AudioSettings.Apply();
            AddChild(_ambSource);
            AddChild(_sfxSource);

            // 源仓 Start：初始阶段立即写入
            GameManager? gm = GameManager.Instance;
            if (gm != null && gm.Pressure != null)
                _stage = gm.Pressure.CurrentStage;

            ApplyStage(_stage, immediate: true);
            ApplyAmbientForNow(immediate: true);

            // 源仓 OnEnable 订阅集（_Ready 合并注记）
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Subscribe<PressureStageChangedEvent>(OnStageChanged);
            EventBus.Subscribe<NoticeEvent>(OnNotice);
            EventBus.Subscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<InteractionPerformedEvent>(OnInteractionPerformed);
            EventBus.Subscribe<DelusionSoundRequestedEvent>(OnDelusionSoundRequested);
            EventBus.Subscribe<AudioMuteToggledEvent>(OnMuteToggled);
            EventBus.Subscribe<FootstepEvent>(OnFootstep);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            EventBus.Unsubscribe<PressureStageChangedEvent>(OnStageChanged);
            EventBus.Unsubscribe<NoticeEvent>(OnNotice);
            EventBus.Unsubscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<InteractionPerformedEvent>(OnInteractionPerformed);
            EventBus.Unsubscribe<DelusionSoundRequestedEvent>(OnDelusionSoundRequested);
            EventBus.Unsubscribe<AudioMuteToggledEvent>(OnMuteToggled);
            EventBus.Unsubscribe<FootstepEvent>(OnFootstep);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        /// <summary>
        /// 素材绑定（F-0012）：Setup 与测试共用这一处公开写入口（BindCatalog 同族做法）。
        /// 传 null 的槽位保持现值。素材候 P2 资产批——本批全空走安静回退。
        /// </summary>
        public void Bind(AudioStream? ambDay, AudioStream? ambNight,
            AudioStream? sfxConfirm, AudioStream? sfxNotify, AudioStream? sfxQuest,
            AudioStream? sfxPickup, AudioStream? sfxHeartbeat, AudioStream? sfxWhisper,
            AudioStream? sfxStep = null, AudioStream? sfxStepRun = null,
            AudioStream? sfxJump = null, AudioStream? sfxLand = null)
        {
            if (ambDay != null) _ambDay = ambDay;
            if (ambNight != null) _ambNight = ambNight;
            if (sfxConfirm != null) _sfxConfirm = sfxConfirm;
            if (sfxNotify != null) _sfxNotify = sfxNotify;
            if (sfxQuest != null) _sfxQuest = sfxQuest;
            if (sfxPickup != null) _sfxPickup = sfxPickup;
            if (sfxHeartbeat != null) _sfxHeartbeat = sfxHeartbeat;
            if (sfxWhisper != null) _sfxWhisper = sfxWhisper;
            if (sfxStep != null) _sfxStep = sfxStep;
            if (sfxStepRun != null) _sfxStepRun = sfxStepRun;
            if (sfxJump != null) _sfxJump = sfxJump;
            if (sfxLand != null) _sfxLand = sfxLand;
        }

        /// <summary>
        /// 按槽位 id 取当前绑定的素材（审计/诊断读口；播放路径仍走私有字段，
        /// 不在这里做任何播放语义）。
        /// </summary>
        public AudioStream? GetClip(string id)
        {
            return id switch
            {
                "AmbDay" => _ambDay,
                "AmbNight" => _ambNight,
                "SfxConfirm" => _sfxConfirm,
                "SfxNotify" => _sfxNotify,
                "SfxQuest" => _sfxQuest,
                "SfxPickup" => _sfxPickup,
                "SfxHeartbeat" => _sfxHeartbeat,
                "SfxWhisper" => _sfxWhisper,
                "SfxStep" => _sfxStep,
                "SfxStepRun" => _sfxStepRun,
                "SfxJump" => _sfxJump,
                "SfxLand" => _sfxLand,
                _ => null,
            };
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e) => ApplyAmbientForNow(immediate: false);

        private void OnStageChanged(PressureStageChangedEvent e)
        {
            _stage = e.NewStage;
            _ambGainTarget = AudioRules.AmbienceGain(_stage);
            _sfxGainTarget = AudioRules.SfxGain(_stage);
        }

        private void OnNotice(NoticeEvent e) => PlaySfx(_sfxNotify, 0.9f);

        private void OnQuestStarted(QuestStartedEvent e)
        {
            // 假任务也响——臆想就是要连"叮"都骗过玩家（其"不真实感"由 UI 偏色与自动撤下承担）
            PlaySfx(_sfxQuest, 0.8f);
        }

        private void OnInventoryChanged(InventoryChangedEvent e) => PlaySfx(_sfxPickup, 0.9f);

        /// <summary>CTL-02：脚步层按档位选素材；跑/蹲用轻微变调区分，避免同一条听感重复。</summary>
        private void OnFootstep(FootstepEvent e)
        {
            AudioStream? clip = e.Kind switch
            {
                FootstepKind.Walk => _sfxStep,
                FootstepKind.Run => _sfxStepRun ?? _sfxStep,
                FootstepKind.Crouch => _sfxStep,
                FootstepKind.Jump => _sfxJump,
                FootstepKind.Land => _sfxLand,
                _ => _sfxStep,
            };

            float pitch = e.Kind switch
            {
                FootstepKind.Crouch => 0.88f,
                FootstepKind.Run => 1.07f,
                FootstepKind.Jump => 1.03f,
                FootstepKind.Land => 0.93f,
                _ => 1f,
            };

            PlaySfx(clip, e.Volume, pitch);
        }

        private void OnInteractionPerformed(InteractionPerformedEvent e) => PlaySfx(_sfxConfirm, 0.8f);

        /// <summary>
        /// 心理音定位（AC3）：压低、随阶段渐强、可被环境声盖过——增益上限在 AudioRules，
        /// 事件音量（臆想系统的强度意图）只做乘数。
        /// </summary>
        private void OnDelusionSoundRequested(DelusionSoundRequestedEvent e)
        {
            AudioStream? clip = e.Sound == DelusionSound.Heartbeat ? _sfxHeartbeat : _sfxWhisper;
            float vol = Mathf.Min(e.Volume, 1f) * AudioRules.DelusionGain(_stage);
            PlaySfx(clip, vol);
        }

        private void OnMuteToggled(AudioMuteToggledEvent e)
        {
            _muted = e.Muted;
            _masterGain = e.Muted ? 0f : 1f;

            // 无条件立即写。只"停止覆盖"的话底噪会停在静音前的音量上——
            // "静音其实没静音"是源仓 PlayMode 测试抓到的真 bug
            if (!_ambFading)
                WriteAmbVolume();
        }

        // ──────────────────────────────────────────────
        // 总线与底噪
        // ──────────────────────────────────────────────

        private void ApplyStage(PressureStage stage, bool immediate)
        {
            _ambGainTarget = AudioRules.AmbienceGain(stage);
            _sfxGainTarget = AudioRules.SfxGain(stage);

            if (immediate)
            {
                _ambGainCurrent = _ambGainTarget;
                _sfxGainCurrent = _sfxGainTarget;
                if (!_muted && !_ambFading)
                    WriteAmbVolume();
            }
        }

        /// <summary>读档后音景跟着新时刻/新阶段走，不残留上一档。</summary>
        private void OnApplySave(ApplySaveEvent e)
        {
            GameManager? gm = GameManager.Instance;
            if (gm != null && gm.Pressure != null)
            {
                _stage = gm.Pressure.CurrentStage;
                _ambGainTarget = AudioRules.AmbienceGain(_stage);
                _sfxGainTarget = AudioRules.SfxGain(_stage);
                _ambGainCurrent = _ambGainTarget;
                _sfxGainCurrent = _sfxGainTarget;
            }

            ApplyAmbientForNow(immediate: true);
        }

        private void ApplyAmbientForNow(bool immediate)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return;

            // 时段与分钟双源取一：周末作息偏移时读真实分钟最稳
            bool night = AudioRules.IsNightForAmbience(gm.Time.CurrentTime);
            AudioStream? target = night ? _ambNight : _ambDay;
            if (target == null || target == _ambSource.Stream)
                return; // 素材槽空（本批常态）或无需换带——源仓同款安静回退

            if (immediate)
            {
                CancelFade();
                _ambSource.Stream = target;
                WriteAmbVolume();
                _ambSource.Play();
                return;
            }

            // 非紧急切换先淡出再换，避免底噪硬切爆音。
            // 淡出期间 _Process 让位（_ambFading），否则渐变永远被增益值覆盖回去
            CancelFade();
            _ambFading = true;
            _fadeRunning = true;
            _ = SwapAmbientFade(target);
        }

        private void CancelFade()
        {
            _fadeRunning = false; // 源仓 StopCoroutine 的协程终止等价（循环标记撤销）
            _ambFading = false;
        }

        private async Task SwapAmbientFade(AudioStream target)
        {
            while (_fadeRunning && IsInstanceValid(_ambSource)
                  && _ambSource.VolumeDb > Mathf.LinearToDb(0.02f))
            {
                // 源仓 MoveTowards(volume, 0, dt*1.5) 的 db 域等价步进
                _ambSource.VolumeDb = Mathf.MoveToward(
                    _ambSource.VolumeDb, -60f, (float)GetProcessDeltaTime() * 1.5f);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }

            if (!_fadeRunning)
                return; // 换带被取消（immediate 路径接管）

            _ambSource.Stream = target;
            WriteAmbVolume();
            _ambSource.Play();
            _ambFading = false;
        }

        private void PlaySfx(AudioStream? clip, float volume01, float pitch = 1f)
        {
            if (clip == null || volume01 <= 0.001f)
                return; // 素材槽空走安静回退（源仓同款）

            _sfxSource.Stream = clip;
            _sfxSource.PitchScale = pitch;
            _sfxSource.VolumeDb = LinearToDb(volume01 * _sfxGainCurrent * _masterGain);
            _sfxSource.Play();
        }

        /// <summary>环境总线写音量：线性 0..1 → dB（0 写 -60 引擎静音下限）。</summary>
        private void WriteAmbVolume()
        {
            _ambSource.VolumeDb = LinearToDb(_ambGainCurrent * _masterGain);
        }

        private static float LinearToDb(float linear)
        {
            return linear <= 0.0001f ? -60f : Mathf.LinearToDb(linear);
        }

        public override void _Process(double delta)
        {
            // 总线增益平滑：目标由阶段表给出，≈2s 到位
            float k = (float)delta * _gainLerpSpeed;
            _ambGainCurrent = Mathf.MoveToward(_ambGainCurrent, _ambGainTarget, k * 0.5f);
            _sfxGainCurrent = Mathf.MoveToward(_sfxGainCurrent, _sfxGainTarget, k * 0.5f);

            if (!_muted && !_ambFading)
                WriteAmbVolume();
        }
    }
}
