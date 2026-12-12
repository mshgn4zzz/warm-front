using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float TicketWidth = 480f;
        private const float TicketHeight = 568f;
        private const float TicketLeft = (Width - TicketWidth) * 0.5f;
        private const float TicketTop = (Height - TicketHeight) * 0.5f;
        private const float PageDuration = 0.16f;
        private const float GliderLeft = 266f;
        private const float GliderTop = 34f;

        private CanvasGroup _pause;
        private CanvasGroup _summary;
        private CanvasGroup _sound;
        private CanvasGroup _pausePage;
        private RectTransform _ticket;
        private RectTransform _paperGlider;
        private TMP_Text _pauseDistance;
        private TMP_Text _pauseRecord;
        private TMP_Text _pauseCoins;
        private float _pauseAge;

        private void BuildPause()
        {
            _pause = MakeLayer("Paused flight");
            RectTransform root = (RectTransform)_pause.transform;
            BuildModalShade(root);
            Rect window = new Rect(TicketLeft, TicketTop, TicketWidth, TicketHeight);
            _ticket = Place("Flight ticket", root, window);
            Rect page = new Rect(0f, 0f, TicketWidth, TicketHeight);
            WingIcon("Alpine panorama", _ticket, page, LoadIcon("FlightTicket"), Color.white);
            _paperGlider = WingIcon("Scarlet paper glider", _ticket, new Rect(GliderLeft, GliderTop, 177f, 101f),
                LoadIcon("ScarletGlider"), Color.white).rectTransform;
            _summary = BuildTicketPage("Flight summary", "PauseTitle", page);
            _sound = BuildTicketPage("Audio settings", "SoundTitle", page);
            BuildSummary((RectTransform)_summary.transform);
            BuildPauseSettings((RectTransform)_sound.transform);
        }

        private CanvasGroup BuildTicketPage(string name, string title, Rect page)
        {
            RectTransform content = Place(name, _ticket, page);
            WingIcon("Ticket title", content, new Rect(23f, 33f, 246f, 90f), LoadIcon(title), Color.white);
            content.gameObject.SetActive(false);
            return content.gameObject.AddComponent<CanvasGroup>();
        }

        private void BuildSummary(RectTransform sheet)
        {
            Color rule = new Color32(210, 197, 165, 255);
            Plate("Distance rule", sheet, new Rect(182f, 221f, 1.5f, 65f), rule);
            Plate("Record rule", sheet, new Rect(326f, 221f, 1.5f, 65f), rule);
            _pauseDistance = BuildPauseStat(sheet, 102f, 152f, "РАССТОЯНИЕ", "PaperJet", 117f);
            _pauseRecord = BuildPauseStat(sheet, 254f, 135f, "РЕКОРД", "Cup", 88f);
            _pauseCoins = BuildPauseStat(sheet, 393f, 120f, "МОНЕТЫ", "FlightCoin", 94f);

            MakeButton("Paused journal", sheet, new Rect(88f, 313f, 304f, 52f),
                new RunAction(RunCommand.OpenJournal), out RectTransform journal);
            WingIcon("Pilot log", journal, new Rect(32f, 3f, 44f, 44f), LoadIcon("PostBook"), Color.white);
            TMP_Text read = Caption("Read pilot log", journal, new Rect(85f, 0f, 204f, 49f),
                "Лётная книжка  ›", 20f, _navy, true);
            FitCaption(read, 17f);

            MakeButton("Resume flight", sheet, new Rect(55f, 364f, 370f, 92f), new RunAction(RunCommand.Resume),
                out RectTransform resume);
            FleetPicture("Gold wings", resume, new Rect(-35f, 0f, 440f, 95f), "Takeoff");
            WingIcon("Resume mark", resume, new Rect(56f, 25f, 32f, 32f), LoadIcon("PlayMark"), Color.white);
            TMP_Text label = Caption("Continue label", resume, new Rect(98f, 0f, 226f, 81f),
                "Продолжить", 31f, _navy, true);
            label.fontStyle = FontStyles.Italic;
            label.alignment = TextAlignmentOptions.Center;
            BuildTicketButton(sheet, 32f, "Pause settings", RunCommand.OpenSettings,
                LoadFleetSprite("AdjustMark"), "Настройки", 17f);
            BuildTicketButton(sheet, 244f, "Return to main menu", RunCommand.Menu,
                LoadIcon("HomeMark"), "В меню", 34f);
        }

        private TMP_Text BuildPauseStat(RectTransform sheet, float center, float width, string title,
            string icon, float headingWidth)
        {
            float left = center - headingWidth * 0.5f;
            FleetPicture(title + " mark", sheet, new Rect(left, 217f, 24f, 24f), icon);
            Caption(title + " heading", sheet, new Rect(left + 30f, 214f, headingWidth - 30f, 30f),
                title, 16f, _muted);
            TMP_Text value = Caption(title, sheet, new Rect(center - width * 0.5f, 242f, width, 49f),
                "", 30f, _navy, true);
            value.alignment = TextAlignmentOptions.Center;
            FitCaption(value, 14f);
            return value;
        }

        private void BuildTicketButton(RectTransform sheet, float left, string name, RunCommand command,
            Sprite icon, string label, float inset)
        {
            MakeButton(name, sheet, new Rect(left, 462f, 204f, 70f), new RunAction(command), out RectTransform face);
            FleetPicture("Enamel key", face, new Rect(0f, 0f, 204f, 70f), "DockButton");
            WingIcon("Mark", face, new Rect(inset, 17f, 31f, 31f), icon, Color.white);
            TMP_Text caption = Caption("Label", face, new Rect(inset + 38f, 0f, 166f - inset * 2f, 64f),
                label, 21f, _cream, true);
            caption.alignment = TextAlignmentOptions.Center;
            FitCaption(caption, 17f);
        }

        private void BuildPauseSettings(RectTransform sheet)
        {
            WingIcon("Music note", sheet, new Rect(42f, 214f, 31f, 31f), LoadIcon("MusicMark"), Color.white);
            WingIcon("Speaker", sheet, new Rect(42f, 329f, 31f, 31f), LoadIcon("EffectsMark"), Color.white);
            BuildVolumeControls(sheet, 209f, 324f, "Звуки игры");
            _effectsVolume.AdjustmentFinished += OnEffectsAdjustmentFinished;
            MakeButton("Close settings", sheet, new Rect(55f, 439f, 370f, 92f),
                new RunAction(RunCommand.CloseSettings), out RectTransform confirm);
            FleetPicture("Gold wings", confirm, new Rect(-35f, 0f, 440f, 95f), "Takeoff");
            TMP_Text done = Caption("Confirm sound", confirm, new Rect(0f, 0f, 370f, 81f),
                "Готово", 30f, _navy, true);
            done.alignment = TextAlignmentOptions.Center;
            done.fontStyle = FontStyles.Italic;
        }

        private void ShowPause(RunFrame frame)
        {
            if (_visibleLayer != _pause)
            {
                ShowLayer(_pause);
                _pauseAge = 0f;
                _pauseDistance.SetText("{0} м", Mathf.Round(frame.Distance));
                _pauseRecord.SetText("{0} м", Mathf.Round(frame.BestDistance));
                _pauseCoins.SetText("{0}", frame.RunCoins);
            }

            CanvasGroup page = _summary;
            if (frame.Phase == RunPhase.Settings)
            {
                page = _sound;
            }

            if (_pausePage == page)
            {
                return;
            }

            if (_pausePage != null)
            {
                _pausePage.gameObject.SetActive(false);
            }

            _pausePage = page;
            _pausePage.alpha = 0f;
            _pausePage.blocksRaycasts = false;
            _pausePage.gameObject.SetActive(true);
        }

        private void AnimatePause()
        {
            const float FlyIn = 0.4f;
            _pauseAge += Time.unscaledDeltaTime;
            float approach = 1f - EaseOutCubic(Mathf.Clamp01(_pauseAge / FlyIn));
            float drift = Mathf.Sin(_pauseAge * 2.2f);
            float altitude = -GliderTop - 26f * approach + 3f * drift;
            _paperGlider.anchoredPosition = new Vector2(GliderLeft - 16f * approach, altitude);
            _ticket.anchoredPosition = new Vector2(TicketLeft, -TicketTop - 35f * (1f - EaseOutCubic(_pause.alpha)));

            if (_pausePage.alpha < 1f)
            {
                _pausePage.alpha = Mathf.Min(1f, _pausePage.alpha + Time.unscaledDeltaTime / PageDuration);
                _pausePage.blocksRaycasts = _pausePage.alpha >= 0.85f;
                float offset = 18f * (1f - EaseOutCubic(_pausePage.alpha));
                if (_pausePage == _summary)
                {
                    offset = -offset;
                }

                RectTransform page = (RectTransform)_pausePage.transform;
                page.anchoredPosition = new Vector2(offset, 0f);
            }
        }
    }
}
