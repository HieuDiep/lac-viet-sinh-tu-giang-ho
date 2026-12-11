namespace LacViet.Combat
{
    /// <summary>
    /// Block / parry timing. Raising the guard opens a short parry window; a new window is only granted after
    /// a cooldown, so mashing the block button does not give permanent parries.
    /// </summary>
    public sealed class GuardState
    {
        private readonly float _parryWindow;
        private readonly float _parryCooldown;
        private float _cooldownLeft;
        private bool _windowEligible;

        public GuardState(float parryWindow, float parryCooldown)
        {
            _parryWindow = parryWindow;
            _parryCooldown = parryCooldown;
        }

        public bool IsBlocking { get; private set; }
        /// <summary>Seconds since the guard was raised.</summary>
        public float BlockTime { get; private set; }
        public bool IsParryWindow => IsBlocking && _windowEligible && BlockTime <= _parryWindow;

        public void Tick(float dt, bool wantBlock, bool canBlock)
        {
            _cooldownLeft -= dt;
            bool block = wantBlock && canBlock;
            if (block && !IsBlocking)
            {
                BlockTime = 0f;
                _windowEligible = _cooldownLeft <= 0f;
                if (_windowEligible) _cooldownLeft = _parryCooldown;
            }
            else if (block)
            {
                BlockTime += dt;
            }
            IsBlocking = block;
        }

        public void Cancel()
        {
            IsBlocking = false;
            BlockTime = 0f;
        }
    }
}
