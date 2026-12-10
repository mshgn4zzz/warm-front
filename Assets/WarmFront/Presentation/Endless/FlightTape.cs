using TMPro;
using UnityEngine;

namespace WarmFront.Presentation.Endless
{
    public class FlightTape
    {
        public const float TickSpacing = 19f;

        private readonly RectTransform _scale;
        private readonly GameObject[] _tickMarks;
        private readonly TMP_Text[] _tickLabels;
        private readonly float _step;

        private int _centerValue = int.MinValue;
        private float _displayedValue = float.NaN;

        public FlightTape(RectTransform scale, GameObject[] tickMarks, TMP_Text[] tickLabels, float step)
        {
            _scale = scale;
            _tickMarks = tickMarks;
            _tickLabels = tickLabels;
            _step = step;
        }

        public void Render(float value)
        {
            if (float.IsNaN(_displayedValue))
            {
                _displayedValue = value;
            }

            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 16f);
            _displayedValue = Mathf.Lerp(_displayedValue, value, blend);
            int centerValue = Mathf.FloorToInt(_displayedValue / _step);
            float offset = (_displayedValue / _step - centerValue) * TickSpacing;
            if (Mathf.Abs(_scale.anchoredPosition.y + offset) > 0.04f)
            {
                _scale.anchoredPosition = new Vector2(0f, -offset);
            }

            if (_centerValue == centerValue)
            {
                return;
            }

            for (int index = 0; index < _tickMarks.Length; index++)
            {
                int relative = index - _tickMarks.Length / 2;
                float tick = (centerValue + relative) * _step;
                _tickMarks[index].SetActive(tick >= 0f);
                _tickLabels[index].SetText("{0}", tick);
            }

            _centerValue = centerValue;
        }
    }
}
