namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents a single message row in a conversation thread, including resolved sender and receiver display data.
    /// </summary>
    public class MessageThreadViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the private message.
        /// </summary>
        public int MessageId { get; set; }

        /// <summary>
        /// Gets or sets the text content of the message.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the timestamp when the message was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the timestamp when the message was read, or <see langword="null"/> if unread.
        /// </summary>
        public DateTime? ReadAt { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the sender.
        /// </summary>
        public int SenderId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the sender, or <c>"slettet bruger"</c> if the sender is soft-deleted.
        /// </summary>
        public string SenderDisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the avatar URL of the sender, or <see langword="null"/> if the sender is soft-deleted or has no image.
        /// </summary>
        public string? SenderAvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the sender account has been soft-deleted.
        /// </summary>
        public bool IsSenderDeleted { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the receiver.
        /// </summary>
        public int ReceiverId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the receiver, or <c>"slettet bruger"</c> if the receiver is soft-deleted.
        /// </summary>
        public string ReceiverDisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the avatar URL of the receiver, or <see langword="null"/> if the receiver is soft-deleted or has no image.
        /// </summary>
        public string? ReceiverAvatarUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the receiver account has been soft-deleted.
        /// </summary>
        public bool IsReceiverDeleted { get; set; }
    }
}