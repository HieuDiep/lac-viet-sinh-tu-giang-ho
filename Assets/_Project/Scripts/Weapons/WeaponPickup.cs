using System.Collections.Generic;
using LacViet.Combat;
using UnityEngine;

namespace LacViet.Weapons
{
    /// <summary>A weapon lying in the world. Registered in a static list so holders and bots find it without scene searches.</summary>
    public sealed class WeaponPickup : MonoBehaviour
    {
        private static readonly List<WeaponPickup> s_Active = new List<WeaponPickup>(64);
        public static IReadOnlyList<WeaponPickup> Active => s_Active;

        [SerializeField] private WeaponConfig weapon;
        [Tooltip("Seconds after being dropped before it can be picked up again (stops instant re-pickup).")]
        [SerializeField] private float pickupDelay;

        private float _availableAt;

        public WeaponConfig Weapon => weapon;
        public bool IsAvailable => isActiveAndEnabled && weapon != null && Time.time >= _availableAt;

        public void Setup(WeaponConfig weaponConfig, float delaySeconds)
        {
            weapon = weaponConfig;
            pickupDelay = delaySeconds;
            _availableAt = Time.time + delaySeconds;
        }

        private void OnEnable()
        {
            if (!s_Active.Contains(this)) s_Active.Add(this);
            _availableAt = Time.time + pickupDelay;
        }

        private void OnDisable() => s_Active.Remove(this);

        /// <summary>Removes the pickup from the world and returns its weapon.</summary>
        public WeaponConfig Take()
        {
            WeaponConfig w = weapon;
            gameObject.SetActive(false);
            return w;
        }

        /// <summary>Nearest available pickup within <paramref name="radius"/> of <paramref name="position"/>, or null.</summary>
        public static WeaponPickup FindNearest(Vector3 position, float radius)
        {
            WeaponPickup best = null;
            float bestSqr = radius * radius;
            for (int i = 0; i < s_Active.Count; i++)
            {
                WeaponPickup p = s_Active[i];
                if (p == null || !p.IsAvailable) continue;
                float sqr = (p.transform.position - position).sqrMagnitude;
                if (sqr > bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            return best;
        }

        /// <summary>
        /// Spawns a pickup for <paramref name="weapon"/>. Uses the weapon's pickup prefab, or a PLACEHOLDER box
        /// (Docs/ASSET_REGISTER.md A-007) when none is assigned.
        /// </summary>
        public static WeaponPickup Spawn(WeaponConfig weapon, Vector3 position, float pickupDelaySeconds)
        {
            GameObject go;
            if (weapon.pickupPrefab != null)
            {
                go = Instantiate(weapon.pickupPrefab, position, Quaternion.identity);
            }
            else
            {
                go = new GameObject("Pickup_" + weapon.weaponId);
                go.transform.position = position;
                var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "PH_WeaponVisual";
                Collider c = visual.GetComponent<Collider>();
                if (c != null) Destroy(c);
                visual.transform.SetParent(go.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                visual.transform.localScale = new Vector3(0.12f, 0.12f, Mathf.Max(0.6f, weapon.OpeningRange * 0.5f));
            }
            WeaponPickup pickup = go.GetComponent<WeaponPickup>();
            if (pickup == null) pickup = go.AddComponent<WeaponPickup>();
            pickup.Setup(weapon, pickupDelaySeconds);
            return pickup;
        }
    }
}
