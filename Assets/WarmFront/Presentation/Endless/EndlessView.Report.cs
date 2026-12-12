using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private void BuildReport()
        {
            _report = MakeLayer("Flight report");
            RectTransform report = (RectTransform)_report.transform;
            Paint(report, new Color32(9, 22, 24, 152));
            RectTransform sheet = Place("Flight report sheet", report, new Rect(30f, 256f, 480f, 545f));
            Paint(sheet, new Color32(32, 59, 64, 255));
            Plate("Report accent", sheet, new Rect(0f, 0f, 480f, 3f), _amber);
            WingIcon("Report wings", sheet, new Rect(364f, 32f, 86f, 44f), _openWingSprite, _amber);
            Plate("Report perforation", sheet, new Rect(23f, 299f, 434f, 1f), _muted);
            _reportTitle = Caption("Report title", sheet, new Rect(23f, 25f, 335f, 58f),
                "Пауза", 36f, _flightPaper, true);
            FitCaption(_reportTitle, 24f);
            _reportOutcome = Caption("Report status", sheet, new Rect(23f, 89f, 435f, 32f), "", 19f, _sky);
            FitCaption(_reportOutcome, 15f);
            Plate("Report score rule", sheet, new Rect(23f, 143f, 434f, 1f), _line);
            _reportDistance = ReportStat(sheet, 23f, 164f, "РАССТОЯНИЕ", "0 м");
            _reportCoins = ReportStat(sheet, 276f, 164f, "МОНЕТЫ", "0");
            _reportRecord = Caption("Best distance", sheet, new Rect(23f, 253f, 434f, 30f), "", 18f, _sky);

            Rect actionArea = new Rect(23f, 314f, 434f, 68f);
            _resume = LaunchButton("Resume flight", sheet, actionArea, "Продолжить", RunCommand.Resume).gameObject;
            _restart = LaunchButton("Restart flight", sheet, actionArea, "Новый вылет", RunCommand.Restart)
                .gameObject;
            _pauseSettings = MakeButton("Pause settings", sheet, new Rect(23f, 389f, 434f, 54f),
                new RunAction(RunCommand.OpenSettings), out RectTransform settings).gameObject;
            Plate("Settings strip", settings, new Rect(0f, 1f, 434f, 52f), _navy);
            TMP_Text settingsLabel = Caption("Pause settings label", settings, new Rect(0f, 0f, 434f, 54f),
                "Настройки", 21f, _sky);
            settingsLabel.alignment = TextAlignmentOptions.Center;
            MakeButton("Return to main menu", sheet, new Rect(23f, 448f, 434f, 62f), new RunAction(RunCommand.Menu),
                out RectTransform back);
            TMP_Text exit = Caption("Return label", back, new Rect(0f, 0f, 434f, 62f),
                "Главное меню", 21f, _flightPaper);
            exit.alignment = TextAlignmentOptions.Center;
        }

        private TMP_Text ReportStat(RectTransform sheet, float left, float top, string label, string value)
        {
            Caption(label + " label", sheet, new Rect(left, top, 174f, 24f), label, 13f, _sky);
            return Caption(label, sheet, new Rect(left, top + 32f, 248f, 45f), value, 30f, _flightPaper, true);
        }

        private void UpdateReport(RunFrame frame)
        {
            if (_reportedPhase == frame.Phase)
            {
                return;
            }

            _reportedPhase = frame.Phase;
            _reportDistance.SetText("{0} м", Mathf.Round(frame.Distance));
            _reportCoins.SetText("{0}", frame.RunCoins);
            _reportRecord.SetText("Личный рекорд · {0} м", Mathf.Round(frame.BestDistance));

            bool isPaused = frame.Phase == RunPhase.Paused;
            _resume.SetActive(isPaused);
            _pauseSettings.SetActive(isPaused);
            _restart.SetActive(isPaused == false);
            if (isPaused)
            {
                SetText(_reportTitle, "Пауза");
                _reportOutcome.SetText("Собери {0} монет подряд для разгона на {1} с",
                    RunFrame.CoinsPerBoost, RunFrame.BoostDuration);
                return;
            }

            SetText(_reportTitle, "Вылет окончен");
            SetText(_reportOutcome, "Монеты за полёт зачислены в ангар");
        }
    }
}
