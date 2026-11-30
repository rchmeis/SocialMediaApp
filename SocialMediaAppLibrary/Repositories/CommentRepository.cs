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
