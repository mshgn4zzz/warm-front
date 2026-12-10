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
        private const float MaximumTapTime = 0.3f;
        private const float TapSteeringLimit = 0.2f;
        private const float RevealDuration = 0.14f;
        private const float HideDuration = 0.18f;
        private const float VisibleOpacity = 0.58f;
        private const float HiddenScale = 0.86f;

        private RectTransform _area;
        private RectTransform _placement;
        private RectTransform _grip;
        private CanvasGroup _visuals;
        private Vector2 _pressPosition;
        private float _pressTime;
        private float _presence = float.NaN;
        private int _pointerId;
        private bool _isHeld;
        private bool _hasDragged;

        public event Action Tapped;

        public Vector2 Steering { get; private set; }

        private void Update()
        {
            if (_visuals == null || _visuals.gameObject.activeSelf == false)
            {
                return;
            }

            float seconds = Time.unscaledDeltaTime;
            if (_isHeld)
            {
                SetPresence(Mathf.MoveTowards(_presence, 1f, seconds / RevealDuration));
                return;
            }

            _grip.anchoredPosition = Vector2.MoveTowards(
                _grip.anchoredPosition, Vector2.zero, StickRadius * seconds / HideDuration);
            SetPresence(Mathf.MoveTowards(_presence, 0f, seconds / HideDuration));
            if (_presence <= 0f)
            {
                _visuals.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            Clear();
        }

        public void SetUp(RectTransform area, RectTransform placement, RectTransform grip, CanvasGroup visuals)
        {
            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            if (placement == null)
            {
                throw new ArgumentNullException(nameof(placement));
            }

            if (grip == null)
            {
                throw new ArgumentNullException(nameof(grip));
            }

            if (visuals == null)
            {
                throw new ArgumentNullException(nameof(visuals));
            }

            _area = area;
            _placement = placement;
            _grip = grip;
            _visuals = visuals;
            Clear();
        }

        public void FitScreen(Vector2 size, Vector2 centerOffset)
        {
            Clear();
            _area.sizeDelta = size;
            _area.anchoredPosition = centerOffset;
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
            _pressTime = Time.unscaledTime;
            _isHeld = true;
            _hasDragged = false;
            eventData.useDragThreshold = false;

            _placement.anchoredPosition = _pressPosition - _area.rect.center;
            _grip.anchoredPosition = Vector2.zero;
            _visuals.gameObject.SetActive(true);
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

            Vector2 offset = position - _pressPosition;
            MoveStick(offset);
            _hasDragged |= offset.sqrMagnitude > TapSlop * TapSlop ||
                Steering.sqrMagnitude > TapSteeringLimit * TapSteeringLimit;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isHeld == false || eventData.pointerId != _pointerId)
            {
                return;
            }

            bool isTap = _hasDragged == false &&
                Time.unscaledTime - _pressTime <= MaximumTapTime &&
                TryReadPosition(eventData, out Vector2 position) &&
                (position - _pressPosition).sqrMagnitude <= TapSlop * TapSlop;
            _isHeld = false;
            Steering = Vector2.zero;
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

            if (_visuals == null)
            {
                return;
            }

            SetPresence(0f);
            _grip.anchoredPosition = Vector2.zero;
            _visuals.gameObject.SetActive(false);
        }

        private static float ReadEdgeDistance(float origin, float minimum, float maximum, float direction)
        {
            if (direction > 0f)
            {
                return (maximum - origin) / direction;
            }

            if (direction < 0f)
            {
                return (minimum - origin) / direction;
            }

            return StickRadius;
        }

        private bool TryReadPosition(PointerEventData eventData, out Vector2 position)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _area, eventData.position, eventData.pressEventCamera, out position);
        }

        private void MoveStick(Vector2 offset)
        {
            Vector2 direction = offset.normalized;
            Rect bounds = _area.rect;
            float horizontal = ReadEdgeDistance(_pressPosition.x, bounds.xMin, bounds.xMax, direction.x);
            float vertical = ReadEdgeDistance(_pressPosition.y, bounds.yMin, bounds.yMax, direction.y);
            float travel = Mathf.Clamp(Mathf.Min(horizontal, vertical), 1f, StickRadius);
            float amount = Mathf.InverseLerp(DeadZone, 1f, offset.magnitude / travel);
            Steering = direction * amount;
            _grip.anchoredPosition = Steering * StickRadius;
        }

        private void SetPresence(float value)
        {
            if (_presence == value)
            {
                return;
            }

            _presence = value;
            float eased = Mathf.SmoothStep(0f, 1f, value);
            _visuals.alpha = VisibleOpacity * eased;
            _placement.localScale = Vector3.one * Mathf.Lerp(HiddenScale, 1f, eased);
        }
    }
}
