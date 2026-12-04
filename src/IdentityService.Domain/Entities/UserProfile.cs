using IdentityService.Domain.Enums;
using IdentityService.Domain.Exceptions;
using IdentityService.Domain.Services;

namespace IdentityService.Domain.Entities;

/// <summary>A player profile. Id is the token subject (`sub`) issued by the identity provider.</summary>
public class UserProfile
{
    private UserProfile() { Id = DisplayName = Email = string.Empty; }

    public UserProfile(string subject, string displayName, string email, UserRole role = UserRole.Player)
    {
        if (string.IsNullOrWhiteSpace(subject)) throw new DomainException("subject is required.");
        Id = subject;
        DisplayName = string.Empty;
        Email = string.Empty;
        Role = role;
        Update(displayName, email);
        CreatedAt = DateTime.UtcNow;
    }

    public string Id { get; private set; }
    public string DisplayName { get; private set; }
    public string Email { get; private set; }
    public UserRole Role { get; private set; }
    public bool PrefersDarkMode { get; private set; }
    public DateTime CreatedAt { get; private set; }
    /// <summary>Opaque storage key (random id) of the picture; null when none. Never a URL or token.</summary>
    public string? PictureKey { get; private set; }
    public string? PictureContentType { get; private set; }
    public DateTime? PictureUpdatedAt { get; private set; }
    /// <summary>Concurrency token: changes on every picture replace, so two simultaneous replaces cannot both win.</summary>
    public Guid PictureVersion { get; private set; }

    public void Update(string displayName, string email)
    {
        if (string.IsNullOrWhiteSpace(displayName)) throw new DomainException("displayName is required.");
        if (displayName.Trim().Length > 50) throw new DomainException("displayName must be 50 characters or fewer.");
        if (!EmailRules.IsValid(email)) throw new DomainException("email is not valid.");
        DisplayName = displayName.Trim();
        Email = email.Trim();
    }

    /// <returns>The previous key so the caller can delete the old file, or null.</returns>
    public string? SetPicture(string key, ImageFormat format)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new DomainException("picture key is required.");
        var previous = PictureKey;
        PictureKey = key;
        PictureContentType = ProfilePictureRules.ContentType(format);
        PictureUpdatedAt = DateTime.UtcNow;
        PictureVersion = Guid.NewGuid();
        return previous;
    }

    public void SetPreferences(bool darkMode) => PrefersDarkMode = darkMode;
}
