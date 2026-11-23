using IdentityService.Domain.Enums;
using IdentityService.Domain.Exceptions;

namespace IdentityService.Domain.Services;

/// <summary>Pure rules for profile pictures. The format comes from the bytes, never from the filename.</summary>
public static class ProfilePictureRules
{
    public const int MaxBytes = 2 * 1024 * 1024;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] PngIend = [0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    public static string ContentType(ImageFormat f) => f == ImageFormat.Png ? "image/png" : "image/jpeg";

    /// <summary>Lets callers reject an oversized upload before reading it into memory.</summary>
    public static void RequireSize(long length)
    {
        if (length > MaxBytes) throw new DomainException("picture must be 2 MB or smaller.");
    }

    /// <exception cref="DomainException">Empty, too big, unsupported, malformed, or declared type does not match the bytes.</exception>
    public static ImageFormat Validate(ReadOnlySpan<byte> data, string? declaredContentType)
    {
        if (data.IsEmpty) throw new DomainException("picture is empty.");
        RequireSize(data.Length);

        ImageFormat format;
        if (data.StartsWith(PngSignature)) { format = ImageFormat.Png; RequireWellFormedPng(data); }
        else if (data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) { format = ImageFormat.Jpeg; RequireWellFormedJpeg(data); }
        else throw new DomainException("picture must be a PNG or JPEG image.");

        if (!string.Equals(declaredContentType?.Trim(), ContentType(format), StringComparison.OrdinalIgnoreCase))
            throw new DomainException("picture content type does not match the file contents.");
        return format;
    }

    // Structure check only (signature, IHDR with non-zero size, IEND trailer); not a full decode.
    private static void RequireWellFormedPng(ReadOnlySpan<byte> d)
    {
        var ihdr = d.Length >= 33 && d[12] == 'I' && d[13] == 'H' && d[14] == 'D' && d[15] == 'R';
        var sized = ihdr && ToInt(d[16..20]) > 0 && ToInt(d[20..24]) > 0;
        if (!sized || !d.EndsWith(PngIend)) throw new DomainException("picture is corrupt or incomplete.");
    }

    private static void RequireWellFormedJpeg(ReadOnlySpan<byte> d)
    {
        if (d.Length < 4 || d[^2] != 0xFF || d[^1] != 0xD9) throw new DomainException("picture is corrupt or incomplete.");
    }

    private static int ToInt(ReadOnlySpan<byte> b) => (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];
}
