using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    [DisallowMultipleComponent]
    public class RunTapButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, IPointerClickHandler, ICancelHandler
    {
        private const float PressedScale = 0.93f;
        private const float Travel = 3f;
        private const float ReleaseDuration = 0.18f;
        private const int NoPointer = int.MinValue;

        private RectTransform _content;
        private Image _hitArea;
        private Graphic[] _graphics;
        private RunAction _action;
        private int _pointer = NoPointer;
        private float _release;

        public event Action<RunAction> Tapped;

        private void Update()
        {
            if (_release <= 0f)
            {
                return;
            }

            _release = Mathf.Max(0f, _release - Time.unscaledDeltaTime / ReleaseDuration);
            float spring = _release * _release * (3.4f * _release - 2.4f);
            ApplyPressure(spring);
        }

        private void OnDisable()
        {
            ResetButton();
        }

        public void SetUp(RectTransform content, Image hitArea, RunAction action)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (hitArea == null)
            {
                throw new ArgumentNullException(nameof(hitArea));
            }

            _content = content;
            _hitArea = hitArea;
            _action = action;
        }

        public void SetAction(RunAction action)
        {
            _action = action;
        }

        public void SetAvailable(bool isAvailable)
        {
            _hitArea.raycastTarget = isAvailable;
            if (isAvailable == false)
            {
                ResetButton();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _hitArea.raycastTarget == false ||
                _pointer != NoPointer)
            {
                return;
            }

            _pointer = eventData.pointerId;
            _release = 0f;
            if (_graphics == null)
            {
                _graphics = _content.GetComponentsInChildren<Graphic>(true);
            }

            ApplyPressure(1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointer == eventData.pointerId)
            {
                _pointer = NoPointer;
                _release = 1f;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnPointerUp(eventData);
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetButton();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && _hitArea.raycastTarget &&
                eventData.dragging == false)
            {
                Tapped?.Invoke(_action);
            }
        }

        private void ApplyPressure(float pressure)
        {
            _content.localScale = Vector3.one * (1f - (1f - PressedScale) * pressure);
            _content.anchoredPosition = Vector2.down * (Travel * pressure);
            Color tint = Color.Lerp(Color.white, new Color(0.91f, 0.79f, 0.66f), pressure);
            foreach (Graphic graphic in _graphics)
            {
                if (graphic != null)
                {
                    graphic.canvasRenderer.SetColor(tint);
                }
            }
        }

        private void ResetButton()
        {
            if (_pointer == NoPointer && _release <= 0f)
            {
                return;
            }

            _pointer = NoPointer;
            _release = 0f;
            if (_content != null && _graphics != null)
            {
                ApplyPressure(0f);
            }
        }
    }
}
