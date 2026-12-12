using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const int ColumnCount = 3;
        private const float TileWidth = 148f;
        private const float TileHeight = 94f;
        private const float ColumnSpacing = 160f;
        private const float RowSpacing = 104f;
        private const float CatalogHeight = 200f;
        private const float PreviewTop = 195f;
        private const float DrawerOpenTop = 530f;
        private const float GripHeight = 60f;
        private const float DrawerClosedTop = Height - GripHeight;

        private readonly string[] _groupLabels = { "Планеры", "Покрытия", "Крылья", "Кабины" };
        private readonly string[] _partProfiles =
        {
            "HangarAirframePart", "HangarCoatingPart", "HangarWingPart", "HangarCanopyPart"
        };

        private readonly List<List<HangarItemTile>> _pages = new List<List<HangarItemTile>>();

        private HangarFrame _hangarFrame;
        private HangarOrbitSurface _orbitSurface;
        private HangarDrawerGrip _drawerGrip;
        private Sprite[] _profiles;
        private ScrollRect[] _catalogs;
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
        private Image _installPlate;
        private RunTapButton _install;
        private int _hangarBank = -1;
        private bool _isDrawerOpen;

        public RectTransform HangarViewport { get; private set; }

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
            RectTransform orbit = (RectTransform)_orbitSurface.transform;
            float orbitBottom = DrawerClosedTop;
            if (_isDrawerOpen)
            {
                orbitBottom = DrawerOpenTop;
            }

            orbit.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, orbitBottom - PreviewTop);

            RenderHangarCatalog();
            RenderPartSelection();
        }

        private void BuildHangar()
        {
            _hangar = MakeLayer("Hangar");
            RectTransform hangar = (RectTransform)_hangar.transform;
            hangar.gameObject.AddComponent<RectMask2D>();
            FleetPicture("Hangar mast", hangar, new Rect(0f, 0f, Width, 205f), "HangarMast");

            Rect stage = new Rect(0f, PreviewTop, Width, DrawerOpenTop - PreviewTop);
            HangarViewport = Place("Aircraft framing", hangar, stage);
            Image orbit = Plate("Hangar orbit surface", hangar, stage, Color.clear);
            orbit.raycastTarget = true;
            orbit.canvasRenderer.cullTransparentMesh = false;
            _orbitSurface = orbit.gameObject.AddComponent<HangarOrbitSurface>();
            _orbitSurface.Rotated += OnOrbitRequested;

            MakeButton("Back to menu", hangar, new Rect(22f, 39f, 51f, 56f), new RunAction(RunCommand.Back),
                out RectTransform back);
            TMP_Text backArrow = Caption("Back arrow", back, new Rect(0f, 0f, 51f, 52f), "‹", 44f, _sky);
            backArrow.alignment = TextAlignmentOptions.Center;
            Caption("Hangar title", hangar, new Rect(78f, 42f, 290f, 62f), "Ангар", 49f, _flightPaper, true);
            MakeButton("Hangar journal", hangar, new Rect(260f, 35f, 66f, 65f),
                new RunAction(RunCommand.OpenJournal), out RectTransform journal);
            WingIcon("Pilot log", journal, new Rect(6f, 5f, 54f, 54f), LoadIcon("PostBook"), Color.white);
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

            Image grip = Plate("Hangar drawer grip", _drawer, new Rect(0f, 0f, Width, GripHeight), Color.clear);
            grip.raycastTarget = true;
            grip.canvasRenderer.cullTransparentMesh = false;
            _drawerGrip = grip.gameObject.AddComponent<HangarDrawerGrip>();
            _drawerGrip.SetUp(grip);
            _drawerGrip.Toggled += OnDrawerToggled;
            Plate("Grip bar", grip.rectTransform, new Rect(245f, 12f, 50f, 3f), _line);
            Caption("Drawer title", grip.rectTransform, new Rect(29f, 19f, 363f, 32f),
                "Комплектация", 24f, _airInk, true);
            _drawerChevron = Place("Drawer chevron", grip.rectTransform, new Rect(486f, 35f, 0f, 0f));
            Image port = Plate("Chevron port", _drawerChevron, new Rect(-12f, -3f, 13f, 2.5f), _airInk);
            Image starboard = Plate("Chevron starboard", _drawerChevron, new Rect(-1f, -4f, 13f, 2.5f), _airInk);
            port.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            starboard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

            BuildHangarCatalog();
            BuildHangarPurchase();
        }

        private void BuildHangarCatalog()
        {
            _profiles = new Sprite[_groupLabels.Length];
            _catalogs = new ScrollRect[_groupLabels.Length];
            _tabPlates = new Image[_groupLabels.Length];
            _tabLabels = new TMP_Text[_groupLabels.Length];
            for (int group = 0; group < _groupLabels.Length; group++)
            {
                _profiles[group] = Resources.Load<Sprite>("WarmFrontFleet/" + _partProfiles[group]);
                if (_profiles[group] == null)
                {
                    throw new InvalidOperationException("A hangar part silhouette is missing.");
                }

                MakeButton("Hangar tab " + group, _drawer, new Rect(29f + 121f * group, GripHeight, 119f, 44f),
                    new RunAction(RunCommand.SelectGroup, group), out RectTransform tab);
                _tabPlates[group] = Plate("Tab plate", tab, new Rect(0f, 0f, 119f, 44f), _navy);
                _tabLabels[group] = Caption("Category", tab, new Rect(0f, 0f, 119f, 44f),
                    _groupLabels[group], 17f, _cream);
                _tabLabels[group].alignment = TextAlignmentOptions.Center;
                _catalogs[group] = BuildCatalogPage(group);
                _pages.Add(new List<HangarItemTile>());
            }
        }

        private ScrollRect BuildCatalogPage(int group)
        {
            RectTransform shell = Place("Hangar catalog " + group, _drawer, new Rect(29f, 112f, 482f, CatalogHeight));
            Rect area = new Rect(0f, 0f, 468f, CatalogHeight);
            Image viewport = Plate("Hangar viewport", shell, area, Color.clear);
            viewport.raycastTarget = true;
            viewport.canvasRenderer.cullTransparentMesh = false;
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = shell.gameObject.AddComponent<ScrollRect>();
            scroll.content = Place("Hangar content", viewport.rectTransform, area);
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;
            scroll.verticalScrollbar = BuildHangarScrollbar(shell);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        private Scrollbar BuildHangarScrollbar(RectTransform parent)
        {
            Image track = Plate("Hangar scrollbar", parent, new Rect(471f, 4f, 11f, 192f),
                new Color32(234, 221, 193, 255));
            track.raycastTarget = true;
            Image handle = Plate("Scrollbar thumb", track.rectTransform, new Rect(0f, 0f, 0f, 0f), _muted);
            RectTransform lane = Place("Scrollbar lane", track.rectTransform, new Rect(0f, 0f, 11f, 192f));
            handle.rectTransform.SetParent(lane, false);
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.transition = Selectable.Transition.None;
            return scrollbar;
        }

        private HangarItemTile BuildHangarItem(RectTransform parent)
        {
            Rect itemArea = new(0f, 0f, TileWidth, TileHeight);
            RunAction preview = new(RunCommand.PreviewPart, string.Empty);
            RunTapButton button = MakeButton("Hangar item", parent, itemArea,
                preview, out RectTransform content);
            Image panel = Plate("Item plate", content, new Rect(0f, 0f, TileWidth, TileHeight), _flightPaper);
            Image rule = Plate("Item rule", content, new Rect(0f, 91f, TileWidth, 3f), _line);
            Image diagram = WingIcon("Part profile", content, new Rect(20f, 4f, 108f, 41f),
                _openWingSprite, _sky);
            TMP_Text title = Caption("Part name", content, new Rect(7f, 47f, 134f, 23f),
                string.Empty, 17f, _airInk);
            TMP_Text detail = Caption("Part detail", content, new Rect(7f, 72f, 134f, 19f),
                string.Empty, 13f, _muted);
            title.alignment = TextAlignmentOptions.Center;
            detail.alignment = TextAlignmentOptions.Center;
            FitCaption(title, 12f);
            FitCaption(detail, 10f);
            return new HangarItemTile(button, panel, rule, diagram, title, detail);
        }

        private void BuildHangarPurchase()
        {
            Plate("Parts rule", _drawer, new Rect(29f, 318f, 482f, 1f), _line);
            _advantage = Caption("Part advantage", _drawer, new Rect(29f, 325f, 239f, 29f),
                string.Empty, 16f, new Color32(36, 104, 79, 255));
            _tradeoff = Caption("Part tradeoff", _drawer, new Rect(277f, 325f, 234f, 29f),
                string.Empty, 16f, new Color32(143, 73, 43, 255));
            FitCaption(_advantage, 13f);
            FitCaption(_tradeoff, 13f);
            _install = MakeButton("Install selected part", _drawer, new Rect(27f, 363f, 486f, 53f),
                new RunAction(RunCommand.InstallPart, string.Empty), out RectTransform content);
            _installPlate = Plate("Install plate", content, new Rect(0f, 0f, 486f, 53f), _amber);
            _installCaption = Caption("Install label", content,
                new Rect(12f, 0f, 462f, 53f), string.Empty, 21f, _airInk);
            _installCaption.alignment = TextAlignmentOptions.Center;
            FitCaption(_installCaption, 15f);
        }

        private void RenderHangarCatalog()
        {
            for (int index = 0; index < _catalogs.Length; index++)
            {
                bool isActive = index == _hangarFrame.Group;
                _catalogs[index].gameObject.SetActive(isActive);
                _tabPlates[index].color = new Color32(230, 217, 189, 255);
                _tabLabels[index].color = _navy;
                if (isActive)
                {
                    _tabPlates[index].color = _navy;
                    _tabLabels[index].color = _amber;
                }
            }

            int group = _hangarFrame.Group;
            ScrollRect scroll = _catalogs[group];
            scroll.enabled = _isDrawerOpen;
            List<HangarItemTile> tiles = _pages[group];
            int count = 0;
            foreach (HangarEntry item in _hangarFrame.Entries)
            {
                if (item.Group != group)
                {
                    continue;
                }

                if (count == tiles.Count)
                {
                    tiles.Add(BuildHangarItem(scroll.content));
                }

                HangarItemTile tile = tiles[count];
                tile.Place(count % ColumnCount * ColumnSpacing, count / ColumnCount * RowSpacing);
                tile.Render(item, _profiles[group], item.Id == _hangarFrame.SelectedId);
                count++;
            }

            for (int index = count; index < tiles.Count; index++)
            {
                tiles[index].Hide();
            }

            int rows = (count + ColumnCount - 1) / ColumnCount;
            float height = Mathf.Max(CatalogHeight, rows * RowSpacing - RowSpacing + TileHeight);
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private void RenderPartSelection()
        {
            foreach (HangarEntry entry in _hangarFrame.Entries)
            {
                if (entry.Id == _hangarFrame.SelectedId)
                {
                    RenderPartPurchase(entry);
                    return;
                }
            }

            SetText(_advantage, string.Empty);
            SetText(_tradeoff, string.Empty);
            _install.gameObject.SetActive(false);
        }

        private void RenderPartPurchase(HangarEntry part)
        {
            _install.gameObject.SetActive(true);
            _install.SetAction(new RunAction(RunCommand.InstallPart, part.Id));
            SetText(_advantage, "+  " + part.Advantage);
            SetText(_tradeoff, "−  " + part.Tradeoff);
            bool isAffordable = part.IsOwned ||
                string.IsNullOrEmpty(part.Requirement) && _hangarFrame.Coins >= part.Price;
            bool isAvailable = part.IsCompatible && part.IsEquipped == false && isAffordable;
            _install.SetAvailable(isAvailable);
            _installPlate.color = new Color32(230, 217, 189, 255);
            if (isAvailable)
            {
                _installPlate.color = _amber;
            }

            _installCaption.text = ReadInstallLabel(part, _hangarFrame.Coins);
        }

        private static string ReadInstallLabel(HangarEntry part, int coins)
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

            if (string.IsNullOrEmpty(part.Requirement) == false)
            {
                return part.Requirement;
            }

            if (coins < part.Price)
            {
                int remaining = part.Price - coins;
                return $"Не хватает монет · {remaining}";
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

        private void ReleaseHangarGestures()
        {
            if (_orbitSurface != null)
            {
                _orbitSurface.Rotated -= OnOrbitRequested;
                _drawerGrip.Toggled -= OnDrawerToggled;
            }
        }
    }
}
