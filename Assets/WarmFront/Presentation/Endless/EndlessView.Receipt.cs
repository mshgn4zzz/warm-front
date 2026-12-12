using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private readonly Sprite[] _districts = new Sprite[JournalFrame.StationCount];
        private Sprite[] _postmarks;
        private RectTransform _receipt;
        private CanvasGroup _receiptInk;
        private Image _receiptSeal;
        private TMP_Text _receiptLabel;
        private float _receiptTime;
        private float _stampDelay;
        private float _stampAngle;

        private void BuildReceipt()
        {
            _receipt = Place("Postal receipt", _dispatchPlate, new Rect(0f, 0f, 158f, 53f));
            _receipt.pivot = new Vector2(0.5f, 0.5f);
            _receiptInk = _receipt.gameObject.AddComponent<CanvasGroup>();
            _receiptInk.blocksRaycasts = false;
            _receiptInk.alpha = 0f;
            WingIcon("Perforated ticket", _receipt, new Rect(0f, 0f, 158f, 53f), LoadIcon("PostReceipt"), Color.white);
            for (int index = 0; index < _districts.Length; index++)
            {
                _districts[index] = LoadIcon("Stamp" + index);
            }

            _postmarks = new[]
            {
                _mailSprite, LoadIcon("PostExpress"), LoadIcon("PostFragile"), LoadIcon("PostRegistered"),
                LoadIcon("PostGold")
            };

            _receiptSeal = WingIcon("Postal seal", _receipt, new Rect(10f, 8f, 39f, 36f), _mailSprite, Color.white);
            _receiptLabel = InstrumentCaption("Receipt imprint", _receipt,
                new Rect(58f, 13f, 82f, 26f), "", 15f, new Color32(165, 51, 30, 255), true);
            FitCaption(_receiptLabel, 11.5f);
            _receipt.gameObject.SetActive(false);
        }

        private void BeginReceipt(DispatchFrame post)
        {
            _postIcon.rectTransform.localScale = Vector3.one;
            _receiptTime = 0f;
            _stampDelay = 0.05f;
            _stampAngle = 6f;
            _receiptInk.alpha = 0f;
            switch (post.Signal)
            {
                case DispatchSignal.Loaded:
                    _receiptSeal.sprite = _postmarks[post.Postmark];
                    _receiptLabel.text = post.ReadMark();
                    _stampAngle = -5f;
                    break;

                case DispatchSignal.Express:
                case DispatchSignal.Delivered:
                    _receiptSeal.sprite = _districts[post.Destination];
                    _receiptLabel.text = "ПРИНЯТО";
                    if (post.Signal == DispatchSignal.Express)
                    {
                        _stampDelay = 0.59f;
                    }

                    if (post.Streak > 1)
                    {
                        _receiptLabel.text = "СЕРИЯ " + post.ReadMultiplier();
                    }

                    break;

                default:
                    _receipt.gameObject.SetActive(false);
                    return;
            }

            _receipt.gameObject.SetActive(true);
        }

        private void AnimateReceipt()
        {
            if (_receipt.gameObject.activeSelf == false)
            {
                return;
            }

            _receiptTime += Time.unscaledDeltaTime;
            float age = _receiptTime - _stampDelay;
            if (age <= 0f)
            {
                return;
            }

            if (age >= 1.41f)
            {
                _receipt.gameObject.SetActive(false);
                return;
            }

            float press = Mathf.Clamp01(age / 0.127f);
            float release = Mathf.SmoothStep(0f, 1f, (age - 1.12f) / 0.28f);
            float settle = Mathf.Clamp01((age - 0.127f) / 0.18f);
            float size = 1.47f - 0.56f * press * press + 0.09f * EaseOutCubic(settle);
            size += 0.07f * Mathf.Sin(Mathf.PI * settle);
            _receiptInk.alpha = Mathf.Min(1f, press * 1.84f) * (1f - release);
            _receipt.localScale = Vector3.one * size;
            _receipt.localRotation = Quaternion.Euler(0f, 0f, _stampAngle + 9f * (1f - press) - 6f * release);
            _receipt.anchoredPosition = new Vector2(98f + release * 28f, -117f - release * 13f);

            float kick = 1f + 0.26f * Mathf.Sin(Mathf.PI * settle);
            _postIcon.rectTransform.localScale = Vector3.one * kick;
        }
    }
}
