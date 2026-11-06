using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 环境管理器（P1f A 块直迁）。合成大气状态并写入场景：雾气密度来自
    /// AtmosphereState 三方分量的总和（昼夜基线 + 压抑附加 + 臆想附加），
    /// 雾色/环境光 = 昼夜基线（DayNightLighting 写入）→ 压抑深渊色（随压抑值）的插值。
    /// 每帧平滑插值，事件到达时刷新目标值。
    ///
    /// Godot 渲染写回对应表（P1c 第 9 批注记的「环境呈现接线候 P1f」在此落地）：
    /// - RenderSettings.fog=true → Environment.FogEnabled
    /// - RenderSettings.fogDensity → Environment.FogDensity（P5 雾口径批：源仓用
    ///   Unity 内置**指数雾**（RenderSettings.fog + fogDensity，无高度雾）；Godot 的
    ///   对应物是同为指数消光的非体积雾 `FogMode.Exponential`，两者消光都按
    ///   exp(-density·距离) 计量、density 同为 1/m 消光系数，0.005/0.013 可 1:1 直写，
    ///   无换算系数。此前写进体积雾（VolumetricFog*）是量制不同且带灯光散射的另一套雾）
    /// - RenderSettings.fogColor → Environment.FogLightColor；源仓内置雾不影响天空盒，
    ///   故 FogSkyAffect=0（天空仍由 BackgroundColor 承载）
    /// - 源仓无高度雾/体积雾/灯光散射：FogHeight/FogHeightDensity 保持默认 0，
    ///   VolumetricFogEnabled 显式关闭，避免与指数雾叠成双份
    /// - RenderSettings.ambientLight → Environment.AmbientLightColor（AmbientSource.Color 模式）
    /// - RenderSettings.ambientIntensity → Environment.AmbientLightEnergy
    /// - 水面 UV 滚动（E1）→ StandardMaterial3D.Uv1Offset（直接写 GeometryKit 的共享
    ///   运行期材质；Godot 侧无资产文件可脏写，若 Duplicate 反而脱离 AUD-541 共享身份）
    /// </summary>
    public partial class EnvironmentManager : Node
    {
        [ExportGroup("雾气")]
        [Export] private Color _abyssFogColor = new Color(0.2f, 0.1f, 0.15f, 1f);
        [Export(PropertyHint.None, "压抑值100时附加的雾密度")]
        private float _maxPressureFogBonus = 0.13f;

        [ExportGroup("环境光")]
        [Export] private float _normalAmbientIntensity = 1f;
        [Export] private float _abyssAmbientIntensity = 0.3f;
        [Export] private Color _abyssAmbientColor = new Color(0.3f, 0.15f, 0.2f, 1f);
        [Export(PropertyHint.None, "环境参数的平滑插值速度")]
        private float _lerpSpeed = 0.5f;

        [ExportGroup("湖面（E1）")]
        [Export(PropertyHint.None, "水面物体的名字关键字（搭建侧 WaterSurface）；留空则不动水面")]
        private string _waterNameContains = "WaterSurface";

        private float _currentPressureRatio;
        private WorldEnvironment? _worldEnv;
        private MeshInstance3D? _waterMesh;
        private StandardMaterial3D? _waterMaterial;

        public override void _EnterTree()
        {
            EventBus.Subscribe<PressureValueChangedEvent>(OnPressureValueChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PressureValueChangedEvent>(OnPressureValueChanged);
        }

        public override void _Ready()
        {
            // WorldEnvironment 查找：场景树递归第一个（DayNightLighting.CollectSun 同款树查先例）
            _worldEnv = FindDescendantByType<WorldEnvironment>(GetTree().Root);

            if (GameManager.Instance != null && GameManager.Instance.Pressure != null)
                _currentPressureRatio = GameManager.Instance.Pressure.PressureValue / GameConstants.MaxPressure;

            SetupWaterSurface();
        }

        /// <summary>
        /// 找到水面渲染器并取得其材质（E1 湖面动效的驱动对象）。
        /// 找不到或材质没贴图（spike 场景无水面）就安静放弃——滚动动画是锦上添花，
        /// 不值得为此打 Error 刷屏（源仓同语义）。
        /// 注意：GeometryKit 把材质挂在 MaterialOverride（不是 surface material），
        /// 旧实现只查 SurfaceGetMaterial 导致滚动从未生效（且即使挂 surface 也会被
        /// MaterialOverride 遮住）。这里直接写**共享**材质实例：Godot 材质是运行期
        /// 缓存对象、无资产回写风险；若 Duplicate 并挂回 MaterialOverride 反而会让
        /// AUD-541 的"共享材质身份"判据失败。
        /// </summary>
        private void SetupWaterSurface()
        {
            if (string.IsNullOrEmpty(_waterNameContains))
                return;

            _waterMesh = FindWaterMeshRecursive(GetTree().Root);
            if (_waterMesh == null)
                return;

            _waterMaterial = _waterMesh.MaterialOverride as StandardMaterial3D;
            if (_waterMaterial == null)
                _waterMaterial = _waterMesh.Mesh.SurfaceGetMaterial(0) as StandardMaterial3D;

            if (_waterMaterial == null || _waterMaterial.AlbedoTexture == null)
                _waterMesh = null; // 材质没贴图（旧场景没重跑 Setup）——安静放弃
        }

        private MeshInstance3D? FindWaterMeshRecursive(Node node)
        {
            if (node is MeshInstance3D mesh && node.Name.ToString().Contains(_waterNameContains))
                return mesh;

            foreach (var child in node.GetChildren())
            {
                if (child is Node n && FindWaterMeshRecursive(n) is MeshInstance3D found)
                    return found;
            }
            return null;
        }

        /// <summary>
        /// 缓慢滚动水面 UV（E1）。速度锁 GameConstants.WaterScrollUVPerSecond
        /// （0.012 贴图块/秒 ≈ 4.8cm/秒，慢到"不明显但盯着看会发现它在动"，
        /// 与湖是背景而非主角的定位一致）。
        /// </summary>
        private void ScrollWaterSurface(double delta)
        {
            if (_waterMaterial == null)
                return;

            // Godot 4 的 Uv1Offset 是 Vector3（三轴偏移）；源仓 mainTextureOffset 是 Vector2
            // ——Z 分量保持 0，XY 承载源仓语义
            Vector3 offset = _waterMaterial.Uv1Offset;
            float drift = GameConstants.WaterScrollUVPerSecond * (float)delta;
            _waterMaterial.Uv1Offset = new Vector3(offset.X + drift * 0.35f, offset.Y + drift, offset.Z);
        }

        private void OnPressureValueChanged(PressureValueChangedEvent e)
        {
            _currentPressureRatio = e.NewValue / GameConstants.MaxPressure;
        }

        public override void _Process(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            ScrollWaterSurface(delta);

            if (_worldEnv == null || _worldEnv.Environment == null)
                return;

            // 压抑值只写自己的分量；总雾密度由三个分量合成
            AtmosphereState.PressureFogBonus =
                Mathf.Lerp(0f, _maxPressureFogBonus, _currentPressureRatio);

            var env = _worldEnv.Environment;
            float fogDensity = AtmosphereState.TotalFog;
            // 源仓 RenderSettings.fog（Unity 内置指数雾）→ Godot 非体积指数雾：
            // 同为 exp(-density·距离) 消光、density 同为 1/m，直接 1:1 写回。
            // FogMode 不在此逐帧写：Godot 4.7 的 FogMode setter 会把 FogDensity 重置为
            // 1.0（实测），而新建 Environment 的默认模式本就是 Exponential（源仓同档），
            // 故只在 P1a 断言里守住模式，不重复赋值。
            env.FogEnabled = true;
            env.FogDensity = Mathf.Lerp(
                env.FogDensity, fogDensity, (float)delta * 2f);
            // 源仓内置雾不作用于天空盒：SkyAffect 置 0，天空仍由 BackgroundColor 承载；
            // 体积雾在源仓无对应物，显式关闭避免双份雾叠加。
            env.FogSkyAffect = 0f;
            env.VolumetricFogEnabled = false;
            // 雾色/环境光的"正常"端从昼夜基线取（美术 B 期）：
            // 夜里是蓝黑而不是恒定灰白，压抑值仍朝深渊色拉
            env.FogLightColor = AtmosphereState.BaselineFogColor.Lerp(
                _abyssFogColor, _currentPressureRatio);

            env.AmbientLightColor = AtmosphereState.BaselineAmbientColor.Lerp(
                _abyssAmbientColor, _currentPressureRatio);
            env.AmbientLightEnergy = Mathf.Lerp(
                _normalAmbientIntensity, _abyssAmbientIntensity, _currentPressureRatio);
        }

        private static T? FindDescendantByType<T>(Node root) where T : Node
        {
            if (root is T match)
                return match;
            foreach (var child in root.GetChildren())
            {
                if (child is Node n && FindDescendantByType<T>(n) is T found)
                    return found;
            }
            return null;
        }
    }
}
