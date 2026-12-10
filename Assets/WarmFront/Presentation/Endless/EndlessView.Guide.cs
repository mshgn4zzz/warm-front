using UnityEngine;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        public void SetGuide(Vector2 position, bool isOffscreen)
        {
            if (_guide == null)
            {
                return;
            }

            if (_guide.gameObject.activeSelf != isOffscreen)
            {
                _guide.gameObject.SetActive(isOffscreen);
            }

            if (isOffscreen == false)
            {
                return;
            }

            Vector2 direction = new Vector2((position.x - 0.5f) * Width, (position.y - 0.5f) * Height).normalized;
            _guide.anchoredPosition = new Vector2(direction.x * 230f, direction.y * 134f + 32f);
            float bearing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _guidePointer.localRotation = Quaternion.Euler(0f, 0f, bearing - 90f);
        }

        private void BuildGuide(RectTransform flight)
        {
            _guide = Rectangle("Offscreen ring indicator", flight);
            _guide.sizeDelta = new Vector2(40f, 40f);
            Paint(_guide, _navy);

            _guidePointer = Rectangle("Next ring bearing", _guide);
            _guidePointer.sizeDelta = new Vector2(26f, 26f);
            RectTransform left = Place("Pointer left", _guidePointer, new Rect(11f, 5f, 3f, 18f));
            left.localRotation = Quaternion.Euler(0f, 0f, -44f);
            Paint(left, _mint);
            RectTransform right = Place("Pointer right", _guidePointer, new Rect(13f, 5f, 3f, 18f));
            right.localRotation = Quaternion.Euler(0f, 0f, 44f);
            Paint(right, _mint);
            _guide.gameObject.SetActive(false);
        }
    }
}
