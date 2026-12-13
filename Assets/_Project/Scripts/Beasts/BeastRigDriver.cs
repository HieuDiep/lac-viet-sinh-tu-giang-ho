using LacViet.Art;
using LacViet.Combat;
using UnityEngine;

namespace LacViet.Beasts
{
    /// <summary>
    /// T-085: plays the T-046 beast model (<see cref="BeastRig"/>) from the beast's combat events.
    /// Attack started → bite/pounce, died → death fall, revived/respawned → rest pose.
    /// Gait speed is measured by the rig itself from how far the model moves each frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BeastRigDriver : MonoBehaviour
    {
        [SerializeField] private Fighter fighter;
        [SerializeField] private BeastController beast;
        [SerializeField] private BeastRig rig;

        private bool _subscribed;

        public BeastRig Rig => rig;

        public void Setup(Fighter owner, BeastController controller, BeastRig model)
        {
            Unsubscribe();
            fighter = owner;
            beast = controller;
            rig = model;
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable()
        {
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (beast == null) beast = GetComponent<BeastController>();
            if (rig == null) rig = GetComponentInChildren<BeastRig>();
            Subscribe();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (_subscribed) return;
            if (fighter != null)
            {
                fighter.AttackStarted += OnAttackStarted;
                fighter.Died += OnDied;
                fighter.Revived += OnRevived;
            }
            if (beast != null) beast.Respawned += OnRespawned;
            _subscribed = true;
            if (fighter != null && fighter.Health != null && !fighter.IsAlive && rig != null) rig.Die();
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (fighter != null)
            {
                fighter.AttackStarted -= OnAttackStarted;
                fighter.Died -= OnDied;
                fighter.Revived -= OnRevived;
            }
            if (beast != null) beast.Respawned -= OnRespawned;
            _subscribed = false;
        }

        private void OnAttackStarted(AttackData attack, int comboIndex, bool heavy)
        {
            if (rig != null) rig.Attack();
        }

        private void OnDied()
        {
            if (rig != null) rig.Die();
        }

        private void OnRevived()
        {
            if (rig != null) rig.Revive();
        }

        private void OnRespawned(BeastController _)
        {
            if (rig == null) return;
            rig.Revive();
            // The respawn teleports the beast to its den: re-enabling resets the rig's last position so the
            // jump is not read as a sprint.
            rig.enabled = false;
            rig.enabled = true;
        }
    }
}
