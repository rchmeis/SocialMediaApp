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
