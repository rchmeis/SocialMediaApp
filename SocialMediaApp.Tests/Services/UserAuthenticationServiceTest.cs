using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories;
using SocialMediaAppLibrary.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaApp.Tests.Services
{
    public class UserAuthenticationServiceTest
    {

        [Theory]
        [InlineData(true, true, true, true)]
        [InlineData(true, false, true, false)]
        [InlineData(false, true, false, true)]
        [InlineData(false, false, false, false)]
        public async Task CheckDuplicateAccountAsync_ReturnsExpectedFlags_ForExistingAndNonExistingInputs(
            bool queryMatchesExistingEmail,
            bool queryMatchesExistingUsername,
            bool expectedEmailExists,
            bool expectedUsernameExists)
        {
            // Arrange
            IDbConnect dbConnect = new DbConnectTest();
            var repository = new UserAuthenticationRepository(dbConnect);
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var logger = NullLogger<UserAuthenticationService>.Instance;
            var authService = new UserAuthenticationService(repository, cache, logger);

            string uniqueTag = Guid.NewGuid().ToString("N")[..8];
            string existingEmail = $"existing_{uniqueTag}@via.dk";
            string existingUsername = $"existing_{uniqueTag}";

            string queryEmail = queryMatchesExistingEmail
                ? existingEmail
                : $"other_{uniqueTag}@via.dk";

            string queryUsername = queryMatchesExistingUsername
                ? existingUsername
                : $"other_{uniqueTag}";

            var entity = new UserAuthentication
            {
                Username = existingUsername,
                Email = existingEmail,
                IsVerified = false,
                Role = Role.Student,
                CreatedAt = DateTime.UtcNow,
                DeletedAt = null
            };

            entity.PasswordHashed = authService.HashPassword(entity, "Student_1234");

            try
            {
                await repository.WriteAsync(entity);

                // Act
                DuplicateAccountCheck result = await repository.CheckDuplicateAccountAsync(queryEmail, queryUsername);

                // Assert
                Assert.Equal(expectedEmailExists, result.EmailExists);
                Assert.Equal(expectedUsernameExists, result.UsernameExists);
            }
            finally
            {
                await DeleteTestAuthAccountByEmailAsync(dbConnect, existingEmail);
            }
        }

        private static async Task DeleteTestAuthAccountByEmailAsync(IDbConnect dbConnect, string email)
        {
            await using MySqlConnection connection = await dbConnect.ConnectAsync();
            const string sql = "DELETE FROM user_authentications WHERE email = @Email;";

            await using MySqlCommand cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@Email", email);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
