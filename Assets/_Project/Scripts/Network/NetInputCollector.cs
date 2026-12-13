using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// Client side: folds per-frame input into the next <see cref="NetInputFrame"/>. Presses are counted every rendered
    /// frame, so a tap between two network ticks is still sent. Pure C#; unit tested.
    /// </summary>
    public sealed class NetInputCollector
    {
        private uint _sequence;
        private byte _jump, _dodge, _light, _heavy, _switch;

        public Vector2 Move;
        public float ViewYaw;
        public bool Sprint, Block, JumpHeld;

        /// <summary>Records one rendered frame of edge input.</summary>
        public void AddPresses(bool jump, bool dodge, bool light, bool heavy, bool switchWeapon)
        {
            if (jump) _jump++;
            if (dodge) _dodge++;
            if (light) _light++;
            if (heavy) _heavy++;
            if (switchWeapon) _switch++;
        }

        /// <summary>Builds the frame to send this tick (sequence increases by one per call).</summary>
        public NetInputFrame NextFrame()
        {
            _sequence++;
            byte held = 0;
            if (Sprint) held |= NetButtons.Sprint;
            if (Block) held |= NetButtons.Block;
            if (JumpHeld) held |= NetButtons.JumpHeld;
            Vector2 m = Vector2.ClampMagnitude(Move, 1f);
            return new NetInputFrame
            {
                Sequence = _sequence,
                MoveX = NetInputCodec.QuantizeAxis(m.x),
                MoveY = NetInputCodec.QuantizeAxis(m.y),
                ViewYaw = NetInputCodec.QuantizeYaw(ViewYaw),
                Held = held,
                JumpCount = _jump, DodgeCount = _dodge, LightCount = _light, HeavyCount = _heavy, SwitchCount = _switch,
            };
        }

        /// <summary>Releases held buttons and the stick (menu open, focus lost).</summary>
        public void ReleaseAll()
        {
            Move = Vector2.zero;
            Sprint = Block = JumpHeld = false;
        }
    }
}
