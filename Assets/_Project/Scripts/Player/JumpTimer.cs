namespace LacViet.Player
{
    /// <summary>
    /// Coyote time + jump buffer. Call <see cref="Tick"/> once per simulation step; it returns true on the
    /// step the character should leave the ground.
    /// </summary>
    public sealed class JumpTimer
    {
        private readonly float _coyoteTime;
        private readonly float _bufferTime;
        private float _coyoteLeft;
        private float _bufferLeft;

        public JumpTimer(float coyoteTime, float bufferTime)
        {
            _coyoteTime = coyoteTime;
            _bufferTime = bufferTime;
        }

        public bool HasBufferedJump => _bufferLeft > 0f;

        public bool Tick(float dt, bool grounded, bool jumpPressed)
        {
            if (grounded) _coyoteLeft = _coyoteTime;
            else _coyoteLeft -= dt;

            if (jumpPressed) _bufferLeft = _bufferTime;
            else _bufferLeft -= dt;

            // A press is valid while grounded, or within coyote time of leaving the ground.
            bool canJump = grounded || _coyoteLeft > 0f;
            if (_bufferLeft > 0f && canJump)
            {
                _bufferLeft = 0f;
                _coyoteLeft = 0f; // no second jump from the same ground contact
                return true;
            }
            return false;
        }

        /// <summary>Clear after a jump so the next grounded frame of the same take-off cannot re-trigger.</summary>
        public void Reset()
        {
            _coyoteLeft = 0f;
            _bufferLeft = 0f;
        }
    }
}
