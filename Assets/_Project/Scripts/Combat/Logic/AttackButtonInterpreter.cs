namespace LacViet.Combat
{
    /// <summary>
    /// Turns one attack button into light/heavy presses: a tap fires a light attack on release,
    /// holding past <c>heavyHoldTime</c> fires one heavy attack. Pure C# so it is unit-tested.
    /// </summary>
    public sealed class AttackButtonInterpreter
    {
        private bool _wasHeld;
        private float _holdTime;
        private bool _heavyFired;

        public bool LightPressed { get; private set; }
        public bool HeavyPressed { get; private set; }

        public void Tick(bool held, float dt, float heavyHoldTime)
        {
            LightPressed = false;
            HeavyPressed = false;

            if (held && !_wasHeld)
            {
                _holdTime = 0f;
                _heavyFired = false;
            }

            if (held)
            {
                _holdTime += dt;
                if (!_heavyFired && _holdTime >= heavyHoldTime)
                {
                    HeavyPressed = true;
                    _heavyFired = true;
                }
            }
            else if (_wasHeld && !_heavyFired)
            {
                LightPressed = true;
            }

            _wasHeld = held;
        }

        public void Reset()
        {
            _wasHeld = false;
            _holdTime = 0f;
            _heavyFired = false;
            LightPressed = HeavyPressed = false;
        }
    }
}
