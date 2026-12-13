
namespace ProjectBrain.Api.Constants
{
    public static class ProjectCategory
    {
        public const string WebApp = "Web App";
        public const string MobileApp = "Mobile App";
        public const string AiChatbot = "AI / Chatbot";
        public const string ApiBackend = "API / Backend";
        public const string Learning = "Learning";
        public const string Other = "Other";

        public static readonly IReadOnlyList<string> All =
        [
            WebApp,
            MobileApp,
            AiChatbot,
            ApiBackend,
            Learning,
            Other
        ];
    }
}
