using UnityEngine;
using WarmFront.Application;

namespace WarmFront.Infrastructure
{
    public class FlightEffects : MonoBehaviour, IFlightView
    {
        private const string PulseUniform = "_Pulse";
        private const float MinimumTraceSpeed = 30f;

        [SerializeField] private AudioSource _air;
        [SerializeField] private AudioSource _music;
        [SerializeField] private AudioSource _events;
        [SerializeField] private AudioClip _gate;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _lose;
        [SerializeField] private MeshRenderer[] _markers;
        [SerializeField] private int[] _markersPerCourse;
        [SerializeField] private TrailRenderer[] _trails;

        private MaterialPropertyBlock _block;
        private FlightPhase _lastPhase;
        private int _lastCourse = -1;
        private int _lastGate = -1;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
        }

        public void SetUp(AudioSource air, AudioSource music, AudioSource events,
            AudioClip gate, AudioClip win, AudioClip lose, MeshRenderer[] markers,
            int[] markersPerCourse, TrailRenderer[] trails)
        {
            _air = air;
            _music = music;
            _events = events;
            _gate = gate;
            _win = win;
            _lose = lose;
            _markers = markers;
            _markersPerCourse = markersPerCourse;
            _trails = trails;
        }

        public void Render(FlightFrame frame)
        {
            if (_lastCourse != frame.CourseIndex || _lastGate != frame.GatesPassed || _lastPhase != frame.Phase)
            {
                UpdateMarkers(frame);
                UpdateCue(frame);
                _lastGate = frame.GatesPassed;
                _lastCourse = frame.CourseIndex;
                _lastPhase = frame.Phase;
            }

            UpdateAudio(frame);
            UpdateTraces(frame);
        }

        private void UpdateMarkers(FlightFrame frame)
        {
            int offset = 0;
            for (int course = 0; course < frame.CourseIndex; course++)
            {
                offset += _markersPerCourse[course];
            }

            int active = offset + frame.GatesPassed;
            for (int index = 0; index < _markers.Length; index++)
            {
                float pulse = 0f;
                if (index == active && frame.GatesPassed < frame.GateCount)
                {
                    pulse = 1f;
                }

                _block.SetFloat(PulseUniform, pulse);
                _markers[index].SetPropertyBlock(_block);
            }
        }

        private void UpdateCue(FlightFrame frame)
        {
            if (_lastCourse == frame.CourseIndex && _lastGate >= 0 && frame.GatesPassed > _lastGate
                && frame.Phase == FlightPhase.Racing)
            {
                PlayCue(_gate, 0.62f);
            }

            if (_lastPhase == frame.Phase)
            {
                return;
            }

            switch (frame.Phase)
            {
                case FlightPhase.Finished:
                    PlayCue(_win, 0.73f);
                    break;
                case FlightPhase.Crashed:
                case FlightPhase.MissedGate:
                    PlayCue(_lose, 0.55f);
                    break;
                case FlightPhase.Ready:
                    foreach (TrailRenderer trail in _trails)
                    {
                        trail.Clear();
                    }

                    break;
            }
        }

        private void UpdateAudio(FlightFrame frame)
        {
            bool isFlying = frame.Phase == FlightPhase.Racing;
            float momentum = Mathf.InverseLerp(15f, 60f, frame.Speed);
            float wind = 0.05f;
            float soundtrack = 0.13f;
            if (isFlying)
            {
                wind = 0.17f + momentum * 0.37f + frame.Lift * 0.14f;
                soundtrack = 0.27f;
            }

            float response = 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime);
            _air.volume = Mathf.Lerp(_air.volume, wind, response);
            _air.pitch = Mathf.Lerp(0.73f, 1.24f, momentum);
            _music.volume = Mathf.Lerp(_music.volume, soundtrack, response);
        }

        private void UpdateTraces(FlightFrame frame)
        {
            bool isTrailing = frame.Phase == FlightPhase.Racing && frame.Speed > MinimumTraceSpeed;
            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = isTrailing;
            }
        }

        private void PlayCue(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                _events.PlayOneShot(clip, volume);
            }
        }
    }
}
