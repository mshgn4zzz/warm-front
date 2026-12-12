using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float PulseDuration = 0.21f;
        private const float FadeDuration = 0.49f;
        private const float LampFlash = 0.24f;
        private const float LampSpacing = 18f;

        private readonly Image[] _streakLights = new Image[RunFrame.CoinsPerBoost];

        private RectTransform _coinConsole;
        private RectTransform _coinStamp;
        private RectTransform _boostBadge;
        private TMP_Text _runCoins;
        private TMP_Text _boostClock;
        private int _displayedRunCoins = -1;
        private int _displayedTenths;
        private float _previousWindow;
        private float _previousBoost;
        private bool _isRefreshing;

        private void BuildCoinConsole(RectTransform flight)
        {
            _coinConsole = Place("Flight console", flight, new Rect(0f, 0f, 150f, 138f));
            _boostBadge = Rectangle("Boost badge", _coinConsole);
            _boostBadge.sizeDelta = new Vector2(150f, 50f);
            WingIcon("Boost wings", _boostBadge, new Rect(0f, 0f, 150f, 50f), LoadIcon("BoostWings"), Color.white);
            _boostClock = InstrumentCaption("Boost time", _boostBadge, new Rect(57f, 6f, 57f, 28f),
                "", 18f, _navy, true);
            FitCaption(_boostClock, 13f);
            _boostBadge.gameObject.SetActive(false);

            WingIcon("Console case", _coinConsole, new Rect(0f, 0f, 150f, 138f), LoadIcon("FlightConsole"),
                Color.white);
            MakeButton("Pause flight", _coinConsole, new Rect(0f, 0f, 150f, 64f), new RunAction(RunCommand.Pause),
                out RectTransform pause);
            WingIcon("Pause key", pause, new Rect(0f, 0f, 150f, 64f), LoadIcon("PauseKey"), Color.white);
            InstrumentCaption("Pause label", pause, new Rect(46f, 8f, 88f, 41f), "ПАУЗА", 22f, _navy, true);

            RectTransform wallet = Place("Coin instrument", _coinConsole, new Rect(0f, 59f, 150f, 38f));
            _coinStamp = Rectangle("Coin stamp", wallet);
            _coinStamp.anchoredPosition = new Vector2(-24f, 0f);
            _coinStamp.sizeDelta = new Vector2(32f, 32f);
            Paint(_coinStamp, Color.white).sprite = LoadFleetSprite("FlightCoin");
            _runCoins = Caption("Монеты", wallet, new Rect(74f, 0f, 55f, 38f), "0", 27f, _cream, true);
            FitCaption(_runCoins, 12f);

            Sprite lamp = LoadIcon("CoinLamp");
            for (int i = 0; i < _streakLights.Length; i++)
            {
                RectTransform holder = Rectangle("Streak lamp " + (i + 1), _coinConsole);
                holder.sizeDelta = new Vector2(15f, 15f);
                float horizontal = (i - (_streakLights.Length - 1) * 0.5f) * LampSpacing;
                holder.anchoredPosition = new Vector2(horizontal, -40f);
                _streakLights[i] = Paint(holder, Color.clear);
                _streakLights[i].sprite = lamp;
            }
        }

        private void UpdateCoins(RunFrame frame)
        {
            if (frame.RunCoins == _displayedRunCoins && _previousWindow == frame.StreakWindow &&
                _previousBoost == frame.BoostSeconds)
            {
                return;
            }

            if (_displayedRunCoins != frame.RunCoins)
            {
                SetCount(_runCoins, frame.RunCoins, ref _displayedRunCoins);
                float shift = Mathf.Min(12f, _runCoins.preferredWidth * 0.5f - 9f);
                _coinStamp.anchoredPosition = new Vector2(-13f - shift, 0f);
                _runCoins.rectTransform.anchoredPosition = new Vector2(85f - shift, 0f);
            }

            UpdateStreakLights(frame);
            UpdateBoostBadge(frame.BoostSeconds);
            _previousWindow = frame.StreakWindow;
            _previousBoost = frame.BoostSeconds;
        }

        private void UpdateStreakLights(RunFrame frame)
        {
            float remaining = frame.StreakWindow * RunFrame.StreakSeconds;
            float sincePickup = RunFrame.StreakSeconds - remaining;
            float pulse = 1f - Mathf.Clamp01(sincePickup / PulseDuration);
            _coinStamp.localScale = Vector3.one * (1f + 0.23f * pulse);
            float sinceBoost = RunFrame.BoostDuration - frame.BoostSeconds;
            bool isFlashing = sinceBoost < LampFlash;
            float intensity = Mathf.SmoothStep(0f, 1f, remaining / FadeDuration);
            for (int i = 0; i < _streakLights.Length; i++)
            {
                Image light = _streakLights[i];
                Color color = Color.clear;
                float scale = 1f;
                if (isFlashing)
                {
                    scale += 0.20f * Mathf.Sin(Mathf.PI * sinceBoost / LampFlash);
                    color = Color.white;
                }
                else if (i < frame.StreakCount)
                {
                    color = new Color(1f, 1f, 1f, intensity);
                    if (i == frame.StreakCount - 1)
                    {
                        scale += 0.19f * pulse;
                    }
                }

                light.color = color;
                light.rectTransform.localScale = Vector3.one * scale;
            }
        }

        private void UpdateBoostBadge(float seconds)
        {
            bool isActive = seconds > 0f;
            if (_boostBadge.gameObject.activeSelf != isActive)
            {
                _boostBadge.gameObject.SetActive(isActive);
            }

            if (isActive == false)
            {
                return;
            }

            const float SlideDuration = 0.16f;
            if (seconds > _previousBoost)
            {
                _isRefreshing = _previousBoost > 0f;
            }

            float elapsed = RunFrame.BoostDuration - seconds;
            float slideTime = Mathf.Min(elapsed, seconds);
            if (_isRefreshing)
            {
                slideTime = seconds;
            }

            float slide = Mathf.SmoothStep(0f, 1f, slideTime / SlideDuration);
            _boostBadge.anchoredPosition = new Vector2(0f, -23f - 72f * slide);
            int tenths = Mathf.CeilToInt(seconds * 10f);
            if (_displayedTenths != tenths)
            {
                _displayedTenths = tenths;
                float whole = tenths / 10;
                float fraction = tenths % 10;
                _boostClock.SetText("{0},{1} с", whole, fraction);
            }
        }
    }
}
