using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarmFront.Presentation.Endless
{
    public class HangarOrbitSurface : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const int NoPointer = int.MinValue;

        private int _pointer = NoPointer;

        public event Action<Vector2> Rotated;

        private void OnDisable()
        {
            _pointer = NoPointer;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_pointer == NoPointer && eventData.button == PointerEventData.InputButton.Left)
            {
                _pointer = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointer == eventData.pointerId)
            {
                Rotated?.Invoke(eventData.delta);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_pointer == eventData.pointerId)
            {
                _pointer = NoPointer;
            }
        }
    }
}
