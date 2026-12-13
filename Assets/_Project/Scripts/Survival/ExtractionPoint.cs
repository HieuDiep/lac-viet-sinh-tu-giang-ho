using UnityEngine;

namespace LacViet.Survival
{
    public enum ExtractionState { Closed, Open, Extracting, Done }

    /// <summary>
    /// The escape boat landing (bến thoát hiểm). Opens after a delay (or at once when every rival is down);
    /// the player must stay inside the radius, alive, for the hold time. Pure distance check, no physics triggers.
    /// </summary>
    public sealed class ExtractionPoint : MonoBehaviour
    {
        [SerializeField] private float opensAfter = 90f;
        [SerializeField] private float holdSeconds = 5f;
        [SerializeField] private float radius = 3f;
        [Tooltip("Shown only while open (beacon, ring).")]
        [SerializeField] private GameObject openVisual;

        private float _elapsed;
        private float _hold;

        public ExtractionState State { get; private set; }
        public float Radius => radius;
        public float TimeUntilOpen => Mathf.Max(0f, opensAfter - _elapsed);
        public float HoldProgress => holdSeconds > 0f ? Mathf.Clamp01(_hold / holdSeconds) : 1f;
        public bool IsOpen => State == ExtractionState.Open || State == ExtractionState.Extracting;

        public void Setup(float openDelay, float hold, float r, GameObject visualWhenOpen)
        {
            opensAfter = openDelay;
            holdSeconds = hold;
            radius = r;
            openVisual = visualWhenOpen;
            RefreshVisual();
        }

        private void Awake() => RefreshVisual();

        public void ForceOpen()
        {
            if (State == ExtractionState.Closed) State = ExtractionState.Open;
            RefreshVisual();
        }

        /// <summary>Advances the boat; returns true on the tick the player escapes.</summary>
        public bool Tick(float dt, Vector3 playerPosition, bool playerAlive)
        {
            if (State == ExtractionState.Done) return false;
            _elapsed += dt;
            if (State == ExtractionState.Closed && _elapsed >= opensAfter) { State = ExtractionState.Open; RefreshVisual(); }
            if (!IsOpen) return false;

            Vector3 d = playerPosition - transform.position;
            d.y = 0f;
            bool inside = playerAlive && d.sqrMagnitude <= radius * radius;
            if (!inside)
            {
                _hold = 0f;
                State = ExtractionState.Open;
                return false;
            }
            State = ExtractionState.Extracting;
            _hold += dt;
            if (_hold < holdSeconds) return false;
            State = ExtractionState.Done;
            RefreshVisual();
            return true;
        }

        private void RefreshVisual()
        {
            if (openVisual != null) openVisual.SetActive(IsOpen);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
