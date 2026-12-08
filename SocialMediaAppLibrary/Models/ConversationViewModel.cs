using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a conversation summary item displayed in a messaging or inbox view.
    /// </summary>
    public class ConversationViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the target user or conversation partner.
        /// </summary>
        public int TargetId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the target user or conversation partner.
        /// </summary>
        public string? TargetDisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the URL of the target user's or conversation's avatar image.
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets the text preview of the most recent message in the conversation.
        /// </summary>
        public string LastMessageText { get; set; }

        /// <summary>
        /// Gets or sets the timestamp (UTC or local, per application convention) when the last message was sent.
        /// </summary>
        public DateTime LastMessageAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the conversation contains unread messages for the current user.
        /// </summary>
        public bool IsUnread { get; set; }
    }
}