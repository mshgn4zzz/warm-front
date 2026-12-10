using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarmFront.Presentation.Endless
{
    public class HangarDrawerGrip : MonoBehaviour,
        IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float SwipeHeight = 24f;
        private const int NoPointer = int.MinValue;

        private int _pointer = NoPointer;
        private float _travel;
        private bool _isOpen;
        private bool _isDragged;

        public event Action Toggled;

        private void OnDisable()
        {
            _pointer = NoPointer;
            _isDragged = false;
        }

        public void SetOpen(bool isOpen)
        {
            _isOpen = isOpen;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isDragged == false && eventData.button == PointerEventData.InputButton.Left)
            {
                Toggled?.Invoke();
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_pointer == NoPointer && eventData.button == PointerEventData.InputButton.Left)
            {
                _pointer = eventData.pointerId;
                _travel = 0f;
                _isDragged = true;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointer == eventData.pointerId)
            {
                _travel = eventData.position.y - eventData.pressPosition.y;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_pointer != eventData.pointerId)
            {
                return;
            }

            _pointer = NoPointer;
            if ((_isOpen && _travel < -SwipeHeight) || (_isOpen == false && _travel > SwipeHeight))
            {
                Toggled?.Invoke();
            }

            _isDragged = false;
        }
    }
}
