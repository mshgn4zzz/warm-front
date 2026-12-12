using System;
using UnityEngine;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public class PostalAudio
    {
        private readonly AudioSource _mail;
        private readonly AudioSource _sky;
        private readonly FlightPlaylist _music;
        private readonly AudioClip _take = Load("ParcelTake");
        private readonly AudioClip _signed = Load("ParcelSigned");
        private readonly AudioClip _post = Load("ParcelPost");
        private readonly AudioClip _slip = Load("ParcelSlip");
        private readonly AudioClip _gulls = Load("GullCall");
        private readonly AudioClip _shore = Load("ShoreCall");
        private readonly AudioClip _float = Load("FloatPass");
        private readonly AudioClip _blimp = Load("AirshipPass");
        private readonly AudioClip _engine = Load("RotorPass");
        private readonly AudioClip _racer = Load("RacePass");
        private readonly AudioClip _torch = Load("Burner");
        private readonly AudioClip _biplane;

        private bool _isPaused;
        private bool _isShore;
        private float _nextCall;

        public PostalAudio(Transform parent, FlightPlaylist music, AudioClip propeller)
        {
            _music = music;
            _biplane = propeller;
            _mail = CreateVoice(parent, "Parcel feedback", 31);
            _sky = CreateVoice(parent, "Passing flights", 80);
        }

        public void SetVolume(float volume)
        {
            _mail.volume = volume;
            _sky.volume = volume;
        }

        public void SetPaused(bool isPaused)
        {
            if (_isPaused == isPaused)
            {
                return;
            }

            _isPaused = isPaused;
            if (_isPaused)
            {
                _mail.Pause();
                _sky.Pause();
            }
            else
            {
                _mail.UnPause();
                _sky.UnPause();
            }
        }

        public void Clear()
        {
            _mail.Stop();
            _sky.Stop();
            _nextCall = 0f;
        }

        public void Take()
        {
            DeliveryHaptics.Play(false);
            Play(_take, 0.32f);
        }

        public void Deliver(bool isExpress)
        {
            DeliveryHaptics.Play(true);
            if (isExpress)
            {
                Play(_signed, 0.44f);
                return;
            }

            Play(_post, 0.41f);
        }

        public void Drop()
        {
            Play(_slip, 0.36f);
        }

        public void Warn(float time)
        {
            if (_sky.volume <= 0f || time < _nextCall)
            {
                return;
            }

            _nextCall = time + 3.17f;
            _isShore = _isShore == false;
            if (_isShore)
            {
                _sky.PlayOneShot(_shore, 0.18f);
            }
            else
            {
                _sky.PlayOneShot(_gulls, 0.205f);
            }
        }

        public void Approach(CourierKind kind, float time)
        {
            _nextCall = time + 1.61f;
            if (_sky.volume <= 0f)
            {
                return;
            }

            switch (kind)
            {
                case CourierKind.Floatplane:
                    _sky.PlayOneShot(_float, 0.39f);
                    break;

                case CourierKind.Airship:
                    _sky.PlayOneShot(_blimp, 0.36f);
                    break;

                case CourierKind.Helicopter:
                    _sky.PlayOneShot(_engine, 0.28f);
                    break;

                case CourierKind.Racer:
                    _sky.PlayOneShot(_racer, 0.21f);
                    break;

                case CourierKind.Balloon:
                    _sky.PlayOneShot(_torch, 0.21f);
                    break;

                default:
                    if (_biplane != null)
                    {
                        _sky.PlayOneShot(_biplane, 0.24f);
                    }

                    break;
            }
        }

        private static AudioSource CreateVoice(Transform parent, string label, int priority)
        {
            GameObject emitter = new GameObject(label);
            emitter.transform.SetParent(parent, false);
            AudioSource source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = priority;
            return source;
        }

        private static AudioClip Load(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("WarmFrontControls/" + name);
            if (clip == null)
            {
                throw new InvalidOperationException("Missing flight recording " + name);
            }

            return clip;
        }

        private void Play(AudioClip clip, float gain)
        {
            if (_mail.volume <= 0f)
            {
                return;
            }

            _music.DuckForPost(clip.length);
            _mail.PlayOneShot(clip, gain);
        }
    }
}
