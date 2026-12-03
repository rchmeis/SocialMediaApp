using SocialMediaAppLibrary.Models;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public interface ICityRepository
    {
        public Task<City?> ReadByPostalCodeAsync(string postalCode, CancellationToken cancellationToken);
    }
}