using UnityEngine;

namespace LacViet.Art
{
    /// <summary>
    /// Procedural animation for the generated low-poly beasts (T-046): no animation clips, so every beast is
    /// one skinned mesh + this component. Gait follows the measured ground speed (or <see cref="SpeedOverride"/>).
    /// Quadrupeds trot (diagonal leg pairs), serpents send a travelling wave down the spine.
    /// Gameplay calls <see cref="Attack"/> and <see cref="Die"/>; it never needs to know the bone layout.
    /// Allocation-free per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BeastRig : MonoBehaviour
    {
        public enum Kind { Quadruped, Serpent }

        [Header("Layout (filled by the beast builder)")]
        public Kind kind;
        [Tooltip("Hips / pelvis bone (quadruped) or head-end spine root (serpent)")] public Transform body;
        public Transform chest;
        public Transform head;
        public Transform jaw;
        [Tooltip("Front-left, front-right, back-left, back-right")] public Transform[] legUpper = new Transform[0];
        public Transform[] legLower = new Transform[0];
        public Transform[] tail = new Transform[0];
        [Tooltip("Serpent segments from the head backwards")] public Transform[] spine = new Transform[0];

        [Header("Gait")]
        [Tooltip("Metres covered per full leg cycle / spine wave")] public float strideLength = 1.2f;
        public float maxSpeed = 6f;
        [Tooltip("Leg swing at full trot, degrees")] public float legSwing = 30f;
        public float kneeBend = 40f;
        [Tooltip("Body bob at full trot, metres")] public float bob = 0.03f;
        public float tailSway = 14f;
        [Tooltip("Serpent: side-to-side angle per segment, degrees")] public float waveAmplitude = 12f;
        [Tooltip("Serpent: segments per wave")] public float waveLength = 7f;
        [Tooltip("Serpent: up-down humps per segment, degrees (sea serpent)")] public float humpAmplitude;
        [Tooltip("Idle breathing / sway rate")] public float idleRate = 1.2f;

        [Header("Actions")]
        public float attackDuration = 0.7f;
        public float deathDuration = 1.2f;

        [Tooltip(">= 0 forces the gait speed (tests, cutscenes); < 0 measures it from movement")]
        public float SpeedOverride = -1f;

        public float Speed { get; private set; }
        public bool IsDead => deadT >= 0f;
        public bool IsAttacking => attackT >= 0f;

        private Quaternion[] legUpperRest, legLowerRest, tailRest, spineRest;
        private Quaternion bodyRest, chestRest, headRest, jawRest;
        private Vector3 bodyRestPos, chestRestPos;
        private Vector3 lastPos;
        private float phase, time, attackT = -1f, deadT = -1f;
        private bool initialised;

        private void Awake() => Init();
        private void OnEnable() { lastPos = transform.position; }
        private void Update() => Tick(Time.deltaTime);

        /// <summary>Starts an attack (bite / pounce / strike). Ignored while dead or already attacking.</summary>
        public void Attack()
        {
            if (!IsDead && !IsAttacking) attackT = 0f;
        }

        /// <summary>Plays the death fall and freezes the beast in it.</summary>
        public void Die()
        {
            if (!IsDead) { deadT = 0f; attackT = -1f; }
        }

        /// <summary>Back to the rest pose and alive (pooling).</summary>
        public void Revive()
        {
            Init();
            deadT = -1f; attackT = -1f;
            ApplyRest();
        }

        public void Init()
        {
            if (initialised) return;
            initialised = true;
            legUpperRest = Rest(legUpper);
            legLowerRest = Rest(legLower);
            tailRest = Rest(tail);
            spineRest = Rest(spine);
            if (body) { bodyRest = body.localRotation; bodyRestPos = body.localPosition; }
            if (chest) { chestRest = chest.localRotation; chestRestPos = chest.localPosition; }
            if (head) headRest = head.localRotation;
            if (jaw) jawRest = jaw.localRotation;
            lastPos = transform.position;
        }

        private static Quaternion[] Rest(Transform[] bones)
        {
            var r = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) r[i] = bones[i] ? bones[i].localRotation : Quaternion.identity;
            return r;
        }

        private void ApplyRest()
        {
            for (int i = 0; i < legUpper.Length; i++) if (legUpper[i]) legUpper[i].localRotation = legUpperRest[i];
            for (int i = 0; i < legLower.Length; i++) if (legLower[i]) legLower[i].localRotation = legLowerRest[i];
            for (int i = 0; i < tail.Length; i++) if (tail[i]) tail[i].localRotation = tailRest[i];
            for (int i = 0; i < spine.Length; i++) if (spine[i]) spine[i].localRotation = spineRest[i];
            if (body) { body.localRotation = bodyRest; body.localPosition = bodyRestPos; }
            if (chest) { chest.localRotation = chestRest; chest.localPosition = chestRestPos; chest.localScale = Vector3.one; }
            if (head) head.localRotation = headRest;
            if (jaw) jaw.localRotation = jawRest;
        }

        /// <summary>Advances the procedural animation by <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt)
        {
            Init();
            if (dt <= 0f) return;
            time += dt;

            Vector3 p = transform.position;
            float measured = new Vector2(p.x - lastPos.x, p.z - lastPos.z).magnitude / dt;
            lastPos = p;
            float target = SpeedOverride >= 0f ? SpeedOverride : measured;
            Speed = Mathf.Lerp(Speed, IsDead ? 0f : target, 1f - Mathf.Exp(-10f * dt));

            if (IsDead) { deadT += dt; TickDeath(); return; }
            float attack = 0f;
            if (IsAttacking)
            {
                attackT += dt;
                if (attackT >= attackDuration) attackT = -1f;
                else attack = Mathf.Sin(Mathf.PI * attackT / attackDuration);
            }

            float gait = Mathf.Clamp01(Speed / Mathf.Max(0.01f, maxSpeed * 0.35f)); // 0 idle → 1 trotting
            phase = Mathf.Repeat(phase + dt * Speed / Mathf.Max(0.05f, strideLength) * 2f * Mathf.PI, 2f * Mathf.PI);

            if (kind == Kind.Quadruped) TickQuadruped(gait, attack);
            else TickSerpent(gait, attack, dt);
        }

        /// <summary>Leg angles (upper swing, lower bend) for one leg at a gait phase; public for tests.</summary>
        public static Vector2 LegPose(float phase, float offset, float gait, float swing, float bend)
        {
            float s = Mathf.Sin(phase + offset), c = Mathf.Cos(phase + offset);
            return new Vector2(swing * gait * s, bend * gait * Mathf.Max(0f, c));
        }

        private void TickQuadruped(float gait, float attack)
        {
            // trot: front-left with back-right, front-right with back-left
            for (int i = 0; i < legUpper.Length && i < 4; i++)
            {
                float offset = (i == 0 || i == 3) ? 0f : Mathf.PI;
                Vector2 pose = LegPose(phase, offset, gait, legSwing, kneeBend);
                if (attack > 0f && i < 2) pose.x -= 35f * attack; // front paws reach forward
                if (legUpper[i]) legUpper[i].localRotation = legUpperRest[i] * Quaternion.Euler(pose.x, 0f, 0f);
                if (i < legLower.Length && legLower[i]) legLower[i].localRotation = legLowerRest[i] * Quaternion.Euler(pose.y, 0f, 0f);
            }
            float breathe = Mathf.Sin(time * idleRate * 2f) * (1f - gait);
            if (body)
            {
                float lift = bob * gait * Mathf.Sin(phase * 2f);
                body.localPosition = bodyRestPos + Vector3.up * (lift + 0.08f * attack);
                body.localRotation = bodyRest * Quaternion.Euler(-12f * attack + 2f * gait * Mathf.Sin(phase), 0f, 0f);
            }
            if (chest)
            {
                chest.localScale = new Vector3(1f + 0.015f * breathe, 1f + 0.02f * breathe, 1f);
                chest.localPosition = chestRestPos + Vector3.forward * (0.15f * attack);
            }
            if (head)
            {
                float look = Mathf.Sin(time * idleRate * 0.5f) * 10f * (1f - gait);
                head.localRotation = headRest * Quaternion.Euler(-4f * gait * Mathf.Cos(phase * 2f) + 10f * attack, look, 0f);
            }
            if (jaw) jaw.localRotation = jawRest * Quaternion.Euler(35f * attack, 0f, 0f);
            for (int i = 0; i < tail.Length; i++)
            {
                if (!tail[i]) continue;
                float sway = tailSway * (0.5f + 0.5f * gait) * Mathf.Sin(time * (idleRate * 2f + gait * 4f) - i * 0.6f);
                tail[i].localRotation = tailRest[i] * Quaternion.Euler(4f * gait, sway, 0f);
            }
        }

        private void TickSerpent(float gait, float attack, float dt)
        {
            // idle keeps a slow wave so serpents never freeze; moving speeds it up and widens it
            float wavePhase = phase + time * idleRate * (1f - gait);
            float amp = waveAmplitude * (0.35f + 0.65f * gait);
            float k = 2f * Mathf.PI / Mathf.Max(1f, waveLength);
            // Rear up and strike. The head is the root of the chain, so tilting it alone would swing the whole body
            // down into the ground. Instead lift the head about one segment, tip the nose up, and let the first two
            // segments slope back down to the ground before the rest of the body lies flat again.
            float segLen = spine.Length > 2 && spine[2] ? spine[2].localPosition.magnitude : 0.2f;
            float rise = 0.9f * segLen * attack;
            float noseUp = 18f * attack;
            float slope = Mathf.Asin(Mathf.Clamp01(rise / Mathf.Max(1e-3f, 2f * segLen))) * Mathf.Rad2Deg;
            if (body) body.localPosition = bodyRestPos + Vector3.up * rise;
            for (int i = 0; i < spine.Length; i++)
            {
                if (!spine[i]) continue;
                float taper = i == 0 ? 0.3f : 1f;                     // the head segment stays steady
                float yaw = amp * taper * Mathf.Sin(wavePhase - i * k);
                float pitch = humpAmplitude * Mathf.Sin(wavePhase * 0.5f - i * k * 0.6f);
                if (i == 0) pitch -= noseUp;                          // nose up
                else if (i == 1) pitch += noseUp - slope;             // undo the nose tilt, then slope down to the ground
                else if (i == 3) pitch += slope;                      // lie flat again after two sloping segments
                spine[i].localRotation = spineRest[i] * Quaternion.Euler(pitch, yaw, 0f);
            }
            if (jaw) jaw.localRotation = jawRest * Quaternion.Euler(40f * attack, 0f, 0f);
        }

        private void TickDeath()
        {
            float t = Mathf.Clamp01(deadT / deathDuration);
            float e = 1f - (1f - t) * (1f - t);
            Transform root = kind == Kind.Quadruped ? body : (spine.Length > 0 ? spine[0] : body);
            if (root == body && body)
            {
                body.localRotation = bodyRest * Quaternion.Euler(0f, 0f, 88f * e);
                body.localPosition = bodyRestPos + Vector3.down * (bodyRestPos.y * 0.55f * e);
            }
            else if (root)
            {
                root.localRotation = spineRest.Length > 0 ? spineRest[0] * Quaternion.Euler(0f, 0f, 150f * e) : root.localRotation;
            }
            if (jaw) jaw.localRotation = jawRest * Quaternion.Euler(20f * e, 0f, 0f);
            for (int i = 1; i < spine.Length; i++)
                if (spine[i]) spine[i].localRotation = Quaternion.Slerp(spine[i].localRotation, spineRest[i], e);
        }
    }
}
