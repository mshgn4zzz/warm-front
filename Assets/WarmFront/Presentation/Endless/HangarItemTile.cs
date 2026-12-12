using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public class HangarItemTile
    {
        private readonly RunTapButton _button;
        private readonly Image _panel;
        private readonly Image _rule;
        private readonly Image _diagram;
        private readonly TMP_Text _title;
        private readonly TMP_Text _detail;
        private string _partId;
        private Sprite _thumbnail;

        public HangarItemTile(RunTapButton button, Image panel, Image rule, Image diagram, TMP_Text title,
            TMP_Text detail)
        {
            _button = button;
            _panel = panel;
            _rule = rule;
            _diagram = diagram;
            _title = title;
            _detail = detail;
        }

        public void Hide()
        {
            _button.gameObject.SetActive(false);
        }

        public void Place(float left, float top)
        {
            ((RectTransform)_button.transform).anchoredPosition = new Vector2(left, -top);
        }

        public void Render(HangarEntry item, Sprite profile, bool isSelected)
        {
            _button.gameObject.name = "Hangar item " + item.Id;
            _button.gameObject.SetActive(true);
            _button.SetAction(new RunAction(RunCommand.PreviewPart, item.Id));
            _title.text = item.Name;
            _detail.text = item.Detail;
            if (item.IsOwned == false)
            {
                _detail.text = item.Requirement;
                if (string.IsNullOrEmpty(item.Requirement))
                {
                    _detail.text = item.Price + " мон.";
                }
            }
            else if (item.IsEquipped)
            {
                _detail.text = "Установлено";
            }

            if (_partId != item.Id)
            {
                _partId = item.Id;
                _thumbnail = Resources.Load<Sprite>("WarmFrontFleet/Profiles/" + _partId);
            }

            _diagram.sprite = _thumbnail;
            _diagram.color = Color.white;
            if (_thumbnail == null)
            {
                _diagram.sprite = profile;
                _diagram.color = new Color32((byte)(item.Swatch >> 16), (byte)(item.Swatch >> 8),
                    (byte)item.Swatch, 255);
            }
            _panel.color = new Color32(246, 232, 205, 255);
            _rule.color = new Color32(196, 177, 143, 255);
            if (item.IsEquipped)
            {
                _rule.color = new Color32(69, 131, 117, 255);
            }

            if (isSelected)
            {
                _panel.color = new Color32(255, 216, 138, 255);
                _rule.color = new Color32(17, 40, 54, 255);
            }

            if (item.IsCompatible == false)
            {
                Color faded = _diagram.color;
                faded.a = 0.43f;
                _diagram.color = faded;
            }
        }
    }
}
