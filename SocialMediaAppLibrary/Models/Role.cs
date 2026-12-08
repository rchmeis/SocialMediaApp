using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Defines the access and account roles available to users within the application.
    /// </summary>
    public enum Role
    {
        /// <summary>
        /// Represents a standard student user account.
        /// </summary>
        Student,

        /// <summary>
        /// Represents an administrator with full system permissions.
        /// </summary>
        Admin,

        /// <summary>
        /// Represents a moderator responsible for reviewing and managing user content.
        /// </summary>
        Moderator,

        /// <summary>
        /// Represents an external partner organization account.
        /// </summary>
        Partner
    }
}