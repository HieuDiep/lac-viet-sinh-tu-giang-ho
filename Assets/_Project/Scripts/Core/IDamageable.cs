namespace LacViet.Core
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        DamageResult ApplyDamage(DamageInfo info);
    }
}
