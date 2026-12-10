using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Security
{
    public sealed class SendMessageAttemptState
    {
        public int SentMessages { get; set; } = 0;
        public DateTimeOffset? WindowStartedUtc { get; set; }
        public DateTimeOffset? LockedUntilUtc { get; set; }
    }
}
