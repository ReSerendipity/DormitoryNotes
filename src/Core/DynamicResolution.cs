using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 移动端动态 3D 分辨率（2026-12-02）。
    ///
    /// 背景：真机 RMX5010 在 21:00 教学楼正立面（84 樘亮窗 + 46 盏局部灯）只有 33.7–36.3 fps，
    /// 同一存档位置 19:00 是 52.9 fps、贴墙的图书馆夜间 53.2 fps——瓶颈是「视锥内亮窗/灯数量」
    /// 带来的 fill，不是几何、也不是「夜间」本身（见 FINAL §九·7 的日夜 A/B）。
    /// 方案：保留 Spill/路灯的美术口径，只调 3D 缩放 0.90→0.60；HUD/UI 在 CanvasLayer 上，
    /// 不受 Scaling3D 影响。桌面端与 headless 整段 inert——PC 的 0.9 + FSR1 基线与五门禁都不动。
    ///
    /// 信号：优先 Viewport.MeasuredRenderTimeGpu（Vulkan timestamp，绕开 vsync 上限）；
    /// 取不到（0）时退回帧距。降档阈值 17.5 ms / 20.5 ms，升档阈值 13.0 ms / 17.2 ms，
    /// 中间留 4.5 ms 死区，避免 0.9↔0.85 来回跳。
    /// </summary>
    public partial class DynamicResolution : Node
    {
        public const float MinScale = 0.60f;
        public const float MaxScale = 0.90f;
        public const float GpuDownMs = 17.5f;
        public const float GpuUpMs = 13.0f;
        public const float FrameDownMs = 20.5f;
        public const float FrameUpMs = 17.2f;
        // 升降档速率：降档要快（画质先让位）、升档要慢（别在阈值附近来回跳）。
        // 这几个以前散在 _Process 里当魔法数，P2-2 起提成常量，AUD-561 逐项钉值，
        // 调参必须同时改审计里的期望值——否则改坏了没人拦。
        public const float DownStep = 0.05f;
        public const float DownCooldownSec = 0.35f;
        public const float UpStableGpuSec = 4f;
        public const float UpStableFrameSec = 10f;
        public const float UpStepGpu = 0.10f;
        public const float UpStepFrame = 0.05f;

        private float _scale = MaxScale;
        private float _emaGpu = 16.7f;
        private float _emaFrame = 16.7f;
        private float _cooldown;
        private float _stable;
        private float _report;
        private bool _gpuValid;
        private Rid _vpRid;

        public float CurrentScale => _scale;
        public bool GpuSignalValid => _gpuValid;

        public override void _Ready()
        {
            if (!OS.HasFeature("mobile"))
            {
                SetProcess(false);
                return;
            }

            Viewport vp = GetViewport();
            // FSR1 在 Forward Mobile 不可用（真机 logcat 有 warning），显式退双线性。
            vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            vp.Scaling3DScale = _scale;
            // GPU 帧时（Vulkan timestamp）要显式开；开不出来时 Read 返回 0，退回帧距。
            _vpRid = vp.GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(_vpRid, true);
            GD.Print($"[DRS] on base={_scale:F2} viewport={vp.GetVisibleRect().Size}");
        }

        public override void _Process(double delta)
        {
            float frameMs = (float)delta * 1000f;
            _emaFrame = Mathf.Lerp(_emaFrame, frameMs, 0.08f);

            float gpuMs = (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(_vpRid);
            _gpuValid = gpuMs > 0.01f;
            if (_gpuValid)
                _emaGpu = Mathf.Lerp(_emaGpu, gpuMs, 0.08f);

            Viewport vp = GetViewport();
            float signal = _gpuValid ? _emaGpu : _emaFrame;
            float down = _gpuValid ? GpuDownMs : FrameDownMs;
            float up = _gpuValid ? GpuUpMs : FrameUpMs;

            _cooldown -= frameMs / 1000f;
            _report -= frameMs / 1000f;
            if (_report <= 0f)
            {
                GD.Print($"[DRS] state scale={_scale:F2} frame={_emaFrame:F1}ms " +
                         $"gpu={(_gpuValid ? _emaGpu.ToString("F1") + "ms" : "n/a")}");
                _report = 5f;
            }

            if (_cooldown > 0f)
                return;

            if (signal > down && _scale > MinScale + 0.001f)
            {
                _scale = Mathf.Max(MinScale, _scale - DownStep);
                Apply(vp, "down", signal);
                _cooldown = DownCooldownSec;
                _stable = 0f;
            }
            else if (signal < up)
            {
                _stable += frameMs / 1000f;
                // 升档比降档慢，但别慢到"读档后先糊 40 秒"：GPU 信号可信时 4 s 一档、步长 0.10；
                // 退回帧距时信号分辨率只有 16.7/33.3 两档，容易误判，故 10 s 一档、步长 0.05。
                float need = _gpuValid ? UpStableGpuSec : UpStableFrameSec;
                float step = _gpuValid ? UpStepGpu : UpStepFrame;
                if (_stable > need && _scale < MaxScale - 0.001f)
                {
                    _scale = Mathf.Min(MaxScale, _scale + step);
                    Apply(vp, "up", signal);
                    _stable = 0f;
                    _cooldown = 1f;
                }
            }
            else
            {
                _stable = 0f;
            }
        }

        private void Apply(Viewport vp, string why, float signal)
        {
            vp.Scaling3DScale = _scale;
            GD.Print($"[DRS] {why} scale={_scale:F2} signal={signal:F1}ms gpu={(_gpuValid ? 1 : 0)}");
        }
    }
}
