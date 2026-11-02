using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 手电筒电池/开关状态机（P1b 第 8 批，自 Unity Flashlight 抽出的纯逻辑层，
    /// P1a PressureCalculator 先例）。电量结算、开关判定、事件发布时点
    /// 逐字对齐源仓 Update/Toggle/ApplySave/AddBattery；
    /// SpotLight3D 表现操控与 Perlin 闪烁噪声留在 Node 层
    /// （FastNoiseLite 为引擎对象，无法进引擎外 xUnit 宿主）。
    /// xUnit 直测见 tests/FlashlightCalculatorTests.cs。
    /// Mathf.Clamp/Min 语义与 Unity 一致；Approximately→IsEqualApprox 无涉及
    /// （电池事件为无条件发布，逐字保留）。
    /// 边缘注记：源仓在「无光源组件且已耗尽」时 Toggle 因 null 检查不翻转 _isOn，
    /// 每帧重复发 (0,0,true)——属游离无相机场景的病态边缘（生产路径 Player 必有相机）；
    /// Godot 版耗尽统一在 Calculator 内翻转，语义取生产路径等价。
    /// </summary>
    public class FlashlightCalculator
    {
        public bool IsOn => _isOn;
        public float Battery => _battery;

        private float _battery;
        private bool _isOn;

        public FlashlightCalculator(float initialBattery)
        {
            _battery = initialBattery;
        }

        /// <summary>
        /// 每帧电量结算（对应源仓 Update 的电池段，须 _isOn 才调）。
        /// 耗尽时电量归零、自动关灯：先发 (old,0,true)，再经 Toggle 发 (battery,battery,false)，
        /// 与源仓“耗尽自动关闭”的双重事件序列逐字一致。
        /// </summary>
        public void Tick(float deltaTime, float drainPerGameMinute)
        {
            float oldBattery = _battery;
            _battery -= drainPerGameMinute * deltaTime;

            if (_battery <= 0f)
            {
                _battery = 0f;
                EventBus.Publish(new BatteryChangedEvent(oldBattery, 0f, true));
                Toggle();
                return;
            }

            EventBus.Publish(new BatteryChangedEvent(oldBattery, _battery, true));
        }

        /// <summary>
        /// 开关（对应源仓 Toggle 的状态段；_spotLight 存在性检查留在 Node 层，
        /// 源仓在无光源时 Toggle 完全无操作含事件）。
        /// 无电不可开启。
        /// </summary>
        public void Toggle()
        {
            // 无电不可开启
            if (!_isOn && _battery <= 0f)
                return;

            _isOn = !_isOn;
            EventBus.Publish(new BatteryChangedEvent(_battery, _battery, _isOn));
        }

        /// <summary>拾取电池补充，封顶 100（对应源仓 AddBattery）。</summary>
        public void AddBattery(float amount)
        {
            float oldBattery = _battery;
            _battery = Mathf.Min(100f, _battery + amount);
            EventBus.Publish(new BatteryChangedEvent(oldBattery, _battery, _isOn));
        }

        /// <summary>
        /// 读档用：恢复电量与开关。存档说开着但电已耗尽时以电量为准（不还原成不可用的状态）。
        /// </summary>
        public void ApplySave(float battery, bool wantOn)
        {
            _battery = Mathf.Clamp(battery, 0f, 100f);
            _isOn = wantOn && _battery > 0f;

            EventBus.Publish(new BatteryChangedEvent(_battery, _battery, _isOn));
        }

        /// <summary>
        /// 低电闪烁烈度（对应源仓 UpdateFlicker 的 severity 段）：
        /// 电量高于阈值不闪（severity=0），越接近 0 越剧烈（→1）。
        /// Node 层据此调制噪声频率与强度下限。
        /// </summary>
        public static float FlickerSeverity(float battery, float flickerThreshold)
        {
            if (battery > flickerThreshold)
                return 0f;

            return 1f - Mathf.InverseLerp(0f, flickerThreshold, battery);
        }
    }
}
