using Microsoft.Extensions.Options;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services
{
    /// <summary>
    /// Provides business and application-level operations for users, profile summaries,
    /// follow counts, and follow/unfollow relationships.
    /// </summary>
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserService"/> class.
        /// </summary>
        /// <param name="userRepository">Repository used to access user and follow data in the data store.</param>
        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        /// <inheritdoc />
        public Task<FollowersFollowingDTO> GetFollowersFollowingCountAsync(int userId, CancellationToken cancellationToken)
        {
            return _userRepository.GetFollowersFollowingCountAsync(userId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> FollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            return _userRepository.FollowAsync(loggedInUserId, targetUserId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<UserSummary> GetSummaryByUserAuthIdAsync(int userAuthId, CancellationToken cancellationToken)
        {
            return await _userRepository.GetSummaryByUserAuthIdAsync(userAuthId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<int> GetFollowersCountAsync(int userId, CancellationToken cancellationToken)
        {
            return _userRepository.GetFollowersCountAsync(userId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<int> GetFollowingCountAsync(int userId, CancellationToken cancellationToken)
        {
            return _userRepository.GetFollowingCountAsync(userId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> IsFollowingAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            return _userRepository.IsFollowingAsync(loggedInUserId, targetUserId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<User?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _userRepository.ReadByIdAsync(id, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> UnfollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            return _userRepository.UnfollowAsync(loggedInUserId, targetUserId, cancellationToken);
        }

        /// <inheritdoc />
        public Task<List<UserSummary>> GetSummariesByIdsAsync(List<int> userIds, CancellationToken cancellationToken)
        {
            return _userRepository.GetSummariesByIdsAsync(userIds, cancellationToken);
        }

        /// <inheritdoc />
        public Task<GenericPaginatedResult<UserSummary>> SearchUsersAsync(PaginationOptions options, string searchWord, CancellationToken cancellationToken)
        {
            return _userRepository.SearchUsersAsync(options, searchWord ?? string.Empty, cancellationToken);
        }

        /// <inheritdoc />
        public Task<UserSummary?> GetSummaryByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return _userRepository.GetSummaryByIdAsync(id, cancellationToken);
        }

    }
}
