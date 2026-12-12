using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private CanvasGroup _report;
        private TMP_Text _reportDistance;
        private TMP_Text _reportCoins;
        private TMP_Text _reportRecord;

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
            TMP_Text title = Caption("Report title", sheet, new Rect(23f, 25f, 335f, 58f),
                "Вылет окончен", 36f, _flightPaper, true);
            FitCaption(title, 24f);
            TMP_Text outcome = Caption("Report status", sheet, new Rect(23f, 89f, 435f, 32f),
                "Монеты за полёт зачислены в ангар", 19f, _sky);
            FitCaption(outcome, 15f);
            Plate("Report score rule", sheet, new Rect(23f, 143f, 434f, 1f), _line);
            _reportDistance = ReportStat(sheet, 23f, 164f, "РАССТОЯНИЕ", "0 м");
            _reportCoins = ReportStat(sheet, 276f, 164f, "МОНЕТЫ", "0");
            _reportRecord = Caption("Best distance", sheet, new Rect(23f, 253f, 434f, 30f), "", 18f, _sky);

            Rect actionArea = new Rect(23f, 314f, 434f, 68f);
            LaunchButton("Restart flight", sheet, actionArea, "Новый вылет", RunCommand.Restart);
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

        private void ShowReport(RunFrame frame)
        {
            if (_visibleLayer == _report)
            {
                return;
            }

            ShowLayer(_report);
            _reportDistance.SetText("{0} м", Mathf.Round(frame.Distance));
            _reportCoins.SetText("{0}", frame.RunCoins);
            _reportRecord.SetText("Личный рекорд · {0} м", Mathf.Round(frame.BestDistance));
        }
    }
}
