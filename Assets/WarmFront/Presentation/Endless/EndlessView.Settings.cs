using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private CanvasGroup _settings;
        private FlightVolumeSlider _musicVolume;
        private FlightVolumeSlider _effectsVolume;
        private TMP_Text _musicPercent;
        private TMP_Text _effectsPercent;
        private AudioSettingsFrame _audio;

        public void RenderAudioSettings(AudioSettingsFrame frame)
        {
            Build();
            _audio = frame;
            _musicVolume.SetValue(frame.Music);
            _effectsVolume.SetValue(frame.Effects);
            SetVolumeCaption(_musicPercent, frame.Music);
            SetVolumeCaption(_effectsPercent, frame.Effects);
        }

        private static void SetVolumeCaption(TMP_Text label, float value)
        {
            label.SetText("{0}%", Mathf.Round(value * 100f));
        }

        private void BuildMenuSettings()
        {
            _settings = MakeLayer("Audio settings");
            RectTransform settings = (RectTransform)_settings.transform;
            BuildModalShade(settings);
            RectTransform sheet = Place("Settings panel", settings, new Rect(30f, 250f, 480f, 460f));
            FleetPicture("Cockpit audio panel", sheet, new Rect(0f, 0f, 480f, 460f), "Logbook");
            FleetPicture("Settings mark", sheet, new Rect(35f, 24f, 42f, 42f), "AdjustMark");
            Caption("Settings title", sheet, new Rect(89f, 10f, 317f, 70f), "Настройки", 31f, _cream, true);

            BuildVolumeControls(sheet, 110f, 220f, "Звуки");
            MakeButton("Close settings", sheet, new Rect(82f, 329f, 316f, 86f),
                new RunAction(RunCommand.CloseSettings), out RectTransform confirm);
            FleetPicture("Gold wings", confirm, new Rect(-38f, 0f, 392f, 85f), "Takeoff");
            TMP_Text done = Caption("Confirm sound", confirm, new Rect(0f, 0f, 316f, 73f),
                "Готово", 26f, _navy, true);
            done.alignment = TextAlignmentOptions.Center;
        }

        private void BuildVolumeControls(RectTransform parent, float musicTop, float effectsTop, string effectsTitle)
        {
            _musicVolume = BuildVolumeSlider(parent, "Music volume", "Музыка", musicTop, out _musicPercent);
            _effectsVolume = BuildVolumeSlider(parent, "Effects volume", effectsTitle, effectsTop, out _effectsPercent);
            _musicVolume.Changed += OnMusicVolumeChanged;
            _effectsVolume.Changed += OnEffectsVolumeChanged;
        }

        private FlightVolumeSlider BuildVolumeSlider(RectTransform parent, string name, string title,
            float top, out TMP_Text percentage)
        {
            float labelLeft = 40f;
            if (_isMenu == false)
            {
                labelLeft = 83f;
                WingIcon(name + " scale", parent, new Rect(40f, top + 53f, 400f, 42f),
                    LoadIcon("SoundScale"), Color.white);
            }

            Caption(name + " label", parent, new Rect(labelLeft, top, 220f, 42f), title, 23f, _navy, true);
            percentage = Caption(name + " value", parent, new Rect(311f, top, 129f, 42f), "0%",
                22f, _navy, true);
            percentage.alignment = TextAlignmentOptions.MidlineRight;

            Image hitArea = Plate(name, parent, new Rect(25f, top + 36f, 430f, 62f), Color.clear);
            hitArea.raycastTarget = true;
            hitArea.canvasRenderer.cullTransparentMesh = false;
            RectTransform rail = Plate("Volume rail", hitArea.rectTransform, new Rect(25f, 24f, 380f, 11f),
                new Color32(200, 201, 178, 255)).rectTransform;
            RectTransform fill = Rectangle("Volume fill", rail);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.up;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Paint(fill, new Color32(31, 125, 144, 255));

            RectTransform thumb = Rectangle("Volume thumb", rail);
            thumb.sizeDelta = new Vector2(42f, 42f);
            Image dial = Paint(thumb, Color.white);
            dial.sprite = LoadFleetSprite("VolumeDial");
            FlightVolumeSlider slider = hitArea.gameObject.AddComponent<FlightVolumeSlider>();
            slider.targetGraphic = dial;
            slider.SetUp(rail, fill, thumb);
            return slider;
        }

        private void OnMusicVolumeChanged(float value)
        {
            _audio = new AudioSettingsFrame(value, _audio.Effects);
            SetVolumeCaption(_musicPercent, value);
            AudioSettingsChanged?.Invoke(_audio);
        }

        private void OnEffectsVolumeChanged(float value)
        {
            _audio = new AudioSettingsFrame(_audio.Music, value);
            SetVolumeCaption(_effectsPercent, value);
            AudioSettingsChanged?.Invoke(_audio);
        }

        private void OnEffectsAdjustmentFinished()
        {
            if (_audio.Effects > 0f)
            {
                NotifyRequested(new RunAction(RunCommand.PreviewEffects));
            }
        }

        private void ReleaseAudioSettings()
        {
            if (_musicVolume != null)
            {
                _musicVolume.Changed -= OnMusicVolumeChanged;
                _effectsVolume.Changed -= OnEffectsVolumeChanged;
                _effectsVolume.AdjustmentFinished -= OnEffectsAdjustmentFinished;
            }
        }
    }
}
