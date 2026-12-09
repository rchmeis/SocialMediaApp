using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public interface IPostRepository : ICrud<Post, int>
    {
        public Task<HashSet<int>> GetLikedPostIdsAsync(int userId, List<int> postIds, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadNewestFeedAsync(PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadFollowingFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadRecommendedFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken);
        public Task<GenericPaginatedResult<Post>> ReadFeedByIdAsync(int id, PaginationOptions paginationOptions, CancellationToken cancellation);
    }
}
