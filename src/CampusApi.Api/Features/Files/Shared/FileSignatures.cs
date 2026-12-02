namespace CampusApi.Api.Features.Files.Shared;

public static class FileSignatures
{
    public const int HeaderLength = 12;

    public static bool Matches(string contentType, ReadOnlySpan<byte> head)
    {
        switch (contentType)
        {
            case "image/jpeg":
                return head.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF });
            case "image/png":
                return head.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            case "image/webp":
                return head.Length >= 12
                    && head[..4].SequenceEqual("RIFF"u8)
                    && head.Slice(8, 4).SequenceEqual("WEBP"u8);
            case "application/pdf":
                return head.StartsWith("%PDF-"u8);
            default:
                return false;
        }
    }
}
