using UnityEngine;

namespace LacViet.Player
{
    /// <summary>
    /// Drives the character Animator from CharacterMotor state. Presentation only: it never moves the
    /// character (no root motion), so the same motor runs on a server without animation.
    /// Parameters follow Docs/ARCHITECTURE.md §6: Speed, IsGrounded, VerticalSpeed, Jump, Dodge.
    /// </summary>
    [DefaultExecutionOrder(50)] // after CharacterMotor.Update (order 0), before the camera (100)
    public sealed class PlayerAnimatorBridge : MonoBehaviour
    {
        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int IsGroundedId = Animator.StringToHash("IsGrounded");
        public static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        public static readonly int JumpId = Animator.StringToHash("Jump");
        public static readonly int DodgeId = Animator.StringToHash("Dodge");

        [SerializeField] private CharacterMotor motor;
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterAnimationConfig config;

        public Animator Animator => animator;
        public CharacterMotor Motor => motor;

        public void Setup(CharacterMotor characterMotor, Animator characterAnimator, CharacterAnimationConfig animationConfig)
        {
            Unsubscribe();
            motor = characterMotor;
            animator = characterAnimator;
            config = animationConfig;
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (motor == null) return;
            motor.Jumped -= OnJumped;
            motor.Dodged -= OnDodged;
            motor.Jumped += OnJumped;
            motor.Dodged += OnDodged;
        }

        private void Unsubscribe()
        {
            if (motor == null) return;
            motor.Jumped -= OnJumped;
            motor.Dodged -= OnDodged;
        }

        private void Update() => Sync(Time.deltaTime);

        /// <summary>Copies motor state into Animator parameters. Called every frame; tests may call it directly.</summary>
        public void Sync(float dt)
        {
            if (motor == null || animator == null || config == null || !animator.isActiveAndEnabled) return;

            Vector3 v = motor.Velocity;
            float horizontal = new Vector2(v.x, v.z).magnitude;
            if (horizontal < config.idleSpeedEpsilon) horizontal = 0f;

            animator.SetFloat(SpeedId, horizontal, config.speedDampTime, Mathf.Max(dt, 1e-4f));
            animator.SetBool(IsGroundedId, motor.IsGrounded);
            animator.SetFloat(VerticalSpeedId, v.y);
        }

        private void OnJumped()
        {
            if (animator == null) return;
            animator.ResetTrigger(DodgeId);
            animator.SetTrigger(JumpId);
            animator.SetBool(IsGroundedId, false);
        }

        private void OnDodged()
        {
            if (animator == null) return;
            animator.ResetTrigger(JumpId);
            animator.SetTrigger(DodgeId);
        }
    }
}
