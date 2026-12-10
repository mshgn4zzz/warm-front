using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using WarmFront.Application;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    public class FlightSceneScope : LifetimeScope
    {
        [SerializeField] private CourseDefinition[] _courses;
        [SerializeField] private Transform _craft;
        [SerializeField] private Transform _leftWing;
        [SerializeField] private Transform _rightWing;
        [SerializeField] private Camera _camera;
        [SerializeField] private MonoBehaviour _view;
        [SerializeField] private MonoBehaviour _audio;

        public void SetUp(CourseDefinition[] courses, Transform craft, Transform leftWing, Transform rightWing,
            Camera camera, MonoBehaviour view, MonoBehaviour audio = null)
        {
            _courses = courses;
            _craft = craft;
            _leftWing = leftWing;
            _rightWing = rightWing;
            _camera = camera;
            _view = view;
            _audio = audio;
        }

        protected override void Configure(IContainerBuilder builder)
        {
            if (_courses == null || _courses.Length == 0 || _craft == null
                || _leftWing == null || _rightWing == null || _camera == null)
            {
                throw new InvalidOperationException("The flight scene is missing a course or airframe reference.");
            }

            if (_view is not IFlightView hud)
            {
                throw new InvalidOperationException("The flight HUD must implement IFlightView.");
            }

            IFlightView[] views = { hud };
            if (_audio != null)
            {
                if (_audio is not IFlightView sound)
                {
                    throw new InvalidOperationException("The flight audio must implement IFlightView.");
                }

                views = new[] { hud, sound };
            }

            CourseRoute[] routes = new CourseRoute[_courses.Length];
            for (int index = 0; index < _courses.Length; index++)
            {
                routes[index] = _courses[index].CreateRoute();
            }

            builder.RegisterInstance(_courses);
            builder.RegisterInstance(routes);
            builder.RegisterInstance(views);
            builder.RegisterInstance(new FlightSceneView(_craft, _leftWing, _rightWing, _camera));
            builder.Register<FlightDynamics>(Lifetime.Singleton);
            builder.Register<FlightSession>(Lifetime.Singleton);
            builder.Register<UnityFlightInput>(Lifetime.Singleton);
            builder.Register<IRaceObstacles, PhysicsRaceObstacles>(Lifetime.Singleton);
            builder.Register<IRaceRecords, PlayerPrefsRaceRecords>(Lifetime.Singleton);
            builder.RegisterEntryPoint<FlightPresenter>();
        }
    }
}
