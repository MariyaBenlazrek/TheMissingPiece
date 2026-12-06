using IdentityService.Domain.Entities;
using IdentityService.Domain.Enums;

namespace IdentityService.UnitTests;

public class PictureVersionTests
{
    [Fact]
    public void Each_picture_replace_changes_the_concurrency_version()
    {
        var u = new UserProfile("sub-1", "Ada", "ada@example.com");
        Assert.Equal(Guid.Empty, u.PictureVersion);

        u.SetPicture(new string('a', 32), ImageFormat.Png);
        var first = u.PictureVersion;
        u.SetPicture(new string('b', 32), ImageFormat.Jpeg);

        Assert.NotEqual(Guid.Empty, first);
        Assert.NotEqual(first, u.PictureVersion);
    }

    [Fact]
    public void Profile_and_preference_edits_leave_the_version_alone()
    {
        var u = new UserProfile("sub-1", "Ada", "ada@example.com");
        u.SetPicture(new string('a', 32), ImageFormat.Png);
        var version = u.PictureVersion;

        u.Update("Ada L", "ada@example.com");
        u.SetPreferences(darkMode: true);

        Assert.Equal(version, u.PictureVersion);
    }
}
