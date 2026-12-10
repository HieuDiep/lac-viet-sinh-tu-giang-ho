using LacViet.Core;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>
    /// Pushes combat state to an Animator owned by the character agent (ARCHITECTURE §6).
    /// Parameters that the controller does not define are skipped, so a partial controller never logs warnings.
    /// </summary>
    public sealed class FighterAnimatorBridge : MonoBehaviour
    {
        [SerializeField] private Fighter fighter;
        [SerializeField] private Animator animator;

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HeavyHash = Animator.StringToHash("HeavyAttack");
        private static readonly int ComboIndexHash = Animator.StringToHash("ComboIndex");
        private static readonly int WeaponTypeHash = Animator.StringToHash("WeaponType");
        private static readonly int BlockingHash = Animator.StringToHash("Blocking");
        private static readonly int StunnedHash = Animator.StringToHash("Stunned");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int ParriedHash = Animator.StringToHash("Parried");
        private static readonly int DeadHash = Animator.StringToHash("Dead");

        private bool _hasAttack, _hasHeavy, _hasCombo, _hasWeaponType, _hasBlocking, _hasStunned, _hasHit, _hasParried, _hasDead;

        private void Awake()
        {
            if (fighter == null) fighter = GetComponentInParent<Fighter>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            CacheParameters();
        }

        private void CacheParameters()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == AttackHash) _hasAttack = true;
                else if (p.nameHash == HeavyHash) _hasHeavy = true;
                else if (p.nameHash == ComboIndexHash) _hasCombo = true;
                else if (p.nameHash == WeaponTypeHash) _hasWeaponType = true;
                else if (p.nameHash == BlockingHash) _hasBlocking = true;
                else if (p.nameHash == StunnedHash) _hasStunned = true;
                else if (p.nameHash == HitHash) _hasHit = true;
                else if (p.nameHash == ParriedHash) _hasParried = true;
                else if (p.nameHash == DeadHash) _hasDead = true;
            }
        }

        private void OnEnable()
        {
            if (fighter == null) return;
            fighter.AttackStarted += OnAttackStarted;
            fighter.DamageTaken += OnDamageTaken;
            fighter.WeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            if (fighter == null) return;
            fighter.AttackStarted -= OnAttackStarted;
            fighter.DamageTaken -= OnDamageTaken;
            fighter.WeaponChanged -= OnWeaponChanged;
        }

        private void LateUpdate()
        {
            if (animator == null || fighter == null) return;
            if (_hasBlocking) animator.SetBool(BlockingHash, fighter.IsBlocking);
            if (_hasStunned) animator.SetBool(StunnedHash, fighter.IsStunned);
            if (_hasDead) animator.SetBool(DeadHash, !fighter.IsAlive);
        }

        private void OnAttackStarted(AttackData attack, int comboIndex, bool heavy)
        {
            if (animator == null) return;
            if (_hasCombo) animator.SetInteger(ComboIndexHash, comboIndex);
            if (heavy && _hasHeavy) animator.SetTrigger(HeavyHash);
            else if (!heavy && _hasAttack) animator.SetTrigger(AttackHash);
        }

        private void OnDamageTaken(DamageOutcome outcome)
        {
            if (animator == null) return;
            if ((outcome.Result == DamageResult.Hit || outcome.Result == DamageResult.GuardBroken) && _hasHit) animator.SetTrigger(HitHash);
            if (outcome.Result == DamageResult.Parried && _hasParried) animator.SetTrigger(ParriedHash);
        }

        private void OnWeaponChanged(WeaponConfig weapon)
        {
            if (animator != null && _hasWeaponType && weapon != null) animator.SetInteger(WeaponTypeHash, (int)weapon.type);
        }
    }
}
