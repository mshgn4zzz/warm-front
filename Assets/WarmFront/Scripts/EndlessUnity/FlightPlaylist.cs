using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightPlaylist : MonoBehaviour
    {
        private const float CrossfadeSeconds = 2.4f;
        private const float Level = 0.39f;

        private AudioSource _front;
        private AudioSource _back;
        private AudioClip[] _tracks;
        private int _index;
        private bool _isCrossfading;
        private float _gain;

        private void Update()
        {
            if (_front == null)
            {
                return;
            }

            float remaining = _front.clip.length - _front.time;
            if (_isCrossfading == false && (remaining <= CrossfadeSeconds || _front.isPlaying == false))
            {
                _index = (_index + 1) % _tracks.Length;
                _back.clip = _tracks[_index];
                _back.volume = 0f;
                _back.Play();
                _isCrossfading = true;
            }

            float mix = 0f;
            if (_isCrossfading)
            {
                mix = Mathf.Clamp01(_back.time / CrossfadeSeconds);
                if (mix >= 1f || _front.isPlaying == false)
                {
                    _front.Stop();
                    AudioSource finished = _front;
                    _front = _back;
                    _back = finished;
                    mix = 0f;
                    _isCrossfading = false;
                }
            }

            _front.volume = Mathf.Cos(mix * Mathf.PI * 0.5f) * _gain * Level;
            _back.volume = Mathf.Sin(mix * Mathf.PI * 0.5f) * _gain * Level;
        }

        public void Begin(AudioClip[] tracks, float gain)
        {
            _tracks = tracks;
            _gain = gain;
            _front = gameObject.AddComponent<AudioSource>();
            _back = gameObject.AddComponent<AudioSource>();
            _front.playOnAwake = false;
            _back.playOnAwake = false;
            _front.volume = gain * Level;
            _front.clip = tracks[0];
            _front.Play();
        }

        public void SetVolume(float gain)
        {
            _gain = gain;
        }
    }
}
