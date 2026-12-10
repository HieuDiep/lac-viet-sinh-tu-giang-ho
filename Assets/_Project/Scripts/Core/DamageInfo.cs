using UnityEngine;

namespace LacViet.Core
{
    /// <summary>One incoming hit. Plain data so it can be produced on a server later (ARCHITECTURE §8).</summary>
    public struct DamageInfo
    {
        /// <summary>Raw damage before block/armour.</summary>
        public float Amount;
        /// <summary>Stun applied to the defender on a clean hit (seconds).</summary>
        public float HitStun;
        /// <summary>Heavy (charged) attack: harder to block.</summary>
        public bool Heavy;
        /// <summary>Ignores block, parry and dodge invulnerability (e.g. poison zone).</summary>
        public bool Unblockable;
        /// <summary>Horizontal direction from the attacker towards the defender (normalised).</summary>
        public Vector3 Direction;
        public Vector3 Point;
        /// <summary>Instance id of the attacker (0 = environment).</summary>
        public int SourceId;

        public DamageInfo(float amount, float hitStun, bool heavy, Vector3 direction, Vector3 point, int sourceId)
        {
            Amount = amount;
            HitStun = hitStun;
            Heavy = heavy;
            Unblockable = false;
            Direction = direction;
            Point = point;
            SourceId = sourceId;
        }

        public static DamageInfo Environment(float amount)
        {
            var info = new DamageInfo(amount, 0f, false, Vector3.zero, Vector3.zero, 0);
            info.Unblockable = true;
            return info;
        }
    }

    public enum DamageResult
    {
        /// <summary>Nothing happened (already dead, zero damage).</summary>
        Ignored,
        /// <summary>Avoided by dodge invulnerability.</summary>
        Dodged,
        Hit,
        /// <summary>Blocked: reduced damage, stamina spent.</summary>
        Blocked,
        /// <summary>Block attempted without enough stamina: full damage and long stun.</summary>
        GuardBroken,
        /// <summary>Perfect block: no damage, attacker stunned.</summary>
        Parried,
        /// <summary>The hit reduced health to zero.</summary>
        Killed,
    }
}
