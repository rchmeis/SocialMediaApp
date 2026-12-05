using System;

namespace SocialMediaAppLibrary.Models;

/// <summary>
/// Represents a composite key for the <c>user_likes_comment</c> table, consisting of the user ID and the comment ID.
/// </summary>
public sealed record CommentLike
{
    /// <summary>
    /// Gets the ID of the user who liked the comment.
    /// </summary>
    public int UserId { get; init; }

    /// <summary>
    /// Gets the ID of the comment that was liked.
    /// </summary>
    public int CommentId { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentLike"/> record.
    /// </summary>
    public CommentLike() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentLike"/> record with the specified user ID and comment ID.
    /// </summary>
    /// <param name="userId">The ID of the user who liked the comment.</param>
    /// <param name="commentId">The ID of the comment that was liked.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="userId"/> or <paramref name="commentId"/> is negative.</exception>
    public CommentLike(int userId, int commentId)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(userId, nameof(userId));
        ArgumentOutOfRangeException.ThrowIfNegative(commentId, nameof(commentId));

        UserId = userId;
        CommentId = commentId;
    }

    public override string ToString()
    {
        return $"UserId: {UserId}, CommentId: {CommentId}";
    }
}