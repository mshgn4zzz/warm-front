using System;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Endless.Unity
{
    public class ControlSounds
    {
        private const float ButtonLevel = 0.21f;
        private const float SelectorLevel = 0.15f;

        private readonly AudioSource _source;
        private readonly AudioClip _detent = LoadSwitch("Detent");
        private readonly AudioClip _engage = LoadSwitch("Engage");
        private readonly AudioClip _release = LoadSwitch("Release");
        private readonly AudioClip _latch = LoadSwitch("Latch");

        public ControlSounds(AudioSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _source = source;
        }

        public void Play(RunCommand command)
        {
            if (_source.volume <= 0f)
            {
                return;
            }

            switch (command)
            {
                case RunCommand.PreviewEffects:
                    return;

                case RunCommand.SelectGroup:
                case RunCommand.PreviewPart:
                    _source.PlayOneShot(_detent, SelectorLevel);
                    break;

                case RunCommand.Back:
                case RunCommand.CloseSettings:
                case RunCommand.Menu:
                case RunCommand.Pause:
                    _source.PlayOneShot(_release, ButtonLevel);
                    break;

                case RunCommand.ToggleHangarDrawer:
                    PlayLatch();
                    break;

                default:
                    _source.PlayOneShot(_engage, ButtonLevel);
                    break;
            }
        }

        public void PlayLatch()
        {
            if (_source.volume > 0f)
            {
                _source.PlayOneShot(_latch, ButtonLevel);
            }
        }

        private static AudioClip LoadSwitch(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("WarmFrontControls/" + name);
            if (clip == null)
            {
                throw new InvalidOperationException("Missing control recording: " + name);
            }

            return clip;
        }
    }
}
