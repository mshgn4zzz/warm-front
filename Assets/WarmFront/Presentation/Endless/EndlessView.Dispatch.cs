using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float BannerWidth = 196f;
        private const float BannerHeight = 92f;
        private const float BannerLeft = (Width - BannerWidth) * 0.5f;

        private RectTransform _dispatchPlate;
        private CanvasGroup _dispatchInk;
        private RectTransform _courseNeedle;
        private Image _postIcon;
        private Sprite _mailSprite;
        private Sprite _courierSprite;
        private Sprite _chuteSprite;
        private Sprite _satchelSprite;
        private Sprite _gullSprite;
        private Sprite _warningSprite;
        private Sprite _stampSprite;
        private Sprite _journalSprite;
        private Sprite _wakeSprite;
        private Sprite _recordSprite;
        private TMP_Text _dispatchTitle;
        private TMP_Text _dispatchDetail;
        private DispatchSignal _message;
        private float _topGutter;
        private float _dispatchValue;
        private float _needleOpacity;
        private int _targetDistance;
        private bool _isLow;

        public void SetObjective(Vector3 viewport, bool isTracked, float distance)
        {
            if (_courseNeedle == null)
            {
                return;
            }

            _targetDistance = 0;
            if (isTracked)
            {
                _targetDistance = Mathf.CeilToInt(distance);
            }

            Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            float horizontal = Mathf.Abs(direction.x);
            float vertical = Mathf.Abs(direction.y);
            float extent = Mathf.Max(horizontal, vertical);
            float target = 0f;
            if (isTracked && viewport.z > 3f)
            {
                target = Mathf.InverseLerp(0.39f, 0.49f, extent);
            }

            _needleOpacity = Mathf.MoveTowards(_needleOpacity, target, Time.unscaledDeltaTime * 10f);
            if (_needleOpacity == 0f)
            {
                _courseNeedle.gameObject.SetActive(false);
                return;
            }

            _courseNeedle.gameObject.SetActive(true);
            _courseNeedle.localScale = Vector3.one * _needleOpacity;
            if (isTracked == false || extent < 0.01f)
            {
                return;
            }

            Vector2 inset = new Vector2(Width * 0.43f, Height * 0.30f);
            Vector2 edge = Vector2.Scale(direction / extent, inset);
            if (edge.x < -90f)
            {
                edge.y = Mathf.Min(110f, edge.y);
            }

            _courseNeedle.anchoredPosition = edge;
            float angle = Mathf.Atan2(-direction.x * _deviceSize.x, direction.y * _deviceSize.y);
            _courseNeedle.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
        }

        private void BuildDispatch(RectTransform flight)
        {
            _dispatchPlate = Place("Airmail notice", flight, new Rect(BannerLeft, 0f, BannerWidth, BannerHeight));
            _dispatchInk = _dispatchPlate.gameObject.AddComponent<CanvasGroup>();
            _dispatchInk.blocksRaycasts = false;
            _dispatchInk.alpha = 0f;
            WingIcon("Pilot badge", _dispatchPlate, new Rect(0f, 0f, BannerWidth, BannerHeight),
                LoadIcon("PostBanner"), Color.white);
            _mailSprite = LoadIcon("PostLetter");
            _courierSprite = LoadIcon("PostPursuit");
            _chuteSprite = LoadIcon("PostChute");
            _satchelSprite = LoadIcon("PostSatchel");
            _gullSprite = LoadIcon("PostBird");
            _warningSprite = LoadIcon("PostAlert");
            _stampSprite = LoadIcon("PostSeal");
            _journalSprite = LoadIcon("PostBook");
            _wakeSprite = LoadIcon("PostWing");
            _recordSprite = LoadFleetSprite("Cup");
            _postIcon = WingIcon("Dispatch icon", _dispatchPlate, new Rect(75f, -3f, 46f, 38f),
                _mailSprite, Color.white);
            _dispatchTitle = InstrumentCaption("Airmail title", _dispatchPlate,
                new Rect(19f, 29f, 158f, 24f), "", 18f, _cream, true);
            _dispatchDetail = InstrumentCaption("Airmail details", _dispatchPlate,
                new Rect(17f, 51f, 162f, 23f), "", 17.5f, _amber);
            FitCaption(_dispatchTitle, 14f);
            FitCaption(_dispatchDetail, 14f);
            _courseNeedle = Rectangle("Mail bearing", flight);
            _courseNeedle.sizeDelta = new Vector2(37f, 37f);
            Paint(_courseNeedle, Color.white).sprite = LoadIcon("PostNeedle");
            _courseNeedle.gameObject.SetActive(false);
        }

        private void UpdateDispatch(RunFrame frame)
        {
            DispatchFrame post = frame.Dispatch;
            DispatchSignal signal = post.Signal;
            bool isLow = frame.Altitude < 32f;
            if (signal != _message || signal == DispatchSignal.Slow && isLow != _isLow)
            {
                _isLow = isLow;
                _message = signal;
                _dispatchValue = -1f;
                if (signal != DispatchSignal.Clear)
                {
                    _dispatchInk.alpha = 0f;
                    SetNotice(post, frame.Altitude);
                }
            }

            float target = 1f;
            if (_message == DispatchSignal.Clear)
            {
                target = 0f;
            }
            else if (_message == DispatchSignal.Envelope)
            {
                int gap = post.Remaining - (PostalFlight.RegionLength - PostalFlight.EnvelopeOffset);
                SetText(_dispatchDetail, "Письмо   {0} м", Mathf.Max(gap, _targetDistance), ref _dispatchValue);
            }
            else if (_message == DispatchSignal.Pursuit || _message == DispatchSignal.Alongside)
            {
                int distance = Mathf.Max(post.Gap, _targetDistance);
                if (distance != _dispatchValue)
                {
                    _dispatchDetail.SetText("{0} м    +{1} монет", (float)distance, PostalFlight.SpecialReward);
                    _dispatchValue = distance;
                }
            }
            else if (_message == DispatchSignal.Approach)
            {
                SetText(_dispatchTitle, "До почты  {0} м", post.Remaining, ref _dispatchValue);
            }

            float fade = Mathf.MoveTowards(_dispatchInk.alpha, target, Time.unscaledDeltaTime * 7.5f);
            _dispatchInk.alpha = fade;
            float offset = (1f - EaseOutCubic(fade)) * 20f;
            _dispatchPlate.anchoredPosition = new Vector2(BannerLeft, _topGutter - 11f + offset);
        }

        private void SetNotice(DispatchFrame post, float altitude)
        {
            _postIcon.sprite = _mailSprite;
            _dispatchDetail.color = _amber;
            switch (post.Signal)
            {
                case DispatchSignal.Launch:
                    _postIcon.sprite = _chuteSprite;
                    _dispatchTitle.text = "Авиапочта";
                    _dispatchDetail.text = "Ищи парашют";
                    if (post.IsDaily)
                    {
                        _dispatchDetail.text = "Маршрут дня";
                    }

                    break;

                case DispatchSignal.Envelope:
                    _postIcon.sprite = _chuteSprite;
                    _dispatchTitle.text = "Задень крылом";
                    break;

                case DispatchSignal.Loaded:
                    _postIcon.sprite = _courierSprite;
                    _dispatchTitle.text = "Письмо взято";
                    _dispatchDetail.text = "Догони биплан";
                    break;

                case DispatchSignal.Pursuit:
                    _postIcon.sprite = _satchelSprite;
                    _dispatchTitle.text = "Задень сумку";
                    break;

                case DispatchSignal.Alongside:
                    _postIcon.sprite = _courierSprite;
                    _dispatchTitle.text = "Задень биплан";
                    break;

                case DispatchSignal.Empty:
                    _postIcon.sprite = _chuteSprite;
                    _dispatchTitle.text = "Письмо мимо";
                    _dispatchDetail.text = "Ищи следующее";
                    break;

                case DispatchSignal.Missed:
                    _postIcon.sprite = _courierSprite;
                    _dispatchTitle.text = "Биплан ушёл";
                    _dispatchDetail.SetText("Лети до почты  +{0}", PostalFlight.StandardReward);
                    break;

                case DispatchSignal.Delivered:
                case DispatchSignal.Express:
                    _postIcon.sprite = _stampSprite;
                    _dispatchTitle.text = "Доставлено";
                    if (post.Signal == DispatchSignal.Express)
                    {
                        _dispatchTitle.text = "Передано!";
                    }

                    _dispatchDetail.SetText("+{0} монет", post.Reward);
                    break;

                case DispatchSignal.Flock:
                    _postIcon.sprite = _gullSprite;
                    _dispatchTitle.text = "Задел стаю";
                    _dispatchDetail.text = "−15% скорости";
                    _dispatchDetail.color = _descentRed;
                    break;

                case DispatchSignal.Wake:
                    _postIcon.sprite = _wakeSprite;
                    _dispatchTitle.text = "За стаей";
                    _dispatchDetail.text = "Попутный ветер";
                    _dispatchDetail.color = _mint;
                    break;

                case DispatchSignal.Slow:
                    _postIcon.sprite = _warningSprite;
                    _dispatchTitle.text = "Мало скорости";
                    _dispatchDetail.text = "Опусти нос";
                    if (altitude < 32f)
                    {
                        _dispatchDetail.text = "Ищи поток";
                    }

                    _dispatchDetail.color = _descentRed;
                    break;

                case DispatchSignal.Approach:
                    _dispatchDetail.SetText("Лети дальше  +{0} монет", PostalFlight.StandardReward);
                    break;

                case DispatchSignal.Card:
                    _postIcon.sprite = _journalSprite;
                    _dispatchTitle.text = "Все три!";
                    _dispatchDetail.text = "Новый след";
                    if (post.IsTraceReward == false)
                    {
                        _dispatchDetail.SetText("+{0} монет", post.Reward);
                    }

                    break;

                case DispatchSignal.Record:
                    _postIcon.sprite = _recordSprite;
                    _dispatchTitle.text = "Новый рекорд";
                    _dispatchDetail.text = "На этом маршруте";
                    break;
            }
        }
    }
}
