namespace LacViet.Gameplay
{
    public enum MatchOutcome { Playing, Victory, Defeat }

    /// <summary>
    /// Pure rules for the offline arena match (M2 play test, before M4 Battle Royale): the player wins by defeating
    /// every opponent and loses when they fall. No respawns. Kept free of Unity types so it can run on a server.
    /// </summary>
    public sealed class ArenaMatchRules
    {
        public int OpponentCount { get; }
        public int Defeated { get; private set; }
        public MatchOutcome Outcome { get; private set; } = MatchOutcome.Playing;
        public float ElapsedSeconds { get; private set; }

        public ArenaMatchRules(int opponentCount)
        {
            OpponentCount = opponentCount < 0 ? 0 : opponentCount;
        }

        /// <summary>Advance one frame. Returns true on the frame the outcome is decided.</summary>
        public bool Tick(float dt, bool playerAlive, int opponentsAlive)
        {
            if (Outcome != MatchOutcome.Playing) return false;
            ElapsedSeconds += dt;
            int alive = opponentsAlive < 0 ? 0 : (opponentsAlive > OpponentCount ? OpponentCount : opponentsAlive);
            Defeated = OpponentCount - alive;
            if (!playerAlive) Outcome = MatchOutcome.Defeat;
            else if (OpponentCount > 0 && alive == 0) Outcome = MatchOutcome.Victory;
            return Outcome != MatchOutcome.Playing;
        }
    }
}
