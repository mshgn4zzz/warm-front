using UnityEngine;
using VContainer;
using VContainer.Unity;
using WarmFront.EndlessWorld;
using WarmFront.Presentation.Endless;

namespace WarmFront.Endless.Unity
{
    public class EndlessSceneScope : LifetimeScope
    {
        public const string MenuScene = "MainMenu";
        public const string FlightScene = "EndlessFlight";

        [SerializeField] private EndlessView _view;
        [SerializeField] private FlightAudio _audio;
        [SerializeField] private GliderDisplay _glider;
        [SerializeField] private EndlessLandscape _landscape;
        [SerializeField] private FlightChaseCamera _chaseCamera;
        [SerializeField] private FlightImpact _impact;

        public void SetUp(EndlessView view, FlightAudio audio, GliderDisplay glider,
            EndlessLandscape landscape = null, FlightChaseCamera chaseCamera = null, FlightImpact impact = null)
        {
            _view = view;
            _audio = audio;
            _glider = glider;
            _landscape = landscape;
            _chaseCamera = chaseCamera;
            _impact = impact;
        }

        protected override void Configure(IContainerBuilder builder)
        {
            if (_view == null || _audio == null || _glider == null)
            {
                throw new System.InvalidOperationException("The view, audio and glider must be assigned.");
            }

            HangarStorage storage = new();
            builder.RegisterInstance(storage);
            builder.RegisterInstance(storage.Load());
            builder.RegisterInstance(_view);
            builder.RegisterInstance(_audio);
            builder.RegisterInstance(_glider);
            if (_landscape == null)
            {
                builder.RegisterEntryPoint<HangarPresenter>();
                return;
            }

            if (_chaseCamera == null || _impact == null)
            {
                throw new System.InvalidOperationException("The flight camera and impact effects must be assigned.");
            }

            builder.RegisterInstance(_landscape);
            builder.RegisterInstance(_chaseCamera);
            builder.RegisterInstance(_impact);
            builder.RegisterEntryPoint<EndlessFlightPresenter>();
        }
    }
}
