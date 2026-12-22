using Microsoft.Extensions.Logging;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services;
using SocialMediaAppLibrary.Services.Interfaces;
using Xunit;

namespace SocialMediaApp.Tests.Services;

public class WhitelistStudentVerificationServiceTest
{
    [Fact]
    public async Task VerifyStudentDomainAsync_ReturnsSuccess_AndNormalizesEmail_WhenDomainMatchesOrIsSubdomain()
    {
        // Arrange
        var institutionService = new FakeInstitutionService
        {
            Domains = ["via.dk", "au.dk", "ku.dk"]
        };
        var logger = new RecordingLogger<WhitelistStudentVerificationService>();
        var service = new WhitelistStudentVerificationService(institutionService, logger);

        // Act
        StudentDomainVerificationResult result =
            await service.VerifyStudentDomainAsync("  Student01@CS.AU.DK  ");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsTechnicalError);
        Assert.Null(result.ErrorMessage);
        Assert.Equal("student01@cs.au.dk", result.NormalizedEmail);
        Assert.Equal(1, institutionService.ReadAllDomainsCallCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task VerifyStudentDomainAsync_ReturnsRejected_WhenEmailIsMissingOrWhitespace(string? email)
    {
        // Arrange
        var institutionService = new FakeInstitutionService
        {
            Domains = ["via.dk"]
        };
        var logger = new RecordingLogger<WhitelistStudentVerificationService>();
        var service = new WhitelistStudentVerificationService(institutionService, logger);

        // Act
        StudentDomainVerificationResult result = await service.VerifyStudentDomainAsync(email!);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(result.IsTechnicalError);
        Assert.Equal("Indtast din studiemail.", result.ErrorMessage);
        Assert.Equal(0, institutionService.ReadAllDomainsCallCount);
    }

    [Fact]
    public async Task VerifyStudentDomainAsync_ReturnsRejected_WhenDomainIsNotAllowed()
    {
        // Arrange
        var institutionService = new FakeInstitutionService
        {
            Domains = ["via.dk", "au.dk"]
        };
        var logger = new RecordingLogger<WhitelistStudentVerificationService>();
        var service = new WhitelistStudentVerificationService(institutionService, logger);

        // Act
        StudentDomainVerificationResult result =
            await service.VerifyStudentDomainAsync("student01@gmail.com");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(result.IsTechnicalError);
        Assert.NotNull(result.ErrorMessage);
        Assert.Equal(1, institutionService.ReadAllDomainsCallCount);
    }

    [Fact]
    public async Task VerifyStudentDomainAsync_ReturnsTechnicalError_AndLogs_WhenInstitutionServiceThrows()
    {
        // Arrange
        var institutionService = new FakeInstitutionService
        {
            ExceptionToThrow = new InvalidOperationException("Database unavailable")
        };
        var logger = new RecordingLogger<WhitelistStudentVerificationService>();
        var service = new WhitelistStudentVerificationService(institutionService, logger);

        // Act
        StudentDomainVerificationResult result =
            await service.VerifyStudentDomainAsync("student01@via.dk");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsTechnicalError);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains(logger.Entries, e => e.LogLevel == LogLevel.Error);
    }

    private sealed class FakeInstitutionService : IInstitutionService
    {
        public List<string> Domains { get; set; } = [];
        public Exception? ExceptionToThrow { get; set; }
        public int ReadAllDomainsCallCount { get; private set; }

        public string? ExtractDomain(string? email) => throw new NotImplementedException();

        public Task<List<Institute>> GetByDomainAsync(string domain_name, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<Course?> GetCourseForInstituteAsync(int courseId, int instituteId, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<List<Course>> GetCoursesByInstituteIdAsync(int instituteId, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<List<Institute>> ReadAllAsync(CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<List<Course>> ReadAllCoursesAsync(CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<List<string>> ReadAllDomainsAsync(CancellationToken cancellationToken = default)
        {
            ReadAllDomainsCallCount++;
            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            return Task.FromResult(Domains);
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<(LogLevel LogLevel, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }
}