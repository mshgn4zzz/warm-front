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
        private Sprite _basketSprite;
        private Sprite _landingSprite;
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
        private int _lastSeconds;
        private float _relativeHeight;
        private float _relativeSide;
        private string _parcelDistance;
        private bool _isLow;

        public void SetObjective(Vector3 viewport, bool isTracked, Vector3 relative)
        {
            if (_courseNeedle == null)
            {
                return;
            }

            _targetDistance = 0;
            _relativeHeight = 0f;
            _relativeSide = 0f;
            if (isTracked)
            {
                _targetDistance = Mathf.CeilToInt(relative.magnitude);
                _relativeHeight = relative.y;
                _relativeSide = relative.x;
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
            _basketSprite = LoadIcon("PostBasket");
            _landingSprite = LoadIcon("PostLanding");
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
            BuildReceipt();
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
                _lastSeconds = -1;
                BeginReceipt(post);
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
                int distance = Mathf.Max(post.Remaining, _targetDistance);
                SetText(_dispatchDetail, _parcelDistance, distance, ref _dispatchValue);
            }
            else if (_message == DispatchSignal.Pursuit || _message == DispatchSignal.Alongside)
            {
                UpdateOffer(post);
            }
            else if (_message == DispatchSignal.Approach)
            {
                UpdateOffer(post);
                UpdateRingHint();
            }

            AnimateReceipt();
            float fade = Mathf.MoveTowards(_dispatchInk.alpha, target, Time.unscaledDeltaTime * 7.5f);
            _dispatchInk.alpha = fade;
            float offset = (1f - EaseOutCubic(fade)) * 20f;
            _dispatchPlate.anchoredPosition = new Vector2(BannerLeft, _topGutter - 11f + offset);
        }

        private void UpdateOffer(DispatchFrame post)
        {
            int distance = Mathf.Max(post.Remaining, _targetDistance);
            if (distance == _dispatchValue && post.Countdown == _lastSeconds)
            {
                return;
            }

            _dispatchValue = distance;
            _lastSeconds = post.Countdown;
            if (post.Countdown > 0)
            {
                _dispatchDetail.SetText("{0} с   {1} м   +{2}", (float)post.Countdown, distance, post.Offer);
                if (post.Countdown <= 5)
                {
                    _dispatchDetail.color = _descentRed;
                }

                return;
            }

            _dispatchDetail.SetText("{0} м    +{1} монет", (float)distance, post.Offer);
        }

        private void UpdateRingHint()
        {
            string hint = "Сквозь кольцо";
            if (_targetDistance == 0)
            {
                hint = "Курс на почту";
            }

            float lateral = Mathf.Abs(_relativeSide);
            if (lateral > 12f && lateral > Mathf.Abs(_relativeHeight) * 1.2f)
            {
                hint = "Правее к кольцу";
                if (_relativeSide < 0f)
                {
                    hint = "Левее к кольцу";
                }
            }
            else if (_relativeHeight > 12f)
            {
                hint = "Набери высоту";
            }
            else if (_relativeHeight < -12f)
            {
                hint = "Снизься к кольцу";
            }

            if (_dispatchTitle.text != hint)
            {
                _dispatchTitle.text = hint;
            }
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
                    _parcelDistance = post.ReadParcel() + "   {0} м";
                    break;

                case DispatchSignal.Loaded:
                    _postIcon.sprite = _courierSprite;
                    _dispatchTitle.text = post.ReadPickupHint();
                    _dispatchDetail.text = post.ReadRecipient();
                    break;

                case DispatchSignal.Pursuit:
                    _postIcon.sprite = _satchelSprite;
                    _dispatchTitle.text = "Задень сумку";
                    if (post.IsBasket)
                    {
                        _postIcon.sprite = _basketSprite;
                        _dispatchTitle.text = "Задень корзину";
                    }

                    break;

                case DispatchSignal.Alongside:
                    _postIcon.sprite = _courierSprite;
                    _dispatchTitle.text = "Коснись борта";
                    break;

                case DispatchSignal.Empty:
                    _postIcon.sprite = _chuteSprite;
                    _dispatchTitle.text = "Письмо мимо";
                    _dispatchDetail.text = "Ищи следующее";
                    break;

                case DispatchSignal.Missed:
                    _postIcon.sprite = _landingSprite;
                    _dispatchTitle.text = "Курьер ушёл";
                    _dispatchDetail.text = "Довези до почты";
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
                    if (post.Streak > 1)
                    {
                        _dispatchDetail.SetText("{0} подряд   +{1}", (float)post.Streak, post.Reward);
                    }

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
                    _postIcon.sprite = _landingSprite;
                    _dispatchTitle.text = "Сквозь кольцо";
                    break;

                case DispatchSignal.Damaged:
                case DispatchSignal.Dropped:
                    _postIcon.sprite = _warningSprite;
                    _dispatchTitle.text = "Письмо упало";
                    _dispatchDetail.text = "Мимо кольца";
                    if (post.Signal == DispatchSignal.Damaged)
                    {
                        _dispatchTitle.text = "Груз разбит";
                        _dispatchDetail.text = "Задел стаю";
                    }

                    _dispatchDetail.color = _descentRed;
                    break;

                case DispatchSignal.Card:
                    _postIcon.sprite = _journalSprite;
                    _dispatchTitle.text = "Все три!";
                    _dispatchDetail.text = "Новый след";
                    if (post.IsTraceReward == false)
                    {
                        _dispatchDetail.SetText("+{0} монет", post.Reward);
                    if (post.Streak > 1)
                    {
                        _dispatchDetail.SetText("{0} подряд   +{1}", (float)post.Streak, post.Reward);
                    }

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
