namespace ProjectBrain.Api.Constants
{
    public static class ItemType
    {
        public const string Idea = "idea";
        public const string Bug = "bug";
        public const string Research = "research";
        public const string Refactor = "refactor";
        public const string Feature = "feature";

        public static readonly string[] All =
        [
            Idea, Bug, Research, Refactor, Feature
        ];
    }
}
