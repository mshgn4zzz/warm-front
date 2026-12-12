using System;
using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class CoinChimes
    {
        private const int VoiceCount = 6;
        private const double NoteSpacing = 0.06;
        private const float Level = 0.135f;

        private readonly int[] _semitones = { 0, 2, 4, 7, 9, 12 };
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private int _nextVoice;
        private double _nextOnset;

        public CoinChimes(Transform parent, AudioClip clip)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            GameObject emitter = new GameObject("Coin chimes");
            emitter.transform.SetParent(parent, false);
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource voice = emitter.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.clip = clip;
                _voices[i] = voice;
            }
        }

        public void SetVolume(float effects)
        {
            float volume = Level * Mathf.Clamp01(effects);
            foreach (AudioSource voice in _voices)
            {
                voice.volume = volume;
            }
        }

        public void Play(int pickups, int chain)
        {
            if (pickups <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pickups));
            }

            if (chain < pickups)
            {
                throw new ArgumentOutOfRangeException(nameof(chain));
            }

            double now = AudioSettings.dspTime;
            int first = chain - pickups;
            for (int i = 0; i < pickups; i++)
            {
                AudioSource voice = _voices[_nextVoice];
                voice.pitch = GetPitch(first + i);
                _nextVoice = (_nextVoice + 1) % _voices.Length;
                if (_nextOnset <= now)
                {
                    voice.Play();
                    _nextOnset = now;
                }
                else
                {
                    voice.PlayScheduled(_nextOnset);
                }

                _nextOnset += NoteSpacing;
            }
        }

        public void Stop()
        {
            foreach (AudioSource voice in _voices)
            {
                voice.Stop();
            }

            _nextOnset = 0d;
            _nextVoice = 0;
        }

        private float GetPitch(int step)
        {
            const float SemitonesPerOctave = 12f;
            int index = Math.Min(step, _semitones.Length - 1);
            return Mathf.Pow(2f, _semitones[index] / SemitonesPerOctave);
        }
    }
}
