using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarmFront.Presentation.Endless
{
    public class RunInputSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        private const float StickRadius = 46f;
        private const float DeadZone = 0.075f;
        private const float TapSlop = 10f;

        private RectTransform _area;
        private RectTransform _grip;
        private Vector2 _pressPosition;
        private int _pointerId;
        private bool _isHeld;
        private bool _hasDragged;

        public event Action Tapped;

        public Vector2 Steering { get; private set; }

        private void OnDisable()
        {
            Clear();
        }

        public void SetUp(RectTransform area, RectTransform grip)
        {
            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            if (grip == null)
            {
                throw new ArgumentNullException(nameof(grip));
            }

            _area = area;
            _grip = grip;
            Clear();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld || eventData.button != PointerEventData.InputButton.Left || _area == null)
            {
                return;
            }

            if (TryReadPosition(eventData, out _pressPosition) == false)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _isHeld = true;
            _hasDragged = false;
            eventData.useDragThreshold = false;
            MoveStick(_pressPosition);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isHeld == false || eventData.pointerId != _pointerId)
            {
                return;
            }

            if (TryReadPosition(eventData, out Vector2 position) == false)
            {
                return;
            }

            _hasDragged |= (position - _pressPosition).sqrMagnitude > TapSlop * TapSlop;
            MoveStick(position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isHeld == false || eventData.pointerId != _pointerId)
            {
                return;
            }

            bool isTap = _hasDragged == false;
            Clear();
            if (isTap)
            {
                Tapped?.Invoke();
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

            if (_grip != null)
            {
                _grip.anchoredPosition = Vector2.zero;
            }
        }

        private bool TryReadPosition(PointerEventData eventData, out Vector2 position)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _area, eventData.position, eventData.pressEventCamera, out position);
        }

        private void MoveStick(Vector2 position)
        {
            Vector2 offset = position - _area.rect.center;
            float amount = offset.magnitude / StickRadius;
            if (amount <= DeadZone)
            {
                _grip.anchoredPosition = Vector2.zero;
                Steering = Vector2.zero;
                return;
            }

            Vector2 direction = offset.normalized;
            _grip.anchoredPosition = direction * (StickRadius * Mathf.Clamp01(amount));
            Steering = direction * Mathf.InverseLerp(DeadZone, 1f, amount);
        }
    }
}
