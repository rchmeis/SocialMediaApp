using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IUserService:IUserRepository
    {
        public Task<UserSummary> GetSummaryByUserAuthIdAsync(int id, CancellationToken cancellationToken);
        public Task<bool> IsFollowingAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken);
        public Task<bool> FollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellation);
        public Task<bool> UnfollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken);
        public Task<List<UserSummary>> GetSummariesByIdsAsync(List<int> userIds, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<UserSummary>> SearchUsersAsync(PaginationOptions paginationOptions, string searchWord, CancellationToken cancellationToken);
    }
}
