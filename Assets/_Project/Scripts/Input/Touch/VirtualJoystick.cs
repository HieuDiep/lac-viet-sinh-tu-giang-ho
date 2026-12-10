using UnityEngine;
using UnityEngine.EventSystems;

namespace LacViet.Input.Touch
{
    /// <summary>
    /// Floating joystick: put this on a (transparent) area. The base appears where the finger lands,
    /// the knob follows the finger within <see cref="radius"/>. Value is in [-1, 1].
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform baseRect;
        [SerializeField] private RectTransform knobRect;
        [Tooltip("Knob travel in canvas units.")]
        [SerializeField, Min(1f)] private float radius = 110f;

        private RectTransform _area;
        private int _pointerId = int.MinValue;
        private Vector2 _restPosition;

        public Vector2 Value { get; private set; }
        public bool IsActive => _pointerId != int.MinValue;

        public void Setup(RectTransform baseVisual, RectTransform knobVisual, float travelRadius)
        {
            baseRect = baseVisual;
            knobRect = knobVisual;
            radius = travelRadius;
            if (baseRect != null) _restPosition = baseRect.anchoredPosition;
        }

        private void Awake()
        {
            _area = (RectTransform)transform;
            if (baseRect != null) _restPosition = baseRect.anchoredPosition;
        }

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsActive) return;
            _pointerId = eventData.pointerId;
            if (baseRect != null && TryLocal(eventData, out Vector2 local))
                baseRect.anchoredPosition = local;
            UpdateKnob(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            UpdateKnob(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        private void UpdateKnob(PointerEventData eventData)
        {
            if (baseRect == null || !TryLocal(eventData, out Vector2 local)) return;
            Vector2 offset = Vector2.ClampMagnitude(local - baseRect.anchoredPosition, radius);
            if (knobRect != null) knobRect.anchoredPosition = offset;
            Value = offset / radius;
        }

        private void Release()
        {
            _pointerId = int.MinValue;
            Value = Vector2.zero;
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
            if (baseRect != null) baseRect.anchoredPosition = _restPosition;
        }

        private bool TryLocal(PointerEventData eventData, out Vector2 local)
        {
            // Base is a child of this area; convert screen point into the area's local space.
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _area, eventData.position, eventData.pressEventCamera, out local);
            if (ok && baseRect != null)
            {
                // anchoredPosition is relative to the base's anchor; anchors are set to the area's center by the scene builder.
                local -= _area.rect.center;
            }
            return ok;
        }
    }
}
