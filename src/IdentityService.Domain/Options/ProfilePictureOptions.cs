using System;
using System.Collections.Generic;
using System.Text;

namespace IdentityService.Domain.Options
{
    /// <summary>
    /// Where profile pictures are stored on disk. Populated from configuration
    /// section "ProfilePictures". Relative paths are resolved against the API's
    /// working directory by FileProfilePictureStore.
    /// </summary>
    public sealed class ProfilePictureOptions
    {
        public const string SectionName = "ProfilePictures";

        public string Path { get; init; } = string.Empty;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Path))
                throw new InvalidOperationException("ProfilePictures:Path must be set.");
            if (Path.Contains("..", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "ProfilePictures:Path must not contain '..'.");
        }
    }
}
