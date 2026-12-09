using Microsoft.AspNetCore.Http;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface IPostService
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
        public Task<Post> CreateAsync(Post entity, List<IFormFile> formFiles, CancellationToken cancellationToken);
        public Task<Post> UpdateAsync(int id, Post entity, CancellationToken cancellationToken);
        public Task<Post> DeleteAsync(int id, CancellationToken cancellationToken);
        public Task<Post?> ReadByIdAsync(int id, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> GetNewestFeedAsync(PaginationOptions queryOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> GetFollowingFeedAsync(int currentUserId, PaginationOptions queryOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> GetRecommendedFeedAsync(int currentUserId, PaginationOptions queryOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> GetFeedByIdAsync(int id, PaginationOptions queryOptions, CancellationToken cancellationToken);
    }
}
