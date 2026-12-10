using TMPro;
using UnityEngine;

namespace WarmFront.Presentation.Endless
{
    public class FlightTape
    {
        private const float TickSpacing = 19f;
        private const float Center = 43f;

        private readonly RectTransform[] _tickMarks;
        private readonly TMP_Text[] _tickLabels;
        private readonly float _step;

        private int _centerValue = int.MinValue;
        private float _displayedValue = float.NaN;

        public FlightTape(RectTransform[] tickMarks, TMP_Text[] tickLabels, float step)
        {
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
            for (int index = 0; index < _tickMarks.Length; index++)
            {
                int relative = index - _tickMarks.Length / 2;
                float position = Center - relative * TickSpacing + offset;
                Vector2 mark = _tickMarks[index].anchoredPosition;
                _tickMarks[index].anchoredPosition = new Vector2(mark.x, -position);
                if (_centerValue != centerValue)
                {
                    float tick = (centerValue + relative) * _step;
                    _tickMarks[index].gameObject.SetActive(tick >= 0f);
                    _tickLabels[index].SetText("{0}", tick);
                }
            }

            _centerValue = centerValue;
        }
    }
}
