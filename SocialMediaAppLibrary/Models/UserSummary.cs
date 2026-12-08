using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a lightweight summary of a user profile for display in lists, messages, and event rosters.
    /// </summary>
    public class UserSummary
    {
        /// <summary>
        /// Gets or sets the unique identifier for the user.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the display name of the user.
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Gets or sets the user's profile image, or <see langword="null"/> if none is set.
        /// </summary>
        public Image? ProfileImage { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user has completed onboarding.
        /// </summary>
        public bool isOnboarded { get; set; }
    }
}