using LacViet.Combat;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Shows the model of the equipped weapon in the right hand (one child per <see cref="WeaponType"/>) and hides the
    /// decorative sheathed sword while a weapon is drawn. Presentation only; reacts to Fighter.WeaponChanged, no Update.
    /// </summary>
    public sealed class HeldWeaponVisual : MonoBehaviour
    {
        [SerializeField] private Fighter fighter;
        [Tooltip("Index = (int)WeaponType. Null entries show nothing (e.g. Unarmed).")]
        [SerializeField] private GameObject[] modelsByType = new GameObject[0];
        [Tooltip("Optional sheathed sword on the back, shown only while unarmed.")]
        [SerializeField] private GameObject sheathed;

        public void Setup(Fighter target, GameObject[] models, GameObject sheathedModel)
        {
            fighter = target;
            modelsByType = models ?? new GameObject[0];
            sheathed = sheathedModel;
            Apply(fighter != null ? fighter.Weapon : null);
        }

        /// <summary>The model currently shown in hand, or null.</summary>
        public GameObject ShownModel
        {
            get
            {
                foreach (GameObject m in modelsByType)
                    if (m != null && m.activeSelf) return m;
                return null;
            }
        }

        private void OnEnable()
        {
            if (fighter == null) fighter = GetComponentInParent<Fighter>();
            if (fighter == null) return;
            fighter.WeaponChanged += Apply;
            Apply(fighter.Weapon);
        }

        private void OnDisable()
        {
            if (fighter != null) fighter.WeaponChanged -= Apply;
        }

        private void Apply(WeaponConfig weapon)
        {
            int type = weapon != null ? (int)weapon.type : 0;
            bool armed = false;
            for (int i = 0; i < modelsByType.Length; i++)
            {
                if (modelsByType[i] == null) continue;
                bool show = i == type && type != (int)WeaponType.Unarmed;
                modelsByType[i].SetActive(show);
                armed |= show;
            }
            if (sheathed != null) sheathed.SetActive(!armed);
        }
    }
}
