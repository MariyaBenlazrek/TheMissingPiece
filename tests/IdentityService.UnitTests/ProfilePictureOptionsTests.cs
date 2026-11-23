using IdentityService.Domain.Options;

namespace IdentityService.UnitTests;

public class ProfilePictureOptionsTests
{
    [Theory]
    [InlineData("profile-pictures")]
    [InlineData("/var/lib/missingpiece/pictures")]
    [InlineData(@"C:\data\pictures")]
    public void Valid_path_passes_validation(string path)
    {
        var o = new ProfilePictureOptions { Path = path };
        o.Validate(); // does not throw
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../etc")]
    [InlineData("pictures/../etc")]
    [InlineData(@"pictures\..\etc")]
    public void Empty_or_traversing_path_is_rejected(string path)
    {
        var o = new ProfilePictureOptions { Path = path };
        Assert.Throws<InvalidOperationException>(() => o.Validate());
    }
}
