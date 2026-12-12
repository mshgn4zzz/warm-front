using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float ShowLiftAt = 0.12f;
        private const float HideLiftAt = 0.07f;
        private const float MaximumIndicatedSpeed = 280f;
        private const float MaximumIndicatedAltitude = 200f;

        private RectTransform _instrumentPod;
        private FlightInstrumentDial _airspeed;
        private FlightInstrumentDial _altimeter;
        private TMP_Text _distance;
        private TMP_Text _speed;
        private TMP_Text _altitude;
        private TMP_Text _climb;
        private GameObject _liftIcon;
        private float _displayedDistance = -1f;
        private float _displayedSpeed = -1f;
        private float _displayedAltitude = float.NaN;
        private float _displayedClimb = float.NaN;

        private void BuildTelemetry(RectTransform flight)
        {
            _instrumentPod = Place("Joined instruments", flight, new Rect(0f, 0f, 150f, 318f));
            WingIcon("Instrument case", _instrumentPod, new Rect(0f, 0f, 150f, 318f), LoadIcon("Instruments"),
                Color.white);

            InstrumentCaption("Distance label", _instrumentPod, new Rect(19f, 9f, 112f, 17f),
                "РАССТОЯНИЕ", 15f, _sky);
            _distance = InstrumentCaption("Distance", _instrumentPod, new Rect(13f, 23f, 124f, 35f),
                "0 м", 29f, _cream, true);
            FitCaption(_distance, 13f);

            RectTransform speed = Place("Velocity", _instrumentPod, new Rect(11f, 68f, 128f, 128f));
            _airspeed = BuildDial(speed, "Airspeed dial", MaximumIndicatedSpeed, _coral);
            InstrumentCaption("Velocity label", speed, new Rect(20f, 30f, 88f, 16f), "СКОРОСТЬ", 14f, _navy);
            _speed = InstrumentCaption("Velocity value", speed, new Rect(21f, 42f, 86f, 42f),
                "0", 38f, _navy, true);
            FitCaption(_speed, 25f);
            InstrumentCaption("Velocity unit", speed, new Rect(25f, 80f, 78f, 19f), "КМ/Ч", 16f, _navy);

            RectTransform altitude = Place("Altitude", _instrumentPod, new Rect(21f, 197f, 108f, 108f));
            _altimeter = BuildDial(altitude, "Altimeter dial", MaximumIndicatedAltitude, _amber);
            InstrumentCaption("Altitude label", altitude, new Rect(13f, 26f, 82f, 15f), "ВЫСОТА", 14f, _cream);
            _altitude = InstrumentCaption("Altitude value", altitude, new Rect(20f, 39f, 68f, 28f),
                "0 м", 25f, _cream, true);
            FitCaption(_altitude, 15f);
            _climb = InstrumentCaption("Climb rate", altitude, new Rect(15f, 76f, 78f, 17f), "0 м/с", 15f, _cream);
            FitCaption(_climb, 12f);
            _liftIcon = WingIcon("Lift vortex", altitude, new Rect(17f, 75f, 17f, 17f), LoadIcon("Vortex"),
                _mint).gameObject;
            _liftIcon.SetActive(false);
        }

        private TMP_Text InstrumentCaption(string name, RectTransform instrument, Rect area, string value,
            float size, Color tint, bool isDisplay = false)
        {
            TMP_Text caption = Caption(name, instrument, area, value, size, tint, isDisplay);
            caption.alignment = TextAlignmentOptions.Center;
            return caption;
        }

        private static FlightInstrumentDial BuildDial(RectTransform instrument, string name, float maximum, Color tint)
        {
            RectTransform pivot = Rectangle(name, instrument);
            pivot.sizeDelta = instrument.sizeDelta;
            float radius = pivot.sizeDelta.x * 0.5f;
            float length = radius * 0.35f;
            WingIcon("Needle", pivot, new Rect(radius - 7f, 1f, 14f, length), LoadIcon("Needle"), tint);
            return new FlightInstrumentDial(pivot, maximum);
        }

        private void UpdateTelemetry(RunFrame frame)
        {
            float speed = frame.Speed * 3.6f;
            SetText(_distance, "{0} м", Mathf.Round(frame.Distance), ref _displayedDistance);
            SetText(_speed, "{0}", Mathf.Round(speed), ref _displayedSpeed);
            SetText(_altitude, "{0} м", Mathf.Round(frame.Altitude), ref _displayedAltitude);
            _airspeed.Render(speed);
            _altimeter.Render(frame.Altitude);
            UpdateLift(frame.Lift01);
            UpdateClimb(frame.VerticalSpeed);
        }

        private void UpdateLift(float strength)
        {
            if (_liftIcon.activeSelf && strength < HideLiftAt)
            {
                _liftIcon.SetActive(false);
                _climb.rectTransform.anchoredPosition = new Vector2(15f, -76f);
                _climb.rectTransform.sizeDelta = new Vector2(78f, 17f);
            }
            else if (_liftIcon.activeSelf == false && strength >= ShowLiftAt)
            {
                _liftIcon.SetActive(true);
                _climb.rectTransform.anchoredPosition = new Vector2(34f, -76f);
                _climb.rectTransform.sizeDelta = new Vector2(58f, 17f);
            }
        }

        private void UpdateClimb(float verticalSpeed)
        {
            float rounded = Mathf.Round(verticalSpeed);
            if (rounded == _displayedClimb)
            {
                return;
            }

            _climb.color = _cream;
            if (rounded > 0f)
            {
                _climb.color = _mint;
                SetText(_climb, "+{0} м/с", rounded, ref _displayedClimb);
                return;
            }

            if (rounded < 0f)
            {
                _climb.color = _amber;
            }

            SetText(_climb, "{0} м/с", rounded, ref _displayedClimb);
        }
    }
}
