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
        public Task<PrivateMessage> WriteAsync(PrivateMessage entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
        public Task<PrivateMessage> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<List<PrivateMessage>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
       
        public Task<PrivateMessage?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }       

        public Task<PrivateMessage> UpdateAsync(int id, PrivateMessage entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Retrieves a paginated list of non-deleted private messages exchanged between the logged-in user and the target user.
        /// </summary>
        /// <param name="loggedInId">The ID of the currently authenticated user.</param>
        /// <param name="targetId">The ID of the other user in the conversation.</param>
        /// <param name="options">Pagination settings specifying the page number and page size.</param>
        /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing matching <see cref="PrivateMessage"/> items and pagination metadata.
        /// </returns>
        public async Task<GenericPaginatedResult<PrivateMessage>> GetListByIdAsync(int loggedInId, int targetId, PaginationOptions options, CancellationToken cancellationToken)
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

                    s.user_id             AS sender_user_id,
                    ss.first_name         AS sender_first_name,
                    ss.last_name          AS sender_last_name,
                    sp.name_of_organization  AS sender_org_name,
                    si.image_id           AS sender_img_id,
                    si.file_name          AS sender_img_file_name,
                    si.alt_text           AS sender_img_alt_text,
                    si.height             AS sender_img_height,
                    si.width              AS sender_img_width,
                    si.file_size          AS sender_img_file_size,
                    si.created_at         AS sender_img_created_at,

                    r.user_id             AS receiver_user_id,
                    rs.first_name         AS receiver_first_name,
                    rs.last_name          AS receiver_last_name,
                    rp.name_of_organization  AS receiver_org_name,
                    ri.image_id           AS receiver_img_id,
                    ri.file_name          AS receiver_img_file_name,
                    ri.alt_text           AS receiver_img_alt_text,
                    ri.height             AS receiver_img_height,
                    ri.width              AS receiver_img_width,
                    ri.file_size          AS receiver_img_file_size,
                    ri.created_at         AS receiver_img_created_at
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

            List<PrivateMessage> messages = new List<PrivateMessage>();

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
                int ordDeletedAt = reader.GetOrdinal("deleted_at");

                int ordSenderId = reader.GetOrdinal("sender_user_id");
                int ordSenderFirst = reader.GetOrdinal("sender_first_name");
                int ordSenderLast = reader.GetOrdinal("sender_last_name");
                int ordSenderOrg = reader.GetOrdinal("sender_org_name");
                int ordSenderImgId = reader.GetOrdinal("sender_img_id");
                int ordSenderImgFileName = reader.GetOrdinal("sender_img_file_name");
                int ordSenderImgAltText = reader.GetOrdinal("sender_img_alt_text");
                int ordSenderImgHeight = reader.GetOrdinal("sender_img_height");
                int ordSenderImgWidth = reader.GetOrdinal("sender_img_width");
                int ordSenderImgFileSize = reader.GetOrdinal("sender_img_file_size");
                int ordSenderImgCreatedAt = reader.GetOrdinal("sender_img_created_at");

                int ordReceiverId = reader.GetOrdinal("receiver_user_id");
                int ordReceiverFirst = reader.GetOrdinal("receiver_first_name");
                int ordReceiverLast = reader.GetOrdinal("receiver_last_name");
                int ordReceiverOrg = reader.GetOrdinal("receiver_org_name");
                int ordReceiverImgId = reader.GetOrdinal("receiver_img_id");
                int ordReceiverImgFileName = reader.GetOrdinal("receiver_img_file_name");
                int ordReceiverImgAltText = reader.GetOrdinal("receiver_img_alt_text");
                int ordReceiverImgHeight = reader.GetOrdinal("receiver_img_height");
                int ordReceiverImgWidth = reader.GetOrdinal("receiver_img_width");
                int ordReceiverImgFileSize = reader.GetOrdinal("receiver_img_file_size");
                int ordReceiverImgCreatedAt = reader.GetOrdinal("receiver_img_created_at");

                while (await reader.ReadAsync(cancellationToken))
                {
                    Image? senderImage = await ReadJoinedImageAsync(
                        reader,
                        ordSenderImgId,
                        ordSenderImgFileName,
                        ordSenderImgAltText,
                        ordSenderImgHeight,
                        ordSenderImgWidth,
                        ordSenderImgFileSize,
                        ordSenderImgCreatedAt,
                        cancellationToken);

                    Image? receiverImage = await ReadJoinedImageAsync(
                        reader,
                        ordReceiverImgId,
                        ordReceiverImgFileName,
                        ordReceiverImgAltText,
                        ordReceiverImgHeight,
                        ordReceiverImgWidth,
                        ordReceiverImgFileSize,
                        ordReceiverImgCreatedAt,
                        cancellationToken);

                    string senderDisplayName = await BuildDisplayNameAsync(
                        reader, ordSenderFirst, ordSenderLast, ordSenderOrg, cancellationToken);

                    string receiverDisplayName = await BuildDisplayNameAsync(
                        reader, ordReceiverFirst, ordReceiverLast, ordReceiverOrg, cancellationToken);

                    bool senderIsOnboarded = !string.IsNullOrWhiteSpace(senderDisplayName);
                    bool receiverIsOnboarded = !string.IsNullOrWhiteSpace(receiverDisplayName);

                    UserSummary sender = new UserSummary
                    {
                        Id = await reader.IsDBNullAsync(ordSenderId, cancellationToken)
                            ? reader.GetInt32(ordFromId)
                            : reader.GetInt32(ordSenderId),
                        DisplayName = senderDisplayName,
                        ProfileImage = senderImage,
                        isOnboarded = senderIsOnboarded
                    };

                    UserSummary receiver = new UserSummary
                    {
                        Id = await reader.IsDBNullAsync(ordReceiverId, cancellationToken)
                            ? reader.GetInt32(ordToId)
                            : reader.GetInt32(ordReceiverId),
                        DisplayName = receiverDisplayName,
                        ProfileImage = receiverImage,
                        isOnboarded = receiverIsOnboarded
                    };

                    messages.Add(new PrivateMessage
                    {
                        Id = reader.GetInt32(ordId),
                        Content = await reader.IsDBNullAsync(ordContent, cancellationToken)
                            ? string.Empty
                            : reader.GetString(ordContent),
                        Sender = sender,
                        Receiver = receiver,
                        CreatedAt = reader.GetDateTime(ordCreatedAt),
                        ReadAt = await reader.IsDBNullAsync(ordReadAt, cancellationToken)
                            ? null
                            : reader.GetDateTime(ordReadAt),
                        DeletedAt = await reader.IsDBNullAsync(ordDeletedAt, cancellationToken)
                            ? null
                            : reader.GetDateTime(ordDeletedAt)
                    });
                }
            }

            bool hasMore = pageSize > 0 && (offset + messages.Count) < totalCount;

            return new GenericPaginatedResult<PrivateMessage>(
                messages,
                hasMore,
                totalCount,
                pageNumber,
                pageSize);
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
        /// Hydrates an <see cref="Image"/> model from joined image columns on the current data reader row.
        /// </summary>
        /// <param name="reader">The active data reader positioned at the current row.</param>
        /// <param name="ordImgId">Column ordinal for the image ID.</param>
        /// <param name="ordFileName">Column ordinal for the image file name.</param>
        /// <param name="ordAltText">Column ordinal for the image alternative text.</param>
        /// <param name="ordHeight">Column ordinal for the image height in pixels.</param>
        /// <param name="ordWidth">Column ordinal for the image width in pixels.</param>
        /// <param name="ordFileSize">Column ordinal for the image file size.</param>
        /// <param name="ordImgCreatedAt">Column ordinal for the image creation timestamp.</param>
        /// <param name="cancellationToken">Token used to cancel asynchronous reader checks.</param>
        /// <returns>
        /// A populated <see cref="Image"/> instance, or <see langword="null"/> if the image ID column is <see cref="DBNull"/>.
        /// </returns>
        private static async Task<Image?> ReadJoinedImageAsync(
            DbDataReader reader,
            int ordImgId,
            int ordFileName,
            int ordAltText,
            int ordHeight,
            int ordWidth,
            int ordFileSize,
            int ordImgCreatedAt,
            CancellationToken cancellationToken)
        {
            if (await reader.IsDBNullAsync(ordImgId, cancellationToken))
            {
                return null;
            }

            return new Image
            {
                Id = reader.GetInt32(ordImgId),
                FileName = await reader.IsDBNullAsync(ordFileName, cancellationToken)
                    ? string.Empty
                    : reader.GetString(ordFileName),
                AltText = await reader.IsDBNullAsync(ordAltText, cancellationToken)
                    ? null
                    : reader.GetString(ordAltText),
                Height = await reader.IsDBNullAsync(ordHeight, cancellationToken)
                    ? 0
                    : reader.GetInt32(ordHeight),
                Width = await reader.IsDBNullAsync(ordWidth, cancellationToken)
                    ? 0
                    : reader.GetInt32(ordWidth),
                FileSize = await reader.IsDBNullAsync(ordFileSize, cancellationToken)
                    ? 0
                    : reader.GetInt32(ordFileSize),
                CreatedAt = reader.GetDateTime(ordImgCreatedAt)
            };
        }
    }
    
}
