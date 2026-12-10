using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LacViet.Input.Touch
{
    /// <summary>On-screen button that reports press-this-frame and held state to the input source.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Graphic background;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color pressedColor = new Color(1f, 0.85f, 0.4f, 0.75f);

        private int _pointerId = int.MinValue;
        private bool _pendingPress;
        private bool _highlighted;

        public bool Held => _pointerId != int.MinValue;

        public void Setup(Graphic graphic)
        {
            background = graphic;
            Refresh();
        }

        /// <summary>True once per physical press.</summary>
        public bool ConsumePress()
        {
            bool p = _pendingPress;
            _pendingPress = false;
            return p;
        }

        public void SetHighlighted(bool on)
        {
            if (_highlighted == on) return;
            _highlighted = on;
            Refresh();
        }

        private void OnDisable()
        {
            _pointerId = int.MinValue;
            _pendingPress = false;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Held) return;
            _pointerId = eventData.pointerId;
            _pendingPress = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = int.MinValue;
            Refresh();
        }

        private void Refresh()
        {
            if (background != null) background.color = (Held || _highlighted) ? pressedColor : normalColor;
        }
    }
}
