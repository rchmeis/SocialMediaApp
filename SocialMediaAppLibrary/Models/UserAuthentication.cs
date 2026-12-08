using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents authentication credentials, verification status, and role assignment for a user account.
    /// </summary>
    public class UserAuthentication
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UserAuthentication"/> class with <see cref="CreatedAt"/> set to the current UTC time.
        /// </summary>
        public UserAuthentication()
        {
            CreatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Gets or sets the unique identifier for the authentication record.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the unique username used to identify and sign in the user.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the email address associated with the user account.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the hashed representation of the user's password.
        /// </summary>
        public string PasswordHashed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user's account or email has been verified.
        /// </summary>
        public bool IsVerified { get; set; } = false;

        /// <summary>
        /// Gets or sets the authorization role assigned to the user.
        /// </summary>
        public Role Role { get; set; }

        /// <summary>
        /// Gets or sets the UTC date and time when the authentication record was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the authentication record was soft-deleted, or <see langword="null"/> if active.
        /// </summary>
        public DateTime? DeletedAt { get; set; } = null;
    }
}