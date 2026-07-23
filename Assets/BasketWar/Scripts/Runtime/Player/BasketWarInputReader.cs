using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BasketWar.Runtime.Player
{
    /// <summary>
    /// Owns BasketWar's runtime-created gameplay action map. Gameplay systems consume
    /// intent from this component and never query concrete keys or controller buttons.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class BasketWarInputReader : MonoBehaviour
    {
        [SerializeField] private bool startWithGameplayInputEnabled = true;

        private InputActionMap _gameplay;
        private InputAction _move;
        private InputAction _aim;
        private InputAction _primary;
        private InputAction _secondary;
        private InputAction _dash;
        private InputAction _toggleMode;
        private InputAction _signature;
        private InputAction _interact;
        private InputAction _card1;
        private InputAction _card2;
        private InputAction _card3;
        private InputAction _card4;
        private InputAction _rally;
        private InputAction _zoom;
        private InputAction _pause;
        private bool _initialized;
        private bool _gameplayInputRequested;
        private Vector2 _moveValue;
        private Vector2 _aimValue;
        private float _zoomValue;
        private InputDevice _activeDevice;

        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> AimChanged;
        public event Action PrimaryPressed;
        public event Action PrimaryReleased;
        public event Action SecondaryPressed;
        public event Action SecondaryReleased;
        public event Action DashPressed;
        public event Action ToggleModePressed;
        public event Action SignaturePressed;
        public event Action InteractPressed;
        public event Action<int> CardSlotPressed;
        public event Action RallyPressed;
        public event Action<float> ZoomChanged;
        public event Action PausePressed;
        public event Action<InputDevice> ActiveDeviceChanged;

        public Vector2 Move
        {
            get { return _moveValue; }
        }

        public Vector2 Aim
        {
            get { return _aimValue; }
        }

        public float Zoom
        {
            get { return _zoomValue; }
        }

        public InputDevice ActiveDevice
        {
            get { return _activeDevice; }
        }

        public bool GameplayInputEnabled
        {
            get { return _gameplay != null && _gameplay.enabled; }
        }

        public InputAction MoveAction
        {
            get
            {
                InitializeActions();
                return _move;
            }
        }

        public InputAction AimAction
        {
            get
            {
                InitializeActions();
                return _aim;
            }
        }

        public InputAction PrimaryAction
        {
            get
            {
                InitializeActions();
                return _primary;
            }
        }

        public InputAction SecondaryAction
        {
            get
            {
                InitializeActions();
                return _secondary;
            }
        }

        private void Awake()
        {
            _gameplayInputRequested = startWithGameplayInputEnabled;
            InitializeActions();
        }

        private void OnEnable()
        {
            InitializeActions();
            ApplyEnabledState();
        }

        private void OnDisable()
        {
            if (_gameplay != null)
            {
                _gameplay.Disable();
            }

            ResetContinuousValues();
        }

        private void OnDestroy()
        {
            if (!_initialized)
            {
                return;
            }

            UnsubscribeCallbacks();
            _gameplay.Dispose();
            _gameplay = null;
            _initialized = false;
        }

        public void InitializeActions()
        {
            if (_initialized)
            {
                return;
            }

            _gameplay = new InputActionMap("Gameplay");

            _move = _gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick", processors: "stickDeadzone(min=0.15,max=0.95)");

            _aim = _gameplay.AddAction("Aim", InputActionType.Value, expectedControlLayout: "Vector2");
            _aim.AddBinding("<Mouse>/delta");
            _aim.AddBinding("<Gamepad>/rightStick", processors: "stickDeadzone(min=0.15,max=0.95)");

            _primary = AddButtonAction("Primary", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            _primary.AddBinding("<Keyboard>/space");
            _secondary = AddButtonAction("Secondary", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            _dash = AddButtonAction("Dash", "<Keyboard>/leftShift", "<Gamepad>/buttonEast");
            _toggleMode = AddButtonAction("ToggleMode", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            _signature = AddButtonAction("Signature", "<Keyboard>/e", "<Gamepad>/rightShoulder");
            _interact = AddButtonAction("Interact", "<Keyboard>/f", "<Gamepad>/buttonSouth");
            _interact.AddBinding("<Keyboard>/enter");
            _card1 = AddButtonAction("Card1", "<Keyboard>/digit1", "<Gamepad>/dpad/up");
            _card2 = AddButtonAction("Card2", "<Keyboard>/digit2", "<Gamepad>/dpad/right");
            _card3 = AddButtonAction("Card3", "<Keyboard>/digit3", "<Gamepad>/dpad/down");
            _card4 = AddButtonAction("Card4", "<Keyboard>/digit4", "<Gamepad>/dpad/left");
            _rally = AddButtonAction("Rally", "<Keyboard>/r", "<Gamepad>/leftShoulder");
            _pause = AddButtonAction("Pause", "<Keyboard>/escape", "<Gamepad>/start");

            _zoom = _gameplay.AddAction("Zoom", InputActionType.Value, expectedControlLayout: "Axis");
            _zoom.AddBinding("<Mouse>/scroll/y");
            _zoom.AddCompositeBinding("OneModifier")
                .With("Modifier", "<Gamepad>/leftShoulder")
                .With("Binding", "<Gamepad>/rightStick/y");

            SubscribeCallbacks();
            _initialized = true;
        }

        public void SetGameplayInputEnabled(bool enabled)
        {
            _gameplayInputRequested = enabled;
            if (_initialized)
            {
                ApplyEnabledState();
            }
        }

        private InputAction AddButtonAction(string name, string keyboardOrMousePath, string gamepadPath)
        {
            InputAction action = _gameplay.AddAction(name, InputActionType.Button, expectedControlLayout: "Button");
            action.AddBinding(keyboardOrMousePath);
            action.AddBinding(gamepadPath);
            return action;
        }

        private void SubscribeCallbacks()
        {
            _move.performed += OnMove;
            _move.canceled += OnMove;
            _aim.performed += OnAim;
            _aim.canceled += OnAim;
            _primary.started += OnPrimaryStarted;
            _primary.canceled += OnPrimaryCanceled;
            _secondary.started += OnSecondaryStarted;
            _secondary.canceled += OnSecondaryCanceled;
            _dash.performed += OnDash;
            _toggleMode.performed += OnToggleMode;
            _signature.performed += OnSignature;
            _interact.performed += OnInteract;
            _card1.performed += OnCard1;
            _card2.performed += OnCard2;
            _card3.performed += OnCard3;
            _card4.performed += OnCard4;
            _rally.performed += OnRally;
            _zoom.performed += OnZoom;
            _zoom.canceled += OnZoom;
            _pause.performed += OnPause;
        }

        private void UnsubscribeCallbacks()
        {
            _move.performed -= OnMove;
            _move.canceled -= OnMove;
            _aim.performed -= OnAim;
            _aim.canceled -= OnAim;
            _primary.started -= OnPrimaryStarted;
            _primary.canceled -= OnPrimaryCanceled;
            _secondary.started -= OnSecondaryStarted;
            _secondary.canceled -= OnSecondaryCanceled;
            _dash.performed -= OnDash;
            _toggleMode.performed -= OnToggleMode;
            _signature.performed -= OnSignature;
            _interact.performed -= OnInteract;
            _card1.performed -= OnCard1;
            _card2.performed -= OnCard2;
            _card3.performed -= OnCard3;
            _card4.performed -= OnCard4;
            _rally.performed -= OnRally;
            _zoom.performed -= OnZoom;
            _zoom.canceled -= OnZoom;
            _pause.performed -= OnPause;
        }

        private void ApplyEnabledState()
        {
            if (!isActiveAndEnabled || !_gameplayInputRequested)
            {
                _gameplay.Disable();
                ResetContinuousValues();
                return;
            }

            _gameplay.Enable();
        }

        private void ResetContinuousValues()
        {
            if (_moveValue != Vector2.zero)
            {
                _moveValue = Vector2.zero;
                MoveChanged?.Invoke(_moveValue);
            }

            if (_aimValue != Vector2.zero)
            {
                _aimValue = Vector2.zero;
                AimChanged?.Invoke(_aimValue);
            }

            if (!Mathf.Approximately(_zoomValue, 0f))
            {
                _zoomValue = 0f;
                ZoomChanged?.Invoke(_zoomValue);
            }
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            _moveValue = context.ReadValue<Vector2>();
            MoveChanged?.Invoke(_moveValue);
        }

        private void OnAim(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            _aimValue = context.ReadValue<Vector2>();
            AimChanged?.Invoke(_aimValue);
        }

        private void OnPrimaryStarted(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            PrimaryPressed?.Invoke();
        }

        private void OnPrimaryCanceled(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            PrimaryReleased?.Invoke();
        }

        private void OnSecondaryStarted(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            SecondaryPressed?.Invoke();
        }

        private void OnSecondaryCanceled(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            SecondaryReleased?.Invoke();
        }

        private void OnDash(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            DashPressed?.Invoke();
        }

        private void OnToggleMode(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            ToggleModePressed?.Invoke();
        }

        private void OnSignature(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            SignaturePressed?.Invoke();
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            InteractPressed?.Invoke();
        }

        private void OnCard1(InputAction.CallbackContext context)
        {
            RegisterCardSlot(context, 0);
        }

        private void OnCard2(InputAction.CallbackContext context)
        {
            RegisterCardSlot(context, 1);
        }

        private void OnCard3(InputAction.CallbackContext context)
        {
            RegisterCardSlot(context, 2);
        }

        private void OnCard4(InputAction.CallbackContext context)
        {
            RegisterCardSlot(context, 3);
        }

        private void RegisterCardSlot(InputAction.CallbackContext context, int slot)
        {
            RegisterActiveDevice(context);
            CardSlotPressed?.Invoke(slot);
        }

        private void OnRally(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            RallyPressed?.Invoke();
        }

        private void OnZoom(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            _zoomValue = context.ReadValue<float>();
            ZoomChanged?.Invoke(_zoomValue);
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            RegisterActiveDevice(context);
            PausePressed?.Invoke();
        }

        private void RegisterActiveDevice(InputAction.CallbackContext context)
        {
            InputDevice device = context.control != null ? context.control.device : null;
            if (device == null || ReferenceEquals(device, _activeDevice))
            {
                return;
            }

            _activeDevice = device;
            ActiveDeviceChanged?.Invoke(device);
        }
    }
}
