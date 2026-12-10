using LacViet.Combat;

namespace LacViet.Weapons
{
    /// <summary>
    /// Weapon slots + bare hands (GAME_DESIGN §4). Pure C#.
    /// Picking up fills an empty slot; with all slots full the equipped weapon (or slot 0 when bare-handed) is swapped out.
    /// </summary>
    public sealed class WeaponInventory
    {
        private readonly WeaponConfig[] _slots;

        public WeaponInventory(int slotCount)
        {
            _slots = new WeaponConfig[slotCount < 1 ? 1 : slotCount];
            EquippedSlot = -1;
        }

        public int SlotCount => _slots.Length;
        /// <summary>-1 = bare hands.</summary>
        public int EquippedSlot { get; private set; }
        public WeaponConfig Equipped => EquippedSlot >= 0 ? _slots[EquippedSlot] : null;
        public WeaponConfig GetSlot(int index) => _slots[index];

        public int Count
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _slots.Length; i++) if (_slots[i] != null) n++;
                return n;
            }
        }

        /// <summary>Adds a weapon and equips it. Returns the weapon that had to be dropped, or null.</summary>
        public WeaponConfig Add(WeaponConfig weapon)
        {
            if (weapon == null) return null;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) continue;
                _slots[i] = weapon;
                EquippedSlot = i;
                return null;
            }

            int replace = EquippedSlot >= 0 ? EquippedSlot : 0;
            WeaponConfig dropped = _slots[replace];
            _slots[replace] = weapon;
            EquippedSlot = replace;
            return dropped;
        }

        /// <summary>Bare hands → slot 0 → slot 1 → … → bare hands, skipping empty slots. Returns true if the selection changed.</summary>
        public bool CycleNext()
        {
            int start = EquippedSlot;
            int i = EquippedSlot;
            for (int step = 0; step <= _slots.Length; step++)
            {
                i++;
                if (i >= _slots.Length) i = -1;
                if (i == -1 || _slots[i] != null) break;
            }
            EquippedSlot = i;
            return EquippedSlot != start;
        }

        public void Equip(int slot)
        {
            if (slot < 0 || slot >= _slots.Length || _slots[slot] == null) EquippedSlot = -1;
            else EquippedSlot = slot;
        }

        /// <summary>Removes the equipped weapon and returns it (bare hands afterwards).</summary>
        public WeaponConfig DropEquipped()
        {
            if (EquippedSlot < 0) return null;
            WeaponConfig w = _slots[EquippedSlot];
            _slots[EquippedSlot] = null;
            EquippedSlot = -1;
            return w;
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i] = null;
            EquippedSlot = -1;
        }
    }
}
