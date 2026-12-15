using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;
using ImageSharp = SixLabors.ImageSharp;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace SocialMediaAppLibrary.Services
{
    public class PostService : IPostService
    {
        private readonly IPostRepository _postRepository;

        private readonly IImageService _imageService;

        public PostService(IPostRepository postRepository, IImageService imageService)
        {
            _postRepository = postRepository;
            _imageService = imageService;
        }

        /// <summary>
        /// Retrieves the subset of specified post identifiers that the given user has liked.
        /// </summary>
        /// <param name="userId">The unique identifier of the user whose likes are queried.</param>
        /// <param name="postIds">The candidate post identifiers to check for likes. Duplicates and null values are handled safely; an empty or null list returns an empty set without querying the database.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests during connection and query execution.</param>
        /// <returns>
        /// A <see cref="HashSet{T}"/> containing the post IDs from <paramref name="postIds"/> that <paramref name="userId"/> has liked.
        /// </returns>
        public async Task<HashSet<int>> GetLikedPostIdsAsync(int userId, List<int> postIds, CancellationToken cancellationToken)
        {
            return await _postRepository.GetLikedPostIdsAsync(userId, postIds, cancellationToken);
        }

        /// <summary>
        /// Creates a new post and processes the associated image files, optimizing them and adding them to the post's Images collection.
        /// </summary>
        /// <param name="post">The post to create.</param>
        /// <param name="formFiles">The image files to process.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The created post.</returns>
        public async Task<Post> CreateAsync(Post post, List<IFormFile> formFiles, CancellationToken cancellationToken)
        {
            // Process each image file, optimize it, and add it to the post's Images collection
            foreach (IFormFile formFile in formFiles)
            {
                Image optimizedImage = await _imageService.OptimizeImageAsync(formFile);
                optimizedImage.AltText = optimizedImage.FileName; // Hack: Set AltText to the file name, as we don't have a separate alt text input
                post.Images.Add(optimizedImage);
            }

            return await _postRepository.WriteAsync(post, cancellationToken);
        }


        /// <summary>
        /// Soft-deletes a post by setting its <c>deleted_at</c> timestamp and returns the updated post with author details.
        /// </summary>
        /// <param name="id">The identifier of the post to soft-delete.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>The updated <see cref="Post"/> record with a populated <see cref="UserSummary"/> author, or <c>null</c> if no active post with the specified ID exists.</returns>
        public async Task<Post> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            return await _postRepository.DeleteAsync(id, cancellationToken);
        }

        /// <summary>
        /// Retrieves a paginated feed of posts for the specified user.
        /// </summary>
        /// <param name="id">The identifier of the user whose post feed is being requested.</param>
        /// <param name="queryOptions">The pagination parameters specifying page number and page size.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the posts for the requested page and pagination metadata.
        /// </returns>
        public Task<GenericPaginatedResult<Post>> GetFeedByIdAsync(int id, PaginationOptions queryOptions, CancellationToken cancellationToken)
        {
            return _postRepository.ReadFeedByIdAsync(id, queryOptions, cancellationToken);
        }

        /// <summary>
        /// Retrieves a list of posts for the news feed, paginated based on the provided query options.
        /// The method fetches posts along with their associated author and images, ordered by creation date.
        /// </summary>
        /// <param name="paginationOptions">The pagination options</param>
        /// <param name="filterOptions">The filter options</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> GetNewestFeedAsync(PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            return await _postRepository.ReadNewestFeedAsync(paginationOptions, filterOptions, cancellationToken);
        }

        /// <summary>
        /// Retrieves a list of posts from users that the specified user is following, paginated based on the provided query options.
        /// The method fetches posts along with their associated author and images, ordered by creation date.
        /// </summary>
        /// <param name="currentUserId">The identifier of the current user.</param>
        /// <param name="paginationOptions">The pagination parameters specifying page number and page size.</param>
        /// <param name="filterOptions">The filter options</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> GetFollowingFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            return await _postRepository.ReadFollowingFeedAsync(currentUserId, paginationOptions, filterOptions, cancellationToken);
        }

        /// <summary>
        /// Retrieves a list of recommended posts for the specified user, paginated based on the provided query options.
        /// The method fetches posts along with their associated author and images, ordered by relevance score.
        /// </summary>
        /// <param name="currentUserId">The identifier of the current user.</param>
        /// <param name="paginationOptions">The pagination parameters specifying page number and page size.</param>
        /// <param name="filterOptions">The filter options</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the recommended posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> GetRecommendedFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            GenericPaginatedResult<Post> recommendedPosts = await _postRepository.ReadRecommendedFeedAsync(currentUserId, paginationOptions, filterOptions, cancellationToken);

            // If there are less than 10 recommended posts and we are on the first page, fetch the newest posts to fill the feed
            if (recommendedPosts.Items.Count < 10 && recommendedPosts.PageNumber == 1)
            {
                GenericPaginatedResult<Post> newestPosts = await _postRepository.ReadNewestFeedAsync(paginationOptions, filterOptions, cancellationToken);
                
                // Add the newest posts to the recommended posts, ensuring no duplicates
                recommendedPosts.Items.AddRange(newestPosts.Items.Where(post => !recommendedPosts.Items.Any(p => p.Id == post.Id)));
            }

            return recommendedPosts;
        }

        public List<Post> ReadAll()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a post by its unique identifier from the database, including its associated author and images.
        /// </summary>
        /// <param name="id">The unique identifier of the post to retrieve.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The retrieved post, or null if not found.</returns>
        public async Task<Post?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _postRepository.ReadByIdAsync(id, cancellationToken);
        }

        
        /// <summary>
        /// Updates an existing post's title and content, and saves any new images attached to it.
        /// </summary>
        /// <remarks>
        /// Images in <see cref="Post.Images"/> with an <see cref="Image.Id"/> of 0 are treated as new and inserted;
        /// existing images are left unchanged. Image files must be optimized before calling this method.
        /// </remarks>
        /// <param name="id">The unique identifier of the post to update.</param>
        /// <param name="post">The post containing the updated title, content and images.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The updated post, with ids assigned to the newly saved images.</returns>
        public async Task<Post> UpdateAsync(int id, Post post, CancellationToken cancellationToken)
        {
            return await _postRepository.UpdateAsync(id, post, cancellationToken);
        }
    }
}
