using SocialMediaAppLibrary.Models;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    public interface ICityService
    {
        public Task<City?> ReadByPostalCodeAsync(string postalCode, CancellationToken cancellationToken);
    }
}