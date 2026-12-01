using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    public class ConversationViewModel
    {
        public int TargetId { get; set; }
        public string? TargetDisplayName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string LastMessageText { get; set; }
        public DateTime LastMessageAt {get;set; }
        public bool IsUnread { get; set; }
    }
}
