using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.Presentation.Endless;

namespace WarmFront.Endless.Unity
{
    public class HangarPresenter : IStartable, ITickable, IDisposable
    {
        private readonly HangarProgress _wallet;
        private readonly FleetProgress _fleet;
        private readonly FleetCatalogAsset _catalog;
        private readonly HangarStorage _storage;
        private readonly EndlessView _view;
        private readonly FlightAudio _audio;
        private readonly GliderDisplay _glider;
        private readonly HangarTurntable _turntable;
        private readonly GameObject _paperPlanes;
        private readonly GameObject _hangarBackdrop;
        private readonly SceneFlightWipe _passage;

        private RunPhase _phase = RunPhase.Menu;
        private RunPhase _journalParent;
        private PartSlot _group = PartSlot.Airframe;
        private FleetPartAsset _preview;
        private bool _isDrawerOpen = true;
        private bool _isLoading;

        public HangarPresenter(HangarProgress wallet, FleetProgress fleet, FleetCatalogAsset catalog,
            HangarStorage storage, EndlessView view, FlightAudio audio, GliderDisplay glider,
            HangarTurntable turntable, GameObject paperPlanes, Transform backdrop, SceneFlightWipe passage)
        {
            _wallet = wallet;
            _fleet = fleet;
            _catalog = catalog;
            _storage = storage;
            _view = view;
            _audio = audio;
            _glider = glider;
            _turntable = turntable;
            _paperPlanes = paperPlanes;
            _hangarBackdrop = backdrop.gameObject;
            _passage = passage;
        }

        public void Start()
        {
            _view.Requested += OnRequested;
            _view.OrbitRequested += OnOrbitRequested;
            _view.AudioSettingsChanged += _audio.ApplySettings;
            _audio.Play();
            Present();
            SceneFlightWipe.HideUntilArrival(_paperPlanes);
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame && _phase == RunPhase.Menu)
            {
                OnRequested(new RunAction(RunCommand.Start));
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_phase == RunPhase.Hangar)
                {
                    OnRequested(new RunAction(RunCommand.Back));
                }
                else if (_phase == RunPhase.Journal)
                {
                    OnRequested(new RunAction(RunCommand.CloseJournal));
                }
                else if (_phase == RunPhase.Settings)
                {
                    OnRequested(new RunAction(RunCommand.CloseSettings));
                }
            }
        }

        public void Dispose()
        {
            _view.Requested -= OnRequested;
            _view.OrbitRequested -= OnOrbitRequested;
            _view.AudioSettingsChanged -= _audio.ApplySettings;
            _audio.SaveSettings();
        }

        private void OnRequested(RunAction action)
        {
            if (_isLoading)
            {
                return;
            }

            _audio.PlayControl(action.Command);
            switch (action.Command)
            {
                case RunCommand.Start when _phase == RunPhase.Menu:
                    Launch(default);
                    return;

                case RunCommand.Daily when _phase == RunPhase.Menu:
                    Launch(RouteTicket.CreateDaily(DateTime.UtcNow));
                    return;

                case RunCommand.OpenJournal when _phase == RunPhase.Menu || _phase == RunPhase.Hangar:
                    _journalParent = _phase;
                    _phase = RunPhase.Journal;
                    break;

                case RunCommand.TurnJournalPage when _phase == RunPhase.Journal:
                    _view.TurnJournalPage();
                    return;

                case RunCommand.CloseJournal when _phase == RunPhase.Journal:
                    _phase = _journalParent;
                    break;

                case RunCommand.ToggleDecoration when _phase == RunPhase.Journal:
                    _wallet.Journal.ToggleDecoration();
                    _storage.Save(_wallet, _fleet);
                    break;

                case RunCommand.CycleTrace when _phase == RunPhase.Journal:
                    _wallet.Journal.SelectNextTrace();
                    _storage.Save(_wallet, _fleet);
                    break;

                case RunCommand.Hangar:
                    _phase = RunPhase.Hangar;
                    _group = PartSlot.Airframe;
                    _preview = null;
                    _isDrawerOpen = true;
                    break;

                case RunCommand.Back:
                    _preview = null;
                    _phase = RunPhase.Menu;
                    break;

                case RunCommand.SelectGroup when _phase == RunPhase.Hangar:
                    if (action.Option < 0 || action.Option > (int)PartSlot.Canopy)
                    {
                        return;
                    }

                    _group = (PartSlot)action.Option;
                    _preview = null;
                    break;

                case RunCommand.PreviewPart when _phase == RunPhase.Hangar:
                    _preview = FindEntry(action.ItemId);
                    if (_preview != null)
                    {
                        _group = _preview.Slot;
                    }

                    break;

                case RunCommand.InstallPart when _phase == RunPhase.Hangar:
                    if (_preview != null && _fleet.TryBuyOrEquip(_preview.Id))
                    {
                        _storage.Save(_wallet, _fleet);
                        _preview = null;
                    }

                    break;

                case RunCommand.ToggleHangarDrawer when _phase == RunPhase.Hangar:
                    _isDrawerOpen = _isDrawerOpen == false;
                    break;

                case RunCommand.OpenSettings when _phase == RunPhase.Menu:
                    _phase = RunPhase.Settings;
                    break;

                case RunCommand.CloseSettings when _phase == RunPhase.Settings:
                    _audio.SaveSettings();
                    _phase = RunPhase.Menu;
                    break;
            }

            Present();
        }

        private void Launch(RouteTicket route)
        {
            _isLoading = _passage.TryTravelTo(EndlessSceneScope.FlightScene, _audio.Settings.Effects, route);
            if (_isLoading)
            {
                _paperPlanes.SetActive(false);
            }
        }

        private void OnOrbitRequested(Vector2 delta)
        {
            if (_phase == RunPhase.Hangar)
            {
                _turntable.Orbit(delta);
            }
        }

        private void Present()
        {
            bool isHangar = _phase == RunPhase.Hangar;
            bool isPreviewing = isHangar || _phase == RunPhase.Journal && _journalParent == RunPhase.Hangar;
            _glider.gameObject.SetActive(isPreviewing);
            _paperPlanes.SetActive(isPreviewing == false);
            _hangarBackdrop.SetActive(isPreviewing);
            _view.Render(new RunFrame(_phase, _wallet));
            if (_phase == RunPhase.Settings)
            {
                _view.RenderAudioSettings(_audio.Settings);
            }

            if (isHangar == false)
            {
                return;
            }

            FleetAssembly assembly = _catalog.ReadAssembly(_fleet, _preview);
            _glider.Apply(assembly, _wallet.Tuning, _wallet);
            string equipped = _fleet.GetEquipped(_group).Id;
            string selected = equipped;
            if (_preview != null)
            {
                selected = _preview.Id;
            }

            List<HangarEntry> entries = new();
            foreach (FleetPartAsset asset in _catalog.Parts)
            {
                Color32 color = asset.Swatch;
                uint swatch = (uint)(color.r << 16 | color.g << 8 | color.b);
                entries.Add(new HangarEntry(asset.Id, asset.DisplayName, asset.Detail, asset.Advantage,
                    asset.Tradeoff, asset.Price, _fleet.Owns(asset.Id), asset.Id == _fleet.GetEquipped(asset.Slot).Id,
                    _fleet.IsCompatible(asset.Id), swatch, (int)asset.Slot,
                    JournalFrame.ReadRequirement(asset.Award, _wallet.Journal)));
            }

            _view.RenderHangar(new HangarFrame((int)_group, _wallet.Coins, entries, selected,
                assembly.Airframe.DisplayName, _isDrawerOpen));
            _turntable.FrameModel(_view.HangarViewport);
        }

        private FleetPartAsset FindEntry(string id)
        {
            foreach (FleetPartAsset entry in _catalog.Parts)
            {
                if (string.Equals(entry.Id, id, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }
    }
}
