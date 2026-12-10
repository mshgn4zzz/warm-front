using System;
using System.Numerics;
using WarmFront.Domain;

namespace WarmFront.Application
{
    public class FlightSession
    {
        private const float MaximumStep = 1f / 60f;

        private readonly CourseRoute[] _courses;
        private readonly FlightDynamics _dynamics;
        private readonly IRaceObstacles _obstacles;
        private readonly IRaceRecords _records;

        private double _elapsedSeconds;

        public FlightSession(CourseRoute[] courses, FlightDynamics dynamics, IRaceObstacles obstacles,
            IRaceRecords records)
        {
            if (courses == null || courses.Length == 0)
            {
                throw new ArgumentException("At least one course is required.", nameof(courses));
            }

            _courses = (CourseRoute[])courses.Clone();
            _dynamics = dynamics;
            _obstacles = obstacles;
            _records = records;
            if (_dynamics == null || _obstacles == null || _records == null)
            {
                throw new ArgumentException("The flight session requires dynamics, obstacles, and records.");
            }
            SelectCourse(0);
        }

        public FlightState State { get; private set; }
        public FlightPhase Phase { get; private set; }
        public int CourseIndex { get; private set; }
        public int GatesPassed { get; private set; }
        public float Seconds => (float)_elapsedSeconds;
        public float BestSeconds { get; private set; }
        public float Lift { get; private set; }
        public bool IsNewBest { get; private set; }

        public void SelectCourse(int index)
        {
            if (index < 0 || index >= _courses.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            CourseIndex = index;
            Reset();
            Phase = FlightPhase.Ready;
        }

        public void Begin()
        {
            Reset();
            Phase = FlightPhase.Racing;
        }

        public void Pause()
        {
            if (Phase == FlightPhase.Racing)
            {
                Phase = FlightPhase.Paused;
            }
        }

        public void Resume()
        {
            if (Phase == FlightPhase.Paused)
            {
                Phase = FlightPhase.Racing;
            }
        }

        public void Advance(FlightControl control, float seconds)
        {
            if (Phase != FlightPhase.Racing || seconds <= 0f || float.IsFinite(seconds) == false)
            {
                return;
            }

            float remaining = seconds;
            while (remaining > 0.000001f && Phase == FlightPhase.Racing)
            {
                float step = MathF.Min(remaining, MaximumStep);
                Simulate(control, step);
                remaining -= step;
            }
        }

        public FlightFrame GetFrame(float delta)
        {
            CourseRoute course = _courses[CourseIndex];
            Vector3 target = Vector3.Zero;
            if (GatesPassed < course.GateCount)
            {
                target = course.GetGate(GatesPassed).Center - State.Position;
            }

            return new FlightFrame(Phase, CourseIndex, course.DisplayName, GatesPassed, course.GateCount, Seconds,
                BestSeconds, State.Speed, State.Position.Y, Lift, State.IsFolded, IsNewBest, delta, target.X, target.Y);
        }

        private void Reset()
        {
            CourseRoute course = _courses[CourseIndex];
            State = _dynamics.Launch(course.Spawn);
            GatesPassed = 0;
            _elapsedSeconds = 0d;
            Lift = 0f;
            BestSeconds = _records.Read(course.Id);
            IsNewBest = false;
        }

        private void Simulate(FlightControl control, float step)
        {
            CourseRoute course = _courses[CourseIndex];
            Vector3 start = State.Position;
            Lift = course.SampleLift(start);
            FlightState proposed = _dynamics.Step(State, control, Lift, step);
            Vector3 end = proposed.Position;
            RouteGate finish = course.GetGate(course.GateCount - 1);
            float fraction = 1f;
            if (end.Z >= finish.Center.Z)
            {
                fraction = Math.Clamp((finish.Center.Z - start.Z) / (end.Z - start.Z), 0f, 1f);
                end = Vector3.Lerp(start, end, fraction);
                end.Z = finish.Center.Z;
            }

            if (course.Contains(end) == false || _obstacles.IsBlocked(start, end, proposed.WingFold))
            {
                Phase = FlightPhase.Crashed;
                return;
            }

            _elapsedSeconds += step * fraction;
            State = new FlightState(end, proposed.Velocity, proposed.WingFold, proposed.Bank, proposed.Pitch);
            UpdateGates(course, start, end);
        }

        private void UpdateGates(CourseRoute course, Vector3 start, Vector3 end)
        {
            while (GatesPassed < course.GateCount)
            {
                RouteGate gate = course.GetGate(GatesPassed);
                if (end.Z < gate.Center.Z)
                {
                    return;
                }

                float fraction = (gate.Center.Z - start.Z) / (end.Z - start.Z);
                Vector3 crossing = Vector3.Lerp(start, end, fraction);
                if (gate.Contains(crossing) == false)
                {
                    Phase = FlightPhase.MissedGate;
                    return;
                }

                GatesPassed++;
            }

            Phase = FlightPhase.Finished;
            if (BestSeconds <= 0f || Seconds < BestSeconds)
            {
                BestSeconds = Seconds;
                IsNewBest = true;
                _records.Save(course.Id, Seconds);
            }
        }
    }
}
