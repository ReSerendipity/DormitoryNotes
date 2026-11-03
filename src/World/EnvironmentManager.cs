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
    /// - RenderSettings.fog=true → Environment.VolumetricFogEnabled
    /// - RenderSettings.fogDensity → Environment.VolumetricFogDensity（直写直译；
    ///   Unity 指数雾与 Godot 体积雾量制不同，观感强度对齐候 P5 视觉等价批，不臆造换算系数）
    /// - RenderSettings.fogColor → Environment.VolumetricFogAlbedo（体积雾反照率承载雾色）
    /// - RenderSettings.ambientLight → Environment.AmbientLightColor（AmbientSource.Color 模式）
    /// - RenderSettings.ambientIntensity → Environment.AmbientLightEnergy
    /// - 水面 UV 滚动（E1）→ StandardMaterial3D.Uv1Offset（材质运行期克隆，
    ///   Godot Duplicate() 独占实例等价 Unity new Material(sharedMaterial)，不改资产）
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
        /// 找到水面渲染器并**克隆**一份独占材质给它（E1 湖面动效的驱动对象）。
        /// 找不到或材质没贴图（spike 场景无水面）就安静放弃——滚动动画是锦上添花，
        /// 不值得为此打 Error 刷屏（源仓同语义）。
        /// </summary>
        private void SetupWaterSurface()
        {
            if (string.IsNullOrEmpty(_waterNameContains))
                return;

            _waterMesh = FindWaterMeshRecursive(GetTree().Root);
            if (_waterMesh == null)
                return;

            if (_waterMesh.Mesh.SurfaceGetMaterial(0) is StandardMaterial3D shared
                && shared.AlbedoTexture != null)
            {
                // Unity new Material(water.sharedMaterial) → Godot Duplicate() 独占实例：
                // 运行期偏移只写自己，不回写资产（天空盒脏写同一坑的源仓注释）
                _waterMaterial = (StandardMaterial3D)shared.Duplicate();
                _waterMesh.Mesh.SurfaceSetMaterial(0, _waterMaterial);
            }
            else
            {
                _waterMesh = null; // 材质没贴图（旧场景没重跑 Setup）——安静放弃
            }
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
            env.VolumetricFogEnabled = true;
            env.VolumetricFogDensity = Mathf.Lerp(
                env.VolumetricFogDensity, fogDensity, (float)delta * 2f);
            // 雾色/环境光的"正常"端从昼夜基线取（美术 B 期）：
            // 夜里是蓝黑而不是恒定灰白，压抑值仍朝深渊色拉
            env.VolumetricFogAlbedo = AtmosphereState.BaselineFogColor.Lerp(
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
