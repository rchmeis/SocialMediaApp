using System;
using System.Data.Common;
using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;

namespace SocialMediaAppLibrary.Repositories;

public class CommentRepository : ICommentRepository
{
    private readonly IDbConnect _dbConnect;

    public CommentRepository(IDbConnect dbConnect)
    {
        _dbConnect = dbConnect;
    }

    public Task<Comment> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<List<Comment>> ReadAllAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<Comment?> ReadByIdAsync(int id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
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

        WHERE c.post_id = @post_id

        ORDER BY c.created_at ASC

        LIMIT @page_size_plus_one OFFSET @offset;
        """;

        const string countSql =
        """
        SELECT COUNT(*) AS total_count
        FROM comments c
        WHERE c.post_id = @post_id;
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
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal)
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
}
