using Microsoft.Extensions.FileSystemGlobbing;
using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;

namespace SocialMediaAppLibrary.Repositories
{
    /// <summary>
    /// Provides MySQL data access operations for retrieving user profile summary information.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnect _db;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserRepository"/> class.
        /// </summary>
        /// <param name="dbconnect">The database connection provider used to open MySQL connections.</param>
        public UserRepository(IDbConnect dbconnect)
        {
            _db = dbconnect;
        }

        /// <summary>
        /// Asynchronously retrieves the number of followers and the number of accounts
        /// that the specified user is following.
        /// </summary>
        /// <param name="userId">The unique identifier of the user.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous database operation.</param>
        /// <returns>
        /// A <see cref="FollowersFollowingDTO"/> containing the user's follower and following counts.
        /// Returns <c>(0, 0)</c> if no matching row is returned by the query.
        /// </returns>
        public async Task<FollowersFollowingDTO> GetFollowersFollowingCountAsync(int userId, CancellationToken cancellationToken)
        {
            const string sql = """
                SELECT
                    COALESCE(SUM(CASE WHEN to_user_id = @user_id THEN 1 ELSE 0 END), 0)   AS followers_count,
                    COALESCE(SUM(CASE WHEN from_user_id = @user_id THEN 1 ELSE 0 END), 0) AS following_count
                FROM user_follows_user
                WHERE to_user_id = @user_id OR from_user_id = @user_id;
                """;
            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);
            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@user_id", userId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new FollowersFollowingDTO(0,0);
            }

            int followersOrdinal = reader.GetOrdinal("followers_count");
            int followingOrdinal = reader.GetOrdinal("following_count");

            int followersCount = reader.IsDBNull(followersOrdinal) ? 0 : Convert.ToInt32(reader.GetValue(followersOrdinal));
            int followingCount = reader.IsDBNull(followingOrdinal) ? 0 : Convert.ToInt32(reader.GetValue(followingOrdinal));

            return new FollowersFollowingDTO(followersCount, followingCount);

        }

        /// <summary>
        /// Retrieves the total number of users following the specified user.
        /// </summary>
        /// <param name="userId">The unique identifier of the user being followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The number of follower relationships pointing to <paramref name="userId"/>.</returns>
        public async Task<int> GetFollowersCountAsync(int userId, CancellationToken cancellationToken)
        {
            const string sql = @"
                    SELECT COUNT(*)
                    FROM user_follows_user
                    WHERE to_user_id = @user_id;";

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@user_id", userId);

            object? result = await command.ExecuteScalarAsync(cancellationToken);
            return result is null or DBNull ? 0 : Convert.ToInt32(result);
        }

        /// <summary>
        /// Retrieves the total number of users following the specified user.
        /// </summary>
        /// <param name="userId">The unique identifier of the user being followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The number of follower relationships pointing to <paramref name="userId"/>.</returns>
        public async Task<int> GetFollowingCountAsync(int userId, CancellationToken cancellationToken)
        {
            const string sql = @"
                    SELECT COUNT(*)
                    FROM user_follows_user
                    WHERE from_user_id = @user_id;";

            await using MySqlConnection connection = _db.Connect();
           

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@user_id", userId);

            object? result = await command.ExecuteScalarAsync();
            return result is null or DBNull ? 0 : Convert.ToInt32(result);
        }

        public Task<User> WriteAsync(User entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public Task<User> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public async Task<User?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return null;
            }
            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);
            string query = """
                        SELECT
                            u.user_id,
                            u.user_auth_id,
                            u.bio,
                            u.image_id,
                            u.created_at,
                            u.deleted_at,
                            i.image_id      AS img_image_id,
                            i.file_name     AS img_file_name,
                            i.alt_text      AS img_alt_text,
                            -- i.image_data    AS img_image_data,  -- Commented out as Images PageModel will handle image data retrieval and caching
                            i.height        AS img_height,
                            i.width         AS img_width,
                            i.file_size     AS img_file_size,
                            i.created_at    AS img_created_at
                        FROM users u
                        LEFT JOIN images i
                            ON i.image_id = u.image_id
                        WHERE u.user_id = @userId
                          AND u.deleted_at IS NULL
                        LIMIT 1;
                        """;
            await using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.Add("@userId", MySqlDbType.Int32).Value = id;

            await using DbDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return null;

            int ordUserId = reader.GetOrdinal("user_id");
            int ordUserAuthId = reader.GetOrdinal("user_auth_id");
            int ordBio = reader.GetOrdinal("bio");
            int ordImageId = reader.GetOrdinal("image_id");
            int ordCreatedAt = reader.GetOrdinal("created_at");
            int ordDeletedAt = reader.GetOrdinal("deleted_at");

            int ordImgId = reader.GetOrdinal("img_image_id");
            int ordFileName = reader.GetOrdinal("img_file_name");
            int ordAltText = reader.GetOrdinal("img_alt_text");
            // int ordImageData = reader.GetOrdinal("img_image_data"); // Commented out as Images PageModel will handle image data retrieval and caching
            int ordHeight = reader.GetOrdinal("img_height");
            int ordWidth = reader.GetOrdinal("img_width");
            int ordFileSize = reader.GetOrdinal("img_file_size");
            int ordImgCreatedAt = reader.GetOrdinal("img_created_at");

            Image? image = null;
            if (!await reader.IsDBNullAsync(ordImgId, cancellationToken))
            {
                /*byte[]? imageData = null; // Commented out as Images PageModel will handle image data retrieval and caching
                if (!await reader.IsDBNullAsync(ordImageData, cancellationToken))
                {
                    long bytesLength = reader.GetBytes(ordImageData, 0, null, 0, 0);
                    imageData = new byte[bytesLength];
                    reader.GetBytes(ordImageData, 0, imageData, 0, (int)bytesLength);
                }*/

                image = new Image
                {
                    Id = reader.GetInt32(ordImgId),
                    FileName = await reader.IsDBNullAsync(ordFileName, cancellationToken) ? string.Empty : reader.GetString(ordFileName),
                    AltText = await reader.IsDBNullAsync(ordAltText, cancellationToken) ? null : reader.GetString(ordAltText),
                    // ImageData = imageData, // Commented out as Images PageModel will handle image data retrieval and caching
                    Height = await reader.IsDBNullAsync(ordHeight, cancellationToken) ? 0 : reader.GetInt32(ordHeight),
                    Width = await reader.IsDBNullAsync(ordWidth, cancellationToken) ? 0 : reader.GetInt32(ordWidth),
                    FileSize = await reader.IsDBNullAsync(ordFileSize, cancellationToken) ? 0 : reader.GetInt32(ordFileSize),
                    CreatedAt = reader.GetDateTime(ordImgCreatedAt)
                };
            }

            return new User
            {
                Id = reader.GetInt32(ordUserId),
                UserAuthenticationId = reader.GetInt32(ordUserAuthId),
                Bio = await reader.IsDBNullAsync(ordBio, cancellationToken) ? null : reader.GetString(ordBio),
                Image = image,
                CreatedAt = reader.GetDateTime(ordCreatedAt),
                DeletedAt = await reader.IsDBNullAsync(ordDeletedAt, cancellationToken) ? null : reader.GetDateTime(ordDeletedAt)
            };

        }
        /// <summary>
        /// Retrieves a <see cref="UserSummary"/>—including display name and optional profile image—for
        /// the active user associated with the specified authentication account identifier.
        /// </summary>
        /// <param name="userAuthId">The unique identifier of the linked user authentication record.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The matching non-deleted <see cref="UserSummary"/> if found; otherwise, <see langword="null"/>.
        /// </returns>
        public async Task<UserSummary?> GetSummaryByUserAuthIdAsync(int userAuthId, CancellationToken cancellationToken=default)
        {
            if (userAuthId <= 0)
            {
                return null;
            }
            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

            // COALESCE returns the first non-null value; CONCAT_WS joins non-null parts with a space.
            string query = """
                SELECT
                    u.user_id AS id,
                    COALESCE(
                        p.name_of_organization,
                        CONCAT_WS(' ', s.first_name, s.last_name)
                    ) AS display_name,
                    COALESCE(s.is_onboarded, 1) AS is_onboarded,   -- new: partners/admins have no student row → treat as onboarded
                    i.image_id,
                    i.file_name,
                    i.alt_text,
                    -- i.image_data,                               -- Commented out as Images PageModel will handle image data retrieval and caching
                    i.created_at AS image_created_at
                FROM users u
                LEFT JOIN partners p ON p.user_id = u.user_id
                LEFT JOIN students s ON s.user_id = u.user_id
                LEFT JOIN images i ON i.image_id = u.image_id
                WHERE u.user_auth_id = @userAuthId
                  AND u.deleted_at IS NULL
                LIMIT 1;
                """;

            await using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@userAuthId", userAuthId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int imageIdOrdinal = reader.GetOrdinal("image_id");
            int idOrdinal = reader.GetOrdinal("id");
        

            Image? image = null;    
            if (!await reader.IsDBNullAsync(imageIdOrdinal, cancellationToken))
            {
                // A user may not have a profile image (u.image_id IS NULL), so i.image_id can be DBNull.
                int fileNameOrdinal = reader.GetOrdinal("file_name");
                int altTextOrdinal = reader.GetOrdinal("alt_text");
                // int imageDataOrdinal = reader.GetOrdinal("image_data"); // Commented out as Images PageModel will handle image data retrieval and caching
                int imageCreatedAtOrdinal = reader.GetOrdinal("image_created_at");

                byte[] imageData = Array.Empty<byte>();

                /*if (! await reader.IsDBNullAsync(imageDataOrdinal, cancellationToken)) // Commented out as Images PageModel will handle image data retrieval and caching
                {
                    long bytesLength = reader.GetBytes(imageDataOrdinal, 0, null, 0, 0); //first call: how many bytes are there? null->no destination array yet. 000, start reading at index 0, start writing at index 0, copy 0 bytes right now.
                    imageData = new byte[bytesLength]; //Allocate the array of that exact size
                    reader.GetBytes(imageDataOrdinal, 0, imageData, 0, (int)bytesLength); //Second call—actually copy the bytes into the array. (int)bytesLength: copy all bytesLength bytes.
                }*/

                image = new Image
                {
                    Id = reader.GetInt32(imageIdOrdinal),
                    FileName = reader.GetString(fileNameOrdinal),
                    AltText = reader.GetString(altTextOrdinal),
                    ImageData = imageData,
                    CreatedAt = reader.GetDateTime(imageCreatedAtOrdinal)
                };
            }

            return new UserSummary
            {
                Id = reader.GetInt32(idOrdinal),
                DisplayName = await reader.IsDBNullAsync(displayNameOrdinal, cancellationToken)
                    ? string.Empty
                    : reader.GetString(displayNameOrdinal),
                ProfileImage = image
            };

        }

        public Task<User> UpdateAsync(int id, User entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }


        public Task<List<User>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Determines whether the signed-in user currently follows the target user.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user who may be following.</param>
        /// <param name="targetUserId">The unique identifier of the user who may be followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if a follow relationship exists from <paramref name="loggedInUserId"/> to
        /// <paramref name="targetUserId"/>; otherwise, <see langword="false"/>.
        /// </returns>
        public async Task<bool> IsFollowingAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            if (loggedInUserId == targetUserId)
            {
                return false;
            }

            //select 1 tells mysql not to read or send actual column data - just return the number 1.
            const string sql = @"
                    SELECT 1
                    FROM user_follows_user
                    WHERE from_user_id = @from_user_id
                      AND to_user_id = @to_user_id
                    LIMIT 1;";

            await using MySqlConnection connection = _db.Connect();

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@from_user_id", loggedInUserId);
            command.Parameters.AddWithValue("@to_user_id", targetUserId);

            //ExecuteScalar returns the first column of the first row in the result set. NO MATCHING ROW -> returns null. IF a matching row exists but the first column value is SQL NULL the value is represented as DBNull.
            //We used select 1, so it will return 1 if it exists but null if the row doesnt exist, and DBNull if the value in the first column is SQL NULL
            object? result = await command.ExecuteScalarAsync(cancellationToken);         
            return result is not null and not DBNull;
        }

        /// <summary>
        /// Creates a follow relationship from the signed-in user to the target user if it does not already exist.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user initiating the follow.</param>
        /// <param name="targetUserId">The unique identifier of the user being followed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if a new follow row was inserted; otherwise, <see langword="false"/>.
        /// </returns>
        public async Task<bool> FollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            if (loggedInUserId == targetUserId)
            {
                return false;
            }

            //Insert ignore - hvis der allerede findes en række med (from_user_id, to_user_id) returnerer den bare rowsaffected=0.
            const string sql = @"
                    INSERT IGNORE INTO user_follows_user (from_user_id, to_user_id)
                    VALUES (@from_user_id, @to_user_id);";

            await using MySqlConnection connection = _db.Connect();

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@from_user_id", loggedInUserId);
            command.Parameters.AddWithValue("@to_user_id", targetUserId);

            int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Removes an existing follow relationship from the signed-in user to the target user.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the user unfollowing.</param>
        /// <param name="targetUserId">The unique identifier of the user being unfollowed.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <see langword="true"/> if a follow row was deleted; otherwise, <see langword="false"/>.
        /// </returns>
        public async Task<bool> UnfollowAsync(int loggedInUserId, int targetUserId, CancellationToken cancellationToken)
        {
            if (loggedInUserId == targetUserId)
            {
                return false;
            }

            const string sql = @"
                    DELETE FROM user_follows_user
                    WHERE from_user_id = @from_user_id
                    AND to_user_id = @to_user_id;";

            await using MySqlConnection connection = _db.Connect();

            await using MySqlCommand command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@from_user_id", loggedInUserId);
            command.Parameters.AddWithValue("@to_user_id", targetUserId);

            int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Retrieves <see cref="UserSummary"/> objects for the specified active user IDs.
        /// </summary>
        /// <param name="userIds">The list of user IDs to look up.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A list of matching non-deleted <see cref="UserSummary"/> items.</returns>
        public async Task<List<UserSummary>> GetSummariesByIdsAsync(List<int> userIds, CancellationToken cancellationToken = default)
        {
            if (userIds is null || userIds.Count == 0)
            {
                return new List<UserSummary>();
            }

            List<int> distinctIds = userIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (distinctIds.Count == 0)
            {
                return new List<UserSummary>();
            }

            List<string> paramNames = new List<string>(distinctIds.Count);
            for (int i = 0; i < distinctIds.Count; i++)
            {
                paramNames.Add($"@id{i}");
            }

            string inClause = string.Join(", ", paramNames);

            string query = $"""
                SELECT
                    u.user_id AS id,
                    COALESCE(
                        p.name_of_organization,
                        CONCAT_WS(' ', s.first_name, s.last_name)
                    ) AS display_name,
                    i.image_id,
                    i.file_name,
                    i.alt_text,
                    i.created_at AS image_created_at
                FROM users u
                LEFT JOIN partners p ON p.user_id = u.user_id
                LEFT JOIN students s ON s.user_id = u.user_id
                LEFT JOIN images i ON i.image_id = u.image_id
                WHERE u.user_id IN ({inClause})
                  AND u.deleted_at IS NULL;
                """;

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);
            await using MySqlCommand cmd = new MySqlCommand(query, connection);

            for (int i = 0; i < distinctIds.Count; i++)
            {
                cmd.Parameters.Add(paramNames[i], MySqlDbType.Int32).Value = distinctIds[i];
            }

            List<UserSummary> results = new List<UserSummary>();

            await using DbDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);

            int idOrdinal = reader.GetOrdinal("id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int imageIdOrdinal = reader.GetOrdinal("image_id");
            int fileNameOrdinal = reader.GetOrdinal("file_name");
            int altTextOrdinal = reader.GetOrdinal("alt_text");
            int imageCreatedAtOrdinal = reader.GetOrdinal("image_created_at");

            while (await reader.ReadAsync(cancellationToken))
            {
                Image? image = null;
                if (!await reader.IsDBNullAsync(imageIdOrdinal, cancellationToken))
                {
                    image = new Image
                    {
                        Id = reader.GetInt32(imageIdOrdinal),
                        FileName = await reader.IsDBNullAsync(fileNameOrdinal, cancellationToken)
                            ? string.Empty
                            : reader.GetString(fileNameOrdinal),
                        AltText = await reader.IsDBNullAsync(altTextOrdinal, cancellationToken)
                            ? null
                            : reader.GetString(altTextOrdinal),
                        ImageData = Array.Empty<byte>(),
                        CreatedAt = reader.GetDateTime(imageCreatedAtOrdinal)
                    };
                }

                results.Add(new UserSummary
                {
                    Id = reader.GetInt32(idOrdinal),
                    DisplayName = await reader.IsDBNullAsync(displayNameOrdinal, cancellationToken)
                        ? string.Empty
                        : reader.GetString(displayNameOrdinal),
                    ProfileImage = image
                });
            }

            return results;
        }

        /// <summary>
        /// Søger efter aktive brugere (studerende og partnere) ud fra et søgeord og returnerer et pagineret resultat.
        /// </summary>
        /// <param name="options">Pagineringsindstillinger med ønsket sidenummer og sidestørrelse.</param>
        /// <param name="searchword">Søgeordet der matches mod organisationsnavn, fornavn, efternavn eller fulde navn.</param>
        /// <param name="cancellationToken">Token til annullering af den asynkrone operation.</param>
        /// <returns>
        /// Et <see cref="GenericPaginatedResult{T}"/> med matchende <see cref="UserSummary"/>-objekter for den aktuelle side samt samlet antal og pagineringsstatus.
        /// </returns>
        /// <exception cref="ArgumentNullException">Kastes hvis <paramref name="options"/> er <see langword="null"/>.</exception>
        public async Task<GenericPaginatedResult<UserSummary>> SearchUsersAsync(PaginationOptions options, string searchword, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);

            int pageNumber = options.PageNumber < 1 ? 1 : options.PageNumber;
            int pageSize = options.PageSize < 1 ? 20 : options.PageSize;

            if (string.IsNullOrWhiteSpace(searchword))
            {
                return new GenericPaginatedResult<UserSummary>(
                    items: new List<UserSummary>(),
                    hasMore: false,
                    totalCount: 0,
                    pageNumber: pageNumber,
                    pageSize: pageSize);
            }

            string trimmed = searchword.Trim();
            string escaped = EscapeLikePattern(trimmed);
            string pattern = $"%{escaped}%";
            int offset = (pageNumber - 1) * pageSize;

            //LIKE @pattern, betyder: "Find rækker, hvor teksten indeholder escaped et eller andet sted (i starten, midten eller slutningen)".
            //% (procent): Matcher 0, 1 eller mange vilkårlige tegn. Eksempel: 'Sof%' matcher "Sofie", "Sofus" og "Sof"
            const string baseJoinsAndFilter = """
            FROM users u
            LEFT JOIN partners p ON p.user_id = u.user_id
            LEFT JOIN students s ON s.user_id = u.user_id
            LEFT JOIN images i ON i.image_id = u.image_id
            WHERE u.deleted_at IS NULL
              AND (
                  COALESCE(p.name_of_organization, CONCAT_WS(' ', s.first_name, s.last_name)) LIKE @pattern ESCAPE '\\'
                  OR p.name_of_organization LIKE @pattern ESCAPE '\\'
                  OR s.first_name LIKE @pattern ESCAPE '\\'
                  OR s.last_name LIKE @pattern ESCAPE '\\'
              )
            """;

            string countQuery = $"SELECT COUNT(*) {baseJoinsAndFilter};";

            string dataQuery = $"""
            SELECT
                u.user_id AS id,
                COALESCE(
                    p.name_of_organization,
                    CONCAT_WS(' ', s.first_name, s.last_name)
                ) AS display_name,
                i.image_id,
                i.file_name,
                i.alt_text,
                i.created_at AS image_created_at
            {baseJoinsAndFilter}
            ORDER BY display_name ASC, u.user_id ASC
            LIMIT @limit OFFSET @offset;
            """;

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

            int totalCount;
            await using (MySqlCommand countCmd = new MySqlCommand(countQuery, connection))
            {
                countCmd.Parameters.Add("@pattern", MySqlDbType.VarChar, 255).Value = pattern;
                object? scalar = await countCmd.ExecuteScalarAsync(cancellationToken);
                totalCount = scalar is null || scalar is DBNull ? 0 : Convert.ToInt32(scalar);
            }

            List<UserSummary> results = new List<UserSummary>();

            if (totalCount > 0 && offset < totalCount)
            {
                await using MySqlCommand dataCmd = new MySqlCommand(dataQuery, connection);
                dataCmd.Parameters.Add("@pattern", MySqlDbType.VarChar, 255).Value = pattern;
                dataCmd.Parameters.Add("@limit", MySqlDbType.Int32).Value = pageSize;
                dataCmd.Parameters.Add("@offset", MySqlDbType.Int32).Value = offset;

                await using DbDataReader reader = await dataCmd.ExecuteReaderAsync(cancellationToken);

                int idOrdinal = reader.GetOrdinal("id");
                int displayNameOrdinal = reader.GetOrdinal("display_name");
                int imageIdOrdinal = reader.GetOrdinal("image_id");
                int fileNameOrdinal = reader.GetOrdinal("file_name");
                int altTextOrdinal = reader.GetOrdinal("alt_text");
                int imageCreatedAtOrdinal = reader.GetOrdinal("image_created_at");

                while (await reader.ReadAsync(cancellationToken))
                {
                    Image? image = null;
                    if (!await reader.IsDBNullAsync(imageIdOrdinal, cancellationToken))
                    {
                        image = new Image
                        {
                            Id = reader.GetInt32(imageIdOrdinal),
                            FileName = await reader.IsDBNullAsync(fileNameOrdinal, cancellationToken)
                                ? string.Empty
                                : reader.GetString(fileNameOrdinal),
                            AltText = await reader.IsDBNullAsync(altTextOrdinal, cancellationToken)
                                ? null
                                : reader.GetString(altTextOrdinal),
                            ImageData = Array.Empty<byte>(),
                            CreatedAt = await reader.IsDBNullAsync(imageCreatedAtOrdinal, cancellationToken)
                                ? DateTime.MinValue
                                : reader.GetDateTime(imageCreatedAtOrdinal)
                        };
                    }

                    results.Add(new UserSummary
                    {
                        Id = reader.GetInt32(idOrdinal),
                        DisplayName = await reader.IsDBNullAsync(displayNameOrdinal, cancellationToken)
                            ? string.Empty
                            : reader.GetString(displayNameOrdinal),
                        ProfileImage = image
                    });
                }
            }

            bool hasMore = (offset + results.Count) < totalCount;

            return new GenericPaginatedResult<UserSummary>(
                items: results,
                hasMore: hasMore,
                totalCount: totalCount,
                pageNumber: pageNumber,
                pageSize: pageSize);

        }

        // <summary>
        /// Escaper specialtegn i et SQL <c>LIKE</c>-mønster (<c>\</c>, <c>%</c> og <c>_</c>), så brugerinput tolkes bogstaveligt.
        /// </summary>
        /// <param name="input">Den rå søgetekst der skal escapes.</param>
        /// <returns>En streng hvor <c>\</c>, <c>%</c> og <c>_</c> er foranstillet med <c>\</c>.</returns>
        private static string EscapeLikePattern(string input) =>
        input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        /// <summary>
        /// Retrieves a summary view of a single active user by their unique identifier,
        /// including display name and profile image metadata.
        /// </summary>
        /// <param name="id">The unique identifier of the user to retrieve.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="UserSummary"/> for the matching active user, or <see langword="null"/>
        /// if no active user exists with the specified identifier.
        /// </returns>
        public async Task<UserSummary?> GetSummaryByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return null;
            }

            const string query = """
                    SELECT
                        u.user_id AS id,
                        COALESCE(
                            p.name_of_organization,
                            CONCAT_WS(' ', s.first_name, s.last_name)
                        ) AS display_name,
                        i.image_id,
                        i.file_name,
                        i.alt_text,
                        i.created_at AS image_created_at
                    FROM users u
                    LEFT JOIN partners p ON p.user_id = u.user_id
                    LEFT JOIN students s ON s.user_id = u.user_id
                    LEFT JOIN images i ON i.image_id = u.image_id
                    WHERE u.user_id = @id
                      AND u.deleted_at IS NULL
                    LIMIT 1;
                    """;

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);
            await using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.Add("@id", MySqlDbType.Int32).Value = id;

            await using DbDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            int idOrdinal = reader.GetOrdinal("id");
            int displayNameOrdinal = reader.GetOrdinal("display_name");
            int imageIdOrdinal = reader.GetOrdinal("image_id");
            int fileNameOrdinal = reader.GetOrdinal("file_name");
            int altTextOrdinal = reader.GetOrdinal("alt_text");
            int imageCreatedAtOrdinal = reader.GetOrdinal("image_created_at");

            Image? image = null;
            if (!await reader.IsDBNullAsync(imageIdOrdinal, cancellationToken))
            {
                image = new Image
                {
                    Id = reader.GetInt32(imageIdOrdinal),
                    FileName = await reader.IsDBNullAsync(fileNameOrdinal, cancellationToken)
                        ? string.Empty
                        : reader.GetString(fileNameOrdinal),
                    AltText = await reader.IsDBNullAsync(altTextOrdinal, cancellationToken)
                        ? null
                        : reader.GetString(altTextOrdinal),
                    ImageData = Array.Empty<byte>(),
                    CreatedAt = reader.GetDateTime(imageCreatedAtOrdinal)
                };
            }

            return new UserSummary
            {
                Id = reader.GetInt32(idOrdinal),
                DisplayName = await reader.IsDBNullAsync(displayNameOrdinal, cancellationToken)
                    ? string.Empty
                    : reader.GetString(displayNameOrdinal),
                ProfileImage = image
            };
        }

      
    }
    
}
