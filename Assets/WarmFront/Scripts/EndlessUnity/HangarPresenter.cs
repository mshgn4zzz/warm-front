using System;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer.Unity;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;
using WarmFront.Presentation.Endless;

namespace WarmFront.Endless.Unity
{
    public class HangarPresenter : IStartable, ITickable, IDisposable
    {
        private readonly HangarProgress _progress;
        private readonly HangarStorage _storage;
        private readonly EndlessView _view;
        private readonly FlightAudio _audio;
        private readonly GliderDisplay _glider;

        private RunPhase _phase = RunPhase.Menu;
        private bool _isLoading;

        public HangarPresenter(HangarProgress progress, HangarStorage storage, EndlessView view,
            FlightAudio audio, GliderDisplay glider)
        {
            _progress = progress;
            _storage = storage;
            _view = view;
            _audio = audio;
            _glider = glider;
        }

        public void Start()
        {
            _view.Requested += OnRequested;
            _audio.Play();
            Present();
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

            if (keyboard.escapeKey.wasPressedThisFrame && _phase == RunPhase.Hangar)
            {
                OnRequested(new RunAction(RunCommand.Back));
            }
        }

        public void Dispose()
        {
            _view.Requested -= OnRequested;
        }

        private void OnRequested(RunAction action)
        {
            if (_isLoading)
            {
                return;
            }

            bool isChanged = false;
            switch (action.Command)
            {
                case RunCommand.Start:
                    _isLoading = true;
                    SceneManager.LoadSceneAsync(EndlessSceneScope.FlightScene);
                    return;

                case RunCommand.Hangar:
                    _phase = RunPhase.Hangar;
                    break;

                case RunCommand.Back:
                    _phase = RunPhase.Menu;
                    break;

                case RunCommand.BuyUpgrade:
                    isChanged = _progress.TryBuyUpgrade((HangarUpgrade)action.Option);
                    break;

                case RunCommand.BuyOrEquipLivery:
                    isChanged = _progress.TrySelectLivery(action.Option) || _progress.TryBuyLivery(action.Option);
                    break;

                case RunCommand.NextTrack:
                    _audio.NextTrack();
                    break;
            }

            if (isChanged)
            {
                _storage.Save(_progress);
            }

            Present();
        }

        private void Present()
        {
            _view.Render(new RunFrame(_phase, _progress));
            _glider.gameObject.SetActive(_phase == RunPhase.Hangar);
            if (_phase == RunPhase.Hangar)
            {
                _glider.Apply(_progress);
            }
        }
    }
}
