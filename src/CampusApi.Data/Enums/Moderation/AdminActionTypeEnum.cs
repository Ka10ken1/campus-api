namespace CampusApi.Data.Enums.Moderation;

public enum AdminActionTypeEnum
{
    ResolveReport = 1,
    SuspendUser = 2,
    UnsuspendUser = 3,
    UpdateServiceTierLimit = 4,
    GrantServiceTier = 5,
    RevokeServiceTier = 6
}
