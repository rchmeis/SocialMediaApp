using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;
using SocialMediaAppLibrary.Repositories.Interfaces;
using MySql.Data.MySqlClient;
using System.Threading;
using System.Security.Cryptography;
using System.Data.Common;
using Microsoft.AspNetCore.Http;

namespace SocialMediaAppLibrary.Repositories
{
    /// <summary>
    /// Provides MySQL data access operations for <see cref="UserAuthentication"/> records.
    /// </summary>
    public class UserAuthenticationRepository : IUserAuthenticationRepository
    {

        private readonly IDbConnect _db;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserAuthenticationRepository"/> class.
        /// </summary>
        /// <param name="dbConnect">The database connection provider used to open MySQL connections.</param>
        public UserAuthenticationRepository(IDbConnect dbConnect)
        {
            _db = dbConnect;
        }

        /// <summary>
        /// Checks whether an account already exists with the specified email address or username
        /// in a single database query.
        /// </summary>
        /// <param name="email">The email address candidate to check for duplicates.</param>
        /// <param name="username">The username candidate to check for duplicates.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="DuplicateAccountCheck"/> indicating whether the email and/or username
        /// already exists in the <c>user_authentications</c> table.
        /// </returns>
        public async Task<DuplicateAccountCheck> CheckDuplicateAccountAsync(string email, string username, CancellationToken cancellationToken=default)
        {
            string normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
            string normalizedUsername = (username ?? string.Empty).Trim().ToLowerInvariant();

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

            string query = """
                            SELECT
                                EXISTS(
                                    SELECT 1
                                    FROM user_authentications
                                    WHERE LOWER(email) = (@Email)
                                    AND deleted_at IS NULL
                                ) AS email_exists,
                                EXISTS(
                                    SELECT 1
                                    FROM user_authentications
                                    WHERE LOWER(username) = (@Username)
                                    AND deleted_at IS NULL
                                ) AS username_exists;
                            """;

            await using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Email", normalizedEmail);
            cmd.Parameters.AddWithValue("@Username", normalizedUsername);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return new DuplicateAccountCheck(false, false);
            }

            int emailOrdinal = reader.GetOrdinal("email_exists");
            int usernameOrdinal = reader.GetOrdinal("username_exists");

            bool emailExists = !await reader.IsDBNullAsync(emailOrdinal)
                && reader.GetBoolean(emailOrdinal);

            bool usernameExists = !await reader.IsDBNullAsync(usernameOrdinal)
                && reader.GetBoolean(usernameOrdinal);

            return new DuplicateAccountCheck(emailExists, usernameExists);
        }


        /// <summary>
        /// Retrieves a <see cref="UserAuthentication"/> record matching either the given email address or username.
        /// </summary>
        /// <param name="input">The email address or username to look up.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The matching <see cref="UserAuthentication"/> instance if found; otherwise, <see langword="null"/>.
        /// </returns>
        public async Task<UserAuthentication?> GetByEmailOrUsernameAsync(string input, CancellationToken cancellationToken=default)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);
            const string query = """
                SELECT
                        user_authentication_id,
                        username,
                        email,
                        password_hash,
                        is_verified,
                        role,
                        created_at,
                        deleted_at
                FROM user_authentications
                WHERE email = @input OR username = @input AND deleted_at IS NULL
                LIMIT 1;
                """;

            using MySqlCommand cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@input", input.Trim());
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            //because we use await cmd.ExecuteReaderAsync, the type of reader changes to DbDataReader which only takes an int column index! thats why we cant use GetString(string) as we do with cmd.ExecuteReader();
            int deletedAtOrdinal = reader.GetOrdinal("deleted_at");
            int idOrdinal = reader.GetOrdinal("user_authentication_id");
            int usernameOrdinal = reader.GetOrdinal("username");
            int emailOrdinal = reader.GetOrdinal("email");
            int passwordHashOrdinal = reader.GetOrdinal("password_hash");
            int isVerifiedOrdinal = reader.GetOrdinal("is_verified");
            int roleOrdinal = reader.GetOrdinal("role");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
           

            string roleValue = reader.GetString(roleOrdinal);

            return new UserAuthentication
            {
                Id = reader.GetInt32(idOrdinal),
                Username = reader.GetString(usernameOrdinal),
                Email = reader.GetString(emailOrdinal),
                PasswordHashed = reader.GetString(passwordHashOrdinal),
                IsVerified = reader.GetBoolean(isVerifiedOrdinal),
                Role = Enum.Parse<Role>(roleValue, ignoreCase: true),
                CreatedAt = reader.GetDateTime(createdAtOrdinal),
                DeletedAt = reader.IsDBNull(deletedAtOrdinal)
                    ? null
                    : reader.GetDateTime(deletedAtOrdinal)
            };

        }


        /// <summary>
        /// Asynchronously inserts a new <see cref="UserAuthentication"/> record into the <c>user_authentications</c> table.
        /// </summary>
        /// <param name="entity">The <see cref="UserAuthentication"/> entity containing authentication credentials and metadata to insert.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests while connecting to and executing the insert command against the database.</param>
        /// <returns>The inserted <see cref="UserAuthentication"/> entity upon successful completion.</returns>
        /// <exception cref="Exception">Thrown when an error occurs while opening the connection or executing the SQL insert command.</exception>
        public async Task<UserAuthentication> WriteAsync(UserAuthentication entity, CancellationToken cancellationToken = default)
        {
            try
            {
                const string sql =  """
                                    INSERT INTO user_authentications (username, email, password_hash, is_verified, role, created_at, deleted_at) 
                                    VALUES (@username, @email, @password_hash, @is_verified, @role, @created_at, @deleted_at)
                                    """;

                await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

                await using MySqlCommand cmd = new MySqlCommand(sql, connection);
                //cmd.Parameters.AddWithValue("@user_authentication_id", entity.Id);
                cmd.Parameters.AddWithValue("@username", entity.Username);
                cmd.Parameters.AddWithValue("@email", entity.Email);
                cmd.Parameters.AddWithValue("@password_hash", entity.PasswordHashed);
                cmd.Parameters.AddWithValue("@is_verified", entity.IsVerified);
                cmd.Parameters.AddWithValue("@role", entity.Role.ToString());
                cmd.Parameters.AddWithValue("@created_at", entity.CreatedAt);
                cmd.Parameters.AddWithValue("@deleted_at", (object?)entity.DeletedAt ?? DBNull.Value);

                await cmd.ExecuteNonQueryAsync(cancellationToken);

                //Added below so the returned entity contains the auto-incremented id.
                if (cmd.LastInsertedId > 0)
                {
                    entity.Id = Convert.ToInt32(cmd.LastInsertedId);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Something went wrong writing user authentication into DB:", ex);
            }

            return entity;
        }
        

        /// <summary>
        /// Retrieves a <see cref="UserAuthentication"/> record by its unique identifier.
        /// The password hash is not included in the result.
        /// </summary>
        /// <param name="id">The unique identifier of the user authentication record (<c>user_authentication_id</c>).</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The matching <see cref="UserAuthentication"/> instance if found; otherwise, <see langword="null"/>.
        /// </returns>
        /// <exception cref="Exception">Thrown when an error occurs while reading from the database.</exception>
        public async Task<UserAuthentication?> ReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            const string sql = """
                               SELECT user_authentication_id, username, email, is_verified, role, created_at, deleted_at 
                               FROM user_authentications
                               WHERE user_authentication_id = @user_authentication_id
                               """;

            await using MySqlConnection connection = await _db.ConnectAsync(cancellationToken);

            try
            {
                await using MySqlCommand cmd = new MySqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("user_authentication_id", id);

                await using DbDataReader reader = await cmd.ExecuteReaderAsync();


                int deletedAtOrdinal = reader.GetOrdinal("deleted_at");

                UserAuthentication userAuth = new UserAuthentication();
                
                while (reader.Read())
                {
                    userAuth.Id = reader.GetInt32(reader.GetOrdinal("user_authentication_id"));
                    userAuth.Username = reader.GetString(reader.GetOrdinal("username"));
                    userAuth.Email = reader.GetString(reader.GetOrdinal("email"));
                    userAuth.IsVerified = reader.GetBoolean(reader.GetOrdinal("is_verified"));
                    userAuth.Role = Enum.Parse<Role>(reader.GetString(reader.GetOrdinal("role")));
                    userAuth.CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"));
                    userAuth.DeletedAt =
                        reader.IsDBNull(deletedAtOrdinal) ? null : reader.GetDateTime(deletedAtOrdinal);
                }

                return userAuth;
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't read UserAuthentication by id");
            }
        }

        public Task<List<UserAuthentication>> ReadAllAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<UserAuthentication> UpdateAsync(int id, UserAuthentication entity, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task<UserAuthentication> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }



      
    }
}
