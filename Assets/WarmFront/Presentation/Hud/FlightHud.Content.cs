using UnityEngine;
using WarmFront.Application;

namespace WarmFront.Presentation.Hud
{
    public partial class FlightHud
    {
        private static string FormatTime(float seconds)
        {
            int hundredths = Mathf.Max(0, Mathf.RoundToInt(seconds * 100f));
            int minutes = hundredths / 6000;
            int secondsWithinMinute = hundredths / 100 % 60;
            return $"{minutes:00}:{secondsWithinMinute:00}.{hundredths % 100:00}";
        }

        private void AssignCourseLabels()
        {
            for (int course = 0; course < CourseCount; course++)
            {
                _courseLabels[course].text = _courseNames[course];
            }
        }

        private void AssignCourseSelection(int courseIndex, float bestSeconds)
        {
            _selectedCourse = Mathf.Clamp(courseIndex, 0, CourseCount - 1);
            for (int course = 0; course < CourseCount; course++)
            {
                bool isSelected = course == _selectedCourse;
                Color ink = _ink;
                if (isSelected)
                {
                    ink = _paper;
                }

                _courseMarks[course].enabled = isSelected;
                _courseLabels[course].color = ink;
                _courseKeys[course].color = ink;
            }

            _trainingLabel.color = _ink;
            if (_selectedCourse == 0)
            {
                _trainingLabel.color = _paper;
            }

            _menuBest.text = "Лучшее время  —";
            if (bestSeconds > 0f)
            {
                _menuBest.text = "Лучшее время  " + FormatTime(bestSeconds);
            }
        }

        private void AssignPhaseCopy(FlightFrame frame)
        {
            if (frame.Phase == FlightPhase.Ready || frame.Phase == FlightPhase.Racing)
            {
                return;
            }

            _routeName.text = frame.CourseName;
            bool isFinished = frame.Phase == FlightPhase.Finished;
            _resultBlock.SetActive(isFinished);
            _sheetCard.sizeDelta = new Vector2(710f, 324f);
            _sheetActions.anchoredPosition = new Vector2(38f, -232f);

            switch (frame.Phase)
            {
                case FlightPhase.Paused:
                    _title.text = "Пауза";
                    _description.text = FormatTime(frame.Seconds) + "     Ворота " + frame.GatesPassed
                        + " / " + frame.GateCount;
                    _actionKey.text = "ESC";
                    _action.text = "Продолжить";
                    _exit.text = "R  Повтор";
                    break;

                case FlightPhase.Finished:
                    AssignFinishCopy(frame);
                    break;

                case FlightPhase.MissedGate:
                    AssignFailureCopy("Ворота пропущены",
                        $"Пройдено {frame.GatesPassed} из {frame.GateCount}.");
                    break;

                default:
                    AssignFailureCopy("Полёт прерван", "Заезд окончен.");
                    break;
            }
        }

        private void AssignFinishCopy(FlightFrame frame)
        {
            _sheetCard.sizeDelta = new Vector2(710f, 440f);
            _sheetActions.anchoredPosition = new Vector2(38f, -349f);
            _title.text = "Финиш";
            _description.text = "Все ворота пройдены.";
            _resultValue.text = FormatTime(frame.Seconds);
            _resultLabel.text = "Лучшее время  " + FormatTime(frame.BestSeconds);
            if (frame.IsNewBest)
            {
                _resultLabel.text = "Новый личный рекорд";
            }

            _actionKey.text = "ENTER";
            _action.text = "Дальше";
            _exit.text = "R  Повтор     ESC  Меню";
        }

        private void AssignFailureCopy(string title, string description)
        {
            _title.text = title;
            _description.text = description;
            _actionKey.text = "ENTER";
            _action.text = "Повторить";
            _exit.text = "ESC  Меню";
        }

        private void UpdateNumbers(FlightFrame frame, bool isFirstFrame)
        {
            bool isNewRace = isFirstFrame || _frame.Phase != FlightPhase.Racing;
            int speed = Mathf.Clamp(Mathf.RoundToInt(frame.Speed * 3.6f), 0, 999);
            if (isNewRace || Mathf.RoundToInt(_frame.Speed * 3.6f) != speed)
            {
                _speed.SetText("{0:000}", speed);
            }

            int altitude = Mathf.Clamp(Mathf.RoundToInt(frame.Altitude), 0, 999);
            if (isNewRace || Mathf.RoundToInt(_frame.Altitude) != altitude)
            {
                _altitude.SetText("{0:000}", altitude);
            }

            int hundredths = Mathf.Max(0, Mathf.RoundToInt(frame.Seconds * 100f));
            if (isNewRace || Mathf.RoundToInt(_frame.Seconds * 100f) != hundredths)
            {
                _seconds.SetText("{0:00}:{1:00}.{2:00}", hundredths / 6000, hundredths / 100 % 60, hundredths % 100);
            }

            if (isNewRace || _frame.GatesPassed != frame.GatesPassed || _frame.GateCount != frame.GateCount)
            {
                _gates.SetText("{0} / {1}", (float)frame.GatesPassed, (float)frame.GateCount);
            }

            if (isNewRace || _frame.IsFolded != frame.IsFolded)
            {
                _wing.text = "Крылья раскрыты";
                _liftLabel.text = "Набор высоты";
                if (frame.IsFolded)
                {
                    _wing.text = "Крылья сложены";
                    _liftLabel.text = "Раскрой крылья";
                }
            }
        }
    }
}
