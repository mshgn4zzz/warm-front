namespace WarmFront.Application.Endless
{
    public readonly struct RunAction
    {
        public RunAction(RunCommand command, int option = 0)
        {
            Command = command;
            Option = option;
            ItemId = string.Empty;
        }

        public RunAction(RunCommand command, string itemId)
        {
            Command = command;
            Option = 0;
            ItemId = itemId;
        }

        public string ItemId { get; }
        public RunCommand Command { get; }
        public int Option { get; }
    }
}
