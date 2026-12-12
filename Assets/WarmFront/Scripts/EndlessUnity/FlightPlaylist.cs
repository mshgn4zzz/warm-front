using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightPlaylist : MonoBehaviour
    {
        private const float CrossfadeSeconds = 2.4f;
        private const float Level = 0.39f;
        private const float RecoveryTime = 1.03f;

        private AudioSource _front;
        private AudioSource _back;
        private AudioClip[] _tracks;
        private int _index;
        private bool _isCrossfading;
        private float _gain;
        private float _impactTime;
        private float _postTime;
        private float _postGain = 1f;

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

            _impactTime = Mathf.Max(0f, _impactTime - Time.unscaledDeltaTime);
            float duck = Mathf.SmoothStep(1f, 0.44f, _impactTime / RecoveryTime);
            _postTime = Mathf.Max(0f, _postTime - Time.unscaledDeltaTime);
            float target = Mathf.SmoothStep(1f, 0.63f, _postTime / 0.61f);
            _postGain = Mathf.MoveTowards(_postGain, target, Time.unscaledDeltaTime * 6f);
            float volume = _gain * Level * Mathf.Min(duck, _postGain);
            _front.volume = Mathf.Cos(mix * Mathf.PI * 0.5f) * volume;
            _back.volume = Mathf.Sin(mix * Mathf.PI * 0.5f) * volume;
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

        public void DuckForImpact()
        {
            _impactTime = RecoveryTime + 0.14f;
        }

        public void DuckForPost(float duration)
        {
            _postTime = Mathf.Max(_postTime, duration);
        }

        public void SetVolume(float gain)
        {
            _gain = gain;
        }
    }
}
