using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace SocialMediaAppLibrary.Services.Interfaces
{
    /// <summary>
    /// Defines a contract for verifying whether a user qualifies as a student
    /// based on their email address, independent of the underlying verification mechanism.
    /// </summary>
    public interface IStudentDomainVerificationService
    {
        /// <summary>
        /// Verifies student eligibility for the specified email address.
        /// </summary>
        /// <param name="email">The student's email address to normalize and verify.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A <see cref="StudentDomainVerificationResult"/> indicating whether verification succeeded,
        /// was rejected, or failed due to a technical error.
        /// </returns>
        Task<StudentDomainVerificationResult> VerifyStudentDomainAsync(
            string email,
            CancellationToken cancellationToken = default);
    }

}
