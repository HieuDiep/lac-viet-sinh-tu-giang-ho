using System.Collections.Generic;
using LacViet.Combat;
using UnityEngine;

namespace LacViet.Progression
{
    /// <summary>
    /// Turns forged weapons into runtime WeaponConfig instances (copies of the base weapon with scaled damage),
    /// so combat code stays unaware of forging. Instances are destroyed with <see cref="Dispose"/>.
    /// </summary>
    public sealed class ForgedWeaponFactory
    {
        private readonly List<Object> _created = new List<Object>();
        private readonly Dictionary<WeaponConfig, int> _uidByWeapon = new Dictionary<WeaponConfig, int>();

        public WeaponConfig Create(ProgressionService service, OwnedWeapon owned)
        {
            BlueprintDef b = service.Config.FindBlueprint(owned.blueprintId);
            if (b == null || b.baseWeapon == null) return null;
            WeaponConfig w = Scale(b.baseWeapon, service.WeaponDamageMultiplier(owned));
            w.name = service.WeaponName(owned);
            w.displayName = w.name;
            w.weaponId = b.baseWeapon.weaponId + "#" + owned.uid;
            _uidByWeapon[w] = owned.uid;
            return w;
        }

        /// <summary>Copy of <paramref name="source"/> with every attack's damage multiplied.</summary>
        public WeaponConfig Scale(WeaponConfig source, float multiplier)
        {
            WeaponConfig w = Object.Instantiate(source);
            w.combo = new AttackData[source.combo != null ? source.combo.Length : 0];
            for (int i = 0; i < w.combo.Length; i++) w.combo[i] = ScaledAttack(source.combo[i], multiplier);
            w.heavy = ScaledAttack(source.heavy, multiplier);
            _created.Add(w);
            return w;
        }

        /// <summary>Uid of the forged weapon behind a runtime config, or 0.</summary>
        public int UidOf(WeaponConfig w) => w != null && _uidByWeapon.TryGetValue(w, out int uid) ? uid : 0;

        private static AttackData ScaledAttack(AttackData a, float m)
        {
            if (a == null) return null;
            AttackData c = a.Clone();
            c.damage = a.damage * m;
            return c;
        }

        public void Dispose()
        {
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
            _uidByWeapon.Clear();
        }
    }
}
