using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float MenuControlsTop = 717f;
        private const float ExtraHeightShare = 0.4f;

        private RectTransform _walletPlate;
        private RectTransform _menuCoin;
        private TMP_Text _menuWallet;
        private TMP_Text _menuRecord;
        private TMP_Text _journalCount;
        private TMP_Text _dailyScore;
        private float _displayedBest = -1f;
        private int _displayedWallet = -1;
        private RectTransform _masthead;
        private RectTransform _menuControls;
        private RectTransform _takeoffMark;
        private float _menuMargin;

        private void BuildMenu()
        {
            _main = MakeLayer("Main menu");
            RectTransform main = (RectTransform)_main.transform;
            _masthead = Place("Flight log", main, new Rect(0f, 0f, Width, 296f));
            _menuControls = Place("Dispatch", main, new Rect(0f, MenuControlsTop, Width, 200f));

            BuildScoreboard(_masthead);
            FleetPicture("Тёплый фронт", _masthead, new Rect(37f, 80f, 456f, 206f), "WarmFront");
            BuildMenuActions(_menuControls);
            BuildHangar();
        }

        private void BuildScoreboard(RectTransform header)
        {
            FleetPicture("Personal best trophy", header, new Rect(30f, 28f, 42f, 42f), "Cup");
            Caption("Record label", header, new Rect(81f, 21f, 188f, 21f), "РЕКОРД", 15f, _navy);
            _menuRecord = Caption("Record", header, new Rect(80f, 41f, 222f, 33f), "0 м", 23f, _navy, true);
            FitCaption(_menuRecord, 15f);
            Image enamel = FleetPicture("Wallet badge", header, new Rect(0f, 23f, 140f, 52f), "WalletBadge");
            enamel.type = Image.Type.Sliced;
            enamel.preserveAspect = false;
            _walletPlate = enamel.rectTransform;
            _menuCoin = FleetPicture("Coin mark", header, new Rect(0f, 31f, 34f, 34f), "FlightCoin").rectTransform;
            _menuWallet = Caption("Balance", header, new Rect(320f, 25f, 171f, 46f), "0", 23f, _cream, true);
            _menuWallet.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(_menuWallet, 14f);
        }

        private void BuildMenuActions(RectTransform controls)
        {
            _journalCount = BuildPostButton(controls, 36f, "Flight journal", RunCommand.OpenJournal,
                "PostBook", "Лётная книжка");
            _dailyScore = BuildPostButton(controls, 276f, "Daily departure", RunCommand.Daily,
                "PostDay", "Маршрут дня");
            MakeButton("Take off", controls, new Rect(55f, 0f, 430f, 106f), new RunAction(RunCommand.Start),
                out RectTransform takeoff);
            FleetPicture("Gold wings", takeoff, new Rect(-40f, 0f, 510f, 110f), "Takeoff");
            _takeoffMark = FleetPicture("Takeoff glider", takeoff, new Rect(72f, 24f, 53f, 48f),
                "PaperJet").rectTransform;
            TMP_Text launch = Caption("Launch label", takeoff, new Rect(135f, 0f, 237f, 95f),
                "В ПОЛЁТ", 39f, _navy, true);
            launch.fontStyle = FontStyles.Italic;
            launch.alignment = TextAlignmentOptions.Center;

            BuildDockButton(controls, 36f, "Open hangar", RunCommand.Hangar, "HangarMark", "Ангар", 40f);
            BuildDockButton(controls, 278f, "Main menu settings", RunCommand.OpenSettings,
                "AdjustMark", "Настройки", 20f);
        }

        private TMP_Text BuildPostButton(RectTransform controls, float x, string name, RunCommand command,
            string icon, string title)
        {
            MakeButton(name, controls, new Rect(x, -87f, 228f, 72f), new RunAction(command),
                out RectTransform face);
            WingIcon("Postal ticket", face, new Rect(0f, 0f, 228f, 72f), LoadIcon("PostTicket"), Color.white);
            WingIcon("Postal emblem", face, new Rect(12f, 9f, 48f, 48f), LoadIcon(icon), Color.white);
            TMP_Text heading = Caption("Ticket title", face, new Rect(66f, 8f, 143f, 29f),
                title, 18f, _navy, true);
            heading.alignment = TextAlignmentOptions.Midline;
            FitCaption(heading, 14f);
            TMP_Text detail = Caption("Ticket info", face, new Rect(63f, 33f, 146f, 24f),
                string.Empty, 16.5f, new Color32(32, 82, 94, 255));
            detail.alignment = TextAlignmentOptions.Midline;
            FitCaption(detail, 13f);
            return detail;
        }

        private void BuildDockButton(RectTransform controls, float x, string name, RunCommand command,
            string icon, string title, float inset)
        {
            MakeButton(name, controls, new Rect(x, 122f, 226f, 78f), new RunAction(command),
                out RectTransform face);
            FleetPicture("Enamel key", face, new Rect(0f, 0f, 226f, 78f), "DockButton");
            FleetPicture("Mark", face, new Rect(inset, 18f, 36f, 36f), icon);
            TMP_Text label = Caption("Label", face, new Rect(inset + 46f, 0f, 180f - inset * 2f, 72f),
                title, 22f, _cream, true);
            label.alignment = TextAlignmentOptions.Center;
            FitCaption(label, 17f);
        }

        private void FitMenu(float safeHeight)
        {
            _menuMargin = Mathf.Max(0f, safeHeight - Height) * ExtraHeightShare;
            PositionMenu(_main.alpha);
        }

        private void PositionMenu(float progress)
        {
            float offset = 1f - progress;
            float slide = 28f * offset * offset;
            _masthead.anchoredPosition = new Vector2(-slide, _menuMargin);
            _menuControls.anchoredPosition = new Vector2(0f, -MenuControlsTop - _menuMargin - slide);
        }

        private void AnimateTakeoff()
        {
            if (_isMenu == false || _visibleLayer != _main)
            {
                return;
            }

            float wave = Mathf.Sin(Time.unscaledTime * 2.4f);
            _takeoffMark.anchoredPosition = new Vector2(72f + wave * 2f, -24f + wave * 2f);
        }

        private TMP_Text Wallet(string name, RectTransform parent, float left, float top, out RectTransform coin)
        {
            coin = FleetPicture("Coin mark", parent, new Rect(left, top + 11f, 23f, 23f), "FlightCoin").rectTransform;
            TMP_Text label = Caption(name, parent, new Rect(left + 24f, top, 122f, 45f),
                "0", 22f, _flightPaper, true);
            label.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(label, 14f);
            return label;
        }

        private static void SetWallet(TMP_Text label, RectTransform coin, int balance, ref int displayedBalance)
        {
            if (balance == displayedBalance)
            {
                return;
            }

            SetCount(label, balance, ref displayedBalance);
            float maxWidth = label.rectTransform.rect.width;
            float textWidth = Mathf.Min(label.GetPreferredValues(label.text).x, maxWidth);
            float right = label.rectTransform.anchoredPosition.x + maxWidth;
            float iconWidth = coin.rect.width;
            coin.anchoredPosition = new Vector2(right - textWidth - iconWidth - 9f, coin.anchoredPosition.y);
        }

        private void RenderMenu(RunFrame frame)
        {
            if (frame.Phase == RunPhase.Settings)
            {
                ShowLayer(_settings);
                return;
            }

            if (frame.Phase == RunPhase.Hangar)
            {
                ShowLayer(_hangar);
                return;
            }

            if (_displayedWallet != frame.Coins)
            {
                SetWallet(_menuWallet, _menuCoin, frame.Coins, ref _displayedWallet);
                const float PlateRight = Width - 23f;
                float left = _menuCoin.anchoredPosition.x - 10f;
                _walletPlate.anchoredPosition = new Vector2(left, -23f);
                _walletPlate.sizeDelta = new Vector2(PlateRight - left, 52f);
            }

            JournalFrame journal = frame.ReadJournal();
            _journalCount.SetText("Марки  {0} / {1}", (float)journal.Collected, JournalFrame.StationCount);
            _dailyScore.text = "Базовый планер";
            if (journal.TodayBest > 0)
            {
                _dailyScore.SetText("Сегодня  {0} м", journal.TodayBest);
            }

            SetText(_menuRecord, "{0} м", Mathf.Round(frame.BestDistance), ref _displayedBest);
            ShowLayer(_main);
        }
    }
}
