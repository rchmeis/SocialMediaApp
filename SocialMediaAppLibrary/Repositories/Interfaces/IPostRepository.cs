using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public interface IPostRepository : ICrud<Post, int>
    {
        /// <summary>
        /// Retrieves the subset of specified post identifiers that the given user has liked.
        /// </summary>
        /// <param name="userId">The unique identifier of the user whose likes are queried.</param>
        /// <param name="postIds">The candidate post identifiers to check for likes. Duplicates and null values are handled safely; an empty or null list returns an empty set without querying the database.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests during connection and query execution.</param>
        /// <returns>
        /// A <see cref="HashSet{T}"/> containing the post IDs from <paramref name="postIds"/> that <paramref name="userId"/> has liked.
        /// </returns>
        public Task<HashSet<int>> GetLikedPostIdsAsync(int userId, List<int> postIds, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadNewestFeedAsync(PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadFollowingFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadRecommendedFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadFeedByIdAsync(int id, PaginationOptions paginationOptions, CancellationToken cancellation);
    }
}
