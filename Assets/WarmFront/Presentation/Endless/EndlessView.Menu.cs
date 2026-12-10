using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const int UpgradeCount = 3;
        private const int LiveryCount = 5;
        private const int UpgradeSteps = 3;

        private readonly string[] _upgradeNames = { "Профиль", "Управление", "Механизм крыла" };
        private readonly string[] _upgradeDetails = { "Дольше держит скорость", "Быстрее реагирует на наклон",
            "Быстрее раскрывает крылья" };
        private readonly string[] _liveryNames = { "Лазурь", "Коралл", "Мята", "Цитрус", "Ирис" };
        private readonly Color[] _liveryColors =
        {
            new Color32(34, 187, 221, 255), new Color32(250, 93, 77, 255), new Color32(52, 211, 154, 255),
            new Color32(255, 200, 60, 255), new Color32(157, 104, 246, 255)
        };

        private readonly RunTapButton[] _upgradeButtons = new RunTapButton[UpgradeCount];
        private readonly TMP_Text[] _upgradePrices = new TMP_Text[UpgradeCount];
        private readonly Image[,] _upgradePips = new Image[UpgradeCount, UpgradeSteps];
        private readonly RunTapButton[] _liveryButtons = new RunTapButton[LiveryCount];
        private readonly TMP_Text[] _liveryPrices = new TMP_Text[LiveryCount];
        private readonly Image[] _liveryLines = new Image[LiveryCount];
        private RectTransform _menuCoin;
        private RectTransform _hangarCoin;
        private TMP_Text _menuWallet;
        private TMP_Text _menuRecord;
        private TMP_Text _hangarWallet;
        private float _displayedBest = -1f;
        private int _displayedWallet = -1;
        private int _hangarBank = -1;
        private int _hangarLivery = -1;

        private void BuildMenu()
        {
            _main = MakeLayer("Main menu");
            RectTransform main = (RectTransform)_main.transform;
            Plate("Masthead rule", main, new Rect(30f, 62f, 480f, 1f), _ink);
            Caption("Mode", main, new Rect(30f, 29f, 306f, 25f), "ПОЛЁТ НА ДАЛЬНОСТЬ", 16f, _navy);
            _menuWallet = Wallet("Balance", main, 362f, 17f, out _menuCoin);
            Caption("Title first line", main, new Rect(27f, 79f, 488f, 83f), "ТЁПЛЫЙ", 61f, _navy, true);
            Caption("Title second line", main, new Rect(27f, 151f, 488f, 83f), "ФРОНТ", 61f, _navy, true);
            Plate("Title underline", main, new Rect(30f, 244f, 56f, 5f), _coral);

            BuildMenuActions(main);
            BuildHangar();
        }

        private void BuildMenuActions(RectTransform main)
        {
            Paint(Place("Menu control surface", main, new Rect(0f, 698f, Width, 262f)), _paper);
            Plate("Menu footer rule", main, new Rect(30f, 720f, 480f, 1f), _line);
            Caption("Record label", main, new Rect(30f, 733f, 175f, 33f), "ЛИЧНЫЙ РЕКОРД", 15f, _muted);
            _menuRecord = Caption("Record", main, new Rect(212f, 727f, 298f, 45f), "0 м", 25f, _navy, true);
            _menuRecord.alignment = TextAlignmentOptions.MidlineRight;
            TextButton("Take off", main, new Rect(30f, 780f, 480f, 68f), "В полёт", RunCommand.Start, true);
            TextButton("Open hangar", main, new Rect(30f, 867f, 150f, 58f), "Ангар", RunCommand.Hangar);
            Plate("Footer divider", main, new Rect(198f, 883f, 1f, 26f), _line);
            TextButton("Next track", main, new Rect(218f, 867f, 292f, 58f), "Следующий трек", RunCommand.NextTrack);
        }

        private void BuildHangar()
        {
            _hangar = MakeLayer("Hangar");
            RectTransform hangar = (RectTransform)_hangar.transform;
            Plate("Hangar overhead paper", hangar, new Rect(0f, 0f, Width, 680f), _paper);
            Plate("Hangar left rail", hangar, new Rect(0f, 680f, 30f, 156f), _paper);
            Plate("Hangar right rail", hangar, new Rect(510f, 680f, 30f, 156f), _paper);
            Plate("Hangar footer paper", hangar, new Rect(0f, 836f, Width, 124f), _paper);
            Caption("Hangar title", hangar, new Rect(29f, 41f, 336f, 69f), "Ангар", 53f, _navy, true);
            _hangarWallet = Wallet("Hangar balance", hangar, 362f, 58f, out _hangarCoin);
            Plate("Hangar header rule", hangar, new Rect(30f, 126f, 480f, 2f), _ink);

            Caption("Upgrades", hangar, new Rect(30f, 148f, 480f, 36f), "УЛУЧШЕНИЯ", 18f, _navy, true);
            for (int index = 0; index < UpgradeCount; index++)
            {
                BuildUpgrade(hangar, index);
            }

            Caption("Liveries", hangar, new Rect(30f, 480f, 480f, 39f), "ОКРАСКА", 18f, _navy, true);
            for (int index = 0; index < LiveryCount; index++)
            {
                BuildLivery(hangar, index);
            }

            Plate("Hangar footer rule", hangar, new Rect(30f, 836f, 480f, 1f), _line);
            TextButton("Back to menu", hangar, new Rect(30f, 853f, 480f, 68f), "К вылету", RunCommand.Back, true);
        }

        private TMP_Text Wallet(string name, RectTransform parent, float left, float top, out RectTransform coin)
        {
            coin = Place("Coin mark", parent, new Rect(left, top + 22f, 11f, 11f));
            coin.pivot = new Vector2(0.5f, 0.5f);
            coin.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Paint(coin, _coral);
            TMP_Text label = Caption(name, parent, new Rect(left + 18f, top, 130f, 45f), "0", 22f, _navy, true);
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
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
            coin.anchoredPosition = new Vector2(right - textWidth - 19f, coin.anchoredPosition.y);
        }

        private void BuildUpgrade(RectTransform hangar, int index)
        {
            float top = 190f + index * 90f;
            Caption("Upgrade name", hangar, new Rect(30f, top, 314f, 31f), _upgradeNames[index], 23f, _ink);
            Caption("Upgrade effect", hangar, new Rect(30f, top + 33f, 315f, 21f), _upgradeDetails[index], 16f, _muted);

            for (int step = 0; step < UpgradeSteps; step++)
            {
                _upgradePips[index, step] = Plate("Upgrade level", hangar,
                    new Rect(30f + step * 31f, top + 66f, 24f, 4f), _line);
            }

            _upgradeButtons[index] = MakeButton("Buy " + _upgradeNames[index], hangar, new Rect(374f, top, 136f, 70f),
                new RunAction(RunCommand.BuyUpgrade, index), out RectTransform content);
            Plate("Upgrade button", content, new Rect(0f, 0f, 136f, 70f), _cream);
            Plate("Upgrade keyline", content, new Rect(0f, 69f, 136f, 1f), _line);
            Plate("Price mark", content, new Rect(12f, 31f, 6f, 6f), _coral);
            _upgradePrices[index] = Caption("Upgrade price", content, new Rect(12f, 0f, 112f, 70f), "0", 19f, _navy);
            _upgradePrices[index].alignment = TextAlignmentOptions.Center;
        }

        private void BuildLivery(RectTransform hangar, int index)
        {
            float left = 30f + index * 97f;
            _liveryButtons[index] = MakeButton("Livery " + _liveryNames[index], hangar,
                new Rect(left, 533f, 92f, 127f), new RunAction(RunCommand.BuyOrEquipLivery, index),
                out RectTransform content);

            Plate("Livery paper", content, new Rect(0f, 0f, 92f, 127f), _cream);
            RectTransform diagram = Place("Livery diagram", content, new Rect(15f, 12f, 62f, 44f));
            RunWingsGraphic wing = diagram.gameObject.AddComponent<RunWingsGraphic>();
            wing.color = _liveryColors[index];
            wing.raycastTarget = false;
            _liveryLines[index] = Plate("Livery accent", content, new Rect(9f, 62f, 74f, 3f), _line);
            TMP_Text title = Caption("Livery name", content, new Rect(0f, 73f, 92f, 23f),
                _liveryNames[index], 17f, _ink);
            title.alignment = TextAlignmentOptions.Center;
            _liveryPrices[index] = Caption("Livery state", content, new Rect(0f, 100f, 92f, 22f), "0", 14f, _muted);
            _liveryPrices[index].alignment = TextAlignmentOptions.Center;
        }

        private void RenderMenu(RunFrame frame)
        {
            SetWallet(_menuWallet, _menuCoin, frame.Coins, ref _displayedWallet);
            SetText(_menuRecord, "{0} м", Mathf.Round(frame.BestDistance), ref _displayedBest);

            if (frame.Phase == RunPhase.Hangar)
            {
                ShowLayer(_hangar);
                UpdateHangar(frame);
                return;
            }

            ShowLayer(_main);
        }

        private void UpdateHangar(RunFrame frame)
        {
            if (_hangarBank == frame.Coins && _hangarLivery == frame.EquippedLivery)
            {
                return;
            }

            SetWallet(_hangarWallet, _hangarCoin, frame.Coins, ref _hangarBank);
            _hangarLivery = frame.EquippedLivery;

            for (int index = 0; index < UpgradeCount; index++)
            {
                UpdateUpgrade(frame, index);
            }

            for (int index = 0; index < LiveryCount; index++)
            {
                UpdateLivery(frame, index);
            }
        }

        private void UpdateUpgrade(RunFrame frame, int index)
        {
            int level = frame.GetUpgradeLevel(index);
            int price = frame.GetUpgradeCost(index);
            bool isMaximum = price <= 0 || level >= UpgradeSteps;
            bool isAffordable = isMaximum == false && frame.Coins >= price;
            _upgradeButtons[index].SetAvailable(isAffordable);
            _upgradePrices[index].color = _muted;

            if (isAffordable)
            {
                _upgradePrices[index].color = _navy;
            }

            if (isMaximum)
            {
                SetText(_upgradePrices[index], "Максимум");
            }
            else
            {
                _upgradePrices[index].SetText("{0}", price);
            }

            for (int step = 0; step < UpgradeSteps; step++)
            {
                Color color = _line;
                if (step < level)
                {
                    color = _ink;
                }

                _upgradePips[index, step].color = color;
            }
        }

        private void UpdateLivery(RunFrame frame, int index)
        {
            bool isEquipped = index == frame.EquippedLivery;
            bool isOwned = frame.IsLiveryOwned(index);
            int price = frame.GetLiveryCost(index);
            _liveryButtons[index].SetAvailable(isEquipped == false && (isOwned || frame.Coins >= price));
            _liveryLines[index].color = _line;
            _liveryPrices[index].color = _muted;

            if (isEquipped)
            {
                _liveryLines[index].color = _navy;
                _liveryPrices[index].color = _navy;
                SetText(_liveryPrices[index], "Выбрана");
                return;
            }

            if (isOwned)
            {
                SetText(_liveryPrices[index], "Выбрать");
                return;
            }

            _liveryPrices[index].SetText("{0}", price);
        }
    }
}
