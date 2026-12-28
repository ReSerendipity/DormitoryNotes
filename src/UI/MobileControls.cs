using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;
using DormitoryNotes.Spike;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// Android 触屏操作层：左半屏虚拟摇杆、右半屏拖动视角、右下功能键。
    /// 仅在安卓/移动端创建；桌面端不挂本层，键鼠路径保持原样。
    /// </summary>
    public partial class MobileControls : Control
    {
        private sealed class PadButton
        {
            public string Id = string.Empty;
            public string Label = string.Empty;
            public string Icon = string.Empty;
            public Texture2D? Texture;
            public Vector2 Center;
            public float Radius;
        }

        public FirstPersonController? Player { get; set; }

        private InteractionSystem? _interaction;
        private readonly List<PadButton> _buttons = new();
        private readonly Dictionary<int, string> _pressedByPointer = new();
        private readonly HashSet<string> _pressedButtons = new();
        private Vector2 _joyCenter;
        private float _joyRadius = 110f;
        private float _knobRadius = 48f;
        private Vector2 _joyKnob;
        // Control 挂在 CanvasLayer 下时，首帧 Size 可能仍为 0；LayoutPads 会退回
        // viewport 尺寸计算按钮位置，但命中判定若继续读 Size 就会全部落空。
        // 这里缓存实际布局尺寸，绘制与命中都只认这一份。
        private Vector2 _layoutSize;
        private int _joyPointer = -1;
        private int _lookPointer = -1;
        private int _sprintPointer = -1;
        private bool _visibleControls;
        private Texture2D? _moveIcon;

        public override void _Ready()
        {
            Name = "MobileControls";
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsPreset(LayoutPreset.FullRect);
            Position = Vector2.Zero;
            _interaction = Player?.GetNodeOrNull<InteractionSystem>("InteractionSystem");
            EventBus.Subscribe<GameStateChangedEvent>(OnStateChanged);
            GetTree().QuitOnGoBack = false;
            Resized += LayoutPads;
            _visibleControls = GameManager.Instance != null &&
                               GameManager.Instance.CurrentState == GameState.Playing;
            Visible = _visibleControls;
            _moveIcon = HudIcons.Load(HudIcons.Move);
            LayoutPads();
            CallDeferred(nameof(LayoutPads));
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnStateChanged);
        }

        private void OnStateChanged(GameStateChangedEvent e)
        {
            _visibleControls = e.NewState == GameState.Playing;
            Visible = _visibleControls;
            if (!_visibleControls)
            {
                ReleaseAll();
            }
            QueueRedraw();
        }

        private void LayoutPads()
        {
            Vector2 size = Size;
            if (size.X <= 0f || size.Y <= 0f)
                size = GetViewportRect().Size;
            _layoutSize = size;

            _joyCenter = new Vector2(170f, size.Y - 190f);
            _joyRadius = 108f;
            _knobRadius = 46f;
            _joyKnob = _joyCenter;

            _buttons.Clear();
            float x = size.X;
            float y = size.Y;
            // 2026-12-28 真机游玩姿态调整：主操作区整体压到右下拇指热区（原簇偏高、跳跃离拇指远）。
            // 跳跃最大且最靠右下；冲刺在其左侧（方便长按同时左摇杆移动）；交互/蹲伏排上方弧线；
            // 视角缩小外移（低频切换）；暂停留在右上角。圆底/半径/坐标与命中判定共用同一份数据。
            AddButton("jump", "跳跃", HudIcons.Jump, new Vector2(x - 155f, y - 175f), 72f);
            AddButton("sprint", "冲刺", HudIcons.Run, new Vector2(x - 345f, y - 185f), 58f);
            AddButton("interact", "交互", HudIcons.Interact, new Vector2(x - 165f, y - 375f), 58f);
            AddButton("crouch", "蹲伏", HudIcons.Crouch, new Vector2(x - 360f, y - 370f), 52f);
            AddButton("view", "视角", HudIcons.View, new Vector2(x - 520f, y - 280f), 46f);
            AddButton("pause", "暂停", HudIcons.Pause, new Vector2(x - 72f, 170f), 34f);
        }

        private void AddButton(string id, string label, string icon, Vector2 center, float radius)
        {
            _buttons.Add(new PadButton
            {
                Id = id,
                Label = label,
                Icon = icon,
                Texture = HudIcons.Load(icon),
                Center = center,
                Radius = radius,
            });
        }

        public override void _Input(InputEvent e)
        {
            if (!_visibleControls)
                return;

            // Godot 在 stretch=canvas_items 下已经把触摸点换算到视口坐标
            // （真机日志：window 2382,901 → pos 2034.98,769.84，视口 2375×1080），
            // 这里不能再除一次。之前「用」点不中，是复盘时用了窗口像素当按钮坐标。
            if (e is InputEventScreenTouch touch)
            {
                if (touch.Pressed)
                    OnTouchDown(touch.Index, touch.Position);
                else
                    OnTouchUp(touch.Index);
            }
            else if (e is InputEventScreenDrag drag)
            {
                if (drag.Index == _joyPointer)
                    UpdateJoystick(drag.Position);
                else if (drag.Index == _lookPointer && Player != null)
                    Player.AddMobileLook(drag.Relative);
            }
        }

        private void OnTouchDown(int index, Vector2 position)
        {
            foreach (PadButton button in _buttons)
            {
                if (position.DistanceTo(button.Center) > button.Radius)
                    continue;

                _pressedByPointer[index] = button.Id;
                _pressedButtons.Add(button.Id);
                switch (button.Id)
                {
                    case "jump":
                        if (Player != null)
                            Player.MobileJumpEdge = true;
                        break;
                    case "interact":
                        // 懒解析：MobileControls 在 SpawnPlayer 里建、InteractionSystem 在
                        // MountRuntimeSystems 里才挂到玩家身上，_Ready 那一刻查不到，
                        // 缓存下来就永远是 null——真机「用」键点了等于没点（2026-12-14 定位）。
                        _interaction ??= Player?.GetNodeOrNull<InteractionSystem>("InteractionSystem");
                        if (_interaction != null)
                        {
                            _interaction.MobileInteractEdge = true;
                            if (OS.IsDebugBuild())
                                GD.Print($"[MOBILE] interact target=" +
                                         $"{_interaction.CurrentTarget?.PromptText ?? "none"}");
                        }
                        else if (OS.IsDebugBuild())
                        {
                            GD.Print("[MOBILE] interact but InteractionSystem missing");
                        }
                        break;
                    case "crouch":
                        Player?.ToggleCrouchMobile();
                        break;
                    case "sprint":
                        if (Player != null)
                        {
                            Player.MobileSprintHeld = true;
                            _sprintPointer = index;
                        }
                        break;
                    case "view":
                        Player?.ToggleMobileThirdPerson();
                        break;
                    case "pause":
                        GameManager.Instance?.TogglePause();
                        break;
                }
                QueueRedraw();
                return;
            }

            if (_layoutSize == Vector2.Zero)
                LayoutPads();

            if (position.X < _layoutSize.X * 0.46f && position.Y > _layoutSize.Y * 0.34f)
            {
                _joyPointer = index;
                UpdateJoystick(position);
            }
            else if (position.X > _layoutSize.X * 0.30f)
            {
                _lookPointer = index;
            }
        }

        private void OnTouchUp(int index)
        {
            if (_pressedByPointer.TryGetValue(index, out string? id) && id != null)
            {
                _pressedByPointer.Remove(index);
                _pressedButtons.Remove(id);
                if (id == "sprint")
                {
                    _sprintPointer = -1;
                    if (Player != null)
                        Player.MobileSprintHeld = false;
                }
                QueueRedraw();
            }

            if (index == _joyPointer)
            {
                _joyPointer = -1;
                _joyKnob = _joyCenter;
                if (Player != null)
                    Player.MobileMoveInput = Vector2.Zero;
                QueueRedraw();
            }
            if (index == _lookPointer)
                _lookPointer = -1;
            if (index == _sprintPointer)
            {
                _sprintPointer = -1;
                if (Player != null)
                    Player.MobileSprintHeld = false;
            }
        }

        private void UpdateJoystick(Vector2 position)
        {
            Vector2 delta = position - _joyCenter;
            float length = delta.Length();
            if (length > _joyRadius)
                delta = delta / length * _joyRadius;
            _joyKnob = _joyCenter + delta;
            if (Player != null)
            {
                Vector2 move = delta / _joyRadius;
                Player.MobileMoveInput = new Vector2(move.X, -move.Y);
            }
            QueueRedraw();
        }

        private void ReleaseAll()
        {
            _joyPointer = -1;
            _lookPointer = -1;
            _sprintPointer = -1;
            _joyKnob = _joyCenter;
            _pressedByPointer.Clear();
            _pressedButtons.Clear();
            if (Player != null)
            {
                Player.MobileMoveInput = Vector2.Zero;
                Player.MobileSprintHeld = false;
                Player.MobileJumpEdge = false;
            }
        }

        public override void _Draw()
        {
            if (!_visibleControls)
                return;

            Color baseFill = new(0.06f, 0.07f, 0.09f, 0.42f);
            Color baseRing = new(0.78f, 0.80f, 0.82f, 0.38f);
            Color knobFill = new(0.86f, 0.88f, 0.90f, 0.22f);
            Color knobRing = new(0.92f, 0.93f, 0.94f, 0.60f);
            Color iconColor = new(0.95f, 0.95f, 0.93f, 0.92f);
            Color iconPressed = new(0.98f, 0.88f, 0.62f, 1f);
            Color pressed = new(0.90f, 0.82f, 0.62f, 0.34f);

            DrawCircle(_joyCenter, _joyRadius, baseFill);
            DrawArc(_joyCenter, _joyRadius, 0f, Mathf.Tau, 48, baseRing, 2f, true);
            DrawCircle(_joyKnob, _knobRadius, knobFill);
            DrawArc(_joyKnob, _knobRadius, 0f, Mathf.Tau, 32, knobRing, 2f, true);

            foreach (PadButton button in _buttons)
            {
                bool isPressed = _pressedButtons.Contains(button.Id);
                DrawCircle(button.Center, button.Radius,
                    isPressed ? pressed : baseFill);
                DrawArc(button.Center, button.Radius, 0f, Mathf.Tau, 36, baseRing, 2f, true);
                if (button.Texture != null)
                {
                    float side = Mathf.Round(button.Radius * 0.78f);
                    var dest = new Rect2(button.Center.X - side * 0.5f,
                        button.Center.Y - side * 0.5f, side, side);
                    DrawTextureRect(button.Texture, dest, false,
                        isPressed ? iconPressed : iconColor);
                }
            }

            if (_moveIcon != null)
            {
                const float moveSide = 24f;
                var dest = new Rect2(_joyCenter.X - moveSide * 0.5f,
                    _joyCenter.Y + _joyRadius + 20f, moveSide, moveSide);
                DrawTextureRect(_moveIcon, dest, false,
                    new Color(0.86f, 0.88f, 0.90f, 0.50f));
            }
        }

    }
}
