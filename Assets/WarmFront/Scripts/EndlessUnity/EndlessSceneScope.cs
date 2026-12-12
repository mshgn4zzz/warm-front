using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using WarmFront.Domain.Endless;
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
        [SerializeField] private FleetCatalogAsset _catalog;
        [SerializeField] private SceneFlightWipe _passage;
        [SerializeField] private GameObject _paperPlanes;
        [SerializeField] private Transform _backdrop;
        [SerializeField] private EndlessLandscape _landscape;
        [SerializeField] private FlightChaseCamera _chaseCamera;
        [SerializeField] private FlightImpact _impact;
        [SerializeField] private ArcadeFlightMotor _motor;

        public void SetUp(EndlessView view, FlightAudio audio, GliderDisplay glider,
            FleetCatalogAsset catalog, SceneFlightWipe passage)
        {
            _view = view;
            _audio = audio;
            _glider = glider;
            _catalog = catalog;
            _passage = passage;
        }

        public void SetUpMenu(GameObject paperPlanes, Transform backdrop)
        {
            _paperPlanes = paperPlanes;
            _backdrop = backdrop;
        }

        public void SetUpFlight(EndlessLandscape landscape, FlightChaseCamera chaseCamera, FlightImpact impact,
            ArcadeFlightMotor motor)
        {
            _landscape = landscape;
            _chaseCamera = chaseCamera;
            _impact = impact;
            _motor = motor;
        }

        protected override void Configure(IContainerBuilder builder)
        {
            if (_view == null || _audio == null || _glider == null || _catalog == null || _passage == null)
            {
                throw new InvalidOperationException("The view, catalog, aircraft, sound and transition are required.");
            }

            HangarStorage storage = new();
            HangarProgress wallet = storage.Load();
            FleetProgress fleet = storage.LoadFleet(_catalog.CreateCatalog(), wallet);
            builder.RegisterInstance(storage);
            builder.RegisterInstance(wallet);
            builder.RegisterInstance(fleet);
            builder.RegisterInstance(_catalog);
            builder.RegisterInstance(_view);
            builder.RegisterInstance(_audio);
            builder.RegisterInstance(_glider);
            builder.RegisterInstance(_passage);
            if (_landscape == null)
            {
                HangarTurntable turntable = _glider.GetComponent<HangarTurntable>();
                if (turntable == null || _paperPlanes == null || _backdrop == null)
                {
                    throw new InvalidOperationException("The hangar requires its aircraft mount and backgrounds.");
                }

                builder.RegisterInstance(turntable);
                builder.RegisterInstance(_paperPlanes);
                builder.RegisterInstance(_backdrop);
                builder.RegisterEntryPoint<HangarPresenter>();
                return;
            }

            if (_chaseCamera == null || _impact == null || _motor == null)
            {
                throw new InvalidOperationException("The flight camera and impact effects are required.");
            }

            builder.RegisterInstance(new FlightDeparture(FlightAtlas.CreateDefault()));
            builder.RegisterInstance(_landscape);
            builder.RegisterInstance(_chaseCamera);
            builder.RegisterInstance(_impact);
            builder.RegisterInstance(_motor);
            builder.RegisterEntryPoint<EndlessFlightPresenter>();
        }
    }
}
