using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.UnitTests.Files;

public class FileSignaturesTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    private static readonly byte[] Pdf = "%PDF-1.7\n%âãÏÓ"u8.ToArray();
    private static readonly byte[] Webp = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("application/pdf")]
    public void Matches_a_file_that_starts_with_its_own_signature(string contentType)
    {
        Assert.True(FileSignatures.Matches(contentType, SampleFor(contentType)));
    }

    [Theory]
    [InlineData("image/jpeg", "image/png")]
    [InlineData("image/png", "application/pdf")]
    [InlineData("application/pdf", "image/webp")]
    [InlineData("image/webp", "image/jpeg")]
    public void Rejects_a_file_declared_as_a_different_type(string declared, string actual)
    {
        Assert.False(FileSignatures.Matches(declared, SampleFor(actual)));
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("application/octet-stream")]
    [InlineData("")]
    public void Rejects_content_types_it_does_not_know(string contentType)
    {
        Assert.False(FileSignatures.Matches(contentType, Jpeg));
    }

    [Fact]
    public void Rejects_html_pretending_to_be_an_image()
    {
        Assert.False(FileSignatures.Matches("image/png", "<html><script>alert(1)</script>"u8));
    }

    [Fact]
    public void Rejects_a_header_that_is_too_short()
    {
        Assert.False(FileSignatures.Matches("image/png", Png[..4]));
        Assert.False(FileSignatures.Matches("image/webp", Webp[..8]));
        Assert.False(FileSignatures.Matches("image/jpeg", ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void A_riff_file_that_is_not_webp_is_rejected()
    {
        Assert.False(FileSignatures.Matches("image/webp", "RIFF\0\0\0\0WAVEfmt "u8));
    }

    private static byte[] SampleFor(string contentType) => contentType switch
    {
        "image/jpeg" => Jpeg,
        "image/png" => Png,
        "image/webp" => Webp,
        _ => Pdf
    };
}
