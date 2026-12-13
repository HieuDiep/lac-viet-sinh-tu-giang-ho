namespace LacViet.Progression
{
    /// <summary>Something that drops loot when it dies (a beast, a rival). Read by the survival match glue.</summary>
    public interface ILootSource
    {
        LootTable Loot { get; }
        /// <summary>XP for the player when the player lands the killing blow.</summary>
        int XpReward { get; }
        bool IsBeast { get; }
        string DisplayName { get; }
    }
}
