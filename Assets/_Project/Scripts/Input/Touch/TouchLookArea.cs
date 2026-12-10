using UnityEngine;
using UnityEngine.EventSystems;

namespace LacViet.Input.Touch
{
    /// <summary>Drag anywhere on this area to rotate the camera. Tracks one finger at a time.</summary>
    public sealed class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _pointerId = int.MinValue;
        private Vector2 _accumulated;

        public bool IsActive => _pointerId != int.MinValue;

        /// <summary>Returns the drag in screen pixels since the last call and resets it.</summary>
        public Vector2 ConsumeDelta()
        {
            Vector2 d = _accumulated;
            _accumulated = Vector2.zero;
            return d;
        }

        private void OnDisable()
        {
            _pointerId = int.MinValue;
            _accumulated = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsActive) return;
            _pointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _accumulated += eventData.delta;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = int.MinValue;
        }
    }
}
