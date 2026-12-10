using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public class RunTapButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, IPointerClickHandler
    {
        private const float PressedScale = 0.965f;
        private const float Response = 22f;

        private RectTransform _content;
        private Image _hitArea;
        private RunAction _action;
        private bool _isPressed;

        public event Action<RunAction> Tapped;

        private void Update()
        {
            float target = 1f;
            if (_isPressed)
            {
                target = PressedScale;
            }

            float current = _content.localScale.x;
            if (Mathf.Approximately(current, target))
            {
                return;
            }

            float next = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * Response * (1f - PressedScale));
            _content.localScale = Vector3.one * next;
        }

        private void OnDisable()
        {
            _isPressed = false;
            if (_content != null)
            {
                _content.localScale = Vector3.one;
            }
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
                _isPressed = false;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _isPressed = true;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && _hitArea.raycastTarget)
            {
                Tapped?.Invoke(_action);
            }
        }
    }
}
