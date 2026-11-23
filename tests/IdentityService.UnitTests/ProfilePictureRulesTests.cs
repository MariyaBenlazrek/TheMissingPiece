using IdentityService.Domain.Entities;
using IdentityService.Domain.Enums;
using IdentityService.Domain.Exceptions;
using IdentityService.Domain.Services;

namespace IdentityService.UnitTests;

public class ProfilePictureRulesTests
{
    /// <summary>Smallest structurally valid PNG shape: signature, IHDR (1x1), IEND trailer.</summary>
    public static byte[] Png()
    {
        var b = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
            0, 0, 0, 1, 0, 0, 0, 1, 8, 6, 0, 0, 0, 0, 0, 0, 0 };
        b.AddRange([0, 0, 0, 0, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82]);
        return [.. b];
    }

    public static byte[] Jpeg() => [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0xFF, 0xD9];

    [Fact] public void Png_with_matching_type_is_accepted() => Assert.Equal(ImageFormat.Png, ProfilePictureRules.Validate(Png(), "image/png"));
    [Fact] public void Jpeg_with_matching_type_is_accepted() => Assert.Equal(ImageFormat.Jpeg, ProfilePictureRules.Validate(Jpeg(), "IMAGE/JPEG"));

    [Fact] public void Empty_is_rejected() => Assert.Throws<DomainException>(() => ProfilePictureRules.Validate([], "image/png"));

    [Fact] public void Exactly_max_size_is_accepted_and_one_over_is_rejected()
    {
        byte[] Padded(int len) { var d = Jpeg(); var big = new byte[len]; d.CopyTo(big, 0); big[^2] = 0xFF; big[^1] = 0xD9; return big; }
        Assert.Equal(ImageFormat.Jpeg, ProfilePictureRules.Validate(Padded(ProfilePictureRules.MaxBytes), "image/jpeg"));
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(Padded(ProfilePictureRules.MaxBytes + 1), "image/jpeg"));
    }

    [Theory, InlineData("GIF89a-not-allowed"), InlineData("<svg xmlns='http://www.w3.org/2000/svg'/>"), InlineData("MZ-an-executable")]
    public void Other_formats_are_rejected_even_with_an_image_content_type(string text) =>
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(System.Text.Encoding.ASCII.GetBytes(text), "image/png"));

    [Fact] public void Misleading_content_type_is_rejected()
    {
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(Png(), "image/jpeg"));
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(Jpeg(), "text/plain"));
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(Png(), null));
    }

    [Fact] public void Truncated_png_and_jpeg_are_rejected()
    {
        var png = Png();
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(png[..^4], "image/png"));
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(png[..20], "image/png"));
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(Jpeg()[..^2], "image/jpeg"));
    }

    [Fact] public void Png_with_zero_dimensions_is_rejected()
    {
        var png = Png();
        png[19] = 0; // width 0
        Assert.Throws<DomainException>(() => ProfilePictureRules.Validate(png, "image/png"));
    }

    [Fact] public void SetPicture_returns_the_previous_key_and_stamps_the_time()
    {
        var u = new UserProfile("s", "L", "l@x.com");
        Assert.Null(u.SetPicture("k1", ImageFormat.Png));
        Assert.Equal("k1", u.SetPicture("k2", ImageFormat.Jpeg));
        Assert.Equal("image/jpeg", u.PictureContentType);
        Assert.NotNull(u.PictureUpdatedAt);
        Assert.Throws<DomainException>(() => u.SetPicture(" ", ImageFormat.Png));
    }
}
