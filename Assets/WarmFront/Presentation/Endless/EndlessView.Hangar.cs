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
        private const float GroupHeadingHeight = 36f;
        private const float DrawerOpenTop = 570f;
        private const float DrawerClosedTop = 890f;

        private readonly string[] _groupLabels = { "Планеры", "Покрытия", "Крылья", "Кокпиты" };
        private readonly string[] _partProfiles =
        {
            "HangarAirframePart", "HangarCoatingPart", "HangarWingPart", "HangarCanopyPart"
        };
        private readonly List<HangarItemTile> _tiles = new List<HangarItemTile>();

        private HangarFrame _hangarFrame;
        private HangarOrbitSurface _orbitSurface;
        private HangarDrawerGrip _drawerGrip;
        private Sprite[] _profiles;
        private RectTransform[] _headings;
        private ScrollRect _catalog;
        private RectTransform _catalogContent;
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
            _catalog.enabled = _isDrawerOpen;

            RenderHangarCatalog();
            RenderPartSelection();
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

            BuildHangarCatalog();
            BuildHangarPurchase();
        }

        private void BuildHangarCatalog()
        {
            RectTransform shell = Place("Hangar catalog", _drawer, new Rect(29f, 68f, 482f, 214f));
            Image viewport = Plate("Hangar viewport", shell, new Rect(0f, 0f, 468f, 214f), Color.clear);
            viewport.raycastTarget = true;
            viewport.canvasRenderer.cullTransparentMesh = false;
            viewport.gameObject.AddComponent<RectMask2D>();
            _catalogContent = Place("Hangar content", viewport.rectTransform, new Rect(0f, 0f, 468f, 214f));

            _catalog = shell.gameObject.AddComponent<ScrollRect>();
            _catalog.content = _catalogContent;
            _catalog.viewport = viewport.rectTransform;
            _catalog.horizontal = false;
            _catalog.vertical = true;
            _catalog.movementType = ScrollRect.MovementType.Clamped;
            _catalog.scrollSensitivity = 36f;
            _catalog.verticalScrollbar = BuildHangarScrollbar(shell);

            _headings = new RectTransform[_groupLabels.Length];
            _profiles = new Sprite[_groupLabels.Length];
            for (int index = 0; index < _groupLabels.Length; index++)
            {
                _profiles[index] = Resources.Load<Sprite>("WarmFrontFleet/" + _partProfiles[index]);
                if (_profiles[index] == null)
                {
                    throw new InvalidOperationException("A hangar part silhouette is missing.");
                }

                RectTransform heading = Place("Hangar section " + index, _catalogContent,
                    new Rect(0f, 0f, 468f, GroupHeadingHeight));
                Caption("Section name", heading, new Rect(1f, 0f, 462f, 30f),
                    _groupLabels[index], 19f, _airInk, true);
                Plate("Section rule", heading, new Rect(0f, 31f, 468f, 1f), _line);
                _headings[index] = heading;
            }
        }

        private Scrollbar BuildHangarScrollbar(RectTransform parent)
        {
            Image track = Plate("Hangar scrollbar", parent, new Rect(471f, 4f, 11f, 206f),
                new Color32(234, 221, 193, 255));
            track.raycastTarget = true;
            Image handle = Plate("Scrollbar thumb", track.rectTransform, new Rect(3f, 0f, 5f, 20f), _muted);
            RectTransform lane = Place("Scrollbar lane", track.rectTransform, new Rect(0f, 0f, 11f, 206f));
            handle.rectTransform.SetParent(lane, false);
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.transition = Selectable.Transition.None;
            return scrollbar;
        }

        private HangarItemTile BuildHangarItem()
        {
            Rect itemArea = new(0f, 0f, TileWidth, TileHeight);
            RunAction preview = new(RunCommand.PreviewPart, string.Empty);
            RunTapButton button = MakeButton("Hangar item", _catalogContent, itemArea,
                preview, out RectTransform content);
            Image panel = Plate("Item plate", content, new Rect(0f, 0f, TileWidth, TileHeight), _flightPaper);
            Image rule = Plate("Item rule", content, new Rect(0f, 91f, TileWidth, 3f), _line);
            Image diagram = WingIcon("Part profile", content, new Rect(41f, 4f, 66f, 41f),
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
            Plate("Parts rule", _drawer, new Rect(29f, 289f, 482f, 1f), _line);
            _advantage = Caption("Part advantage", _drawer, new Rect(29f, 298f, 239f, 29f),
                string.Empty, 16f, new Color32(36, 104, 79, 255));
            _tradeoff = Caption("Part tradeoff", _drawer, new Rect(277f, 298f, 234f, 29f),
                string.Empty, 16f, new Color32(143, 73, 43, 255));
            FitCaption(_advantage, 13f);
            FitCaption(_tradeoff, 13f);
            _install = MakeButton("Install selected part", _drawer, new Rect(27f, 332f, 486f, 47f),
                new RunAction(RunCommand.InstallPart, string.Empty), out RectTransform content);
            _installPlate = Plate("Install plate", content, new Rect(0f, 0f, 486f, 46f), _amber);
            _installCaption = Caption("Install label", content,
                new Rect(12f, 0f, 462f, 46f), string.Empty, 21f, _airInk);
            _installCaption.alignment = TextAlignmentOptions.Center;
            FitCaption(_installCaption, 15f);
        }

        private void RenderHangarCatalog()
        {
            int tileIndex = 0;
            float top = 0f;
            for (int group = 0; group < _groupLabels.Length; group++)
            {
                RectTransform heading = _headings[group];
                heading.anchoredPosition = new Vector2(0f, -top);
                int itemIndex = 0;
                foreach (HangarEntry item in _hangarFrame.Entries)
                {
                    if (item.Group != group)
                    {
                        continue;
                    }

                    if (tileIndex == _tiles.Count)
                    {
                        _tiles.Add(BuildHangarItem());
                    }

                    int row = itemIndex / ColumnCount;
                    int column = itemIndex % ColumnCount;
                    HangarItemTile tile = _tiles[tileIndex];
                    tile.Place(column * ColumnSpacing, top + GroupHeadingHeight + row * RowSpacing);
                    tile.Render(item, _profiles[group], item.Id == _hangarFrame.SelectedId);
                    itemIndex++;
                    tileIndex++;
                }

                heading.gameObject.SetActive(itemIndex > 0);
                if (itemIndex > 0)
                {
                    int rows = (itemIndex + ColumnCount - 1) / ColumnCount;
                    top += GroupHeadingHeight + rows * RowSpacing;
                }
            }

            for (int index = tileIndex; index < _tiles.Count; index++)
            {
                _tiles[index].Hide();
            }

            _catalogContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, top);
            _catalog.verticalScrollbar.gameObject.SetActive(top > _catalog.viewport.rect.height);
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
