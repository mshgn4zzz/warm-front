using UnityEngine;

namespace WarmFront.Endless.Unity
{
    public class FlightAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource _music;
        [SerializeField] private AudioSource _wind;
        [SerializeField] private AudioSource _feedback;
        [SerializeField] private AudioClip[] _tracks;
        [SerializeField] private AudioClip _coin;
        [SerializeField] private AudioClip _ring;
        [SerializeField] private AudioClip _crash;
        [SerializeField] private bool _isMenu;

        private int _track;
        private float _musicLevel = 0.39f;

        public void SetUp(AudioSource music, AudioSource wind, AudioSource feedback, AudioClip[] tracks,
            AudioClip coin, AudioClip ring, AudioClip crash, bool isMenu)
        {
            _music = music;
            _wind = wind;
            _feedback = feedback;
            _tracks = tracks;
            _coin = coin;
            _ring = ring;
            _crash = crash;
            _isMenu = isMenu;
        }

        public void Play()
        {
            if (_isMenu == false)
            {
                _track = Random.Range(1, _tracks.Length);
            }

            PlayTrack(_track);
            if (_wind.clip != null && _isMenu == false)
            {
                _wind.Play();
            }
        }

        public void NextTrack()
        {
            int track = (_track + 1) % _tracks.Length;
            if (_isMenu == false && track == 0)
            {
                track = 1;
            }

            PlayTrack(track);
        }

        public void SetFlight(float speed, float stall, bool isFlying, float seconds)
        {
            float wind = 0f;
            float music = 0.20f;
            if (isFlying)
            {
                wind = 0.07f + Mathf.InverseLerp(14f, 76f, speed) * 0.32f;
                _wind.pitch = 0.82f + speed * 0.006f - stall * 0.16f;
                music = _musicLevel;
            }

            float blend = 1f - Mathf.Exp(-seconds * 4f);
            _wind.volume = Mathf.Lerp(_wind.volume, wind, blend);
            _music.volume = Mathf.Lerp(_music.volume, music, blend);

            if (_music.isPlaying == false)
            {
                NextTrack();
            }
        }

        public void PlayPickups(int coins, int rings)
        {
            if (rings > 0 && _ring != null)
            {
                _feedback.PlayOneShot(_ring, 0.72f);
            }
            else if (coins > 0 && _coin != null)
            {
                _feedback.PlayOneShot(_coin, 0.45f);
            }
        }

        public void PlayImpact()
        {
            if (_crash != null)
            {
                _feedback.PlayOneShot(_crash, 0.83f);
            }
        }

        private void PlayTrack(int track)
        {
            _track = track;
            _music.clip = _tracks[track];
            _music.loop = _isMenu;
            _music.volume = _musicLevel;
            _music.Play();
        }
    }
}
