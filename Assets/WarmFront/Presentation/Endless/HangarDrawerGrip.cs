using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarmFront.Presentation.Endless
{
    public class HangarDrawerGrip : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float SwipeHeight = 24f;
        private const int NoPointer = int.MinValue;

        private Image _plate;
        private int _pointer = NoPointer;
        private float _travel;
        private bool _isOpen;
        private bool _isDragged;

        public event Action Toggled;

        private void OnDisable()
        {
            _pointer = NoPointer;
            _isDragged = false;
            if (_plate != null)
            {
                _plate.color = Color.clear;
            }
        }

        public void SetUp(Image plate)
        {
            if (plate == null)
            {
                throw new ArgumentNullException(nameof(plate));
            }

            _plate = plate;
        }

        public void SetOpen(bool isOpen)
        {
            _isOpen = isOpen;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _plate.color = new Color32(255, 174, 35, 83);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _plate.color = Color.clear;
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
