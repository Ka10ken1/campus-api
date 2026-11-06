namespace CampusApi.Api.Features.Files;

public static class FileBucketKeys
{
    public const string Avatars = "avatars";

    // Uploads land here first; only a validated copy is moved to the real key, so a reused upload URL can't alter it.
    public static string Staging(string storageKey) => $"staging/{storageKey}";
}
