using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Repositories; // adjust to your actual namespace
using Xunit;

namespace SocialMediaApp.Tests.Repositories;

public class InstitutionRepositoryTests
{
    [Fact]
    public async Task ReadAllDomainsAsync_ReturnsInsertedDomains_WhenInstitutesExist()
    {
        // Arrange
        IDbConnect dbConnect = new DbConnectTest();
        var repository = new InstitutionRepository(dbConnect);

        // Act
        List<string> domains = await repository.ReadAllDomainsAsync();

        // Assert
        Assert.NotNull(domains);
        Assert.Contains("via.dk", domains);
        Assert.Contains("au.dk", domains);
        Assert.Contains("ku.dk", domains);
        Assert.Contains("edu.zealand.dk", domains);
        Assert.Equal(domains.Distinct(StringComparer.OrdinalIgnoreCase).Count(), domains.Count);
    }
}