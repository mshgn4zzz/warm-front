using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const int PageSize = 3;
        private const float DrawerOpenTop = 602f;
        private const float DrawerClosedTop = 894f;

        private readonly string[] _groupLabels = { "Планеры", "Покрытие", "Крылья", "Кокпит" };
        private readonly string[] _partProfiles =
        {
            "HangarAirframePart", "HangarCoatingPart", "HangarWingPart", "HangarCanopyPart"
        };
        private readonly HangarItemTile[] _tiles = new HangarItemTile[PageSize];

        private HangarFrame _hangarFrame;
        private HangarOrbitSurface _orbitSurface;
        private HangarDrawerGrip _drawerGrip;
        private Sprite[] _profiles;
        private Image[] _tabPlates;
        private TMP_Text[] _tabLabels;
        private RectTransform _drawer;
        private RectTransform _hangarCoin;
        private TMP_Text _hangarWallet;
        private TMP_Text _airframe;
        private RectTransform _drawerChevron;
        private TMP_Text _advantage;
        private TMP_Text _tradeoff;
        private TMP_Text _installCaption;
        private TMP_Text _pageNumber;
        private Image _installPlate;
        private RunTapButton _install;
        private RunTapButton _previousPage;
        private RunTapButton _nextPage;
        private int _hangarBank = -1;
        private int _hangarGroup = -1;
        private int _hangarPage;
        private bool _isDrawerOpen;

        public void RenderHangar(HangarFrame frame)
        {
            Build();
            if (_isMenu == false)
            {
                throw new InvalidOperationException("The hangar can only be shown in the menu scene.");
            }

            if (frame.Entries == null)
            {
                throw new ArgumentException("The hangar entries must be assigned.", nameof(frame));
            }

            ShowLayer(_hangar);
            SetWallet(_hangarWallet, _hangarCoin, frame.Coins, ref _hangarBank);
            SetText(_airframe, frame.AirframeName);
            _hangarFrame = frame;
            _isDrawerOpen = frame.IsDrawerOpen;
            _drawerGrip.SetOpen(_isDrawerOpen);

            if (_hangarGroup != frame.Group)
            {
                _hangarGroup = Mathf.Clamp(frame.Group, 0, _groupLabels.Length - 1);
                _hangarPage = FindPartPage(frame);
                UpdateHangarTabs();
            }

            RenderHangarPage();
        }

        private void BuildHangar()
        {
            _hangar = MakeLayer("Hangar");
            RectTransform hangar = (RectTransform)_hangar.transform;
            hangar.gameObject.AddComponent<RectMask2D>();
            FleetPicture("Hangar mast", hangar, new Rect(0f, 0f, Width, 205f), "HangarMast");

            Image orbit = Plate("Hangar orbit surface", hangar, new Rect(0f, 162f, Width, 737f), Color.clear);
            orbit.raycastTarget = true;
            orbit.canvasRenderer.cullTransparentMesh = false;
            _orbitSurface = orbit.gameObject.AddComponent<HangarOrbitSurface>();
            _orbitSurface.Rotated += OnOrbitRequested;

            MakeButton("Back to menu", hangar, new Rect(22f, 39f, 51f, 56f), new RunAction(RunCommand.Back),
                out RectTransform back);
            TMP_Text backArrow = Caption("Back arrow", back, new Rect(0f, 0f, 51f, 52f), "‹", 44f, _sky);
            backArrow.alignment = TextAlignmentOptions.Center;
            Caption("Hangar title", hangar, new Rect(78f, 42f, 290f, 62f), "Ангар", 49f, _flightPaper, true);
            _hangarWallet = Wallet("Hangar balance", hangar, 358f, 49f, out _hangarCoin);
            Plate("Airframe tag", hangar, new Rect(78f, 125f, 20f, 2.5f), _amber);
            _airframe = Caption("Airframe", hangar, new Rect(110f, 111f, 390f, 30f),
                string.Empty, 20f, _sky);

            BuildHangarDrawer(hangar);
        }

        private void BuildHangarDrawer(RectTransform hangar)
        {
            _drawer = Place("Hangar drawer", hangar, new Rect(0f, DrawerClosedTop, Width, Height - DrawerOpenTop));
            Paint(_drawer, _flightPaper).raycastTarget = true;
            Plate("Drawer seam", _drawer, new Rect(0f, 0f, Width, 4f), _amber);

            Image grip = Plate("Hangar drawer grip", _drawer, new Rect(0f, 0f, Width, 69f), Color.clear);
            grip.raycastTarget = true;
            grip.canvasRenderer.cullTransparentMesh = false;
            _drawerGrip = grip.gameObject.AddComponent<HangarDrawerGrip>();
            _drawerGrip.Toggled += OnDrawerToggled;
            Plate("Grip bar", grip.rectTransform, new Rect(245f, 12f, 50f, 3f), _line);
            Caption("Drawer title", grip.rectTransform, new Rect(29f, 26f, 363f, 32f),
                "Комплектация", 24f, _airInk, true);
            _drawerChevron = Place("Drawer chevron", grip.rectTransform, new Rect(486f, 42f, 0f, 0f));
            Image port = Plate("Chevron port", _drawerChevron, new Rect(-12f, -3f, 13f, 2.5f), _airInk);
            Image starboard = Plate("Chevron starboard", _drawerChevron, new Rect(-1f, -4f, 13f, 2.5f), _airInk);
            port.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            starboard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

            BuildHangarTabs();
            BuildHangarItems();
            BuildHangarPurchase();
        }

        private void BuildHangarTabs()
        {
            _profiles = new Sprite[_groupLabels.Length];
            _tabPlates = new Image[_groupLabels.Length];
            _tabLabels = new TMP_Text[_groupLabels.Length];
            for (int index = 0; index < _groupLabels.Length; index++)
            {
                _profiles[index] = Resources.Load<Sprite>("WarmFrontFleet/" + _partProfiles[index]);
                if (_profiles[index] == null)
                {
                    throw new InvalidOperationException("A hangar part silhouette is missing.");
                }

                float left = 26f + index * 122f;
                MakeButton("Hangar group " + index, _drawer, new Rect(left, 75f, 118f, 43f),
                    new RunAction(RunCommand.SelectHangarGroup, index), out RectTransform tab);
                _tabPlates[index] = Plate("Tab plate", tab, new Rect(0f, 0f, 118f, 43f), _flightPaper);
                _tabLabels[index] = Caption("Tab label", tab, new Rect(4f, 0f, 110f, 43f),
                    _groupLabels[index], 17f, _airInk);
                _tabLabels[index].alignment = TextAlignmentOptions.Center;
                FitCaption(_tabLabels[index], 14f);
            }
        }

        private void BuildHangarItems()
        {
            for (int index = 0; index < PageSize; index++)
            {
                Rect itemArea = new(52f + index * 148f, 134f, 140f, 94f);
                RunAction preview = new(RunCommand.PreviewPart, string.Empty);
                RunTapButton button = MakeButton("Hangar item " + index, _drawer, itemArea,
                    preview, out RectTransform content);
                Image panel = Plate("Item plate", content, new Rect(0f, 0f, 140f, 94f), _flightPaper);
                Image rule = Plate("Item rule", content, new Rect(0f, 91f, 140f, 3f), _line);
                Image diagram = WingIcon("Part profile", content, new Rect(37f, 4f, 66f, 41f),
                    _openWingSprite, _sky);
                TMP_Text title = Caption("Part name", content, new Rect(7f, 47f, 126f, 23f),
                    string.Empty, 17f, _airInk);
                TMP_Text detail = Caption("Part detail", content, new Rect(7f, 72f, 126f, 19f),
                    string.Empty, 13f, _muted);
                title.alignment = TextAlignmentOptions.Center;
                detail.alignment = TextAlignmentOptions.Center;
                FitCaption(title, 12f);
                FitCaption(detail, 10f);
                _tiles[index] = new HangarItemTile(button, panel, rule, diagram, title, detail);
            }

            _previousPage = BuildPageArrow("Previous hangar items", 12f, -1, "‹");
            _nextPage = BuildPageArrow("Next hangar items", 495f, 1, "›");
            _pageNumber = Caption("Hangar page", _drawer, new Rect(438f, 234f, 70f, 20f),
                string.Empty, 14f, _muted);
            _pageNumber.alignment = TextAlignmentOptions.MidlineRight;
        }

        private RunTapButton BuildPageArrow(string name, float x, int sign, string text)
        {
            RunTapButton arrow = MakeButton(name, _drawer, new Rect(x, 143f, 36f, 79f),
                new RunAction(RunCommand.PreviewPart, sign), out RectTransform content);
            arrow.Tapped -= NotifyRequested;
            arrow.Tapped += OnPageRequested;
            TMP_Text label = Caption("Page arrow", content, new Rect(0f, 0f, 36f, 79f), text, 34f, _airInk);
            label.alignment = TextAlignmentOptions.Center;
            return arrow;
        }

        private void BuildHangarPurchase()
        {
            Plate("Parts rule", _drawer, new Rect(28f, 244f, 390f, 1f), _line);
            _advantage = Caption("Part advantage", _drawer, new Rect(29f, 257f, 239f, 35f),
                string.Empty, 16f, new Color32(36, 104, 79, 255));
            _tradeoff = Caption("Part tradeoff", _drawer, new Rect(277f, 257f, 234f, 35f),
                string.Empty, 16f, new Color32(143, 73, 43, 255));
            FitCaption(_advantage, 13f);
            FitCaption(_tradeoff, 13f);
            _install = MakeButton("Install selected part", _drawer, new Rect(27f, 301f, 486f, 46f),
                new RunAction(RunCommand.InstallPart, string.Empty), out RectTransform content);
            _installPlate = Plate("Install plate", content, new Rect(0f, 0f, 486f, 46f), _amber);
            _installCaption = Caption("Install label", content,
                new Rect(12f, 0f, 462f, 46f), string.Empty, 21f, _airInk);
            _installCaption.alignment = TextAlignmentOptions.Center;
            FitCaption(_installCaption, 15f);
        }

        private static int FindPartPage(HangarFrame frame)
        {
            for (int index = 0; index < frame.Entries.Count; index++)
            {
                if (frame.Entries[index].Id == frame.SelectedId)
                {
                    return index / PageSize;
                }
            }

            return 0;
        }

        private void UpdateHangarTabs()
        {
            for (int index = 0; index < _groupLabels.Length; index++)
            {
                bool isSelected = index == _hangarGroup;
                _tabPlates[index].color = new Color32(234, 221, 193, 255);
                _tabLabels[index].color = _airInk;
                if (isSelected)
                {
                    _tabPlates[index].color = new Color32(34, 65, 68, 255);
                    _tabLabels[index].color = _flightPaper;
                }
            }
        }

        private void RenderHangarPage()
        {
            int count = _hangarFrame.Entries.Count;
            int pageCount = Mathf.Max(1, (count + PageSize - 1) / PageSize);
            _hangarPage = Mathf.Clamp(_hangarPage, 0, pageCount - 1);
            int first = _hangarPage * PageSize;
            for (int index = 0; index < PageSize; index++)
            {
                int itemIndex = first + index;
                if (itemIndex >= count)
                {
                    _tiles[index].Hide();
                    continue;
                }

                HangarEntry item = _hangarFrame.Entries[itemIndex];
                bool isSelected = item.Id == _hangarFrame.SelectedId;
                _tiles[index].Render(item, _profiles[_hangarGroup], isSelected);
            }

            _previousPage.gameObject.SetActive(_hangarPage > 0);
            _nextPage.gameObject.SetActive(_hangarPage < pageCount - 1);
            _pageNumber.gameObject.SetActive(pageCount > 1);
            _pageNumber.SetText("{0}/{1}", (float)(_hangarPage + 1), pageCount);
            RenderPartSelection(first, Mathf.Min(count, first + PageSize));
        }

        private void RenderPartSelection(int first, int end)
        {
            for (int index = first; index < end; index++)
            {
                HangarEntry entry = _hangarFrame.Entries[index];
                if (entry.Id == _hangarFrame.SelectedId)
                {
                    RenderPartPurchase(entry);
                    return;
                }
            }

            _advantage.text = string.Empty;
            _tradeoff.text = string.Empty;
            _install.gameObject.SetActive(false);
        }

        private void RenderPartPurchase(HangarEntry part)
        {
            _install.gameObject.SetActive(true);
            _install.SetAction(new RunAction(RunCommand.InstallPart, part.Id));
            SetText(_advantage, "↑  " + part.Advantage);
            SetText(_tradeoff, "↓  " + part.Tradeoff);
            bool isAffordable = part.IsOwned || _hangarFrame.Coins >= part.Price;
            bool isAvailable = part.IsCompatible && part.IsEquipped == false && isAffordable;
            _install.SetAvailable(isAvailable);
            _installPlate.color = new Color32(230, 217, 189, 255);
            if (isAvailable)
            {
                _installPlate.color = _amber;
            }

            _installCaption.text = ReadInstallLabel(part, isAffordable);
        }

        private static string ReadInstallLabel(HangarEntry part, bool isAffordable)
        {
            if (part.IsCompatible == false)
            {
                return "Несовместимо";
            }

            if (part.IsEquipped)
            {
                return "Установлено";
            }

            if (part.IsOwned)
            {
                return "Установить";
            }

            if (isAffordable == false)
            {
                return $"Нужно монет · {part.Price}";
            }

            return $"Купить · {part.Price}";
        }

        private void AnimateHangarDrawer()
        {
            if (_drawer == null || _visibleLayer != _hangar)
            {
                return;
            }

            float top = DrawerClosedTop;
            float angle = 0f;
            if (_isDrawerOpen)
            {
                top = DrawerOpenTop;
                angle = 180f;
            }

            _drawerChevron.localRotation = Quaternion.Euler(0f, 0f, angle);
            Vector2 position = _drawer.anchoredPosition;
            float next = Mathf.MoveTowards(position.y, -top, Time.unscaledDeltaTime * 1130f);
            if (next != position.y)
            {
                _drawer.anchoredPosition = new Vector2(position.x, next);
            }
        }

        private void OnOrbitRequested(Vector2 delta)
        {
            OrbitRequested?.Invoke(delta);
        }

        private void OnDrawerToggled()
        {
            NotifyRequested(new RunAction(RunCommand.ToggleHangarDrawer));
        }

        private void OnPageRequested(RunAction action)
        {
            _hangarPage += action.Option;
            RenderHangarPage();
        }

        private void ReleaseHangarGestures()
        {
            if (_orbitSurface != null)
            {
                _orbitSurface.Rotated -= OnOrbitRequested;
                _drawerGrip.Toggled -= OnDrawerToggled;
                _previousPage.Tapped -= OnPageRequested;
                _nextPage.Tapped -= OnPageRequested;
            }
        }
    }
}
