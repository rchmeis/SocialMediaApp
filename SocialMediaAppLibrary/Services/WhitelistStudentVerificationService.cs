using Microsoft.Extensions.Logging;
using SocialMediaAppLibrary.Models;
using SocialMediaAppLibrary.Services.Interfaces;
using SocialMediaAppLibrary.Validation;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services
{
    /// <summary>
    /// Implements <see cref="IStudentDomainVerificationService"/> by checking the normalized email
    /// against allowed institution domains retrieved through <see cref="IInstitutionService"/>.
    /// </summary>
    public sealed class WhitelistStudentVerificationService : IStudentDomainVerificationService
    {
        private readonly IInstitutionService _institutionService;
        private readonly ILogger<WhitelistStudentVerificationService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="WhitelistStudentVerificationService"/> class.
        /// </summary>
        /// <param name="institutionService">Service used to load allowed educational domains.</param>
        /// <param name="logger">Logger used to record failures during domain lookups.</param>
        public WhitelistStudentVerificationService(
            IInstitutionService institutionService,
            ILogger<WhitelistStudentVerificationService> logger)
        {
            _institutionService = institutionService;
            _logger = logger;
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

            List<string> allowedDomains;
            try
            {
                allowedDomains = await _institutionService.ReadAllDomainsAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load allowed student domains while verifying email {Email}.",
                    normalizedEmail);

                return StudentDomainVerificationResult.TechnicalError(
                    "Kunne ikke bekræfte din studiemail lige nu. Prøv igen eller kontakt systemadministratoren.");
            }

            if (!AccountValidationRules.HasAllowedStudentDomain(normalizedEmail, allowedDomains))
            {
                return StudentDomainVerificationResult.Rejected(
                    AccountValidationRules.StudentEmailDomainErrorMessage);
            }

            return StudentDomainVerificationResult.Success(normalizedEmail);
        }
    }
}
