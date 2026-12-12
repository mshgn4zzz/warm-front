using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private const float LogTop = 55f;
        private const int StampColumns = 4;
        private const int TaskCount = 3;

        private readonly Image[] _stamps = new Image[JournalFrame.StationCount];
        private readonly Image[] _seals = new Image[JournalFrame.StationCount];
        private readonly Image[] _checks = new Image[TaskCount];
        private readonly TMP_Text[] _counts = new TMP_Text[TaskCount];

        private CanvasGroup _journal;
        private RectTransform _leaf;
        private TMP_Text _mailCount;
        private TMP_Text _taskHeading;
        private TMP_Text _taskPrize;
        private TMP_Text _atlasGoal;
        private TMP_Text _traceLabel;
        private TMP_Text _insigniaLabel;
        private TMP_Text _journalTip;
        private RunTapButton _traceButton;
        private RunTapButton _insigniaButton;
        private float _leafAge;

        private void BuildJournal()
        {
            _journal = MakeLayer("Pilot journal");
            RectTransform root = (RectTransform)_journal.transform;
            BuildModalShade(root);
            _leaf = Place("Pilot logbook", root, new Rect(22f, LogTop, 496f, 850f));
            WingIcon("Flight log sheet", _leaf, new Rect(0f, 0f, 496f, 850f), LoadIcon("PostLedger"), Color.white);
            WingIcon("Book insignia", _leaf, new Rect(51f, 20f, 53f, 54f), LoadIcon("PostBook"), Color.white);
            TMP_Text title = Caption("Pilot log title", _leaf, new Rect(116f, 17f, 286f, 58f),
                "Лётная книжка", 30f, _cream, true);
            title.fontStyle = FontStyles.Italic;
            FitCaption(title, 24f);
            MakeButton("Close journal", _leaf, new Rect(405f, 15f, 66f, 66f),
                new RunAction(RunCommand.CloseJournal), out RectTransform close);
            WingIcon("Close mark", close, new Rect(5f, 5f, 56f, 56f), LoadIcon("PostBack"), Color.white);
            _records = Place("Pilot records", _leaf, new Rect(0f, 0f, 496f, 742f));
            BuildStationPage();
            BuildTaskPage();
            BuildRewards();
            BuildPostalGuide();
            BuildPageButton();
            BuildLogReturn();
            _deviceSafeArea = default;
            FitViewport(new Vector2Int(Screen.width, Screen.height), Screen.safeArea);
        }

        private void BuildStationPage()
        {
            Caption("Airmail", _records, new Rect(57f, 108f, 184f, 34f), "Авиапочта", 23f, _navy, true);
            _mailCount = Caption("Deliveries", _records, new Rect(231f, 109f, 220f, 34f), "", 18f, _muted);
            _mailCount.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(_mailCount, 14f);
            for (int index = 0; index < JournalFrame.StationCount; index++)
            {
                float left = 51f + index % StampColumns * 102f;
                float top = 143f + index / StampColumns * 94f;
                string station = JournalFrame.ReadStation(index);
                _stamps[index] = WingIcon(station, _records, new Rect(left + 7f, top, 88f, 68f),
                    LoadIcon("Stamp" + index), Color.white);
                _seals[index] = WingIcon("Express seal", _records, new Rect(left + 67f, top + 36f, 30f, 30f),
                    LoadIcon("PostSeal"), Color.white);
                TMP_Text caption = Caption("Station name", _records, new Rect(left + 1f, top + 65f, 100f, 23f),
                    station, 16f, _navy);
                caption.alignment = TextAlignmentOptions.Midline;
                FitCaption(caption, 12.5f);
            }

            WingIcon("Express mail", _records, new Rect(58f, 341f, 52f, 46f), LoadIcon("PostChute"), Color.white);
            TMP_Text routes = Caption("Delivery rule", _records, new Rect(120f, 333f, 331f, 26f),
                string.Empty, 18f, _navy, true);
            routes.text = "Задень письмо под парашютом";
            FitCaption(routes, 15f);
            TMP_Text chase = Caption("Express rule", _records, new Rect(120f, 359f, 335f, 24f),
                string.Empty, 17f, _muted);
            chase.text = "Коснись сумки или корзины курьера.";
            FitCaption(chase, 14f);
            TMP_Text reward = Caption("Express prize", _records, new Rect(120f, 381f, 335f, 23f),
                string.Empty, 17f, _muted);
            reward.text = "Улетел? Лети сквозь кольцо у почты.";
            FitCaption(reward, 14f);
        }

        private void BuildTaskPage()
        {
            _taskHeading = Caption("Task number", _records, new Rect(58f, 418f, 201f, 34f),
                string.Empty, 22f, _navy, true);
            FitCaption(_taskHeading, 17f);
            _taskPrize = Caption("Task reward", _records, new Rect(237f, 418f, 214f, 34f),
                string.Empty, 18f, new Color32(159, 56, 27, 255));
            _taskPrize.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(_taskPrize, 15f);
            BuildTask(0, "Поймать восходящие потоки", LoadIcon("PostWind"));
            BuildTask(1, "Собрать монеты подряд", LoadFleetSprite("FlightCoin"));
            BuildTask(2, "Доставить письма", LoadIcon("PostLetter"));
        }

        private void BuildTask(int index, string label, Sprite sprite)
        {
            float top = 454f + index * 48f;
            WingIcon("Assignment icon", _records, new Rect(60f, top + 7f, 32f, 32f), sprite, Color.white);
            TMP_Text task = Caption("Assignment", _records, new Rect(99f, top, 268f, 45f), label, 19.5f, _navy);
            FitCaption(task, 16f);
            TMP_Text value = Caption("Task progress", _records, new Rect(370f, top, 80f, 45f), "", 20f, _navy, true);
            value.alignment = TextAlignmentOptions.MidlineRight;
            FitCaption(value, 16f);
            _counts[index] = value;
            _checks[index] = WingIcon("Completed task", _records, new Rect(412f, top + 4f, 36f, 36f),
                LoadIcon("PostCheck"), Color.white);
        }

        private void BuildRewards()
        {
            _atlasGoal = Caption("Reward progress", _records, new Rect(52f, 611f, 403f, 33f),
                string.Empty, 18f, _navy);
            _atlasGoal.alignment = TextAlignmentOptions.Midline;
            FitCaption(_atlasGoal, 14.5f);
            _insigniaButton = MakeButton("Toggle insignia", _records, new Rect(51f, 644f, 199f, 62f),
                new RunAction(RunCommand.ToggleDecoration), out RectTransform insignia);
            _traceButton = MakeButton("Cycle trail", _records, new Rect(255f, 644f, 199f, 62f),
                new RunAction(RunCommand.CycleTrace), out RectTransform trace);
            _insigniaLabel = AddRewardFace(insignia, "Wing insignia");
            _traceLabel = AddRewardFace(trace, "Wing trails");
            _journalTip = Caption("Pilot tip", _records, new Rect(49f, 712f, 413f, 32f),
                string.Empty, 17.5f, _muted);
            FitCaption(_journalTip, 14f);
            _journalTip.alignment = TextAlignmentOptions.Midline;
        }

        private TMP_Text AddRewardFace(RectTransform face, string name)
        {
            FleetPicture("Reward key", face, new Rect(0f, 0f, 199f, 62f), "DockButton");
            TMP_Text label = Caption(name, face, new Rect(22f, 0f, 155f, 56f), "", 18f, _cream, true);
            label.alignment = TextAlignmentOptions.Midline;
            FitCaption(label, 14f);
            return label;
        }

        private void BuildLogReturn()
        {
            MakeButton("Finish reading", _leaf, new Rect(257f, 744f, 193f, 62f),
                new RunAction(RunCommand.CloseJournal), out RectTransform face);
            FleetPicture("Return wings", face, new Rect(-9f, -2f, 211f, 63f), "Takeoff");
            string label = "Готово";
            if (_isMenu == false)
            {
                label = "К паузе";
            }

            TMP_Text done = Caption("Done reading", face, new Rect(6f, -2f, 181f, 55f), label, 23f, _navy, true);
            done.alignment = TextAlignmentOptions.Midline;
            done.fontStyle = FontStyles.Italic;
        }

        private void ShowJournal(RunFrame frame)
        {
            if (_journal == null)
            {
                BuildJournal();
            }

            if (_visibleLayer != _journal)
            {
                _leafAge = 0f;
                SetJournalPage(false);
                ShowLayer(_journal);
            }
            else if (_isMenu == false)
            {
                return;
            }

            JournalFrame book = frame.ReadJournal();
            _mailCount.SetText("Доставлено писем  {0}", book.Delivered);
            for (int index = 0; index < _stamps.Length; index++)
            {
                int stamp = 1 << index;
                Color ink = new Color32(174, 178, 169, 161);
                if ((book.Stamps & stamp) != 0)
                {
                    ink = Color.white;
                }

                _stamps[index].color = ink;
                _seals[index].enabled = (book.Express & stamp) != 0;
            }

            _taskHeading.SetText("Задания  № {0}", book.Cards + 1);
            _taskPrize.SetText("Награда — {0} монет", PostalFlight.RepeatCardReward);
            if (book.Cards < JournalFrame.TraceCount)
            {
                _taskPrize.text = "Награда — след «" + JournalFrame.ReadTrace(book.Cards + 1) + "»";
            }

            SetAssignment(0, book.Thermals, book.ThermalGoal);
            SetAssignment(1, book.BestChain, book.ChainGoal);
            SetAssignment(2, book.Parcels, book.MailGoal);
            ShowRewards(book, frame);
            ShowCollection(book);
        }

        private void ShowRewards(JournalFrame book, RunFrame frame)
        {
            _atlasGoal.SetText("За 4 адреса подряд — знак на крыльях  ·  {0}/4", book.LongestRoute);
            if (book.IsBadgeUnlocked)
            {
                _atlasGoal.SetText("Покрытие «Карта ветров»  ·  {0}/8 адресов подряд", book.LongestRoute);
            }

            if (book.IsMapUnlocked)
            {
                _atlasGoal.text = "Карта на крыльях растёт с рекордом дальности";
            }

            _traceButton.SetAvailable(_isMenu && book.Cards > 0);
            _insigniaButton.SetAvailable(_isMenu && book.IsBadgeUnlocked);
            _traceLabel.text = "След · " + JournalFrame.ReadTrace(book.Trace);
            _insigniaLabel.text = "Без знаков";
            _traceLabel.color = _cream;
            _insigniaLabel.color = _cream;
            if (book.IsBadgeUnlocked == false)
            {
                _insigniaLabel.text = "Знак крыла";
                _insigniaLabel.color = _sky;
            }
            else if (book.IsDecorated)
            {
                _insigniaLabel.text = "Золотое крыло";
                if (book.IsMapUnlocked)
                {
                    _insigniaLabel.text = "Карта ветров";
                }
            }

            if (book.Cards == 0)
            {
                _traceLabel.text = "Цвет следа";
                _traceLabel.color = _sky;
            }

            _journalTip.SetText(
                "{0} монет подряд дают разгон на {1} с", RunFrame.CoinsPerBoost, RunFrame.BoostDuration);
            if (_isMenu && (book.IsBadgeUnlocked || book.Cards > 0))
            {
                _journalTip.text = "Нажми на открытый знак или след, чтобы сменить его";
            }
            else if (_isMenu == false && frame.Dispatch.IsDaily)
            {
                _journalTip.SetText("Маршрут дня  ·  твой рекорд {0} м", frame.Dispatch.RouteBest);
            }
        }

        private void SetAssignment(int task, int value, int target)
        {
            bool isDone = value >= target;
            _counts[task].enabled = isDone == false;
            _checks[task].enabled = isDone;
            if (isDone == false)
            {
                _counts[task].SetText("{0}/{1}", (float)value, target);
            }
        }

        private void AnimateLogbook()
        {
            const float Delay = 0.044f;
            AnimatePageTurn();
            _leafAge += Time.unscaledDeltaTime;
            if (_leafAge > 0.92f)
            {
                return;
            }

            float slide = 36f * (1f - EaseOutCubic(Mathf.Clamp01(_leafAge / 0.28f)));
            _leaf.anchoredPosition = new Vector2(22f, -LogTop - slide);
            for (int index = 0; index < _stamps.Length; index++)
            {
                float t = Mathf.Clamp01((_leafAge - 0.09f - index * Delay) / 0.24f);
                float zoom = EaseOutCubic(t) + Mathf.Sin(t * Mathf.PI) * 0.09f;
                RectTransform stamp = _stamps[index].rectTransform;
                stamp.localScale = Vector3.one * zoom;
                _seals[index].rectTransform.localScale = Vector3.one * zoom;
            }
        }
    }
}
