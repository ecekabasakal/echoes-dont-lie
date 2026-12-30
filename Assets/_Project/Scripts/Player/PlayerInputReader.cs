using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Player
{
    /// <summary>
    /// Builds the game's input actions in code (spec Section 4.7) and exposes them as plain values and events.
    /// Events fire from the Input System update (frame time). Physics code must buffer them for FixedUpdate.
    /// Actions are enabled while this component is enabled.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public event Action JumpPressed;
        public event Action EndLoopPressed;
        public event Action ClearEchoesHeld;
        public event Action PausePressed;
        // Enter / Numpad Enter / gamepad East: skip the narrator's line (GameManager ignores it while a menu is
        // open, where the same keys submit / cancel).
        public event Action SkipLinePressed;

        public float MoveX => _move != null ? _move.ReadValue<float>() : 0f;
        public bool JumpHeld => _jump != null && _jump.IsPressed();
        public bool JumpPressedThisFrame => _jump != null && _jump.WasPressedThisFrame();
        // Hold F / right shoulder: fast-forward (Core.FastForward decides when it applies).
        public bool FastForwardHeld => _fastForward != null && _fastForward.IsPressed();

        /// <summary>
        /// Progress of the "hold C / north button for 1 s" confirmation, for the UI's fill bar:
        /// 0..1 while held (1 once ClearEchoesHeld fired and the button is still down), 0 otherwise.
        /// </summary>
        public float ClearHoldProgress =>
            _clearEchoes != null && _clearEchoes.IsPressed() ? Mathf.Clamp01(_clearEchoes.GetTimeoutCompletionPercentage()) : 0f;

        InputActionMap _map;
        InputAction _move;
        InputAction _jump;
        InputAction _endLoop;
        InputAction _clearEchoes;
        InputAction _pause;
        InputAction _fastForward;
        InputAction _skipLine;

        void Awake()
        {
            _map = new InputActionMap("Player");

            _move = _map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Axis");
            _move.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            _move.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick/x", processors: "axisDeadzone");
            _move.AddBinding("<Gamepad>/dpad/x");

            _jump = _map.AddAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Keyboard>/w");
            _jump.AddBinding("<Keyboard>/upArrow");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _endLoop = _map.AddAction("EndLoop", InputActionType.Button);
            _endLoop.AddBinding("<Keyboard>/r");
            _endLoop.AddBinding("<Gamepad>/buttonWest");

            _clearEchoes = _map.AddAction("ClearEchoes", InputActionType.Button,
                interactions: "hold(duration=1)");
            _clearEchoes.AddBinding("<Keyboard>/c");
            _clearEchoes.AddBinding("<Gamepad>/buttonNorth");

            _pause = _map.AddAction("Pause", InputActionType.Button);
            _pause.AddBinding("<Keyboard>/escape");
            _pause.AddBinding("<Gamepad>/start");

            _fastForward = _map.AddAction("FastForward", InputActionType.Button);
            _fastForward.AddBinding("<Keyboard>/f");
            _fastForward.AddBinding("<Gamepad>/rightShoulder");

            _skipLine = _map.AddAction("SkipLine", InputActionType.Button);
            _skipLine.AddBinding("<Keyboard>/enter");
            _skipLine.AddBinding("<Keyboard>/numpadEnter");
            _skipLine.AddBinding("<Gamepad>/buttonEast");

            _jump.performed += OnJump;
            _endLoop.performed += OnEndLoop;
            _clearEchoes.performed += OnClearEchoes;
            _pause.performed += OnPause;
            _skipLine.performed += OnSkipLine;
        }

        void OnEnable() => _map?.Enable();
        void OnDisable() => _map?.Disable();

        void OnDestroy()
        {
            if (_map == null) return;
            _jump.performed -= OnJump;
            _endLoop.performed -= OnEndLoop;
            _clearEchoes.performed -= OnClearEchoes;
            _pause.performed -= OnPause;
            _skipLine.performed -= OnSkipLine;
            _map.Dispose();
            _map = null;
        }

        void OnJump(InputAction.CallbackContext _) => JumpPressed?.Invoke();
        void OnEndLoop(InputAction.CallbackContext _) => EndLoopPressed?.Invoke();
        void OnClearEchoes(InputAction.CallbackContext _) => ClearEchoesHeld?.Invoke();
        void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        void OnSkipLine(InputAction.CallbackContext _) => SkipLinePressed?.Invoke();
    }
}
