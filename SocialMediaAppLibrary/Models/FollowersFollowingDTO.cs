using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Models
{
    /// <summary>
    /// Represents the follower and following counts for a user.
    /// </summary>
    /// <param name="FollowersCount">The number of users following the specified user.</param>
    /// <param name="FollowingCount">The number of users the specified user is following.</param>
    public sealed record FollowersFollowingDTO(int FollowersCount, int FollowingCount);
}
