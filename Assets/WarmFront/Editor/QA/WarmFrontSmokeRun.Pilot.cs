using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WarmFront.Application;
using WarmFront.Infrastructure;

namespace WarmFront.Editor.QA
{
    public partial class WarmFrontSmokeRun
    {
        private static List<Vector3> BuildWaypoints(CourseDefinition course, int index, bool isShortcut)
        {
            List<Vector3> waypoints = new();
            for (int gate = 0; gate < course.GateCount; gate++)
            {
                Vector3 center = course.GetGate(gate).Center;
                if (gate == 3)
                {
                    if (index == 0)
                    {
                        if (isShortcut)
                        {
                            waypoints.Add(new Vector3(5f, 27f, 398f));
                            waypoints.Add(new Vector3(5f, 27f, 456f));
                        }
                        else
                        {
                            waypoints.Add(new Vector3(5f, 64f, 430f));
                        }
                    }
                    else if (index == 1)
                    {
                        waypoints.Add(new Vector3(22f, 71f, 790f));
                    }
                    else
                    {
                        waypoints.Add(new Vector3(-22f, 77f, 760f));
                    }
                }

                if (index == 1 && gate == 6)
                {
                    waypoints.Add(new Vector3(-8f, 73f, 1605f));
                }

                if (index == 2 && gate == 5)
                {
                    waypoints.Add(new Vector3(24f, 83f, 1310f));
                }

                if (index == 2 && gate == 7)
                {
                    waypoints.Add(new Vector3(-27f, 78f, 1870f));
                }

                waypoints.Add(center);
            }

            return waypoints;
        }

        private IEnumerator FlyCourse(FlightSession run, CourseDefinition course, Camera camera, bool isShortcut = false)
        {
            List<Vector3> waypoints = BuildWaypoints(course, run.CourseIndex, isShortcut);
            int point = 0;
            int lastGate = -1;
            bool hasCaptured = false;
            while (run.Phase == FlightPhase.Racing && run.Seconds < MaximumRunSeconds)
            {
                Vector3 position = new(run.State.Position.X, run.State.Position.Y, run.State.Position.Z);
                if (run.GatesPassed != lastGate)
                {
                    lastGate = run.GatesPassed;
                    Debug.Log($"{course.Id} passed {lastGate} gates at {run.Seconds:F2}s, position {position:F2}.");
                }

                while (point < waypoints.Count - 1 && position.z >= waypoints[point].z)
                {
                    point++;
                }

                if (hasCaptured == false && position.z > 320f && run.CourseIndex > 0)
                {
                    string name = "0" + (run.CourseIndex * 2 + 2) + "-flight";
                    Capture(camera, name);
                    hasCaptured = true;
                }

                if (isShortcut && hasCaptured == false && position.z > 405f)
                {
                    Capture(camera, "02b-narrow-pass");
                    hasCaptured = true;
                }

                bool isFolding = isShortcut && position.z > 384f && position.z < 455f;
                Vector3 next = waypoints[point];
                float horizon = Mathf.Max((next.z - position.z) / run.State.Speed, 0.65f);
                float horizontal = Mathf.Clamp((next.x - position.x) / horizon / 21f, -1f, 1f);
                float climb = Mathf.Clamp((next.y - position.y) / horizon, -8.6f, 11.6f);
                float up = run.Lift * 12.4f * (1f - run.State.WingFold);
                float sink = 0.45f + run.State.WingFold * 3.1f;
                float pitch = Mathf.Clamp((up - sink - climb) / 9.2f, -1f, 1f);
                GamepadState controls = new()
                {
                    leftStick = new Vector2(horizontal, pitch)
                };
                if (isFolding)
                {
                    controls.rightTrigger = 1f;
                }
                InputSystem.QueueStateEvent(_gamepad, controls);
                yield return null;
            }

            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            Ensure(run.Phase == FlightPhase.Finished,
                $"Course {course.Id} stopped in {run.Phase} at {run.State.Position}, target {waypoints[point]}. " +
                $"Progress {run.GatesPassed}/{course.GateCount}, speed {run.State.Speed:F1} m/s.");
            Ensure(run.GatesPassed == course.GateCount && run.BestSeconds > 0f, "Race result was not registered.");
            Debug.Log($"Course {course.Id} finished in {run.Seconds:F2}s at {run.State.Speed:F1} m/s.");
        }
    }
}
