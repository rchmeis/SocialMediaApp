using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Validation;

namespace SocialMediaAppLibrary.Services
{
    /// <summary>
    /// Implements <see cref="IStudentDomainVerificationService"/> by verifying the email
    /// against a cached set of domains loaded from the external Hipo university list,
    /// delegating domain and subdomain matching to
    /// <see cref="AccountValidationRules.HasAllowedStudentDomainExternal"/>.
    /// </summary>
    public sealed class ExternalWhitelistStudentVerificationService : IStudentDomainVerificationService
    {
        private const string CacheKey = "hipo_university_domains_set";
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);
        private static readonly SemaphoreSlim CacheLock = new(1, 1);

        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ExternalWhitelistStudentVerificationService> _logger;
        private readonly string _listUrl;

        /// <summary>
        /// Initializes a new instance of the <see cref="ExternalWhitelistStudentVerificationService"/> class.
        /// </summary>
        /// <param name="httpClient">HTTP client used to fetch the external university domains JSON.</param>
        /// <param name="cache">In-memory cache used to store the normalized domain set.</param>
        /// <param name="logger">Logger used to record failures while loading external domains.</param>
        /// <param name="listUrl">URL pointing to the external university domains JSON list.</param>
        public ExternalWhitelistStudentVerificationService(
            HttpClient httpClient,
            IMemoryCache cache,
            ILogger<ExternalWhitelistStudentVerificationService> logger,
            string listUrl = "https://raw.githubusercontent.com/Hipo/university-domains-list/master/world_universities_and_domains.json")
        {
            _httpClient = httpClient;
            _cache = cache;
            _logger = logger;
            _listUrl = listUrl;
        }

        /// <inheritdoc />
        public async Task<StudentDomainVerificationResult> VerifyStudentDomainAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            string normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(normalizedEmail))
            {
                return StudentDomainVerificationResult.Rejected("Indtast din studiemail.");
            }

            HashSet<string> allowedDomains;
            try
            {
                allowedDomains = await GetOrLoadDomainsAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load external student domains while verifying email {Email}.",
                    normalizedEmail);

                return StudentDomainVerificationResult.TechnicalError(
                    "Kunne ikke bekræfte din studiemail lige nu. Prøv igen eller kontakt systemadministratoren.");
            }

            if (!AccountValidationRules.HasAllowedStudentDomainExternal(normalizedEmail, allowedDomains))
            {
                return StudentDomainVerificationResult.Rejected(
                    AccountValidationRules.StudentEmailDomainErrorMessage);
            }

            return StudentDomainVerificationResult.Success(normalizedEmail);
        }

        /// <summary>
        /// Returns the cached set of allowed institution domains, loading and caching
        /// the external JSON list once across concurrent callers on a cache miss.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the HTTP fetch or lock wait.</param>
        private async Task<HashSet<string>> GetOrLoadDomainsAsync(CancellationToken cancellationToken)
        {
            if (_cache.TryGetValue(CacheKey, out HashSet<string>? cached) && cached is not null)
            {
                return cached;
            }

            //Stampede protection (cold cache / expiry):
            //If 50 users register at the exact same millisecond on a miss, only 1 downloads and deserializes the Hipo JSON.
            //The other 49 wait, then hit the second TryGetValue and reuse the cached HashSet.
            await CacheLock.WaitAsync(cancellationToken);
            try
            {
                if (_cache.TryGetValue(CacheKey, out cached) && cached is not null)
                {
                    return cached;
                }

                List<HipoUniversityEntry>? entries = await _httpClient.GetFromJsonAsync<List<HipoUniversityEntry>>(
                    _listUrl,
                    cancellationToken);

                var domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (entries is not null)
                {
                    foreach (HipoUniversityEntry entry in entries)
                    {
                        foreach (string rawDomain in entry.Domains)
                        {
                            string cleaned = rawDomain.Trim().TrimStart('@').TrimEnd('.').ToLowerInvariant();
                            if (!string.IsNullOrWhiteSpace(cleaned))
                            {
                                domains.Add(cleaned);
                            }
                        }
                    }
                }

                _cache.Set(CacheKey, domains, CacheDuration);
                return domains;
            }
            finally
            {
                CacheLock.Release();
            }
        }

        /// <summary>
        /// Represents a single institution entry in the external Hipo domains JSON payload.
        /// </summary>
        private sealed class HipoUniversityEntry
        {
            /// <summary>
            /// Gets or sets the domain names associated with the institution.
            /// </summary>
            [JsonPropertyName("domains")]
            public List<string> Domains { get; set; } = new();
        }
    }
}