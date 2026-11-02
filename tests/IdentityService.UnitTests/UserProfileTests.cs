using IdentityService.Domain.Entities;
using IdentityService.Domain.Enums;
using IdentityService.Domain.Exceptions;
using IdentityService.Domain.Services;

namespace IdentityService.UnitTests;

public class UserProfileTests
{
    [Fact] public void New_profile_is_a_player_with_trimmed_fields()
    {
        var u = new UserProfile("sub-1", "  Luca ", " l@x.com ");
        Assert.Equal(UserRole.Player, u.Role);
        Assert.Equal("Luca", u.DisplayName);
        Assert.Equal("l@x.com", u.Email);
    }

    [Theory, InlineData(""), InlineData("  ")]
    public void Subject_is_required(string sub) => Assert.Throws<DomainException>(() => new UserProfile(sub, "L", "l@x.com"));

    [Fact] public void DisplayName_over_50_chars_is_rejected() =>
        Assert.Throws<DomainException>(() => new UserProfile("s", new string('a', 51), "l@x.com"));

    [Theory, InlineData("a@b.co", true), InlineData("a@b", false), InlineData("@b.co", false), InlineData("a@@b.co", false),
             InlineData("a@b.", false), InlineData("", false), InlineData(null, false)]
    public void Email_rules(string? email, bool valid) => Assert.Equal(valid, EmailRules.IsValid(email));

    [Fact] public void Update_with_bad_email_throws_and_keeps_old_value()
    {
        var u = new UserProfile("s", "L", "l@x.com");
        Assert.Throws<DomainException>(() => u.Update("L", "nope"));
        Assert.Equal("l@x.com", u.Email);
    }
}
