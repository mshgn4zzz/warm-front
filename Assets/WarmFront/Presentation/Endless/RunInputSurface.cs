using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarmFront.Presentation.Endless
{
    public class RunInputSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        private const float DragRadius = 86f;
        private const float DeadZone = 0.075f;

        private RectTransform _area;
        private RectTransform _marker;
        private int _pointerId;
        private Vector2 _origin;
        private bool _isHeld;

        public Vector2 Steering { get; private set; }

        private void OnDisable()
        {
            Clear();
        }

        public void SetUp(RectTransform area, RectTransform marker)
        {
            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            _area = area;
            _marker = marker;
            Clear();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld || eventData.button != PointerEventData.InputButton.Left || _area == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _area, eventData.position, eventData.pressEventCamera, out _origin) == false)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _isHeld = true;
            eventData.useDragThreshold = false;

            if (_marker != null)
            {
                _marker.anchoredPosition = _origin - _area.rect.center;
                _marker.gameObject.SetActive(true);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isHeld == false || eventData.pointerId != _pointerId)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _area, eventData.position, eventData.pressEventCamera, out Vector2 position) == false)
            {
                return;
            }

            Vector2 gesture = (position - _origin) / DragRadius;
            float amount = gesture.magnitude;
            Steering = Vector2.zero;
            if (amount > DeadZone)
            {
                Steering = gesture / amount * Mathf.InverseLerp(DeadZone, 1f, amount);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isHeld && eventData.pointerId == _pointerId)
            {
                Clear();
            }
        }

        public void OnCancel(BaseEventData eventData)
        {
            Clear();
        }

        public void Clear()
        {
            _isHeld = false;
            Steering = Vector2.zero;

            if (_marker != null)
            {
                _marker.gameObject.SetActive(false);
            }
        }
    }
}
