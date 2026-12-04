using System;
using System.Data.Common;
using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;

namespace SocialMediaAppLibrary.Repositories;

/// <summary>
/// Provides data access for comments using a MySQL database.
/// </summary>
public class CommentRepository : ICommentRepository 
{
    private readonly IDbConnect _dbConnect;

    public CommentRepository(IDbConnect dbConnect)
    {
        _dbConnect = dbConnect;
    }

    /// <summary>
    /// Soft-deletes a comment by setting its <c>deleted_at</c> timestamp to the current time.
    /// The row remains in the database but is excluded from comment listings.
    /// </summary>
    /// <param name="id">The identifier of the comment to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>null</c>; the deleted comment is not returned.</returns>
    /// <exception cref="Exception">Thrown if the comment could not be deleted.</exception>
    public async Task<Comment> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               UPDATE comments
                               SET deleted_at = @deleted_at
                               WHERE comment_id = @comment_id
                               """;
            
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("deleted_at", DateTime.Now);
            command.Parameters.AddWithValue("comment_id", id);

            await command.ExecuteNonQueryAsync(cancellationToken);

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw new Exception("Couldn't delete comment", ex);
        }
    }

    
    public Task<List<Comment>> ReadAllAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Reads a single comment by its identifier, including soft-deleted comments.
    /// Only the IDs of the author and post are populated.
    /// </summary>
    /// <param name="id">The identifier of the comment to read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The comment if found; otherwise <c>null</c>.</returns>
    /// <exception cref="Exception">Thrown if the comment could not be read.</exception>
    public async Task<Comment?> ReadByIdAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               SELECT 
                               comment_id, author_id, post_id, content, created_at, updated_at, deleted_at
                               FROM comments
                               WHERE comment_id = @comment_id
                               """;
            
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("comment_id", id);

            await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            if (await reader.ReadAsync(cancellationToken))
            {
                Comment comment = new Comment();
                Post post = new Post();
                post.Id = reader.GetInt32(reader.GetOrdinal("post_id"));

                comment.Id = reader.GetInt32(reader.GetOrdinal("comment_id"));
                comment.Author = new UserSummary();
                comment.Author.Id = reader.GetInt32(reader.GetOrdinal("author_id"));
                comment.Post = post;
                comment.Content = reader.GetString(reader.GetOrdinal("content"));
                comment.CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"));

                if (reader.IsDBNull(reader.GetOrdinal("updated_at")))
                {
                    comment.UpdatedAt = null;
                }
                else
                {
                    comment.UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"));
                }

                if (reader.IsDBNull(reader.GetOrdinal("deleted_at")))
                {
                    comment.DeletedAt = null;
                }
                else
                {
                    comment.DeletedAt = reader.GetDateTime(reader.GetOrdinal("deleted_at"));
                }

                return comment;
            }
            else
            {
                return null;
            }
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't read comment by id", ex);
        }
    }

    /// <summary>
    /// Updates a comment's content and sets its <c>updated_at</c> timestamp to the current time.
    /// </summary>
    /// <param name="entity">The comment containing the ID to update and the new content.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The same comment that was passed in.</returns>
    /// <exception cref="Exception">Thrown if the comment could not be updated.</exception>
    public async Task<Comment> UpdateAsync(Comment entity, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               UPDATE comments
                               SET content = @content, updated_at = @updated_at
                               WHERE comment_id = @comment_id
                               """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("content", entity.Content);
            command.Parameters.AddWithValue("updated_at", DateTime.Now);
            command.Parameters.AddWithValue("comment_id", entity.Id);

            await command.ExecuteNonQueryAsync(cancellationToken);

            return entity;
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't update comment", ex);
        }
    }

    public async Task<GenericPaginatedResult<Comment>> ReadPostCommentsAsync(int postId, PaginationOptions paginationOptions, CancellationToken cancellationToken)
    {
        const string sql =
        """
        SELECT
            c.comment_id,
            c.author_id,
            c.post_id,
            c.content,
            c.created_at,
            c.updated_at,
        
        (
            SELECT COUNT(*)
            FROM user_likes_comment ulc
            WHERE ulc.comment_id = c.comment_id
        ) AS likes_count,

            u.user_id,
            CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

            user_image.image_id AS profile_image_id,
            user_image.file_name AS profile_image_file_name,
            user_image.alt_text AS profile_image_alt_text,
            user_image.height AS profile_image_height,
            user_image.width AS profile_image_width

        FROM comments c

        LEFT JOIN users u ON c.author_id = u.user_id

        LEFT JOIN students s ON u.user_id = s.user_id

        LEFT JOIN images user_image ON u.image_id = user_image.image_id

        WHERE c.post_id = @post_id AND c.deleted_at IS NULL

        ORDER BY c.created_at ASC

        LIMIT @page_size_plus_one OFFSET @offset;
        """;

        const string countSql =
        """
        SELECT COUNT(*) AS total_count
        FROM comments c
        WHERE c.post_id = @post_id AND c.deleted_at IS NULL
        """;

        await using MySqlConnection connection = await _dbConnect.ConnectAsync();

        // Get the total count of comments for pagination purposes
        await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);
        countCommand.Parameters.AddWithValue("@post_id", postId);
        int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

        await using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@post_id", postId);
        // One extra comment is fetched to determine if there are more comments beyond the current page
        command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
        command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);

        List<Comment> comments = new List<Comment>();
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        // Cache column ordinals
        int commentIdOrdinal = reader.GetOrdinal("comment_id");
        int userIdOrdinal = reader.GetOrdinal("user_id");
        int postIdOrdinal = reader.GetOrdinal("post_id");
        int displayNameOrdinal = reader.GetOrdinal("display_name");
        int contentOrdinal = reader.GetOrdinal("content");
        int createdAtOrdinal = reader.GetOrdinal("created_at");
        int updatedAtOrdinal = reader.GetOrdinal("updated_at");
        int likesCountOrdinal = reader.GetOrdinal("likes_count");

        int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
        int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
        int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
        int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
        int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

        while (await reader.ReadAsync(cancellationToken))
        {
            // Populate the author's profile image if one exists
            Image? profileImage = null;

            if (!reader.IsDBNull(profileImageIdOrdinal))
            {
                profileImage = new Image
                {
                    Id = reader.GetInt32(profileImageIdOrdinal),
                    FileName = reader.GetString(profileImageFileNameOrdinal),
                    AltText = reader.IsDBNull(profileImageAltTextOrdinal) ? string.Empty : reader.GetString(profileImageAltTextOrdinal),
                    Height = reader.GetInt32(profileImageHeightOrdinal),
                    Width = reader.GetInt32(profileImageWidthOrdinal)
                };
            }

            // Populate the author's details
            UserSummary author = new UserSummary
            {
                Id = reader.GetInt32(userIdOrdinal),
                DisplayName = reader.GetString(displayNameOrdinal),
                ProfileImage = profileImage
            };

            // Populate the comment details
            Comment comment = new Comment
            {
                Id = reader.GetInt32(commentIdOrdinal),
                Author = author,
                Post = new Post { Id = reader.GetInt32(postIdOrdinal) },
                Content = reader.GetString(contentOrdinal),
                CreatedAt = reader.GetDateTime(createdAtOrdinal),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                LikesCount = Convert.ToInt32(reader.GetValue(likesCountOrdinal))
            };
            comments.Add(comment);
        }

        // Determine whether another page exists
        bool hasMore = comments.Count > paginationOptions.PageSize;

        // Remove the extra post if one was fetched
        if (hasMore)
        {
            comments.RemoveAt(comments.Count - 1);
        }

        return new GenericPaginatedResult<Comment>
        {
            Items = comments,
            HasMore = hasMore,
            TotalCount = totalCount,
            PageNumber = paginationOptions.PageNumber,
            PageSize = paginationOptions.PageSize
        };
    }

    public Task<Comment> UpdateAsync(int id, Comment entity, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Writes a new comment to the database and returns the created comment with its assigned ID and creation timestamp.
    /// </summary>
    /// <param name="comment">The comment to write.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The created comment with its assigned ID and creation timestamp.</returns>
    public async Task<Comment> WriteAsync(Comment comment, CancellationToken cancellationToken)
    {
        const string sql =
        """
        INSERT INTO comments (author_id, post_id, content)
        VALUES (@author_id, @post_id, @content);

        SELECT comment_id, created_at
        FROM comments
        WHERE comment_id = LAST_INSERT_ID();
        """;

        await using MySqlConnection connection = await _dbConnect.ConnectAsync();

        await using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@author_id", comment.Author.Id);
        command.Parameters.AddWithValue("@post_id", comment.Post.Id);
        command.Parameters.AddWithValue("@content", comment.Content);
        
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
        {
            comment.Id = reader.GetInt32(reader.GetOrdinal("comment_id"));
            comment.CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"));
        }

        return comment;
    }

    /// <summary>
    /// Adds a like to the specified comment by the specified user.
    /// </summary>
    /// <param name="key">The user and comment composite key.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="Exception">Thrown when the like could not be added, for example if the user has already liked the comment.</exception>
    public async Task LikeCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               INSERT INTO user_likes_comment (user_id, comment_id, created_at) 
                               VALUES (@user_id, @comment_id, @created_at)
                               """;
            
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("user_id", key.UserId);
            command.Parameters.AddWithValue("comment_id", key.CommentId);
            command.Parameters.AddWithValue("created_at", DateTime.Now);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't like comment", ex);
        }
    }

    /// <summary>
    /// Removes a like from the specified comment by the specified user.
    /// </summary>
    /// <param name="key">The user and comment composite key.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="Exception">Thrown when the like could not be removed.</exception>
    public async Task UnlikeCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               DELETE FROM user_likes_comment
                               WHERE user_id = @user_id AND comment_id = @comment_id
                               """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("user_id", key.UserId);
            command.Parameters.AddWithValue("comment_id", key.CommentId);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't unlike comment", ex);
        }
    }

    /// <summary>
    /// Checks if a user has liked a specific comment.
    /// </summary>
    /// <param name="key">The user and comment composite key.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><c>true</c> if the user has liked the comment; otherwise, <c>false</c>.</returns>
    /// <exception cref="Exception">Thrown when the like status could not be checked.</exception>
    public async Task<bool> IsLikedCommentAsync(CommentLike key, CancellationToken cancellationToken)
    {
        try
        {
            const string sql = """
                               SELECT COUNT(*) FROM user_likes_comment
                               WHERE user_id = @user_id AND comment_id = @comment_id
                               """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("user_id", key.UserId);
            command.Parameters.AddWithValue("comment_id", key.CommentId);
            
            object result = await command.ExecuteScalarAsync(cancellationToken);

            if (Convert.ToInt32(result) > 0)
            {
                return true;
            }
            
            // else
            return false;
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't check if comment was liked", ex);
        }
    }
}
