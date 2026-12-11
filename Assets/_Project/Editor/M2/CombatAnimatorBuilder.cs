using LacViet.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds Assets/_Project/Animations/Fighter.controller: the M1 locomotion graph (PlayerAnimatorBuilder) plus combat
    /// states driven by FighterAnimatorBridge (ARCHITECTURE §6). Clips are Quaternius UAL 1/2 (CC0, ASSET_REGISTER A-001/A-002).
    /// Attack states play at "AttackSpeed" × clip length, and the bridge sets AttackSpeed = 1 / attack duration,
    /// so each swing lasts exactly windup + active + recovery of the attack in the weapon config.
    /// </summary>
    public static class CombatAnimatorBuilder
    {
        public const string ControllerPath = "Assets/_Project/Animations/Fighter.controller";

        public const string AttackStatePrefix = "Attack";
        public const string PunchStatePrefix = "Punch";
        public const string HeavyState = "HeavyAttack";
        public const string BlockState = "Block";
        public const string ParryState = "Parry";
        public const string HitState = "Hit";
        public const string StunnedState = "Stunned";
        public const string DeathState = "Death";

        /// <summary>Sword combo clips, one per combo step (index wraps by ComboIndex % 3).</summary>
        public static readonly string[] SwordComboClips = { "Sword_Regular_A", "Sword_Regular_B", "Sword_Regular_C" };
        public static readonly string[] PunchComboClips = { "Punch_Jab", "Punch_Cross" };

        [MenuItem("LacViet/Build/Fighter Animator Controller")]
        public static void BuildMenu() => Build(
            AssetDatabase.LoadAssetAtPath<MovementConfig>(M1SceneBuilder.MovementConfigPath),
            AssetDatabase.LoadAssetAtPath<CharacterAnimationConfig>(M1SceneBuilder.AnimationConfigPath));

        public static AnimatorController Build(MovementConfig movement, CharacterAnimationConfig anim)
        {
            AnimatorController ac = PlayerAnimatorBuilder.Build(movement, anim, ControllerPath);

            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("HeavyAttack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("ComboIndex", AnimatorControllerParameterType.Int);
            ac.AddParameter("WeaponType", AnimatorControllerParameterType.Int);
            ac.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ac.AddParameter("Blocking", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Parried", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState loco = sm.defaultState;

            // Light attacks: armed (WeaponType > 0) uses the sword combo, unarmed the punches.
            for (int i = 0; i < SwordComboClips.Length; i++)
            {
                AnimatorState s = AttackState(sm, AttackStatePrefix + i, SwordComboClips[i], new Vector3(-250, -200 + 70 * i));
                AnimatorStateTransition t = sm.AddAnyStateTransition(s);
                t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                t.AddCondition(AnimatorConditionMode.Greater, 0, "WeaponType");
                if (i < SwordComboClips.Length - 1) t.AddCondition(AnimatorConditionMode.Equals, i, "ComboIndex");
                else t.AddCondition(AnimatorConditionMode.Greater, i - 1, "ComboIndex"); // index 2 and above
                Quick(t, 0.06f, true);
                BackToLocomotion(s, loco);
            }
            for (int i = 0; i < PunchComboClips.Length; i++)
            {
                AnimatorState s = AttackState(sm, PunchStatePrefix + i, PunchComboClips[i], new Vector3(-250, 30 + 70 * i));
                AnimatorStateTransition t = sm.AddAnyStateTransition(s);
                t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                t.AddCondition(AnimatorConditionMode.Equals, 0, "WeaponType");
                // Even combo steps jab, odd steps cross.
                if (i == 0) t.AddCondition(AnimatorConditionMode.Less, 1, "ComboIndex");
                else t.AddCondition(AnimatorConditionMode.Greater, 0, "ComboIndex");
                Quick(t, 0.06f, true);
                BackToLocomotion(s, loco);
            }

            AnimatorState heavy = AttackState(sm, HeavyState, "Sword_Attack", new Vector3(-250, 200));
            AnimatorStateTransition th = sm.AddAnyStateTransition(heavy);
            th.AddCondition(AnimatorConditionMode.If, 0, "HeavyAttack");
            Quick(th, 0.06f, false);
            BackToLocomotion(heavy, loco);

            // Guard held: Sword_Block pose while Blocking stays true.
            AnimatorState block = sm.AddState(BlockState, new Vector3(50, 300));
            block.motion = PlayerAnimatorBuilder.Require("Sword_Block");
            AnimatorStateTransition tb = loco.AddTransition(block);
            tb.AddCondition(AnimatorConditionMode.If, 0, "Blocking");
            Quick(tb, 0.08f, false);
            AnimatorStateTransition tbOut = block.AddTransition(loco);
            tbOut.AddCondition(AnimatorConditionMode.IfNot, 0, "Blocking");
            Quick(tbOut, 0.1f, false);

            // Successful parry by this fighter: replay the block clip quickly as a deflection.
            AnimatorState parry = sm.AddState(ParryState, new Vector3(300, 380));
            parry.motion = block.motion;
            parry.speed = 1.6f;
            AnimatorStateTransition tp = sm.AddAnyStateTransition(parry);
            tp.AddCondition(AnimatorConditionMode.If, 0, "Parried");
            tp.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(tp, 0.04f, true);
            AnimatorStateTransition tpBlock = parry.AddTransition(block);
            tpBlock.hasExitTime = true; tpBlock.exitTime = 0.8f; tpBlock.duration = 0.08f;
            tpBlock.AddCondition(AnimatorConditionMode.If, 0, "Blocking");
            AnimatorStateTransition tpLoco = parry.AddTransition(loco);
            tpLoco.hasExitTime = true; tpLoco.exitTime = 0.8f; tpLoco.duration = 0.1f;
            tpLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "Blocking");

            // Clean hit taken.
            AnimatorState hit = sm.AddState(HitState, new Vector3(550, 300));
            hit.motion = PlayerAnimatorBuilder.Require("Hit_Chest");
            AnimatorStateTransition thit = sm.AddAnyStateTransition(hit);
            thit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
            thit.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(thit, 0.05f, true);
            BackToLocomotion(hit, loco);

            // Stunned (parried or guard broken): knocked back until the stun ends.
            AnimatorState stun = sm.AddState(StunnedState, new Vector3(800, 300));
            stun.motion = PlayerAnimatorBuilder.Require("Hit_Knockback");
            AnimatorStateTransition ts = sm.AddAnyStateTransition(stun);
            ts.AddCondition(AnimatorConditionMode.If, 0, "Stunned");
            ts.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(ts, 0.05f, false);
            AnimatorStateTransition tsOut = stun.AddTransition(loco);
            tsOut.AddCondition(AnimatorConditionMode.IfNot, 0, "Stunned");
            Quick(tsOut, 0.15f, false);

            // Death holds the last frame; revive (Dead false) returns to locomotion.
            AnimatorState death = sm.AddState(DeathState, new Vector3(800, 450));
            death.motion = PlayerAnimatorBuilder.Require("Death01");
            AnimatorStateTransition td = sm.AddAnyStateTransition(death);
            td.AddCondition(AnimatorConditionMode.If, 0, "Dead");
            Quick(td, 0.1f, false);
            AnimatorStateTransition tdOut = death.AddTransition(loco);
            tdOut.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Quick(tdOut, 0.1f, false);

            // Jump/roll any-state transitions from M1 must not cancel death.
            foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            {
                if (t.destinationState != null &&
                    (t.destinationState.name == PlayerAnimatorBuilder.JumpStartState || t.destinationState.name == PlayerAnimatorBuilder.RollState))
                    t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            }

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CombatAnimatorBuilder] {ControllerPath}: {sm.states.Length} states, {sm.anyStateTransitions.Length} any-state transitions");
            return ac;
        }

        private static AnimatorState AttackState(AnimatorStateMachine sm, string name, string clipName, Vector3 pos)
        {
            AnimationClip clip = PlayerAnimatorBuilder.Require(clipName);
            AnimatorState s = sm.AddState(name, pos);
            s.motion = clip;
            // speed × AttackSpeed (= 1 / duration) makes the clip last exactly the attack's duration.
            s.speed = Mathf.Max(0.01f, clip.length);
            s.speedParameter = "AttackSpeed";
            s.speedParameterActive = true;
            return s;
        }

        private static void BackToLocomotion(AnimatorState s, AnimatorState loco)
        {
            AnimatorStateTransition t = s.AddTransition(loco);
            t.hasExitTime = true;
            t.exitTime = 0.92f;
            t.duration = 0.08f;
        }

        private static void Quick(AnimatorStateTransition t, float duration, bool canSelf)
        {
            t.hasExitTime = false;
            t.duration = duration;
            t.interruptionSource = TransitionInterruptionSource.None;
            t.canTransitionToSelf = canSelf;
        }
    }
}
