using LacViet.Input;
using UnityEngine;

namespace LacViet.CameraSystem
{
    /// <summary>
    /// 360° orbit camera with clamped pitch and sphere-cast collision so it never sits inside geometry.
    /// Obstructions pull the camera in instantly; it eases back out when they clear.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraConfig config;
        [SerializeField] private Transform target;
        [SerializeField] private MonoBehaviour inputSourceBehaviour;
        [SerializeField] private bool autoTick = true;

        private IInputSource _input;
        private float _yaw;
        private float _pitch;
        private float _currentDistance;
        private Vector3 _pivot;
        private bool _initialized;
        private float _shakeAmplitude;
        private float _shakeLeft;
        private float _shakeDuration;
        private float _shakeSeed;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[16];

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float CurrentDistance => _currentDistance;
        public Vector3 Pivot => _pivot;
        public CameraConfig Config => config;
        public bool AutoTick { get => autoTick; set => autoTick = value; }
        /// <summary>Current shake strength in degrees (0 when calm).</summary>
        public float ShakeAmplitude => _shakeLeft > 0f ? _shakeAmplitude * (_shakeLeft / _shakeDuration) : 0f;

        /// <summary>
        /// Hit feedback (T-092): a short rotational shake that decays to zero. Only the view direction wobbles; the
        /// camera position (and therefore the collision guarantee) is unchanged. Stronger shakes replace weaker ones.
        /// </summary>
        public void AddShake(float amplitudeDegrees, float duration)
        {
            if (amplitudeDegrees <= 0f || duration <= 0f) return;
            if (amplitudeDegrees < ShakeAmplitude) return;
            _shakeAmplitude = Mathf.Min(amplitudeDegrees, 6f);
            _shakeDuration = duration;
            _shakeLeft = duration;
            _shakeSeed = Random.value * 100f;
        }

        public void Setup(CameraConfig cameraConfig, Transform followTarget, IInputSource input)
        {
            config = cameraConfig;
            target = followTarget;
            _input = input;
            inputSourceBehaviour = input as MonoBehaviour;
            _initialized = false;
        }

        private void Awake()
        {
            if (_input == null && inputSourceBehaviour != null) _input = inputSourceBehaviour as IInputSource;
        }

        private void LateUpdate()
        {
            if (!autoTick) return;
            Vector2 look = _input != null ? _input.Look : Vector2.zero;
            Tick(look, Time.deltaTime);
        }

        /// <summary>Adds rotation in degrees (x = yaw, y = pitch up) and updates the camera transform.</summary>
        public void Tick(Vector2 lookDegrees, float dt)
        {
            if (config == null || target == null) return;
            if (!_initialized) Snap();

            _yaw = OrbitMath.WrapYaw(_yaw + lookDegrees.x);
            // Looking up (positive y) lowers the camera pitch angle.
            _pitch = OrbitMath.ClampPitch(_pitch - lookDegrees.y, config.minPitch, config.maxPitch);

            Vector3 targetPivot = target.position + config.pivotOffset;
            float t = 1f - Mathf.Exp(-config.followSharpness * Mathf.Max(dt, 0f));
            _pivot = Vector3.Lerp(_pivot, targetPivot, t);
            // Pivot must stay inside the character's free space; never let it lag behind walls.
            _pivot = ClampPivot(targetPivot, _pivot);

            Quaternion rot = OrbitMath.Rotation(_yaw, _pitch);
            Vector3 offsetDir = (rot * new Vector3(config.shoulderOffset, 0f, -config.distance)).normalized;
            float wanted = new Vector3(config.shoulderOffset, 0f, config.distance).magnitude;

            float allowed = CastDistance(_pivot, offsetDir, wanted);
            if (allowed < _currentDistance) _currentDistance = allowed; // snap in
            else _currentDistance = Mathf.Min(allowed, _currentDistance + config.distanceRecoverSpeed * dt); // ease out

            Vector3 pos = _pivot + offsetDir * _currentDistance;
            pos = ResolveOverlap(pos);

            if (_shakeLeft > 0f)
            {
                float a = ShakeAmplitude;
                _shakeLeft -= dt;
                float t = Time.time * 32f;
                rot *= Quaternion.Euler((Mathf.PerlinNoise(_shakeSeed, t) - 0.5f) * 2f * a,
                                        (Mathf.PerlinNoise(t, _shakeSeed) - 0.5f) * 2f * a, 0f);
            }

            transform.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Jump straight to the target without smoothing (on spawn or teleport).</summary>
        public void Snap()
        {
            if (config == null || target == null) return;
            _pivot = target.position + config.pivotOffset;
            if (!_initialized)
            {
                _yaw = OrbitMath.WrapYaw(target.eulerAngles.y);
                _pitch = OrbitMath.ClampPitch(config.startPitch, config.minPitch, config.maxPitch);
            }
            _currentDistance = new Vector3(config.shoulderOffset, 0f, config.distance).magnitude;
            _initialized = true;
        }

        public void SetAngles(float yaw, float pitch)
        {
            if (config == null) return;
            if (!_initialized) Snap();
            _yaw = OrbitMath.WrapYaw(yaw);
            _pitch = OrbitMath.ClampPitch(pitch, config.minPitch, config.maxPitch);
        }

        private Vector3 ClampPivot(Vector3 targetPivot, Vector3 smoothedPivot)
        {
            Vector3 delta = smoothedPivot - targetPivot;
            float len = delta.magnitude;
            if (len < 1e-4f) return smoothedPivot;
            float free = CastDistance(targetPivot, delta / len, len);
            return targetPivot + delta / len * free;
        }

        private float CastDistance(Vector3 origin, Vector3 dir, float maxDistance)
        {
            float radius = config.collisionRadius;
            int count = Physics.SphereCastNonAlloc(origin, radius, dir, _hits, maxDistance + config.collisionPadding,
                config.collisionLayers, QueryTriggerInteraction.Ignore);
            float best = maxDistance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _hits[i];
                if (IsTargetCollider(h.collider)) continue;
                // distance == 0 means the sphere started overlapping; ResolveOverlap handles that case.
                if (h.distance <= 0f) continue;
                float d = h.distance - config.collisionPadding;
                if (d < best) best = d;
            }
            // A closer camera is always better than one behind a wall.
            return Mathf.Clamp(best, 0f, maxDistance);
        }

        /// <summary>
        /// Sphere casts miss colliders they start inside, so verify the final spot. If it overlaps anything,
        /// walk back towards the pivot until the camera sphere is free.
        /// </summary>
        private Vector3 ResolveOverlap(Vector3 pos)
        {
            if (!Overlaps(pos)) return pos;
            Vector3 from = _pivot;
            const int steps = 12;
            for (int i = steps - 1; i >= 0; i--)
            {
                Vector3 candidate = Vector3.Lerp(from, pos, i / (float)steps);
                if (!Overlaps(candidate))
                {
                    _currentDistance = Vector3.Distance(from, candidate);
                    return candidate;
                }
            }
            _currentDistance = 0f;
            return from;
        }

        private bool Overlaps(Vector3 pos)
        {
            int count = Physics.OverlapSphereNonAlloc(pos, config.collisionRadius, _overlaps, config.collisionLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!IsTargetCollider(_overlaps[i])) return true;
            return false;
        }

        private bool IsTargetCollider(Collider c) => target != null && c.transform.IsChildOf(target);
    }
}
