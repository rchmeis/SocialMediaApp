using System;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaAppLibrary.Services;

/// <summary>
/// Provides business logic for creating, reading, updating and deleting comments.
/// </summary>
public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    
    /// <summary>
    /// Initializes a new instance of the <see cref="CommentService"/> class.
    /// </summary>
    /// <param name="commentRepository">Repository used to access comment data.</param>
    public CommentService(ICommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    /// <summary>
    /// Creates a new comment.
    /// </summary>
    /// <param name="entity">The comment to create, including author, post and content.</param>
    /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
    /// <returns>The created comment with its assigned ID and creation timestamp.</returns>
    public Task<Comment> CreateAsync(Comment entity, CancellationToken cancellationToken)
    {
        return _commentRepository.WriteAsync(entity, cancellationToken);
    }

    /// <summary>
    /// Reads a paginated list of non-deleted comments for a specific post.
    /// </summary>
    /// <param name="postId">The identifier of the post whose comments should be read.</param>
    /// <param name="paginationOptions">The page number and page size to use.</param>
    /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
    /// <returns>A paginated result containing the comments for the requested page.</returns>

    public Task<GenericPaginatedResult<Comment>> ReadPostCommentsAsync(int postId, PaginationOptions paginationOptions, CancellationToken cancellationToken)
    {
        return _commentRepository.ReadPostCommentsAsync(postId, paginationOptions, cancellationToken);
    }

    /// <summary>
    /// Updates the content of an existing comment and sets its updated timestamp.
    /// </summary>
    /// <param name="entity">The comment with its new content. Its ID identifies the comment to update.</param>
    /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
    /// <returns>The updated comment.</returns>
    public Task<Comment> UpdateAsync(Comment entity, CancellationToken cancellationToken)
    {
        return _commentRepository.UpdateAsync(entity, cancellationToken);
    }

    /// <summary>
    /// Reads a single comment by its identifier.
    /// </summary>
    /// <param name="id">The identifier of the comment to read.</param>
    /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
    /// <returns>The comment if found; otherwise <c>null</c>. Only the author's and post's IDs are populated.</returns>
    public Task<Comment?> ReadByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _commentRepository.ReadByIdAsync(id, cancellationToken);
    }

    /// <summary>
    /// Soft-deletes a comment by setting its deleted timestamp. The comment remains in the database
    /// but is no longer shown in the post's comments.
    /// </summary>
    /// <param name="id">The identifier of the comment to delete.</param>
    /// <param name="cancellationToken">Token used to cancel asynchronous operations.</param>
    /// <returns><c>null</c>; the deleted comment is not returned.</returns>

    public Task<Comment> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        return _commentRepository.DeleteAsync(id, cancellationToken);
    }

    public Task LikeCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        return _commentRepository.LikeCommentAsync(key, cancellationToken);
    }

    public Task UnlikeCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        return _commentRepository.UnlikeCommentAsync(key, cancellationToken);
    }

    public Task<bool> IsLikedCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        return _commentRepository.IsLikedCommentAsync(key, cancellationToken);
    }
}
