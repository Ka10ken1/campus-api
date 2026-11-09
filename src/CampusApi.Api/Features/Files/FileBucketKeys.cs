namespace CampusApi.Api.Features.Files;

public static class FileBucketKeys
{
    public const string Avatars = "avatars";

    // A private bucket of its own. Uploads land here first and only a validated copy is moved to the real
    // bucket, so a reused upload URL can't alter it and unchecked files are never publicly readable.
    public const string Staging = "staging";
}
