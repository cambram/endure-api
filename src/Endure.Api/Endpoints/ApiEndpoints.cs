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
        public const string List = CampaignBase;
        public const string GetActive = $"{CampaignBase}/active";
        public const string Get = $"{CampaignBase}/{{id:long}}";
        public const string GetActivities = $"{CampaignBase}/{{id:long}}/activities";
        public const string GetCharacter = $"{CampaignBase}/{{id:long}}/character";
        public const string GetWeeks = $"{CampaignBase}/{{id:long}}/weeks";
        public const string GetCorruption = $"{CampaignBase}/{{id:long}}/corruption";
        public const string GetBoss = $"{CampaignBase}/{{id:long}}/boss";
        public const string ChangeRaceDemand = $"{CampaignBase}/{{id:long}}/race-demands/{{key}}";
    }

    internal static class ContentPacks
    {
        public const string Tag = "Content packs";
        private const string ContentPackBase = $"{ApiBase}/content-packs";
        public const string List = ContentPackBase;
        public const string GetSuggestedClass = $"{ContentPackBase}/{{id}}/suggested-class";
    }

    internal static class Activities
    {
        public const string Tag = "Activities";
        private const string ActivityBase = $"{ApiBase}/activities";
        public const string SetRecovery = $"{ActivityBase}/{{id:long}}/recovery";
    }

    internal static class RecoveryLogs
    {
        public const string Tag = "Recovery logs";
        private const string RecoveryLogBase = $"{ApiBase}/recovery-logs";
        public const string Create = RecoveryLogBase;
        public const string List = RecoveryLogBase;
        public const string Delete = $"{RecoveryLogBase}/{{id:long}}";
    }

    internal static class Strava
    {
        public const string Tag = "Strava";
        private const string StravaBase = $"{ApiBase}/strava";
        public const string AuthorizeUrl = $"{StravaBase}/authorize-url";
        public const string Connect = $"{StravaBase}/connect";
        public const string Sync = $"{StravaBase}/sync";
        public const string Connection = $"{StravaBase}/connection";
    }
}
