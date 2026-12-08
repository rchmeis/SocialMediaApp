using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a private direct message exchanged between two users.
    /// </summary>
    public class PrivateMessage
    {
        /// <summary>
        /// Gets or sets the unique identifier for the private message.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the text content of the message.
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// Gets or sets the summary information of the user who sent the message.
        /// </summary>
        public UserSummary Sender { get; set; }

        /// <summary>
        /// Gets or sets the summary information of the user who receives the message.
        /// </summary>
        public UserSummary Receiver { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the message was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the message was read by the receiver, or <see langword="null"/> if unread.
        /// </summary>
        public DateTime? ReadAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the message was soft-deleted, or <see langword="null"/> if active.
        /// </summary>
        public DateTime? DeletedAt { get; set; }
    }
}