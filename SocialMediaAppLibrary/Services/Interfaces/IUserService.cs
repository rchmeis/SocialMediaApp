using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IUserService:IUserRepository
    {

        /// <summary>
        /// Asynchronously retrieves the number of followers and the number of accounts
        /// that the specified user is following.
        /// </summary>
        /// <param name="userId">The unique identifier of the user.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous database operation.</param>
        /// <returns>
        /// A <see cref="FollowersFollowingDTO"/> containing the user's follower and following counts.
        /// Returns <c>(0, 0)</c> if no matching row is returned by the query.
        /// </returns>
        public Task<FollowersFollowingDTO> GetFollowersFollowingCountAsync(int userId, CancellationToken cancellation);

        /// <summary>
        /// Retrieves the total number of users that are following the specified user.
        /// </summary>
        /// <param name="userId">The unique identifier of the user whose outgoing follows are counted.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The following count for <paramref name="userId"/>.</returns>
        public Task<int> GetFollowersCountAsync(int userId, CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves the total number of users that the specified user is following.
        /// </summary>
        /// <param name="userId">The unique identifier of the user whose outgoing follows are counted.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The following count for <paramref name="userId"/>.</returns>
        public Task<int> GetFollowingCountAsync(int userId, CancellationToken cancellationToken);
        
        /// <summary>
        /// Retrieves a <see cref="User"/> by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the user.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The matching <see cref="User"/> if found; otherwise, <see langword="null"/>.</returns>
        public Task<User?> ReadByIdAsync(int id, CancellationToken cancellationToken);
       
        /// <summary>
        /// Retrieves a <see cref="UserSummary"/>—including display name and optional profile image—for
        /// the active user associated with the specified authentication account identifier.
        /// </summary>
        /// <param name="userAuthId">The unique identifier of the linked user authentication record.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The matching non-deleted <see cref="UserSummary"/> if found; otherwise, <see langword="null"/>.
        /// </returns>
        public Task<UserSummary> GetSummaryByUserAuthIdAsync(int id, CancellationToken cancellationToken);

        /// <summary>
        /// Determines whether the signed-in user currently follows the target user.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user who may be following.</param>
        /// <param name="targetUserId">The unique identifier of the user who may be followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if a follow relationship exists from <paramref name="loggedInUserId"/> to
        /// <paramref name="targetUserId"/>; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> IsFollowingAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken);

        /// <summary>
        /// Creates a follow relationship from the signed-in user to the target user if it does not already exist.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user initiating the follow.</param>
        /// <param name="targetUserId">The unique identifier of the user being followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if a new follow row was inserted; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> FollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellation);

        /// <summary>
        /// Removes an existing follow relationship from the signed-in user to the target user.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user unfollowing.</param>
        /// <param name="targetUserId">The unique identifier of the user being unfollowed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if the follow relationship was removed; otherwise, <see langword="false"/>.
        /// </returns>
        public Task<bool> UnfollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves <see cref="UserSummary"/> objects for the specified active user IDs.
        /// </summary>
        /// <param name="userIds">The list of user IDs to look up.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A list of matching non-deleted <see cref="UserSummary"/> items.</returns>
        public Task<List<UserSummary>> GetSummariesByIdsAsync(List<int> userIds, CancellationToken cancellationToken);

        /// <summary>
        /// Searches active users (students and partners) by a search keyword and returns a paginated result.
        /// </summary>
        /// <param name="options">Pagination options specifying the desired page number and page size.</param>
        /// <param name="searchword">The keyword matched against organization name, first name, last name, or full name.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation of the asynchronous operation.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing matching <see cref="UserSummary"/> items
        /// for the current page, along with total count and pagination status.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
        public Task<GenericPaginatedResult<UserSummary>> SearchUsersAsync(PaginationOptions paginationOptions, string searchWord, CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves a summary view of a single active user by their unique identifier,
        /// including display name and profile image metadata.
        /// </summary>
        /// <param name="id">The unique identifier of the user to retrieve.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="UserSummary"/> for the matching active user, or <see langword="null"/>
        /// if no active user exists with the specified identifier.
        /// </returns>
        public Task<UserSummary?> GetSummaryByIdAsync(int id, CancellationToken cancellationToken = default);
    }
}
