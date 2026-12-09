using SocialMediaAppLibrary.Database;
using System;
using System.Collections.Generic;
using System.Text;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using MySql.Data.MySqlClient;
using System.Data.Common;

namespace SocialMediaAppLibrary.Repositories
{
    public class PostRepository : IPostRepository
    {

        private readonly IDbConnect _dbConnect;

        public PostRepository(IDbConnect dbConnect)
        {
            _dbConnect = dbConnect;
        }

        /// <summary>
        /// Soft-deletes a post by setting its <c>deleted_at</c> timestamp and returns the updated post with author details.
        /// </summary>
        /// <param name="id">The identifier of the post to soft-delete.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>The updated <see cref="Post"/> record with a populated <see cref="UserSummary"/> author, or <c>null</c> if no active post with the specified ID exists.</returns>
        public async Task<Post?> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            const string updateSql = """
                    UPDATE posts
                    SET deleted_at = CURRENT_TIMESTAMP(6),
                        updated_at = CURRENT_TIMESTAMP(6)
                    WHERE post_id = @postId
                      AND deleted_at IS NULL;
                    """;

            const string selectSql = """
                    SELECT
                        p.post_id,
                        p.author_id,
                        p.title,
                        p.content,
                        p.created_at,
                        p.updated_at,
                        p.deleted_at,

                        u.user_id,
                        CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                        user_image.image_id AS profile_image_id,
                        user_image.file_name AS profile_image_file_name,
                        user_image.alt_text AS profile_image_alt_text,
                        user_image.height AS profile_image_height,
                        user_image.width AS profile_image_width
                    FROM posts p
                    LEFT JOIN users u ON p.author_id = u.user_id
                    LEFT JOIN students s ON u.user_id = s.user_id
                    LEFT JOIN images user_image ON u.image_id = user_image.image_id
                    WHERE p.post_id = @postId;
                    """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand updateCommand = new MySqlCommand(updateSql, connection);
            updateCommand.Parameters.AddWithValue("@postId", id);
            int rowsAffected = await updateCommand.ExecuteNonQueryAsync(cancellationToken);

            if (rowsAffected == 0)
            {
                return null;
            }

            await using MySqlCommand selectCommand = new MySqlCommand(selectSql, connection);
            selectCommand.Parameters.AddWithValue("@postId", id);

            await using DbDataReader reader = await selectCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            int postIdOrdinal = reader.GetOrdinal("post_id");
            int authorIdOrdinal = reader.GetOrdinal("author_id");
            int titleOrdinal = reader.GetOrdinal("title");
            int contentOrdinal = reader.GetOrdinal("content");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
            int updatedAtOrdinal = reader.GetOrdinal("updated_at");
            int deletedAtOrdinal = reader.GetOrdinal("deleted_at");

            int userIdOrdinal = reader.GetOrdinal("user_id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");

            int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
            int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
            int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
            int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
            int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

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

            int authorId = reader.IsDBNull(userIdOrdinal) ? reader.GetInt32(authorIdOrdinal) : reader.GetInt32(userIdOrdinal);
            string displayName = reader.IsDBNull(displayNameOrdinal) ? string.Empty : reader.GetString(displayNameOrdinal);

            UserSummary author = new UserSummary
            {
                Id = authorId,
                DisplayName = displayName,
                ProfileImage = profileImage
            };

            return new Post
            {
                Id = reader.GetInt32(postIdOrdinal),
                Author = author,
                Title = reader.IsDBNull(titleOrdinal) ? null : reader.GetString(titleOrdinal),
                Content = reader.GetString(contentOrdinal),
                CreatedAt = reader.GetDateTime(createdAtOrdinal),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                DeletedAt = reader.IsDBNull(deletedAtOrdinal) ? null : reader.GetDateTime(deletedAtOrdinal)
            };
        }

        public Task<List<Post>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a post by its unique identifier from the database, including its associated author and images.
        /// </summary>
        /// <param name="id">The unique identifier of the post to retrieve.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>The retrieved post, or null if not found.</returns>
        public async Task<Post?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            const string sql = """
            SELECT
                p.post_id,
                p.author_id,
                p.title,
                p.content,
                p.created_at,
                p.updated_at,

                (                                                            -- Get the count of likes for the post
                    SELECT COUNT(*)
                    FROM user_likes_post ulp
                    WHERE ulp.post_id = p.post_id
                ) AS likes_count,

                (                                                            -- Get the count of comments for the post
                    SELECT COUNT(*)
                    FROM comments c
                    WHERE c.post_id = p.post_id AND c.deleted_at IS NULL
                ) AS comments_count,

                u.user_id,
                CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                user_image.image_id   AS profile_image_id,
                user_image.file_name  AS profile_image_file_name,
                user_image.alt_text   AS profile_image_alt_text,
                user_image.height     AS profile_image_height,
                user_image.width      AS profile_image_width,

                i.image_id   AS post_image_id,
                i.file_name  AS post_image_file_name,
                i.alt_text   AS post_image_alt_text,
                i.height     AS post_image_height,
                i.width      AS post_image_width,
                i.file_size  AS post_image_file_size,
                i.created_at AS post_image_created_at

            FROM posts p

            LEFT JOIN post_images pi ON p.post_id = pi.post_id               -- Join the post_images junction table to get the associated images for the post

            LEFT JOIN images i ON pi.image_id = i.image_id                   -- Join the images table to get the details of each image associated with the post

            LEFT JOIN users u ON p.author_id = u.user_id                     -- Join the users table to get the author details for the post

            LEFT JOIN students AS s ON u.user_id = s.user_id                 -- Join the students table to get the display name of the author

            LEFT JOIN images user_image ON u.image_id = user_image.image_id  -- Join the images table to get the profile image of the author

            WHERE p.post_id = @post_id AND p.deleted_at IS NULL;
            """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync();
            await using MySqlCommand command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@post_id", id);

            await using DbDataReader reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            // Cache column ordinals
            int postIdOrdinal = reader.GetOrdinal("post_id");
            int userIdOrdinal = reader.GetOrdinal("user_id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int titleOrdinal = reader.GetOrdinal("title");
            int contentOrdinal = reader.GetOrdinal("content");
            int likesCountOrdinal = reader.GetOrdinal("likes_count");
            int commentsCountOrdinal = reader.GetOrdinal("comments_count");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
            int updatedAtOrdinal = reader.GetOrdinal("updated_at");

            int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
            int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
            int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
            int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
            int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

            int postImageIdOrdinal = reader.GetOrdinal("post_image_id");
            int postImageFileNameOrdinal = reader.GetOrdinal("post_image_file_name");
            int postImageAltTextOrdinal = reader.GetOrdinal("post_image_alt_text");
            int postImageHeightOrdinal = reader.GetOrdinal("post_image_height");
            int postImageWidthOrdinal = reader.GetOrdinal("post_image_width");
            int postImageFileSizeOrdinal = reader.GetOrdinal("post_image_file_size");
            int postImageCreatedAtOrdinal = reader.GetOrdinal("post_image_created_at");

            // Populate the author's profile image if one exists
            Image? profileImage = null;
            if (!reader.IsDBNull(profileImageIdOrdinal))
            {
                profileImage = new Image
                {
                    Id = reader.GetInt32(profileImageIdOrdinal),
                    FileName = reader.GetString(profileImageFileNameOrdinal),
                    AltText = reader.GetString(profileImageAltTextOrdinal),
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

            // Populate the post's details
            Post post = new Post
            {
                Id = reader.GetInt32(postIdOrdinal),
                Author = author,
                Title = reader.IsDBNull(titleOrdinal) ? null : reader.GetString(titleOrdinal),
                Content = reader.GetString(contentOrdinal),
                LikesCount = Convert.ToInt32(reader.GetValue(likesCountOrdinal)),
                CommentsCount = Convert.ToInt32(reader.GetValue(commentsCountOrdinal)),
                CreatedAt = reader.GetDateTime(createdAtOrdinal),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                Images = new List<Image>()
            };

            // Populate the post's associated images
            List<Image> postImages = new List<Image>();
            do
            {
                if (!reader.IsDBNull(postImageIdOrdinal))
                {
                    Image postImage = new Image
                    {
                        Id = reader.GetInt32(postImageIdOrdinal),
                        FileName = reader.GetString(postImageFileNameOrdinal),
                        AltText = reader.GetString(postImageAltTextOrdinal),
                        Height = reader.GetInt32(postImageHeightOrdinal),
                        Width = reader.GetInt32(postImageWidthOrdinal),
                        FileSize = reader.GetInt32(postImageFileSizeOrdinal),
                        CreatedAt = reader.GetDateTime(postImageCreatedAtOrdinal)
                    };

                    post.Images.Add(postImage);
                }

            } while (await reader.ReadAsync(cancellationToken));

            return post;
        }

        /// <summary>
        /// Updates a post's title, content and <c>updated_at</c> timestamp, and inserts any new images
        /// linked to the post. All changes run in a single transaction, so either everything is saved or nothing is.
        /// </summary>
        /// <remarks>
        /// Only images with an <see cref="Image.Id"/> of 0 are inserted; existing images are left unchanged.
        /// Each new image is saved to the <c>images</c> table and linked to the post through <c>post_images</c>.
        /// Removing images is handled separately by <c>ImageRepository.DeleteAsync</c>.
        /// </remarks>
        /// <param name="id">The unique identifier of the post to update.</param>
        /// <param name="entity">The post containing the updated title, content and images.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The updated post, with ids assigned to the newly inserted images.</returns>
        /// <exception cref="Exception">Thrown when the post could not be updated. No changes are saved.</exception>
        public async Task<Post> UpdateAsync(int id, Post entity, CancellationToken cancellationToken)
        {
            string sqlPosts = """
                              UPDATE posts
                              SET 
                              title = @title,
                              content = @content,
                              updated_at = @updated_at
                              WHERE post_id = @post_id
                              """;
            
            await using MySqlConnection connection = await _dbConnect.ConnectAsync();
            
            await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

            try
            {
                // Step 1: update post table
                await using MySqlCommand cmdPosts = new MySqlCommand(sqlPosts, connection, transaction);

                cmdPosts.Parameters.AddWithValue("title", entity.Title);
                cmdPosts.Parameters.AddWithValue("content", entity.Content);
                cmdPosts.Parameters.AddWithValue("updated_at", DateTime.Now);
                cmdPosts.Parameters.AddWithValue("post_id", entity.Id);

                await cmdPosts.ExecuteNonQueryAsync(cancellationToken);

                // Step 2: Udate images 
                foreach (Image image in entity.Images.Where(i => i.Id == 0))
                {
                    // Insert the image itself
                    const string sqlImages = """
                                             INSERT INTO images (file_name, alt_text, image_data, height, width, file_size)
                                             VALUES (@file_name, @alt_text, @image_data, @height, @width, @file_size);
                                             """;

                    await using MySqlCommand cmdImages = new MySqlCommand(sqlImages, connection, transaction);
                    cmdImages.Parameters.AddWithValue("@file_name", image.FileName);
                    cmdImages.Parameters.AddWithValue("@alt_text", image.AltText);
                    cmdImages.Parameters.AddWithValue("@image_data", image.ImageData);
                    cmdImages.Parameters.AddWithValue("@height", image.Height);
                    cmdImages.Parameters.AddWithValue("@width", image.Width);
                    cmdImages.Parameters.AddWithValue("@file_size", image.FileSize);

                    await cmdImages.ExecuteNonQueryAsync(cancellationToken);
                    image.Id = (int)cmdImages.LastInsertedId;

                    // Link it to the post
                    const string sqlPostImages = """
                                                 INSERT INTO post_images (post_id, image_id)
                                                 VALUES (@post_id, @image_id);
                                                 """;

                    await using MySqlCommand cmdPostImages = new MySqlCommand(sqlPostImages, connection, transaction);
                    cmdPostImages.Parameters.AddWithValue("@post_id", entity.Id);
                    cmdPostImages.Parameters.AddWithValue("@image_id", image.Id);
                    await cmdPostImages.ExecuteNonQueryAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't update Post", ex);
            }

            return entity;
        }

        /// <summary>
        /// Saves a post along with its associated images to the database and returns the saved post with its generated ID and creation timestamp.
        /// </summary>
        /// <param name="post">The post to save.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The saved post with its generated ID and creation timestamp.</returns>
        public async Task<Post> WriteAsync(Post post, CancellationToken cancellationToken)
        {
            const string sql = """
            INSERT INTO posts (author_id, title, content)
            VALUES (@author_id, @title, @content);

            SELECT post_id, created_at
            FROM posts
            WHERE post_id = LAST_INSERT_ID();
            """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

            try
            {
                // Step 1: Insert the post into the database
                await using MySqlCommand command = new MySqlCommand(sql, connection, transaction);

                command.Parameters.AddWithValue("@author_id", post.Author.Id);
                command.Parameters.AddWithValue("@title", post.Title);
                command.Parameters.AddWithValue("@content", post.Content);

                await using DbDataReader reader1 = await command.ExecuteReaderAsync();
    
                // Check if the reader has rows before reading
                if (!await reader1.ReadAsync())
                {
                    throw new Exception("Dit opslag kunne ikke gemmes, prøv igen!");
                }

                // Populate with values generated by the database (post_id and created_at)
                post.Id = reader1.GetInt32(reader1.GetOrdinal("post_id"));
                post.CreatedAt = reader1.GetDateTime(reader1.GetOrdinal("created_at"));

                await reader1.CloseAsync();

                foreach (Image image in post.Images)
                {
                    // Step 2: Insert each associated image into the database and link them to the post
                    const string sql2 = """
                    INSERT INTO images (file_name, alt_text, image_data, height, width, file_size)
                    VALUES (@file_name, @alt_text, @image_data, @height, @width, @file_size);
                    
                    SELECT image_id, created_at
                    FROM images
                    WHERE image_id = LAST_INSERT_ID();
                    """;

                    await using MySqlCommand command2 = new MySqlCommand(sql2, connection, transaction);

                    command2.Parameters.AddWithValue("@file_name", image.FileName);
                    command2.Parameters.AddWithValue("@alt_text", image.AltText);
                    command2.Parameters.AddWithValue("@image_data", image.ImageData);
                    command2.Parameters.AddWithValue("@height", image.Height);
                    command2.Parameters.AddWithValue("@width", image.Width);
                    command2.Parameters.AddWithValue("@file_size", image.FileSize);

                    await using DbDataReader reader2 = await command2.ExecuteReaderAsync();

                    // Check if the reader has rows before reading
                    if (!await reader2.ReadAsync())
                    {
                        throw new Exception("Dit opslag kunne ikke gemmes, prøv igen!");
                    }

                    // Populate with values generated by the database (image_id and created_at)
                    image.Id = reader2.GetInt32(reader2.GetOrdinal("image_id"));
                    image.CreatedAt = reader2.GetDateTime(reader2.GetOrdinal("created_at"));

                    await reader2.CloseAsync();

                    // Step 3: Associate the saved image with the post in the junction table
                    const string sql3 = """
                    INSERT INTO post_images (post_id, image_id)
                    VALUES (@post_id, @image_id);
                    """;

                    await using MySqlCommand command3 = new MySqlCommand(sql3, connection, transaction);
                    command3.Parameters.AddWithValue("@post_id", post.Id);
                    command3.Parameters.AddWithValue("@image_id", image.Id);
                    int rowsAffected = await command3.ExecuteNonQueryAsync();

                    // Check if the association was successful
                    if (rowsAffected == 0)
                    {
                        throw new Exception("Dit opslag kunne ikke gemmes, prøv igen!");
                    }
                }

                // Commit the transaction if everything is successful
                await transaction.CommitAsync();
                return post;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        /// <summary>
        /// Retrieves a list of posts for the news feed paginated based on the provided query options.
        /// The method fetches posts along with their associated author and images, ordered by creation date in descending order.
        /// </summary>
        /// <param name="paginationOptions">The pagination options</param>
        /// <param name="filterOptions">The filter options</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the newest posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> ReadNewestFeedAsync(PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            // Build the filtering conditions and their parameters.
            await using MySqlCommand command = new MySqlCommand(string.Empty, connection);

            // Build the `WHERE` clause based on the provided filter options. This method will also add the necessary parameters to the command to prevent SQL injection.
            string whereClause = BuildFilterWhereClause(filterOptions, command);

            string sql = $"""
            SELECT
                p.post_id,
                p.author_id,
                p.title,
                p.content,
                p.created_at,
                p.updated_at,

                COALESCE(likes.likes_count, 0) AS likes_count,
                COALESCE(comments.comments_count, 0) AS comments_count,

                u.user_id,
                CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                user_image.image_id AS profile_image_id,
                user_image.file_name AS profile_image_file_name,
                user_image.alt_text AS profile_image_alt_text,
                user_image.height AS profile_image_height,
                user_image.width AS profile_image_width,

                i.image_id AS post_image_id,
                i.file_name AS post_image_file_name,
                i.alt_text AS post_image_alt_text,
                i.height AS post_image_height,
                i.width AS post_image_width,
                i.file_size AS post_image_file_size,
                i.created_at AS post_image_created_at

            FROM (
                SELECT
                    p.post_id,
                    p.author_id,
                    p.title,
                    p.content,
                    p.created_at,
                    p.updated_at
                FROM posts p
                WHERE {whereClause} -- Apply the dynamically built filtering conditions (not vulnerable to SQL injection due to parameterization, see the private helper methods)
                ORDER BY p.created_at DESC, p.post_id DESC
                LIMIT @page_size_plus_one OFFSET @offset
            ) p                                                              -- Subquery to paginate the posts before joining with other 1:M tables, ensuring that the correct number of posts are fetched

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS likes_count
                FROM user_likes_post
                GROUP BY post_id
            ) likes ON p.post_id = likes.post_id                             -- Join the user_likes_post junction table to get the count of likes for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS comments_count
                FROM comments
                WHERE deleted_at IS NULL
                GROUP BY post_id
            ) comments ON p.post_id = comments.post_id                       -- Join the comments table to get the count of comments for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN post_images pi ON p.post_id = pi.post_id               -- Join the post_images junction table to get the associated images for the post

            LEFT JOIN images i ON pi.image_id = i.image_id                   -- Join the images table to get the details of each image associated with the post

            LEFT JOIN users u ON p.author_id = u.user_id                     -- Join the users table to get the author details for the post

            LEFT JOIN students AS s ON u.user_id = s.user_id                 -- Join the students table to get the display name of the author

            LEFT JOIN images user_image ON u.image_id = user_image.image_id  -- Join the images table to get the profile image of the author

            ORDER BY p.created_at DESC, p.post_id DESC;
            """;

            string countSql = $"""
            SELECT COUNT(*)
            FROM posts p
            WHERE {whereClause}; -- Apply the same filtering conditions to get the total count of posts for pagination purposes (not vulnerable to SQL injection due to parameterization, see the private helper methods)
            """;

            // Get the total count of posts for pagination purposes
            await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);

            // Copy the parameters from the main command to the count command
            foreach (MySqlParameter parameter in command.Parameters)
            {
                countCommand.Parameters.AddWithValue(parameter.ParameterName, parameter.Value);
            }

            int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

            // Add pagination parameters to the main query
            command.CommandText = sql;

            // One extra post is fetched to determine if there are more posts available for the next page
            command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
            command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);

            // Execute the main query to fetch the paginated posts along with their associated author and images
            await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            List<Post> posts = new List<Post>();

            // Reusable method to populate posts from the reader, including their associated author and images
            await PopulatePostsFromReaderAsync(posts, reader, paginationOptions, cancellationToken);

            // Determine whether another page exists
            bool hasMore = posts.Count > paginationOptions.PageSize;

            // Remove the extra post if one was fetched
            if (hasMore)
            {
                posts.RemoveAt(posts.Count - 1);
            }

            return new GenericPaginatedResult<Post>
            {
                Items = posts,
                HasMore = hasMore,
                TotalCount = totalCount,
                PageNumber = paginationOptions.PageNumber,
                PageSize = paginationOptions.PageSize
            };
        }

        /// <summary>
        /// Retrieves a list of posts for the news feed of users that the current user follows, paginated based on the provided query options.
        /// </summary>
        /// <param name="currentUserId">The identifier of the current user.</param>
        /// <param name="paginationOptions">The pagination parameters specifying page number and page size.</param>
        /// <param name="filterOptions">The filter parameters to apply to the query.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> ReadFollowingFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            // Build the filtering conditions.
            await using MySqlCommand command = new MySqlCommand(string.Empty, connection);

            string whereClause = BuildFilterWhereClause(filterOptions, command);

            // Concatenate the condition that restricts posts to followed users
            whereClause += """
                AND EXISTS (
                    SELECT 1
                    FROM user_follows_user f
                    WHERE f.from_user_id = @current_user_id
                    AND f.to_user_id = p.author_id
                )
                """;

            // Add the current user's ID as a parameter.
            command.Parameters.AddWithValue("@current_user_id", currentUserId);

            string sql = $"""
            SELECT
                p.post_id,
                p.author_id,
                p.title,
                p.content,
                p.created_at,
                p.updated_at,

                COALESCE(likes.likes_count, 0) AS likes_count,
                COALESCE(comments.comments_count, 0) AS comments_count,

                u.user_id,
                CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                user_image.image_id AS profile_image_id,
                user_image.file_name AS profile_image_file_name,
                user_image.alt_text AS profile_image_alt_text,
                user_image.height AS profile_image_height,
                user_image.width AS profile_image_width,

                i.image_id AS post_image_id,
                i.file_name AS post_image_file_name,
                i.alt_text AS post_image_alt_text,
                i.height AS post_image_height,
                i.width AS post_image_width,
                i.file_size AS post_image_file_size,
                i.created_at AS post_image_created_at

            FROM (
                SELECT
                    p.post_id,
                    p.author_id,
                    p.title,
                    p.content,
                    p.created_at,
                    p.updated_at
                FROM posts p
                WHERE {whereClause} -- Apply the dynamically built filtering conditions (not vulnerable to SQL injection due to parameterization, see the private helper methods)
                ORDER BY p.created_at DESC, p.post_id DESC
                LIMIT @page_size_plus_one OFFSET @offset
            ) p                                                              -- Subquery to paginate the posts before joining with other 1:M tables, ensuring that the correct number of posts are fetched

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS likes_count
                FROM user_likes_post
                GROUP BY post_id
            ) likes ON p.post_id = likes.post_id                             -- Join the user_likes_post junction table to get the count of likes for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS comments_count
                FROM comments
                WHERE deleted_at IS NULL
                GROUP BY post_id
            ) comments ON p.post_id = comments.post_id                       -- Join the comments table to get the count of comments for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN post_images pi ON p.post_id = pi.post_id               -- Join the post_images junction table to get the associated images for the post

            LEFT JOIN images i ON pi.image_id = i.image_id                   -- Join the images table to get the details of each image associated with the post

            LEFT JOIN users u ON p.author_id = u.user_id                     -- Join the users table to get the author details for the post

            LEFT JOIN students AS s ON u.user_id = s.user_id                 -- Join the students table to get the display name of the author

            LEFT JOIN images user_image ON u.image_id = user_image.image_id  -- Join the images table to get the profile image of the author

            ORDER BY p.created_at DESC, p.post_id DESC;
            """;

            string countSql = $"""
            SELECT COUNT(*)
            FROM posts p
            WHERE {whereClause}; -- Apply the same filtering conditions to get the total count of posts for pagination purposes (not vulnerable to SQL injection due to parameterization, see the private helper methods)
            """;

            // Get the total count of posts for pagination purposes
            await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);

            // Copy the filtering parameters from the main command
            foreach (MySqlParameter parameter in command.Parameters)
            {
                countCommand.Parameters.AddWithValue(
                    parameter.ParameterName,
                    parameter.Value);
            }

            int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

            // Set the main SQL query
            command.CommandText = sql;

            // One extra post is fetched to determine if there are more posts available for the next page
            command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
            command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);

            await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            List<Post> posts = new List<Post>();
            
            // Reusable method to populate posts from the reader, including their associated author and images
            await PopulatePostsFromReaderAsync(posts, reader, paginationOptions, cancellationToken);

            // Determine whether another page exists
            bool hasMore = posts.Count > paginationOptions.PageSize;

            // Remove the extra post if one was fetched
            if (hasMore)
            {
                posts.RemoveAt(posts.Count - 1);
            }

            return new GenericPaginatedResult<Post>
            {
                Items = posts,
                HasMore = hasMore,
                TotalCount = totalCount,
                PageNumber = paginationOptions.PageNumber,
                PageSize = paginationOptions.PageSize
            };
        }

        /// <summary>
        /// Retrieves a list of recommended posts for the news feed based on the current user's profile and interactions, paginated based on the provided query options.
        /// </summary>
        /// <param name="currentUserId">The ID of the current user.</param>
        /// <param name="paginationOptions">The pagination parameters specifying page number and page size.</param>
        /// <param name="filterOptions">The filter parameters to apply to the query.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation if the request aborts.</param>
        /// <returns>A <see cref="GenericPaginatedResult{T}"/> of <see cref="Post"/> containing the recommended posts for the requested page and pagination metadata.</returns>
        public async Task<GenericPaginatedResult<Post>> ReadRecommendedFeedAsync(int currentUserId, PaginationOptions paginationOptions, FilterOptions filterOptions, CancellationToken cancellationToken)
        {
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            // Build the filtering conditions
            await using MySqlCommand command = new MySqlCommand(string.Empty, connection);

            string whereClause = BuildFilterWhereClause(filterOptions, command);

            // Only include posts from users the current user follows
            whereClause += """
                AND EXISTS (
                    SELECT 1
                    FROM user_follows_user f
                    WHERE f.from_user_id = @current_user_id
                    AND f.to_user_id = p.author_id
                )
                """;

            // Exclude the current user's own posts
            whereClause += " AND p.author_id <> @current_user_id";

            // Only include posts from the last 30 days
            whereClause += " AND p.created_at >= @thirty_days_ago";

            // Add the current user's ID and date as SQL parameters.
            command.Parameters.AddWithValue("@current_user_id", currentUserId);
            command.Parameters.AddWithValue("@thirty_days_ago", DateTime.UtcNow.AddMonths(-1));

            string sql = $"""
            SELECT
                p.post_id,
                p.author_id,
                p.title,
                p.content,
                p.created_at,
                p.updated_at,
                p.relevance_score,

                COALESCE(likes.likes_count, 0) AS likes_count,
                COALESCE(comments.comments_count, 0) AS comments_count,

                u.user_id,
                CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                user_image.image_id AS profile_image_id,
                user_image.file_name AS profile_image_file_name,
                user_image.alt_text AS profile_image_alt_text,
                user_image.height AS profile_image_height,
                user_image.width AS profile_image_width,

                i.image_id AS post_image_id,
                i.file_name AS post_image_file_name,
                i.alt_text AS post_image_alt_text,
                i.height AS post_image_height,
                i.width AS post_image_width,
                i.file_size AS post_image_file_size,
                i.created_at AS post_image_created_at

            FROM (
                SELECT
                    p.post_id,
                    p.author_id,
                    p.title,
                    p.content,
                    p.created_at,
                    p.updated_at,

                    (
                        -- Same course: +3 relevance score
                        CASE
                            WHEN author_student.course_id = current_student.course_id
                            AND current_student.course_id IS NOT NULL
                            THEN 3
                            ELSE 0
                        END

                        +

                        -- Same institute: +2 relevance score
                        CASE
                            WHEN author_student.institute_id = current_student.institute_id
                            AND current_student.institute_id IS NOT NULL
                            THEN 2
                            ELSE 0
                        END

                        +

                        -- Shared interests: +1 per shared interest, up to a maximum of 3
                        LEAST(
                            3,
                            (
                                SELECT COUNT(*)
                                FROM user_interests author_interest
                                INNER JOIN user_interests current_interest
                                    ON current_interest.interest_id = author_interest.interest_id
                                WHERE author_interest.user_id = p.author_id
                                AND current_interest.user_id = @current_user_id
                            )
                        )

                        +

                        -- Followed author: +3 relevance score if the user follows the author
                        CASE
                            WHEN EXISTS (
                                SELECT 1
                                FROM user_follows_user f
                                WHERE f.from_user_id = @current_user_id
                                AND f.to_user_id = p.author_id
                            )
                            THEN 3
                            ELSE 0
                        END

                        -

                        -- Age of the post: -1 relevance score for each day since the post was created
                        TIMESTAMPDIFF(
                            DAY,
                            p.created_at,
                            UTC_TIMESTAMP()
                        )

                    ) AS relevance_score                                     -- Subquery to calculate the relevance score for each post

                FROM posts p

                LEFT JOIN students author_student
                    ON p.author_id = author_student.user_id

                LEFT JOIN students current_student
                    ON current_student.user_id = @current_user_id

                WHERE {whereClause} -- Apply the dynamically built filtering conditions (not vulnerable to SQL injection due to parameterization, see the private helper methods)

                ORDER BY
                    relevance_score DESC,
                    p.created_at DESC,
                    p.post_id DESC

                LIMIT @page_size_plus_one OFFSET @offset
            ) p                                                              -- Subquery to paginate the posts before joining with other 1:M tables, ensuring that the correct number of posts are fetched

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS likes_count
                FROM user_likes_post
                GROUP BY post_id
            ) likes ON p.post_id = likes.post_id                             -- Join the user_likes_post junction table to get the count of likes for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS comments_count
                FROM comments
                WHERE deleted_at IS NULL
                GROUP BY post_id
            ) comments ON p.post_id = comments.post_id                       -- Join the comments table to get the count of comments for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN post_images pi ON p.post_id = pi.post_id               -- Join the post_images junction table to get the associated images for the post

            LEFT JOIN images i ON pi.image_id = i.image_id                   -- Join the images table to get the details of each image associated with the post

            LEFT JOIN users u ON p.author_id = u.user_id                     -- Join the users table to get the author details for the post

            LEFT JOIN students AS s ON u.user_id = s.user_id                 -- Join the students table to get the display name of the author

            LEFT JOIN images user_image ON u.image_id = user_image.image_id  -- Join the images table to get the profile image of the author

            ORDER BY
                p.relevance_score DESC,
                p.created_at DESC,
                p.post_id DESC;
            """;

            string countSql = $"""
            SELECT COUNT(*)
            FROM posts p
            WHERE {whereClause}; -- Apply the same filtering conditions to get the total count of posts for pagination purposes (not vulnerable to SQL injection due to parameterization, see the private helper methods)
            """;

            // Get the total count of posts for pagination purposes
            await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);

            // Copy the filtering parameters to the count command.
            foreach (MySqlParameter parameter in command.Parameters)
            {
                countCommand.Parameters.AddWithValue(parameter.ParameterName, parameter.Value);
            }

            int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

            // Set the main SQL query.
            command.CommandText = sql;

            // One extra post is fetched to determine if there are more posts available for the next page
            command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
            command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);

            await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            List<Post> posts = new List<Post>();

            // Reusable method to populate posts from the reader, including their associated author and images
            await PopulatePostsFromReaderAsync(posts, reader, paginationOptions, cancellationToken);

            // Determine whether another page exists
            bool hasMore = posts.Count > paginationOptions.PageSize;

            // Remove the extra post if one was fetched
            if (hasMore)
            {
                posts.RemoveAt(posts.Count - 1);
            }

            return new GenericPaginatedResult<Post>
            {
                Items = posts,
                HasMore = hasMore,
                TotalCount = totalCount,
                PageNumber = paginationOptions.PageNumber,
                PageSize = paginationOptions.PageSize
            };
        }

        /// <summary>
        /// Retrieves a paginated list of posts created by a specific user, ordered by creation date in descending order.
        /// </summary>
        /// <param name="userId">The unique identifier of the post author</param>
        /// <param name="paginationOptions">The pagination options</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>A paginated list of posts for the specified user</returns>
        public async Task<GenericPaginatedResult<Post>> ReadFeedByIdAsync(int userId, PaginationOptions paginationOptions, CancellationToken cancellationToken)
        {
            const string sql = """
            SELECT
                p.post_id,
                p.author_id,
                p.title,
                p.content,
                p.created_at,
                p.updated_at,

                COALESCE(likes.likes_count, 0) AS likes_count,
                COALESCE(comments.comments_count, 0) AS comments_count,

                u.user_id,
                CONCAT_WS(' ', s.first_name, s.last_name) AS display_name,

                user_image.image_id AS profile_image_id,
                user_image.file_name AS profile_image_file_name,
                user_image.alt_text AS profile_image_alt_text,
                user_image.height AS profile_image_height,
                user_image.width AS profile_image_width,

                i.image_id AS post_image_id,
                i.file_name AS post_image_file_name,
                i.alt_text AS post_image_alt_text,
                i.height AS post_image_height,
                i.width AS post_image_width,
                i.file_size AS post_image_file_size,
                i.created_at AS post_image_created_at

            FROM (
                SELECT
                    post_id,
                    author_id,
                    title,
                    content,
                    created_at,
                    updated_at
                FROM posts
                WHERE deleted_at IS NULL
                  AND author_id = @userId
                ORDER BY created_at DESC, post_id DESC
                LIMIT @page_size_plus_one OFFSET @offset
            ) p                                                              -- Subquery paginates only this user's posts before joining 1:M tables

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS likes_count
                FROM user_likes_post
                GROUP BY post_id
            ) likes ON p.post_id = likes.post_id                             -- Join the user_likes_post junction table to get the count of likes for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN (
                SELECT
                    post_id,
                    COUNT(*) AS comments_count
                FROM comments
                WHERE deleted_at IS NULL
                GROUP BY post_id
            ) comments ON p.post_id = comments.post_id                       -- Join the comments table to get the count of comments for each post with a subquery to avoid unnecessary row multiplication

            LEFT JOIN post_images pi ON p.post_id = pi.post_id

            LEFT JOIN images i ON pi.image_id = i.image_id

            LEFT JOIN users u ON p.author_id = u.user_id

            LEFT JOIN students AS s ON u.user_id = s.user_id

            LEFT JOIN images user_image ON u.image_id = user_image.image_id

            ORDER BY p.created_at DESC, p.post_id DESC;
            """;

            // Filter countSql by author_id as well so TotalCount matches the user's posts
            const string countSql = """
            SELECT COUNT(*)
            FROM posts
            WHERE deleted_at IS NULL
              AND author_id = @userId;
            """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);
            countCommand.Parameters.AddWithValue("@userId", userId);
            //countSql only returns 1 row and 1 column (the count). ExecuteScalarAsync avoids the overhead of creating a full data reader just to grab one scalar value.
            int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@userId", userId);
            command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
            command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);

            await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            // Cache column ordinals
            int postIdOrdinal = reader.GetOrdinal("post_id");
            int userIdOrdinal = reader.GetOrdinal("user_id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int titleOrdinal = reader.GetOrdinal("title");
            int contentOrdinal = reader.GetOrdinal("content");
            int likesCountOrdinal = reader.GetOrdinal("likes_count");
            int commentsCountOrdinal = reader.GetOrdinal("comments_count");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
            int updatedAtOrdinal = reader.GetOrdinal("updated_at");

            int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
            int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
            int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
            int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
            int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

            int postImageIdOrdinal = reader.GetOrdinal("post_image_id");
            int postImageFileNameOrdinal = reader.GetOrdinal("post_image_file_name");
            int postImageAltTextOrdinal = reader.GetOrdinal("post_image_alt_text");
            int postImageHeightOrdinal = reader.GetOrdinal("post_image_height");
            int postImageWidthOrdinal = reader.GetOrdinal("post_image_width");
            int postImageFileSizeOrdinal = reader.GetOrdinal("post_image_file_size");
            int postImageCreatedAtOrdinal = reader.GetOrdinal("post_image_created_at");

            List<Post> posts = new List<Post>();
            Post? currentPost = null;

            while (await reader.ReadAsync(cancellationToken))
            {
                int postId = reader.GetInt32(postIdOrdinal);

                if (currentPost == null || currentPost.Id != postId)
                {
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

                    UserSummary author = new UserSummary
                    {
                        Id = reader.GetInt32(userIdOrdinal),
                        DisplayName = reader.GetString(displayNameOrdinal),
                        ProfileImage = profileImage
                    };

                    currentPost = new Post
                    {
                        Id = postId,
                        Author = author,
                        Title = reader.IsDBNull(titleOrdinal) ? null : reader.GetString(titleOrdinal),
                        Content = reader.GetString(contentOrdinal),
                        LikesCount = Convert.ToInt32(reader.GetValue(likesCountOrdinal)),
                        CommentsCount = Convert.ToInt32(reader.GetValue(commentsCountOrdinal)),
                        CreatedAt = reader.GetDateTime(createdAtOrdinal),
                        UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                        Images = new List<Image>()
                    };

                    posts.Add(currentPost);
                }

                if (!reader.IsDBNull(postImageIdOrdinal))
                {
                    Image postImage = new Image
                    {
                        Id = reader.GetInt32(postImageIdOrdinal),
                        FileName = reader.GetString(postImageFileNameOrdinal),
                        AltText = reader.IsDBNull(postImageAltTextOrdinal) ? null:reader.GetString(postImageAltTextOrdinal),
                        Height = reader.GetInt32(postImageHeightOrdinal),
                        Width = reader.GetInt32(postImageWidthOrdinal),
                        FileSize = reader.GetInt32(postImageFileSizeOrdinal),
                        CreatedAt = reader.GetDateTime(postImageCreatedAtOrdinal)
                    };

                    currentPost.Images.Add(postImage);
                }
            }

            bool hasMore = posts.Count > paginationOptions.PageSize;

            if (hasMore)
            {
                posts.RemoveAt(posts.Count - 1);
            }

            return new GenericPaginatedResult<Post>
            {
                Items = posts,
                HasMore = hasMore,
                TotalCount = totalCount,
                PageNumber = paginationOptions.PageNumber,
                PageSize = paginationOptions.PageSize
            };
        }

        /// <summary>
        /// Populates a list of <see cref="Post"/> objects from the provided <see cref="DbDataReader"/>, handling the mapping of post details, author information, and associated images.
        /// </summary>
        /// <param name="posts">The list of posts to populate.</param>
        /// <param name="reader">The data reader to read from.</param>
        /// <param name="paginationOptions">The pagination options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The populated list of posts.</returns>
        private async Task<List<Post>> PopulatePostsFromReaderAsync(List<Post> posts, DbDataReader reader, PaginationOptions paginationOptions, CancellationToken cancellationToken)
        {
            // Cache column ordinals
            int postIdOrdinal = reader.GetOrdinal("post_id");
            int userIdOrdinal = reader.GetOrdinal("user_id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int titleOrdinal = reader.GetOrdinal("title");
            int contentOrdinal = reader.GetOrdinal("content");
            int likesCountOrdinal = reader.GetOrdinal("likes_count");
            int commentsCountOrdinal = reader.GetOrdinal("comments_count");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
            int updatedAtOrdinal = reader.GetOrdinal("updated_at");

            int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
            int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
            int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
            int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
            int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

            int postImageIdOrdinal = reader.GetOrdinal("post_image_id");
            int postImageFileNameOrdinal = reader.GetOrdinal("post_image_file_name");
            int postImageAltTextOrdinal = reader.GetOrdinal("post_image_alt_text");
            int postImageHeightOrdinal = reader.GetOrdinal("post_image_height");
            int postImageWidthOrdinal = reader.GetOrdinal("post_image_width");
            int postImageFileSizeOrdinal = reader.GetOrdinal("post_image_file_size");
            int postImageCreatedAtOrdinal = reader.GetOrdinal("post_image_created_at");


            Post? currentPost = null;

            while (await reader.ReadAsync(cancellationToken))
            {
                int postId = reader.GetInt32(postIdOrdinal);

                // Check whether we've reached a new post
                if (currentPost == null || currentPost.Id != postId)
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

                    // Create the new post
                    currentPost = new Post
                    {
                        Id = postId,
                        Author = author,
                        Title = reader.IsDBNull(titleOrdinal) ? null : reader.GetString(titleOrdinal),
                        Content = reader.GetString(contentOrdinal),
                        LikesCount = Convert.ToInt32(reader.GetValue(likesCountOrdinal)),
                        CommentsCount = Convert.ToInt32(reader.GetValue(commentsCountOrdinal)),
                        CreatedAt = reader.GetDateTime(createdAtOrdinal),
                        UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                        Images = new List<Image>()
                    };

                    posts.Add(currentPost);
                }

                // Populate the current post's associated images
                if (!reader.IsDBNull(postImageIdOrdinal))
                {
                    Image postImage = new Image
                    {
                        Id = reader.GetInt32(postImageIdOrdinal),
                        FileName = reader.GetString(postImageFileNameOrdinal),
                        AltText = reader.IsDBNull(postImageAltTextOrdinal) ? string.Empty : reader.GetString(postImageAltTextOrdinal),
                        Height = reader.GetInt32(postImageHeightOrdinal),
                        Width = reader.GetInt32(postImageWidthOrdinal),
                        FileSize = reader.GetInt32(postImageFileSizeOrdinal),
                        CreatedAt = reader.GetDateTime(postImageCreatedAtOrdinal)
                    };

                    currentPost.Images.Add(postImage);
                }
            }

            return posts;
        }

        /// <summary>
        /// Helper method to build an SQL IN clause for filtering based on a list of integer values.
        /// This method dynamically generates parameter names for each value in the list and adds them to the provided MySqlCommand to prevent SQL injection.
        /// </summary>
        /// <param name="columnName">The name of the column to filter on.</param>
        /// <param name="parameterPrefix">The prefix to use for the parameter names.</param>
        /// <param name="values">The list of integer values (Ids) to filter on.</param>
        /// <param name="command">The MySqlCommand to add the parameters to.</param>
        /// <returns>The generated SQL IN clause. For example: "<c>column_name</c> IN (<c>@prefix_0</c>, <c>@prefix_1</c>, <c>@prefix_2</c>)"</returns>
        private static string BuildFilterInClause(string columnName, string parameterPrefix, List<int> values, MySqlCommand command)
        {
            // If the list of values is empty, return an empty string to avoid generating an invalid SQL query
            if (values.Count == 0)
            {
                return string.Empty;
            }

            List<string> parameters = new List<string>();

            // Dynamically create parameter names for each value in the list and add them to the command's parameters,
            // for example if the prefix is "interest" and there are 3 values, the parameters will be "@interest_0", "@interest_1", and "@interest_2"
            foreach (int value in values)
            {
                string parameterName = $"@{parameterPrefix}_{parameters.Count}";
                parameters.Add(parameterName);
                command.Parameters.AddWithValue(parameterName, value);
            }

            // Join the parameter names with commas to create the IN clause, for example "`column_name` IN (@interest_0, @interest_1, @interest_2)"
            return $"{columnName} IN ({string.Join(", ", parameters)})";
        }

        /// <summary>
        /// Builds the WHERE clause for filtering posts based on the provided <see cref="FilterOptions"/>.
        /// This method constructs the SQL conditions for filtering by institute, field of study, course, interest, and search term,
        /// and adds the corresponding parameters to the provided <see cref="MySqlCommand"/>.
        /// The resulting WHERE clause can be used in an SQL query to filter posts according to the specified criteria.
        /// </summary>
        /// <param name="filterOptions">The filter options to use for building the WHERE clause.</param>
        /// <param name="command">The command to add the parameters to.</param>
        /// <returns>The built WHERE clause.</returns>
        private static string BuildFilterWhereClause(FilterOptions filterOptions, MySqlCommand command)
        {
            List<string> conditions = new List<string>()
            {
                "p.deleted_at IS NULL " // Always filter out deleted posts
            };

            // Filter by selected institute IDs if any are provided
            if (filterOptions.SelectedInstituteIds.Count > 0)
            {
                string instituteCondition = BuildFilterInClause(
                    "s.institute_id",
                    "institute",
                    filterOptions.SelectedInstituteIds,
                    command
                );

                conditions.Add($"""
                    EXISTS (
                        SELECT 1
                        FROM students s
                        WHERE s.user_id = p.author_id
                        AND {instituteCondition}
                    )
                    """
                );
            }

            // // Filter by selected fields of study IDs if any are provided
            // if (filterOptions.SelectedFieldsOfStudyIds.Count > 0)
            // {
            //     string fieldOfStudyCondition = BuildFilterInClause(
            //         "s.field_of_study_id",
            //         "field_of_study",
            //         filterOptions.SelectedFieldsOfStudyIds,
            //         command
            //     );

            //     conditions.Add($"""
            //         EXISTS (
            //             SELECT 1
            //             FROM students s
            //             WHERE s.user_id = p.author_id
            //             AND {fieldOfStudyCondition}
            //         )
            //         """
            //     );
            // }

            // Filter by selected course IDs if any are provided
            if (filterOptions.SelectedCourseIds.Count > 0)
            {
                string courseCondition = BuildFilterInClause(
                    "s.course_id",
                    "course",
                    filterOptions.SelectedCourseIds,
                    command
                );

                conditions.Add($"""
                    EXISTS (
                        SELECT 1
                        FROM students s
                        WHERE s.user_id = p.author_id
                        AND {courseCondition}
                    )
                    """
                );
            }

            // Filter by selected interest IDs if any are provided
            if (filterOptions.SelectedInterestIds.Count > 0)
            {
                string interestCondition = BuildFilterInClause(
                    "ui.interest_id",
                    "interest",
                    filterOptions.SelectedInterestIds,
                    command
                );

                conditions.Add($"""
                    EXISTS (
                        SELECT 1
                        FROM user_interests ui
                        WHERE ui.user_id = p.author_id
                        AND {interestCondition}
                    )
                    """
                );
            }

            // Search by title or content filtering by search term if provided
            if (!string.IsNullOrWhiteSpace(filterOptions.SearchTerm))
            {
                conditions.Add("""
                    (
                        p.title LIKE @search_term
                        OR p.content LIKE @search_term
                    )
                    """
                );

                command.Parameters.AddWithValue("@search_term", $"%{filterOptions.SearchTerm.Trim()}%");
            }

            // Combine all conditions with AND to form the final WHERE clause
            return string.Join(" AND ", conditions);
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
            var idList = postIds?.Distinct().ToList() ?? [];
            var likedIds = new HashSet<int>();

            if (idList.Count == 0)
            {
                return likedIds;
            }

            var paramNames = new List<string>(idList.Count);
            for (var i = 0; i < idList.Count; i++)
            {
                paramNames.Add($"@p{i}");
            }

            string sql = $"""
                SELECT post_id
                FROM user_likes_post
                WHERE user_id = @user_id
                  AND post_id IN ({string.Join(", ", paramNames)});
                """;

            await using var connection = await _dbConnect.ConnectAsync(cancellationToken);       
            await using var cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("user_id", userId);
            for (var i = 0; i < idList.Count; i++)
            {
                cmd.Parameters.AddWithValue(paramNames[i], idList[i]);
            }

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                likedIds.Add(reader.GetInt32(0));
            }

            return likedIds;
        }
    }
}

