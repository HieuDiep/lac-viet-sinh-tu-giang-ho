namespace LacViet.Combat
{
    public struct QingGongOutput
    {
        /// <summary>Vertical speed to launch with this tick (0 = none).</summary>
        public float LaunchSpeed;
        public bool Gliding;
    }

    /// <summary>
    /// Khinh công rules (pure C#): inner power, limited air jumps, glide that caps fall speed while the jump button is held.
    /// </summary>
    public sealed class QingGongState
    {
        private readonly QingGongConfig _config;
        private float _airTime;

        public QingGongState(QingGongConfig config)
        {
            _config = config;
            Power = new ResourcePool(config.maxInnerPower, config.regenPerSecond, config.regenDelay);
        }

        public ResourcePool Power { get; private set; }
        public int AirJumpsUsed { get; private set; }
        public bool IsGliding { get; private set; }

        public QingGongOutput Tick(float dt, bool grounded, bool jumpPressed, bool jumpHeld, float verticalSpeed)
        {
            var o = new QingGongOutput();
            Power.Tick(dt);

            if (grounded)
            {
                _airTime = 0f;
                AirJumpsUsed = 0;
                IsGliding = false;
                return o;
            }

            _airTime += dt;

            if (jumpPressed && _airTime >= _config.airJumpMinAirTime && AirJumpsUsed < _config.airJumps
                && Power.TrySpend(_config.airJumpCost))
            {
                AirJumpsUsed++;
                IsGliding = false;
                o.LaunchSpeed = _config.airJumpVelocity;
                return o;
            }

            bool glide = jumpHeld && !jumpPressed && verticalSpeed < 0f && !Power.IsEmpty;
            if (glide) Power.Spend(_config.glideCostPerSecond * dt);
            IsGliding = glide;
            o.Gliding = glide;
            return o;
        }

        public void Reset()
        {
            _airTime = 0f;
            AirJumpsUsed = 0;
            IsGliding = false;
            Power.Refill();
        }
    }
}
