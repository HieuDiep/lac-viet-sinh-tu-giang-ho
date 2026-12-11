using LacViet.Combat;
using LacViet.Core;
using LacViet.Input.Touch;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Human combat input (keyboard/mouse, gamepad, touch buttons) as an IActionInputSource.
    /// Tap attack = light attack (fires on release), hold ≥ CombatConfig.heavyHoldTime = heavy attack.
    /// PC: LMB attack, RMB block, E pick up, Tab switch weapon, Space held = glide.
    /// Gamepad: X/□ attack, LB block, Y/△ pick up, RB switch. Touch: on-screen buttons built by M2SceneBuilder.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerActionInput : MonoBehaviour, IActionInputSource
    {
        [SerializeField] private CombatConfig combatConfig;
        [SerializeField] private TouchControls touchControls;
        [SerializeField] private TouchButton attackButton;
        [SerializeField] private TouchButton blockButton;
        [SerializeField] private TouchButton interactButton;
        [SerializeField] private TouchButton switchButton;

        private InputAction _attackMouse, _attackPad;
        private InputAction _blockMouse, _blockPad;
        private InputAction _interact, _switch, _jump;

        private readonly AttackButtonInterpreter _attackButton = new AttackButtonInterpreter();

        public bool AttackPressed { get; private set; }
        public bool HeavyAttackPressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool SwitchWeaponPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public Vector3 AimDirection => Vector3.zero; // body facing + soft lock (Fighter)

        public void Setup(CombatConfig config, TouchControls touch, TouchButton attack, TouchButton block,
            TouchButton interact, TouchButton switchWeapon)
        {
            combatConfig = config;
            touchControls = touch;
            attackButton = attack;
            blockButton = block;
            interactButton = interact;
            switchButton = switchWeapon;
        }

        private void Awake()
        {
            _attackMouse = new InputAction("AttackMouse", InputActionType.Button, "<Mouse>/leftButton");
            _attackPad = new InputAction("AttackPad", InputActionType.Button, "<Gamepad>/buttonWest");
            _blockMouse = new InputAction("BlockMouse", InputActionType.Button, "<Mouse>/rightButton");
            _blockPad = new InputAction("BlockPad", InputActionType.Button, "<Gamepad>/leftShoulder");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonNorth");
            _switch = new InputAction("SwitchWeapon", InputActionType.Button, "<Keyboard>/tab");
            _switch.AddBinding("<Gamepad>/rightShoulder");
            _jump = new InputAction("JumpHeld", InputActionType.Button, "<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");
        }

        private void OnEnable()
        {
            _attackMouse.Enable(); _attackPad.Enable(); _blockMouse.Enable(); _blockPad.Enable();
            _interact.Enable(); _switch.Enable(); _jump.Enable();
        }

        private void OnDisable()
        {
            _attackMouse.Disable(); _attackPad.Disable(); _blockMouse.Disable(); _blockPad.Disable();
            _interact.Disable(); _switch.Disable(); _jump.Disable();
            AttackPressed = HeavyAttackPressed = BlockHeld = InteractPressed = SwitchWeaponPressed = JumpHeld = false;
            _attackButton.Reset();
        }

        private void OnDestroy()
        {
            _attackMouse.Dispose(); _attackPad.Dispose(); _blockMouse.Dispose(); _blockPad.Dispose();
            _interact.Dispose(); _switch.Dispose(); _jump.Dispose();
        }

        private void Update()
        {
            AttackPressed = false;
            HeavyAttackPressed = false;
            if (combatConfig == null) return;

            bool touch = touchControls != null && touchControls.IsVisible;

            // On touch devices taps can also arrive as mouse clicks; use only the on-screen buttons then.
            bool attackHeld = _attackPad.IsPressed()
                              || (touch ? attackButton != null && attackButton.Held : _attackMouse.IsPressed());
            BlockHeld = _blockPad.IsPressed()
                        || (touch ? blockButton != null && blockButton.Held : _blockMouse.IsPressed());

            bool interactTouch = interactButton != null && interactButton.ConsumePress();
            bool switchTouch = switchButton != null && switchButton.ConsumePress();
            if (attackButton != null) attackButton.ConsumePress();
            if (blockButton != null) blockButton.ConsumePress();
            InteractPressed = _interact.WasPressedThisFrame() || (touch && interactTouch);
            SwitchWeaponPressed = _switch.WasPressedThisFrame() || (touch && switchTouch);

            TouchButton jumpButton = touchControls != null ? touchControls.JumpButton : null;
            JumpHeld = _jump.IsPressed() || (touch && jumpButton != null && jumpButton.Held);

            _attackButton.Tick(attackHeld, Time.deltaTime, combatConfig.heavyHoldTime);
            AttackPressed = _attackButton.LightPressed;
            HeavyAttackPressed = _attackButton.HeavyPressed;
        }
    }
}
