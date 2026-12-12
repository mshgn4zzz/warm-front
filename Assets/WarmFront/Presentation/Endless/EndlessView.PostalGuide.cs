using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private RectTransform _records;
        private RectTransform _guide;
        private TMP_Text _pageButton;
        private TMP_Text _stampCount;
        private TMP_Text _sealCount;
        private float _pageTime;
        private bool _isReadingGuide;

        public void TurnJournalPage()
        {
            if (_journal == null || _visibleLayer != _journal)
            {
                return;
            }

            SetJournalPage(_isReadingGuide == false);
        }

        private void BuildPostalGuide()
        {
            _guide = Place("Postal guide", _leaf, new Rect(0f, 0f, 496f, 742f));
            Caption("Guide title", _guide, new Rect(57f, 108f, 392f, 34f), "Доставка", 23f, _navy, true);
            AddInstruction(147f, "PostChute", "Подхвати письмо",
                "Задень крылом конверт под парашютом.");
            AddInstruction(212f, "PostSatchel", "Догони курьера",
                "Коснись сумки или подвесной корзины.");
            AddInstruction(277f, "PostLanding", "Курьер улетел?",
                "Пролети сквозь кольцо у почтовой башни.");
            AddInstruction(342f, "PostSeal", "Не пропусти кольцо",
                "При промахе письмо упадёт. Награды не будет.");

            Caption("Parcel types", _guide, new Rect(58f, 414f, 393f, 35f), "Особые письма", 21f, _navy, true);
            AddPostage(453f, "PostExpress", "Срочное", "Вручи за 22 с и получи ×2");
            AddPostage(501f, "PostRegistered", "Заказное", "+16 монет при личной передаче");
            AddPostage(549f, "PostFragile", "Хрупкое", "+12 монет. Берегись чаек!");
            AddPostage(605f, "PostGold", "Золотое", "×3. Каждое десятое в серии");
            TMP_Text streak = Caption("Delivery bonuses", _guide, new Rect(53f, 650f, 400f, 26f),
                "Серия из 2 писем ×1,25    •    из 3 ×1,5    •    из 5 ×2", 17.5f, _navy, true);
            FitCaption(streak, 13f);
            streak.alignment = TextAlignmentOptions.Midline;
            _stampCount = AddFinishReward(54f, "coat-airmail");
            _sealCount = AddFinishReward(258f, "coat-comet");
            TMP_Text note = Caption("Collection bonus", _guide, new Rect(52f, 712f, 402f, 30f),
                "За доставку — марка. Лично курьеру — ещё и печать.", 16f, _muted);
            note.alignment = TextAlignmentOptions.Midline;
            FitCaption(note, 13.5f);
        }

        private void AddInstruction(float top, string icon, string title, string detail)
        {
            WingIcon(title, _guide, new Rect(57f, top + 2f, 52f, 50f), LoadIcon(icon), Color.white);
            Caption("Instruction", _guide, new Rect(119f, top, 332f, 24f), title, 18f, _navy, true);
            TMP_Text tip = Caption("Delivery tip", _guide, new Rect(119f, top + 25f, 333f, 25f), detail, 17.5f, _muted);
            FitCaption(tip, 14f);
        }

        private void AddPostage(float top, string icon, string name, string detail)
        {
            WingIcon(name, _guide, new Rect(58f, top + 5f, 36f, 36f), LoadIcon(icon), Color.white);
            Caption("Parcel", _guide, new Rect(98f, top, 110f, 45f), name, 17.5f, _navy, true);
            TMP_Text label = Caption("Postage", _guide, new Rect(208f, top, 240f, 45f), detail, 17.5f, _navy);
            FitCaption(label, 14f);
            label.alignment = TextAlignmentOptions.MidlineRight;
        }

        private TMP_Text AddFinishReward(float left, string id)
        {
            FleetPicture(id, _guide, new Rect(left - 9f, 672f, 98f, 39f), "Profiles/" + id);
            TMP_Text value = Caption("Paint progress", _guide, new Rect(left + 79f, 673f, 121f, 35f),
                string.Empty, 17f, new Color32(146, 54, 27, 255), true);
            FitCaption(value, 13.5f);
            return value;
        }

        private void BuildPageButton()
        {
            MakeButton("Turn journal page", _leaf, new Rect(51f, 744f, 199f, 62f),
                new RunAction(RunCommand.TurnJournalPage), out RectTransform face);
            FleetPicture("Guide key", face, new Rect(0f, 0f, 199f, 62f), "DockButton");
            _pageButton = Caption("Journal page", face, new Rect(18f, 0f, 159f, 55f), "", 17f, _cream, true);
            _pageButton.alignment = TextAlignmentOptions.Midline;
            FitCaption(_pageButton, 14f);
        }

        private void ShowCollection(JournalFrame book)
        {
            _stampCount.SetText("Марки  {0}/8", book.Collected);
            _sealCount.SetText("Печати  {0}/8", book.ExpressCollected);
            if (book.Collected == JournalFrame.StationCount)
            {
                _stampCount.text = "Авиапочта";
            }

            if (book.ExpressCollected == JournalFrame.StationCount)
            {
                _sealCount.text = "Комета";
            }
        }

        private void SetJournalPage(bool isGuide)
        {
            _pageTime = 0f;
            _isReadingGuide = isGuide;
            _guide.gameObject.SetActive(isGuide);
            _records.gameObject.SetActive(isGuide == false);
            _pageButton.text = "Как доставить?";
            if (isGuide)
            {
                _pageButton.text = "К маркам";
            }

            AnimatePageTurn();
        }

        private void AnimatePageTurn()
        {
            const float Duration = 0.24f;
            if (_pageTime >= Duration)
            {
                return;
            }

            _pageTime = Mathf.Min(Duration, _pageTime + Time.unscaledDeltaTime);
            float slide = 34f * (1f - EaseOutCubic(_pageTime / Duration));
            _guide.anchoredPosition = new Vector2(slide, 0f);
            _records.anchoredPosition = new Vector2(-slide, 0f);
        }
    }
}
