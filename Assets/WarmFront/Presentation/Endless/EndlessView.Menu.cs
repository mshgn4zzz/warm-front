using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private RectTransform _menuCoin;
        private TMP_Text _menuWallet;
        private TMP_Text _menuRecord;
        private float _displayedBest = -1f;
        private int _displayedWallet = -1;

        private void BuildMenu()
        {
            _main = MakeLayer("Main menu");
            RectTransform main = (RectTransform)_main.transform;
            FleetPicture("Aeronautical chart", main, new Rect(0f, 0f, Width, Height), "MenuChart");
            Plate("Masthead rule", main, new Rect(34f, 85f, 472f, 1.4f), new Color32(111, 156, 152, 255));
            Caption("Mode", main, new Rect(34f, 52f, 298f, 25f), "ПОЛЁТ НА ДАЛЬНОСТЬ", 17f, _sky);
            _menuWallet = Wallet("Balance", main, 358f, 41f, out _menuCoin);
            Caption("Title first line", main, new Rect(31f, 102f, 475f, 76f), "ТЁПЛЫЙ", 60f, _flightPaper, true);
            Caption("Title second line", main, new Rect(31f, 170f, 475f, 76f), "ФРОНТ", 60f, _sky, true);
            BuildMenuActions(main);
            BuildHangar();
        }

        private void BuildMenuActions(RectTransform main)
        {
            Caption("Record label", main, new Rect(34f, 751f, 228f, 36f), "ЛИЧНЫЙ РЕКОРД", 16f, _sky);
            _menuRecord = Caption("Record", main, new Rect(266f, 742f, 240f, 50f), "0 м", 25f, _flightPaper, true);
            _menuRecord.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(_menuRecord, 15f);
            Plate("Menu footer rule", main, new Rect(34f, 798f, 472f, 1f), _line);
            LaunchButton("Take off", main, new Rect(30f, 810f, 480f, 68f), "В полёт", RunCommand.Start);

            MakeButton("Open hangar", main, new Rect(30f, 884f, 178f, 58f), new RunAction(RunCommand.Hangar),
                out RectTransform hangar);
            Caption("Hangar label", hangar, new Rect(7f, 0f, 160f, 56f), "Ангар", 21f, _flightPaper);
            Plate("Hangar underline", hangar, new Rect(7f, 43f, 69f, 1f), _sky);
            MakeButton("Main menu settings", main, new Rect(262f, 884f, 248f, 58f),
                new RunAction(RunCommand.OpenSettings), out RectTransform audio);
            TMP_Text settings = Caption("Settings label", audio, new Rect(0f, 0f, 242f, 56f),
                "Настройки", 21f, _flightPaper);
            settings.alignment = TextAlignmentOptions.MidlineRight;
        }

        private RunTapButton LaunchButton(string name, RectTransform parent, Rect area, string title,
            RunCommand command)
        {
            RunTapButton button = MakeButton(name, parent, area, new RunAction(command), out RectTransform content);
            FleetPicture("Amber switch", content, new Rect(0f, 0f, area.width, area.height), "LaunchButton");
            Caption("Launch label", content, new Rect(24f, 2f, area.width - 80f, area.height - 2f),
                title, 26f, _airInk, true);
            TMP_Text pointer = Caption("Launch pointer", content,
                new Rect(area.width - 45f, 3f, 30f, area.height), "›", 31f, _airInk);
            pointer.alignment = TextAlignmentOptions.Center;
            return button;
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
            coin.anchoredPosition = new Vector2(right - textWidth - 32f, coin.anchoredPosition.y);
        }

        private void RenderMenu(RunFrame frame)
        {
            if (frame.Phase == RunPhase.Hangar)
            {
                ShowLayer(_hangar);
                return;
            }

            SetWallet(_menuWallet, _menuCoin, frame.Coins, ref _displayedWallet);
            SetText(_menuRecord, "{0} м", Mathf.Round(frame.BestDistance), ref _displayedBest);
            ShowLayer(_main);
        }
    }
}
