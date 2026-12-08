using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a base user profile within the application.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Gets or sets the unique identifier for the user profile.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the associated user authentication record.
        /// </summary>
        public int UserAuthenticationId { get; set; }

        /// <summary>
        /// Gets or sets the user's profile image, or <see langword="null"/> if none is set.
        /// </summary>
        public Image? Image { get; set; }

        /// <summary>
        /// Gets or sets the short biography or profile description for the user.
        /// </summary>
        public string Bio { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the user profile was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the user profile was soft-deleted, or <see langword="null"/> if active.
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the user profile was last updated, or <see langword="null"/> if never updated.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}