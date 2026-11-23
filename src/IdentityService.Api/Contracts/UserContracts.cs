using System.ComponentModel.DataAnnotations;

namespace IdentityService.Api.Contracts;

public record UpsertProfileRequest([Required, StringLength(50)] string DisplayName, [Required, EmailAddress] string Email);
public record UpdatePreferencesRequest(bool PrefersDarkMode);
public record UserResponse(string Id, string DisplayName, string Email, string Role, bool PrefersDarkMode,
    bool HasPicture = false, DateTime? PictureUpdatedAt = null);
