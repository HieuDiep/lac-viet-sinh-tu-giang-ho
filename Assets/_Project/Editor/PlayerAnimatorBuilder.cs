using System.IO;
using LacViet.Art.EditorTools;
using LacViet.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds Assets/_Project/Animations/Player.controller from the Quaternius UAL clips (CC0).
    /// Regenerated from code so it stays reproducible; thresholds come from MovementConfig and
    /// CharacterAnimationConfig, never typed into the controller by hand.
    /// </summary>
    public static class PlayerAnimatorBuilder
    {
        public const string ControllerPath = "Assets/_Project/Animations/Player.controller";

        public const string LocomotionState = "Locomotion";
        public const string JumpStartState = "JumpStart";
        public const string FallState = "JumpLoop";
        public const string LandState = "JumpLand";
        public const string RollState = "Roll";

        [MenuItem("LacViet/Build/Player Animator Controller")]
        public static void BuildMenu() => Build(
            AssetDatabase.LoadAssetAtPath<MovementConfig>(M1SceneBuilder.MovementConfigPath),
            AssetDatabase.LoadAssetAtPath<CharacterAnimationConfig>(M1SceneBuilder.AnimationConfigPath));

        public static AnimatorController Build(MovementConfig movement, CharacterAnimationConfig anim)
            => Build(movement, anim, ControllerPath);

        /// <summary>Builds the locomotion controller at <paramref name="path"/> (M2 extends a copy with combat states).</summary>
        public static AnimatorController Build(MovementConfig movement, CharacterAnimationConfig anim, string path)
        {
            if (movement == null || anim == null) throw new System.ArgumentException("configs required");

            AnimationClip idle = Require("Idle_Loop"), walk = Require("Walk_Loop"), jog = Require("Jog_Fwd_Loop"),
                sprint = Require("Sprint_Loop"), jumpStart = Require("Jump_Start"), jumpLoop = Require("Jump_Loop"),
                jumpLand = Require("Jump_Land"), roll = Require("Roll");

            string dir = Path.GetDirectoryName(path)?.Replace('\\', '/');
            ArtSetup.EnsureFolder(dir + "/");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);

            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter(new AnimatorControllerParameter
                { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            ac.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ac.layers[0].stateMachine;

            // Locomotion: 1D blend on horizontal speed. Jog plays at the motor's default (walk) speed,
            // sprint at sprint speed, so feet roughly match the real movement.
            var tree = new BlendTree
            {
                name = "LocomotionTree", blendType = BlendTreeType.Simple1D, blendParameter = "Speed",
                useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, ac);
            float walkAt = Mathf.Min(anim.walkClipSpeed, movement.walkSpeed * 0.9f);
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, walkAt);
            tree.AddChild(jog, Mathf.Max(movement.walkSpeed, walkAt + 0.1f));
            tree.AddChild(sprint, Mathf.Max(movement.sprintSpeed, movement.walkSpeed + 0.1f));

            AnimatorState loco = sm.AddState(LocomotionState, new Vector3(300, 0));
            loco.motion = tree;
            sm.defaultState = loco;

            AnimatorState start = sm.AddState(JumpStartState, new Vector3(550, -120));
            start.motion = jumpStart;
            AnimatorState fall = sm.AddState(FallState, new Vector3(800, -40));
            fall.motion = jumpLoop;
            AnimatorState land = sm.AddState(LandState, new Vector3(550, 80));
            land.motion = jumpLand;
            AnimatorState rollState = sm.AddState(RollState, new Vector3(300, 220));
            rollState.motion = roll;
            float rollSeconds = Mathf.Max(0.05f, movement.dodgeDuration * anim.rollLengthInDodges);
            rollState.speed = Mathf.Clamp(roll.length / rollSeconds, 0.5f, 4f);

            // Any State -> Jump / Roll on the triggers the bridge fires from motor events.
            AnimatorStateTransition anyJump = sm.AddAnyStateTransition(start);
            anyJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            Quick(anyJump, 0.08f);
            anyJump.canTransitionToSelf = false;

            AnimatorStateTransition anyRoll = sm.AddAnyStateTransition(rollState);
            anyRoll.AddCondition(AnimatorConditionMode.If, 0, "Dodge");
            Quick(anyRoll, 0.05f);
            anyRoll.canTransitionToSelf = false;

            // Jump start -> fall loop when the clip ends; straight to land if we touch down first.
            AnimatorStateTransition startToFall = start.AddTransition(fall);
            startToFall.hasExitTime = true; startToFall.exitTime = 0.85f; startToFall.duration = 0.1f;
            AnimatorStateTransition startToLand = start.AddTransition(land);
            startToLand.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Quick(startToLand, 0.08f);

            // Walking off a ledge.
            AnimatorStateTransition locoToFall = loco.AddTransition(fall);
            locoToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            locoToFall.AddCondition(AnimatorConditionMode.Less, anim.fallStartVerticalSpeed, "VerticalSpeed");
            Quick(locoToFall, 0.15f);

            AnimatorStateTransition fallToLand = fall.AddTransition(land);
            fallToLand.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Quick(fallToLand, 0.06f);

            AnimatorStateTransition landToLoco = land.AddTransition(loco);
            landToLoco.hasExitTime = true; landToLoco.exitTime = anim.landExitTime; landToLoco.duration = 0.15f;

            // Roll always hands back: to locomotion on the ground, to the fall loop in the air.
            AnimatorStateTransition rollToLoco = rollState.AddTransition(loco);
            rollToLoco.hasExitTime = true; rollToLoco.exitTime = 0.9f; rollToLoco.duration = 0.12f;
            rollToLoco.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            AnimatorStateTransition rollToFall = rollState.AddTransition(fall);
            rollToFall.hasExitTime = true; rollToFall.exitTime = 0.9f; rollToFall.duration = 0.12f;
            rollToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlayerAnimatorBuilder] {path}: walk@{walkAt:F2} jog@{movement.walkSpeed:F2} " +
                      $"sprint@{movement.sprintSpeed:F2} m/s, roll speed x{rollState.speed:F2}");
            return ac;
        }

        private static void Quick(AnimatorStateTransition t, float duration)
        {
            t.hasExitTime = false;
            t.duration = duration;
            t.interruptionSource = TransitionInterruptionSource.None;
        }

        public static AnimationClip Require(string name)
        {
            AnimationClip c = ArtShowcaseBuilder.FindClip(name);
            if (c == null) throw new System.InvalidOperationException($"Animation clip {name} not found in UAL FBX files");
            return c;
        }
    }
}
