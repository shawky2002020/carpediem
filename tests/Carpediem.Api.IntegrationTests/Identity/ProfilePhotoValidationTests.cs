using Carpediem.Web.Profiles;
using Microsoft.AspNetCore.Http;
using SkiaSharp;
using System.Text;

namespace Carpediem.Api.IntegrationTests.Identity;

public sealed class ProfilePhotoValidationTests
{
    [Fact]
    public async Task RejectsDisguisedAndOversizedUploads()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => ProfilePhotoNormalizer.NormalizeAsync(File([1, 2, 3]), default));
        await Assert.ThrowsAsync<InvalidDataException>(() => ProfilePhotoNormalizer.NormalizeAsync(File(new byte[ProfilePhotoNormalizer.MaxUploadBytes + 1]), default));
    }

    [Fact]
    public async Task NormalizesPixelsToBoundedJpegWithoutPrivateMetadata()
    {
        using var source = new SKBitmap(1200, 600);
        using var encoded = source.Encode(SKEncodedImageFormat.Jpeg, 85);
        var original = encoded.ToArray();
        // JPEG comment metadata contains synthetic private text which must not survive re-encoding.
        var comment = Encoding.ASCII.GetBytes("private person");
        byte[] upload = [.. original[..2], 0xff, 0xfe, 0, (byte)(comment.Length + 2), .. comment, .. original[2..]];
        var result = await ProfilePhotoNormalizer.NormalizeAsync(File(upload), default);
        Assert.Equal("image/jpeg", result.MediaType);
        Assert.Equal(1024, result.Width);
        using var decoded = SKBitmap.Decode(result.Content);
        Assert.Equal(1024, decoded.Width);
        Assert.DoesNotContain("private person", Encoding.ASCII.GetString(result.Content), StringComparison.Ordinal);
        Assert.Equal(512, result.Height);
    }

    private static FormFile File(byte[] content) => new(new MemoryStream(content), 0, content.Length, "photo", "ignored.jpg");
}
