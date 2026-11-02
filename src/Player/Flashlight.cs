using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 手电筒。F 键开关，消耗电池；低电量闪烁；在探索点可拾取电池补充。
    /// 光源挂在摄像机下，跟随视角。
    ///
    /// Godot 迁移注记（P1b 第 8 批）：MonoBehaviour→Node；电池/开关状态机在
    /// FlashlightCalculator（纯逻辑层，xUnit 直测），本类保留按键采样、
    /// SpotLight3D 表现操控与存档通路。
    /// Unity Light（Spot）→SpotLight3D：range(距离)→SpotRange(距离)、
    /// spotAngle(度)→SpotAngle(度)、intensity→LightEnergy、color→LightColor、
    /// enabled→Visible（Godot 4.7 属性名 SpotRange 即源仓语义的 range，与 SpotAngle 各司其职）；
    /// GetComponentInChildren&lt;Camera&gt; 在「同物体多组件」模型下从自身物体找子级，
    /// Godot 等价为从父节点（Player 根）向下找 Camera3D（本类挂 Player 根下）。
    /// Unity Update→_Process；Time.deltaTime→delta 参数。
    /// 闪烁噪声：Unity Mathf.PerlinNoise 无 Godot 直接对应，适配为 FastNoiseLite
    /// （Perlin 型、固定种子）GetNoise1D，-1..1 映射 0..1；时间倍率（8+severity*20）
    /// 与强度区间（0.25..1）逐字保留——两引擎 Perlin 实现不逐位一致，闪烁属表现层，
    /// 语义等价（低电随机闪烁、电量越低频率越高强度越暗）。
    /// E/F 键沿检测：headless 无真实输入，物理键读取+上帧状态对比实现 GetKeyDown
    /// 等价沿语义；自检经 Toggle()/公共方法直驱。
    /// </summary>
    public partial class Flashlight : Node
    {
        [Export] private Key _toggleKey = Key.F;

        [Export] private float _range = 18f;
        [Export] private float _spotAngle = 62f;
        [Export] private float _intensity = 2.2f;

        /// <summary>每游戏分钟消耗（时间流速1:1时即每秒）。</summary>
        [Export] private float _drainPerGameMinute = 1.2f;
        /// <summary>低于此电量开始闪烁。</summary>
        [Export] private float _flickerThreshold = 20f;
        /// <summary>单格电池补充的电量。</summary>
        [Export] private float _batteryPickupAmount = 50f;

        private FlashlightCalculator _calc = null!;
        private SpotLight3D? _spotLight;
        private FastNoiseLite _noise = null!;
        private bool _toggleKeyWasPressed;

        public bool IsOn => _calc.IsOn;
        public float Battery => _calc.Battery;

        public override void _Ready()
        {
            _calc = new FlashlightCalculator(100f);
            _noise = new FastNoiseLite
            {
                NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin,
                Seed = 0,
            };

            if (FindPlayerCamera() is Camera3D camera)
            {
                var light = new SpotLight3D { Name = "FlashlightLight" };
                camera.AddChild(light);
                light.Position = new Vector3(0.15f, -0.12f, 0.25f);

                light.SpotRange = _range;   // 光锥最大距离（Unity Light.range；Godot 4.7 属性名 SpotRange）
                light.SpotAngle = _spotAngle; // 光锥角度（Unity Light.spotAngle）
                light.LightEnergy = 0f;
                light.LightColor = new Color(1f, 0.96f, 0.86f);
                light.Visible = false;
                _spotLight = light;
            }
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004）
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            e.Data.BatteryValue = _calc.Battery;
            e.Data.FlashlightOn = _calc.IsOn;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            if (e.Data != null)
                ApplySave(e.Data.BatteryValue, e.Data.FlashlightOn);
        }

        /// <summary>
        /// 读档用：恢复电量与开关。存档说开着但电已耗尽时以电量为准（不还原成不可用的状态）。
        /// </summary>
        public void ApplySave(float battery, bool wantOn)
        {
            _calc.ApplySave(battery, wantOn);
            SyncLight();
        }

        public override void _Process(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            // F 键沿检测（Unity GetKeyDown 等价：按下沿）
            bool pressed = Input.IsPhysicalKeyPressed(_toggleKey);
            if (pressed && !_toggleKeyWasPressed)
                Toggle();
            _toggleKeyWasPressed = pressed;

            if (!_calc.IsOn)
                return;

            // 电池消耗
            _calc.Tick((float)delta, _drainPerGameMinute);
            SyncLight();

            UpdateFlicker();
        }

        public void Toggle()
        {
            if (_spotLight == null)
                return;

            _calc.Toggle();
            SyncLight();
        }

        private void SyncLight()
        {
            if (_spotLight == null)
                return;

            _spotLight.Visible = _calc.IsOn;
            _spotLight.LightEnergy = _calc.IsOn ? _intensity : 0f;
        }

        private void UpdateFlicker()
        {
            if (_spotLight == null || !_calc.IsOn)
                return;

            float severity = FlashlightCalculator.FlickerSeverity(_calc.Battery, _flickerThreshold);
            if (severity <= 0f)
            {
                _spotLight.LightEnergy = _intensity;
                return;
            }

            // 低电量：随机闪烁，电量越低越剧烈
            // Unity: Mathf.PerlinNoise(Time.time * (8 + severity*20), 0) → Godot FastNoiseLite 映射 0..1
            float time = Time.GetTicksMsec() / 1000f;
            float noise01 = _noise.GetNoise1D(time * (8f + severity * 20f)) * 0.5f + 0.5f;
            _spotLight.LightEnergy = Mathf.Lerp(_intensity * 0.25f, _intensity, noise01);
        }

        /// <summary>
        /// 拾取电池时调用。
        /// </summary>
        public void AddBattery(float amount)
        {
            _calc.AddBattery(amount);
            SyncLight();
        }

        public float GetBatteryPickupAmount()
        {
            return _batteryPickupAmount;
        }

        /// <summary>
        /// 从父节点（Player 根）向下找玩家相机（Unity GetComponentInChildren 等价，注记见类头）。
        /// </summary>
        private Camera3D? FindPlayerCamera()
        {
            Node? root = GetParent();
            return root == null ? null : FindDescendantCamera(root);
        }

        private static Camera3D? FindDescendantCamera(Node node)
        {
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
