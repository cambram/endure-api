namespace Endure.Api.Endpoints;

internal static class ApiEndpoints
{
    private const string ApiBase = "api";

    internal static class Users
    {
        public const string Tag = "Users";
        private const string UserBase = $"{ApiBase}/users";
        public const string Register = $"{UserBase}/register";
        public const string Login = $"{UserBase}/login";
        public const string GetMyUser = $"{UserBase}/me";
    }

    internal static class Campaigns
    {
        public const string Tag = "Campaigns";
        private const string CampaignBase = $"{ApiBase}/campaigns";
        public const string Create = CampaignBase;
        public const string GetActive = $"{CampaignBase}/active";
        public const string Get = $"{CampaignBase}/{{id:long}}";
    }
}
