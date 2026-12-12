using UnityEngine;
using WarmFront.Application.Endless;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public class FlightAudio : MonoBehaviour
    {
        private const string MusicKey = "warm-front.audio.music";
        private const string EffectsKey = "warm-front.audio.effects";

        [SerializeField] private AudioSource _wind;
        [SerializeField] private AudioSource _feedback;
        [SerializeField] private AudioClip[] _tracks;
        [SerializeField] private AudioClip _coin;
        [SerializeField] private AudioClip _crash;
        [SerializeField] private AudioClip _courierPass;
        [SerializeField] private bool _isMenu;

        private FlightPlaylist _playlist;
        private CoinChimes _chimes;
        private ControlSounds _controls;
        private AudioClip _flutter;

        public AudioSettingsFrame Settings { get; private set; }
        public PostalAudio Post { get; private set; }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                SaveSettings();
            }
        }

        public void SetUp(AudioSource wind, AudioSource feedback, AudioClip[] tracks,
            AudioClip coin, AudioClip crash, AudioClip courierPass, bool isMenu)
        {
            _wind = wind;
            _feedback = feedback;
            _tracks = tracks;
            _coin = coin;
            _crash = crash;
            _courierPass = courierPass;
            _isMenu = isMenu;
        }

        public void Play()
        {
            _controls = new ControlSounds(_feedback);
            Settings = new AudioSettingsFrame(PlayerPrefs.GetFloat(MusicKey, 0.85f),
                PlayerPrefs.GetFloat(EffectsKey, 0.9f));
            _playlist = FindAnyObjectByType<FlightPlaylist>();
            if (_playlist == null)
            {
                GameObject audio = new("Continuous instrumental soundtrack");
                DontDestroyOnLoad(audio);
                _playlist = audio.AddComponent<FlightPlaylist>();
                _playlist.Begin(_tracks, Settings.Music);
            }

            if (_isMenu == false)
            {
                _flutter = Resources.Load<AudioClip>("WarmFrontControls/Flutter");
                _chimes = new CoinChimes(transform, _coin);
                Post = new PostalAudio(transform, _playlist, _courierPass);
                if (_wind.clip != null)
                {
                    _wind.Play();
                }
            }

            ApplySettings(Settings);
        }

        public void ApplySettings(AudioSettingsFrame settings)
        {
            Settings = settings;
            PlayerPrefs.SetFloat(MusicKey, settings.Music);
            PlayerPrefs.SetFloat(EffectsKey, settings.Effects);
            _playlist.SetVolume(settings.Music);
            _feedback.volume = settings.Effects;
            _chimes?.SetVolume(settings.Effects);
            Post?.SetVolume(settings.Effects);
        }

        public void SaveSettings()
        {
            PlayerPrefs.Save();
        }

        public void SetFlight(GlideState state, bool isFlying, float seconds)
        {
            Post?.SetPaused(isFlying == false);
            float wind = 0f;
            if (isFlying)
            {
                float airflow = Mathf.InverseLerp(25f, 70f, state.Speed);
                float pressure = state.Pressure.Intensity;
                wind = 0.06f + airflow * airflow * 0.42f + pressure * 0.1f;
                _wind.pitch = 0.75f + airflow * 0.77f + pressure * 0.08f;
            }

            float blend = 1f - Mathf.Exp(-seconds * 4f);
            _wind.volume = Mathf.Lerp(_wind.volume, wind * Settings.Effects, blend);
        }

        public void PlayControl(RunCommand command)
        {
            _controls.Play(command);
        }

        public void PlayWingLatch()
        {
            _controls.PlayLatch();
        }

        public void PlayPickups(int coins, int chain)
        {
            _chimes.Play(coins, chain);
        }

        public void StopPickups()
        {
            _chimes.Stop();
        }

        public void PlayFlock(FlockPass pass)
        {
            if (_flutter == null || pass == FlockPass.None)
            {
                return;
            }

            float volume = 0.19f;
            if (pass == FlockPass.Feathers)
            {
                volume = 0.48f;
            }

            _feedback.PlayOneShot(_flutter, volume);
        }

        public void PlayStamp()
        {
            _controls.PlayLatch();
            if (_coin != null)
            {
                _feedback.PlayOneShot(_coin, 0.18f);
            }
        }

        public void PlayImpact()
        {
            StopPickups();
            Post?.Clear();
            if (Settings.Effects > 0f)
            {
                _playlist.DuckForImpact();
            }

            if (_crash != null)
            {
                _feedback.PlayOneShot(_crash, 0.83f);
            }
        }
    }
}
