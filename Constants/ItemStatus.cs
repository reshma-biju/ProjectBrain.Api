namespace ProjectBrain.Api.Constants
{
    public static class ItemStatus
    {
        public const string Captured = "captured";
        public const string Backlog = "backlog";
        public const string InProgress = "in-progress";
        public const string Done = "done";

        public static readonly string[] All =
        [
            Captured, Backlog, InProgress, Done
        ];
    }
}
