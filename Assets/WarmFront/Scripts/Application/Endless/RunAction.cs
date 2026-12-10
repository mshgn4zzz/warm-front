namespace WarmFront.Application.Endless
{
    public readonly struct RunAction
    {
        public RunAction(RunCommand command, int option = 0)
        {
            Command = command;
            Option = option;
        }

        public RunCommand Command { get; }
        public int Option { get; }
    }
}
