namespace LacViet.Combat
{
    public enum AttackPhase
    {
        None,
        /// <summary>Telegraph before the hit frames.</summary>
        Windup,
        /// <summary>Hit frames.</summary>
        Active,
        /// <summary>Follow-through; the next combo step or a heavy attack can cancel it.</summary>
        Recovery,
    }

    /// <summary>What happened during one <see cref="ComboController.Tick"/>.</summary>
    public struct ComboTickResult
    {
        public bool Started;
        public bool ActiveBegan;
        public bool ActiveEnded;
        public bool Finished;
        public AttackData Attack;
        public int ComboIndex;
        public bool Heavy;
    }

    /// <summary>
    /// Light combo chain + heavy attack timing. Presses are buffered for a short time; pressing in rhythm
    /// (during recovery, or shortly after it) continues the chain, pressing too late restarts it.
    /// Pure C#: the same code runs for players, bots and (later) the server.
    /// </summary>
    public sealed class ComboController
    {
        private readonly float _bufferTime;
        private readonly float _continueWindow;

        private WeaponConfig _weapon;
        private float _phaseTime;
        private float _bufLight;
        private float _bufHeavy;
        private float _sinceEnd = float.PositiveInfinity;
        private bool _lastWasHeavy;

        public ComboController(WeaponConfig weapon, float inputBufferTime, float comboContinueWindow)
        {
            _weapon = weapon;
            _bufferTime = inputBufferTime;
            _continueWindow = comboContinueWindow;
            ComboIndex = -1;
        }

        public WeaponConfig Weapon => _weapon;
        public AttackPhase Phase { get; private set; }
        public AttackData Current { get; private set; }
        public bool CurrentIsHeavy { get; private set; }
        /// <summary>Index of the current/last light attack in the chain; -1 when no chain is running.</summary>
        public int ComboIndex { get; private set; }
        /// <summary>Increments on every new swing (hit detection uses it to hit each target once per swing).</summary>
        public int SwingId { get; private set; }
        public float PhaseTime => _phaseTime;
        public bool IsBusy => Phase != AttackPhase.None;
        /// <summary>Windup or active: the fighter is committed and cannot move, block or dodge.</summary>
        public bool IsCommitted => Phase == AttackPhase.Windup || Phase == AttackPhase.Active;

        public void SetWeapon(WeaponConfig weapon)
        {
            _weapon = weapon;
            Cancel();
        }

        public void Cancel()
        {
            Phase = AttackPhase.None;
            Current = null;
            CurrentIsHeavy = false;
            ComboIndex = -1;
            _phaseTime = 0f;
            _bufLight = 0f;
            _bufHeavy = 0f;
            _sinceEnd = float.PositiveInfinity;
        }

        /// <param name="allowStart">False while stunned/blocking/dodging: presses stay buffered.</param>
        /// <param name="stamina">Available stamina; attacks that cost more do not start.</param>
        public ComboTickResult Tick(float dt, bool lightPressed, bool heavyPressed, bool allowStart, float stamina)
        {
            var r = new ComboTickResult();
            if (lightPressed) _bufLight = _bufferTime > 0f ? _bufferTime : dt;
            if (heavyPressed) _bufHeavy = _bufferTime > 0f ? _bufferTime : dt;

            if (Phase == AttackPhase.None)
            {
                _sinceEnd += dt;
            }
            else
            {
                _phaseTime += dt;
                if (Phase == AttackPhase.Windup && _phaseTime >= Current.windup)
                {
                    _phaseTime -= Current.windup;
                    Phase = AttackPhase.Active;
                    r.ActiveBegan = true;
                }
                if (Phase == AttackPhase.Active && _phaseTime >= Current.active)
                {
                    _phaseTime -= Current.active;
                    Phase = AttackPhase.Recovery;
                    r.ActiveEnded = true;
                }
                if (Phase == AttackPhase.Recovery && _phaseTime >= Current.recovery)
                {
                    _sinceEnd = _phaseTime - Current.recovery;
                    _phaseTime = 0f;
                    Phase = AttackPhase.None;
                    r.Finished = true;
                }
            }

            if (allowStart && _weapon != null && (Phase == AttackPhase.None || Phase == AttackPhase.Recovery))
            {
                if (_bufHeavy > 0f && _weapon.heavy != null && stamina >= _weapon.heavy.staminaCost)
                {
                    Begin(_weapon.heavy, -1, true, ref r);
                }
                else if (_bufLight > 0f && _weapon.ComboLength > 0)
                {
                    int next = NextLightIndex();
                    AttackData a = _weapon.combo[next];
                    if (a != null && stamina >= a.staminaCost) Begin(a, next, false, ref r);
                }
            }

            _bufLight -= dt;
            _bufHeavy -= dt;
            return r;
        }

        private int NextLightIndex()
        {
            if (ComboIndex < 0 || _lastWasHeavy) return 0;
            bool inRhythm = Phase == AttackPhase.Recovery || _sinceEnd <= _continueWindow;
            if (!inRhythm) return 0;
            int next = ComboIndex + 1;
            return next < _weapon.ComboLength ? next : 0;
        }

        private void Begin(AttackData attack, int comboIndex, bool heavy, ref ComboTickResult r)
        {
            Current = attack;
            CurrentIsHeavy = heavy;
            _lastWasHeavy = heavy;
            ComboIndex = heavy ? -1 : comboIndex;
            Phase = AttackPhase.Windup;
            _phaseTime = 0f;
            _sinceEnd = float.PositiveInfinity;
            _bufLight = 0f;
            _bufHeavy = 0f;
            SwingId++;

            r.Started = true;
            r.Attack = attack;
            r.ComboIndex = ComboIndex;
            r.Heavy = heavy;
        }
    }
}
