using SkiaSharp;

namespace Carpediem.Web.Profiles;

public static class ProfilePhotoNormalizer
{
    public const int MaxUploadBytes = 3 * 1024 * 1024;
    public const long MaxPixels = 16_000_000;
    public static async Task<NormalizedPhoto> NormalizeAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length is <= 0 or > MaxUploadBytes)
            throw new InvalidDataException("Choose a JPEG, PNG, or WebP photo up to 3 MB.");
        using var input = new MemoryStream();
        await using (var upload = file.OpenReadStream())
        {
            var buffer = new byte[81920];
            int count;
            while ((count = await upload.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (input.Length + count > MaxUploadBytes) throw new InvalidDataException("Photo exceeds 3 MB.");
                await input.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
            }
        }
        using var data = SKData.CreateCopy(input.ToArray());
        using var codec = SKCodec.Create(data);
        // Validate the real format and dimensions before allocating the bounded pixel buffer.
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp) ||
            codec.Info.Width <= 0 || codec.Info.Height <= 0 || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
            throw new InvalidDataException("Choose a valid JPEG, PNG, or WebP photo with at most 16 million pixels.");
        var width = codec.Info.Width; var height = codec.Info.Height;
        using var decoded = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (codec.GetPixels(decoded.Info, decoded.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException("The photo could not be fully decoded.");
        cancellationToken.ThrowIfCancellationRequested();
        var transpose = (int)codec.EncodedOrigin >= 5;
        var orientedWidth = transpose ? height : width;
        var orientedHeight = transpose ? width : height;
        var scale = Math.Min(1d, 1024d / Math.Max(orientedWidth, orientedHeight));
        var outputWidth = Math.Max(1, (int)Math.Round(orientedWidth * scale));
        var outputHeight = Math.Max(1, (int)Math.Round(orientedHeight * scale));
        using var normalized = new SKBitmap(new SKImageInfo(outputWidth, outputHeight, SKColorType.Bgra8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(normalized))
        {
            canvas.Clear(SKColors.White);
            canvas.Scale((float)outputWidth / orientedWidth, (float)outputHeight / orientedHeight);
            var transform = codec.EncodedOrigin switch
            {
                SKEncodedOrigin.TopRight => Matrix(-1, 0, width, 0, 1, 0),
                SKEncodedOrigin.BottomRight => Matrix(-1, 0, width, 0, -1, height),
                SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, height),
                SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
                SKEncodedOrigin.RightTop => Matrix(0, -1, height, 1, 0, 0),
                SKEncodedOrigin.RightBottom => Matrix(0, -1, height, -1, 0, width),
                SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, width),
                _ => SKMatrix.Identity,
            };
            canvas.Concat(transform);
            canvas.DrawBitmap(decoded, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        }
        // Encode a new bitmap; no source EXIF, ICC, comments, filename, or other private metadata is copied.
        using var output = normalized.Encode(SKEncodedImageFormat.Jpeg, 85);
        return new(output.ToArray(), "image/jpeg", outputWidth, outputHeight);
    }

    private static SKMatrix Matrix(float a, float b, float x, float c, float d, float y) => new()
        { ScaleX = a, SkewX = b, TransX = x, SkewY = c, ScaleY = d, TransY = y, Persp2 = 1 };
}

public sealed record NormalizedPhoto(byte[] Content, string MediaType, int Width, int Height);
