using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;

namespace SocialMediaAppLibrary.Repositories
{
    /// <summary>
    /// Repository responsible for persisting and managing private messages in MySQL.
    /// </summary>
    public class MessageRepository: IMessageRepository
    {

        private readonly IDbConnect _dbConnect;

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageRepository"/> class.
        /// </summary>
        /// <param name="dbConnect">Database connection provider used to open MySQL connections.</param>
        public MessageRepository(IDbConnect dbConnect)
        {
            _dbConnect = dbConnect;
        }

        /// <summary>
        /// Inserts a new private message from the logged-in user to the target user.
        /// </summary>
        /// <param name="loggedInId">The ID of the user sending the message (<c>from_user_id</c>).</param>
        /// <param name="targetId">The ID of the user receiving the message (<c>to_user_id</c>).</param>
        /// <param name="content">The text content of the message.</param>
        /// <param name="cancellation">Token used to cancel the asynchronous database operation.</param>
        /// <returns>
        /// <see langword="true"/> if at least one row was inserted into <c>private_messages</c>;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        public async Task<bool> SendMessageAsync (int loggedInId, int targetId, string content, CancellationToken cancellation)
        {
            if (loggedInId <= 0 || targetId <= 0 || string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            await using MySqlConnection connection = _dbConnect.Connect();

            const string query = """
                INSERT INTO private_messages (from_user_id, to_user_id, content)
                VALUES (@loggedInId, @targetId, @content);
                """;

            await using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@loggedInId", loggedInId);
            cmd.Parameters.AddWithValue("@targetId", targetId);
            cmd.Parameters.AddWithValue("@content", content.Trim());

            int rowsAffected = await cmd.ExecuteNonQueryAsync(cancellation);
            return rowsAffected > 0;
        }

        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a paginated list of messages between the logged-in user and a target user,
        /// masking soft-deleted users with a fallback display name and a <see langword="null"/> avatar URL.
        /// </summary>
        /// <param name="loggedInId">The identifier of the currently authenticated user.</param>
        /// <param name="targetId">The identifier of the other participant in the conversation.</param>
        /// <param name="options">Pagination settings specifying the requested page number and page size.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous database operation.</param>
        /// <returns>A paginated result containing <see cref="MessageThreadViewModel"/> items for the requested page.</returns>
        public async Task<GenericPaginatedResult<MessageThreadViewModel>> GetListByIdAsync(
            int loggedInId,
            int targetId,
            PaginationOptions options,
            CancellationToken cancellationToken)
        {
            int pageNumber = options.PageNumber < 1 ? 1 : options.PageNumber;
            int pageSize = options.PageSize;
            int offset = (pageNumber - 1) * pageSize;

            const string whereClause = """
                WHERE pm.deleted_at IS NULL
                  AND (
                        (pm.from_user_id = @loggedInId AND pm.to_user_id = @targetId)
                     OR (pm.from_user_id = @targetId AND pm.to_user_id = @loggedInId)
                      )
                """;

            const string countSql = $"""
                SELECT COUNT(*)
                FROM private_messages pm
                {whereClause};
                """;

            const string selectSql = $"""
                SELECT
                    pm.message_id,
                    pm.from_user_id,
                    pm.to_user_id,
                    pm.content,
                    pm.created_at,
                    pm.read_at,
                    pm.deleted_at,

                    s.user_id                AS sender_user_id,
                    s.deleted_at             AS sender_deleted_at,
                    ss.first_name            AS sender_first_name,
                    ss.last_name             AS sender_last_name,
                    sp.name_of_organization  AS sender_org_name,
                    si.image_id              AS sender_img_id,
                    si.file_name             AS sender_img_file_name,

                    r.user_id                AS receiver_user_id,
                    r.deleted_at             AS receiver_deleted_at,
                    rs.first_name            AS receiver_first_name,
                    rs.last_name             AS receiver_last_name,
                    rp.name_of_organization  AS receiver_org_name,
                    ri.image_id              AS receiver_img_id,
                    ri.file_name             AS receiver_img_file_name
                FROM private_messages pm
                LEFT JOIN users s
                    ON s.user_id = pm.from_user_id
                LEFT JOIN students ss
                    ON ss.user_id = s.user_id
                LEFT JOIN partners sp
                    ON sp.user_id = s.user_id
                LEFT JOIN images si
                    ON si.image_id = s.image_id
                LEFT JOIN users r
                    ON r.user_id = pm.to_user_id
                LEFT JOIN students rs
                    ON rs.user_id = r.user_id
                LEFT JOIN partners rp
                    ON rp.user_id = r.user_id
                LEFT JOIN images ri
                    ON ri.image_id = r.image_id
                {whereClause}
                ORDER BY pm.created_at DESC, pm.message_id DESC
                LIMIT @pageSize OFFSET @offset;
                """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            int totalCount;
            await using (MySqlCommand countCmd = new MySqlCommand(countSql, connection))
            {
                countCmd.Parameters.Add("@loggedInId", MySqlDbType.Int32).Value = loggedInId;
                countCmd.Parameters.Add("@targetId", MySqlDbType.Int32).Value = targetId;

                object? countObj = await countCmd.ExecuteScalarAsync(cancellationToken);
                totalCount = countObj != null && countObj != DBNull.Value
                    ? Convert.ToInt32(countObj)
                    : 0;
            }

            List<MessageThreadViewModel> items = new List<MessageThreadViewModel>();

            if (pageSize > 0 && totalCount > 0)
            {
                await using MySqlCommand selectCmd = new MySqlCommand(selectSql, connection);
                selectCmd.Parameters.Add("@loggedInId", MySqlDbType.Int32).Value = loggedInId;
                selectCmd.Parameters.Add("@targetId", MySqlDbType.Int32).Value = targetId;
                selectCmd.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                selectCmd.Parameters.Add("@offset", MySqlDbType.Int32).Value = offset;

                await using DbDataReader reader = await selectCmd.ExecuteReaderAsync(cancellationToken);

                int ordId = reader.GetOrdinal("message_id");
                int ordFromId = reader.GetOrdinal("from_user_id");
                int ordToId = reader.GetOrdinal("to_user_id");
                int ordContent = reader.GetOrdinal("content");
                int ordCreatedAt = reader.GetOrdinal("created_at");
                int ordReadAt = reader.GetOrdinal("read_at");

                int ordSenderId = reader.GetOrdinal("sender_user_id");
                int ordSenderDeletedAt = reader.GetOrdinal("sender_deleted_at");
                int ordSenderFirst = reader.GetOrdinal("sender_first_name");
                int ordSenderLast = reader.GetOrdinal("sender_last_name");
                int ordSenderOrg = reader.GetOrdinal("sender_org_name");
                int ordSenderImgId = reader.GetOrdinal("sender_img_id");
                int ordSenderImgFileName = reader.GetOrdinal("sender_img_file_name");

                int ordReceiverId = reader.GetOrdinal("receiver_user_id");
                int ordReceiverDeletedAt = reader.GetOrdinal("receiver_deleted_at");
                int ordReceiverFirst = reader.GetOrdinal("receiver_first_name");
                int ordReceiverLast = reader.GetOrdinal("receiver_last_name");
                int ordReceiverOrg = reader.GetOrdinal("receiver_org_name");
                int ordReceiverImgId = reader.GetOrdinal("receiver_img_id");
                int ordReceiverImgFileName = reader.GetOrdinal("receiver_img_file_name");

                while (await reader.ReadAsync(cancellationToken))
                {
                    bool isSenderDeleted = await reader.IsDBNullAsync(ordSenderId, cancellationToken)
                        || !await reader.IsDBNullAsync(ordSenderDeletedAt, cancellationToken);

                    string senderDisplayName = isSenderDeleted
                        ? "slettet bruger"
                        : await BuildDisplayNameAsync(reader, ordSenderFirst, ordSenderLast, ordSenderOrg, cancellationToken);

                    string? senderAvatarUrl = isSenderDeleted
                        ? null
                        : await BuildAvatarUrlAsync(reader, ordSenderImgId, ordSenderImgFileName, cancellationToken);

                    bool isReceiverDeleted = await reader.IsDBNullAsync(ordReceiverId, cancellationToken)
                        || !await reader.IsDBNullAsync(ordReceiverDeletedAt, cancellationToken);

                    string receiverDisplayName = isReceiverDeleted
                        ? "slettet bruger"
                        : await BuildDisplayNameAsync(reader, ordReceiverFirst, ordReceiverLast, ordReceiverOrg, cancellationToken);

                    string? receiverAvatarUrl = isReceiverDeleted
                        ? null
                        : await BuildAvatarUrlAsync(reader, ordReceiverImgId, ordReceiverImgFileName, cancellationToken);

                    items.Add(new MessageThreadViewModel
                    {
                        MessageId = reader.GetInt32(ordId),
                        Content = await reader.IsDBNullAsync(ordContent, cancellationToken)
                            ? string.Empty
                            : reader.GetString(ordContent),
                        CreatedAt = reader.GetDateTime(ordCreatedAt),
                        ReadAt = await reader.IsDBNullAsync(ordReadAt, cancellationToken)
                            ? null
                            : reader.GetDateTime(ordReadAt),

                        SenderId = await reader.IsDBNullAsync(ordSenderId, cancellationToken)
                            ? reader.GetInt32(ordFromId)
                            : reader.GetInt32(ordSenderId),
                        SenderDisplayName = senderDisplayName,
                        SenderAvatarUrl = senderAvatarUrl,
                        IsSenderDeleted = isSenderDeleted,

                        ReceiverId = await reader.IsDBNullAsync(ordReceiverId, cancellationToken)
                            ? reader.GetInt32(ordToId)
                            : reader.GetInt32(ordReceiverId),
                        ReceiverDisplayName = receiverDisplayName,
                        ReceiverAvatarUrl = receiverAvatarUrl,
                        IsReceiverDeleted = isReceiverDeleted
                    });
                }
            }

            bool hasMore = pageSize > 0 && (offset + items.Count) < totalCount;

            return new GenericPaginatedResult<MessageThreadViewModel>(
                items,
                hasMore,
                totalCount,
                pageNumber,
                pageSize);
        }

        /// <summary>
        /// Builds the relative image URL containing both the image ID and file name,
        /// or returns <see langword="null"/> if either value is missing.
        /// </summary>
        private static async Task<string?> BuildAvatarUrlAsync(
            DbDataReader reader,
            int ordImgId,
            int ordFileName,
            CancellationToken cancellationToken)
        {
            if (await reader.IsDBNullAsync(ordImgId, cancellationToken) ||
                await reader.IsDBNullAsync(ordFileName, cancellationToken))
            {
                return null;
            }

            int imageId = reader.GetInt32(ordImgId);
            string fileName = reader.GetString(ordFileName).Trim();

            if (imageId <= 0 || string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            return $"/Images/{imageId}/{Uri.EscapeDataString(fileName)}";
        }

        /// <summary>
        /// Resolves a user's display name from joined partner or student columns, preferring the organization name when available.
        /// </summary>
        /// <param name="reader">The active data reader positioned at the current row.</param>
        /// <param name="ordFirstName">Column ordinal for the student's first name.</param>
        /// <param name="ordLastName">Column ordinal for the student's last name.</param>
        /// <param name="ordOrgName">Column ordinal for the partner's organization name.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous reader checks.</param>
        /// <returns>
        /// The trimmed organization name if non-empty; otherwise, the trimmed combination of first and last name.
        /// </returns>
        private static async Task<string> BuildDisplayNameAsync(
            DbDataReader reader,
            int ordFirstName,
            int ordLastName,
            int ordOrgName,
            CancellationToken cancellationToken)
        {
            if (!await reader.IsDBNullAsync(ordOrgName, cancellationToken))
            {
                string orgName = reader.GetString(ordOrgName).Trim();
                if (!string.IsNullOrWhiteSpace(orgName))
                {
                    return orgName;
                }
            }

            string firstName = await reader.IsDBNullAsync(ordFirstName, cancellationToken)
                ? string.Empty
                : reader.GetString(ordFirstName).Trim();

            string lastName = await reader.IsDBNullAsync(ordLastName, cancellationToken)
                ? string.Empty
                : reader.GetString(ordLastName).Trim();

            return $"{firstName} {lastName}".Trim();
        }

        /// <summary>
        /// Retrieves a paginated list of active private message conversations for the specified user,
        /// ordered by the most recent message in each conversation.
        /// </summary>
        /// <param name="loggedInUserId">The unique identifier of the currently logged-in user.</param>
        /// <param name="pagination">The pagination options specifying the page number and page size.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing <see cref="ConversationViewModel"/> items
        /// for the requested page, along with total conversation count and pagination metadata.
        /// </returns>
        public async Task<GenericPaginatedResult<ConversationViewModel>> GetConversationsAsync(
            int loggedInUserId,
            PaginationOptions pagination,
            CancellationToken cancellationToken = default)
        {
            int pageNumber = pagination.PageNumber < 1 ? 1 : pagination.PageNumber;
            int pageSize = pagination.PageSize < 1 ? 10 : pagination.PageSize;
            int offset = (pageNumber - 1) * pageSize;

            const string countQuery = """
                SELECT COUNT(*)
                FROM (
                    SELECT DISTINCT
                        CASE
                            WHEN pm.from_user_id = @loggedInUserId THEN pm.to_user_id
                            ELSE pm.from_user_id
                        END AS target_user_id
                    FROM private_messages pm
                    WHERE (pm.from_user_id = @loggedInUserId OR pm.to_user_id = @loggedInUserId)
                        AND pm.deleted_at IS NULL
                ) AS active_conversations;
                """;

            const string pageQuery = """
                WITH RankedMessages AS (
                    SELECT
                        pm.message_id,
                        pm.from_user_id,
                        pm.to_user_id,
                        CASE
                            WHEN pm.from_user_id = @loggedInUserId THEN pm.to_user_id
                            ELSE pm.from_user_id
                        END AS target_user_id,
                        pm.content,
                        pm.created_at,
                        pm.read_at,
                        ROW_NUMBER() OVER (
                            PARTITION BY
                                CASE
                                    WHEN pm.from_user_id = @loggedInUserId THEN pm.to_user_id
                                    ELSE pm.from_user_id
                                END
                            ORDER BY pm.created_at DESC, pm.message_id DESC
                        ) AS rn
                    FROM private_messages pm
                    WHERE (pm.from_user_id = @loggedInUserId OR pm.to_user_id = @loggedInUserId)
                        AND pm.deleted_at IS NULL
                )
                SELECT
                    rm.target_user_id,
                    u.deleted_at AS target_deleted_at,
                    COALESCE(
                        p.name_of_organization,
                        CONCAT_WS(' ', s.first_name, s.last_name)
                    ) AS target_display_name,
                    i.image_id,
                    i.file_name,
                    rm.content AS last_message_text,
                    rm.created_at AS last_message_at,
                    CASE
                        WHEN rm.from_user_id = rm.target_user_id AND rm.read_at IS NULL THEN 1
                        ELSE 0
                    END AS is_unread
                FROM RankedMessages rm
                LEFT JOIN users u
                    ON u.user_id = rm.target_user_id
                LEFT JOIN partners p
                    ON p.user_id = u.user_id
                LEFT JOIN students s
                    ON s.user_id = u.user_id
                LEFT JOIN images i
                    ON i.image_id = u.image_id
                WHERE rm.rn = 1
                ORDER BY rm.created_at DESC, rm.message_id DESC
                LIMIT @pageSize OFFSET @offset;
                """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            int totalCount;
            await using (MySqlCommand countCmd = new MySqlCommand(countQuery, connection))
            {
                countCmd.Parameters.Add("@loggedInUserId", MySqlDbType.Int32).Value = loggedInUserId;
                object? scalar = await countCmd.ExecuteScalarAsync(cancellationToken);
                totalCount = Convert.ToInt32(scalar ?? 0);
            }

            var items = new List<ConversationViewModel>();

            await using (MySqlCommand pageCmd = new MySqlCommand(pageQuery, connection))
            {
                pageCmd.Parameters.Add("@loggedInUserId", MySqlDbType.Int32).Value = loggedInUserId;
                pageCmd.Parameters.Add("@pageSize", MySqlDbType.Int32).Value = pageSize;
                pageCmd.Parameters.Add("@offset", MySqlDbType.Int32).Value = offset;

                await using DbDataReader reader = await pageCmd.ExecuteReaderAsync(cancellationToken);

                int targetIdOrd = reader.GetOrdinal("target_user_id");
                int targetDeletedAtOrd = reader.GetOrdinal("target_deleted_at");
                int displayNameOrd = reader.GetOrdinal("target_display_name");
                int imageIdOrd = reader.GetOrdinal("image_id");
                int fileNameOrd = reader.GetOrdinal("file_name");
                int textOrd = reader.GetOrdinal("last_message_text");
                int createdAtOrd = reader.GetOrdinal("last_message_at");
                int isUnreadOrd = reader.GetOrdinal("is_unread");

                while (await reader.ReadAsync(cancellationToken))
                {
                    int targetId = reader.GetInt32(targetIdOrd);
                    bool isTargetDeleted = !await reader.IsDBNullAsync(targetDeletedAtOrd, cancellationToken);

                    string displayName;
                    string? avatarUrl = null;

                    if (isTargetDeleted)
                    {
                        displayName = "slettet bruger";
                    }
                    else
                    {
                        displayName = await reader.IsDBNullAsync(displayNameOrd, cancellationToken)
                            ? $"User #{targetId}"
                            : reader.GetString(displayNameOrd);

                        avatarUrl = await BuildAvatarUrlAsync(reader, imageIdOrd, fileNameOrd, cancellationToken);
                    }

                    items.Add(new ConversationViewModel
                    {
                        TargetId = targetId,
                        TargetDisplayName = displayName,
                        AvatarUrl = avatarUrl,
                        LastMessageText = await reader.IsDBNullAsync(textOrd, cancellationToken)
                            ? string.Empty
                            : reader.GetString(textOrd),
                        LastMessageAt = reader.GetDateTime(createdAtOrd),
                        IsUnread = reader.GetInt32(isUnreadOrd) == 1
                    });
                }
            }

            bool hasMore = (pageNumber * pageSize) < totalCount;

            return new GenericPaginatedResult<ConversationViewModel>(
                items: items,
                hasMore: hasMore,
                totalCount: totalCount,
                pageNumber: pageNumber,
                pageSize: pageSize
            );
        }

        /// <inheritdoc />
        public async Task<bool> MessagesReadAsync(List<int> privateMessageIds, CancellationToken cancellationToken)
        {
            if (privateMessageIds is null || privateMessageIds.Count == 0)
            {
                return true;
            }

            var distinctIds = privateMessageIds.Distinct().ToList();
            var paramNames = new List<string>(distinctIds.Count);

            for (int i = 0; i < distinctIds.Count; i++)
            {
                paramNames.Add($"@id{i}");
            }

            string query = $@"
                UPDATE private_messages
                SET read_at = COALESCE(read_at, UTC_TIMESTAMP(6))
                WHERE message_id IN ({string.Join(", ", paramNames)})
                  AND deleted_at IS NULL;";

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
            await using MySqlCommand command = new MySqlCommand(query, connection);

            for (int i = 0; i < distinctIds.Count; i++)
            {
                command.Parameters.AddWithValue(paramNames[i], distinctIds[i]);
            }

            int affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
            return affectedRows > 0;
        }

        /// <inheritdoc/>
        public async Task<int> GetUnreadCountAsync(int loggedInUserId, CancellationToken cancellationToken)
        {
            if (loggedInUserId <= 0)
            {
                return 0;
            }

            const string query = @"
                SELECT COUNT(*)
                FROM private_messages
                WHERE to_user_id = @loggedInUserId
                  AND read_at IS NULL
                  AND deleted_at IS NULL;";

            await using var connection = await _dbConnect.ConnectAsync(cancellationToken);
            await using var command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@loggedInUserId", loggedInUserId);

            object? scalarResult = await command.ExecuteScalarAsync(cancellationToken);

            if (scalarResult is null || scalarResult == DBNull.Value)
            {
                return 0;
            }

            return Convert.ToInt32(scalarResult);
        }
    }
    
}
