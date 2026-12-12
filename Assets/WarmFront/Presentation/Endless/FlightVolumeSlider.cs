using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarmFront.Presentation.Endless
{
    public class FlightVolumeSlider : Selectable, IPointerDownHandler, IDragHandler
    {
        private const float KeyStep = 0.05f;

        private RectTransform _rail;
        private RectTransform _fill;
        private RectTransform _thumb;
        private float _value = float.NaN;
        private float _valueAtPress;

        public event Action<float> Changed;
        public event Action AdjustmentFinished;

        public void SetUp(RectTransform rail, RectTransform fill, RectTransform thumb)
        {
            _rail = rail;
            _fill = fill;
            _thumb = thumb;
            SetValue(0f);
        }

        public void SetValue(float value)
        {
            float normalized = Mathf.Clamp01(value);
            if (Mathf.Approximately(_value, normalized))
            {
                return;
            }

            _value = normalized;
            _fill.anchorMax = new Vector2(_value, 1f);
            _thumb.anchorMin = new Vector2(_value, 0.5f);
            _thumb.anchorMax = _thumb.anchorMin;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _valueAtPress = _value;
                ReadPointer(eventData);
            }
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (eventData.button == PointerEventData.InputButton.Left &&
                IsInteractable() && Mathf.Approximately(_valueAtPress, _value) == false)
            {
                AdjustmentFinished?.Invoke();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            ReadPointer(eventData);
        }

        public override void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Change(_value - KeyStep);
                    eventData.Use();
                    return;

                case MoveDirection.Right:
                    Change(_value + KeyStep);
                    eventData.Use();
                    return;

                default:
                    base.OnMove(eventData);
                    return;
            }
        }

        private void ReadPointer(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || IsInteractable() == false)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rail, eventData.position, eventData.pressEventCamera, out Vector2 position))
            {
                Change(Mathf.InverseLerp(_rail.rect.xMin, _rail.rect.xMax, position.x));
            }
        }

        private void Change(float value)
        {
            float previous = _value;
            SetValue(value);
            if (Mathf.Approximately(previous, _value) == false)
            {
                Changed?.Invoke(_value);
            }
        }
    }
}
