using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Repositories.Interfaces;
using SocialMediaAppLibrary.Services.Interfaces;

namespace SocialMediaAppLibrary.Services
{
    public class CityService : ICityService
    {
        private readonly ICityRepository _cityRepository;

        public CityService(ICityRepository cityRepository)
        {
            _cityRepository = cityRepository;
        }

        /// <summary>
        /// Finds the city with the given postal code.
        /// </summary>
        /// <returns>The matching <see cref="City"/>, or <c>null</c> if the postal code doesn't exist.</returns>
        public Task<City?> ReadByPostalCodeAsync(string postalCode, CancellationToken cancellationToken)
        {
            return _cityRepository.ReadByPostalCodeAsync(postalCode, cancellationToken);
        }
    }
}