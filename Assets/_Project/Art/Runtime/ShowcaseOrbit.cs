using UnityEngine;

namespace LacViet.Art
{
    /// <summary>
    /// Slow automatic orbit for the art showcase scene (no input needed, so it works with any input backend).
    /// Not used in gameplay scenes.
    /// </summary>
    public sealed class ShowcaseOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 target = new Vector3(0f, 4f, -6f);
        [SerializeField] private float radius = 38f;
        [SerializeField] private float height = 12f;
        [SerializeField] private float degreesPerSecond = 6f;
        [SerializeField] private float startAngle = 30f;

        private float angle;

        private void OnEnable()
        {
            angle = startAngle;
            Apply();
        }

        private void LateUpdate()
        {
            angle += degreesPerSecond * Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
            transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(target - (target + offset)));
        }
    }
}
