using LacViet.Core;
using LacViet.Input;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// Server-side input for a networked character: exposes the latest <see cref="NetInputFrame"/> received from the
    /// owning client as IInputSource (movement) and IActionInputSource (combat), so CharacterMotor, Fighter and
    /// QingGongController run unchanged on the server. "Pressed" values last exactly one frame.
    /// Runs before CombatCharacter (-80), QingGong (-50), the motor (0) and the Fighter (10).
    /// </summary>
    [DefaultExecutionOrder(-110)]
    public sealed class NetworkInputSource : MonoBehaviour, IInputSource, IActionInputSource
    {
        [Tooltip("Rotated to the client's camera yaw; CharacterMotor moves relative to it.")]
        [SerializeField] private Transform viewTransform;

        private NetInputFrame _latest;
        private bool _hasFrame;
        private byte _jump, _dodge, _light, _heavy, _switch;
        private bool _pendingPresses;

        public Vector2 Move { get; private set; }
        public Vector2 Look => Vector2.zero;
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DodgePressed { get; private set; }

        public bool AttackPressed { get; private set; }
        public bool HeavyAttackPressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool InteractPressed => false;
        public bool SwitchWeaponPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public Vector3 AimDirection => Vector3.zero;

        public Transform ViewTransform => viewTransform;
        public uint LastSequence => _latest.Sequence;
        public bool HasFrame => _hasFrame;

        public void Setup(Transform view) => viewTransform = view;

        /// <summary>
        /// Accepts a frame from the network (server only). Older or duplicate frames are ignored. The first frame
        /// only sets the counter baselines, so presses made before spawning are not replayed.
        /// </summary>
        public bool Submit(NetInputFrame frame)
        {
            if (!_hasFrame)
            {
                _latest = frame;
                _jump = frame.JumpCount; _dodge = frame.DodgeCount; _light = frame.LightCount;
                _heavy = frame.HeavyCount; _switch = frame.SwitchCount;
                _hasFrame = true;
                return true;
            }
            if (!NetInputCodec.IsNewer(frame.Sequence, _latest.Sequence)) return false;
            _latest = frame;
            _pendingPresses = true;
            return true;
        }

        /// <summary>Drops all input (disconnect, death, respawn): the character stands still until new frames arrive.</summary>
        public void Clear()
        {
            _latest = default;
            _hasFrame = false;
            _pendingPresses = false;
            Move = Vector2.zero;
            SprintHeld = BlockHeld = JumpHeld = false;
            ClearPresses();
        }

        private void ClearPresses()
        {
            JumpPressed = DodgePressed = AttackPressed = HeavyAttackPressed = SwitchWeaponPressed = false;
        }

        private void Update() => Step();

        /// <summary>Publishes the latest frame for this simulation frame. Called from Update; tests may call it directly.</summary>
        public void Step()
        {
            ClearPresses();
            if (!_hasFrame) return;

            NetInputFrame f = _latest;
            Move = NetInputCodec.DecodeMove(f.MoveX, f.MoveY);
            SprintHeld = (f.Held & NetButtons.Sprint) != 0;
            BlockHeld = (f.Held & NetButtons.Block) != 0;
            JumpHeld = (f.Held & NetButtons.JumpHeld) != 0;
            if (viewTransform != null) viewTransform.rotation = Quaternion.Euler(0f, NetInputCodec.DequantizeYaw(f.ViewYaw), 0f);

            if (!_pendingPresses) return;
            _pendingPresses = false;
            JumpPressed = NetInputCodec.ConsumePress(ref _jump, f.JumpCount);
            DodgePressed = NetInputCodec.ConsumePress(ref _dodge, f.DodgeCount);
            AttackPressed = NetInputCodec.ConsumePress(ref _light, f.LightCount);
            HeavyAttackPressed = NetInputCodec.ConsumePress(ref _heavy, f.HeavyCount);
            SwitchWeaponPressed = NetInputCodec.ConsumePress(ref _switch, f.SwitchCount);
        }
    }
}
