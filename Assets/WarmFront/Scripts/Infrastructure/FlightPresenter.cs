using UnityEngine;
using VContainer.Unity;
using WarmFront.Application;

namespace WarmFront.Infrastructure
{
    public class FlightPresenter : IStartable, ITickable
    {
        private readonly FlightSession _session;
        private readonly CourseDefinition[] _courses;
        private readonly UnityFlightInput _input;
        private readonly FlightSceneView _scene;
        private readonly IFlightView[] _views;

        public FlightPresenter(FlightSession session, CourseDefinition[] courses, UnityFlightInput input,
            FlightSceneView scene, IFlightView[] views)
        {
            _session = session;
            _courses = courses;
            _input = input;
            _scene = scene;
            _views = views;
        }

        public void Start()
        {
            ActivateCourse(0);
            Render(0f);
        }

        public void Tick()
        {
            HandleMenuInput();
            float frameSeconds = Mathf.Min(Time.deltaTime, 0.25f);
            _session.Advance(_input.ReadFlight(), frameSeconds);
            Render(frameSeconds);
        }

        private void HandleMenuInput()
        {
            if (_input.IsRetryPressed && _session.Phase != FlightPhase.Ready)
            {
                Launch();
                return;
            }

            if (_input.IsPausePressed)
            {
                TogglePauseOrMenu();
                return;
            }

            if (_session.Phase == FlightPhase.Racing)
            {
                return;
            }

            if (_session.Phase == FlightPhase.Paused)
            {
                if (_input.IsAcceptPressed)
                {
                    _session.Resume();
                }

                return;
            }

            int selected = _input.ReadCourse();
            if (selected >= 0 && selected < _courses.Length)
            {
                ActivateCourse(selected);
            }

            if (_input.IsAcceptPressed == false)
            {
                return;
            }

            if (_session.Phase == FlightPhase.Finished)
            {
                ActivateCourse((_session.CourseIndex + 1) % _courses.Length);
            }

            Launch();
        }

        private void TogglePauseOrMenu()
        {
            switch (_session.Phase)
            {
                case FlightPhase.Racing:
                    _session.Pause();
                    break;

                case FlightPhase.Paused:
                    _session.Resume();
                    break;

                case FlightPhase.Ready:
                    break;

                default:
                    ActivateCourse(_session.CourseIndex);
                    break;
            }
        }

        private void ActivateCourse(int index)
        {
            _session.SelectCourse(index);
            for (int route = 0; route < _courses.Length; route++)
            {
                _courses[route].gameObject.SetActive(route == index);
            }

            Physics.SyncTransforms();
            _scene.Render(_session.State, 0f, true);
        }

        private void Launch()
        {
            _session.Begin();
            _scene.Render(_session.State, 0f, true);
        }

        private void Render(float frameSeconds)
        {
            float visualSeconds = frameSeconds;
            if (_session.Phase == FlightPhase.Paused)
            {
                visualSeconds = 0f;
            }

            _scene.Render(_session.State, visualSeconds, false);
            FlightFrame frame = _session.GetFrame(frameSeconds);
            foreach (IFlightView view in _views)
            {
                view.Render(frame);
            }
        }
    }
}
