using System.Data.Common;
using MySql.Data.MySqlClient;
using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;

namespace SocialMediaAppLibrary.Repositories
{
    public class CityRepository : ICityRepository
    {
        private readonly IDbConnect _dbConnect;

        public CityRepository(IDbConnect dbConnect)
        {
            _dbConnect = dbConnect;
        }

        /// <summary>
        /// Finds the city with the given postal code.
        /// </summary>
        /// <param name="postalCode">The 4-digit postal code to look up.</param>
        /// <param name="cancellationToken">Token used to cancel the database operation.</param>
        /// <returns>The matching <see cref="City"/>, or <c>null</c> if the postal code doesn't exist.</returns>
        public async Task<City?> ReadByPostalCodeAsync(string postalCode, CancellationToken cancellationToken)
        {
            try
            {
                const string sql = """
                                   SELECT city_id, name, postal_code
                                   FROM cities
                                   WHERE postal_code = @postal_code
                                   LIMIT 1
                                   """;

                await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
                await using MySqlCommand cmd = new MySqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@postal_code", postalCode);

                await using DbDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken);

                if (!await reader.ReadAsync(cancellationToken))
                {
                    return null;
                }

                City city = new City();
                city.Id = reader.GetInt32(reader.GetOrdinal("city_id"));
                city.Name = reader.GetString(reader.GetOrdinal("name"));
                city.PostalCode = reader.GetString(reader.GetOrdinal("postal_code"));

                return city;
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't look up city by postal code", ex);
            }
        }
    }
}