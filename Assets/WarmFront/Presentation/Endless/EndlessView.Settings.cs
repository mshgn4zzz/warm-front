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

        private void BuildSettings()
        {
            _settings = MakeLayer("Audio settings");
            RectTransform settings = (RectTransform)_settings.transform;
            Paint(settings, new Color32(9, 22, 24, 152));
            RectTransform sheet = Place("Settings panel", settings, new Rect(30f, 267f, 480f, 407f));
            Paint(sheet, new Color32(32, 59, 64, 255));
            Plate("Settings accent", sheet, new Rect(0f, 0f, 480f, 3f), _amber);
            Caption("Settings title", sheet, new Rect(23f, 24f, 432f, 62f),
                "Настройки", 36f, _flightPaper, true);
            Plate("Settings rule", sheet, new Rect(23f, 105f, 434f, 1f), _line);

            _musicVolume = BuildVolumeSlider(sheet, "Music volume", "Музыка", 123f, out _musicPercent);
            _musicVolume.Changed += OnMusicVolumeChanged;
            _effectsVolume = BuildVolumeSlider(sheet, "Effects volume", "Звуки", 227f, out _effectsPercent);
            _effectsVolume.Changed += OnEffectsVolumeChanged;
            LaunchButton("Close settings", sheet, new Rect(23f, 329f, 434f, 56f),
                "Готово", RunCommand.CloseSettings);
        }

        private FlightVolumeSlider BuildVolumeSlider(RectTransform parent, string name, string title,
            float top, out TMP_Text percentage)
        {
            Caption(name + " label", parent, new Rect(23f, top, 285f, 33f), title, 23f, _flightPaper);
            percentage = Caption(name + " value", parent, new Rect(345f, top, 112f, 33f), "0%",
                18f, _sky, true);
            percentage.alignment = TextAlignmentOptions.MidlineRight;

            Image hitArea = Plate(name, parent, new Rect(23f, top + 36f, 434f, 42f), Color.clear);
            hitArea.raycastTarget = true;
            hitArea.canvasRenderer.cullTransparentMesh = false;
            RectTransform rail = Plate("Volume rail", hitArea.rectTransform, new Rect(9f, 16f, 416f, 10f),
                new Color32(76, 105, 107, 255)).rectTransform;
            RectTransform fill = Rectangle("Volume fill", rail);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.up;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Paint(fill, _sky);

            RectTransform thumb = Rectangle("Volume thumb", rail);
            thumb.sizeDelta = new Vector2(17f, 25f);
            Paint(thumb, _amber);
            FlightVolumeSlider slider = hitArea.gameObject.AddComponent<FlightVolumeSlider>();
            slider.targetGraphic = thumb.GetComponent<Image>();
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

        private static void SetVolumeCaption(TMP_Text label, float value)
        {
            label.SetText("{0}%", Mathf.Round(value * 100f));
        }

        private void ReleaseAudioSettings()
        {
            if (_musicVolume != null)
            {
                _musicVolume.Changed -= OnMusicVolumeChanged;
                _effectsVolume.Changed -= OnEffectsVolumeChanged;
            }
        }
    }
}
