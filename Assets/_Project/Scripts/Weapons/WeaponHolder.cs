using System;
using LacViet.Combat;
using LacViet.Core;
using UnityEngine;

namespace LacViet.Weapons
{
    /// <summary>
    /// Connects a Fighter to a WeaponInventory: Interact picks up the nearest weapon, Switch cycles slots.
    /// Runs before the Fighter so a new weapon is used in the same frame.
    /// </summary>
    [DefaultExecutionOrder(5)]
    [RequireComponent(typeof(Fighter))]
    public sealed class WeaponHolder : MonoBehaviour
    {
        [Tooltip("Weapons given at spawn (optional).")]
        [SerializeField] private WeaponConfig[] startingWeapons;
        [Tooltip("Seconds a dropped weapon cannot be picked up again.")]
        [SerializeField] private float droppedPickupDelay = 1f;
        [SerializeField] private bool autoTick = true;

        private Fighter _fighter;
        private WeaponInventory _inventory;
        private IActionInputSource _input;

        public event Action<WeaponConfig> PickedUp;
        public event Action<WeaponConfig> Dropped;

        public WeaponInventory Inventory => _inventory;
        public Fighter Fighter => _fighter;
        public bool AutoTick { get => autoTick; set => autoTick = value; }

        /// <summary>Nearest weapon that Interact would pick up right now (for HUD prompts and bots).</summary>
        public WeaponPickup NearbyPickup =>
            _fighter != null && _fighter.Config != null ? WeaponPickup.FindNearest(transform.position, _fighter.Config.pickupRadius) : null;

        public void Setup(Fighter fighter, IActionInputSource input, WeaponConfig[] starting = null)
        {
            _fighter = fighter;
            _input = input;
            if (starting != null) startingWeapons = starting;
            Initialize();
        }

        private void Awake()
        {
            if (_fighter == null) _fighter = GetComponent<Fighter>();
        }

        private void Start()
        {
            if (_inventory == null) Initialize();
        }

        private void Initialize()
        {
            if (_fighter == null || _fighter.Config == null) return;
            if (_input == null) _input = _fighter.ActionInput;
            _inventory = new WeaponInventory(_fighter.Config.weaponSlots);
            if (startingWeapons != null)
                for (int i = 0; i < startingWeapons.Length; i++) _inventory.Add(startingWeapons[i]);
            ApplyEquipped();
        }

        private void Update()
        {
            if (autoTick) Tick();
        }

        public void Tick()
        {
            if (_inventory == null) Initialize();
            if (_inventory == null || _fighter == null || !_fighter.IsAlive) return;
            if (_input == null) _input = _fighter.ActionInput;
            if (_input == null) return;

            bool free = !_fighter.IsAttacking && !_fighter.IsStunned;
            if (_input.InteractPressed && free) TryPickupNearest();
            if (_input.SwitchWeaponPressed && free && _inventory.CycleNext()) ApplyEquipped();
        }

        public bool TryPickupNearest()
        {
            WeaponPickup pickup = NearbyPickup;
            if (pickup == null) return false;
            WeaponConfig weapon = pickup.Take();
            WeaponConfig dropped = _inventory.Add(weapon);
            if (dropped != null) DropInWorld(dropped);
            ApplyEquipped();
            PickedUp?.Invoke(weapon);
            return true;
        }

        /// <summary>Drops every weapon at the holder's feet (on death in Battle Royale).</summary>
        public void DropAll()
        {
            if (_inventory == null) return;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                WeaponConfig w = _inventory.GetSlot(i);
                if (w != null) DropInWorld(w);
            }
            _inventory.Clear();
            ApplyEquipped();
        }

        private void DropInWorld(WeaponConfig weapon)
        {
            Vector3 offset = transform.right * 0.6f + Vector3.up * 0.05f;
            WeaponPickup.Spawn(weapon, transform.position + offset, droppedPickupDelay);
            Dropped?.Invoke(weapon);
        }

        private void ApplyEquipped() => _fighter.SetWeapon(_inventory.Equipped);
    }
}
