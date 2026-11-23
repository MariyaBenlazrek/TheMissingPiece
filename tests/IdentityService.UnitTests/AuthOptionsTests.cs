using IdentityService.Domain.Options;
namespace IdentityService.UnitTests;

public class AuthOptionsTests
{
    [Fact]
    public void Valid_settings_pass_validation()
    {
        var o = new AuthOptions
        {
            Authority = "http://localhost:8080/realms/missingpiece",
            Audience = "missingpiece-api"
        };
        o.Validate(); // does not throw
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-uri")]
    [InlineData("://bad")]
    public void Non_absolute_authority_is_rejected(string authority)
    {
        var o = new AuthOptions { Authority = authority, Audience = "missingpiece-api" };
        Assert.Throws<InvalidOperationException>(() => o.Validate());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_audience_is_rejected(string audience)
    {
        var o = new AuthOptions
        {
            Authority = "http://localhost:8080/realms/missingpiece",
            Audience = audience
        };
        Assert.Throws<InvalidOperationException>(() => o.Validate());
    }
}
