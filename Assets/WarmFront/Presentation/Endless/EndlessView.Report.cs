using TMPro;
using UnityEngine;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float ReportHeight = 584f;
        private const float ReportTop = (Height - ReportHeight) * 0.5f;
        private const float ReportEntrance = 0.32f;
        private const float ReportCountTime = 0.46f;
        private const float RibbonDelay = 0.27f;

        private CanvasGroup _report;
        private RectTransform _reportSheet;
        private RectTransform _reportGlider;
        private RectTransform _recordBadge;
        private RectTransform _recordRibbon;
        private TMP_Text _reportDistance;
        private TMP_Text _reportCoins;
        private TMP_Text _reportRecord;
        private TMP_Text _reportRoute;
        private float _reportAge;
        private int _distanceGoal;
        private int _coinsGoal;
        private int _countedMeters;
        private int _countedCoins;

        private void BuildReport()
        {
            _report = MakeLayer("Flight report");
            RectTransform report = (RectTransform)_report.transform;
            BuildModalShade(report);
            Rect area = new Rect(TicketLeft, ReportTop, TicketWidth, ReportHeight);
            _reportSheet = Place("Flight report sheet", report, area);
            WingIcon("Alpine landing", _reportSheet, new Rect(0f, 0f, TicketWidth, ReportHeight),
                LoadIcon("ReportSky"), Color.white);
            WingIcon("Report title", _reportSheet, new Rect(25f, 35f, 251f, 116f),
                LoadIcon("ReportTitle"), Color.white);
            _reportGlider = WingIcon("Homebound glider", _reportSheet, new Rect(282f, 43f, 166f, 98f),
                LoadIcon("SkyRacer"), Color.white).rectTransform;

            _reportDistance = ReportStat(133f, 143f, "РАССТОЯНИЕ", "PaperJet");
            _reportCoins = ReportStat(346f, 109f, "МОНЕТЫ", "FlightCoin");
            _reportRoute = Caption("Flight itinerary", _reportSheet, new Rect(38f, 332f, 404f, 29f),
                string.Empty, 18f, _navy);
            _reportRoute.alignment = TextAlignmentOptions.Midline;
            FitCaption(_reportRoute, 14f);
            BuildRecordBadge();
            BuildReportButtons();
        }

        private TMP_Text ReportStat(float center, float width, string label, string icon)
        {
            float left = center - width * 0.5f;
            FleetPicture(label + " icon", _reportSheet, new Rect(left, 210f, 29f, 29f), icon);
            TMP_Text heading = Caption(label + " label", _reportSheet, new Rect(left + 35f, 208f, width - 35f, 32f),
                label, 19f, _muted);
            FitCaption(heading, 16f);
            TMP_Text value = Caption(label, _reportSheet, new Rect(center - 96f, 232f, 192f, 47f),
                "", 41f, _navy, true);
            value.alignment = TextAlignmentOptions.Midline;
            FitCaption(value, 16f);
            return value;
        }

        private void BuildRecordBadge()
        {
            _recordBadge = Rectangle("Record seal", _reportSheet);
            _recordBadge.sizeDelta = new Vector2(350f, 56f);
            _recordBadge.anchoredPosition = new Vector2(0f, -13f);
            _recordRibbon = WingIcon("Record ribbon", _recordBadge, new Rect(0f, 0f, 350f, 56f),
                LoadIcon("RecordRibbon"), Color.white).rectTransform;
            FleetPicture("Record trophy", _recordBadge, new Rect(47f, 8f, 36f, 35f), "Cup");
            _reportRecord = Caption("Best distance", _recordBadge, new Rect(91f, 3f, 215f, 43f), "",
                23f, _navy, true);
            _reportRecord.alignment = TextAlignmentOptions.Midline;
            FitCaption(_reportRecord, 15f);
        }

        private void BuildReportButtons()
        {
            MakeButton("Restart flight", _reportSheet, new Rect(55f, 380f, 370f, 92f),
                new RunAction(RunCommand.Restart), out RectTransform retry);
            FleetPicture("Gold wings", retry, new Rect(-35f, 0f, 440f, 95f), "Takeoff");
            FleetPicture("Restart mark", retry, new Rect(51f, 21f, 44f, 40f), "PaperJet");
            TMP_Text launch = Caption("Retry label", retry, new Rect(96f, 0f, 235f, 82f),
                "Новый вылет", 31f, _navy, true);
            launch.fontStyle = FontStyles.Italic;
            launch.alignment = TextAlignmentOptions.Midline;
            FitCaption(launch, 25f);

            BuildReportAction(32f, "Revenge flight", "Replay key", RunCommand.Replay, "PostReturn", "Реванш");
            BuildReportAction(244f, "Return to main menu", "Enamel home key", RunCommand.Menu, "HomeMark", "В меню");
        }

        private void BuildReportAction(float left, string name, string key, RunCommand command, string icon,
            string text)
        {
            MakeButton(name, _reportSheet, new Rect(left, 476f, 204f, 70f),
                new RunAction(command), out RectTransform action);
            FleetPicture(key, action, new Rect(0f, 0f, 204f, 70f), "DockButton");
            WingIcon("Action mark", action, new Rect(29f, 16f, 33f, 33f), LoadIcon(icon), Color.white);
            TMP_Text label = Caption("Action label", action, new Rect(66f, 0f, 116f, 63f), text, 21f, _cream, true);
            label.alignment = TextAlignmentOptions.Midline;
            FitCaption(label, 17f);
        }

        private void ShowReport(RunFrame frame)
        {
            if (_visibleLayer == _report)
            {
                return;
            }

            ShowLayer(_report);
            _reportAge = 0f;
            _countedCoins = -1;
            _countedMeters = -1;
            _distanceGoal = Mathf.RoundToInt(frame.Distance);
            _coinsGoal = frame.RunCoins;
            SetItinerary(frame.Dispatch);
            _recordRibbon.gameObject.SetActive(frame.IsNewRecord);
            if (frame.IsNewRecord)
            {
                _reportRecord.color = _cream;
                _reportRecord.text = "НОВЫЙ РЕКОРД";
            }
            else
            {
                _reportRecord.color = _navy;
                _reportRecord.SetText("Рекорд  {0} м", Mathf.Round(frame.BestDistance));
            }

            AnimateReport();
        }

        private void SetItinerary(DispatchFrame post)
        {
            if (post.IsDaily)
            {
                int best = Mathf.Max(post.RouteBest, _distanceGoal);
                _reportRoute.text = $"Маршрут дня {post.Day % 100:00}.{post.Day / 100 % 100:00}  ·  Лучший {best} м";
                return;
            }

            if (post.Delivered > 0)
            {
                _reportRoute.SetText("Доставлено писем  {0}    ·    Из них срочных  {1}",
                    (float)post.Delivered, post.Express);
                return;
            }

            if (post.IsCarrying)
            {
                _reportRoute.text = $"Письмо на борту   ·   До почты оставалось {post.Remaining} м";
                return;
            }

            _reportRoute.text = "Задень крылом письмо под парашютом";
        }

        private void AnimateReport()
        {
            float previous = _reportAge;
            _reportAge += Time.unscaledDeltaTime;
            float approach = 1f - EaseOutCubic(Mathf.Clamp01(_reportAge / ReportEntrance));
            float drift = 2.5f * Mathf.Sin(_reportAge * 2.8f);
            _reportGlider.anchoredPosition = new Vector2(282f - 18f * approach, -43f + drift - 10f * approach);

            if (previous > RibbonDelay + ReportEntrance)
            {
                return;
            }

            _reportSheet.anchoredPosition = new Vector2(TicketLeft, -ReportTop - 48f * approach);
            float stamp = Mathf.Clamp01((_reportAge - RibbonDelay) / ReportEntrance);
            float swell = 0.12f * Mathf.Sin(stamp * Mathf.PI);
            _recordBadge.localScale = Vector3.one * (EaseOutCubic(stamp) + swell);
            float progress = EaseOutCubic(Mathf.Clamp01(_reportAge / ReportCountTime));
            int distance = Mathf.RoundToInt(_distanceGoal * progress);
            SetCount(_reportCoins, Mathf.RoundToInt(_coinsGoal * progress), ref _countedCoins);
            if (distance != _countedMeters)
            {
                _countedMeters = distance;
                _reportDistance.SetText("{0} м", distance);
            }
        }
    }
}
