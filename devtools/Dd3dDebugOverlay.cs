using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Player;

namespace DormitoryNotes.Spike
{
    /// <summary>
    /// Debug Draw 3D 常规调试叠加（2026-12-27 EXT-01 续，dev-only，窗口模式）：
    /// 触发 `--dd3d-debug`（持续运行）或 `--dd3d-debug-shot`（稳定 1.2s 后存图 `dd3d-debug.png` 并退出，取证）。
    /// 挂真实校园场景（DispatchGui 先 mountRuntimeSystems），每帧用 DebugDraw3D 画：
    ///   · 玩家胶囊（Player 下 CapsuleShape3D 碰撞件，青色）
    ///   · 交互射线 + 当前交互目标（相机前向 2.5m，黄线；命中目标时品红箭头 + TARGET 文案）
    ///   · 自检走点路线（CampusSpike.Waypoints，橙色球 + WP 编号 + 连线）
    ///   · 语义区（Area3D 下的 BoxShape3D 线框，名字以 Area_ 开头或含 Zone，绿色 + 区名）
    /// 只进 Debug devtools 程序集，Release / 导出不带。
    /// </summary>
    public partial class Dd3dDebugOverlay : Node
    {
        private const float InteractRange = 2.5f; // 与 InteractionSystem._interactionRange 默认值一致
        private const float ShotAfterSeconds = 4.0f; // 等 BootSplash 淡出（约 2.4s）后再取证
        private const float DrawHold = 0.1f;

        private CampusSpike _spike = null!;
        private FirstPersonController? _player;
        private InteractionSystem? _interact;
        private Camera3D? _camera;
        private float _elapsed;
        private bool _shotMode;
        private bool _shotSaved;
        private bool _closedPrologue;

        public static bool IsRequested()
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--dd3d-debug" || arg == "--dd3d-debug-shot")
                    return true;
            }
            return false;
        }

        public override void _Ready()
        {
            if (!IsRequested())
            {
                QueueFree();
                return;
            }

            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--dd3d-debug-shot")
                    _shotMode = true;
            }

            _spike = GetParent<CampusSpike>();
            _player = _spike.GetNodeOrNull<FirstPersonController>("Player");
            _interact = _player?.GetNodeOrNull<InteractionSystem>("InteractionSystem");

            // 挂真实运行栈后默认停在主菜单：调试叠加直接开一局，省得手动点「新开局」。
            // （运行栈的 GameManager 是 spike 的子节点「GameManager」，Instance 未必已赋值，两路都试。）
            GameManager? game = _spike.GetNodeOrNull<GameManager>("GameManager") ?? GameManager.Instance;
            if (game != null && game.CurrentState != GameState.Playing)
                game.StartNewGame();
            // 跳过开机启动画面（BootSplash 约 6.1s：黑场淡出 0.9s → 标题编排 → 停留到 5.2s → 淡出 0.85s）：
            // 任一按键即淡出（0.35s）；发一次空格模拟“按任意键”。
            Input.ParseInputEvent(new InputEventKey
            {
                Keycode = Key.Space, PhysicalKeycode = Key.Space, Pressed = true,
            });
            int zoneBoxes = 0;
            foreach (Node n in _spike.FindChildren("*", "Area3D", true, false))
            {
                if (n is not Area3D zoneNode)
                    continue;
                string zoneName = zoneNode.Name.ToString();
                if (!zoneName.StartsWith("Area_") && !zoneName.Contains("Zone"))
                    continue;
                foreach (Node child in zoneNode.GetChildren())
                {
                    if (child is CollisionShape3D { Shape: BoxShape3D })
                        zoneBoxes++;
                }
            }
            GD.Print($"DD3D_DEBUG_READY player={_player != null} interact={_interact != null} state={game?.CurrentState} " +
                     $"waypoints={_spike.Waypoints.Length} zoneBoxes={zoneBoxes}");
        }

        public override void _Process(double delta)
        {
            _elapsed += (float)delta;
            if (!_closedPrologue && _elapsed > 0.6f)
            {
                _closedPrologue = true;
                // 新开局会自动播序章对话（PrologueDirector），会挡住画面中央的调试叠加：直接告辞关掉。
                if (NPC.DialogueSystem.Instance is { IsActive: true } prologue)
                    prologue.RequestFarewell();
            }
            DrawFrame();

            if (_shotMode && !_shotSaved && _elapsed >= ShotAfterSeconds)
            {
                _shotSaved = true;
                SaveShot();
            }
        }

        private void DrawFrame()
        {
            // duration 用 0.1s 持续（0 仅当前帧，在 _Process 里画不一定赶上本帧渲染）；每帧重画即连续可见

            Color capsuleColor = new(0.30f, 0.90f, 1.0f);
            Color rayColor = new(1.0f, 0.90f, 0.30f);
            Color targetColor = new(1.0f, 0.40f, 0.80f);
            Color waypointColor = new(1.0f, 0.62f, 0.22f);
            Color areaColor = new(0.35f, 0.95f, 0.55f);

            DrawPlayerCapsule(capsuleColor);
            DrawInteractionRay(rayColor, targetColor);
            DrawWaypoints(waypointColor);
            DrawZones(areaColor);
        }

        private void DrawPlayerCapsule(Color color)
        {
            if (_player == null)
                return;

            foreach (Node n in _player.FindChildren("*", "CollisionShape3D", true, false))
            {
                if (n is not CollisionShape3D cs || cs.Shape is not CapsuleShape3D capsule)
                    continue;
                DebugDraw3D.DrawCapsule(cs.GlobalPosition, cs.GlobalTransform.Basis.GetRotationQuaternion(),
                    capsule.Radius, capsule.Height, color, DrawHold);
            }

            DebugDraw3D.DrawText(_player.GlobalPosition + Vector3.Up * 1.95f, "PLAYER", 32, color, DrawHold);
        }

        private void DrawInteractionRay(Color rayColor, Color targetColor)
        {
            if (_player == null)
                return;

            if (_camera == null || !IsInstanceValid(_camera))
                _camera = _player.GetViewport().GetCamera3D();

            Camera3D? cam = _camera;
            if (cam == null)
                return;

            Vector3 forward = -cam.GlobalTransform.Basis.Z;
            Vector3 origin = _player.ThirdPerson
                ? _player.GlobalPosition + Vector3.Up * 0.6f + forward * 0.3f
                : cam.GlobalPosition;
            Vector3 end = origin + forward * InteractRange;
            DebugDraw3D.DrawLine(origin, end, rayColor, DrawHold);

            InteractableObject? target = _interact?.CurrentTarget;
            if (target == null)
                return;

            Vector3 targetPos = target.GlobalPosition + Vector3.Up * 0.6f;
            DebugDraw3D.DrawPosition(new Transform3D(Basis.Identity, targetPos), targetColor, DrawHold);
            DebugDraw3D.DrawArrow(origin, targetPos, targetColor, 0.12f, true, DrawHold);
            DebugDraw3D.DrawText(targetPos + Vector3.Up * 0.9f, "TARGET " + target.PromptText, 36, targetColor, DrawHold);
        }

        private void DrawWaypoints(Color color)
        {
            Vector3[] waypoints = _spike.Waypoints;
            Vector3 prev = Vector3.Zero;
            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 p = waypoints[i] + Vector3.Up * 0.08f;
                DebugDraw3D.DrawSphere(p, 0.30f, color, DrawHold);
                DebugDraw3D.DrawText(p + Vector3.Up * 0.75f, $"WP{i}", 32, color, DrawHold);
                if (i > 0)
                    DebugDraw3D.DrawLine(prev, p, color, DrawHold);
                prev = p;
            }
        }

        private void DrawZones(Color color)
        {
            foreach (Node n in _spike.FindChildren("*", "Area3D", true, false))
            {
                if (n is not Area3D area)
                    continue;
                string areaName = area.Name.ToString();
                if (!areaName.StartsWith("Area_") && !areaName.Contains("Zone"))
                    continue;

                foreach (Node child in area.GetChildren())
                {
                    if (child is not CollisionShape3D cs || cs.Shape is not BoxShape3D box)
                        continue;
                    Vector3 pos = cs.GlobalPosition;
                    DebugDraw3D.DrawBox(pos, cs.GlobalTransform.Basis.GetRotationQuaternion(), box.Size,
                        color, true, DrawHold);
                    DebugDraw3D.DrawText(pos + Vector3.Up * (box.Size.Y * 0.5f + 0.35f), areaName, 28, color, DrawHold);
                }
            }
        }

        private void SaveShot()
        {
            string path = ReportPaths.ShotFile("dd3d-debug.png");
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--shot-dir="))
                {
                    string dir = arg.Substring("--shot-dir=".Length);
                    System.IO.Directory.CreateDirectory(dir);
                    path = System.IO.Path.Combine(dir, "dd3d-debug.png");
                }
            }
            Image image = GetViewport().GetTexture().GetImage();
            Error err = image.SavePng(path);
            GD.Print(err == Error.Ok ? $"DD3D_DEBUG_SHOT_SAVED {path}" : $"DD3D_DEBUG_SHOT_FAILED {err}");
            GetTree().Quit(err == Error.Ok ? 0 : 1);
        }
    }
}